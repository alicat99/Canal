# 연구

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Research.Tests`를 실행한다. 루트 연구만 처음 표시되고,
완료한 연구의 직접 후속만 공개되는지 확인한다. 여러 선행 연구가 합쳐지는 노드는
일부 선행 연구 완료 시 보이되 모두 완료하기 전에는 잠겨야 한다. 요구 자원이
충분하면 연구 비용이 플레이어 인벤토리에서 차감되고, 부족하면 완료 상태와
인벤토리가 모두 유지되어야 한다. 순환 선후관계는 카탈로그 생성 시 거부되어야
한다. 카탈로그가 제한 모드일 때 초기 건물·선박만 공개되고, 완료 연구의 효과가
대상 건물·선박을 해금하거나 최대 호선 길이를 확장하는지도 검증한다.
프로토타입 카탈로그는 채굴장과 일반 선박만 처음 해금하고 호선 왕복 길이를
9칸으로 제한한다. 현재 에셋은 구리 원석 40개로 창고, 구리 원석 100개와 석탄
50개로 제련소를 해금한다. 제련소 뒤에는 석탄 30개와 제련 구리 1개를 요구하는
35칸 호선 연구가 이어지고, 그 뒤 제련 구리 40개를 사용하는 호선 길이 무제한
연구가 공개된다. 무제한 연구 완료 후 `MaximumRouteLength`는
`int.MaxValue`여야 한다. 이 수치와 연결은 아래 연구 트리 편집기에서 바꿀 수
있으므로 자동 테스트는 특정 중간 연구 ID가 아닌 무제한 연구의 실제 선행 노드를
따라 검증한다.

## 2. 기능 사용법

`ResearchDefinition`으로 연구 ID, 표시 이름, 설명, 그래프 위치, 비용과 선행
연구를 정의한다. 정의 목록으로 `ResearchCatalog`을 만들고 플레이어 인벤토리와
함께 `ResearchApplication`을 구성한다.

```csharp
var progress = new ResearchProgress();
var research = new ResearchApplication(catalog, progress, player_inventory);
var result = research.Research(new DefinitionId("basic_logistics"));
```

Unity 콘텐츠는 `ResearchCatalogAsset`에 저작한다. 각 노드는 아이콘과 위치를
추가로 가지며 `ToCatalog()`으로 Scene에 의존하지 않는 런타임 정의를 만든다.
`GetNodeState`는 `Hidden`, `Locked`, `Available`, `Completed` 중 하나를 반환한다.
카탈로그의 초기 건물·선박 ID와 초기 최대 호선 길이는 연구 전 진행 상태를
정의한다. 각 연구의 `Effects`에는 건물 해금, 선박 해금 또는 최대 호선 길이
설정을 넣는다. `ResearchApplication`은 Command 계층의 `IGameProgression`을
구현하므로 `GameState`에 전달하면 UI뿐 아니라 실제 건설·구매 Command도 같은
해금 상태를 사용한다.

`Canel > Research > Research Tree Editor`를 열고 `ResearchCatalogAsset`을
선택하면 전용 그래프 도구가 열린다. 노드는 드래그해 배치하고 휠로 확대·축소,
가운데 버튼 또는 `Alt + 좌클릭` 드래그로 패닝한다. 선행 노드를 선택하고
`후속 연결`을 누른 뒤 후속 노드를 클릭하면 선후관계가 추가된다. 오른쪽
Inspector에서 ID, 이름, 설명, 아이콘과 요구 자원을 수정하고 선행 관계를
제거할 수 있다. `검증`은 중복 ID, 누락된 선행 연구와 순환을 확인한다.
초기 해금 ID와 초기 길이, 노드별 해금 대상 및 길이 효과는
`PrototypeResearchCatalog` 에셋 Inspector에서 수정한다. 메뉴의
`Canel > Research > Create Prototype Catalog`는 이 에셋을 위 프로토타입
기본값으로 다시 생성하므로 수동 편집 뒤에는 실행하지 않는다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `ResearchDefinition.cs` | 연구 비용·선행 관계·표시 데이터의 불변 정의 |
| `ResearchEffect.cs` | 건물·선박 해금과 최대 호선 길이 연구 효과 정의 |
| `ResearchNodePosition.cs` | Unity와 분리된 그래프 좌표 값 |
| `ResearchCatalog.cs` | 연구 ID 조회와 선행 관계 무결성·순환 검증 |
| `ResearchProgress.cs` | 완료 연구 상태와 변경 이벤트 |
| `ResearchApplication.cs` | 공개 범위, 비용 차감, 완료 효과와 현재 콘텐츠 해금 상태 계산 |
| `ResearchNodeState.cs` | 연구 노드의 런타임 표시 상태 |
| `ResearchResult.cs` | 연구 요청 결과와 사용자 메시지 |
| `ResearchNodeAsset.cs` | Unity 아이콘·위치를 포함한 노드 저작 데이터 |
| `ResearchCatalogAsset.cs` | 연구 트리 ScriptableObject와 저작용 변경 API |
| `Editor/ResearchTreeEditorWindow.cs` | 노드 배치·연결·데이터 편집 그래프 창 |
| `Editor/PrototypeResearchCatalogBuilder.cs` | 프로토타입 연구 트리 에셋 생성 메뉴 |

효과는 완료 시 콘텐츠 인스턴스를 직접 만들지 않는다. 완료 상태에서 현재
해금 범위와 길이 상한을 계산하고, 건설·선박·호선 Command가 이를 검증한다.
