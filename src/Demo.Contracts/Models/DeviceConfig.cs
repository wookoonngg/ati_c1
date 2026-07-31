namespace Demo.Contracts.Models;

/// <summary>
/// 하드웨어 실행 모드. 보고서의 "3-Mode 런타임" 개념 그대로 축소 구현.
/// Mock     : 인프로세스 시뮬레이터 (HW 없이 개발/테스트)
/// Plugin   : 로컬 벤더 SDK 직접 로드 (이 데모에서는 자리만 잡아두고 미구현 - 실제 Sapera SDK 연동 지점)
/// RemoteRpc: RPC(메시지 브로커)를 통해 별도 프로세스(Machine Agent)의 실제 객체를 원격 호출
/// </summary>
public enum HardwareMode
{
    Mock,
    Plugin,
    RemoteRpc
}

/// <summary>
/// devices.json 한 줄에 대응하는 디바이스 정의.
/// HardwareBootstrap.LoadDevices() 가 이 목록을 읽어 CreateProxies() 로 실제 인스턴스/프록시를 만든다.
/// </summary>
public class DeviceConfig
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Axis, Camera, Loadport 등 인터페이스 카테고리</summary>
    public string DeviceType { get; set; } = string.Empty;

    public HardwareMode Mode { get; set; } = HardwareMode.Mock;

    /// <summary>RemoteRpc 모드일 때 이 디바이스를 실제로 들고 있는 Machine Agent의 서버 ID</summary>
    public string? ServerId { get; set; }
}
