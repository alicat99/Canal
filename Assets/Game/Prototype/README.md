# 최소 재미 프로토타입

## 1. 기능 검증 방법

`Assets/Game/Prototype/Prototype.unity`를 열고 Play Mode를 시작한다. Scene에는
다음 구성이 있어야 한다.

- `Main Camera`와 `Directional Light`
- `Prototype` GameObject
- `SimulationRunner`, `PrototypeBootstrap`, `PrototypeWorldView`
- `Main Camera`의 `PrototypeMapCameraController`
- `SimulationSettings` 에셋이 연결된 `SimulationRunner`

Game 뷰에는 36×24 고정 맵이 실제 `GameObject`로 표시된다. 남쪽 두 행은
넓은 바다이고 수출항은 바다와 내륙 수로 사이에 놓인다. 육지, 수로, 바다,
자원, 지형, 건물과 선박이 서로 다른 색과 크기로 구분되어야 한다. 선박 색상은
밝은색 이동, 노란색 추종, 빨간색 반대 방향 감속, 주황색 대기, 회색 정박을
뜻한다.

마우스 오른쪽 버튼을 누른 채 드래그하면 맵이 패닝되고 휠을 굴리면 줌이
변경된다. 최대 축소 상태에서도 맵 전체가 한 화면에 들어오지 않아야 한다.
어느 방향으로 이동하거나 화면 비율이 바뀌어도 카메라 배경이 드러나지 않아야
한다. `EventSystem`이 UI 위 포인터를 감지하는 동안에는 패닝과 줌 입력을
처리하지 않는다.

첫 번째 `복합 수출 목표`는 UI 확장 검증을 위해 임시로 여덟 품목을 포함한다.
구리 원석·석탄·제련 구리는 0에서 시작하고 기존 운송으로 채워져 달성률에 따라
목록 순서가 바뀐다. 목표량은 각각 구리 원석 160, 석탄 120, 제련 구리 80이며,
제한 시간은 6,000 tick(정상 속도 10분)이다. 긴 첫 프레임으로 약 8초가
진행되어도 시연 상태가 충분히 남는다. 목재·곡물·소금·석재·공구는 목표량의
정확히 50%로 시작하며 추가 공급원이 없으므로, 주문은 제한 시간이 끝날 때까지
유지되고 최종적으로 실패한다. 첫 화면에서 `전체 8` 버튼을 눌러 카드 확장과
여덟 행을 충분히 확인할 수 있다.

`x4`로 배속하면 한 프레임에 여러 tick이 실행되어도 선박이 각 tick의 타일을
순서대로 지나가야 한다. 경로 모서리를 대각선으로 건너뛰거나 최종 위치를 향해
뒤늦게 따라가면 안 된다.

검증된 Game 뷰는
`Validation/prototype-world-gameobjects.png`에 기록되어 있다.

자동 검증은 EditMode의 `Canel.Game.Prototype.Tests`를 실행한다. 시연 주문의
실제 운송 세 품목은 0, 나머지 다섯 품목은 50% 재고로 시작하고, 공급원이 없는
품목 때문에 6,000 tick 동안 첫 주문이 유지된 뒤 실패하는지 검증한다. 고정
맵에 중앙 루프, 구리 2지선, 석탄 1지선, 자원과 해안 수출항이 포함되는지도
함께 검증한다. 전체 기능 회귀 검증은 모든 EditMode 테스트를 실행한다.

## 2. 기능 사용법

Scene 구성의 진입점은 `PrototypeBootstrap`이다. `Awake`에서
`PrototypeWorldFactory.Create()`로 순수 시뮬레이션 상태를 만들고 같은
GameObject의 Runner와 `PrototypeWorldView`에 전달한다.

```csharp
var world = PrototypeWorldFactory.Create();
var clock = new SimulationClock(0.1f, world.Systems);
clock.Advance(frame_seconds);
```

프로토타입의 고정 위상만 필요하면 `PrototypeMapFactory.Create()`를 사용한다.
반환한 맵은 호출자마다 독립된 상태다.

`PrototypeWorld`에서 맵, 아이템 표시 정의, 호선, 선박, 호선별 항구 호출,
교통 상태, 수출 상태, `GameApplication`을 읽을 수 있다. 상태 변경은
`world.Application.Execute`로만 수행한다.

카메라는 `PrototypeBootstrap`이 `PrototypeWorldView.WorldBounds`와
`FocusPoint`를 전달해 초기화한다. `PrototypeMapCameraController`는 현재 화면
비율과 직교 카메라 크기를 사용해 이동 범위를 매 프레임 제한한다.
`PrototypeWorldView.Initialize(world, runner)`에 Runner를 전달하면 tick마다
선박 위치가 웨이포인트로 기록되어 배속 중에도 경로 순서를 보존한다.
Canvas 오버레이나 맵 선택 입력은 `PrototypeWorldView.GridToWorldPosition`과
`TryWorldToGrid`를 사용해 고정 셀 크기와 화면 좌표를 변환한다.
건설 Command가 성공한 뒤 `PrototypeWorldView.RefreshBuildings()`를 호출하면
맵 점유 상태를 기준으로 건물 GameObject만 다시 생성한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `PrototypeWorld.cs` | 통합 시뮬레이션의 공개 상태, 표시 정의·항구 호출과 시스템 묶음 |
| `PrototypeMapFactory.cs` | 최소 재미 검증용 고정 맵 위상 구성 |
| `PrototypeWorldFactory.cs` | 고정 맵 콘텐츠, 생산·호선·창고·8품목 수출 시연 구성 연결 |
| `PrototypeBootstrap.cs` | 순수 월드를 Unity Runner와 월드 표현에 연결 |
| `PrototypeWorldView.cs` | 맵·건물과 tick별 선박 이동 경로를 실제 GameObject로 표현 |
| `VesselMotionPath.cs` | 다중 tick 선박 위치를 순서대로 소비하는 표현용 웨이포인트 큐 |
| `PrototypeMapCameraController.cs` | 우클릭 패닝, 휠 줌과 맵 경계 제한 |
| `GridMapGizmo.cs` | 고정 맵을 Scene 뷰에서 확인하는 보조 도구 |
| `PrototypeCommandPanel.cs` | Command API를 호출하는 이전 IMGUI 검증 패널 |
| `PrototypeFeedbackView.cs` | 현재 Scene에서 제거된 이전 IMGUI 피드백 구현 |
| `Tests/PrototypeWorldTests.cs` | 통합 수출, 월드 생성과 카메라 경계 검증 |
| `Tests/VesselMotionPathTests.cs` | 다중 tick 경로의 모서리 순서와 중복 위치 제거 검증 |

`PrototypeWorldFactory`의 콘텐츠 수치만 프로토타입 범위다. 생산, 재고, 호선,
교통, 창고, Command와 수출 규칙은 각 정식 기능 어셈블리의 구현을 그대로
사용한다. 현재 플레이어가 새로 배치한 건물은 점유 레이어와 Command 검증까지
반영되며, 런타임 생산/항구 인스턴스 생성은 이 프로토타입 범위에 포함하지 않는다.
