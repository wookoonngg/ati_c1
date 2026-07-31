using System.Text.Json;
using Demo.Contracts.Models;

namespace Demo.EquipmentController.Alarm;

/// <summary>
/// 보고서의 [C1] Alarm Code Matching Flow 축소 구현.
/// Module -> Category -> Message 순으로 분석하여 Code 매칭, 실패 시 자동 분류(NON000 / Category+001).
/// </summary>
public class AlarmManager
{
    private readonly List<AlarmDefinition> _definitions;

    public AlarmManager(string alarmsJsonPath)
    {
        var json = File.ReadAllText(alarmsJsonPath);
        _definitions = JsonSerializer.Deserialize<List<AlarmDefinition>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<AlarmDefinition>();
    }

    public AlarmInfo Match(string module, string category, string message)
    {
        // 1) Module 분석
        var moduleAlarms = _definitions.Where(d => d.Module.Equals(module, StringComparison.OrdinalIgnoreCase)).ToList();
        if (moduleAlarms.Count == 0)
        {
            return Fallback(module, category, message, $"{module}+NON000", alid: 9000);
        }

        // 2) Category 분석
        var categoryAlarms = moduleAlarms.Where(d => d.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
        if (categoryAlarms.Count == 0)
        {
            return Fallback(module, category, message, $"{module}+{category}+001", alid: 9001);
        }

        // 3) Message 분석 (부분 문자열 매칭)
        var matched = categoryAlarms.FirstOrDefault(d =>
            message.Contains(d.MessageContains, StringComparison.OrdinalIgnoreCase));

        if (matched is null)
        {
            return Fallback(module, category, message, $"{module}+{category}+001", alid: 9001);
        }

        Console.WriteLine($"  [AlarmManager] Match OK: {matched.Code} (ALID={matched.Alid})");
        return new AlarmInfo
        {
            Module = module,
            Category = category,
            Message = message,
            Code = matched.Code,
            Alid = matched.Alid
        };
    }

    private static AlarmInfo Fallback(string module, string category, string message, string code, int alid)
    {
        Console.WriteLine($"  [AlarmManager] 매칭 실패 -> 자동 분류: {code}");
        return new AlarmInfo { Module = module, Category = category, Message = message, Code = code, Alid = alid };
    }
}
