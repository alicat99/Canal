# 격자 맵

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.GridMap.Tests`를 실행한다.

- 각 타일의 표면, 자원, 지형, 건물과 선박 점유가 독립적으로 저장되는지
  검증한다.
- 일반 선박은 `Water`만 통행하고 `Sea`에는 진입하지 못하는지 검증한다.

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

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `GridPosition.cs` | 정수 격자 좌표 값 |
| `SurfaceType.cs` | 육지, 수로와 바다 구분 |
| `GridMapState.cs` | 표면·자원·지형·건물·선박 레이어 상태 소유 |
| `Tests/GridMapStateTests.cs` | 레이어 독립성과 통행 규칙 검증 |

`Canel.Game.GridMap`은 정의 ID를 위해 `Canel.Game.Simulation`만 참조한다.
실제 Game 뷰 표현은 Prototype 기능의 `PrototypeWorldView`가 담당한다.
