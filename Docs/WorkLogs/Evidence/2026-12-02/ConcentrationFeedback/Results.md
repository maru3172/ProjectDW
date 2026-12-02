# 배합·농도와 폭발 강도 검증

검증 구현0747281dc376a006deab0b3ba9c0c45b1dfe89ff·origin/main 원격 일치 확인, 기준fc4e1927a6351be7a790f740bff0be13e40a671e 이후 변경. 2026-12-02 Asia/Seoul, Windows Unity6000.6.10f1/URP17.6.0/uGUI2.6.0/Pipeline1.0.1.784×464 실제 카메라. [과정·의도·기여](../../../2026-12-02_전투-임팩트와-지역별-공략.md), [해시 목록](Inventory.md), [변경 소스 스냅샷](SourceState.csv).

## 결과

| 검사 | 실제 결과 | 범위 |
|---|---|---|
| 배합/농도 회귀 |1287 통과 |[ModelChecks](ModelChecks.txt), [지속 회귀](../../../../../Assets/ProjectDW/Editor/ConcentrationFeedbackTests.cs). 21배합×1/10/25/50/75/90/99비율,7순색 강조, 실제 피해/관통/회복/보호막 차이,수명/소리/메시량경계·지원량. |
| 기존 모델/수신/스킬/잔상/지역 |5639 통과 |같은 출력.2850+189+1818+587+195.충전·게임모델 수식은 미변경. |
| 실제 Stage/메시/색·지원 |65 통과/14프로필 |[VisualChecks](VisualChecks.txt),[fixture](VerifyConcentration.cs),[Measurements.csv](Measurements.csv).주/보조색 방울의 실제 vertex색을 세서 비율검사,7순색,같은shape/seed/.1초 외곽 구분·수신지원크기·하늘색·충전.68·20mesh풀/reset. |
| 실제 Controller 회귀 |95 동적조건 통과 |[PlaybackChecks](PlaybackChecks.txt),[fixture](VerifyPlayback.cs).100%선행·치명첫반응후취소·일반/보스처치·가시반격/막기/패링/반격·흡수/깨짐·화상·3지역HUD. |
| 실제 다색3연쇄 |21 통과/3실제수신 |[MulticolorChecks](MulticolorChecks.txt),[fixture](VerifyMulticolor.cs),[CSV](MulticolorMeasurements.csv).각각 다른 배합 프로필/색비율,강한피격·몸scale보존,Perfect 문구없음,최초100%후 연쇄 및 끝난후20%잔량. |
| 컴파일 |오류0/경고0 |[Compile-Tests](Compile-Tests.json) |
| Console/정리 |오류0/경고0·컴파일실패false |[Console-Final](Console-Final.txt),[Editor-Final](Editor-Final.json).본인Play종료/auto_tick·runInBackground=false/Editor stopped. |

검사 개수는 성능/재미 개선율이 아니다. Controller는 polling의 반복assertion이 포함되어 이전95/92/157과 개수 비교로 커버리지 향상을 주장하지 않는다. 런타임 fixture는 AI가 초기상태를 만들고 실제 Stage 또는 실제 Controller를 제어하는 검사이며 사람 자연입력/원정 완주와 구분한다.

## 의미·구현·구조

전투는100%에서만 터진다. 기존 FillPaint는 인접쌍을 합100으로 정규화하므로 Fullness는 실제 연쇄에서1이다. 농도는 Fullness×큰쪽색점유율(.5~1)로 정의하고 응집도=두색비중차이,순색이면1을 사용한다. 실제 MixReaction의 피해/회복/보호막/제어 출력도 크기·피격 보정에 사용한다. 50:50은분산된두색,90:10은지배색의진한덩어리,순색100은더큰4겹응집core/38방울. 순색 크기 보너스를 실제 추가 피해 보너스로 오인하지 않는다. 원래 빨강 비중의 피해/흰 회복/노랑 보호막/파랑 관통·제어 수식을 그대로 읽으며 마무리순서 보정도 유지한다.

호출: 실제 ApplyTarget/ApplySplash callback→MixReaction(immutable)의ReactionFeedbackProfile→Stage/CombatFeedback.EmitReaction→비율별 source tint·두께/방울·속도/수명/음량→수신 피격(몸scale 보존). 회복/보호막은 실제 AllyImpact의 적용량으로 스플래시 크기를 정하고 보호막은하늘색,충전 기존.68/게이지량/충전공식은보존. 주추가관통accent는 .62크기,최종주효과는2.35상한. 사건별수명.5~.7초,고정12event+ready4+spent4풀은유지한다.

Measurements.csv의basePercent/finishPercent는EvaluateReaction입력이다.같은색50+50은순색100으로합쳐지며실제렌더BaseShare=1이다.

색방울은 Round(방울수×BaseRatio)개를기본색으로,나머지를마무리색으로 배정한다. 전체방울개수 차이가 있어 최종표본비율은 반올림오차가 있지만 한색을 같은개수로 정규화하지 않는다. 90:10→27:3,50:50→10:10,10:90→3:27을 실제색버텍스로 확인했다. core는혼합색,분사/방울은배합원색의비중을보여준다. 보호막주방벽은하늘색을유지한다. 재사용 Emit은 HasMix/Pure/Speed/Density 등을 원상복구해 평타/패시브에 새농도설정이 남지 않는다.

## 다색 실제 사례

Blue40→Red10→White40에 Red30을부여한500HP 살아있는표적. 연쇄는기존인접쌍규칙대로 Blue80/Red20(크기1.759769)→Red20/White80(1.781991)→White80/Red20(1.777547). [각수신CSV](MulticolorMeasurements.csv)에 실제slot power와expected를동시보존했다. 효과마다비율이적용되고첫100%후바로터지며추가게이지재충전없음. 이후 Red20만남음. 500HP는fixture에서죽지않는3연쇄확보용이며일반게임수치를바꾼것이아니다. 죽음에의한남은연쇄취소는별도Controller95에서확인했다.

## 정량 관찰·한계

고정형태Blast/같은seed/age=.1초/같은카메라에서같은프로파일층만바꾼메시월드외곽폭은균등50:50=4.54776859,지배90:10=5.99245644,순색100=7.84805965. 이는투명atlas쿼드의여백을포함하고실제물감픽셀면적/사람인지나성능이아니다. 다양한Recipe끼리는형태가달라외곽폭자체를우열로보지않는다. 아래는후관측만으로전실측이없다.

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| 균등50:50 고정형태외곽폭(world) |미측정 |4.54776859 |산출불가 |산출불가 |후1 |
| 지배90:10 동일형태외곽폭(world) |미측정 |5.99245644 |산출불가 |산출불가 |후1 |
| 순색100 동일형태외곽폭(world) |미측정 |7.84805965 |산출불가 |산출불가 |후1 |
| 반응slot mesh 풀(개) |기존설정12 |12재사용 |구조상0 |성능지표아님 |후반복14+추가프로브 |

기존코드의고정power1.8/대부분24방울은소스확인값이며이전버전동일실측으로위장하지않는다. **정량 검증 미완료**: 전후동등조건 반복 A/B/CPU·GPU·GC/메모리/빌드크기/사람체감자료없음. 순색은더큰외곽/38방울을써기존24보다버텍스/overdraw비용이증가할수있다(실제프레임미측정). 고정풀·색/이벤트상한/overlayUI로제어했지만대규모장시간부하/다른해상도검증은필요하다. 청감은기존clip의gain만.725균등~1순색으로조절하며직접청취검사는미실행.

직접열어본실제프레임: RedBlue10/50/90/PureRed와Multicolor-Step1/2/3. 지배색이따뜻한색/차가운색으로바뀌고순색이더넓고두껍게터짐을AI가확인했다. 재미·눈피로·사용자구분·모든원정밸런스는미검증. UI는overlay이며기존지역HUD clip회귀를통과했으나최대폭발모든UI조합의사람가독성평가로일반화하지않는다.

## 조사 수정·중단·재개

시작시Editor닫힘으로Pipeline인스턴스없음.사용자에게알리고 unity open . --non-interactive로새Editor PID15088/port7800 ready·stopped 확인뒤본인Play를시작했다. 사용자Play는중단하지않음. 첫Palette.cs경로읽기실패는rg로BattleStage.cs내부타입을찾아수정. Fullness만농도기준으로삼을계획은FillPaint의100정규화확인후지배색점유율로수정했다. 이번실행의컴파일/자동검사실패는없음. 이전실패를이번실패로집계하지않는다.

재현: Editor stopped확인→unity recompile→ModelChecks의6종RunAll→auto_tick/runInBackground=true→Play→VerifyConcentration.cs(CLI120/내부110초)→VerifyPlayback.cs(150/135)→VerifyMulticolor.cs(100/90)→Console확인→Play stop/설정false. CLI는 unity command script eval --project-path . --timeout 120 -- --file <위 fixture경로> --timeout 110 형식. fixture파일첫부분이formation진입과Time.frameCount진행을확인한다. 다색3연쇄는같은실제Controller를쓰며해당파일헤더참고. 사용자세션에는적용하지않는다.

게시: [Push-Code](Push-Code.txt), LFS33객체3.2MB, 원격main=0747281 일치. 이후문서커밋은실제해시/게시증거추가만포함한다.
