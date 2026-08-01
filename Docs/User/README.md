# Canel 사용자 문서

자주 확인하는 짧은 사용법을 이 문서에 모은다. 설정 원리나 주의점이 긴 기능은
아래 상세 문서로 분리한다.

## 게임 밸런스 수치

- 전체 시간: `Assets/Game/Prototype/SimulationSettings.asset`
- 생산량·시간: `Assets/Game/Production/Definitions/Recipes`
- 선박 성능: `Assets/Game/Routes/Definitions/Vessels`
- 선박 가격: `Assets/Game/Commands/Definitions/Vessels`
- 교통 패널티: `Assets/Game/Traffic/Resources/PrototypeTrafficSettings.asset`
- 수출 요구량·시간: `Assets/Game/Exports/Definitions/Orders`

수치는 모두 시뮬레이션 tick 기준이다. 전체 속도를 바꾸는 `Tick Seconds`보다
생산·선박·수출의 개별 값을 먼저 조정한다.

- 상세: [게임 밸런스 수치 조정](게임%20밸런스%20수치%20조정.md)

## 맵 편집

`Assets/Game/MapAuthoring/PrototypeMapEditor.unity`에서 `Map Authoring Canvas`를
선택하고 Brush를 고른 뒤 Scene 뷰에 왼쪽 클릭 또는 드래그한다. 저장된
`PrototypeMapDefinition.asset`은 다음 Prototype Play부터 바로 적용된다.

- 상세: [맵 편집과 적용](맵%20편집과%20적용.md)

## 수출 수요 순서 편집

Project 창에서 `Assets/Game/Exports/Resources/PrototypeExportCampaign.asset`을
선택해 Orders 배열을 재정렬한다. 각 단계의 요구량과 제한 tick은 배열이
참조하는 `Definitions/Orders`의 주문 에셋에서 수정한다.

- 상세: [수출 수요 시퀀스 편집](수출%20수요%20시퀀스%20편집.md)

## 건물 건설 비용 편집

`Assets/Game/Commands/Definitions/Buildings`에서 수정할 건물 에셋을 선택하고
Inspector의 `Construction Cost`에 아이템 에셋과 수량을 지정한다. 변경한 가격은
다음 Prototype Play부터 건설 패널 표시와 실제 재고 차감에 함께 적용된다.

- 상세: [건물 건설 비용 편집](건물%20건설%20비용%20편집.md)
