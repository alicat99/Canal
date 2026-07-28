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

Game 뷰의 종횡비를 16:9, 16:10, 4:3으로 바꾸어도 카드는 왼쪽 위 여백을
유지하고 잘리지 않아야 한다. Canvas는 1920×1080 기준,
`Scale With Screen Size / Match 0.5`로 너비와 높이 변화에 균형 있게 대응한다.

자동 검증은 EditMode의 `Canel.Game.PrototypeUI.Tests`를 실행한다. 공통 프리팹
구성, 진행 막대 범위, HUD의 중첩 프리팹과 앵커, Scene의 Canvas 설정을
검증한다.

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

프리팹이나 Scene 구성을 바꿀 때는 `PrototypeUiPrefabBuilder`를 수정한 뒤
메뉴를 다시 실행한다. 생성된 prefab과 Scene 변경도 소스 관리 대상이다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `PrototypeUiPalette.cs` | 시안 2의 공통 라이트 컬러 팔레트 |
| `PrototypeUiFont.cs` | 런타임 한글 동적 폰트를 모든 UGUI Text에 적용 |
| `UiButtonView.cs` | 공통 버튼 라벨과 선택 상태 표현 |
| `UiProgressBar.cs` | 0~1 진행률 표현 |
| `ExportRequirementRowView.cs` | 아이템별 현재량, 목표량과 진행률 표현 |
| `ExportGoalCardView.cs` | 수출 상태 읽기와 시간 제어 버튼 연결 |
| `PrototypeHudController.cs` | Prototype 월드와 HUD 초기화 연결 |
| `Editor/PrototypeUiPrefabBuilder.cs` | 공통·전용 프리팹 생성과 Scene 설치 |
| `Tests/PrototypeUiPrefabTests.cs` | prefab 재사용 구조와 해상도 대응 설정 검증 |

의존 방향은 `PrototypeUI → Prototype/Exports/Production/Simulation`이다.
시뮬레이션 기능은 UI를 참조하지 않는다. 현재 구현 범위는 수출 카드와 공통
UGUI 기반이며, 모드 레일과 호선·건설 패널은 같은 Canvas와 공통 프리팹 위에
순차 추가한다.
