# 현재 구조와 재현·검증 파이프라인

기준: 0c45210 / 확인일 2026-11-27 / Windows x64, Asia/Seoul.
이 문서는 코드 확인을 정리한다. 아래 명령의 존재나 예시는 이번에 실행·통과했다는 뜻이 아니다.
과거 구조와 의도 변경은 [색인](README.md)의 날짜별 기록으로 추적한다.

## 구성 요소와 책임

| 파일 | 책임·호출 관계 |
|---|---|
| [CombatModel](../../Assets/ProjectDW/Scripts/Combat/CombatModel.cs) | 순수 C# 전투 규칙·phase·선택·행동·판정·피해·농도·연쇄·원정. Unity/네트워크 비의존 |
| [Expedition](../../Assets/ProjectDW/Scripts/Combat/Expedition.cs) | 맵·적/아군 상태·순서 있는 PaintLayer |
| [PainterRoster](../../Assets/ProjectDW/Scripts/Combat/PainterRoster.cs) | 18캐릭터·색·역할·패시브·스킬·PartySize=4 |
| [CombatController](../../Assets/ProjectDW/Scripts/Combat/CombatController.cs) | 입력과 시간, Model 호출, 결과·연출·HUD, pause·재시도·복귀 |
| [BattleStage](../../Assets/ProjectDW/Scripts/Presentation/BattleStage.cs) | 무대·카메라·개체·물감/반응·지원 연출, SyncEnemies |
| [BattleHud](../../Assets/ProjectDW/Scripts/UI/BattleHud.cs) | uGUI·TMP, 버튼과 월드 좌표 투영, HP·물감·충전·결과 숫자 |
| [TargetArrow](../../Assets/ProjectDW/Scripts/UI/TargetArrow.cs) | 폰트와 분리된 아래 화살표 도형 |
| [FormationScreen](../../Assets/ProjectDW/Scripts/UI/FormationScreen.cs) | 맵·4슬롯 편성/교체/자리 교환, 씬 전달 |
| [PrototypeBuilder](../../Assets/ProjectDW/Editor/PrototypeBuilder.cs) | 씬/카메라/EventSystem·폰트·재질 준비, Windows 개발 빌드 |
| [CombatModelTests](../../Assets/ProjectDW/Editor/CombatModelTests.cs) | RunAll 규칙 시뮬레이션·PlayThrough 실제 맵 진행 검사 |

선택 ID는 FormationScreen의 메모리 상태에서 CombatController.Start가 읽는다.
전투 상태는 메모리에 있으며 진행 디스크 세이브·게임 서버·백엔드·멀티플레이 경로는 관련 코드에서 확인하지 못했다.
프로젝트에 AI/분석 패키지가 있다는 사실을 게임 서버 구현으로 해석하지 않는다.

## 입력부터 출력까지

~~~mermaid
flowchart TD
  F[FormationScreen: 맵과 4인 편성] --> S[LoadSceneAsync]
  S --> C[CombatController.Start]
  C --> M[Model.SetParty / SetMap / StartBattle]
  I[클릭·키보드·게임패드] --> T[Choose / BeginTiming / 판정]
  M --> T
  T --> R[TryResolve: HP·물감·연쇄 결과 계산]
  R --> A{일반 누적 타격?}
  A -->|예| H[물감·피해 숫자 즉시]
  A -->|아니오| W[FinishPlayerSwing: 1회 타격·복귀]
  H --> W
  W --> E[PlayPlayerEffect: 실제 Steps만 순차 재생]
  E --> X[CompletePlayerAction / SyncEnemies]
  X --> N[다음 아군·적 행동·RoundCleared·Won/Lost]
  N --> I
~~~

### 모델·색·사망

- TryResolve가 상태/피해를 먼저 계산한다. 화면 효과 시점에 모델을 단계별로 다시 계산하지 않는다.
- FillPaint는 새 색을 뒤에 더하고 100% 미만이면 반응을 만들지 않는다.
- 100%를 사용한 레이어와 초과분을 나누고, 단색 포화 또는 인접 색 쌍의 반응을 순서대로 만든다.
- ResolveHit가 첫 단계에만 기본 공격·농도를 포함하고 사망 시 다음 단계 계산을 중단한다.
- 지정 번짐의 2차 반응도 사망 뒤 중단한다. 2차 번짐은 재귀 확산을 제한한다.
- PreviewReactions는 복제 상태에서 농도를 계산한다. 적의 HP를 고려한 실제 최종 실행 수와 예고 수가 다를 수 있다.
- 반응 없음의 일반 타격도 기본 피해가 있다. BaseDamage=6, Good +3, Perfect +6이며 방어·약점·스킬은 별도 분기다.

### 연출·표시·입력 잠금

FinishPlayerSwing: 물감 궤적·접촉 약 0.16초 → 약 0.29초 복귀 → 붓 중립·attacker=-1.
이 시간은 코드 설정값이며 실제 측정 시간·성능 성과가 아니다.
반응 연출은 복귀 뒤 PlayPlayerEffect로 실행하며 취소된 단계는 결과에 없으므로 재생되지 않는다.
일반 누적의 물감/피해 숫자는 FinishPlayerSwing 전에 표시한다. 수동 스킬은 별도 연출을 유지한다.
동일 공격의 숫자를 복귀 뒤 다시 보여주지 않는다.
치명 결과도 무대에서 마지막 효과까지 재생하고 CompletePlayerAction 후 SyncEnemies가 적을 숨긴다.
진행 중 선택은 Model.Phase로 제한하고 타이밍 중 click surface가 입력을 전달한다.
SetPaused는 타이밍 시계와 무대의 Animate 진행을 멈춘다.
화살표는 EnemyStackPosition의 화면 투영을 따라가며 raycastTarget=false라 클릭을 가로막지 않는다.

## 씬·에셋·빌드

| 대상 | 파일/경로 |
|---|---|
| 편성 | [PastelFormation](../../Assets/ProjectDW/Scenes/PastelFormation.unity) |
| 숲 | [PastelPrototype](../../Assets/ProjectDW/Scenes/PastelPrototype.unity) |
| 설원 | [PastelSnowfield](../../Assets/ProjectDW/Scenes/PastelSnowfield.unity) |
| 마을 | [PastelVillage](../../Assets/ProjectDW/Scenes/PastelVillage.unity) |
| 한국어 | Assets/ProjectDW/Fonts/NanumGothic SDF.asset·NanumGothic-Regular.ttf·OFL.txt |
| 무대/UI | Assets/ProjectDW/Art/Paper.mat·UI Paper.asset·Forest Volume.asset |

PrototypeBuilder.Create/Complete/EnsureExpeditionScenes는 씬·에셋을 수정/저장할 수 있다. 읽기 전용 검사가 아니다.
현재 씬의 미저장 변경을 보존하고 Play 종료 상태에서만 빌더를 실행한다.
BuildWindows는 편성+3전투 씬을 StandaloneWindows64·Development로 Builds/Windows/ProjectDW.exe에 출력한다.
기존 Builds 산출물 존재만으로 최신 커밋 빌드라고 단정하지 않는다.

버전: [ProjectVersion](../../ProjectSettings/ProjectVersion.txt) Unity 6000.6.10f1.
[manifest](../../Packages/manifest.json): URP 17.6.0, uGUI 2.6.0, Input System 1.20.1, Cinemachine 6.6.0, Pipeline 1.0.1.
Canvas는 ScreenSpaceOverlay, 기준 1600×900·ScaleWithScreenSize, TMP 사용.
Input Handling=Input System, EventSystem은 InputSystemUIInputModule로 생성한다.

## 현재 재현 명령

전제: 같은 버전의 Unity Editor에서 이 프로젝트를 열고 Pipeline이 ready여야 한다.
먼저 상태를 읽는다. 사용자가 이미 플레이 중이면 그 세션을 임의 재시작/중단하지 않는다.
아래 예시는 프로젝트 루트에서 실행한다. CLI 지원 명령은 버전별 --help로 확인한다.

~~~powershell
unity status --format json
unity command editor status --project-path .
unity command console status --project-path .
unity command script recompile --project-path .
unity status --until-ready --project-path . --format json
unity command script eval 'return ProjectDW.Editor.CombatModelTests.RunAll();' --project-path .
~~~

직접 검증을 시작하는 stopped 세션일 때만 다음을 수행한다. 모든 override는 종료 후 원래 값으로 복구한다.

~~~powershell
unity command editor set_auto_tick --project-path .
unity command editor.playmode set_run_in_background --project-path .
unity command editor.playmode start --project-path .
unity status --until-ready --project-path . --format json
unity command job wait --project-path . -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10
unity command script eval 'UnityEngine.Object.FindAnyObjectByType<ProjectDW.UI.FormationScreen>().EnterBattle();' --project-path .
unity command script eval --project-path . -- --file Docs/WorkLogs/Evidence/Retrospective/VerifyPresentation.cs --timeout 25
unity command script eval --project-path . -- --file Docs/WorkLogs/Evidence/Retrospective/VerifyLethalPresentation.cs --timeout 25
unity command capture game_view --project-path . -- --source screen --output-path Temp/UIReview/recheck.png
unity command console status --project-path .
unity command editor.playmode stop --project-path .
unity command editor.playmode set_run_in_background --project-path . -- --enabled false
unity command editor set_auto_tick --project-path . -- --enabled false
~~~

EnterBattle는 편성 씬에 해당 객체가 있을 때만 가능하다. 스크립트도 Choose·파티·생존 적·선택 상태를 사전 확인해야 한다.
검사 스크립트는 런타임 HP/물감을 바꾼다. 순서만 복사하면 모든 실행 조건이 자동 만족되는 것은 아니다.
전체 맵 검사는 CombatModelTests.PlayThrough(), Windows 빌드는 PrototypeBuilder.BuildWindows()이다. 실시간 검증·긴 작업 전에 상태와 명령 지원을 확인한다.
검사 코드 존재와 이번 기록 작성 중 실제 실행을 구분한다.

### 에디터 없는 C# 컴파일 대체

11/25 마지막 피드백 수정에서 사용한 명령:

~~~powershell
dotnet build Assembly-CSharp.csproj --no-restore --verbosity quiet -p:BuildProjectReferences=false -p:OutputPath=.tmp/HitFeedbackBuild/ -p:IntermediateOutputPath=.tmp/HitFeedbackObj/
~~~

당시 0오류·12경고. .NET Framework 4.7.1/4.7.2·참조 충돌 경고가 포함되었다.
Unity가 생성한 csproj·로컬 참조와 dotnet SDK가 필요하다. Player 빌드·런타임·에디터 테스트의 대체 증거는 아니다.
출력을 보존할 때는 문서 폴더의 승인된 로그 경로로 리디렉션하고 민감정보를 검토한다.

## 실패·취소·복구·저장 경계

- 모델은 phase·선택·생존·유효 ID를 검사하며 부적합 요청은 false로 거부한다.
- 재시도는 체력·충전·물감과 원정 상태를 재설정한다. 라운드 진행 시 생존 아군은 코드상 최대 8 회복.
- 씬 로드 실패 시 선택 전달 상태를 되돌리는 편성 경로가 있다. 디스크 트랜잭션은 아니다.
- 복귀/효과 중 pause는 Animate 시간을 정지한다.
- 게임 데이터 영속 저장·서버 배포는 구현 확인 범위 밖이다.
- Git 소스와 .meta를 함께 보존한다. 빌드/Temp/Logs는 .gitignore 대상이다.

## 남은 로컬 변경과 한계

11/27 확인 시 다음은 0c45210에 포함되지 않은 상태다.

- 삭제: Assets/Editor.meta·Assets/Editor/HubForceResolve.cs·해당 meta.
- 수정: Assets/Settings/PC_RPAsset.asset·UniversalRenderPipelineGlobalSettings.asset.
- 수정: ProjectSettings/EditorBuildSettings.asset·GraphicsSettings.asset·ProjectSettings.asset·URPProjectSettings.asset·UnityConnectSettings.asset.
- 미추적: ProjectSettings/Packages/com.unity.ai.assistant/Settings.json.

일부는 패키지·Unity 설정 갱신으로 보이지만 개별 변경 원인·필요성은 전부 확정하지 않았다.
HubForceResolve는 자체 삭제 코드가 있으나 실제 삭제 원인 단정은 보류한다.
개인/서비스 설정 내용은 기록에 복사하지 않았다.
누적 패시브/수동 스킬의 100% 전 효과, HUD 예외와 최종 런타임 검증 공백은 [최신 기록](2026-11-25_연쇄-화살표-편성과-피해-피드백.md)·[관찰](Evidence/Observations.md)을 따른다.

## 2026-11-30 확장: 수신 시점과 잔상(커밋 전)

위 내용은0c45210 기준의 과거 구조다. 현재 작업의 상세/검증은 [11/30 기록](2026-11-30_체력-피해-잔상과-보간.md)을 따른다.

~~~mermaid
sequenceDiagram
    participant C as CombatController
    participant M as CombatModel
    participant P as CombatImpactPlayback
    participant S as BattleStage
    participant H as BattleHud
    C->>P: 수신자 HP/상태/물감/지원 캡처
    C->>M: TryResolve 또는 ApplyCounter(전체 계획·치명 연쇄 자름)
    C->>P: Defer(도달 전 수신 상태 복구)
    C->>S: 공격·복귀 또는 주변 대상에 이동
    S->>H: 대상별 표현용 게이지 채움→100% 유지
    S->>C: 반응 시작/수신 콜백
    C->>P: 대상/주변/아군 결과 한 번 적용
    C->>H: 현재 숫자·밝은 피해 잔상·상태 이름
    C->>S: 폭발·흡수 형상, 폭발 중 스택 숨김
    S->>C: 자기 마지막 폭발 종료
    C->>H: 생존하면 잔여/빈 스택 표시
~~~

- EnemyEffectState는 물감 레이어를 복사하고 잔불/약화/약점/정지를 보존한다. 각 수신자 도달 전부터 HP나 물감이 미리 바뀌지 않게 한다.
- HealthDamageTrail은 System.Math 기반의 정확 감쇠다. 현재 값은 즉시 바꾸고 lost interval만 hold0.1초 뒤 smooth0.18초로 수렴한다. HUD 이미지와 월드 mesh가 같은 보간을 사용한다.
- 색 반응은 wet-paint 선행 분출을 생략하고 대상별100% 약0.26초 유지 뒤 accent/피해를 시작한다. 주변 이동 자체는 도달 전에 재생된다. 이 시간은 설정값이다.
- 적 공격은 기존 contact→ApplyEnemyAction 경로다. IncomingBeforeShield→실제 흡수량 차감→HP 초과 피해 순서다. Perfect는 둘 다 보존하며 충분한 보호막도 방어 입력을 받는다.
- 보호막 숫자는 즉시 표시한다. 최대 보호막 규칙이 없으므로 해당 보호막 생애의 관측 최대치를 작은 바의 분모로 사용한다. 보호막 잔상은 같은 감쇠이고0이 되어도 끝날 때까지 남는다.
- 상태 형상/이름은 무광·작은 크기로 유지·소멸한다. 일시정지는 피해 잔상·100% 예고·상태 모션을 같이 정지한다. 파티/원정 재구성은 과거 장식·예고를 정리한다.
- 플레이 편성/저장·네트워크·빌드 파이프라인은 이 변경에서 추가하지 않았다. 별도 Windows Player 빌드는 미실행이다.

### 11/30 후속 기준 정정

- 누적 예고는 붓 접촉에서 시작하며 복귀와 함께 진행된다. 주변 대상은 자기 도착 때 시작한다.
- full 채움과 확인 시간을 분리한다. full HUD 렌더 기회 →0.3초/최소3프레임 유지 →0.12초/최소3프레임 게이지 소모 →반응 순서다. 긴 프레임의 한 번에 건너뛰기를 방지한다.
- 최종 HUD 재표시 조건은 생존 AND PaintPercent>0이다. 잔여0이면 빈 게이지를 남기지 않는다. 위 빈 게이지 설명은 중간 구현이다.
- 몸의 각 색 흔적은 해당 색 실제 레이어 합계에 연동한다. 색/대상별 고정 seed로4개 불규칙 얼룩과2개 점을 만들고 농도·범위를 부드럽게 바꾼다. 대상당42mesh/7Material을 재사용하고 원정 교체 때 정리한다.

### 11/30 21:58 후속 확정

Controller.PresentEffects는 한 행동의 previewedTargets/hiddenTargets를 관리한다. Stage의 shouldPreviewStack predicate는 대상별 첫 반응에만 true를 반환한다. 후속 연쇄는 preview/채움 없이 accent를 호출하며 모든 단계/주변/지원이 끝난 뒤 hiddenTargets를 일괄 복구한다. 대상별 FinishBurst 조기 복구는 제거됐다.
full 예고는 숫자만 표시하고2프레임 렌더 뒤 첫 효과와 함께 사라진다. 이전 고정 확인/소모 대기는 제거됐다. HUD 잔여는 화살표 없이 실제 PaintLayers 순서의 색 이름+퍼센트를 줄바꿈하며 비연속 같은 색은 합치지 않는다. 전역 동일색 합산은 검토 중 구현했다가 사용자 정정으로 되돌렸다. 모델의 원래 레이어 소모/초과량 계산은 그대로다.

## 2026-11-30 독립 스킬·게이지 비용 후속

[기록/검증](2026-11-30_플레이어-턴-자유-스킬.md). CanAct(일반 행동), CanUseSkill(플레이어 선택 단계·생존·비용50), CanSelectPainter(둘 중 하나)를 분리한다. 스킬은50 차감하되 acted/ActionsRemaining을 바꾸지 않는다. Playback은 지급 전 게이지-50을 복구 기준으로 사용하며 충전/회수 지원은 각 수신 때 적용한다.
CompletePlayerAction은 일반 행동 또는 비용 충분한 생존 스킬이 남으면 Choose를 유지한다. 일반 행동0의 EndPlayerTurn은 게이지를 보존하고 Enemy로 전환하며, 둘 다 없으면 자동 전환한다. 전멸 판단은 먼저 처리한다. UI는 완료 캐릭터 선택·스킬 비용/현재 자원·종료 버튼을 동일 규칙으로 구동한다.

## 2026-12-05 2.5D 공간 연출 후속

기존 종이배우/전투 입력·수식은 유지하며 BattleStage.Spatial partial이4층전장측면/앞뒤배치·바닥물감풀·지면그림자를 맡는다. CombatController는 시작/갱신에 기존 Cinemachine을 고정 원근(33.8도)으로 설정한다. 선택/타격/방어로 카메라를 이동·회전/줌하지 않는다. 실제 명중 callback에서만 공격 물감이 발생하고, 방어/패링은 작은 섬광만, 반격은 상대 명중에서 작은 물감만 적용한다. GroundPaint.shader는 바닥전용이며 기존CombatFeedback.shader/지원색은유지한다. 상세 [과정/근거](2026-12-05_2.5D-공간감과-입체-전투-연출.md),[재현/검증](Evidence/2026-12-05/SpatialDepth/Results.md).

2026-12-05 추가: 치명 색 효과/광역묻음은 HP수신과 같은 프레임에 BattleStage.Defeat partial의 BeginEffectDefeat로 사망을 시작한다. presentedDefeats로 중복을 막고, 효과/idle/복귀는 사망 root 포즈를 덮지 않는다. PlayDefeats는 이미 시작한 사망이 모두 끝나기를 join한 뒤 다음 행동으로 넘긴다. 모델의 치명후 연쇄 취소는 유지한다. 직접평타/잔불의 기존전달도회귀검사했다.

2026-12-05 직접 명중 후속: FinishPlayerSwing은 평타·스킬·반격의 onContact HP/색 수신과 타격 피드백 직후 같은 BeginEffectDefeat를 호출한다. 피격 root 이동·최종 위치/scale 복원은 사망 body를 제외한다. 따라서 직접 공격도 HP0 프레임에 쓰러지고, 공격자 복귀/지원 효과는 계속되며 PlayDefeats는 완료를 join한다. 앞선 직접평타 기존전달 기록은 이 변경 전 상태다.

## 2026-12-11 공유 행동·선택 예측 후속

CombatModel은 actionsSpent/TurnActionLimit3을 판정의 공유 예산으로 사용한다. 평타/스킬/대기는 Resolve/Wait 성공에1차감, 색 연쇄/패링반격은 무료다. CompletePlayerAction은 생존·처치 다음 남은예산/가용행동을 보고 Choose 또는 Enemy로 넘어가며 CompleteResolution/ResetRound에서3회로 복원한다. PreviewAction은 EnemyEffectState/화가/선택·예산을 복제해 같은 TryResolve를 실행하므로 HUD의 전체화가 예측이 원본에 영향을 주지 않는다. Controller는 EncounterSeed로 공개 패턴을 재현하고 다음화가 강제 선택을 없앴으며 QuickAttack/QuickSkill을 기존 입력에 연결했다. HUD는 공유3점·전체 예측·카드 직접행동·공개전조를 표시한다. BattleStage.Spatial은 같은6슬롯 풀에서 공격의 후방 사선비산을 보강하고 quiet/방어·카메라는 유지한다. 상세/제약은 [작업 기록](2026-12-11_공유-행동과-전투-선택지.md).

2026-12-11 전술 후속: BrushStyle 찍기/덧칠/제압은 평타 피해·투입량·제압을 교환한다. 인접 호위는 ProtectorIndex로 판정하고 낮은 지면 연결로 표시한다. CleansesPaint 전조의 적은 실제 행동 접촉에 FIFO25%를 씻으며 저지/처치되면 취소된다. HP/색 잔여는 다음 턴까지 유지, 저지/약화는 턴 종료 복원. 선택형 PlannedBrushAction은 화가·대상·스킬·모드를 저장하고 복제 상태에서 예측, BrushPlanSlot은 물감 구상 표시·drag/drop만 맡는다. CombatFeedback은 100% 흐름 계열 반응에만 주폭발 뒤 가늘어지는 잔류를 고정12슬롯 안에 이어 그리며 판정 상태를 바꾸지 않는다. 기존114바닥표현 외 엄호3개 추가, 네이티브 coverBlock은 MonoBehaviour 필드 생성 대신 BuildSpatialStage에서 초기화한다. 사람 전술 행동/재미는 별도 검증 대상이다.

2026-12-11 최종 UI 결정 변경: 사용자 복잡성 지적으로 PlannedBrushAction/BrushPlanSlot 및 구상/드래그/개별행동 UI를 최종 코드에서 제거했다. 4화가 카드는 선택과 전체 결과 예측을 맡고 공통 공격/스킬/턴마침·CycleBrush 한 버튼으로 실행한다. BrushStyle/PreviewAction/엄호/지우기·잔여/흐름 판정은 유지한다. 위 구상 설명은 과거 중간 구현이며 최신 동작이 아니다. 상세 경위와 제거 코드 원본은 같은 작업 기록의 최신 단순화 절/Order 증거 참조.

2026-12-11 고유 공격 후속: 공통 BrushStyle/변경버튼은 제거했다. PainterDefinition.AttackMotion/AttackHits는 색과 독립인 동작/타수, TryResolve는 전체 계획, Defer는 수신 전 복원, Stage의 각 part→ApplyStrikePart는 HP/색 부분 전달을 맡는다. 마지막 또는 치명 part만 접촉 완료로 표시해 지원/패시브·후속색반응을 원래 순서로 수신한다. 총량/중복·순서·도중처치는 Playback, ComboWindup/Contact/Reach의 연속 궤적/피격/사망 표시는 Stage가 맡는다. 타수는 추가공유행동이 아니며 스킬비용50/행동1을 유지한다. 반복모션 지적과 검증은 [캐릭터별 기록](2026-12-11_캐릭터별-타수와-공격-모션.md) 참조. 검정/무지개는 미래 범위다.

2026-12-11 타격 입력 최종 후속: 사용자 선택에 따라 첫공격/각후속 모두 같은 Space/A/화면버튼으로 판정한다. AttackBeatTiming은 프레임시간/일시정지·중복수신·무입력 종료를 맡고 Stage의 접촉 콜백은 ComboAttackPlayback.ApplyHit를 호출한다. CaptureAttackState→등급별 PreviewCombo는 기존 규칙을 복제해 각 타의 피해/색 몫을 구하며, 최종 실제합계→PreviewCombo→Defer(costsAlreadyPaid)→AdoptDeliveredStrike가 반응/지원만 한 번 전달한다. 기존 ApplyStrikePart는 레거시 분할검사 경로이며 Controller의 최신 경로는 ComboAttackPlayback이다. 실제 접촉에 HP/색·grade피드백/사망을 같이 전달하고 그 뒤 색100%반응→잔여게이지, 마지막AP0도후속수신을 유지한다. 동작/손발 리그는 Stage가 관리하고 화면/카메라 흔들림은 추가하지 않는다. 카드 강조는 BattleHud가 기존 Outline+표식 한 번 생성 뒤 선택값/보간만 갱신한다. [최신 검증·제약](2026-12-11_타격별-모션-입력과-판정.md).

2026-12-11 전체 판정/정확한 방어 후속: CombatModel 공유PerfectWindow=.100/GoodWindow=.180을 기본/스킬/후속·방어가 함께 사용한다. JudgeAt은정확한double경계에1e-9계산오차만허용한다. Controller.defenseWindowOpen은실제적모션시계초기화→접촉까지입력을열고상태전환중이전clock노출을막는다. 모델은실제Perfect방어에만충전15(원거리)/10(근접)을한번지급하고counterGrade로근접정확성을전달해기본반격6/12를구분한다. 반격의색10%/무료행동·일반성공완전방어·스킬50·자원상한100은유지한다. 피드백은기존청록충전과강한반격표시/국소접촉으로연결하며고정카메라를유지한다. [의도·검증·한계](2026-12-11_전체-판정-완화와-정확한-방어-보상.md).

## 2026-12-11 Unity 6.7 전환

현재 엔진은6000.7.0f1(ea2b73bb28cf),URP17.7/Input·Cinemachine6.7/uGUI2.7이다. 이전절의엔진버전은각시점경위로보존한다. EngineImporter가메타/GUID·씬을유지하며렌더설정/플랫폼설정·머티리얼버전을변환했다. 모델/편성등8정적멤버는NoAutoStaticsCleanup으로기존읽기전용정의/수동ResetParty수명을명시했고계산·입력·전투수식은유지한다. ProjectAuditor기존7임계값은새지원API로복원·새프로세스재검증했다. [.7변환·검증·한계](2026-12-11_Unity-6.7-업그레이드.md).
