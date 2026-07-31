namespace Demo.EquipmentController.Gem;

/// <summary>
/// 보고서의 [C1] GemManager 축소판.
/// 실제 SECS/GEM 프로토콜 전체를 구현하지는 않고, "Module 단위로 CEID/SVID/ALID를 매핑해서
/// 하나의 코드로 관리한다"는 설계 아이디어만 재현했다.
/// </summary>
public class GemManager
{
    // Module -> (EventName -> CEID)
    private readonly Dictionary<string, Dictionary<string, int>> _ceidMap = new()
    {
        ["Scheduler"] = new() { ["WaferArrived"] = 101, ["WaferProcessed"] = 102, ["CarrierComplete"] = 103 },
        ["Aligner"] = new() { ["AlignDone"] = 201 },
        ["ICS"] = new() { ["InspectionDone"] = 301 },
    };

    public int GetCeid(string module, string eventName)
    {
        if (_ceidMap.TryGetValue(module, out var events) && events.TryGetValue(eventName, out var ceid))
            return ceid;

        Console.WriteLine($"  [GemManager] WARN: {module}.{eventName} 에 대한 CEID 매핑 없음");
        return -1;
    }

    /// <summary>GEM Host(장비 관리 시스템)로 이벤트를 Send 하는 흉내. 실제로는 SECS-II 메시지를 전송한다.</summary>
    public void Send(string module, string eventName, object? payload = null)
    {
        var ceid = GetCeid(module, eventName);
        Console.WriteLine($"  [GEM->Host] Send CEID={ceid} ({module}.{eventName}) payload={payload}");
    }
}
