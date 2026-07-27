# 처리량 검증

## 1. 기능 검증 방법

EditMode에서 `Canel.Game.Throughput.Tests`를 실행한다.

- 500 tick 동안 장거리 단선 왕복안과 지선·공유 창고·중앙 단방향 순환안을
  자동 실행한다.
- 순환안의 최종 수출량이 왕복안보다 25% 이상 높은지 검증한다.
- 선박 수로 정규화한 지연 비율이 순환안에서 더 낮은지 검증한다.
- 같은 구성과 tick 수를 반복 실행했을 때 수출량과 지연 선박-tick이 동일한지
  검증한다.

`ThroughputResult`의 `ExportedItems`, `ItemsPerTick`, `DelayedVesselTicks`,
`DelayRatio`로 결과를 확인한다. 현재 500-tick 기준 결과는 장거리 왕복안
153개(0.306/tick, 지연 비율 25.2%), 분리 순환안 481개(0.962/tick, 지연 비율
13.3%)다. 실험은 Scene이나 프레임 속도에 의존하지 않는다.

## 2. 기능 사용법

한 구성을 실행하거나 두 구성을 같은 tick 수로 비교한다.

```csharp
var experiment = new ThroughputExperiment();
var result = experiment.Run(ThroughputScenario.LongRoundTrip, 500);
var comparison = experiment.RunComparison(500);
```

기준안은 20타일 단선에 왕복 선박 2척을 사용한다. 비교안은 3타일 지선 선박
1척, 항구 2개가 재고를 공유하는 창고, 중앙 단방향 루프 선박 4척을 사용한다.
두 구성은 동일하게 tick당 구리 원석 1개를 생산하고 선박 용량은 8개다.

## 3. 코드 구조와 책임

| 파일 | 책임 |
|---|---|
| `ThroughputScenario.cs` | 비교할 실험 구성 구분 |
| `ThroughputResult.cs` | 수출량, 처리량과 지연 선박-tick 결과 |
| `ThroughputMetricsSystem.cs` | 매 tick 수출 재고와 교통 지연 집계 |
| `ThroughputExperiment.cs` | 두 정식 시스템 구성 생성과 고정 tick 자동 실행 |
| `Tests/ThroughputExperimentTests.cs` | 처리량 개선 기준과 결정성 검증 |

실험은 생산, 항구 서비스, 교통 시스템을 실제 게임 실행 순서로 사용한다.
프로토타입 전용 상태 변경 경로는 없으며, 구성 차이는 호선·선박·창고 데이터에만
있다.
