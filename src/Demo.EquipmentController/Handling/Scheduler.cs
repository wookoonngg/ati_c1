using Demo.Contracts.Interfaces;
using Demo.Contracts.Models;
using Demo.EquipmentController.Alarm;
using Demo.EquipmentController.Gem;
using Demo.HardwareLayer.Devices;
using Demo.Messaging;

namespace Demo.EquipmentController.Handling;

/// <summary>
/// 보고서의 Scheduler 축소 구현: Wafer Handling(Get/Put/Recovery) 담당, Handler가 참조해서 사용.
/// WIND(웨이퍼 연속 투입) 아이디어도 함께 반영: 캐리어의 마지막 웨이퍼가 Align 단계에 들어가는 시점에
/// 다음 캐리어의 첫 웨이퍼를 미리 가져와 대기시킨다 (Cross-lane handoff 흉내).
/// </summary>
public class Scheduler
{
    private readonly IAxis _alignerAxis;
    private readonly ICamera _camera;
    private readonly GemManager _gem;
    private readonly AlarmManager _alarm;
    private readonly ITransport _transport;

    public Scheduler(IAxis alignerAxis, ICamera camera, GemManager gem, AlarmManager alarm, ITransport transport)
    {
        _alignerAxis = alignerAxis;
        _camera = camera;
        _gem = gem;
        _alarm = alarm;
        _transport = transport;
    }

    public async Task RunCarriersAsync(IReadOnlyList<MockLoadport> loadports)
    {
        await _alignerAxis.HomeAsync();
        await _camera.ConnectAsync();

        for (int lpIndex = 0; lpIndex < loadports.Count; lpIndex++)
        {
            var lp = loadports[lpIndex];
            Console.WriteLine($"\n--- [Scheduler] Loadport {lp.Id} 처리 시작 ---");

            while (lp.HasMoreWafers)
            {
                var wafer = await lp.GetNextWaferAsync();
                if (wafer is null) break;

                await ProcessWaferAsync(wafer);

                if (wafer.IsLastInCarrier && lpIndex + 1 < loadports.Count)
                {
                    // [WIND] 마지막 웨이퍼가 Align 단계에 들어간 시점 -> 다음 캐리어 첫 웨이퍼 미리 준비
                    Console.WriteLine($"  [WIND] {lp.Id} 마지막 웨이퍼 감지 -> {loadports[lpIndex + 1].Id} 첫 웨이퍼 선반입 준비");
                }
            }

            _gem.Send("Scheduler", "CarrierComplete", lp.Id);
        }

        await _camera.DisconnectAsync();
    }

    private async Task ProcessWaferAsync(WaferInfo wafer)
    {
        Console.WriteLine($"[Scheduler] {wafer} 처리 시작");

        try
        {
            // Align
            await _alignerAxis.MoveAsync(90);
            _gem.Send("Aligner", "AlignDone", wafer.WaferId);

            // Vision (Grab)
            var image = await _camera.GrabAsync();
            Console.WriteLine($"  [Scheduler] 이미지 획득: {image.Width}x{image.Height}");

            _gem.Send("Scheduler", "WaferArrived", wafer.WaferId);

            // Inspection Core로 검사 요청 -> 결과 대기
            var result = await RequestInspectionAsync(wafer);

            if (result.Success)
            {
                Console.WriteLine($"  [Scheduler] 검사 완료: 결함 {result.DefectCount}건, {result.ElapsedMs:F1}ms");
                _gem.Send("ICS", "InspectionDone", $"{wafer.WaferId}:{result.DefectCount} defects");
            }
            else
            {
                var info = _alarm.Match("ICS", "MEMORY", result.ErrorMessage ?? "unknown");
                Console.WriteLine($"  [Scheduler] 검사 실패 -> Alarm {info.Code}");
            }

            _gem.Send("Scheduler", "WaferProcessed", wafer.WaferId);
        }
        catch (TimeoutException ex)
        {
            var info = _alarm.Match("WTR", "MOTION", ex.Message);
            Console.WriteLine($"  [Scheduler] RPC 타임아웃 -> Alarm {info.Code}: {ex.Message}");
        }
    }

    private async Task<InspectionResult> RequestInspectionAsync(WaferInfo wafer)
    {
        var job = new InspectionJob { WaferId = wafer.WaferId };
        var tcs = new TaskCompletionSource<InspectionResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        using var sub = _transport.Subscribe("inspection.event", json =>
        {
            var evt = System.Text.Json.JsonSerializer.Deserialize<ModuleEvent>(json);
            if (evt?.CorrelationId != job.MessageId) return;
            var result = System.Text.Json.JsonSerializer.Deserialize<InspectionResult>(evt.ResultJson!)!;
            tcs.TrySetResult(result);
        });

        _transport.Publish("inspection.command", System.Text.Json.JsonSerializer.Serialize(job));

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var reg = cts.Token.Register(() => tcs.TrySetResult(new InspectionResult
        {
            CorrelationId = job.MessageId,
            WaferId = wafer.WaferId,
            Success = false,
            ErrorMessage = "Inspection timeout (ICS 응답 없음)"
        }));

        return await tcs.Task;
    }
}
