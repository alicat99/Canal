# 수출 진행

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Exports.Tests`를 실행한다.

- 주문의 분당 요구량을 10초 간격 수출선 6회의 회당 요구량으로 올림 변환하는지
  검증한다.
- 수출선이 요구량보다 적은 재고도 있는 만큼 전부 가져가고 실패 횟수를
  증가시키는지 검증한다.
- 성공 사이에 실패가 발생하면 연속 성공 횟수가 0으로 초기화되는지 검증한다.
- 3회 연속 성공하면 다음 주문으로 넘어가고 마지막 주문이면 캠페인이 성공하는지
  검증한다.
- 주문에 지정된 누적 실패 허용 횟수에 도달하면 캠페인이 실패하는지 검증한다.
- 비활성화된 캠페인은 다음 수출선 도착까지의 tick과 재고를 보존하는지 검증한다.
- Campaign 에셋의 초기 재고가 Prototype 수출항의 플레이어 인벤토리에 그대로
  들어가는지 검증한다.

Scene은 필요하지 않다. `ExportSystem`을 생산·항구·교통 시스템 뒤에 등록하면
해당 tick에 수출항에 도착한 재고까지 수출선 판정에 사용한다.

## 2. 기능 사용법

주문은 수출선 간격, 누적 실패 허용 횟수와 품목별 분당 요구량을 정의한다.

```csharp
var order = new ExportOrderDefinition(
    "first_copper",
    "첫 구리 수출",
    100,
    3,
    new[] { new ItemAmount(copper_id, 60) });
var campaign = new ExportCampaignDefinition("prototype", new[] { order });
var exports = new ExportSystem(campaign, export_port_inventory);
```

프로토타입의 tick 간격은 `0.1초`이므로 `ShipmentIntervalTicks = 100`은 10초다.
분당 수출선은 6회이며 회당 요구량은
`ceil(RequirementsPerMinute / ExportSystem.ShipmentsPerMinute)`이다. 수출선이
도착하면 각 품목을 회당 요구량까지 제거한다. 하나라도 부족하면 그 방문은
실패지만 있던 재고는 되돌리지 않는다.

`SuccessfulShipmentStreak`, `FailedShipmentCount`, `RemainingTicks`,
`IsNextShipmentFailureFatal`과 `GetShipmentRequirement(item_id)`를 UI 읽기
모델로 사용한다. 성공 3연속은
`RequiredSuccessStreak`로 정의되며 주문 완료 시 두 카운터를 0으로 초기화한다.
실패 횟수는 연속이 아닌 해당 주문의 누적값이다. 연구 같은 상위 목표 중에는
`SetEnabled(false)`로 수출선 카운트다운을 정지한다.

Unity 저작 환경에서는 `Canel/Exports/Order` 에셋을 만든 뒤 다음을 설정한다.

- `Shipment Interval Ticks`: 수출선 도착 간격
- `Maximum Failed Shipments`: 이 주문에서 허용하는 누적 실패 횟수
- `Requirements Per Minute`: 품목별 분당 목표량

`Canel/Exports/Campaign` 에셋의 Orders 배열 순서가 라운드 순서다. `Initial
Inventory`는 Play 시작 시 수출항과 플레이어가 공유하는 인벤토리에 한 번
추가된다. 프로토타입 기본 주문은 모두 100 tick 간격과 실패 한도 3회를 사용한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `ExportOrderDefinition.cs` | 표시 이름, 수출선 간격, 실패 한도와 품목별 분당 요구량 정의 |
| `ExportCampaignDefinition.cs` | 단계별 수출 주문 순서와 초기 플레이어 재고 정의 |
| `ExportCampaignStatus.cs` | 진행, 성공과 게임오버 상태 구분 |
| `ExportSystem.cs` | 주기적 자동 반출, 연속 성공·누적 실패와 라운드 진행 |
| `ExportOrderDefinitionAsset.cs` | 수출 주문 저작 에셋 |
| `ExportCampaignDefinitionAsset.cs` | 수출 캠페인 순서와 초기 재고 저작 에셋 |
| `Tests/ExportSystemTests.cs` | 회당 요구량, 부분 반출, 연속 성공, 실패 한도와 단계 진행 검증 |

의존 방향은 `Exports → Production/Simulation`이다. 수출항은 별도 저장소를
구현하지 않고 생산·선박·창고와 같은 `Inventory`를 사용한다. 따라서 다음
수출선이 오기 전의 재고는 건설 비용 등 다른 플레이어 행동에도 사용할 수 있다.
