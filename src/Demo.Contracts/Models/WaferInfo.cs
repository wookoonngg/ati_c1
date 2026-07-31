namespace Demo.Contracts.Models;

/// <summary>
/// 웨이퍼 한 장에 대한 정보.
/// 실제 장비 SW의 InfoWafer / WaferTransferInfo 개념을 축소한 버전.
/// Module 간 통신 시 이 객체 전체가 아니라 필요한 필드만 뽑아 JSON 직렬화해서 보낸다.
/// </summary>
public class WaferInfo
{
    public string WaferId { get; set; } = string.Empty;
    public int SlotNo { get; set; }
    public int Size { get; set; } = 300; // mm
    public string Recipe { get; set; } = "DEFAULT_RECIPE";
    public string CarrierId { get; set; } = string.Empty;

    /// <summary>
    /// 연속 투입(WIND) 시나리오에서 "이 캐리어의 마지막 웨이퍼인지" 여부.
    /// 마지막 웨이퍼가 Aligner에 있을 때 다음 캐리어 첫 웨이퍼를 미리 투입하는 트리거로 사용.
    /// </summary>
    public bool IsLastInCarrier { get; set; }

    public override string ToString() => $"{WaferId}(Slot={SlotNo}, Carrier={CarrierId})";
}
