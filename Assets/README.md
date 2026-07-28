# Assets 개발 지침

## 최상위 폴더와 네임스페이스

직접 작성하는 게임 코드는 `Assets/General` 또는 `Assets/Game` 아래에 둔다.

| 폴더 | 루트 네임스페이스 | 책임 |
|---|---|---|
| `Assets/General` | `Canel.General` | 특정 게임 규칙이나 게임 Scene에 의존하지 않는 범용 기능 |
| `Assets/Game` | `Canel.Game` | Canel의 게임 규칙, 콘텐츠 및 게임 Scene에서만 사용하는 기능 |

`Canel.General`은 `Canel.Game`에 의존하지 않는다. `Canel.Game`은 필요한 경우
`Canel.General`을 사용할 수 있다.

기능이 다른 프로젝트에서도 게임 규칙을 몰라도 사용할 수 있을 때만
`General`에 둔다. 아이템, 건물, 선박, 호선, 생산, 수출 주문처럼 Canel의
도메인 개념을 사용하는 기능은 `Game`에 둔다.

Unity 패키지나 프로젝트 설정에 의해 위치가 정해지는 에셋은 이 구분의 예외로
둘 수 있다.

현재 예외 폴더는 다음과 같다.

| 폴더 | 책임 |
|---|---|
| `Assets/Settings` | URP, 입력 액션과 Unity 프로젝트 템플릿 설정 |
| `Assets/TextMesh Pro` | TextMesh Pro가 고정 경로에서 관리하는 리소스와 원본 폰트 |

## 네임스페이스 분리 기준

모든 기능 또는 폴더마다 네임스페이스를 만들지 않는다. 기본적으로 해당 최상위
루트 네임스페이스를 사용하고, 다음 조건 중 하나를 만족하는 의미 있는 경계에만
하위 네임스페이스를 추가한다.

- 외부에서 독립된 공개 API로 사용하는 기능이다.
- 같은 이름의 타입이 생길 가능성이 높아 구분이 필요하다.
- 기능의 코드 양과 책임이 커져 루트 네임스페이스에 두면 탐색이 어려워진다.

하위 네임스페이스는 기능 이름을 사용한다. 폴더 구조를 기계적으로 모두
네임스페이스에 반영하지 않는다.

```csharp
namespace Canel.General;

namespace Canel.General.Grid;

namespace Canel.Game;

namespace Canel.Game.Routes;
```

작은 기능은 `Canel.General` 또는 `Canel.Game`에 그대로 둔다. `Scripts`,
`Runtime`, `Components`, `Models`처럼 파일 종류나 구현 형태를 나타내는 이름은
네임스페이스로 사용하지 않는다. Editor 전용 코드와 테스트 코드는 컴파일 경계가
필요할 때 각각 `.Editor`, `.Tests` 네임스페이스를 사용할 수 있다.
