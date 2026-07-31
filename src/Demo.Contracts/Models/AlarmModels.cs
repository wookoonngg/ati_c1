namespace Demo.Contracts.Models;

/// <summary>
/// 알람 정의 한 건. alarms.json 에서 로드.
/// 보고서의 "Module -> Category -> Message 순으로 분석하여 Code 매칭" 구조를 그대로 축소 구현.
/// </summary>
public class AlarmDefinition
{
    public string Module { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string MessageContains { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Alid { get; set; }
}

/// <summary>매칭이 끝난 실제 알람 이벤트</summary>
public class AlarmInfo
{
    public string Module { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Alid { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
