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
`4×` 버튼은 각각 시뮬레이션 정지, 일반 속도와 빠른 속도를 선택한다. UI 위에서
우클릭 드래그나 휠을 조작해도 맵 카메라는 움직이지 않아야 한다.

왼쪽 중앙의 `기본`, `호선`, `건설` 버튼으로 모드를 바꾼다. 기본 모드에서는
호선 색이 보이지 않아야 한다. 호선 모드에서는 실제 호선 타일이 각 호선의
고유 색으로 표시되고 오른쪽에 검색 가능한 호선 목록이 나타나야 한다. 같은
타일에 여러 호선이 있으면 그 타일을 반복 클릭해 선택 호선을 순환한다.

오른쪽 위 `+ 호선`을 누른 뒤 일반 수로 타일을 인접 순서로 선택하고 `완료`를
누르면 `SetRouteCommand` 검증을 거쳐 새 호선이 목록과 오버레이에 추가되어야
한다. 시작점과 끝점이 인접하지 않거나 일반 수로가 아닌 타일을 선택하면 상태
문구로 이유를 표시하고 상태는 변경하지 않는다.

호선을 선택하면 화면 아래에 호선 이름과 항구 순서가 표시되어야 한다.
`경로 반전`은 `SetRouteCommand`를 통해 타일 순서를 반대로 저장하고 기존
항구 호출은 같은 호선 ID를 계속 참조해야 한다. 항구 버튼을 누르면 화물 규칙
팝업이 열린다. 품목별 적재·하역, 최소량과 최대량을 바꾼 뒤 `저장`을 누르면
`SetCargoRulesCommand` 검증을 거쳐 해당 항구 호출에 반영되어야 한다.

건설 모드에서는 오른쪽 패널에 `자원`, `생산`, `물류` 대분류 탭과 해당
건물 카드가 2열 그리드로 표시되어야 한다. 건물을 선택하고 빈 육지 타일을
클릭하면 `BuildBuildingCommand`를 통해 맵 점유와 건물 오브젝트가 함께
추가되어야 한다. 수로나 기존 건물, 지형 위에 배치하면 상태 문구에 실패
이유가 표시되고 맵은 바뀌지 않아야 한다.

Game 뷰의 종횡비를 16:9, 16:10, 4:3으로 바꾸어도 카드는 왼쪽 위 여백을
유지하고 잘리지 않아야 한다. Canvas는 1920×1080 기준,
`Scale With Screen Size / Match 0.5`로 너비와 높이 변화에 균형 있게 대응한다.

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

`PrototypeHudController`가 `Start`에서 `PrototypeBootstrap`과
`SimulationRunner`를 찾아 수출 카드를 초기화한다. 카드는 수출 시스템의
읽기 전용 API만 조회하며, 시간 제어는 Runner의 공개 API를 사용한다.

`PrototypeUiState`가 현재 모드와 선택 호선을 소유한다. `ModeRailView`,
`RoutePanelView`, `RouteOverlayView`는 이 상태의 이벤트를 구독하므로 각
패널이 서로를 직접 제어하지 않는다. 호선 생성은 UI가 시뮬레이션 컬렉션을
직접 수정하지 않고 `GameApplication.Execute(new SetRouteCommand(...))`를
사용한다.

`RouteStopPanelView`도 같은 선택 상태를 구독해 선택 호선의 항구 호출을
순서대로 표시한다. `CargoRuleModalView`는 각 품목을
`CargoRuleEditorRow.prefab`으로 만들고 저장 시 아래처럼 Command를 실행한다.

```csharp
application.Execute(new SetCargoRulesCommand(port_call_id, cargo_rules));
```

`BuildPanelView`는 `GameState.BuildingDefinitions`의 표시 이름과 대분류를
읽어 카드를 만들며 배치는 동일한 애플리케이션 API를 사용한다.

```csharp
application.Execute(
    new BuildBuildingCommand(instance_id, building_definition_id, tile));
```

프리팹이나 Scene 구성을 바꿀 때는 `PrototypeUiPrefabBuilder`를 수정한 뒤
메뉴를 다시 실행한다. 생성된 prefab과 Scene 변경도 소스 관리 대상이다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `PrototypeUiPalette.cs` | 시안 2의 공통 라이트 컬러 팔레트 |
| `PrototypeUiFont.cs` | 런타임 한글 동적 폰트를 모든 UGUI Text에 적용 |
| `UiButtonView.cs` | 공통 버튼 라벨과 선택 상태 표현 |
| `UiInputFieldView.cs` | 공통 검색 입력 필드 접근 |
| `UiProgressBar.cs` | 0~1 진행률 표현 |
| `ExportRequirementRowView.cs` | 아이템별 현재량, 목표량과 진행률 표현 |
| `ExportGoalCardView.cs` | 수출 상태 읽기와 시간 제어 버튼 연결 |
| `PrototypeUiState.cs` | 현재 UI 모드와 선택 호선 상태 및 이벤트 |
| `ModeRailView.cs` | 기본·호선·건설 모드 전환 |
| `RouteColorProvider.cs` | 호선 ID별 안정적인 표시 색 결정 |
| `RouteTileSelection.cs` | 중첩 타일의 호선 선택 순환 |
| `RouteListRowView.cs` | 호선 색, 이름과 선박 수 행 표시 |
| `RoutePanelView.cs` | 검색 목록, 호선 초안과 Command 실행 |
| `RouteOverlayView.cs` | 카메라를 추적하는 호선 타일 색 오버레이 |
| `PortStopButtonView.cs` | 항구 순서 버튼의 이름과 화물 규칙 요약 표시 |
| `RouteStopPanelView.cs` | 선택 호선의 항구 순서와 경로 반전 조작 |
| `CargoRuleEditorRowView.cs` | 품목별 적재·하역 및 최소·최대 입력 편집 |
| `CargoRuleModalView.cs` | 항구 호출의 화물 규칙 편집과 Command 실행 |
| `BuildingCardView.cs` | 건물 카탈로그 카드의 이름, 크기와 선택 상태 표시 |
| `BuildPanelView.cs` | 건물 대분류 탭, 카드 그리드와 Command 배치 |
| `PrototypeHudController.cs` | Prototype 월드, HUD와 맵 클릭 입력 연결 |
| `Editor/PrototypeUiPrefabBuilder.cs` | 공통·전용 프리팹 생성과 Scene 설치 |
| `Tests/PrototypeUiPrefabTests.cs` | prefab 재사용 구조와 해상도 대응 설정 검증 |
| `Tests/RouteUiStateTests.cs` | 모드 상태와 중첩 호선 순환 검증 |

의존 방향은
`PrototypeUI → Prototype/Commands/Exports/GridMap/Logistics/Production/Routes/Simulation`
이다.
시뮬레이션 기능은 UI를 참조하지 않는다. 현재 구현 범위는 수출 카드, 모드
레일, 호선 목록·검색·추가, 항구 순서와 화물 규칙 편집, 건설 대분류와 배치다.
현재 건설 결과는 맵 점유와 월드 오브젝트까지 반영하며 생산·물류 런타임
시스템 인스턴스 생성은 아직 건설 Command의 책임 범위에 포함하지 않는다.
