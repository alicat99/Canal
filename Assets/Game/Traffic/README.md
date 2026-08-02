# 교통 병목

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Traffic.Tests`를 실행한다.

같은 호선의 선박 세 척을 불균등한 간격으로 배치하면 기본 설정에서 각 선박의
배율이 `0.92..1.08` 안에서 조정되고, 400 tick 뒤 최대 간격 오차가 초기의
절반보다 작아지는지 검증한다. 반복 타일은 물리 타일 좌표가 아니라 호선
타일열의 각 순번을 별도 진행 위치로 취급한다. 별도 `TrafficSettings`를 전달하면
교행과 간격 보정 배율이 그 값으로 바뀌는지도 검증한다.
`EnableRouteSpacing`을 끈 설정에서는 불균등하게 놓인 같은 속력 선박도 평상시
속도 배율 `1`을 유지하는지 검증한다.

- 정박 선박이 움직이지 않고 해당 정박 타일로 진입하려는 선박을 막는지 검증한다.
- 같은 방향의 빠른 뒤 선박이 느린 앞 선박 속도에 맞춰 추종하는지 검증한다.
- 서로 반대 방향으로 같은 구간을 통과하는 선박이 0.1배 속도를 사용하는지
  검증한다. 이동 진행도가 다른 두 선박은 한쪽만 타일 경계를 넘을 수 있는
  tick에 서로의 타일을 공유하지 않고, 양쪽이 함께 진입할 수 있을 때만
  위치를 교환하는지도 함께 검증한다. 이때 기다리는 선박도 교행 상태를
  유지해 양쪽 선박의 경고 점멸이 동일한 구간 동안 표시된다.
- 합류 타일의 승인 방향이 호출마다 라운드 로빈으로 교대하는지 검증한다.
- 시스템 생성 뒤 목록에 추가한 선박도 다음 tick부터 이동·상태 계산에
  참여하고 제거된 선박의 정박·상태 기록이 정리되는지 검증한다.
- 새 호선까지 연결 경로가 없는 선박이 `RouteUnreachable` 상태와 0배 속력으로
  현재 타일 점유를 유지하는지 검증한다.
- 삭제된 호선에서 분리된 선박이 `Unassigned` 상태와 0배 속력으로 현재 타일
  점유를 유지하는지 검증한다.

Scene 없이 `GridMapState`, `VesselState`와 `TrafficSystem`만으로 실행한다. 매 tick
뒤 `GridMapState.GetVessel`로 실제 점유 결과를 확인할 수 있다.

## 2. 기능 사용법

교통 시스템은 선박 이동을 직접 소유하므로 교통을 적용할 때
`VesselMovementSystem`을 같은 시뮬레이션에 함께 등록하지 않는다.

```csharp
var docking = new DockingRegistry();
var merges = new MergeRoundRobin();
var settings = new TrafficSettings(0.1f, 0.025f, 0.92f, 1.08f, false);
var traffic = new TrafficSystem(map, vessels, docking, merges, settings);
var clock = new SimulationClock(0.1f, new ISimulationSystem[] { traffic });
```

선박이 항구 작업을 시작할 때 `DockingRegistry.Dock`을 호출하고 작업이 끝나면
`Undock`한다. 화면 표시에서는 `TrafficSystem.GetStatus`와
`GetSpeedMultiplier`를 사용한다. `RouteUnreachable`은 호선 접근 실패로
정지한 상태이며 다른 선박에게는 현재 타일을 계속 점유한 것으로 처리된다.
`Unassigned`도 같은 점유 규칙을 사용하지만 다시 배정할 호선 자체가 없는
상태를 뜻한다.
`EnableRouteSpacing`이 참이면 같은 호선의 정상 운항 선박은 목표 등간격을 향해
기본 속도의
`Settings.MinimumSpacingSpeedMultiplier..MaximumSpacingSpeedMultiplier` 범위에서
자동 조정된다. 정박과 호선 접근 중인 선박은 간격 계산에서 제외되며, 교행과
점유 판정은 이 기본 보정보다 우선한다.
설정을 생략한 생성자는 `TrafficSettings.Default`를 사용한다. Prototype은
`Resources/PrototypeTrafficSettings.asset`을 로드하므로 Inspector에서 교행
감속과 간격 반응·상하한을 수정할 수 있다. 현재 프로토타입은
`Enable Route Spacing`을 꺼 평상시 같은 속력 선박의 속도를 보정하지 않는다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `TrafficStatus.cs` | 이동, 추종, 감속, 대기, 접근 불가와 무소속 상태 구분 |
| `DockingRegistry.cs` | 정박 선박과 정박 타일의 배타적 점유 상태 소유 및 제거된 선박 점유 정리 |
| `MergeRoundRobin.cs` | 합류 타일별 마지막 승인 방향과 다음 방향 선택 |
| `TrafficSettings.cs` | 교행 감속과 선택 가능한 등간격 반응·상하한의 순수 시뮬레이션 설정 |
| `TrafficSettingsAsset.cs` | TrafficSettings Unity 저작 에셋 |
| `TrafficSystem.cs` | 동적 선박 목록의 호선 간격 보정·추종·교행·합류·점유 결정을 계산하고 선박 이동 실행 |
| `Tests/TrafficSystemTests.cs` | 필수 교통 병목 규칙 검증 |

의존 방향은 `Traffic → Routes/GridMap/Simulation`이다. 교통 상태는 선박이나
Unity 표현 객체에 저장하지 않고 `TrafficSystem`이 소유하며, 계산이 끝난 뒤
격자 맵의 선박 점유 레이어를 갱신한다.
