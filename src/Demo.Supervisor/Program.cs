using System.Diagnostics;

Console.WriteLine("=== Demo.Supervisor (C1 컨셉 데모 - Root의 감시/재시도(Backoff) 역할) ===");
Console.WriteLine("Demo.InspectionCore 프로세스를 감시하다가 죽으면 지수 백오프로 재기동합니다.\n");

// InspectionCore.csproj 경로를 찾는다: 인자 > 환경변수 > 표준 솔루션 레이아웃 추정 순으로 시도.
var projectPath = ResolveInspectionCoreProject();
Console.WriteLine($"대상 프로젝트: {projectPath}\n");

const int maxConsecutiveFailures = 5;
int consecutiveFailures = 0;

while (consecutiveFailures < maxConsecutiveFailures)
{
    Console.WriteLine($"[Supervisor] Demo.InspectionCore 시작 시도 (연속 실패 {consecutiveFailures}회)");

    var psi = new ProcessStartInfo
    {
        FileName = "dotnet",
        Arguments = $"run --project \"{projectPath}\" --no-launch-profile",
        UseShellExecute = false,
        RedirectStandardOutput = false,
        RedirectStandardError = false,
    };

    using var process = new Process { StartInfo = psi };
    var sw = Stopwatch.StartNew();

    try
    {
        process.Start();
        Console.WriteLine($"[Supervisor] 시작됨 (PID={process.Id})");
        await process.WaitForExitAsync();
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[Supervisor] 프로세스 시작 실패: {ex.Message}");
    }

    sw.Stop();
    var exitCode = process.HasExited ? process.ExitCode : -1;
    Console.WriteLine($"[Supervisor] InspectionCore 종료 감지 (ExitCode={exitCode}, 가동시간={sw.Elapsed:mm\\:ss})");

    // 정상 종료(0)는 재시도 카운터를 리셋, 비정상 종료는 누적시켜 백오프를 늘린다.
    if (exitCode == 0)
    {
        consecutiveFailures = 0;
    }
    else
    {
        consecutiveFailures++;
        var backoff = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, consecutiveFailures)));
        Console.WriteLine($"[Supervisor] 비정상 종료 -> {backoff.TotalSeconds:F0}초 후 재기동 (Backoff)");
        await Task.Delay(backoff);
    }
}

Console.Error.WriteLine($"[Supervisor] 연속 {maxConsecutiveFailures}회 실패 -> 재기동 중단. 수동 확인이 필요합니다.");

static string ResolveInspectionCoreProject()
{
    var fromEnv = Environment.GetEnvironmentVariable("DEMO_INSPECTIONCORE_PROJECT");
    if (!string.IsNullOrEmpty(fromEnv) && File.Exists(fromEnv))
        return fromEnv;

    // bin/Debug/net8.0 에서 3단계 위로 올라가면 src/Demo.Supervisor 이고,
    // 그 옆의 src/Demo.InspectionCore 폴더에 csproj가 있다는 표준 레이아웃을 가정한다.
    var candidate = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..",
        "Demo.InspectionCore", "Demo.InspectionCore.csproj"));

    if (File.Exists(candidate)) return candidate;

    throw new FileNotFoundException(
        "Demo.InspectionCore.csproj를 찾을 수 없습니다. " +
        "환경변수 DEMO_INSPECTIONCORE_PROJECT 에 전체 경로를 지정해서 실행하세요. " +
        $"(시도한 경로: {candidate})");
}
