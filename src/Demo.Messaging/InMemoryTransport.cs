using System.Collections.Concurrent;

namespace Demo.Messaging;

/// <summary>
/// 프로세스 내부 pub/sub 버스. 외부 브로커(RabbitMQ) 없이 바로 실행되는 "빠른 데모용" 전송 계층.
/// static 저장소를 쓰기 때문에 같은 프로세스 안에서 생성된 여러 InMemoryTransport 인스턴스는
/// 사실상 하나의 버스를 공유한다 (여러 논리적 모듈을 한 프로세스에서 굴릴 때 사용).
///
/// 주의: 이 구현은 "같은 .NET 프로세스" 안에서만 동작한다. 진짜 프로세스 분리(예: InspectionCore.exe를
/// 별도로 띄워 크래시/재기동을 시연) 를 하려면 RabbitMqTransport를 사용해야 한다.
/// </summary>
public class InMemoryTransport : ITransport
{
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Action<string>>> Subscribers = new();

    public void Publish(string routingKey, string jsonPayload)
    {
        if (!Subscribers.TryGetValue(routingKey, out var handlers)) return;

        // RabbitMQ의 비동기 전달과 비슷한 체감을 주기 위해 Task로 살짝 비동기 처리
        foreach (var handler in handlers.Values.ToArray())
        {
            var h = handler;
            Task.Run(() =>
            {
                try { h(jsonPayload); }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[InMemoryTransport] handler error on '{routingKey}': {ex.Message}");
                }
            });
        }
    }

    public IDisposable Subscribe(string routingKey, Action<string> onMessage)
    {
        var bucket = Subscribers.GetOrAdd(routingKey, _ => new ConcurrentDictionary<Guid, Action<string>>());
        var id = Guid.NewGuid();
        bucket[id] = onMessage;
        return new Subscription(() => bucket.TryRemove(id, out _));
    }

    public void Dispose()
    {
        // static 버스이므로 개별 인스턴스 Dispose는 아무 것도 하지 않는다.
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Action _unsubscribe;
        private bool _disposed;
        public Subscription(Action unsubscribe) => _unsubscribe = unsubscribe;
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _unsubscribe();
        }
    }
}
