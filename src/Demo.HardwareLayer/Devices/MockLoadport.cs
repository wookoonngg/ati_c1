using Demo.Contracts.Interfaces;
using Demo.Contracts.Models;

namespace Demo.HardwareLayer.Devices;

/// <summary>
/// 캐리어 하나를 흉내내는 Mock Loadport. WaferCount 만큼의 웨이퍼를 순서대로 공급하고,
/// 마지막 웨이퍼에는 IsLastInCarrier = true 플래그를 세팅한다.
/// -> WIND(웨이퍼 연속 투입) 시나리오에서 "LP1의 마지막 Wafer가 Vision Load 시점에 LP2의 첫 Wafer를 Aligner에 Load"
///    하는 트리거로 사용됨.
/// </summary>
public class MockLoadport : ILoadport
{
    public string Id { get; }
    private readonly Queue<WaferInfo> _wafers;

    public bool HasMoreWafers => _wafers.Count > 0;

    public MockLoadport(string id, string carrierId, int waferCount)
    {
        Id = id;
        _wafers = new Queue<WaferInfo>();
        for (int slot = 1; slot <= waferCount; slot++)
        {
            _wafers.Enqueue(new WaferInfo
            {
                WaferId = $"{carrierId}-W{slot:D2}",
                SlotNo = slot,
                CarrierId = carrierId,
                IsLastInCarrier = slot == waferCount
            });
        }
    }

    public Task<WaferInfo?> GetNextWaferAsync()
    {
        return Task.FromResult(_wafers.Count > 0 ? _wafers.Dequeue() : null);
    }
}
