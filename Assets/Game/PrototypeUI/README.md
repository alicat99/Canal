# 프로토타입 UI

## 1. 기능 검증 방법

`Assets/Game/Prototype/Prototype.unity`를 열고
`Canel > Prototype UI > Rebuild Prefabs and Scene`을 실행한다. Scene에 다음
오브젝트가 생성되어야 한다.

- `Game UI`: Screen Space Overlay Canvas, `CanvasScaler`, `GraphicRaycaster`
- `Game UI/Prototype HUD`: `PrototypeHud.prefab` 인스턴스
- `EventSystem`: `InputSystemUIInputModule`

Play Mode에서 왼쪽 위 수출 목표 카드에 현재 주문명, 주문 순서, 아이템별
현재 투입량과 목표량, 남은 시간 막대가 표시되어야 한다. `일시정지`, `재생`,
`x4` 버튼은 각각 시뮬레이션 정지, 일반 속도와 빠른 속도를 선택한다. UI 위에서
우클릭 드래그나 휠을 조작해도 맵 카메라는 움직이지 않아야 한다.
수출 품목 이름 왼쪽에는 구리 원석·제련 구리·석탄 아이콘이 표시되어야 한다.
요구량을 모두 채우면 `수출하기` 버튼이 활성화되어야 하며, 버튼을 누르기
전까지 플레이어 인벤토리를 차감하거나 다음 주문으로 넘어가지 않아야 한다.
버튼을 누르면 요구량만큼 차감하고 다음 주문으로 전환한다. 남은 시간이 0이
되면 요구량 충족 시 자동 수출하고, 부족하면 기존 실패 상태가 되어야 한다.
`x4` 상태에서는 한 프레임에 여러 tick이 처리되어도 제한 시간 막대가 현재
남은 tick 비율을 즉시 반영해 멈추거나 뒤처지지 않아야 한다.

수출 품목은 달성률이 낮은 순서로 실시간 정렬되어야 하며 같은 달성률이면
아이템 ID 순서를 사용한다. 기본 상태에서는 세 품목까지만 표시한다. 품목이
넷 이상이면 `전체` 버튼이 나타나고, 누르면 카드가 아래로 확장되어 모든
품목을 표시하면서 모드 선택 버튼을 덮어야 한다. 펼친 카드 밖의 다른 UI나
맵을 클릭하면 다시 접혀야 한다. 달성률 순서가 바뀔 때는 기존 행이 순간이동하지
않고 새 위치로 부드럽게 이동해야 한다.

카드 안에서 주문명·설명과 품목 목록은 위쪽 수출 목표 그룹으로 모이고,
구분선 아래의 제한 시간 막대와 시간 제어 버튼은 별도 그룹으로 보여야 한다.
각 품목 행의 이름과 수량은 행 위쪽에 정렬되고 진행 막대는 바로 아래에 놓여,
첫 품목과 주문 설명 사이에 과도한 빈 공간이 없어야 한다.

모든 텍스트가 `Cafe24PROSlimFit SDF` TMP 폰트 에셋을 사용하고, 기존
`UnityEngine.UI.Text`가 남아 있지 않아야 한다. 패널과 버튼은
`Art/RoundedRectangle.png`를 사용하는 `Sliced` Image여야 하며 크기를 바꿔도
모서리가 찌그러지지 않아야 한다.

기본 모드에서 선박을 좌클릭하면 이동 중인 선박을 따라가는 작은 World Space
화물 팝업이 열리고, 건물을 좌클릭하면 건물 위에 재고 팝업이 열려야 한다.
팝업에는 보유량이 1 이상인 모든 품목의 아이콘·이름·수량과 전체량/용량을
표시한다. 빈 재고는 `비어 있음`으로 표시한다. 빈 맵을 클릭하거나 다른 모드로
전환하면 팝업이 닫혀야 한다. 팝업 Canvas는 레이캐스트를 차단하지 않으므로
호선 타일 선택, 건설 배치, 카메라 패닝과 줌 입력에 영향을 주지 않아야 한다.
팝업 위치는 월드 오브젝트를 따르되 크기는 카메라 직교 크기와 기준 해상도
1080 높이로 보정되어 줌·가변 해상도에서도 비슷한 가독성을 유지해야 한다.

왼쪽 중앙의 `기본`, `호선`, `건설` 버튼으로 모드를 바꾼다. 기본 모드에서는
호선 색이 보이지 않아야 한다. 호선 모드에서는 실제 호선 타일이 각 호선의
고유 색으로 표시되고 오른쪽에 검색 가능한 호선 목록이 나타나야 한다. 같은
타일에 여러 호선이 있으면 가장 최근 생성된 호선부터 오래된 순서로 반복
클릭해 선택 호선을 순환한다.
선박 위를 클릭하면 선박 재고 팝업이 호선 선택보다 우선한다. 같은 선박을
다시 클릭하면 팝업을 닫고 그 아래 타일의 호선을 선택하며, 이후 반복 클릭은
기존 중첩 호선 순환 순서를 따른다. 다른 선박이나 빈 타일을 클릭하면 선박
우선 클릭 상태를 새로 시작한다.
선박 팝업 하단에는 현재 호선, `호선 변경`, `선박 파괴`를 표시한다. 호선
변경은 스크롤 가능한 호선 선택 모달에서 `AssignVesselCommand`를 실행하고,
성공하면 가장 가까운 비점유 경로 타일로 배정한 뒤 팝업을 다시 연다. 선박
파괴는 `DestroyVesselCommand`를 실행해 표현과 호선별 선박 수를 즉시 갱신한다.
호선을 선택한 뒤 하단의 `선박 추가` 버튼을 누르면 버튼에 표시된 현재
누적 구매 비용으로 배치 모드에 진입한다. 마우스 위치에서 가장 가까운 선택
호선 타일에 선박 고스트가 붙고, 점유 타일이나 자원 부족 상태에서는 빨간색으로
표시된다. 유효한 위치를 클릭하면 `AddVesselCommand`를 실행해 선박 표현과
호선별 선박 수를 갱신하며 `ESC` 또는 같은 버튼으로 취소한다.
같은 하단 패널의 `호선 삭제`는 배정 선박이 없는 호선에만 성공하며, 해당
호선의 항구 호출과 목록·경로 표현을 함께 제거한다.
호선 경로는 흰 외곽선 없이 수로 폭의 `0.3`인 불투명 호선색 단일 리본으로
표시되고, 선박과 같은 반지름 `0.28 tile`의 원호로 모서리를 통과해야 한다.
호선은 생성 순서대로 위에 쌓이되 생성 초안, 항구 마커와 선박보다는 아래에
표시되어야 한다. 선택 전에는 모든 호선 밝기가 `0.75`여야 한다. 호선을
선택하면 선택 호선은 원래 밝기 `1`로 강조되고 나머지 호선은 알파를 유지한 채
밝기가 `0.45`로 더 낮아져야 한다. 선택 호선은 선택이 유지되는 동안 다른
등록 호선보다 위, 생성 초안과 선박보다 아래에 표시되어야 한다. 180도 방향이
반전되는 반환점은 경로 폭 절반의 반원형 끝단으로 표시되어야 한다. 한 호선이
같은 타일 간 경로를
양방향으로 지날 때는 직선과 원호 모두에 두께 `0.1`의 흰 중앙선이 이어져야
한다. 중복되지 않은 구간에는 이동 방향을 향한 폭 `0.2`의 정삼각형이 수로 폭
`0.6` 간격으로 표시되어야 한다.

오른쪽 위 `+ 추가`를 누르면 모드 선택 레일은 왼쪽 화면 밖으로, 호선 목록은
오른쪽 화면 밖으로 이동하고 즉시 입력을 차단해야 한다. 중앙의 이름 입력
팝업에서 이름을 확정하면 화면 아래 중앙에
`경로로 설정할 수로를 클릭하세요`, `Z: 한 칸 되돌리기`, `호선 생성`, `취소`를
포함한 경로 편집 모달이 나타나야 한다. 이름 입력 팝업부터 생성 흐름이 끝날
때까지 모든 선박은 외곽선과 내부색의 알파가 `0.5`여야 하며 생성 또는 취소
후에는 `1`로 복원되어야 한다. 같은 기간에 전체 맵 타일 경계에는 타일 폭
`0.02` 두께의 회색 반투명 그리드가 호선 아래, 수역 위에 표시되어야 한다.

일반 수로 타일을 인접 순서로 클릭하면 실제 호선과 같은 월드 경로가 마지막
타일까지 `0.2`초 동안 부드럽게 길어져야 한다. 첫 타일만 선택한 상태에서도
경로 폭과 같은 지름의 원형 리본이 보여야 하며, 연결되지 않은 열린 경로의 양
끝은 경로 폭 절반 반지름의 둥근 캡이어야 한다. 생성 초안은 기존 모든
호선보다 위에 표시되어야 한다. 마지막 타일이 첫 타일과 인접한 상태에서 첫
타일을 다시 클릭하면 첫 타일을 목록에 중복 추가하지 않고 초안을 폐쇄
루프로 전환해야 한다. 이 상태로 생성하면 폐쇄 경로 검증을 통과해야 하며,
`Z`를 한 번 누르면 타일을 제거하지 않고 다시 열린 초안으로 돌아가야 한다.
열린 초안 경로에서 같은 타일 간 이동이 한 번이면 방향 삼각형을, 왕복으로
중첩되면 두 이동 모두 흰 중앙선 형태로 다시 계산해야 한다. 그 외 반복 타일은
허용한다. `Z`를 누르면 마지막 구간이 반대 방향으로 줄어든 뒤 이전
중첩·비중첩 표시로 돌아가야 한다.

경로가 등록된 항구 타일을 처음 지날 때는 흰 중심과 호선색 외곽선의 원형
마커가 나타나고, 만난 순서대로 `1`부터 번호를 표시해야 한다. 해당 항구를
경로에서 되돌리면 마커도 축소되어 사라져야 한다. `호선 생성`은
`CreateRouteCommand`를 통해 호선과 경유 항구 호출을 함께 등록한다. 시작점과
끝점이 인접하지 않거나 일반 수로가 아닌 타일을 선택하면 상태 문구로 이유를
표시하고 상태는 변경하지 않는다. 이름 또는 경로 단계에서 `취소`하면 초안
오브젝트를 제거하고 모드 레일과 호선 목록을 원래 위치로 복구해야 한다.
초안의 항구 후보는 기존 호선 호출이 아니라 `GameState.Ports`에서 조회하므로
아직 어떤 호선에도 배정되지 않은 새 건물 항구도 감지해야 한다.

호선을 선택하면 화면 아래에 호선 이름과 항구 순서가 표시되어야 한다.
각 항구 버튼의 화물 규칙은 품목 아이콘으로 요약되며, 아이콘 오른쪽 아래의
`+`는 선박 선적, `-`는 선박 하적을 뜻한다. 규칙이 없으면 `화물 규칙 없음`을
표시한다. 항구 버튼을 눌러 연 편집 행에도 같은 아이콘과 선적·하적 기호가
표시되고, 선적·하적 버튼을 바꾸면 기호 색과 부호가 함께 갱신되어야 한다.
선택 호선의 각 항구에는 전체 지름 `0.5` 안에 두께 `0.1`의 호선색 외곽선과
흰 중심을 가진 원형 마커가 표시되어야 한다. 흰 중심에는 하단 항구 순서
목록과 같은 호출 순서 번호가 Cafe24 TMP의 짙은 회색 텍스트로 표시되어야
한다. 마커와 번호는 선택 순간 월드 스케일 `0`에서 시작해 `0.24`초 동안
부드럽게 원래 크기로 커져야 한다.
`진행 방향 반전`은 `SetRouteCommand`를 통해 타일 순서를 반대로 저장하고 기존
항구 호출은 같은 호선 ID를 계속 참조해야 한다. 항구 버튼을 누르면 화물 규칙
팝업이 열린다. 각 행은 `[아이템]을 [수량]개까지 선적` 또는
`[아이템]을 [수량]개까지 남기고 하적` 문장으로 표시한다. 작업 버튼으로
선적·하적을 전환하고 수량 하나를 바꾼 뒤 `저장`을 누르면
`SetCargoRulesCommand` 검증을 거쳐 해당 항구 호출에 반영되어야 한다.

건설 모드에서는 오른쪽 패널에 `자원`, `생산`, `물류` 대분류 탭과 해당
건물 카드가 2열 그리드로 표시되고, 건설 비용은 아이템 이름 없이 아이콘과
수량만 나열되어야 한다. 건물을 선택하면 마우스가 가리키는
격자 위치에 반투명 건물 고스트와 검은 항구 방향 삼각형이 표시되어야 한다.
점유·표면·맵 경계 또는 항구 수역 연결 조건을 만족하지 않으면 고스트 전체가
빨간색으로 바뀌어야 한다. `R`을 누르면 건물 모양과 고정 항구가 함께 시계
방향으로 90도 회전한다. 유효한 위치를 클릭하면 현재 회전을 포함한
`BuildBuildingCommand`를 통해 맵 점유와 건물 오브젝트가 함께 추가되어야 한다.
설치된 건물의 검은 삼각형은 건물 자식 오브젝트로 남아 연결 수역을 향해야
한다. 그 수역을 기존 호선이 지나면 선택 호선 마커, 항구 수와 하단 순서
목록이 건설 직후 갱신되어야 한다. 설치 불가 위치를 클릭하면 상태 문구에
실패 이유가 표시되고 맵은 바뀌지 않아야 한다.
선택된 건물 카드를 다시 누르거나 `ESC`를 누르면 배치 선택과 고스트가
취소되어야 한다. 건물을 선택한 동안에는 오른쪽 패널 하단에서 상세 패널이
올라오며 건물 스프라이트, 이름, 데이터 정의의 설명과 건설 재료별
`현재 보유량 / 필요량`을 표시해야 한다. 건설 성공 후에는 차감된 현재
보유량이 즉시 갱신되어야 한다. 선택된 동안 다른 생산·운송·수출 처리로
플레이어 인벤토리가 바뀌어도 현재 보유량은 매 프레임 최신 값으로 갱신된다.
상세 패널의 아래쪽 진입 변위는 `180`으로, 패널 높이보다 작게 설정한다.

Game 뷰의 종횡비를 16:9, 16:10, 4:3으로 바꾸어도 카드는 왼쪽 위 여백을
유지하고 잘리지 않아야 한다. Canvas는 1920×1080 기준,
`Scale With Screen Size / Match 0.5`로 너비와 높이 변화에 균형 있게 대응한다.
호선·건설 패널은 오른쪽 위아래에 고정되고, 항구 순서 창은 남은 가로 폭을
채우며 화면 왼쪽·아래와 오른쪽 패널 사이에 24px 여백을 유지하고 겹치지
않아야 한다.

모드 패널은 오른쪽에서 0.24초 동안 슬라이드하고, 항구 순서 창은 아래에서
0.24초 동안 올라오며, 화물 규칙 팝업은 페이드해야 한다. 진행 막대는 값이
바뀔 때 0.25초 동안 보간되고 버튼은 호버·누름 상태에서 크기가 부드럽게
변해야 한다.

자동 검증은 EditMode의 `Canel.Game.PrototypeUI.Tests`를 실행한다. 공통 프리팹
구성, 진행 막대 범위, HUD의 중첩 프리팹과 앵커, Scene의 Canvas 설정, 모드
전환과 중첩 호선 선택 순환을 검증한다.

## 2. 기능 사용법

공통 패널, 버튼과 진행 막대는 `Prefabs` 폴더의 프리팹을 중첩해 사용한다.
버튼의 표시 상태는 `UiButtonView`, 진행률은 `UiProgressBar`를 통해 변경한다.

```csharp
button_view.SetLabel("재생");
button_view.SetSelected(true);
progress_bar.SetProgress(current / (float)required);
```

텍스트는 `Resources/Fonts/Cafe24PROSlimFit SDF.asset`을 통해 로드한다. 원본
TTF는 `Assets/TextMesh Pro/Fonts/Cafe24PROSlimFit.ttf`이며 빌더가 한글 UI
글리프를 단일 2048 atlas에 미리 채운다. 런타임에서 생성한 행에도
`PrototypeUiFont.ApplyTo`를 호출해 같은 TMP 폰트를 적용한다.

둥근 모서리는 기능 폴더에서 추적하는 `Art/RoundedRectangle.png` 단일
Sprite를 사용한다. 빌더의 `ApplyRounded`가 모든 Image를 `Sliced`로 설정하고
`pixelsPerUnitMultiplier`를 `49.609375 / radius`로 계산하므로 원하는 반지름만
전달하면 패널 크기와 무관하게 모서리 비율이 유지된다.

`PrototypeHudController`가 `Start`에서 `PrototypeBootstrap`과
`SimulationRunner`를 찾아 수출 카드를 초기화한다. 카드는 수출 시스템의
읽기 전용 API만 조회하며, 시간 제어는 Runner의 공개 API를 사용한다.
같은 컨트롤러는 기본 모드 좌클릭만 `PrototypeWorldView`의 실제 보간 선박
위치와 맵 건물 점유 정보로 검사하고 `WorldInventoryPopup.prefab`을 연다.
호선·건설 모드의 기존 입력 분기는 변경하지 않는다.

`PrototypeUiState`가 현재 모드와 선택 호선을 소유한다. `ModeRailView`,
`RoutePanelView`, `RouteOverlayView`는 이 상태의 이벤트를 구독한다.
`RoutePanelView`는 생성 흐름 동안 모드 레일과 목록의 공통
`UiAnimatedVisibility`만 제어한다. 호선 생성은 UI가 시뮬레이션 컬렉션을 직접
수정하지 않고 `GameApplication.Execute(new CreateRouteCommand(...))`를
사용한다.

`RouteOverlayView`는 각 호선을 월드 공간 `MeshRenderer`로 만들고 처음 표시된
순서에 따라 정렬값을 높인다. 생성 초안과 항구 마커에는 별도 상위 정렬값을
사용하되 모두 선박 아래에 둔다. 생성 그리드는 수역보다 위, 모든 호선보다
아래인 별도 정렬값을 사용한다. `RoutePathMeshBuilder`는 선박과 같은
`RoundedRoutePath`의 공개 선·원호 요소로 호선색 리본, 열린 끝의 둥근 캡,
중첩 중앙선과 방향 정삼각형 메시를 생성한다. `RoutePathTopology`는 방향을
무시한 동일 타일 간 이동 횟수로 중첩 구간을 판정한다. 생성 초안은 닫히지
않은 `RoundedRoutePath`와 같은 메시 빌더를 사용하며, 첫 타일은 원형 메시로
표시하고 마지막 점을 보간해 경로를 늘리거나 줄인다. 시작 타일을 다시
선택하면 `RouteDraftSession.IsClosed`를 사용해 같은 타일열을 폐쇄
`RoundedRoutePath`로 다시 만든다.

`RouteStopPanelView`도 같은 선택 상태를 구독해 선택 호선의 항구 호출을
순서대로 표시한다. `CargoRuleModalView`는 각 품목을
`CargoRuleEditorRow.prefab`으로 만들고 저장 시 아래처럼 Command를 실행한다.
`ItemIcon.prefab`은 아이템 ID를 `PrototypeItemIconProvider`에 전달해 공통
아이콘을 표시하고, `CargoRuleBadge.prefab`은 이 아이콘에 선적·하적 부호를
덧붙인다.

```csharp
application.Execute(new SetCargoRulesCommand(port_call_id, cargo_rules));
```

`BuildPanelView`는 `GameState.BuildingDefinitions`의 표시 이름과 대분류를
읽어 카드를 만들며, `BuildingGhostView`와 실제 Command가 동일한
`BuildingPlacementValidator`로 회전된 점유 영역과 항구 연결을 판정한다.
배치는 동일한 애플리케이션 API를 사용하고 성공 시 `RoutesChanged`를 알려
선택 호선 마커·목록·하단 항구 순서를 함께 갱신한다.

```csharp
application.Execute(
    new BuildBuildingCommand(
        instance_id,
        building_definition_id,
        tile,
        BuildingRotation.Clockwise90));
```

프리팹이나 Scene 구성을 바꿀 때는 `PrototypeUiPrefabBuilder`를 수정한 뒤
메뉴를 다시 실행한다. 생성된 prefab과 Scene 변경도 소스 관리 대상이다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `PrototypeUiPalette.cs` | 시안 2의 공통 라이트 컬러 팔레트 |
| `PrototypeUiFont.cs` | 런타임 생성 TMP 텍스트에 Cafe24 폰트 적용 |
| `UiButtonView.cs` | 공통 버튼 라벨과 선택 상태 표현 |
| `UiButtonMotion.cs` | 버튼 호버·누름 크기 애니메이션 |
| `UiInputFieldView.cs` | 공통 검색 입력 필드 접근 |
| `UiProgressBar.cs` | 0~1 진행률과 애니메이션·즉시 반영 방식 지원 |
| `ItemIconView.cs` | 공통 아이템 ID를 카탈로그 Sprite로 표시 |
| `CargoRuleBadgeView.cs` | 아이템 아이콘과 선적·하적 부호를 한 배지로 표시 |
| `InventoryItemRowView.cs` | 월드 재고 팝업의 아이템 아이콘·이름·수량 행 표시 |
| `WorldInventoryPopupView.cs` | 선택 선박을 추적하거나 건물 위에 고정되는 재고 표시와 선박 호선·파괴 동작 |
| `VesselRouteModalView.cs` | 선택 선박의 현재 호선과 전체 호선 목록을 표시하고 배정 Command 실행 |
| `VesselClickPriority.cs` | 호선 모드에서 첫 클릭은 선박, 후속 클릭은 아래 호선으로 분기 |
| `RouteTileSnap.cs` | 포인터에서 가장 가까운 선택 호선 경로 타일 계산 |
| `RouteIdSequence.cs` | 삭제된 호선 ID를 재사용하지 않는 플레이어 호선 ID 순번 관리 |
| `VesselPlacementGhostView.cs` | 선박 추가 위치와 배치 가능 여부를 월드 고스트로 표시 |
| `UiAnimatedVisibility.cs` | 패널의 페이드·슬라이드·스케일 전환 |
| `ExportGoalCardLayout.cs` | 품목 수와 펼침 상태에 따른 카드 높이·그룹 위치 계산 |
| `ExportRequirementOrdering.cs` | 수출 품목을 달성률과 ID로 안정적으로 정렬 |
| `ExportRequirementRowView.cs` | 아이템별 현재량, 목표량과 진행률 표현 |
| `ExportGoalCardView.cs` | 수출 상태, 수동 수출 버튼, 접힘·펼침, 행 이동 애니메이션과 시간 제어 |
| `PrototypeUiState.cs` | 현재 UI 모드와 선택 호선 상태 및 이벤트 |
| `ModeRailView.cs` | 기본·호선·건설 모드 전환 |
| `RouteNameModalView.cs` | 새 호선 이름 입력과 빈 이름 검증 |
| `RouteDraftPanelView.cs` | 경로 편집 안내·진행 상태와 생성·취소 요청 |
| `RouteDraftSession.cs` | 인접 수로 선택, 반복 경로, 되돌리기와 항구 방문 순서 |
| `RouteCreationGridMeshBuilder.cs` | 생성 모드용 해상도 독립 회색 반투명 월드 그리드 메시 생성 |
| `RouteTileSelection.cs` | 중첩 타일의 호선 선택 순환 |
| `RouteListRowView.cs` | 호선 색, 이름, 선박 수와 항구 수 행 표시 |
| `RoutePanelView.cs` | 검색 목록, 호선 초안과 Command 실행 |
| `RoutePathTopology.cs` | 반복된 타일 간 이동을 중첩 구간으로 판정 |
| `RoutePathMeshBuilder.cs` | 공유 경로 기하로 호선색·반환점·중앙선·방향 삼각형 월드 메시 생성 |
| `RoutePortMarkerMeshBuilder.cs` | 선택 호선 항구의 흰 중심·호선색 외곽선 원형 메시 생성 |
| `RouteOverlayView.cs` | 호선별 월드 경로와 열린 생성 초안의 길이·항구 마커 애니메이션 |
| `PortStopButtonView.cs` | 항구 순서 버튼의 이름과 화물 규칙 요약 표시 |
| `RouteStopPanelView.cs` | 선택 호선의 항구 순서와 경로 반전 조작 |
| `CargoRuleEditorRowView.cs` | 품목별 선적 목표량 또는 하적 후 잔량을 문장형 단일 입력으로 편집 |
| `CargoRuleModalView.cs` | 항구 호출의 화물 규칙 편집과 Command 실행 |
| `BuildingDetailCostView.cs` | 건설 재료 아이콘과 현재 보유량·필요량 표시 |
| `BuildingDetailPanelView.cs` | 선택 건물 스프라이트, 이름, 설명과 건설 재료 상세 표시 |
| `BuildingCostView.cs` | 건설 비용의 아이템 아이콘과 수량 표시 |
| `BuildingCardView.cs` | 건물 카탈로그 카드의 이름, 크기, 건설 비용과 선택 상태 표시 |
| `BuildingGhostView.cs` | 회전된 건물 셀·항구 방향과 배치 유효성 색상 미리보기 |
| `BuildPanelView.cs` | 건물 대분류 탭, 선택 토글, 상세 패널, 고스트·회전과 Command 배치 |
| `PrototypeHudController.cs` | Prototype 월드, HUD, 포인터 고스트와 맵 클릭·회전 입력 연결 |
| `Editor/PrototypeUiPrefabBuilder.cs` | TMP 폰트·슬라이스 Sprite·프리팹 생성과 Scene 설치 |
| `Tests/PrototypeUiPrefabTests.cs` | prefab 재사용 구조와 해상도 대응 설정 검증 |
| `Tests/RouteUiStateTests.cs` | 모드 상태와 중첩 호선 순환 검증 |

의존 방향은
`PrototypeUI → Prototype/Commands/Exports/GridMap/Logistics/Production/Routes/Simulation`
이다.
호선 색은 `Prototype.RouteColorProvider`를 사용해 월드의 선박 색과 일치시킨다.
시뮬레이션 기능은 UI를 참조하지 않는다. 현재 구현 범위는 수출 카드, 모드
레일, 호선 목록·검색·추가, 항구 순서와 화물 규칙 편집, 건설 대분류와 배치다.
현재 건설 결과는 맵 점유와 월드 오브젝트까지 반영하며 생산·물류 런타임
시스템 인스턴스 생성은 아직 건설 Command의 책임 범위에 포함하지 않는다.
