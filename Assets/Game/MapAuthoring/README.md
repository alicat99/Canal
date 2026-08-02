# 맵 저작

## 1. 기능 검증 방법

`Assets/Game/MapAuthoring/PrototypeMapEditor.unity`를 열고 `Map Authoring Canvas`
오브젝트를 선택한다. Inspector에서 Brush를 `Water`, `Sea`, `Copper Ore`,
`Export Port` 등으로 바꾼 뒤 Scene 뷰에서 왼쪽 클릭 또는 드래그한다. 타일 색과
표식이 즉시 바뀌고 `PrototypeMapDefinition.asset`에 Undo 가능한 변경으로
기록되어야 한다. 수출항은 Inspector의 방향으로 검은 방향점이 나타나며, 그
방향의 수로와 다른 인접면의 바다가 모두 칠해지면 유효 안내가 표시된다.
같은 Inspector의 `초기 카메라`에서 `현재 Scene 뷰로 설정`을 누르면 현재 Scene
뷰 중심과 줌이 맵 에셋에 저장되고, Prototype Play 시작 구도에 적용되어야 한다.
`직접 설정`을 끄면 맵 중심과 기본 줌을 사용하는 기존 자동 구도로 돌아간다.

Unity 상단 메뉴의 `Canel > Scenes > Open Map Editor Scene`과
`Open Prototype Scene`을 각각 선택해 두 Scene이 전환되는지 확인한다. 수정된
Scene이 있으면 저장 확인 창이 먼저 나타나며, 취소하면 Scene이 전환되지 않아야
한다.

에셋을 저장하고 `Assets/Game/Prototype/Prototype.unity`를 Play하면 새 표면,
자원, 장애물, 수출항 위치와 방향이 그대로 사용되어야 한다. 자동 검증은
EditMode의 `Canel.Game.MapAuthoring.Tests`와 `Canel.Game.Prototype.Tests`를
실행한다.

## 2. 기능 사용법

런타임에서는 Resources의 `PrototypeMapDefinition`을 읽는
`PrototypeMapFactory.Create()`를 사용한다. 다른 맵을 직접 구성할 때는 에셋의
`CreateMapState()`를 호출한다.

```csharp
var definition = Resources.Load<MapDefinitionAsset>(
    MapDefinitionAsset.DefaultResourcePath);
var map = definition.CreateMapState();
var export_port = definition.ExportPortPosition;
var docking_tile = definition.ExportPortDockingTile;
var camera_position = definition.InitialCameraPosition;
var camera_size = definition.InitialCameraOrthographicSize;
```

Scene 편집 상세 절차는 `Docs/User/맵 편집과 적용.md`를 참고한다.
Unity 상단의 `Canel > Scenes` 메뉴를 사용하면 프로젝트 창에서 Scene 에셋을
찾지 않고도 맵 편집 Scene과 프로토타입 플레이 Scene을 전환할 수 있다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `MapDefinitionAsset.cs` | 맵 크기, 평면 타일 데이터, 수출항 위치·방향과 선택적 초기 카메라 구도를 직렬화하고 `GridMapState`로 변환 |
| `MapDirection.cs` | 수출항의 네 방향과 격자 오프셋 변환 |
| `MapAuthoringBrush.cs` | Scene 페인팅 도구 종류 |
| `MapAuthoringCanvas.cs` | 편집 Scene의 브러시 적용과 맵 Gizmo 표시 |
| `Editor/MapAuthoringCanvasEditor.cs` | Scene 뷰 마우스 드래그, 초기 카메라 구도 캡처, Undo와 유효성 안내 |
| `Editor/CanalSceneMenu.cs` | 상단 `Canel` 메뉴의 맵 편집·프로토타입 Scene 전환 |
| `Tests/MapDefinitionAssetTests.cs` | 타일 변환, 크기 변경 보존, 수출항·바다 경계와 메뉴 대상 Scene 검증 |

의존 방향은 `MapAuthoring → GridMap/Simulation`, `Prototype → MapAuthoring`이다.
Editor 어셈블리만 `UnityEditor`에 의존하며 런타임 변환에는 편집 API가 들어가지
않는다. Prototype은 저작된 수출항만 시작 건물로 등록하고 다른 건물·호선·선박을
자동 생성하지 않는다. 따라서 Play Mode의 시작 상태는 저장한 맵과 어긋나는
고정 물류 콘텐츠를 포함하지 않는다.
