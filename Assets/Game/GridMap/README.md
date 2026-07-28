# 격자 맵

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.GridMap.Tests`를 실행한다.

- 각 타일의 표면, 자원, 지형, 건물과 선박 점유가 독립적으로 저장되는지
  검증한다.
- 일반 선박은 `Water`만 통행하고 `Sea`에는 진입하지 못하는지 검증한다.
- 고정 검증 맵에 중앙 루프, 구리 2지선, 석탄 1지선, 자원과 수출항이 포함되는지
  검증한다.
- 36×24 맵의 남쪽 두 행 전체가 바다이고 수출항이 그 해안에 접하는지
  검증한다.

Scene에서 확인하려면 `Assets/Game/Prototype/Prototype.unity`를 실행한다.
`PrototypeWorldView`가 표면, 자원, 지형, 건물과 선박을 실제
`GameObject`와 `SpriteRenderer`로 생성한다. 남쪽 해안 전체에 바다가 이어지고,
수출항은 바다와 내륙 수로 사이에 있어야 한다.

## 2. 기능 사용법

`GridMapState`가 모든 격자 레이어의 현재 상태를 소유한다. 위치는
`GridPosition`을 사용한다.

```csharp
var map = new GridMapState(36, 24);
var tile = new GridPosition(4, 3);
map.SetSurface(tile, SurfaceType.Water);
map.SetVessel(tile, "vessel-1");
```

프로토타입의 고정 위상은 `PrototypeMapFactory.Create()`로 생성한다. 반환한
맵은 호출자마다 독립된 상태이므로 테스트나 처리량 실험에서 직접 사용할 수
있다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `GridPosition.cs` | 정수 격자 좌표 값 |
| `SurfaceType.cs` | 육지, 수로와 바다 구분 |
| `GridMapState.cs` | 표면·자원·지형·건물·선박 레이어 상태 소유 |
| `PrototypeMapFactory.cs` | 최소 재미 검증용 고정 맵 위상 구성 |
| `GridMapGizmo.cs` | 필요할 때 맵 상태를 Scene 뷰 Gizmo로 확인하는 보조 도구 |
| `Tests/GridMapStateTests.cs` | 레이어 독립성, 통행 규칙과 고정 맵 검증 |

`Canel.Game.GridMap`은 정의 ID를 위해 `Canel.Game.Simulation`만 참조한다.
실제 Game 뷰 표현은 Prototype 기능의 `PrototypeWorldView`가 담당한다.
`GridMapGizmo`는 상태를 읽기만 하며 건설이나 교통 규칙을 구현하지 않는다.
