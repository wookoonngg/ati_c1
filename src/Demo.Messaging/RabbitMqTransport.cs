using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Demo.Messaging;

/// <summary>
/// 실제 RabbitMQ 브로커를 사용하는 전송 계층. 서로 다른 프로세스(.exe)나 PC 사이의
/// 진짜 통신에 사용한다. 보고서의 "Exchange: module.command / module.event" 구조를
/// topic exchange 하나 + routingKey로 단순화했다.
///
/// 사용 전 준비:
///   1) RabbitMQ 브로커 실행 (예: docker run -d --hostname demo-rabbit -p 5672:5672 -p 15672:15672 rabbitmq:3-management)
///   2) dotnet add package RabbitMQ.Client
///   3) dotnet build -p:UseRabbitMq=true (혹은 각 실행 프로젝트에서 동일 옵션으로 빌드/실행)
/// </summary>
public class RabbitMqTransport : ITransport
{
    private const string ExchangeName = "demo.bus";
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly List<string> _consumerTags = new();

    public RabbitMqTransport(string hostName = "localhost")
    {
        var factory = new ConnectionFactory { HostName = hostName, DispatchConsumersAsync = false };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: false, autoDelete: false);
    }

    public void Publish(string routingKey, string jsonPayload)
    {
        var body = Encoding.UTF8.GetBytes(jsonPayload);
        _channel.BasicPublish(ExchangeName, routingKey, basicProperties: null, body: body);
    }

    public IDisposable Subscribe(string routingKey, Action<string> onMessage)
    {
        var queueName = _channel.QueueDeclare().QueueName; // exclusive, auto-delete anonymous queue
        _channel.QueueBind(queueName, ExchangeName, routingKey);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            try { onMessage(json); }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[RabbitMqTransport] handler error on '{routingKey}': {ex.Message}");
            }
        };
        var tag = _channel.BasicConsume(queueName, autoAck: true, consumer: consumer);
        _consumerTags.Add(tag);

        return new Subscription(() =>
        {
            try { _channel.BasicCancel(tag); } catch { /* channel may already be closed */ }
        });
    }

    public void Dispose()
    {
        _channel.Close();
        _connection.Close();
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
