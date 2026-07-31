using System.Reflection;
using System.Text.Json;
using Demo.Contracts.Models;
using Demo.Messaging;

namespace Demo.HardwareLayer.Rpc;

/// <summary>
/// Machine Agent 쪽(서버)에서 도는 RPC 디스패처.
/// 보고서의 RemoteCommandAgent: "JSON 역직렬화 -> Reflection으로 정확한 메서드 선택 -> Invoke -> 결과 반환" 을 그대로 구현.
///
/// hw.command 토픽을 구독하다가, ParameterTypes 필드로 오버로드 메서드까지 구분해서 실제 디바이스 인스턴스의
/// 메서드를 리플렉션으로 호출하고, 결과를 hw.event 토픽에 CorrelationId와 함께 되돌려준다.
/// </summary>
public class RpcDispatchAgent : IDisposable
{
    private readonly ITransport _transport;
    private readonly string _agentId;
    private readonly Dictionary<string, object> _devices = new();
    private readonly IDisposable _subscription;

    public RpcDispatchAgent(ITransport transport, string agentId)
    {
        _transport = transport;
        _agentId = agentId;
        _subscription = _transport.Subscribe("hw.command", OnCommandReceived);
    }

    /// <summary>실제 디바이스 인스턴스를 deviceId로 등록. RPC 호출 시 DestinationId로 이 인스턴스를 찾는다.</summary>
    public void RegisterDevice(string deviceId, object instance) => _devices[deviceId] = instance;

    private void OnCommandReceived(string json)
    {
        var command = JsonSerializer.Deserialize<ModuleCommand>(json);
        if (command is null || command.TargetAgentId != _agentId) return;
        if (string.IsNullOrEmpty(command.MethodName)) return;

        _ = HandleAsync(command); // fire-and-forget, 결과는 이벤트로 비동기 회신
    }

    private async Task HandleAsync(ModuleCommand command)
    {
        var evt = new ModuleEvent
        {
            CorrelationId = command.MessageId,
            SourceId = _agentId,
            DestinationId = command.SourceId,
            EventType = "RPC_RESULT"
        };

        try
        {
            if (!_devices.TryGetValue(command.DestinationId, out var target))
                throw new InvalidOperationException($"Unknown device '{command.DestinationId}' on agent '{_agentId}'");

            var paramTypes = command.ParameterTypes.Select(ResolveType).ToArray();

            var method = target.GetType().GetMethod(command.MethodName!, paramTypes)
                         ?? throw new MissingMethodException(target.GetType().Name, command.MethodName);

            var args = DeserializeArgs(command.ParametersJson, method.GetParameters());

            Console.WriteLine($"  [RpcDispatchAgent:{_agentId}] Invoke {target.GetType().Name}.{method.Name}(...)");
            var result = method.Invoke(target, args);

            // Task / Task<T> 언랩
            if (result is Task task)
            {
                await task.ConfigureAwait(false);
                var resultProperty = task.GetType().GetProperty("Result");
                var value = resultProperty?.GetValue(task);
                evt.ResultJson = value is null ? null : JsonSerializer.Serialize(value, value.GetType());
            }

            evt.IsError = false;
        }
        catch (Exception ex)
        {
            evt.IsError = true;
            evt.ErrorMessage = ex.InnerException?.Message ?? ex.Message;
        }

        _transport.Publish("hw.event", JsonSerializer.Serialize(evt));
    }

    private static Type ResolveType(string typeName) =>
        Type.GetType(typeName) ?? throw new TypeLoadException($"Cannot resolve type '{typeName}'");

    private static object?[] DeserializeArgs(string? parametersJson, ParameterInfo[] parameters)
    {
        if (string.IsNullOrEmpty(parametersJson) || parameters.Length == 0)
            return Array.Empty<object?>();

        using var doc = JsonDocument.Parse(parametersJson);
        var array = doc.RootElement;
        var args = new object?[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            args[i] = JsonSerializer.Deserialize(array[i].GetRawText(), parameters[i].ParameterType);
        }
        return args;
    }

    public void Dispose() => _subscription.Dispose();
}
