# 수출 진행

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Exports.Tests`를 실행한다.

- 현재 주문의 모든 요구량을 만족해도 남은 시간이 있는 동안 재고를 보존하고
  플레이어의 수출 요청을 기다리는지 검증한다.
- `TryExportCurrentOrder()`가 요구량을 만족할 때만 재고를 차감하고 마지막
  주문에서 캠페인이 성공하는지 검증한다.
- 제한 tick이 끝날 때 요구량이 충족되었으면 자동 수출하고, 부족하면 실패
  상태가 되는지 검증한다.
- 수동 수출 완료 뒤 더 큰 요구량과 새 아이템을 가진 다음 데이터 단계로
  진행하는지 검증한다.
- UI용 주문명, 전체 주문 수와 현재 수출항 재고를 읽어도 재고가 변경되지 않는지
  검증한다.
- Campaign 에셋의 초기 재고 아이템과 수량이 런타임 정의로 변환되고 Prototype
  수출항의 플레이어 인벤토리에 그대로 들어가는지 검증한다.

Scene은 필요하지 않다. `ExportSystem`을 생산·항구·교통 시스템 뒤에 등록하면
해당 tick에 수출항에 도착한 재고까지 주문 판정에 사용한다.

## 2. 기능 사용법

주문 정의를 캠페인 순서대로 구성하고 수출항의 공용 재고를 전달한다.

```csharp
var order = new ExportOrderDefinition(
    "first_copper",
    "첫 구리 수출",
    600,
    new[] { new ItemAmount(copper_id, 50) });
var campaign = new ExportCampaignDefinition("prototype", new[] { order });
var exports = new ExportSystem(campaign, export_port_inventory);
```

Unity 저작 환경에서는 `Canel/Exports/Order` 에셋을 만든 뒤
`Canel/Exports/Campaign` 에셋의 순서에 배치한다. `Status`, `CurrentOrder`,
`RemainingTicks`, `CompletedOrderCount`, `OrderCount`를 UI에서 읽는다. 항목별 현재
투입량은 `GetQuantity(item_id)`로 조회한다. 조회 API는 수출항 재고를 변경하지
않는다. `CanExportCurrentOrder`가 참일 때 UI가 수출 버튼을 활성화하고
`TryExportCurrentOrder()`를 호출한다. 요구량을 충족해도 이 호출 전에는 재고를
소비하지 않으며, 제한 시간이 0이 되면 시스템이 같은 수출 처리를 자동 실행한다.
연구 같은 상위 캠페인 목표를 먼저 진행해야 할 때는 `SetEnabled(false)`로
제한시간과 수동·자동 수출을 함께 정지한다. 다시 활성화해도 남은 제한시간은
정지 전 값에서 이어진다.

Campaign 에셋의 `Initial Inventory`에는 아이템 에셋과 시작 수량을 지정한다.
Prototype은 Play 시작 시 이 목록을 수출항과 플레이어가 공유하는 인벤토리에
한 번 추가한다. 수량 `0`도 허용하므로 기본 품목 슬롯을 유지한 채 실제 시작
수량만 Inspector에서 조정할 수 있다.

프로토타입은 Resources의 `PrototypeExportCampaign`을 직접 읽는다. 기본 에셋은
`Assets/Game/Exports/Resources/PrototypeExportCampaign.asset`이고, 참조하는 주문
에셋의 요구 아이템·수량·제한 tick과 Campaign의 Orders 배열 순서를 Inspector에서
바꾸면 다음 Play부터 적용된다. 상세 절차는
`Docs/User/수출 수요 시퀀스 편집.md`에 있다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `ExportOrderDefinition.cs` | 표시 이름, 제한 시간과 아이템 요구량 정의 |
| `ExportCampaignDefinition.cs` | 단계별 수출 주문 순서와 초기 플레이어 재고 정의 |
| `ExportCampaignStatus.cs` | 진행, 성공과 실패 상태 |
| `ExportSystem.cs` | 수동 수출 요청, 제한시간 자동 수출, 재고 차감과 단계 진행 |
| `ExportOrderDefinitionAsset.cs` | 수출 주문 저작 에셋 |
| `ExportCampaignDefinitionAsset.cs` | 수출 캠페인 순서와 아이템별 초기 재고 저작 에셋 |
| `Tests/ExportSystemTests.cs` | 완료, 부분 재고, 실패와 수요 증가 검증 |

의존 방향은 `Exports → Production/Simulation`이다. 수출항은 별도 아이템
저장소를 구현하지 않고 생산·선박·창고와 같은 `Inventory`를 사용한다. 따라서
수출 요청 전 재고는 건설 비용 등 다른 플레이어 행동에 사용할 수 있다.
