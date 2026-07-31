using Demo.HardwareLayer.Devices;

namespace Demo.EquipmentController.Handling;

/// <summary>
/// 보고서의 Handler/Scheduler 역할 분리 축소 구현.
/// Handler = System Control(Home / Monitoring / Error 처리), Scheduler = Wafer Handling.
/// Handler가 Process Module(여기서는 Scheduler)을 생성하고 실행을 조율한다.
/// </summary>
public class Handler
{
    private readonly Scheduler _scheduler;

    public Handler(Scheduler scheduler) => _scheduler = scheduler;

    public async Task RunAsync(IReadOnlyList<MockLoadport> loadports)
    {
        Console.WriteLine("[Handler] System Control 시작 (Home / Monitoring)");
        try
        {
            await _scheduler.RunCarriersAsync(loadports);
            Console.WriteLine("[Handler] 모든 캐리어 처리 완료");
        }
        catch (Exception ex)
        {
            // 실제로는 여기서 GEM Alarm Send + Recovery UI 트리거 등을 수행한다.
            Console.Error.WriteLine($"[Handler] 처리 중 예외 발생, 시스템 정지: {ex.Message}");
        }
    }
}
