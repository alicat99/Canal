# 시뮬레이션 기반

## 1. 기능 검증 방법

EditMode 테스트에서 `Canel.Game.Simulation.Tests`를 실행한다.

- `SimulationClockTests`는 프레임 시간이 고정 tick으로 누적되는지, 일시정지가
  미처리 시간을 보존하는지, 배속이 경과 시간에 적용되는지와 다중 tick 이벤트가
  각 시스템 실행 직후의 중간 상태를 전달하는지 검증한다.
- `DefinitionCatalogTests`는 타입이 있는 정의 ID로 데이터 정의를 조회하는지
  검증한다.

Scene에서 확인하려면 `SimulationSettings` 에셋을 생성하고 빈 `GameObject`에
`SimulationRunner`를 추가한 뒤 에셋을 연결한다. Play Mode에서 `Clock.TickCount`가
설정한 tick 간격으로 증가해야 한다. `SetPaused(true)` 동안 tick이 멈추고,
`SetFastMode(true)`에서는 `fast_speed` 배율로 진행되어야 한다.

## 2. 기능 사용법

시뮬레이션 규칙은 `ISimulationSystem`으로 구현하고 실행 순서대로
`SimulationClock`에 전달한다.

```csharp
var systems = new List<ISimulationSystem> { production, movement };
var clock = new SimulationClock(0.1f, systems);
clock.Advance(frame_seconds);
```

UI는 `Clock.TickSeconds`를 사용해 남은 tick을 표시 시간으로 변환할 수 있다.
한 프레임에 여러 tick이 실행될 수 있는 표현 계층은 `Ticked` 이벤트를 구독하면
각 tick의 시스템 실행 직후 상태를 순서대로 받을 수 있다.

게임 데이터 정의는 `IDefinition`을 구현하고 `DefinitionCatalog<T>`에 등록한다.
중복 ID는 등록 시 즉시 예외가 발생한다.

```csharp
var items = new DefinitionCatalog<ItemDefinition>(item_definitions);
var copper = items[new DefinitionId("copper")];
```

Unity Scene에서는 `SimulationRunner.Initialize`에 시스템 목록을 전달한다. Runner는
`Time.unscaledDeltaTime`만 시뮬레이션 계층으로 전달하므로 Unity의 `timeScale`과
독립적으로 일시정지와 배속을 제어한다. 다른 컴포넌트의 `Awake`에서 먼저
`Initialize`해도 Runner의 기본 빈 시스템 초기화가 해당 구성을 덮어쓰지 않는다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `DefinitionId.cs` | 데이터 정의를 식별하는 값 타입 |
| `IDefinition.cs` | 카탈로그에 등록 가능한 정의 계약 |
| `DefinitionCatalog.cs` | 정의 ID별 데이터 조회와 중복 검증 |
| `ISimulationSystem.cs` | 고정 tick 시스템 계약 |
| `SimulationClock.cs` | 시간 누적, 일시정지, 배속, 시스템 실행과 tick별 이벤트 소유 |
| `SimulationSettings.cs` | tick 간격과 사용자 배속 프리셋을 저장하는 에셋 |
| `SimulationRunner.cs` | Unity 프레임 시간을 순수 시계에 전달하고 tick 이벤트 중계 |
| `Tests/SimulationClockTests.cs` | 고정 tick, 일시정지와 배속 검증 |
| `Tests/DefinitionCatalogTests.cs` | 정의 등록과 조회 검증 |

`Canel.Game.Simulation`은 다른 게임 기능에 의존하지 않는다. 이후 기능은 이
어셈블리의 tick 계약과 정의 카탈로그를 사용하되, 시뮬레이션은 Scene 없이
실행할 수 있어야 한다.
