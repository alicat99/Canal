# 최소 재미 프로토타입

## 1. 기능 검증 방법

`Assets/Game/Prototype/Prototype.unity`를 열고 Play Mode를 시작한다. Scene에는
다음 구성이 있어야 한다.

- `Main Camera`와 `Directional Light`
- `Prototype` GameObject
- `SimulationRunner`, `PrototypeBootstrap`, `PrototypeWorldView`
- `Main Camera`의 `PrototypeMapCameraController`
- `SimulationSettings` 에셋이 연결된 `SimulationRunner`

Game 뷰에는 `PrototypeMapDefinition`에서 저작한 맵이 실제 `GameObject`로
표시된다. 시작 시 맵에 지정한 수출항 하나만 건물로 등록되며, 채굴장·제련소·
창고·호선·선박은 자동 생성되지 않아야 한다. 수출항의 항구 삼각형은 편집기에서
지정한 수로 방향을 향해야 한다. 이후 건물은 건설 모드, 호선은 호선 추가,
선박은 선택한 호선의 선박 추가 기능으로 만든다. 육지의 기본 색은
`#9CD77E`다. 구리와
석탄 자원 Sprite는 잔디를 포함하지 않는 투명 오버레이이며, 한 타일 안의
큰 광석 4덩어리 사이로 실제 육지 Sprite가 보여야 한다. 같은 타일의 건물
Sprite는 투명 여백을 포함해 광석 일부가 드러나야 한다. 건설한 구리·석탄 광산과 창고,
제련소 및 수출항은 서로 다른 색과 픽토그램으로 구분되어야 한다. 각 건물의
고정 항구는 건물 자식 오브젝트인 검은 삼각형으로 표시되며, 삼각형 끝은
연결 수역 방향을 향해야 한다. 추가한 선박은
가로 `0.72 tile`, 세로 `0.54 tile`이고 두께 `0.1`의 검은 외곽선을 가진
둥근 사각형이며 내부 색은 흰색이다. `OpposingTraffic`으로 교행 감속 중일
때만 흰색과 주황색이 초당 3회 교대해 깜빡여야 한다.
수역은 거대한 육지 Sprite 위의 SDF Tilemap으로 표시된다. 3×3 이웃이 다른
수역 없이 직교하는 두 팔만 가진 단순 90도 굴곡이면 바깥쪽 볼록한 수변만
반지름 `0.8` 변형을 사용해야 한다. 안쪽 오목한 수변은 문맥과 관계없이 항상
`0.5`를 유지한다. 세 방향 이상으로 연결되거나 대각선 수역이 섞인 패턴,
한 셀짜리 끝부분과 두 대 두로 갈리는 모호한 연결도 `0.5` 기본 타일을
사용한다. SDF는 타일당 `128×128` 해상도와 8px 패딩으로 생성되며 전체 atlas는
`2304×4752`이다. 생성 에셋을 갱신하려면
`Canel > Prototype > Regenerate Water SDF Assets`를 실행한다.

마우스 오른쪽 버튼을 누른 채 드래그하면 맵이 패닝되고 휠을 굴리면 줌이
변경된다. 최대 축소 상태에서도 맵 전체가 한 화면에 들어오지 않아야 한다.
어느 방향으로 이동하거나 화면 비율이 바뀌어도 카메라 배경이 드러나지 않아야
한다. 패닝은 현재 `Camera.pixelHeight`와 직교 크기로 화면 픽셀당 월드 이동량을
계산해, 경계 제한에 닿지 않은 동안 마우스와 맵이 화면에서 같은 픽셀 거리만큼
움직여야 한다. 우클릭 시작 시의 포인터와 카메라 위치를 앵커로 유지해 경계에
닿은 뒤 포인터가 시작점으로 돌아오더라도 카메라가 정확히 원래 위치로
복구되어야 한다. UI 위에서는 패닝을 시작할 수 없지만, 맵에서 시작한 패닝은
UI 위를 지나더라도 입력 프레임을 누락하지 않고 이어져야 한다. `EventSystem`이
UI 위 포인터를 감지하는 동안에는 줌 입력을 처리하지 않는다.
`PrototypeMapCameraController.NavigationInputUsed`는 맵에서 2px 이상 이동한
우클릭 드래그와 유효한 휠 입력을 각각 보고하며 시작 튜토리얼의 조작 완료
판정에 사용된다.
초기 중심과 줌은 맵 에셋의 선택적 카메라 설정을 우선 사용하고, 설정이 꺼져
있으면 기존처럼 월드 중심과 `PrototypeMapCameraController`의 기본 줌을 사용한다.

`x4`로 배속하면 한 프레임에 여러 tick이 실행되어도 선박이 각 tick에서 승인된
이동량을 같은 시뮬레이션 시간 동안 순서대로 소비해야 한다. 직선에서 멈춤 없이
일정하게 이동하고 90도 모서리는 반지름 `0.28 tile`의 원호와 접선 방향으로
회전해야 한다. 원호가 포함된 구간과 순수 직선 구간은 경로 전체의 누적 실제
길이로 재매개변수화되어 동일한 월드 속력을 유지해야 한다. 표현 계층은 한
tick의 미래 이동 구간을 보간 버퍼로 유지해
tick과 프레임 경계가 어긋나도 잠시 멈추지 않아야 한다. 왕복 경로 끝의 180도
전환은 반환점 전후 `0.35 tile`에서 감속해 정지한 뒤 반대 방향으로 가속하며,
정지 시점에 원호 없이 방향을 뒤집는다.
선박의 호선을 바꾸면 현재 이동 중인 구간을 마친 뒤 일반 수로의 최단 경로를
따라 새 호선에 합류한다. 연결된 접근 경로가 없으면 현재 타일에서 정지하고
선체가 흰색과 붉은색으로 점멸해야 하며, 이 상태에서는 항구 작업도 하지 않는다.

검증된 Game 뷰는
`Validation/prototype-world-gameobjects.png`에 기록되어 있다. 문맥별 굴곡
반지름 확대 화면은 `Validation/water-sdf-convex-elbow-radius.png`에 기록되어
있다. 호선색 선체와 교행 실험선의 전체 화면은
`Validation/vessel-motion-passing.png`, 교행 중 두 선박이 주황색으로 점멸한
프레임은 `Validation/vessel-passing-flash.png`에 기록되어 있다. 자원과 건물
임시 Sprite 적용 화면은 `Validation/prototype-tile-visuals.png`에 기록되어
있고, 투명 광석 오버레이가 실제 육지색 위에 합성된 화면은
`Validation/resource-ore-transparent-overlay.png`에 기록되어 있다. 건설
고스트의 무효 위치 색상과 회전된 유효 배치는 각각
`Validation/building-placement-invalid.png`,
`Validation/building-placement-rotated-valid.png`에 기록되어 있다. 중앙
순환선의 실제 인접 항구와 건설 직후 추가된 항구의 동기화 화면은
`Validation/route-building-port-sync.png`에 기록되어 있다.

자동 검증은 EditMode의 `Canel.Game.Prototype.Tests`를 실행한다. 초기 월드에
저작된 수출항과 그 공유 플레이어 재고만 있고 건설 건물·호선·선박·호선별
항구 호출이 없는지 검증한다. 호선, 선박과 건물 표현을 검증하는 테스트는
각 테스트가 필요한 데이터를 Command 또는 `GameState` 공개 API로 생성하므로
맵 편집 결과나 시작 콘텐츠에 의존하지 않는다. 전체 기능 회귀 검증은 모든
EditMode 테스트를 실행한다.

## 2. 기능 사용법

Scene 구성의 진입점은 `PrototypeBootstrap`이다. `Awake`에서
`PrototypeWorldFactory.Create()`로 순수 시뮬레이션 상태를 만들고 같은
GameObject의 Runner와 `PrototypeWorldView`에 전달한다.

```csharp
var world = PrototypeWorldFactory.Create();
var clock = new SimulationClock(0.1f, world.Systems);
clock.Advance(frame_seconds);
```

프로토타입의 현재 저작 맵이 필요하면 `PrototypeMapFactory.Create()`를 사용한다.
이 메서드는 Resources의 `PrototypeMapDefinition`을 매번 독립된
`GridMapState`로 변환한다. 표면·자원·장애물과 수출항 위치·방향은
`Assets/Game/MapAuthoring/PrototypeMapEditor.unity`에서 마우스로 편집한다.
자세한 절차는 `Docs/User/맵 편집과 적용.md`에 있다.

`PrototypeWorld`에서 맵, 아이템 표시 정의, 호선, 선박, 호선별 항구 호출,
교통 상태, 수출 상태, `GameApplication`을 읽을 수 있다. 상태 변경은
`world.Application.Execute`로만 수행한다.
건설 가능한 건물 목록은 Resources의 `PrototypeBuildingCatalog`에서 로드한다.
카탈로그가 참조하는 각 `BuildingPlacementDefinitionAsset`의 `Construction Cost`
가 건설 패널 표시와 실제 자원 차감의 단일 원본이다.
같은 에셋의 항구 `Use Production Recipe`와 `Cargo Options`가 취급 품목과
선적·하적 방향의 단일 원본이다. 채굴장은 선택 자원 조합법의 출력만 선적하고,
제련소는 구리 원석·석탄을 하적하고 제련 구리를 선적한다. 창고는 세 품목의
선적·하적을 모두 허용하며 기본 작업은 선적이다. 수출항은 세 품목을 하적만
할 수 있다.
구매 가능한 선박은 `PrototypeVesselPurchaseCatalog`, 교행·선택적 등간격 수치는
`PrototypeTrafficSettings` Resources 에셋에서 로드한다. 일반 선박의 실제
속력·화물칸은 카탈로그가 참조하는 `GeneralVessel.asset`, 기본·누적 가격은
`GeneralVesselPurchase.asset`이 소유한다.
현재 `Enable Route Spacing`은 꺼져 있어 평상시 선박은 간격과 무관하게 정의된
동일 속력으로 이동한다. 이 설정을 다시 켜면 보존된 간격 보정 수치가 적용된다.
수출항 겸 플레이어 인벤토리는
`PrototypeWorldFactory.PlayerInventoryCapacityPerItem`에 따라 각 품목을
`1000`개까지 보관하며 별도의 총용량 제한은 두지 않는다.
호선과 선박 목록은 `GameState`가 순서를 유지하는 단일 원본으로 소유한다.
선박 생명주기 Command 실행 뒤 `PrototypeWorldView.RefreshVessels()`를
호출하면 기존 표현은 유지하면서 추가·제거된 선박 표현만 동기화한다.

카메라는 `PrototypeBootstrap`이 `PrototypeWorldView.WorldBounds`와 맵별 초기
카메라 중심·줌을 전달해 초기화한다. 맵 설정이 비활성화되어 있으면 `FocusPoint`
와 컨트롤러 기본 줌을 전달한다. `PrototypeMapCameraController`는 현재 화면
비율과 직교 카메라 크기를 사용해 이동 범위를 매 프레임 제한한다.
`PrototypeWorldView.Initialize(world, runner)`에 Runner를 전달하면 tick마다
선박의 누적 승인 이동량이 시간 구간으로 기록되어 배속 중에도 속력과 경로
순서를 보존한다. 호선 ID별 색은 `RouteColorProvider.Get(route.Id)`로 얻어
호선 경로와 관련 UI에 사용한다.
`PrototypeTileVisualCatalog`는 아이템·자원·건물 ID와 Sprite의 연결을 소유한다.
기본 에셋은 `Resources/PrototypeTileVisualCatalog`에서 로드되며, Scene에서
다른 카탈로그를 `PrototypeWorldView`에 연결해 교체할 수 있다. SVG 원본은
`TileVisuals/Source`, 256×256 PNG는
`TileVisuals/Resources/PrototypeTileVisuals`에 둔다. PNG를 다시 만들 때는
Inkscape에서 SVG별로 `--export-width=256 --export-height=256` 옵션을 사용한다.
`ItemCopperOre`, `ItemRefinedCopper`, `ItemCoal`은 배경이 투명한 아이템 전용
아이콘이며 타일 배경을 포함하는 자원 Sprite와 구분해 UI와 선박 화물 표시에
사용한다.
연구 진행은 플레이어 인벤토리를 공유하는 `ResearchApplication`이 소유한다.
연구 정의와 그래프 위치·선행 관계·아이콘·비용은 Resources의
`PrototypeResearchCatalog`에서 로드한다. 연구 화면에서 비용을 지불하면 완료
상태가 기록되며, 완료 연구의 직접 후속까지만 공개된다.
프로토타입 시작 상태는 채굴장과 일반 선박만 해금되며 최대 호선 왕복 길이는
9칸이다. 창고는 구리 원석 20개 연구로, 제련소는 창고 연구 뒤 구리 원석 50개와
석탄 50개 연구로 해금된다. 창고 연구 뒤 석탄 20개로 15칸, 이어 구리 원석
20개로 호선 길이 제한을 해제한다. 창고 건설 비용은 구리 원석 10개다.
호선 생성처럼 월드 입력을 강조하는 동안에는
`PrototypeWorldView.SetVesselAlpha(0.5f)`로 외곽선과 내부색을 함께 흐리게
표시하고, 종료 시 `SetVesselAlpha(1f)`로 복원한다.
선박 화물이 하나 이상이면 선체 중앙의 `Cargo Icons`가 카탈로그 아이콘을
표시해야 한다. 각 아이콘 한 변은 선박 높이의 `0.9`이며, 여러 품목을 동시에
보유하면 첫 아이콘과 마지막 아이콘이 선박 폭 안에 들어오도록 간격을 줄여
서로 겹쳐 배치한다. 아이콘 중심 배열은 선박 진행축을 따르되 아이콘 자체는
선박이 회전해도 화면 기준 정방향을 유지한다. 렌더 순서는 선체 내부색,
화물 아이콘, 가운데가 투명한 검은 외곽선 순서다. 각 선박 루트는 독립된
`SortingGroup`이며 생성 순서대로 그룹 정렬값이 증가하므로, 교행 시 한 선박의
선체와 화물 전체가 다른 선박 전체 위에 그려진다.
Canvas 오버레이나 맵 선택 입력은 `PrototypeWorldView.GridToWorldPosition`과
`TryWorldToGrid`를 사용해 고정 셀 크기와 화면 좌표를 변환한다.
`RoundedRoutePath.Segments`와 각 구간의 `Elements`는 선박과 호선 경로 UI가
동일한 직선·원호 기하를 사용하기 위한 읽기 전용 공개 API다. 기본값은
폐쇄 경로이며, 생성 중인 호선처럼 마지막 점을 시작점에 연결하지 않을 때는
생성자의 `closed` 인수에 `false`를 전달한다.
`PrototypeWorldView`는 `VesselState.NavigationRevision`이 바뀌면 배정 호선
자체가 아니라 현재 `NavigationTiles`로 보간 경로를 다시 만든다. 따라서 열린
호선 접근 경로에도 직선·원호 이동이 적용되고 합류 뒤에는 목표 호선 경로로
전환된다. 호선 삭제로 단일 위치만 남은 무소속 선박은 정지 경로로 표현하며,
시뮬레이션이 일시정지되어도 revision 변경을 같은 프레임에 반영한다.
건설 Command가 성공한 뒤 `PrototypeWorldView.RefreshBuildings()`를 호출하면
맵 점유 상태를 기준으로 건물 GameObject와 고정 항구 자식 마커를 다시
생성한다. 건물 Sprite는 인스턴스 ID를 우선 조회하고, 플레이어가 건설한
인스턴스는 정의 ID Sprite를 대체 경로로 사용한다. `PlacedBuilding.Ports`는
같은 건물 재고를 공유하며, `BuildBuildingCommand`는 항구 타일을 포함하는
기존 호선에 건물 타입의 기본 화물 규칙 호출을 즉시 등록한다.
월드 표현은 생산 중이 아니고 다음 생산을 시작할 수 없는 생산 건물과 재고가
빈 비생산 플레이어 건물을 18% 어둡게 표시한다. 따라서 만재 채굴기, 재료가
부족한 제련소와 빈 창고는 흐려지고, 맵 고정 수출항에는 적용되지 않는다.
수출항의 재고는 `PrototypeWorld.PlayerInventory`와 같은 인스턴스이며, 채굴장,
제련소와 창고의 데이터 기반 설명·건설 비용을 UI에 제공한다. 건설 비용은
이 재고에서 차감한다. 각 품목은 `1000`개까지만 들어가며, 품목 공간이 가득 찬
상태에서도 수출항은 화물을 전량 입력받아 상한 초과분을 폐기한다. 일반 항구와
창고는 공간이 있는 만큼만 하적하고 나머지는 선박에 남긴다. 비용이
부족하면 건설 Command가 실패하고 맵과 재고를 변경하지 않는다.
채굴장은 배치 타일의 자원 ID로 구리·석탄 생산 조합법을 선택하고, 제련소는
자원 조건 없는 조합법을 선택한다. 건설된 생산 인스턴스는
`GameState.ProductionBuildings`에 추가되며 항구와 같은 재고를 공유하므로
기존 시뮬레이션을 재시작하지 않아도 다음 tick부터 작동한다. 제련소는 `1×1`
크기와 항구 하나, 창고는 `1×1` 크기와 동서남북 항구 네 개를 사용한다.
창고는 정의 에셋의 총용량 `200`을 모든 품목이 공유한다. 건물의 고정 항구 중 하나
이상이 연결 가능한 수역을 향하면 건설할 수 있다. 육지를 향한 항구와 먼저 지은
건물의 항구가 선점한 수로 타일을 향한 항구는 등록·표시하지 않는다. 겹친 타일은
먼저 지은 건물의 항구가 계속 소유하며, 호선 호출은 활성 항구 중 실제 경로
타일과 만나는 항구에만 생성된다.
프로토타입 캠페인은 창고 연구, 제련소 연구, 기존 수출 주문 순으로 진행한다.
연구 목표가 활성화된 동안 `PrototypeCampaignProgression`이 수출 제한시간과
수동 수출을 비활성화하며, 현재 연구 비용과 플레이어 인벤토리가 목표 진행도의
단일 원본이다. 제련소 연구를 완료하면 기존 수출 캠페인이 첫 주문과 온전한
제한시간으로 시작한다.
수출 요구량을 채운 재고도 `ExportSystem.TryExportCurrentOrder()`를 호출하기
전까지 플레이어 인벤토리에 남는다. 제한시간이 0이 되면 충족된 주문은 자동
수출하고, 부족한 주문은 실패한다. 프로토타입 주문 순서와 각 요구량·제한시간은
Resources의 `PrototypeExportCampaign`과 참조 주문 에셋에서 저작한다. 같은
Campaign 에셋의 `Initial Inventory`는 Play 시작 시 수출항과 플레이어가 공유하는
인벤토리에 들어갈 아이템과 수량을 정의한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `PrototypeWorld.cs` | 통합 시뮬레이션의 공개 상태, 표시 정의·항구 호출과 시스템 묶음 |
| `PrototypeMapFactory.cs` | 저작된 기본 맵 에셋을 런타임 맵과 수출항 배치 정보로 변환 |
| `PrototypeWorldFactory.cs` | 저작 맵과 수출항만 가진 빈 시작 상태, Resources의 건설·선박 카탈로그와 시뮬레이션 시스템 연결 |
| `PrototypeCampaignProgression.cs` | 창고·제련소 연구 목표를 기존 수출 캠페인보다 먼저 진행하고 수출 활성 상태를 전환 |
| `PrototypeCampaignPhase.cs` | 프로토타입 캠페인의 현재 목표 단계 |
| `PrototypeBootstrap.cs` | 순수 월드를 Unity Runner와 월드 표현에 연결 |
| `PrototypeWorldView.cs` | 맵·자원·건물 Sprite와 동적으로 갱신되는 SortingGroup 단위 선박 이동 경로를 실제 GameObject로 표현 |
| `TileVisuals/PrototypeTileVisualCatalog.cs` | 아이템·자원·건물 ID와 표시 Sprite의 데이터 기반 연결 |
| `TileVisuals/PrototypeItemIconProvider.cs` | Prototype과 UI가 공유하는 아이템 아이콘 조회 |
| `TileVisuals/BuildingAppearance.cs` | 건물 회전 각도와 검은 항구 삼각형 Sprite 생성 |
| `TileVisuals/Source/*.svg` | 3종 아이템 아이콘, 2종 자원과 8종 건물 임시 Sprite의 벡터 원본 |
| `RouteColorProvider.cs` | 월드와 UI가 공유하는 호선 ID별 안정적인 표시 색 결정 |
| `RoundedRoutePath.cs` | 격자 경로를 공유 가능한 직선·90도 원호 요소와 가속도 기반 180도 전환 구간으로 변환 |
| `VesselMotionPath.cs` | tick 이동량을 보간 버퍼가 있는 고정 시간 구간으로 소비하고 경로 자세 계산 |
| `VesselAppearance.cs` | 흰색 둥근 선체 Sprite 생성, `0.1` 외곽선과 교행 점멸 색 결정 |
| `VesselCargoIconView.cs` | 선박이 보유한 여러 화물 종류를 선체 안의 Sprite 아이콘으로 표시 |
| `PrototypeMapCameraController.cs` | 카메라 뷰포트 픽셀과 드래그 앵커 기준 우클릭 패닝, 휠 줌, 맵 경계 제한과 튜토리얼용 조작 입력 보고 |
| `Water/WaterCornerRadiusPolicy.cs` | 3×3 단순 굴곡 판정과 볼록 모서리의 두 단계 반지름 결정 |
| `Water/WaterSdfTileSet.cs` | 기본 512개와 볼록 굴곡 변형 4개를 패킹한 SDF Sprite 설정 소유 |
| `Water/WaterSdfTile.cs` | 8방향 마스크와 단순 굴곡 중심을 문맥별 SDF Sprite로 변환 |
| `Water/WaterSdfLandTile.cs` | 육지 중심 셀의 반지름 `0.5` 오목 수역 모서리 표현 |
| `Water/WaterSurfaceRenderer.cs` | 시뮬레이션 지형을 육지 Sprite와 수역 Tilemap 표현으로 연결 |
| `Water/Editor/WaterSdfAssetGenerator.cs` | 기본 512개와 볼록 굴곡 4개를 패킹한 SDF atlas와 Tile 에셋 생성 |
| `GridMapGizmo.cs` | 고정 맵을 Scene 뷰에서 확인하는 보조 도구 |
| `PrototypeCommandPanel.cs` | Command API를 호출하는 이전 IMGUI 검증 패널 |
| `PrototypeFeedbackView.cs` | 현재 Scene에서 제거된 이전 IMGUI 피드백 구현 |
| `Tests/PrototypeWorldTests.cs` | 통합 수출, 월드 생성과 카메라 경계 검증 |
| `Tests/VesselMotionPathTests.cs` | 일정 속력 구간, 원호 회전, 180도 전환과 교행 점멸 검증 |
| `Tests/WaterSdfTileTests.cs` | SDF atlas 구성, 8방향 마스크와 적응형 반지름 정책 검증 |

`PrototypeWorldFactory`는 수출항 이외의 시작 콘텐츠를 만들지 않는다. 생산, 재고, 호선,
교통, 창고, Command와 수출 규칙은 각 정식 기능 어셈블리의 구현을 그대로
사용한다. 플레이어가 새로 배치한 건물은 점유 레이어, 고정 항구 인스턴스,
기존 호선 호출, 재고 용량과 생산 인스턴스까지 반영된다. 자동 등록된 호선
호출은 항구 정책에 정의된 품목과 작업으로 시작하며 항구 순서 패널에서는
허용된 범위 안에서 사용 여부와 수량을 조절한다.

건물 재고 용량은 `Commands/Definitions/Buildings` 배치 에셋의
`Inventory Capacity`가 단일 원본이다. `Inventory Capacity Mode`가
`Per Item`이면 품목별 상한, `Total`이면 모든 품목이 공유하는 총량이다. 생산
변형 에셋은 레시피만 소유하며, 건설 시 같은 재고 인스턴스를 건물 항구와 생산
시스템이 공유한다.
