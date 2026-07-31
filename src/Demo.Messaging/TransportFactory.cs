namespace Demo.Messaging;

/// <summary>
/// 환경변수 DEMO_TRANSPORT 값에 따라 실제 사용할 ITransport 구현체를 결정한다.
///   DEMO_TRANSPORT=inmemory (기본값) -> InMemoryTransport
///   DEMO_TRANSPORT=rabbitmq          -> RabbitMqTransport (UseRabbitMq=true 로 빌드했을 때만 존재)
///
/// RabbitMqTransport 타입을 리플렉션으로 찾기 때문에, 그 클래스가 빌드에서 제외된 상태(기본 빌드)에서도
/// 이 파일 자체는 문제없이 컴파일된다. 실제로 rabbitmq를 요청했는데 타입이 없으면 친절한 예외를 던진다.
/// </summary>
public static class TransportFactory
{
    public static ITransport Create()
    {
        var mode = Environment.GetEnvironmentVariable("DEMO_TRANSPORT")?.Trim().ToLowerInvariant();

        if (mode == "rabbitmq")
        {
            var type = Type.GetType("Demo.Messaging.RabbitMqTransport, Demo.Messaging");
            if (type is null)
            {
                throw new InvalidOperationException(
                    "DEMO_TRANSPORT=rabbitmq 로 실행했지만 RabbitMqTransport가 빌드에 포함되어 있지 않습니다. " +
                    "'dotnet add package RabbitMQ.Client' 후 'dotnet build -p:UseRabbitMq=true' 로 다시 빌드하세요.");
            }

            var hostName = Environment.GetEnvironmentVariable("DEMO_RABBITMQ_HOST") ?? "localhost";
            return (ITransport)Activator.CreateInstance(type, hostName)!;
        }

        return new InMemoryTransport();
    }
}
