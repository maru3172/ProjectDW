# 최신 젖은 물감·타격/피격·지역 몬스터 검증(2026-12-02)

현재 구현 버전: 3d147049843e14b962525703a49bb9e0b19cfe5f, origin/main 원격 해시 일치 확인. 기준 UI는 cad4b29. 환경 Windows Unity6000.6.10f1/URP17.6.0/uGUI2.6.0/Pipeline1.0.1,784×464. 아래 과거 기하/마른 atlas 기록과 최신 결과를 구분한다. [작업 기록](../../../2026-12-02_전투-임팩트와-지역별-공략.md), [증거 SHA256](Inventory.md).

| 최신 검사 | 실제 결과 | 범위·원본 |
|---|---|---|
| 모델 회귀 |5639 통과 |[WetModelChecks](WetModelChecks.txt),모델2850/지역189/수신1818/독립스킬587/잔상195 |
| wet 시각/자원/완료/음향 |84 통과 |[WetFeedbackChecks](WetFeedbackChecks.txt),[fixture](VerifyWetFeedback.cs),13프로필/20고정mesh/7PCMclip·음소거,개별 모션 추가 전 동일 wet 렌더링 |
| 최신 실제Controller |167 동적조건 통과 |[WetPlaybackFinalChecks](WetPlaybackFinalChecks.txt),[fixture](VerifyWetPlayback.cs),접촉/100%/치명순서/보스/반격/막기/패링/흡수/깨짐/화상/3맵HUD |
| 타격/피격5종·종9개·흐름 |37 통과 |[CriticalSpeciesFinalChecks](CriticalSpeciesFinalChecks.txt),[fixture](VerifyCriticalSpecies.cs),실제Good/Perfect9/12피해·문구 clip검사,5가지 접촉pose/복원/pause,9종runtime,아래흐름/정착,비크리티컬 효과는강한피격만·문구없음 |
| 편성/준비오라 |7 통과 |[WetFormationChecks](WetFormationChecks.txt),[fixture](VerifyWetFormation.cs),3지역실제종이름/전략과잘림없음 |
| 컴파일 |오류0/경고0 |[Compile-HeavyReaction](Compile-HeavyReaction.json) |
| Console/정리 |현재 오류0/경고0·컴파일실패false·Play정지 |[Console-WetFinal](Console-WetFinal.txt),[버퍼오류](Console-WetBufferedErrors.txt),[Editor-WetFinal](Editor-WetFinal.json),누적346은과거오류/반복Play거절이포함된버퍼수,최근마지막오류는수정된model오타 |

최신 소스에서 실제Controller를162조건→효과피격추가후167조건 재검사했다. polling때마다 검사하는 항목이 있어 증가5를 성능/커버리지 향상으로 해석하지 않는다. 앞선모션/9종34조건→추가요구3조건을 포함해37조건이 됐다. 새모델변경뒤5476→5639차이도 전투종/시뮬레이션 경로변화이며 성능개선율이 아니다.

## 최신 정량 관찰과 한계

지표: 동일게임카메라에서 이벤트메시의월드버텍스를화면투영한외곽폭/px,각프로필1회 age약.09~.10초. 위력서열확인용이며 투명atlas쿼드여백을포함하므로실제물감픽셀면적/재미지표가아니다. 넓다고항상개선은아니다. 원본 [WetFeedbackChecks](WetFeedbackChecks.txt),[CSV](WetImpactGeometry.csv).

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| 평타 외곽폭(px) |동일조건기준없음 |111.102 |산출불가 |산출불가 |후1 |
| 스킬 외곽폭(px) |동일조건기준없음 |206.893 |산출불가 |산출불가 |후1 |
| 폭발 외곽폭(px) |동일조건기준없음 |318.674 |산출불가 |산출불가 |후1 |
| 풀 고정mesh(개) |초기기하16 |최신20 |+4 |절감지표아님 |구조/런타임각1 |

기존과맵/라운드/시점/타깃상태가다르고반복A/B없어 **정량 검증 미완료**.CPU/GPU/GC/실제메모리/프레임/빌드크기미측정.이벤트12/준비4/행동완료4의고정풀은객체/mesh재사용을확인했지만프레임향상을증명하지않는다.처치.46초와크리티컬접촉.19초(일반.16)의국소연출비용이있다.전역타이밍/카메라/timeScale은보존.

## 이미지·실패·출처

- 채택 wet 원본: Codex generated_images/01a21138-d408-7360-b10a-18c3d48d236a/exec-478dad05-e7b3-4335-adef-f1931b5ddcb8.png → Assets/ProjectDW/Resources/PaintImpactAtlas-wet-v2.png. builtin imagegen로생성,1254²,edgealpha96/gap71를읽기전용확인.파일편집없음,shader smoothstep(.52,.80)로연한배경제거.최신 wet fixture에서실제atlas바인딩/shader지원검사.
- 마른v1은사용자평가로기각: [보존PNG](RejectedAssets/PaintImpactAtlas-dry-v1.png),원본exec-562da298-82d4-4bf1-ab40-6e74336dcfc5.png. Resources에서증거폴더로이동해미사용런타임리소스제외.
- wet투명배경편집도구시도는노이즈로기각: [보존PNG](RejectedAssets/WetAlphaEdit-noisy.png),원본exec-63991ee0-e524-45ce-94e1-941b9c412f1f.png.원본생성폴더동일.다른이미지편집도구로파일가공하지않음.
- 최초종아트컴파일: [WetSpeciesCompileFailure](WetSpeciesCompileFailure.json),BuildPaintVisuals의잘못된model참조를encounter로수정.이오류와Play진입거절이누적버퍼에남아있으며최종재컴파일성공/실제재생으로수정확인.
- 새프로필전 [wet Controller162](WetPlaybackChecks.txt)/[모션34](CriticalSpeciesChecks.txt)는이력.최신167/37을우선한다.이전Pipeline응답실패/서버없음/80ms샘플실패/fixture오타는아래초기기록에보존.

실제열어본최신화면: Wet-NormalContact/Blast/LayeredPaint, WetCritical-Good/Perfect, WetSpecies-Snowfield/Village, WetLive-BlockContact/ParryContact/PlayerCounter, WetEffect-HeavyHurt, Wet-ActedAndReady.물감덩어리/방울/종별실루엣과국소효과차이를AI가확인했다.자연플레이/사람타격감·눈부심·청감/장기밸런스/Windows Player는미검증.종화면fixture에직전피해텍스트의fade가남은경우가있어깨끗한실제자연원정전체화면으로일반화하지않는다.

커밋 후 기록: [Push-Code](Push-Code.txt)에서 main 전송과 LFS139개17MB 업로드 성공. staged 공백 검사는 Unity 생성 meta 빈 필드와 보존한 실패 원문 stacktrace의 행끝 공백을 지적했다. 원문/메타 보존 때문에 수정하지 않았으며 기능 컴파일/런타임 성공과 별개다. 첫 unstaged diff 검사에 없었던 신규 파일 지적을 전체 무경고 통과로 기록하지 않는다.

## 최신 재현 순서

아래 초기 명령의 Editor 준비·Application.isPlaying/frame증가 확인은 그대로 사용한다. 본인Play에서 VerifyWetFeedback.cs → VerifyCriticalSpecies.cs → VerifyWetPlayback.cs → VerifyWetFormation.cs순서,각eval --file/--timeout은아래기존CLI형식을쓴다.모델출력은CombatModelTests/RegionalCombatTests/CombatImpactPlaybackTests/PlayerTurnSkillTests/HealthDamageTrailTests.RunAll().모든런타임fixture는reflection으로제어된시나리오를준비하며실제사용자자연입력검사가아니다.편성fixture는마지막에실행하고기존선택맵을복구한다.종료후Console status와Play stop/auto_tick/runInBackground=false,Editor stopped확인.의도대비달성도/기여/남은격차는작업기록최신절참조.

---

아래는 **기각된 초기 기하 버전의 기록**이다. '최종'이라는말은당시버전을뜻하며새atlas/모션/9종의최종상태와혼동하지않는다.

# 전투 연출·지역 공략 검증

- 기준: 복구 커밋 `cad4b2906a817bee54b1aa812bd8c4678297deb0` 이후 현재 작업 폴더. 앞선 턴 UI/선택 원은 이 로컬 커밋으로 보존했으며 원격 푸시하지 않았다.
- 환경: Windows Unity Editor6000.6.10f1(40e81493c67d),URP17.6.0,uGUI2.6.0,Pipeline1.0.1. 캡처784×464. AI의 제어된 fixture 검사이며 자연 원정 완주/사람의 입력·인지 평가/Windows Player 검증은 아니다.
- 구현: [작업 기록](../../../2026-12-02_전투-임팩트와-지역별-공략.md), [파일·해시 목록](Inventory.md). 새 패키지/비트맵/서비스/카메라나 타이밍 교체 없음. 신규 C# 시각층·지역 회귀, URP vertex-color shader와 Resources/.meta 추가.

## 실행 결과와 버전 범위

| 구분 | 결과 | 근거·범위 |
|---|---|---|
| 기존 모델 |2736 assertions 통과 |[ModelChecks-First.txt](ModelChecks-First.txt),지역 모델 변경 이후 |
| 수신·지원·사망 연쇄 |1818 assertions 통과 |[RegressionChecks.txt](RegressionChecks.txt),68시나리오/중복 수신 방지·실제 적용 순서 |
| 비용50/독립 스킬 |587 assertions 통과 |같은 회귀 출력,18화가/행동 전후·중복 사용/자원 |
| 체력 보간 |195 assertions 통과 |같은 출력,hold/재피격/회복/pause/reset |
| 신규 지역 규칙 |124 assertions 통과 |[RegionalChecks.txt](RegionalChecks.txt),[지속 회귀 코드](../../../../../Assets/ProjectDW/Editor/RegionalCombatTests.cs) |
| VFX 최종 |52항목 통과 |[FeedbackChecks.txt](FeedbackChecks.txt)/[VerifyFeedback.cs](VerifyFeedback.cs),11반응형태+평타/스킬·ready/풀/중첩/pause/recoil |
| 실제Controller |141동적 항목 통과 |[PlaybackChecks.txt](PlaybackChecks.txt)/[VerifyCombatPlayback.cs](VerifyCombatPlayback.cs),HP/100%/치명/붕괴/적반격/막기/패링/플레이어반격/흡수/깨짐/화상죽음·3지역HUD |
| 편성·최종 오라 |7항목 통과 |[FormationChecks.txt](FormationChecks.txt)/[VerifyFormation.cs](VerifyFormation.cs),공략문구3맵/잘림 없음·4명오라 |
| C#/shader |오류0/경고0 |[최종컴파일](Compile-Final.json),[형태보강컴파일](Compile-Families.json);VFX fixture는Shader.isSupported/ShaderUtil메시지0도 검사 |
| Console/정리 |마지막 오류0/경고0,Play종료 |[Console-Final.txt](Console-Final.txt),[Editor-Final.json](Editor-Final.json);auto_tick/runInBackground=false 복구 |

모델·회귀 합5460항목. 실제Controller141에는polling시점의반복조건검사가있어다음실행개수는달라질수있다. 개수는성능/재미 개선율이 아니다. Controller141은 마지막 Snare/Drain/Scorch/Pierce 세부 형태 분리 전에 실행했고, 그 후 발동/피해/순서를 바꾸지 않은 시각 분기는 최종52검사로 확인했다. 마지막 모델 들여쓰기만 정리한 뒤 최종 컴파일을 다시 확인했다.

## 화면 목록

- 강도: [평타](After-NormalContact.png), [스킬](After-SkillContact.png), [색 폭발](After-Blast.png).
- 차별화: [확산 불꽃](After-Flame.png), [솟는 잔불](After-Scorch.png), [구속 덩굴/Snare](After-Roots.png), [억제 뿌리/Roots](After-RootsSuppression.png), [균열](After-Fracture.png), [꽃잎](After-Bloom.png), [흡수](After-Drain.png), [하늘색 방벽](After-Ward.png), [관통](After-Pierce.png), [물결](After-Wave.png).
- 실제 치명: [평타 피격](Live-LethalNormal.png), [마지막100%폭발/패시브](Live-LethalBurst.png), [일반 붕괴](Live-NormalCollapse.png), [폭발 후 붕괴](Live-BurstCollapse.png), [보스 처치](Live-BossCollapse.png), [화상 마지막 타격](Live-BurnFinisher.png).
- 실제 방어: [막기](Live-BlockContact.png), [패링](Live-ParryContact.png), [플레이어 반격](Live-PlayerCounter.png), [흡수](Live-ShieldAbsorb.png), [보호막 파괴/피격](Live-ShieldBreak.png), [적 반격 전조](Live-CounterWarning.png), [반격 수신](Live-EnemyRiposte.png).
- 상태: [최종 스킬 준비 오라](Final-ReadyAuras.png), [숲 전조](Live-Region-MistForest.png), [설원](Live-Region-Snowfield.png), [마을](Live-Region-Village.png). 별도 After-Hurt/Block/Parry/Shatter/Charge는 수동 emit 시각 샘플로 실제Controller 그림과 구분한다.
- 편성: [안개숲 공략](Formation-MistForest.png), [설원 공략](Formation-Snowfield.png), [마을 공략](Formation-Village.png).

첫초안은 Before-*.png/Draft-*.png,40항목의이전수치는FeedbackChecks-40.txt. After-*.png는같은작업내최신형태로갱신한파일이다. Baseline은기존진행중전투/Forest2라운드,첫40은Snow,최종52는Forest1라운드가포함된다. 적상태/배경/수신시점이동일하지않아정량A/B성과로쓰지않는다.

## 투영 기하·풀 안정성 측정

[원본 CSV](ImpactGeometry.csv)는최종13프로필각1회관찰이다. width/height는실제Mesh.vertices를게임카메라WorldToScreenPoint로투영한최대-최소px이며래스터화된밝은픽셀수/인지성능이아니다. age는해당burst의진행시간(초).각0.09초부근을목표로폴링했지만실제값은서로다르며,수명/형태도다르다. 카메라세부수치·장비부하/프레임비용은측정하지않았으므로다른해상도/카메라로일반화하지않는다. 폭이무조건클수록좋은성과가아니라'평타<스킬<대표폭발'기능판정의보조근거다.

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| 평타 메시 투영폭(px) |동일조건기준없음|63.451|산출불가|산출불가|후1회|
| 스킬 메시 투영폭(px) |동일조건기준없음|90.050|산출불가|산출불가|후1회|
| 기본폭발 메시 투영폭(px) |동일조건기준없음|137.386|산출불가|산출불가|후1회|
| 동일최종버전70회emit 전후 풀Mesh수 |16|16|0|개선율대상이아닌증가방지검사|1시퀀스70회|

추가비용: Stage당고정16동적Mesh/Renderer(이벤트12/준비4),공유신규Material1,Resourcesshader1과피격pose8slot. 매발동GameObject/Mesh/Material를새로만들지않는다. 정리/전환시Dispose하고기존glyph캐시는유지한다. 실제GC/CPU/GPU/빌드크기는미측정. 처치연출.46초가추가되며여러적은동시에재생한다. **정량 검증 미완료** — 동일조건반복/사람가독성·재미측정기준이없고단일관측/기하수치만있다.

## 시행착오와 미검증

- [Compile-First.json](Compile-First.json):도메인reload중Pipeline disposed 응답형식오류. 상태ready/codeLoadCount와Shader검사/재컴파일로확인. [StartupConsole.txt](StartupConsole.txt)에핵심오류보존후본인검사Console분리. Unity AI NoSubscription로그는게임오류와구분.
- [RecoilSamplingFailure.txt](RecoilSamplingFailure.txt):80ms wall-delay가움직임중간이라고가정한fixture실패. 결정적tick검사+실제피격/처치프레임으로확인. 스케줄링원인은추정.
- [PlaybackFixtureCompileFailure.txt](PlaybackFixtureCompileFailure.txt):top-level ReferenceEquals미수식으로검증스크립트컴파일실패,object.ReferenceEquals로수정. 제품코드오류아님.
- [PlaybackStartupFailure.txt](PlaybackStartupFailure.txt):편성화면/Play stopped상태여서startup실패. 상태확인/사용자에게알림후본인Play재진입·frame42→56확인,141검사통과. 중지된경위는확정하지않았다.
- 사람의방어입력은fixture에서grade주입,자연플레이/지역밸런스/장시간눈부심·재미/색각/다른해상도/Windows Player는미검증. 구현만으로사람의행동유도를달성했다고쓰지않는다.

## 재현

Editor가이미Play중이면사용자세션을중지하지않고읽기만한다. 본인Play에서만아래fixture를실행하며모델/phase/HP/grade를직접준비한다. Pipeline1.0.1카탈로그의script eval timeout단위는초다.

~~~powershell
unity recompile --project-path . --timeout 60 --format json
unity command script eval --project-path . --code 'return ProjectDW.Editor.RegionalCombatTests.RunAll();'
unity command script eval --project-path . --code 'return ProjectDW.Editor.CombatModelTests.RunAll();'
unity command script eval --project-path . --code 'return new{impact=ProjectDW.Editor.CombatImpactPlaybackTests.RunAll(),skills=ProjectDW.Editor.PlayerTurnSkillTests.RunAll(),trails=ProjectDW.Editor.HealthDamageTrailTests.RunAll()};'
unity command editor set_auto_tick --project-path . --enabled true
unity command editor.playmode set_run_in_background --project-path . --enabled true
unity command editor.playmode start --project-path .
# Application.isPlaying/Time.frameCount 변화 확인 후
unity command script eval --project-path . --timeout 110 -- --file Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/VerifyFeedback.cs --timeout 95
unity command script eval --project-path . --timeout 150 -- --file Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/VerifyCombatPlayback.cs --timeout 135
unity command script eval --project-path . --timeout 50 -- --file Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/VerifyFormation.cs --timeout 40
unity command console status --project-path .
unity command editor.playmode stop --project-path .
unity command editor.playmode set_run_in_background --project-path . --enabled false
unity command editor set_auto_tick --project-path . --enabled false
unity command editor status --project-path . --format json
~~~
