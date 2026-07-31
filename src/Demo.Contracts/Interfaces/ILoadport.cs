using Demo.Contracts.Models;

namespace Demo.Contracts.Interfaces;

/// <summary>
/// LP(Loadport) 공통 인터페이스. 웨이퍼 연속 투입(WIND) 시나리오에서 캐리어 단위로 웨이퍼를 공급한다.
/// </summary>
public interface ILoadport
{
    string Id { get; }
    Task<WaferInfo?> GetNextWaferAsync();
    bool HasMoreWafers { get; }
}
