namespace Demo.Messaging;

/// <summary>
/// 모듈 간 통신 전송 계층 추상화.
/// 보고서의 "RabbitMQ Server가 Command Queue / Event Queue 분리 관리" 구조를 그대로 인터페이스화했다.
///
/// 구현체:
///   InMemoryTransport : 같은 프로세스 안에서 pub/sub (외부 브로커 불필요, 기본값)
///   RabbitMqTransport  : 실제 RabbitMQ 브로커 사용 (여러 프로세스/PC 간 진짜 통신, 선택 적용)
///
/// 상위 레이어(Scheduler, HardwareBootstrap 등)는 어떤 구현체가 꽂혀 있는지 몰라도 되도록
/// 반드시 이 인터페이스만 참조한다. -> "통신 엔진 추상화" 포인트를 그대로 재현.
/// </summary>
public interface ITransport : IDisposable
{
    /// <summary>routingKey (예: "hw.command", "hw.event", "inspection.command") 로 메시지 발행</summary>
    void Publish(string routingKey, string jsonPayload);

    /// <summary>routingKey 를 구독. 반환된 IDisposable을 Dispose하면 구독 해제.</summary>
    IDisposable Subscribe(string routingKey, Action<string> onMessage);
}
