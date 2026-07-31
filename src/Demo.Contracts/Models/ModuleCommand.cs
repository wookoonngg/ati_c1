namespace Demo.Contracts.Models;

/// <summary>
/// 모듈 간 통신에서 사용하는 Command 메시지.
/// 보고서의 "module.command" Exchange / cmd.* 라우팅 메시지에 대응.
/// EquipmentController(Scheduler) -> MachineAgent, 혹은 Controller -> InspectionCore 로 전달된다.
/// </summary>
public class ModuleCommand
{
    public string MessageId { get; set; } = Guid.NewGuid().ToString("N");
    public string SourceId { get; set; } = string.Empty;

    /// <summary>이 커맨드를 처리해야 할 Machine Agent 프로세스의 ID (RpcDispatchAgent 필터링용)</summary>
    public string TargetAgentId { get; set; } = string.Empty;

    /// <summary>Agent 안에서 실제로 호출할 디바이스 인스턴스 ID (RegisterDevice로 등록한 키)</summary>
    public string DestinationId { get; set; } = string.Empty;

    /// <summary>커맨드 코드 (예: BFG, AFP, HOM, MOVE, GRAB, START ...)</summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>RPC 호출용 - 실제 호출할 메서드명 (RemoteInvokerTap / DispatchProxy 대상)</summary>
    public string? MethodName { get; set; }

    /// <summary>메서드 파라미터를 JSON 배열 문자열로 직렬화한 값</summary>
    public string? ParametersJson { get; set; }

    /// <summary>오버로드 메서드 구분을 위한 파라미터 타입 목록 (AssemblyQualifiedName 배열)</summary>
    public List<string> ParameterTypes { get; set; } = new();

    public bool Stop { get; set; }
    public string? WaferInfoJson { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
