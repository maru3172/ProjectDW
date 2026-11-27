# 실행 결과 전사와 소급 로그 관찰

작성: 2026-11-27 KST.
A는 11/25 이 대화의 실제 도구 결과를 핵심만 전사한 것이다. 원본 stdout 파일이 있는 것처럼 주장하지 않는다.
B는 11/27 남아 있는 로그를 읽은 관찰이다. 날짜와 근거가 다르므로 합쳐 '오류 없음'으로 쓰지 않는다.

## A. 11/25 대화에서 확인된 실행 결과

### 규칙 검사

실행: unity command script eval 'return ProjectDW.Editor.CombatModelTests.RunAll();' --project-path <project>

- 중간 작업: PASS: 2338 assertions; four independent slots, 18 passives, seven native pigments, 21 ratios, charge/skills, saturation, spread/chains, counters, 15 expeditions and retries.
- 규칙 최종: PASS: 2508 assertions; four independent slots, 18 passives, seven native pigments, 21 ratios, charge/skills, saturation, spread/chains, counters, 15 expeditions and retries.
- 중간 실패: InvalidOperationException: ordinary hit is a weak ten-percent dab. 기대값에서 제거된 빨강 +2를 수정 후 통과.
- 2,338과 2,508은 같은 suite 고정 성능 비교가 아니다. 최종 피해 표시 수정 뒤 규칙 suite를 다시 실행하지 않았으며 그 수정은 제어·표시 경로다.

### 실제 Play Mode

실행 스크립트: Retrospective/VerifyPresentation.cs, Retrospective/VerifyLethalPresentation.cs.

~~~text
PASS: arrow follows selection without text; one attack and return before 2 chain effects; painter and brush stay at home across 293 samples; pause resumes correctly; phase=Choose.
PASS: arrow follows selection without text; one attack and return before 2 chain effects; painter and brush stay at home across 148 samples; pause resumes correctly; phase=Choose.
PASS: lethal reaction remained visible for 96 samples, canceled later reactions did not play, defeated target removed only after final effect.
~~~

화살표 진단: active=true, rect=40×46, color alpha=1, Outline 포함 vertices=45, cull=false.
293/148은 서로 다른 중간 변경 상태의 관찰 수다. 96도 단일 시나리오의 polling 수이며 시간·FPS가 아니다.
검증 사전 상태 오류: FormationScreen 없는 씬에서 EnterBattle의 NullReferenceException, Battle not ready, 잘못된 CanvasRenderer.GetMesh 인자의 CS1501.
이들은 검증 도구·준비 오류이며 자동으로 게임 코드 결함의 원인과 같다고 볼 수 없다.

### 컴파일·Console·Git

- Unity script recompile 후 최종 groundTruth: compilationFailed=false, compiling=false, consoleErrors=0.
- 누적 counts.error에는 잘못된 명령 등의 이전 항목이 남아 있었다. console clear는 하지 않았다.
- 에디터 종료 후 dotnet build Assembly-CSharp.csproj: 오류 0, 경고 12, 표시 경과 00:00:06.51(단일 출력값, 빌드 성능 비교 아님).
- 경고에는 .NETFramework 4.7.1/4.7.2 호환과 참조 버전 충돌이 포함되었다. 전체 stdout 파일은 보존되지 않았다.
- 커밋 0c45210: 9 files changed, 486 insertions(+), 155 deletions(-).
- push: main → main, 2e5e374..0c45210. ls-remote refs/heads/main과 HEAD가 전체 해시 0c452107fd37dd6883ce68a588dc1ffe9ef79b6f로 일치했다.

실패한 실행 환경: sandbox setup helper exit code 1, node_repl kernel 종료; 승인 검토 적용 실행 경로로 작업을 계속했다.
지원하지 않는 script --detail·job list 명령은 실패했다. 이 명령을 재현 절차로 복사하지 않는다.
PowerShell 백틱이 섞인 JS 문자열은 SyntaxError로 파일 쓰기 전에 실패했다.
마지막 Temp 백업은 경로 부재로 실패했다. 백업 성공으로 기록하지 않는다.

## B. 11/27 보존 로그 조사

원본은 로컬 Logs/Editor-prev.log이다. .gitignore 대상이며 이 문서에 민감정보 없는 핵심만 전사했다.
당시 코드 버전·정확한 발생 구간·최종 검증과의 선후는 확정하지 못했다.

~~~text
NullReferenceException: Object reference not set to an instance of an object
  at ProjectDW.UI.BattleHud.LateUpdate ()
  source: Assets/ProjectDW/Scripts/UI/BattleHud.cs:348
Error reason is 'NoSubscription' and no additional error information was provided.
~~~

선형 문자열 검색 결과:

| 검색 문자열 | 매치한 줄 수 | 해석 |
|---|---:|---|
| NullReferenceException: Object reference not set to an instance of an object | 405 | 로그 줄 수, 독립 세션·재현 횟수 아님 |
| ProjectDW.UI.BattleHud.LateUpdate | 405 | 해당 스택 표시 수 |
| NoSubscription | 49 | 패키지 서비스 오류 표시 수, HUD 예외와 인과 미확인 |

심각도/우선순위: 반복 HUD 예외는 런타임 표시를 깨뜨릴 수 있어 우선 재현 대상으로 인계한다.
후보는 씬 전환·초기화·카메라/Stage 참조 수명이지만 **가설**이다. 어느 참조가 null인지 확정하지 않았다.
NoSubscription은 패키지 접근 상태로 보이나 원인·게임 영향·계정 조치는 이번 범위에서 확인하지 않았다.
이 문서화 작업은 게임을 실행해 재현하거나 코드를 고치지 않았다. 상태는 **관찰됨 / 원인·해결 미확인**이다.

조사 재현(프로젝트 루트, 개인정보 출력 주의):

~~~powershell
(Select-String -LiteralPath 'Logs/Editor-prev.log' -SimpleMatch -Pattern 'ProjectDW.UI.BattleHud.LateUpdate' | Measure-Object).Count
rg -n -m 4 -A7 'NullReferenceException' Logs/Editor-prev.log
~~~

로그 교체 후 개수가 달라질 수 있다. 위 수치는 11/27 읽은 파일 스냅샷의 검색 결과다.
다음 작업은 로그 출처/버전을 확보하고 새 검증 세션의 오류 cursor·씬 전환·프레임·카메라 참조를 연결하는 것이다.
기존 최종 Console 0오류만으로 이 405줄의 해결을 주장해서는 안 된다.
