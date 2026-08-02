# 호선과 선박 이동

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Routes.Tests`를 실행한다.

- 직선 타일열이 양 끝점을 한 번씩만 방문하는 왕복 경로로 변환되는지 검증한다.
- 같은 타일이 경로에 반복되어도 서로 다른 경로 인덱스로 보존되는지 검증한다.
- 폐쇄 경로의 마지막 타일 다음에 첫 타일로 순환하는지 검증한다.
- 폐쇄 경로 길이가 출발 타일과 복귀 도착을 포함하고 반복 방문을 각각
  계산하는지 검증한다. 시작점에서 직선으로 4칸 떨어진 타일까지 왕복하는
  경로 길이는 9칸이다.
- 소수 단위 속도가 여러 tick에 걸쳐 누적되고 선박 적재량이 정의에서 생성되는지
  검증한다.
- 연속 화면 보간에 사용하는 누적 이동 거리가 실제 승인 이동량과 일치하고,
  호선 재배정 시 초기화되는지 검증한다.
- 열린 접근 경로를 끝까지 이동한 뒤 목표 호선의 지정 인덱스부터 순환하고,
  접근 불가 상태에서는 위치와 누적 이동 거리를 유지하는지 검증한다.

이 단계의 이동은 Scene 없이 검증한다. 교통 점유와 병목 속도는
`Canel.Game.Traffic` 기능에서 이동 전에 계산한다.

## 2. 기능 사용법

폐쇄 루프는 방문 순서대로 타일을 직접 지정한다. 직선 경로는 편도 타일을
`RoutePath.CreateRoundTrip`에 전달한다.

```csharp
var tiles = RoutePath.CreateRoundTrip(outbound_tiles);
var route = new RouteDefinition("copper_branch", "구리 지선", tiles);
var vessel_type = new VesselDefinition("barge", 0.5f, 50);
var vessel = new VesselState("barge-1", vessel_type, route);
var movement = new VesselMovementSystem(new[] { vessel });
```

`VesselState.Position`과 `NextPosition`은 경로 인덱스에서 계산한다.
호선 변경 중에는 `NavigationTiles`가 열린 접근 경로를 가리키며
`IsChangingRoute`가 참이다. 마지막 접근 타일에 도착하면 같은 위치의 목표
호선 인덱스로 전환된다. `IsRouteUnreachable`이 참이면 `Advance`는 이동하지
않는다. `DetachRoute()`는 현재 타일을 단일 내비게이션 위치로 보존하고 `Route`를
비워 무소속 상태로 전환한다. 무소속 선박도 `Advance`에서 이동하지 않는다.
`TotalTravelDistance`는 교통 시스템이 승인한 실제 이동량을 누적하며 Unity
표현 계층이 고정 tick 사이를 보간할 때 사용한다. 화물은 생산 기능과 같은
`Inventory`를 사용한다. Unity 저작 환경에서는
`RouteDefinitionAsset`과 `VesselDefinitionAsset`을 만든 뒤 `ToDefinition()`으로
순수 시뮬레이션 정의를 생성한다. 교통 시스템은 `WillEnterNextTile`로 다음
타일 진입 여부를 판단한 뒤 승인된 속도 배율을 `Advance`에 전달한다.
Prototype의 일반 선박은 `Definitions/Vessels/GeneralVessel.asset`이며
`Tiles Per Tick`과 `Cargo Capacity`를 Inspector에서 조정한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `RoutePath.cs` | 편도 타일열을 직선 왕복 경로로 변환 |
| `RouteLength.cs` | 반복 방문과 폐쇄 복귀를 포함한 호선 전체 왕복 길이 계산 |
| `RouteDefinition.cs` | 이름과 반복 가능한 순환 타일열 정의 |
| `VesselDefinition.cs` | 선박 속도와 적재 용량 정의 |
| `VesselState.cs` | 배정·무소속 호선 상태, 열린 접근 경로, 접근 불가 상태, 구간·누적 이동 진행도와 화물 상태 소유 |
| `VesselMovementSystem.cs` | 등록된 선박의 고정 tick 이동 실행 |
| `RouteDefinitionAsset.cs` | 호선 타일열 저작 에셋 |
| `VesselDefinitionAsset.cs` | 선박 종류 저작 에셋 |
| `Tests/RoutePathTests.cs` | 왕복 경로와 반복 타일 검증 |
| `Tests/VesselMovementTests.cs` | 순환 및 소수 속도 이동 검증 |

`Canel.Game.Routes`는 격자 좌표, 공용 재고와 시뮬레이션 tick 계약을 사용한다.
Unity 표현 계층에는 의존하지 않으며 호선의 타일열 자체가 선박의 정확한 진행
방향을 결정한다.
