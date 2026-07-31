using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using Demo.Contracts.Models;
using Demo.Messaging;

namespace Demo.HardwareLayer.Rpc;

/// <summary>
/// 보고서의 RemoteInvokerTap / DispatchProxy 패턴을 그대로 구현한 클라이언트 측 RPC 프록시.
///
/// 사용하는 쪽(예: Scheduler)은 IAxis axis = RemoteInvokerProxy.Create&lt;IAxis&gt;(transport, "MyAxis", "AgentA");
/// 로 프록시를 받아서 axis.MoveAsync(100) 처럼 "로컬 함수처럼" 호출한다.
/// 실제로는 이 호출이 가로채져 JSON으로 직렬화 -> hw.command 발행 -> hw.event 응답 대기 -> 역직렬화 순으로 처리된다.
///
/// 핵심 안전장치(RPC Guard): Agent가 응답하지 않으면 무한 대기하지 않고 타임아웃으로 예외를 던져
/// 호출자가 "얼어붙지" 않도록 한다 (보고서의 "미연결 시 즉각 호출 차단 -> 프리징 방지"에 대응).
/// </summary>
public class RemoteInvokerProxy : DispatchProxy
{
    private ITransport _transport = null!;
    private string _sourceId = null!;
    private string _destinationId = null!; // 디바이스 ID
    private string _agentId = null!;       // 그 디바이스를 들고 있는 Machine Agent 프로세스 ID
    private TimeSpan _timeout;
    private IDisposable? _replySubscription;

    private readonly ConcurrentDictionary<string, TaskCompletionSource<ModuleEvent>> _pending = new();

    public static T Create<T>(ITransport transport, string sourceId, string destinationId, string agentId, TimeSpan? timeout = null)
        where T : class
    {
        object proxy = Create<T, RemoteInvokerProxy>();
        var self = (RemoteInvokerProxy)proxy;
        self._transport = transport;
        self._sourceId = sourceId;
        self._destinationId = destinationId;
        self._agentId = agentId;
        self._timeout = timeout ?? TimeSpan.FromSeconds(5);
        self._replySubscription = transport.Subscribe("hw.event", self.OnEventReceived);
        return (T)proxy;
    }

    private void OnEventReceived(string json)
    {
        var evt = JsonSerializer.Deserialize<ModuleEvent>(json);
        if (evt?.CorrelationId is null) return;
        if (_pending.TryRemove(evt.CorrelationId, out var tcs))
            tcs.TrySetResult(evt);
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod is null) throw new InvalidOperationException("targetMethod is null");

        var returnType = targetMethod.ReturnType;

        if (returnType == typeof(Task))
            return InvokeVoidAsync(targetMethod, args);

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            var resultType = returnType.GetGenericArguments()[0];
            var genericHelper = typeof(RemoteInvokerProxy)
                .GetMethod(nameof(InvokeResultAsync), BindingFlags.Instance | BindingFlags.NonPublic)!
                .MakeGenericMethod(resultType);
            return genericHelper.Invoke(this, new object?[] { targetMethod, args });
        }

        throw new NotSupportedException(
            $"RemoteInvokerProxy는 Task 또는 Task<T>를 반환하는 비동기 메서드만 지원합니다: {targetMethod.Name}");
    }

    private async Task InvokeVoidAsync(MethodInfo targetMethod, object?[]? args)
    {
        await SendAndWaitAsync(targetMethod, args).ConfigureAwait(false);
    }

    // 리플렉션으로 호출되는 제네릭 헬퍼 (Invoke()에서 MakeGenericMethod로 사용)
    private async Task<TResult> InvokeResultAsync<TResult>(MethodInfo targetMethod, object?[]? args)
    {
        var evt = await SendAndWaitAsync(targetMethod, args).ConfigureAwait(false);
        if (evt.ResultJson is null) return default!;
        return JsonSerializer.Deserialize<TResult>(evt.ResultJson)!;
    }

    private async Task<ModuleEvent> SendAndWaitAsync(MethodInfo targetMethod, object?[]? args)
    {
        args ??= Array.Empty<object?>();
        var parameters = targetMethod.GetParameters();

        var command = new ModuleCommand
        {
            SourceId = _sourceId,
            TargetAgentId = _agentId,
            DestinationId = _destinationId,
            Command = "RPC",
            MethodName = targetMethod.Name,
            ParameterTypes = parameters.Select(p => p.ParameterType.AssemblyQualifiedName!).ToList(),
            ParametersJson = JsonSerializer.Serialize(args)
        };

        var tcs = new TaskCompletionSource<ModuleEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[command.MessageId] = tcs;

        _transport.Publish("hw.command", JsonSerializer.Serialize(command));

        using var cts = new CancellationTokenSource(_timeout);
        await using var reg = cts.Token.Register(() =>
        {
            if (_pending.TryRemove(command.MessageId, out var pendingTcs))
            {
                pendingTcs.TrySetException(new TimeoutException(
                    $"RPC timeout: {_destinationId}.{targetMethod.Name} 응답이 {_timeout.TotalSeconds}s 내에 없었습니다. " +
                    "(RPC Guard: Machine Agent 미연결/응답없음)"));
            }
        });

        var evt = await tcs.Task.ConfigureAwait(false);
        if (evt.IsError) throw new InvalidOperationException($"Remote error: {evt.ErrorMessage}");
        return evt;
    }
}
