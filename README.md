# WaferC1Demo

반도체 웨이퍼 검사장비(SEMI 장비) 소프트웨어의 **아키텍처 패턴**을 학습/포트폴리오 목적으로 재구현한
미니 데모 프로젝트입니다. 특정 회사의 실제 소스코드나 내부 클래스명을 그대로 옮긴 것이 아니라,
업계에서 흔히 쓰이는 다음 3가지 설계 아이디어를 처음부터 새로 짜서 시연합니다.

1. **HW 통신 프레임워크** — 벤더 종속 코드를 애플리케이션에서 분리하고, RPC 프록시로 "로컬 함수처럼" HW를 호출
2. **검사 프로세스 분리** — 검사 엔진을 별도 프로세스로 떼어내 크래시가 나도 전체 시스템이 죽지 않게 함 (Recovery)
3. **설비 제어(EFEM) 로직** — GEM 스타일 이벤트/알람 매핑, Handler/Scheduler 역할 분리, 연속 웨이퍼 투입

> Sapera(Teledyne DALSA) 카메라 SDK는 라이선스가 있는 사내 자산이라 이 저장소에는 포함하지 않았습니다.
> 대신 `ICamera` 인터페이스 뒤에 `MockCamera`(랜덤 그레이스케일 이미지 생성기)를 꽂아뒀고, 실제 Sapera SDK로
> 교체하는 지점을 코드 주석(`Devices/MockCamera.cs`, `ICamera.cs`)에 명시해뒀습니다.

## 아키텍처

```
Demo.EquipmentController (EFEM/Oura 역할)
 ├─ GemManager        : Module -> CEID/SVID 매핑, Host로 이벤트 Send
 ├─ AlarmManager       : Module -> Category -> Message 순 매칭, 실패 시 자동분류
 ├─ Handler / Scheduler: 시스템 제어 / 웨이퍼 반송(WIND 연속투입) 역할 분리
 └─ IAxis / ICamera 를 HardwareBootstrap으로 생성 (Mock 또는 RemoteRpc)
        │
        │  ITransport (InMemory 기본 / RabbitMQ 선택)
        ▼
Demo.MachineAgent (HW 에이전트, 별도 프로세스)
 └─ RpcDispatchAgent 가 hw.command 수신 -> 리플렉션으로 실제 MockAxis/MockCamera 호출 -> hw.event 응답

Demo.EquipmentController --inspection.command--> Demo.InspectionCore (ICS 역할, 별도 프로세스)
                                                   └─ D2DInspector: 타일 기반 Diff 결함검출
                                                   └─ Idempotency / 단일처리 Lock / Heartbeat
                          <--inspection.event-----

Demo.Supervisor : InspectionCore 프로세스를 감시, 비정상 종료 시 지수 백오프로 재기동
```

## 보고서 개념 ↔ 데모 코드 매핑

| 원본 아이디어 | 데모에서의 구현 |
|---|---|
| Machine Agent 분리, Module은 Interface DLL만 호출 | `Demo.HardwareLayer` (`RemoteInvokerProxy`, `RpcDispatchAgent`) |
| 3-Mode 런타임 (Mock/Plugin/RemoteRpc) | `HardwareBootstrap.CreateProxy()` + `config/devices.json` |
| RabbitMQ 기반 cmd.*/evt.* 라우팅 | `ITransport` (`InMemoryTransport` 기본, `RabbitMqTransport` 선택) |
| ICS 프로세스 분리 + Recovery(감시/재시도) | `Demo.InspectionCore` + `Demo.Supervisor` |
| Idempotency(message_id), 1 Wafer 단일처리 | `InspectionWorker` (`_processedMessageIds`, `SemaphoreSlim`) |
| GEM Module→CEID 매핑 | `GemManager` |
| Alarm Module→Category→Message 매칭 + fallback | `AlarmManager` |
| WIND 웨이퍼 연속 투입 | `Scheduler.RunCarriersAsync` (LP1 마지막 웨이퍼 -> LP2 첫 웨이퍼) |
| D2D 결함검출 | `D2DInspector` (타일 단위 밝기 diff, 단순화 버전) |

## 실행 방법 — 시나리오 1: 빠른 단일 프로세스 데모 (설치 필요 없음)

`config/devices.json`이 기본적으로 `Mode: Mock`이라 브로커/에이전트 없이 컨트롤러 하나만 실행하면 됩니다.

```bash
cd src/Demo.EquipmentController
dotnet run
```

콘솔에 캐리어 2개(웨이퍼 5장) 반송 -> Align -> Grab -> (인메모리로) InspectionCore 없이 동작시키려면
아래 시나리오 2에서 InspectionCore도 같이 띄워야 검사 결과까지 나옵니다. 최소 구성으로는:

```bash
# 터미널 1
cd src/Demo.InspectionCore
dotnet run

# 터미널 2 (같은 컴퓨터, DEMO_TRANSPORT를 지정하지 않으면 각자 프로세스 안의 InMemoryTransport라
# 서로 통신이 안 됩니다 -> 이 시나리오는 반드시 RabbitMQ가 필요합니다. 아래 시나리오 2를 참고하세요)
```

> **주의**: `InMemoryTransport`는 "같은 .NET 프로세스" 안에서만 pub/sub이 동작합니다.
> `EquipmentController.exe`와 `InspectionCore.exe`처럼 서로 다른 프로세스가 진짜로 통신하려면
> 반드시 시나리오 2(RabbitMQ)를 사용하세요.

## 실행 방법 — 시나리오 2: 진짜 멀티프로세스 데모 (RabbitMQ 사용, 추천)

전체 아키텍처(프로세스 분리, RPC, Recovery)를 제대로 보여주려면 이 시나리오를 쓰세요.

```bash
# 0) RabbitMQ 브로커 실행 (Docker)
docker run -d --hostname demo-rabbit --name demo-rabbit \
  -p 5672:5672 -p 15672:15672 rabbitmq:3-management

# 1) RabbitMQ.Client 패키지 추가 + 빌드 (레포 루트에서)
dotnet add src/Demo.Messaging/Demo.Messaging.csproj package RabbitMQ.Client
dotnet build WaferC1Demo.sln -p:UseRabbitMq=true

# 2) 환경변수로 전송 계층을 RabbitMQ로 전환 (모든 터미널에 동일하게 설정)
#    Windows PowerShell: $env:DEMO_TRANSPORT="rabbitmq"
#    bash: export DEMO_TRANSPORT=rabbitmq
export DEMO_TRANSPORT=rabbitmq

# 3) 터미널 1 - Machine Agent (HW 에이전트)
cd src/Demo.MachineAgent && dotnet run

# 4) 터미널 2 - Inspection Core (검사 엔진, 크래시 시연하려면 DEMO_CRASH_AFTER=3 추가)
cd src/Demo.InspectionCore && DEMO_CRASH_AFTER=3 dotnet run

# 5) 터미널 3 - Supervisor (InspectionCore 감시/재기동)
cd src/Demo.Supervisor && dotnet run

# 6) 터미널 4 - EquipmentController (RemoteRpc 모드로 실행: devices.remote.json 사용)
cd src/Demo.EquipmentController && dotnet run -- devices.remote.json
```

이렇게 하면:
- Controller가 웨이퍼를 반송하며 **RPC로 MachineAgent의 실제 축/카메라를 원격 호출**
- 각 웨이퍼마다 **별도 프로세스인 InspectionCore**에 검사를 요청하고 결과를 받음
- `DEMO_CRASH_AFTER=3`을 주면 3번째 검사 후 InspectionCore가 일부러 죽고, **Supervisor가 감지해서 자동 재기동**
- RabbitMQ 관리 콘솔(`http://localhost:15672`, guest/guest)에서 실제 큐/메시지 흐름을 눈으로 확인 가능

## 개발 환경

- Visual Studio 2022 (.NET 8 SDK)
- VS2019에서 열려면 `TargetFramework`를 `net8.0` 대신 `net6.0`/`netcoreapp3.1`로 낮추고
  최신 C# 문법(top-level statements 일부, `required` 등)을 조정해야 합니다.
- 실제 Sapera 카메라 사용 시: `Demo.Contracts/Interfaces/ICamera.cs`의 주석대로 `SaperaCamera : ICamera`
  구현체를 추가하고 `HardwareBootstrap.CreateMockInstance`/`CreateRemoteProxy` 옆에 `"Plugin"` 모드
  분기를 채우면 됩니다.

## 라이선스 / 주의사항

이 코드는 학습·포트폴리오용으로 새로 작성한 것으로, 특정 회사의 사내 소스코드를 포함하지 않습니다.
실제 현업 프로젝트의 클래스명, 통신 프로토콜 세부사항, 알고리즘 파라미터는 포함되어 있지 않습니다.
