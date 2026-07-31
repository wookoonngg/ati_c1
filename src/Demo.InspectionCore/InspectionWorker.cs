using System.Diagnostics;
using System.Text.Json;
using Demo.Contracts.Models;
using Demo.HardwareLayer.Devices;
using Demo.InspectionCore.Algorithms;
using Demo.Messaging;

namespace Demo.InspectionCore;

/// <summary>
/// 보고서의 ICS(Inspection Core System) 축소 구현.
/// - IParameterParser(JSON) 대응: inspection.command 로 들어오는 InspectionJob JSON을 그대로 파싱
/// - "1 Wafer 단일 처리(Busy 응답)" 대응: 세마포어로 동시 1건만 처리
/// - Idempotency(message_id) 대응: 이미 처리한 MessageId는 중복 처리하지 않음
/// - Heartbeat 대응: 주기적으로 inspection.heartbeat 발행 (Root/Supervisor가 생사 판단에 사용)
/// </summary>
public class InspectionWorker : IDisposable
{
    private readonly ITransport _transport;
    private readonly SemaphoreSlim _singleWaferLock = new(1, 1);
    private readonly HashSet<string> _processedMessageIds = new();
    private readonly IDisposable _subscription;
    private readonly CancellationTokenSource _cts = new();
    private readonly int? _crashAfter;
    private int _processedCount;

    public InspectionWorker(ITransport transport, int? crashAfter = null)
    {
        _transport = transport;
        _crashAfter = crashAfter;
        _subscription = _transport.Subscribe("inspection.command", OnJobReceived);
        _ = HeartbeatLoopAsync(_cts.Token);
    }

    private void OnJobReceived(string json)
    {
        var job = JsonSerializer.Deserialize<InspectionJob>(json);
        if (job is null) return;
        _ = HandleJobAsync(job);
    }

    private async Task HandleJobAsync(InspectionJob job)
    {
        if (!_processedMessageIds.Add(job.MessageId))
        {
            Console.WriteLine($"  [ICS] 중복 메시지 무시 (Idempotency): {job.MessageId}");
            return;
        }

        await _singleWaferLock.WaitAsync(); // "1 Wafer 단일 처리" - 동시에 하나만
        try
        {
            Console.WriteLine($"[ICS] 검사 시작: {job.WaferId}");
            var sw = Stopwatch.StartNew();

            var seed = job.RandomSeed != 0 ? job.RandomSeed : Environment.TickCount;
            var cam = new MockCamera(seed);
            var reference = cam.Generate(job.ImageSize, job.ImageSize, baseGray: 120, defectProbability: 0.0); // Golden
            var target = cam.Generate(job.ImageSize, job.ImageSize, baseGray: 120, defectProbability: 0.9);    // 검사 대상

            var defects = D2DInspector.Compare(reference, target, job.TileSize, job.Sensitivity);
            sw.Stop();

            var result = new InspectionResult
            {
                CorrelationId = job.MessageId,
                WaferId = job.WaferId,
                Success = true,
                DefectCount = defects.Count,
                Defects = defects,
                ElapsedMs = sw.Elapsed.TotalMilliseconds
            };

            PublishResult(job.MessageId, result);
            Console.WriteLine($"[ICS] 검사 완료: {job.WaferId}, 결함 {defects.Count}건, {sw.Elapsed.TotalMilliseconds:F1}ms");

            _processedCount++;
            MaybeSimulateCrash();
        }
        catch (Exception ex)
        {
            PublishResult(job.MessageId, new InspectionResult
            {
                CorrelationId = job.MessageId,
                WaferId = job.WaferId,
                Success = false,
                ErrorMessage = ex.Message
            });
        }
        finally
        {
            _singleWaferLock.Release();
        }
    }

    private void PublishResult(string correlationId, InspectionResult result)
    {
        var evt = new ModuleEvent
        {
            CorrelationId = correlationId,
            SourceId = "ICS",
            EventType = "evt.result",
            ResultJson = JsonSerializer.Serialize(result)
        };
        _transport.Publish("inspection.event", JsonSerializer.Serialize(evt));
    }

    /// <summary>
    /// DEMO_CRASH_AFTER 환경변수가 설정되어 있으면, 지정한 건수만큼 검사한 뒤 일부러 프로세스를 죽인다.
    /// -> Demo.Supervisor 가 프로세스 종료를 감지하고 자동 재기동하는 Recovery 시나리오를 시연하기 위함.
    /// (보고서 12p "Crash 후 복원" 테스트에 대응)
    /// </summary>
    private void MaybeSimulateCrash()
    {
        if (_crashAfter.HasValue && _processedCount >= _crashAfter.Value)
        {
            Console.Error.WriteLine($"[ICS] 데모용 강제 크래시 발생! ({_processedCount}건 처리 후, DEMO_CRASH_AFTER={_crashAfter})");
            Environment.Exit(66); // Supervisor가 비정상 종료 코드로 감지
        }
    }

    private async Task HeartbeatLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            _transport.Publish("inspection.heartbeat", JsonSerializer.Serialize(new
            {
                Source = "ICS",
                Pid = Environment.ProcessId,
                Timestamp = DateTime.UtcNow
            }));
            try { await Task.Delay(TimeSpan.FromSeconds(2), token); }
            catch (TaskCanceledException) { }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _subscription.Dispose();
    }
}
