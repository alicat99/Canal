# Canel 사용자 문서

자주 확인하는 짧은 사용법을 이 문서에 모은다. 설정 원리나 주의점이 긴 기능은
아래 상세 문서로 분리한다.

## 선박 간격 자동 조절

같은 호선을 정상 운항 중인 선박은 별도 조작 없이 앞 선박과의 간격에 따라
기본 속도의 `92%..108%` 범위에서 미세 조정된다. 항구 정박, 다른 호선으로
접근 중인 상태와 교행·점유 규칙이 우선한다.

- 상세: [선박 간격 자동 조절](선박%20간격%20자동%20조절.md)

## 맵 편집

`Assets/Game/MapAuthoring/PrototypeMapEditor.unity`에서 `Map Authoring Canvas`를
선택하고 Brush를 고른 뒤 Scene 뷰에 왼쪽 클릭 또는 드래그한다. 저장된
`PrototypeMapDefinition.asset`은 다음 Prototype Play부터 바로 적용된다.

- 상세: [맵 편집과 적용](맵%20편집과%20적용.md)
