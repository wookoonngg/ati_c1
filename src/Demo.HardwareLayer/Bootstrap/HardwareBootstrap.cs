using System.Text.Json;
using Demo.Contracts.Interfaces;
using Demo.Contracts.Models;
using Demo.HardwareLayer.Devices;
using Demo.HardwareLayer.Rpc;
using Demo.Messaging;

namespace Demo.HardwareLayer.Bootstrap;

/// <summary>
/// 보고서의 "LoadDevices() → CreateProxies() → (Registrar)" 초기화 흐름을 그대로 축소 구현한 부트스트랩.
/// devices.json 설정만 바꾸면 코드 재빌드 없이 Mock/RemoteRpc 모드를 전환할 수 있다.
/// </summary>
public class HardwareBootstrap
{
    private readonly ITransport _transport;

    public HardwareBootstrap(ITransport transport) => _transport = transport;

    /// <summary>01. JSON 설정 파일에서 디바이스 목록을 로드</summary>
    public static List<DeviceConfig> LoadDevices(string jsonPath)
    {
        var json = File.ReadAllText(jsonPath);
        return JsonSerializer.Deserialize<List<DeviceConfig>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }) ?? new List<DeviceConfig>();
    }

    /// <summary>02. 모드별로 실제 객체(Mock) 또는 프록시(RemoteRpc)를 생성</summary>
    public object CreateProxy(DeviceConfig config, string localSourceId)
    {
        return config.Mode switch
        {
            HardwareMode.Mock => CreateMockInstance(config),

            HardwareMode.RemoteRpc => CreateRemoteProxy(config, localSourceId),

            HardwareMode.Plugin => throw new NotSupportedException(
                "Plugin 모드(로컬 벤더 SDK 직접 로드)는 이 데모에 미구현. " +
                "실제 환경에서는 여기서 Sapera SDK 등 벤더 DLL을 로드하는 구현체를 반환하면 된다."),

            _ => throw new NotSupportedException($"Unknown mode: {config.Mode}")
        };
    }

    private static object CreateMockInstance(DeviceConfig config) => config.DeviceType switch
    {
        "Axis" => new MockAxis(config.Id),
        "Camera" => new MockCamera(),
        _ => throw new NotSupportedException($"Unknown device type for Mock: {config.DeviceType}")
    };

    private object CreateRemoteProxy(DeviceConfig config, string localSourceId)
    {
        if (string.IsNullOrEmpty(config.ServerId))
            throw new InvalidOperationException($"Device '{config.Id}' is RemoteRpc mode but has no ServerId");

        return config.DeviceType switch
        {
            "Axis" => RemoteInvokerProxy.Create<IAxis>(_transport, localSourceId, config.Id, config.ServerId),
            "Camera" => RemoteInvokerProxy.Create<ICamera>(_transport, localSourceId, config.Id, config.ServerId),
            _ => throw new NotSupportedException($"Unknown device type for RemoteRpc: {config.DeviceType}")
        };
    }
}
