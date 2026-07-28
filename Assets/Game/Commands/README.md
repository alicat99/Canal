# 플레이어 조작 Command

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Commands.Tests`를 실행한다.

- 반복 타일을 포함할 수 있는 폐쇄 호선을 저장하고 기존 배정 선박도 새 정의를
  사용하는지 검증한다.
- 선박 배정과 건물 건설이 모두 `GameApplication.Execute` 경로를 사용하는지
  검증한다.
- 등록된 호선·항구의 화물 규칙을 교체하고 잘못된 최소·최대량이나 중복
  아이템 규칙을 거부하는지 검증한다.
- 건물 크기·표면·점유 조건과 호선의 수로 조건이 잘못된 입력을 거부하는지
  검증한다.

Scene에서 확인하려면 `PrototypeCommandPanel`을 빈 `GameObject`에 추가하고
`Initialize`로 `GameApplication`을 전달한다. Play Mode 좌측 패널에서 좌표를
입력해 경로 타일을 추가하고 호선 저장, 선박 배정, 건물 건설 버튼을 실행한다.
결과 문구가 패널 아래에 표시되어야 한다.

건물 배치 정의는 Create 메뉴의 `Canel/Commands/Building Placement`으로 저작할
수 있으며 표시 이름, 대분류, 크기와 허용 표면을 설정한 뒤 `ToDefinition()`으로
`GameState`에 등록한다. UI는 `GameState.BuildingDefinitions`의 읽기 전용
카탈로그를 조회한다.

## 2. 기능 사용법

정식 UI와 디버그 도구는 모두 동일하게 Command를 생성해 애플리케이션에
전달한다.

```csharp
var application = new GameApplication(game_state);
var result = application.Execute(
    new BuildBuildingCommand("warehouse-1", "warehouse", origin));
```

지원 Command는 다음과 같다.

- `SetRouteCommand`: 수로 위의 인접한 폐쇄 타일열을 생성하거나 갱신한다.
- `AssignVesselCommand`: 선박을 호선의 가장 가까운 타일 인덱스에 배정한다.
- `BuildBuildingCommand`: 데이터 정의의 크기와 허용 표면에 따라 건설한다.
- `SetCargoRulesCommand`: 호선과 항구 ID로 호출을 찾아 아이템별 적재·하역
  최소·최대량을 검증하고 교체한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `CommandResult.cs` | 사용자 입력 처리 결과와 메시지 |
| `IGameCommand.cs` | 상태 변경 Command 계약 |
| `BuildingCategory.cs` | 건설 UI의 자원·생산·물류 대분류 |
| `BuildingPlacementDefinition.cs` | 건물 표시 이름, 분류, 크기와 허용 표면 정의 |
| `BuildingPlacementDefinitionAsset.cs` | 건물 배치 저작 에셋 |
| `PlacedBuilding.cs` | 건설된 건물 인스턴스 상태 |
| `GameState.cs` | 맵, 호선, 선박, 건물 정의와 인스턴스 소유 |
| `GameApplication.cs` | UI와 디버그 도구의 단일 Command 실행 API |
| `SetRouteCommand.cs` | 호선 검증·생성·수정 |
| `AssignVesselCommand.cs` | 선박 호선 배정 |
| `BuildBuildingCommand.cs` | 건물 배치 검증과 점유 반영 |
| `SetCargoRulesCommand.cs` | 항구 화물 규칙 검증·교체 |
| `PrototypeCommandPanel.cs` | Command API를 호출하는 최소 플레이어 UI |
| `Tests/GameCommandTests.cs` | 공개 Command 경로와 입력 검증 |

의존 방향은 `Commands → GridMap/Routes/Simulation`이다. 패널은 도메인 객체를
직접 수정하지 않으며 Command 결과만 표시한다.
