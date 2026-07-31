namespace Demo.Contracts.Models;

/// <summary>
/// Root(EquipmentController) -> ICS(InspectionCore) 로 보내는 검사 요청.
/// 보고서의 InspectionCore.Contract(D2DParameter 등) Single Source of Truth 개념을 축소.
/// </summary>
public class InspectionJob
{
    public string MessageId { get; set; } = Guid.NewGuid().ToString("N");
    public string WaferId { get; set; } = string.Empty;

    /// <summary>이미지 크기 (정사각형 가정, 데모용으로 32~128 권장)</summary>
    public int ImageSize { get; set; } = 64;

    /// <summary>D2D 비교용 타일 크기</summary>
    public int TileSize { get; set; } = 8;

    /// <summary>결함 판정 민감도 (그레이값 차이 임계값)</summary>
    public int Sensitivity { get; set; } = 25;

    /// <summary>재현성 있는 데모를 위한 랜덤 시드 (0이면 매번 랜덤)</summary>
    public int RandomSeed { get; set; }
}

public class DefectPoint
{
    public int TileX { get; set; }
    public int TileY { get; set; }
    public int Score { get; set; }
}

/// <summary>ICS -> Root 로 돌아오는 검사 결과 (evt.result.* 에 대응)</summary>
public class InspectionResult
{
    public string CorrelationId { get; set; } = string.Empty;
    public string WaferId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int DefectCount { get; set; }
    public List<DefectPoint> Defects { get; set; } = new();
    public double ElapsedMs { get; set; }
    public string? ErrorMessage { get; set; }
}
