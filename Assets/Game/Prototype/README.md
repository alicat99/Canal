# 최소 재미 프로토타입

## 1. 기능 검증 방법

`Assets/Game/Prototype/Prototype.unity`를 열고 Play Mode를 시작한다. Scene에는
다음 구성이 있어야 한다.

- `Main Camera`와 `Directional Light`
- `Prototype` GameObject
- `SimulationRunner`, `PrototypeBootstrap`, `PrototypeCommandPanel`,
  `PrototypeFeedbackView`, `GridMapGizmo`
- `SimulationSettings` 에셋이 연결된 `SimulationRunner`

Game 뷰 왼쪽에는 Command 조작 패널, 오른쪽에는 15×11 고정 맵이 표시된다.
호선은 생성 순서대로 빨강·보라·노랑·민트색으로 구분되며, 선박 박스에는 호선
첫 글자와 총 화물량이 표시된다.
선박 색상은 흰색 이동, 노란색 추종, 빨간색 반대 방향 감속, 주황색 대기, 회색
정박을 뜻한다. 상단에서 수출 요구와 잔여 tick을 확인하고 일시정지·1/4배속을
전환할 수 있다. 아무 명령도 입력하지 않으면 고정 운송 구성이 세 주문을 모두
완료해 `수출 성공`으로 끝나야 한다.

검증된 Game 뷰는 `Validation/prototype-playmode-verified.png`에 기록되어 있다.

자동 검증은 EditMode의 `Canel.Game.Prototype.Tests`를 실행한다. 최대 1,500
tick 동안 생산·항구·교통·수출을 통합 실행해 세 수출 주문을 모두 완료하는지
검증한다. 전체 기능 회귀 검증은 모든 EditMode 테스트를 실행한다.

## 2. 기능 사용법

Scene 구성의 진입점은 `PrototypeBootstrap`이다. `Awake`에서
`PrototypeWorldFactory.Create()`로 순수 시뮬레이션 상태를 만들고 같은
GameObject의 Runner와 두 UI에 전달한다.

```csharp
var world = PrototypeWorldFactory.Create();
var clock = new SimulationClock(0.1f, world.Systems);
clock.Advance(frame_seconds);
```

`PrototypeWorld`에서 맵, 호선, 선박, 교통 상태, 수출 상태,
`GameApplication`을 읽을 수 있다. 상태 변경은 `world.Application.Execute`로만
수행한다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `PrototypeWorld.cs` | 통합 시뮬레이션의 공개 상태와 시스템 묶음 |
| `PrototypeWorldFactory.cs` | 고정 맵 콘텐츠, 생산·호선·창고·수출 구성 연결 |
| `PrototypeBootstrap.cs` | 순수 월드를 Unity Runner와 UI에 연결 |
| `PrototypeFeedbackView.cs` | 호선, 화물, 교통 상태와 수출 현황 표시 |
| `Tests/PrototypeWorldTests.cs` | 전체 시스템 500-tick 통합 검증 |

`PrototypeWorldFactory`의 콘텐츠 수치만 프로토타입 범위다. 생산, 재고, 호선,
교통, 창고, Command와 수출 규칙은 각 정식 기능 어셈블리의 구현을 그대로
사용한다. 현재 플레이어가 새로 배치한 건물은 점유 레이어와 Command 검증까지
반영되며, 런타임 생산/항구 인스턴스 생성은 이 프로토타입 범위에 포함하지 않는다.
