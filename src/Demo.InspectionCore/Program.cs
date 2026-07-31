using Demo.InspectionCore;
using Demo.Messaging;

Console.WriteLine("=== Demo.InspectionCore (C1 컨셉 데모 - ICS 역할, 별도 프로세스) ===");
Console.WriteLine($"PID: {Environment.ProcessId}\n");

var transport = TransportFactory.Create();
Console.WriteLine($"전송 계층: {transport.GetType().Name}");

int? crashAfter = int.TryParse(Environment.GetEnvironmentVariable("DEMO_CRASH_AFTER"), out var n) ? n : null;
if (crashAfter.HasValue)
    Console.WriteLine($"[데모 설정] {crashAfter}건 처리 후 강제 크래시 -> Supervisor 재기동 테스트");

using var worker = new InspectionWorker(transport, crashAfter);

Console.WriteLine("inspection.command 대기 중... (Ctrl+C 로 종료)\n");
await Task.Delay(Timeout.Infinite);
