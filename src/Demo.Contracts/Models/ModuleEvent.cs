namespace Demo.Contracts.Models;

/// <summary>
/// 모듈 간 통신에서 사용하는 Event 메시지 (module.event / evt.* 대응).
/// RPC 응답, 상태 변경, 알람, Heartbeat 등에 공통으로 사용한다.
/// </summary>
public class ModuleEvent
{
    /// <summary>같은 MessageId의 Command에 대한 응답이면 CorrelationId에 그 MessageId를 담는다.</summary>
    public string? CorrelationId { get; set; }

    public string SourceId { get; set; } = string.Empty;
    public string DestinationId { get; set; } = string.Empty;

    /// <summary>이벤트 유형 (STA: 상태, ALR: 알람, WFD: 웨이퍼 완료, HB: heartbeat, RPC_RESULT: RPC 리턴값)</summary>
    public string EventType { get; set; } = string.Empty;

    public int State { get; set; }
    public string? ResultJson { get; set; }
    public string? AlarmJson { get; set; }
    public string? WaferInfoJson { get; set; }
    public bool IsError { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
