# 재고와 생산

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Production.Tests`를 실행한다.

- 범용 재고가 총 용량과 선택적인 품목별 용량을 넘지 않고 실제 추가·제거
  수량을 반환하는지 검증한다.
- 실제 수량이 바뀐 즉시 `Inventory.Changed`가 한 번 발생하고, 추가·제거량이
  0이면 불필요한 이벤트가 발생하지 않는지 검증한다.
- 입력이 없는 채굴 조합법이 지정 tick 뒤 자원을 생산하는지 검증한다.
- 제련 조합법이 구리 원석과 석탄을 소비하고 제련된 구리를 생산하는지 검증한다.
- 재고가 부족하거나 결과물을 저장할 공간이 없을 때 입력을 소비하지 않고
  대기하며 `IsIdle`이 참이 되는지 검증한다. 생산을 시작할 수 있는 건물은
  아직 첫 tick 전이어도 유휴 상태로 판정하지 않는다.
- 건설 Command와의 통합은 `Canel.Game.Commands.Tests`에서 시뮬레이션 시작
  후 추가된 생산 건물이 같은 `ProductionSystem`에 의해 다음 tick부터
  처리되는지 검증한다.

Scene 구성은 필요하지 않다. `ProductionSystem`은 고정 tick을 직접 받아 실행되는
순수 C# 시뮬레이션이다. 에셋 저작을 확인하려면 Project 창의 Create 메뉴에서
`Canel/Production/Item`, `Recipe`, `Building`을 순서대로 생성하고 참조를
연결한다.

## 2. 기능 사용법

아이템과 조합법, 생산 건물 정의를 만든 뒤 건물 인스턴스를
`ProductionSystem`에 등록한다.

```csharp
var copper = new DefinitionId("copper_ore");
var recipe = new RecipeDefinition(
    "copper_mining",
    10,
    Array.Empty<ItemAmount>(),
    new[] { new ItemAmount(copper, 1) });
var inventory = Inventory.CreatePerItemCapacity(100);
var definition = new ProductionBuildingDefinition("copper_mine", recipe);
var mine = new ProductionBuilding("mine-1", definition, inventory);
var production = new ProductionSystem(new[] { mine });
```

런타임 건설을 지원할 때는 생성 시점부터 유지되는 읽기 전용 목록 뷰를
`ProductionSystem`에 전달하고, 그 목록의 소유자가 새 `ProductionBuilding`을
추가한다. 프로토타입에서는 `GameState.ProductionBuildings`가 이 목록이다.
`ProductionBuilding.CanStartCycle`은 현재 재고로 다음 사이클을 시작할 수 있는지,
`IsIdle`은 생산 중이 아니면서 다음 사이클도 시작할 수 없는지를 제공한다.
표현 계층은 조합법을 다시 계산하지 않고 이 읽기 모델을 사용한다.

Unity 에셋을 사용할 때는 `ItemDefinitionAsset`, `RecipeDefinitionAsset`,
`ProductionBuildingDefinitionAsset` 순서로 참조를 구성하고
`ToDefinition()`으로 시뮬레이션 정의를 생성한다.
프로토타입의 구리 원석·석탄·제련 구리 아이템 에셋은
`Definitions/Items`에 있으며 수출 주문과 건물 가격 에셋도 같은 참조를 사용한다.
기본 채굴·제련 조합법은 `Definitions/Recipes`, 이를 사용하는 생산 건물 정의는
`Definitions/Buildings`에 있다. 프로토타입의 현재 생산 주기는 구리 채굴
`8 tick`, 석탄 채굴 `12 tick`, 구리 제련 `12 tick`이며 각 Recipe 에셋의
`Duration Ticks`에서 조정한다.

재고 수치를 틱과 무관하게 즉시 표시해야 하는 UI는 `Changed`를 구독한다.
수량이 실제로 변한 `Add`와 `Remove`만 이벤트를 발생시킨다.

```csharp
inventory.Changed += RefreshInventory;
```

`new Inventory(total_capacity)`는 기존처럼 총용량만 제한한다. 모든 품목에 같은
개별 상한도 적용하려면 `new Inventory(total_capacity, per_item_capacity)`를
사용한다. `GetAvailableCapacity(item_id)`는 총 잔여 공간과 해당 품목의 잔여
공간 중 작은 값을 반환하므로 화물 전송 전에 실제 수용량을 계산할 때 사용한다.
총량 제한 없이 각 품목에 같은 상한만 적용하려면
`Inventory.CreatePerItemCapacity(per_item_capacity)`를 사용한다.
`ProductionBuildingDefinition`은 조합법만 정의하며 재고 용량을 중복 소유하지
않는다. `ProductionBuilding` 생성자가 받은 재고가 생산 입력·출력 저장소다.
프로토타입의 건설 경로는 `BuildingPlacementDefinition.InventoryCapacity`로
재고를 한 번 만들고 배치 건물·항구와 생산 건물이 같은 인스턴스를 공유한다.
`InventoryCapacityMode.PerItem`은 품목별 상한 재고를,
`InventoryCapacityMode.Total`은 모든 품목이 공유하는 총량 재고를 만든다.
선박 화물칸은 기존처럼 모든 품목을 합산한 총용량이다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `ItemAmount.cs` | 아이템 ID와 수량 값 |
| `ItemDefinition.cs` | 아이템 런타임 정의 |
| `RecipeDefinition.cs` | 입력·출력과 생산 시간 정의 |
| `ProductionBuildingDefinition.cs` | 생산 건물의 조합법 정의 |
| `Inventory.cs` | 아이템별 수량, 총·품목별 용량, 전체 비우기와 실제 변경 알림 소유 |
| `ProductionBuilding.cs` | 외부에서 받은 재고를 사용하는 단일 생산 사이클과 다음 사이클 시작 가능·유휴 상태 소유 |
| `ProductionSystem.cs` | 등록된 생산 건물을 고정 tick 순서로 실행 |
| `ItemDefinitionAsset.cs` | 아이템 저작 에셋 |
| `RecipeDefinitionAsset.cs` | 조합법 저작 에셋 |
| `ProductionBuildingDefinitionAsset.cs` | 생산 조합법을 연결하는 생산 건물 저작 에셋 |
| `Tests/InventoryTests.cs` | 재고 용량과 전송 수량 검증 |
| `Tests/ProductionSystemTests.cs` | 채굴, 제련과 대기 조건 검증 |

채굴과 제련은 별도 조건문으로 구분하지 않는다. 입력·출력 정의의 차이만으로
같은 생산 흐름을 사용한다. 이 기능은 `Canel.Game.Simulation`의 정의 ID와 tick
계약에만 의존한다.
