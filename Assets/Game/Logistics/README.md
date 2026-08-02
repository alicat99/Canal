# 항구와 창고

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Logistics.Tests`를 실행한다.

- 선적과 하적이 정박 1회당 최대 이동량을 넘지 않고, 공급·화물·목적지 공간이
  부족하면 가능한 수량만 옮긴 뒤 끝나는지 검증한다.
- 초과 하적 폐기를 허용한 항구는 보관 상한까지만 저장하고 나머지 하적량을
  선박에서 제거하는지 검증한다.
- 한 창고의 여러 항구가 동일한 재고 인스턴스를 공유하는지 검증한다.
- 창고의 서로 다른 품목이 하나의 총 재고 용량을 공유하는지 검증한다.
- 항구 서비스가 한 tick 동안 정박시키고 다음 tick에 해제하는지 검증한다.
- 한 번 서비스한 항구 타일을 완전히 떠나기 전에는 같은 방문에서 재정박하지
  않는지 검증한다.
- 항구의 저장 공간 부족으로 하역이 일부만 처리되어도 같은 방문 중 다음
  tick에 추가 하역하지 않는지 검증한다.
- 선적 규칙이 목록 앞에 있어도 한 항구 방문에서는 모든 하적을 마친 뒤
  선적하여, 만재 선박이 내린 공간을 같은 방문의 선적에 사용하는지 검증한다.
- 호선 정의가 갱신되어 객체가 교체되어도 같은 정의 ID의 항구 호출을 계속
  서비스하는지 검증한다.
- 선박이 새 호선까지 접근 경로를 이동 중인 동안에는 경로가 항구 타일을
  지나더라도 적재·하역하지 않는지 검증한다.
- 항구별 화물 정책이 취급 아이템과 허용 작업을 제한하고, 선적·하적 모두
  선박 화물칸만큼을 최대 이동량으로 사용하는 기본 규칙을 만드는지 검증한다.
- 모든 아이템 규칙을 지원하는 창고 항구가 한 번의 정박에서 취급 가능한 모든
  화물을 지정한 방향으로 옮기고, 프로토타입 창고 기본값도
  `모든 아이템 / 모두 선적` 하나로 생성되는지 검증한다. 모든 아이템 규칙과
  개별 아이템 규칙의 혼용은 Command가 거부한다.

Scene은 필요하지 않다. 통합 실행에서는 `PortServiceSystem`을
`TrafficSystem`보다 먼저 고정 tick 시스템 목록에 등록한다.

## 2. 기능 사용법

일반 항구는 사용할 재고를 `PortState`에 전달한다. 창고는
`WarehouseState`가 공유 재고와 정의된 모든 항구를 함께 만든다.
`WarehouseDefinition.InventoryCapacity`는 창고에 들어가는 모든 품목이
공유하는 총 상한이다.

```csharp
var warehouse = new WarehouseState("warehouse-1", origin, warehouse_definition);
var call = new RoutePortCall(
    route,
    warehouse.Ports[0],
    new[]
    {
        new CargoRule(copper_id, CargoOperation.Load, 50)
    });
var service = new PortServiceSystem(vessels, new[] { call }, docking);
```

선적과 하적 규칙의 `MaximumTransfer`는 정박 1회에 옮길 최대 수량이다.
공급·선박 화물·목적지 저장 공간이 부족하면 가능한 수량만 옮기며 조건을
맞출 때까지 기다리지 않는다. 정박은 한 tick만 유지되며, 선박이 항구 타일을
떠났다가 다시 돌아와야 다음 서비스가 실행된다.
한 항구에 선적과 하적 규칙이 함께 있으면 규칙의 저장 순서와 무관하게 모든
하적을 먼저 처리한 뒤 선적한다. 같은 작업 방향 안에서는 규칙의 저장 순서를
유지한다.
`PortServiceSystem.PortVisited`는 화물 규칙 처리를 마친 물리적 방문마다 한 번만
선박과 `RoutePortCall`을 전달한다. 튜토리얼이나 피드백처럼 방문 자체를 관찰하는
표현 계층은 재고 전송을 다시 구현하지 않고 이 이벤트를 구독한다.
전송 가능한 양은 목적지 `Inventory.GetAvailableCapacity(item_id)`를 사용하므로
창고의 총용량 또는 일반 건물의 품목별 용량을 따른다.
`PortState.DiscardUnloadOverflow`가 `true`인 항구는 하적 규칙이 허용한 수량을
전부 선박에서 내리고, 재고에 들어가지 못한 초과분을 폐기한다. 프로토타입에서는
수출항만 이 설정을 사용한다.
새 호선 접근 중이거나 접근 불가로 정지한 선박은 목표 호선에 합류하기 전까지
항구 서비스를 받지 않는다.

`CargoRule.AllItems(operation, capacity)`는 항구 정책 중 선택한 작업을 허용하는
모든 아이템에 같은 작업을 적용하며 모든 항구에서 사용할 수 있다. 개별 아이템
규칙과 동시에 저장할 수 없다. `PortState.UsesAllItemsDefaultRule`은 새 호출의
기본 규칙을 모든 아이템 규칙으로 만들지 여부를 정하고,
`AllItemsDefaultOperation`이 선적·하적 방향을 정한다. 프로토타입 창고의 네
항구는 `모두 선적`을 사용한다. 이후 품목을
추가할 때는 창고 항구의 `Cargo Options`에도 품목 정책을 추가해야 실제 전송
대상에 포함된다.

`PortState.DisplayName`은 UI에 표시할 항구 이름이다. 화물 규칙 편집은
`RoutePortCall.SetCargoRules`를 직접 호출하지 않고
`SetCargoRulesCommand`를 `GameApplication`에 전달한다.
`PortState.CargoPolicies`는 항구가 취급하는 아이템, 허용할 선적·하적 작업과
기본 작업을 정의한다. `CreateDefaultCargoRules(capacity)`는 선적·하적 모두
`capacity`를 최대 이동량으로 사용하는 규칙을 만든다. 양방향 정책만 플레이어가
작업 방향을 바꿀 수 있다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `CargoOperation.cs` | 적재와 하역 방향 구분 |
| `CargoOperationAvailability.cs` | 항구에서 허용하는 단방향·양방향 화물 작업 플래그 |
| `CargoRule.cs` | 아이템별 또는 모든 취급 아이템의 작업 방향과 정박 1회당 최대 이동량 조건 |
| `PortCargoPolicy.cs` | 항구별 취급 아이템, 허용·기본 작업과 기본 규칙 생성 |
| `CargoTransfer.cs` | 항구와 선박 재고 사이의 실제 전송량 계산 |
| `PortState.cs` | 표시 이름, 정박 타일, 서비스 재고, 화물 정책과 초과 하적 처리 소유 |
| `WarehouseDefinition.cs` | 창고 용량과 항구 오프셋 정의 |
| `WarehouseState.cs` | 공유 재고와 다중 항구 상태 생성 |
| `RoutePortCall.cs` | 호선별 항구와 교체 가능한 화물 규칙 연결 |
| `PortServiceSystem.cs` | 정박 수명, 방문별 중복 정박 방지, 하적 우선의 아이템별·전체 화물 작업과 방문 완료 이벤트 |
| `WarehouseDefinitionAsset.cs` | 창고 종류 저작 에셋 |
| `Tests/CargoTransferTests.cs` | 최대 이동량, 공급·화물·저장 공간 부족 조건 검증 |
| `Tests/PortWarehouseTests.cs` | 공유 재고, 정박 수명과 방문별 단일 서비스 검증 |
| `Tests/PortCargoPolicyTests.cs` | 허용 작업과 선적·하적 기본 규칙 검증 |

의존 방향은 `Logistics → Production/Routes/Traffic/GridMap/Simulation`이다.
항구 작업은 공용 `Inventory`와 `DockingRegistry`를 사용하므로 UI나 테스트를
위한 별도 상태 변경 경로가 없다.
