namespace Demo.Contracts.Interfaces;

/// <summary>
/// 모터/축 제어 공통 인터페이스.
/// 실제 프로젝트라면 벤더별(Mock/Sapera/기타) 구현체가 이 인터페이스 뒤에 숨는다.
/// Oura(Controller) 쪽 코드는 이 인터페이스만 알고, 실제로 어디서 실행되는지(같은 프로세스인지
/// RPC로 다른 프로세스에서 실행되는지)는 알 필요가 없다 -> 네트워크 투명성.
/// </summary>
public interface IAxis
{
    int CurrentPosition { get; }
    Task<int> MoveAsync(int targetPosition);
    Task HomeAsync();
}
