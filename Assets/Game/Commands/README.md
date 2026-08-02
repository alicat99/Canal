# 플레이어 조작 Command

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Commands.Tests`를 실행한다.

- 반복 타일을 포함할 수 있는 폐쇄 호선을 저장하고 기존 배정 선박도 새 정의를
  사용하는지 검증한다. 기존 호선 변경 시 배정 선박은 가장 가까운 타일로
  순간이동하지 않고 현재 위치에서 새 경로까지 이동하며, 여러 선박이 같은
  타일에 겹치지 않는지도 함께 검증한다.
- 새 호선을 생성할 때 경로에서 만난 항구를 지정 순서로 등록하고, 호선과 항구
  호출이 하나의 Command 실행 안에서 함께 추가되는지, 건물 항구 타입의 기본
  화물 규칙이 함께 만들어지는지 검증한다. 실제 `Warehouse.asset`의 모든 항구가
  `모든 아이템 / 모두 선적`을 기본값으로 유지하는지도 함께 검증한다.
- 기존 호선 경로를 교체할 때 새 경로에 다시 포함된 항구의 화물 규칙을
  유지하고, 제외된 항구 호출은 제거하며 새 항구는 빈 규칙으로 등록하는지
  검증한다.
- 선박 배정과 건물 건설이 모두 `GameApplication.Execute` 경로를 사용하는지
  검증한다.
- 등록된 호선·항구의 화물 규칙을 교체하고 잘못된 최소·최대량, 배정 선박의
  최대 화물칸을 넘는 수량, 중복 아이템, 항구가 취급하지 않는 아이템·작업을
  거부하는지 검증한다. 모든 아이템 규칙은 선택 작업을 허용하는 정책에 적용하고,
  모든 아이템·개별 아이템 규칙을 함께 저장하는 입력은 거부한다.
- 건물 크기·회전·표면·점유 조건과 고정 항구 중 하나 이상이 일반 수로 `Water`를 향하고 바다 `Sea`는 항구로 사용하지 않는지,
  연결되지 않거나 먼저 지은 항구와 겹치는 나머지 항구를 비활성화하는지, 모든
  연결 후보가 이미 선점된 배치는 거부하는지, 선점 건물을 파괴하면 건설 순서상
  다음 건물의 억제된 항구가 같은 타일 소유권과 호선 호출을 회복하는지, 호선의
  수로 조건이 잘못된 입력을 거부하는지 검증한다. 기존 호선 타일을 향해
  건설된 항구는 빈 화물 규칙을 가진 호출로 자동 등록되고 호선 진행 순서에
  맞게 정렬되는지도 함께 검증한다. 정박 타일이 겹치면 먼저 지은 건물의 항구만
  `GameState.Ports`에 남고 새 건물의 겹친 항구는 등록되지 않는다.
- 건물 정의의 아이템별 건설 비용이 `GameState.PlayerInventory`에서 한 번만
  차감되고, 한 품목이라도 부족하면 재고·맵·건물 목록이 전혀 변경되지 않는지
  검증한다. 플레이어가 건설한 건물을 파괴하면 건설 비용 전액을 환불하고
  점유·생산·항구·호선 호출을 함께 제거하고 이 건물 때문에 억제되었던 주변
  항구를 복구하는지, 전액이 들어갈 공간이 없으면 들어가는 만큼만 환불하고
  초과분을 버리면서 파괴는 완료하는지도 검증한다.
- 생산 변형이 있는 건물을 건설하면 `GameState.ProductionBuildings`에 즉시
  등록되고, 생산 인벤토리와 건물 항구 인벤토리가 같은 인스턴스인지 검증한다.
  이 재고의 용량과 적용 방식은 생산 변형이 아니라 배치 정의의
  `Inventory Capacity`와 `Inventory Capacity Mode`에서 가져오는지도 검증한다.
  자원 생산 건물은 배치 타일의 자원 ID에 맞는 변형만 선택하며, 제련소처럼
  자원 조건이 없는 조합법도 같은 실행 경로에서 검증한다.
- 선박 추가가 선택 호선의 정확한 타일에서 이루어지고, 누적 구매 수에 따라
  정의된 비용이 증가하며, 점유 타일·자원 부족에서는 상태를 변경하지 않는지
  검증한다. 여러 구매 정의가 등록된 경우 선택한 선박 종류·비용이 사용되는지,
  파괴한 선박의 비용은 환불되지 않으며 별도 대기 시간 없이 다음 선박을
  구매할 수 있는지도 함께 검증한다.
- 선박 화물 비우기 Command가 선박은 유지하면서 모든 품목을 제거하고 재고
  변경 이벤트를 통해 상세 UI를 즉시 갱신하는지 검증한다.
- 선박 호선 변경은 현재 이동 구간을 보존한 뒤 연결된 일반 수로의 BFS 최단
  경로로 새 호선의 비점유 타일까지 이동하며, 접근 불가능하면 순간이동하지
  않고 정지 상태로 전환되는지 검증한다.
- `GameState.Progression`에서 잠긴 건물과 선박 구매 정의는 UI를 우회해 Command를
  직접 실행해도 거부되는지 검증한다. 진행 시스템이 없는 독립 테스트와 도구는
  기본 `UnrestrictedGameProgression`을 사용한다.

건물 배치 정의는 Create 메뉴의 `Canel/Commands/Building Placement`으로 저작할
수 있으며 표시 이름, 상세 설명, 대분류, 크기, 허용 표면, 항구의 기준
셀·방향, 아이템별 건설 비용, 재고 용량과 자원별 생산 변형을 설정한 뒤
`ToDefinition()`으로
`GameState`에 등록한다. 항구
방향은 건물 영역 바깥을 향해야 한다. 각 항구의 `Use Production Recipe`를
켜면 선택된 조합법 입력은 하적 전용, 출력은 선적 전용으로 파생된다. 생산
조합법을 사용하지 않는 항구는 `Cargo Options`에서 아이템, 허용 작업과 기본
작업을 직접 지정한다. 두 방식을 한 항구에 함께 지정할 수 없다. UI는
`GameState.BuildingDefinitions`의 읽기 전용 카탈로그를 조회한다.
`Discard Unload Overflow`를 켠 항구는 재고에 들어가지 못한 하적 초과분을
폐기한다. 일반 건물은 끈 상태를 유지하고 수출항처럼 외부로 반출되는 목적지에만
사용한다.
모든 항구는 `모든 아이템` 규칙을 사용할 수 있다. `Uses All Items Default Rule`은
새 호선 호출의 초기 조건도 이 규칙으로 만들지 여부를 정하고,
`All Items Default Operation`은 그 작업 방향을 정한다. 프로토타입 창고는 이를
`모든 아이템 / 모두 선적` 하나로 만들며, 이 규칙은 개별 아이템 규칙과 함께
저장할 수 없다.
프로토타입 건물 에셋은 `Definitions/Buildings`에 있고
`Resources/PrototypeBuildingCatalog`가 표시·등록 순서를 소유한다. 건설 비용의
`Item`은 문자열이 아니라 `ItemDefinitionAsset` 참조로 선택한다.
현재 창고는 `Warehouse.asset`에서 구리 원석 10개로 설정되어 있으며, 이 값을
바꾸면 건설 UI 표시·실제 차감·파괴 환불이 함께 변경된다.
`Inventory Capacity Mode`가 `Per Item`이면 `Inventory Capacity`가 각 품목에
동일하게 적용되고, `Total`이면 모든 품목이 하나의 총량을 공유한다. 채굴장과
제련소는 `Per Item`, 창고는 `Total`을 사용한다. 생산 변형 에셋은 레시피만
선택하며 별도의 용량을 갖지 않는다. 현재는 품목별로 서로 다른 상한을 저작하지
않는다.

## 2. 기능 사용법

정식 UI와 디버그 도구는 모두 동일하게 Command를 생성해 애플리케이션에
전달한다.

```csharp
var application = new GameApplication(game_state);
var result = application.Execute(
    new BuildBuildingCommand(
        "warehouse-1",
        "warehouse",
        origin,
        BuildingRotation.Clockwise90));
```

지원 Command는 다음과 같다.

- `SetRouteCommand`: 수로 위의 인접한 폐쇄 타일열을 생성하거나 갱신한다.
  출발 타일과 복귀 도착을 포함하고 반복 타일도 각각 세는 왕복 길이가
  `GameState.Progression.MaximumRouteLength`를 넘으면 거부한다.
  갱신된 호선의 기존 선박은 현재 위치에서 새 경로까지 접근 이동한다.
- `CreateRouteCommand`: 새 폐쇄 호선과 경유 항구 호출을 원자적으로 등록하고
  항구 화물 정책에서 기본 규칙을 만든다.
- `ResetRouteCommand`: 기존 폐쇄 경로와 항구 호출을 원자적으로 교체한다.
  다시 포함된 항구는 기존 화물 규칙을 유지한다.
- `AssignVesselCommand`: 선박을 새 호선에 배정하고 연결된 수로의 최단 접근
  경로를 시작한다. 접근 경로가 없으면 새 호선 정보는 유지하되 선박을
  정지시킨다.
- `AddVesselCommand`: 구매 정의 ID로 선택한 선박을 호선 타일에 추가하고
  플레이어 인벤토리에서 현재 누적 구매 비용을 차감한다. 구매 정의가 하나인
  기존 호출은 ID를 생략할 수 있다. 잠긴 구매 정의는 자원 차감 전에 거부한다.
- `VesselPurchaseDefinition`: 카탈로그 ID, 표시명, 설명, 데이터 기반 대분류와
  선박 종류, 기본 비용 및 누적 구매 횟수별 비용을 정의한다.
- `VesselPurchaseDefinitionAsset`: 선박 종류 에셋과 기본·누적 비용을 Inspector에서
  연결한다. `VesselPurchaseCatalogAsset`의 배열 순서가 구매 패널 등록 순서다.
- `DestroyVesselCommand`: 선박을 제거한다. 이미 사용한 구매 자원은 환불하지
  않는다.
- `ClearVesselCargoCommand`: 선박은 유지하고 현재 적재된 모든 품목을 버린다.
- `DestroyBuildingCommand`: 플레이어가 건설한 건물의 맵 점유, 생산 인스턴스,
  항구와 기존 호선 호출을 제거하고 정의된 건설 비용을 환불한다. 인벤토리가
  모두 수용하지 못하는 초과 환불분은 버리며, 수출항 같은 시스템 건물만 거부한다.
  제거된 항구 타일을 후보로 가진 후순위 건물은 건설 순서에 따라 항구 소유권과
  해당 타일을 지나는 호선 호출을 자동으로 회복한다.
- `DeleteRouteCommand`: 호선과 항구 호출을 제거한다. 배정 선박은 현재 타일과
  화물을 유지한 무소속 상태로 바뀌어 정지하며 이후 다시 배정할 수 있다.
- `BuildBuildingCommand`: 데이터 정의의 건설 비용을 플레이어 인벤토리에서
  차감하기 전에 연구 해금을 확인한 뒤 회전된 크기, 허용 표면과 고정 항구
  방향에 따라 건설한다. 정의된
  항구 중 하나 이상이 다른 항구가 선점하지 않은 일반 수로 `Water`를 향해야 배치할 수 있다. 육지·바다를 향하거나
  먼저 지은 항구와 겹치는 항구는 비활성화하고, 남은 활성 항구 타일을 지나는
  기존 호선에만 호출을 등록한다. 생산 변형이 있으면 배치 자원에 맞는
  `ProductionBuilding`을 만들고 배치 정의의 용량으로 생성한 재고 하나를
  배치 건물·항구와 공유한 뒤 라이브 생산 목록에도 등록한다. 기존
  호선에 만나는 새 항구 호출은 항구 타입의 기본 화물 규칙으로 시작한다.
- `SetCargoRulesCommand`: 호선과 항구 ID로 호출을 찾아 아이템별 적재·하역
  최대 이동량, 항구 허용 정책과 호선 선박의 최대 화물칸을 검증하고 교체한다.
  수량 상한은 해당 호선에 배정된 선박 중 가장 큰 화물칸이다. 선박이 아직
  없으면 구매 카탈로그에서 가장 큰 화물칸을 기본 규칙과 편집 상한에 사용한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `CommandResult.cs` | 사용자 입력 처리 결과와 메시지 |
| `IGameCommand.cs` | 상태 변경 Command 계약 |
| `IGameProgression.cs` | 건물·선박 해금과 최대 호선 길이를 Command에 제공하는 진행 계약 |
| `BuildingCategory.cs` | 건설 UI의 자원·생산·물류 대분류 |
| `BuildingRotation.cs` | 건물의 90도 단위 회전 상태 |
| `BuildingPortDirection.cs` | 건물 항구의 동서남북 방향과 격자 오프셋 변환 |
| `BuildingPortDefinition.cs` | 건물 모양에 고정된 항구 기준 셀·방향, 화물 정책과 초과 하적 처리 정의 |
| `BuildingProductionVariant.cs` | 선택 자원 ID와 생산 건물 정의의 데이터 기반 연결 |
| `BuildingPlacementDefinition.cs` | 건물 표시 이름, 설명, 분류, 크기, 허용 표면, 항구, 재고 용량 방식, 건설 비용과 생산 변형 정의 |
| `BuildingPlacementDefinitionAsset.cs` | 배치·비용·재고 용량 방식·생산 변형을 포함하는 건물 저작 에셋 |
| `BuildingPlacementCatalogAsset.cs` | 건물 저작 에셋의 등록 및 UI 표시 순서를 런타임 정의 목록으로 변환 |
| `PlacedBuilding.cs` | 건설된 건물의 회전·재고와 활성 항구 인스턴스 상태 |
| `BuildingPlacementValidator.cs` | 회전된 점유 영역·최소 수역 연결 검증과 선점되지 않은 활성 항구 결정 |
| `GameState.cs` | 맵, 호선, 선박, 항구 호출, 건물 정의·인스턴스, 동적 생산 목록, 플레이어 인벤토리와 진행 규칙 소유 |
| `VesselPurchaseDefinition.cs` | 구매 선박과 누적 구매 횟수별 자원 비용 정의 |
| `VesselPurchaseDefinitionAsset.cs` | 선박 종류 참조, 대분류와 기본·누적 구매 비용 저작 |
| `VesselPurchaseCatalogAsset.cs` | 구매 가능한 선박 에셋의 등록·표시 순서와 런타임 변환 |
| `AddVesselCommand.cs` | 호선 타일 점유·가격을 검증하고 선박 추가 |
| `DestroyVesselCommand.cs` | 환불 없이 선박 점유와 상태 제거 |
| `ClearVesselCargoCommand.cs` | 선박을 유지한 채 적재된 모든 화물 폐기 |
| `DestroyBuildingCommand.cs` | 플레이어 건물 상태 제거와 건설 비용 전액 환불 |
| `DeleteRouteCommand.cs` | 배정 선박을 무소속 정지 상태로 전환한 뒤 호선과 항구 호출 제거 |
| `GameApplication.cs` | UI와 디버그 도구의 단일 Command 실행 API |
| `SetRouteCommand.cs` | 폐쇄·수로·연구 기반 왕복 길이 제한을 포함한 호선 검증·생성·수정 |
| `CreateRouteCommand.cs` | 새 호선과 경유 항구 호출의 원자적 생성 |
| `ResetRouteCommand.cs` | 기존 호선 경로 교체와 재포함 항구의 화물 규칙 보존 |
| `VesselRoutePlanner.cs` | 새 호선의 비점유 타일까지 연결된 일반 수로 BFS 최단 경로 탐색 |
| `AssignVesselCommand.cs` | 최단 접근 경로 또는 접근 불가 정지 상태로 선박 호선 배정 |
| `BuildBuildingCommand.cs` | 건물 배치 검증, 고유 인스턴스, 점유와 기존 호선 항구 호출 반영 |
| `SetCargoRulesCommand.cs` | 항구 허용 정책·호선 선박 용량을 포함한 화물 규칙 검증·교체 |
| `Tests/GameCommandTests.cs` | 공개 Command 경로와 입력 검증 |
| `Tests/PortCargoPolicyCommandTests.cs` | 조합법 정책 파생, 기본 규칙, 허용 작업과 용량 상한 검증 |

의존 방향은 `Commands → GridMap/Logistics/Production/Routes/Simulation`이다.
건설된 생산 건물과 모든 항구는 같은 재고를 공유한다. 생산 시스템은
`GameState.ProductionBuildings`의 라이브 목록을 읽으므로 시뮬레이션 시작
후 건설한 건물도 다음 tick부터 처리한다. 표현 계층은
`GameApplication.Execute`만 호출하며 도메인 객체를 직접 수정하지 않는다.
프로토타입에서는 수출항 건물 재고와 `GameState.PlayerInventory`가 같은
`Inventory` 인스턴스다. 프로토타입의 건설 비용은
`Definitions/Buildings/*.asset`에서 수정하며 `PrototypeWorldFactory`에는 가격을
중복 정의하지 않는다. 선박 구매 정보는 `Definitions/Vessels`, 등록 목록은
`Resources/PrototypeVesselPurchaseCatalog.asset`에서 수정한다.
