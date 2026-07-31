using Demo.Contracts.Interfaces;

namespace Demo.HardwareLayer.Devices;

/// <summary>
/// 실제 모터 대신 위치값만 흉내내는 Mock 축.
/// HW 없이 개발/테스트하는 "Mock 모드"의 실행 주체이자,
/// RemoteRpc 모드에서는 이 클래스의 인스턴스가 Demo.MachineAgent 프로세스 쪽에 실제로 떠 있는다.
/// </summary>
public class MockAxis : IAxis
{
    private readonly string _name;
    public int CurrentPosition { get; private set; }

    public MockAxis(string name) => _name = name;

    public async Task<int> MoveAsync(int targetPosition)
    {
        Console.WriteLine($"  [MockAxis:{_name}] Move {CurrentPosition} -> {targetPosition}");
        await Task.Delay(80); // 실제 모터 이동 지연 흉내
        CurrentPosition = targetPosition;
        return CurrentPosition;
    }

    public async Task HomeAsync()
    {
        Console.WriteLine($"  [MockAxis:{_name}] Homing...");
        await Task.Delay(100);
        CurrentPosition = 0;
    }
}
