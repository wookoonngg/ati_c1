using Demo.HardwareLayer.Devices;
using Demo.HardwareLayer.Rpc;
using Demo.Messaging;

Console.WriteLine("=== Demo.MachineAgent 시작 ===");
Console.WriteLine("(보고서의 Machine Agent 개념: Oura/EquipmentController와 물리적으로 분리된 프로세스에서");
Console.WriteLine(" 실제 HW(혹은 Mock)를 들고 있다가 RPC 명령을 받아 실행하고 결과만 돌려준다.)\n");

var transport = TransportFactory.Create();
Console.WriteLine($"전송 계층: {transport.GetType().Name}");

const string agentId = "MachineAgent-1";
using var dispatcher = new RpcDispatchAgent(transport, agentId);

// 이 프로세스가 실제로 "소유"하는 디바이스들. RemoteRpc 모드일 때 Controller 쪽은 이 인스턴스를
// 직접 참조하지 못하고 오직 RPC를 통해서만 조작할 수 있다.
dispatcher.RegisterDevice("AlignerAxis", new MockAxis("AlignerAxis"));
dispatcher.RegisterDevice("WaferCamera", new MockCamera());

Console.WriteLine($"[{agentId}] 디바이스 등록 완료: AlignerAxis, WaferCamera");
Console.WriteLine($"[{agentId}] hw.command 대기 중... (Ctrl+C 로 종료)");

// 프로세스가 죽지 않고 계속 명령을 받도록 대기
await Task.Delay(Timeout.Infinite);
