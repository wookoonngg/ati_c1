using Demo.Contracts.Interfaces;
using Demo.EquipmentController.Alarm;
using Demo.EquipmentController.Gem;
using Demo.EquipmentController.Handling;
using Demo.HardwareLayer.Bootstrap;
using Demo.HardwareLayer.Devices;
using Demo.Messaging;

Console.WriteLine("=== Demo.EquipmentController (C1 컨셉 데모 - Oura/EFEM 역할) ===\n");

// devices.json 경로: 커맨드라인 인자로 devices.remote.json 등 다른 설정을 넘길 수 있다.
// 사용 예) dotnet run -- devices.remote.json   (RemoteRpc 모드로 Demo.MachineAgent와 실제 통신)
var devicesPath = args.Length > 0 ? args[0] : "devices.json";
if (!Path.IsPathRooted(devicesPath))
    devicesPath = Path.Combine(AppContext.BaseDirectory, devicesPath);
Console.WriteLine($"디바이스 설정 파일: {devicesPath}");

var transport = TransportFactory.Create();
Console.WriteLine($"전송 계층: {transport.GetType().Name} (DEMO_TRANSPORT 환경변수로 전환 가능)\n");

var bootstrap = new HardwareBootstrap(transport);
var deviceConfigs = HardwareBootstrap.LoadDevices(devicesPath);

const string myId = "EquipmentController";
var axis = (IAxis)bootstrap.CreateProxy(deviceConfigs.First(d => d.Id == "AlignerAxis"), myId);
var camera = (ICamera)bootstrap.CreateProxy(deviceConfigs.First(d => d.Id == "WaferCamera"), myId);

var gem = new GemManager();
var alarmManager = new AlarmManager(Path.Combine(AppContext.BaseDirectory, "alarms.json"));
var scheduler = new Scheduler(axis, camera, gem, alarmManager, transport);
var handler = new Handler(scheduler);

// WIND 시나리오: 2개 캐리어 연속 투입 (LP1 마지막 웨이퍼 -> LP2 첫 웨이퍼로 이어짐)
var loadports = new List<MockLoadport>
{
    new("LP1", "CARRIER-A", waferCount: 3),
    new("LP2", "CARRIER-B", waferCount: 2),
};

await handler.RunAsync(loadports);

Console.WriteLine("\n=== 데모 종료 ===");
