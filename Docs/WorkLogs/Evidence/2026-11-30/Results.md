# 2026-11-30 검증 결과와 재현

기준: 5b14331 이후 현재 작업 폴더. Windows x64, Unity6000.6.10f1, URP17.6.0, uGUI2.6.0, Pipeline1.0.1.
이 결과는 실제 도구 반환값을 요약한 것이다. 아래 전체 검사를 다시 실행했다고 해석하지 않는다.
기록 시각은 Asia/Seoul, 최종 UI/Console 확인은 2026-11-30 14:07 KST.

## 자동 검사

~~~text
PASS: 195 health trail assertions; hold, smooth convergence, retargeting, healing, pause, reset and frame-rate independence.
PASS: 1682 impact delivery assertions across 68 scenarios; no early HP/support, independent recipients, idempotent contacts, exact final rules, lethal chains.
PASS: 2508 assertions; four independent slots, 18 passives, seven native pigments, 21 ratios, charge/skills, saturation, spread/chains, counters, 15 expeditions and retries.
~~~

총4,385 assertions. assertion 개수는 독립 시나리오 수·커버리지 백분율이 아니다.
전달 검사는 일반 캐릭터18·스킬18·조합21·단색7·생존/치명3·반격1의 68시나리오다.
보간 검사는 단조 감소·초기 hold·다중 피해 재목표·회복·초기화·일시정지/유효하지 않은 delta·30/120Hz 동일 경과를 검사한다.
최종 색/작은 상태 이름 조정은 그 뒤 UI 컴파일·라이브로 확인했고 순수 전투 규칙은 변경하지 않았다.

~~~powershell
unity command script eval 'return ProjectDW.Editor.HealthDamageTrailTests.RunAll();' --project-path .
unity command script eval 'return ProjectDW.Editor.CombatImpactPlaybackTests.RunAll();' --project-path .
unity command script eval 'return ProjectDW.Editor.CombatModelTests.RunAll();' --project-path .
~~~

## 실제 Play Mode 검사

| 스크립트 | 실제 결과 |
|---|---|
| [VerifyHealthTrailRings.cs](VerifyHealthTrailRings.cs) | 아군/잡몹 Current=.5, Trailing=.84698308036641345; pause 동결, 밝은색 확인 |
| [VerifyHealthTrailBoss.cs](VerifyHealthTrailBoss.cs) | 보스 Current=.5, Trailing=.5733894952310421, alpha=.75; 정확한 gap·라운드 초기화·pause 통과 |
| [VerifyImpactTiming.cs](VerifyImpactTiming.cs) | 일반 접촉 main1, 3연쇄 main3/회복 수신12, 포화 main1/주변1; 실제 HP·잔상이 각 수신 콜백에서 변경. 최종 재실행도 통과 |
| [VerifyIncomingAndCounter.cs](VerifyIncomingAndCounter.cs) | 아군 피격1회가 적 접촉 때 발생·아군 잔상 시작, 포화 반격1회가 해당 적 효과 때 HP 변경 |
| [VerifyStatusIndicators.cs](VerifyStatusIndicators.cs) | 보호막·충전 준비·방어·잔불·약화·약점6종 활성, 비발광·이름 존재·비클리핑·입력 비차단 |
| [VerifyStatusExpiry.cs](VerifyStatusExpiry.cs) | 6종 만료 후 사라짐·이전 원정 장식 비활성, 최종 색/라벨 변경 뒤 재실행 통과 |

피해·회복 관찰 수는 서로 다른 수신 이벤트 수이며 사용자 효과 인지율·FPS가 아니다.
검사는 입력 간섭을 피하도록 컨트롤러 입력을 일시 중지하고 원래 상태를 복구한다.
상태를 직접 준비하는 fixture이며 자연스러운 전체 게임 사용자 관찰과 구별한다.
보간/효과 타이밍 검사에서는 HP·파티·물감·라운드를 바꾼다. 본인 검증 세션에서만 실행한다.
이미지 생성 때는 일시정지 상태에서 pause 메뉴만 숨겨 원래 전투 화면을 캡처했다.

## 화면 증거

- [아군/잡몹 피해 잔상](health-rings-trailing.png)
- [보스 피해 잔상](boss-health-trailing.png)
- [초기 은은한 상태 표시](status-indicators.png)
- [최종 대비·이름을 보강한 표시](status-indicators-readable.png)
- [첫 시도의 잘못된 사전 상태 캡처](health-rings-precondition-failed.png): 성공 증거로 사용하지 않는다.

이미지 해상도1600×900, 같은 맵 중심의 제한된 시각 검토다.
최종 상태 이름은 적4종을 최대2줄로, 아군 보호막/준비 상태를 체력 아래에 작게 배치한다.
전체 해상도·맵·사용자 인지율·재미를 검증한 것은 아니다.

## 오류·중단과 복구

- 신규 스크립트 첫 eval에서 타입 미확인: asset refresh/재컴파일 후 통과.
- 편성 객체가 없는 씬의 EnterBattle: 실제 씬 객체 확인 후 분기.
- 적의 기존 HP/생존을 보장하지 않은 half-gap 검사 실패: 최대 체력·표시를 명시적으로 준비해 재검사 통과.
- 전투 객체가 없는 시점의 검사: 객체·초기화 확인 후 재실행 통과.
- 마지막 피격/반격 스크립트 저장/실행은 자동 승인 검토의 사용량 한도로 한 차례 실행되지 않았다. 안전하지 않다는 판정이 아니며 우회하지 않았다. 사용자 재개 후 같은 승인 경로가 정상 동작해 실행·통과했다.
- Console 최종 cursor42, compilationFailed=false·consoleErrors=0·consoleWarnings=0. cursor6 이후 error 조회는 빈 목록.
- 검증 Play는 종료했고 runInBackground override·auto_tick을 false로 되돌렸다.

## 한계·다음 확인

Windows Player 재빌드, 전체 맵 라이브 재진행, 여러 해상도, 실제 사용자 과업/재미 평가, CPU/GPU/메모리 전후 측정은 미실행.
기능과 관측된 조건의 일치는 달성, 사람의 행동 유도·사용성/재미·효과는 미검증.
실측 전후 개선율에 대해서는 **정량 검증 미완료**다.

## 후속 확정 결과: 물감 수신·보호막·100% 선표시

위 본문은14:07 KST 이전 결과다. 추가 요구 후 중간/최종 결과를 아래에 덧붙인다.

~~~text
PASS: 2544 combat rule assertions (shield absorption/overflow/perfect defense + full expedition regression).
PASS: 1818 impact delivery assertions across 68 scenarios (now includes exact paint deferral/final layers).
PASS: 195 health trail assertions.
~~~

합4,557 assertions. 모델 검사36개 및 paint 상태 검사136개가 중간4,385개에서 추가됐다. suite가 달라 개선율/커버리지로 해석하지 않는다.

- VerifyStackTiming 5조건: 일반 번짐15 잔여, 주변 포화 생존0, 주변 포화 사망0, 보스3연쇄20, 주대상 사망20. 각 full preview1/2/2/3/1. 실제 모델 물감 변경은 해당 HP 피격과 동시에 발생했고,100% 전 파편/반응 형상 없음, 실제 HUD fill1을 최소0.16초 관찰 후 폭발, 사망 게이지 재표시 없음.
- VerifyShieldAbsorption 4조건(raw4): 보호막8→4 HP24유지, 2→0 HP24→22, 4→0 HP24유지, Perfect4→4 HP24유지. 현재 수치/피해 잔상이 contact에서 변경, 밝은 잔상 구간0.5..1/0..1, 완전 파괴에도 흡수 파편/문구 유지, pause동결·만료 뒤 숨김 통과.
- VerifyImpactTiming 수정 뒤 다시 통과: 일반1, 연쇄3/지원12, 주변1 및7개 검사.
- VerifyIncomingAndCounter 재실행 통과: 실제 피격1·포화 반격1.
- VerifyStatusIndicators는 작은 상태 라벨 대신 새 보호막 전용 숫자도 검사하도록 갱신해6종 표시·비클리핑 통과.
- VerifyStatusExpiry는 직전 충전 증가 피드백이0.65초 남은 조건에서350ms 확인 실패. 정상 획득 연출+fade가 끝나는1초 뒤 검사하도록 사전 조건을 고쳐 통과.

### 검증 범위 정정

최초100% 검사는 피해/반응 accent 전에100%만 확인했다. 기존 wet-paint 분출이 그 앞에 남아 사용자에게 먼저 폭발해 보였다. 사용자 지적으로 실제 시각 순서의 사각지대를 확인했고, 색 반응의 선행 분출을 제거했다. 최초 성공은 전체 시각 순서의 성공 증거가 아니다.
최종 검사는 첫100% 전 droplets/반응 형상이 켜져도 실패하도록 보강했다. [100% 먼저](full-stack-first.png)와 [그 뒤 폭발/HP 감소](burst-after-full-stack.png)를 함께 확인한다. [이전 예고 화면](full-stack-before-burst.png)은 순서 수정 전 중간 자료이며 최종 순서 증거로 사용하지 않는다.
[보호막 파괴 잔상](shield-break-trailing.png)은 완전 파괴 순간에도 숫자0/밝은 감소 바·흡수량 문구·청록 형상이 유지된 조건이다.
후속 캡처는 당시 Game View 크기784×464다. 앞의1600×900 캡처와 해상도 조건이 다르므로 전후 가독성 정량 비교에 사용하지 않는다.

[최신 CLI 출력](LatestVerification.txt), [초기 CLI 출력](FinalVerification.txt), [증거 해시](Inventory.md)를 구분한다.
재현: Play를 시작하고 프레임 증가를 확인한 뒤 위 스크립트를 --file로 eval한다. 상태/원정을 직접 준비하므로 본인 검증 세션에서만 실행한다. 종료 때 Play와 auto_tick/runInBackground override를 복구한다.

### 실패·미실행

- Play가 stopped인 상태에서 startup timeout. 상태 조회·정상 Play 시작 후 재검사 통과.
- 존재하지 않는 editor refresh 호출 실패. 명령 검색 후 AssetDatabase.Refresh eval 사용.
- 파일 저장 사이 누락 메서드2건과 후속 잘못된 블록 patch의 중간 컴파일 오류 발생. 문맥을 확인해 복구 후 compilationFailed=false. 실패를 숨기지 않고 작업 기록에 남겼다.
- 예고 화면의 이전 fixture 피해/충전 라벨 잔존은 직전 시나리오를 직접 교체했기 때문이다. 준비 단계에서 이전 transient를 지우고 최종 화면을 다시 캡처했다. 자연스럽게 전체 게임을 진행한 증거로 사용하지 않는다.
- Unity CLI1.1.0 업데이트 알림을 확인했으나 별도 승인 없는 설치/업데이트는 하지 않았다(현재1.0.1).
- 패키지/Windows Player·전체 맵 라이브·사람의 인지/재미·성능 전후 검사는 미실행. **정량 검증 미완료**.

## 최종 기준 갱신(21시대 재개)

앞의 '생존 시 빈 게이지 표시'는 중간 해석이었다. 사용자가 최종으로 잔여0이면 숨기라고 명시했고 구현/검사를 수정했다.
최종 흐름: 붓 접촉(주대상)/도착(주변)에서 표현용 색 누적 시작 →100%가 실제 렌더된 뒤0.3초·최소3개 비일시정지 프레임 유지 →게이지 소모를0.12초·최소3프레임 제시 →색 반응/피해 →마지막 자기 효과 후 생존하며 잔여량>0인 경우만 게이지. 새 모델 수치를 예고 때 먼저 적용하는 것은 아니다.
중간 통합검사의 'full 유지0.16초' 실패를 보존한다. 한 Animate 안에서 fill과 hold를 함께 계산한 방식은 긴 프레임에서 건너뛸 수 있었다. 분리 후6조건(기존5+350ms 의도적 긴 프레임)을 검사한다. 외부 poll이1프레임 소모를 관측하지 못한 실패 뒤 소모 단계도 따로 유지한다. 생산 코드에 Thread.Sleep은 없고 증거 fixture에서만 사용한다.

다색 표시의 첫 격자 배치/같은 윤곽은 사용자 평가에서 '너무 정규화됐다'고 지적됐다. 초기 화면은 중간 시도로 보존하고, 최종은 색/대상별 seed가 다른4개 불규칙 얼룩+2개 작은 점으로 교체했다. 위치·각도·크기·늘어진 자국이 달라 서로 겹친다. 매 프레임 랜덤화하지 않는다. 각 색 양에 따른 영역/농도 보간은 유지한다.
최종 자료: [농도10/20/30의 다색 얼룩](organic-pigments-10-20-30.png), [빨강10](organic-red-10.png), [빨강60](organic-red-60.png), [7색](organic-seven-pigments.png).
[최종 스택 출력](FinalStackVerification.txt), [보호막 출력](FinalShieldVerification.txt), [다색 출력](FinalPigmentVerification.txt), [통합 출력](FinalIntegrationVerification.txt)을 따른다. LatestVerification.txt는 중간 출력이며 최종 통과 자료가 아니다.
최초 코드에서는7Material/14mesh였으나 최종은7Material/42mesh(대상당)다. CPU/GPU 비용/전체 해상도 검증·사용자 최종 자연스러움 평가는 별도이며 **정량 검증 미완료**다.

### 최종 판정

최신6조건 전부 통과: 소비 전 full 횟수/소모 관찰1/2/2/3/1/3; mode5에서350ms 긴 프레임 실제 수행. mode1은 생존·잔여0·게이지false, mode2/4는사망·게이지false, mode0/3/5는 생존·잔여15/20·게이지true다.
최종 불규칙 얼룩3/7색·농도·동일 색 합산·일시정지·제거·사망·원정 정리 통과. 빨강10→60에서 root 배율0.7187936→1.10840714, 가중RGB 밝기 지표0.738025844→0.564148545를 읽었다. 실제 사용자 인지 향상률이나 물리적 휘도 측정이 아니다.
최신 수정 뒤 개별 피해/지원7검사와 실제 피격1·반격1 회귀 통과. [최종 Console](FinalConsoleStatus.txt): 새 세션 cursor20/errors0/warnings0/compilationFailed=false. 이전 세션 오류를 삭제한 뜻이 아니다.
Play 종료·auto_tick/runInBackground=false를 확인했다. 소스 커밋 전, 최종 문서/실패 경위/달성 평가·인계는 [작업 기록](../../2026-11-30_체력-피해-잔상과-보간.md)을 따른다.

## 후속 연쇄 표시 최종 결과(21:58 KST)

기존6조건/각 효과마다full 예고는 이전 동작이다. 최신은 [VerifyChainGaugeTiming](VerifyChainGaugeTiming.cs)의7조건과 [실제 출력](ChainGaugeVerification.txt)을 따른다.
대상별 첫100%만 예고하며 별도0.3초/0.12초 확인·소모 대기는 제거됐다. full 렌더2프레임 뒤 게이지 숨김과 첫 효과가 시작된다. 후속 효과는 재채움 없이 이어지고 전체 효과/지원 종료 후 실제 양수 잔여만 표시한다. 초기 한 프레임 표시가 주변 대상에서 관찰되지 않은 실패를2프레임으로 보강했고7조건 통과했다.
mode0~6 full 예고1/2/2/1/1/1/1. mode3/5는3효과/예고1/최종20, mode6은4효과/예고1/최종20. 중간 gauge 재등장/명칭 대체 없음, 생존0·사망은 숨김.350ms 긴 프레임 조건 통과.
색은 비연속 같은 색도 별도 항목이다. 전역 합산 시도를 되돌렸고 모델 기존 순서·소모·이월을 보존했다. [R40/B20/Y10/B20 화면](ordered-paint-percentages.png)에서 화살표 없는 실제 색별 퍼센트·2개 파랑·비클리핑을 확인했다. full-stack-first.png는 최신의 숫자만 표시하는100% 화면이다.
[규칙/전달 재검사](ChainRulesVerification.txt):2544/1818 assertions 통과. [접촉·지원·피격·반격 회귀](ChainImpactVerification.txt) 통과. [최신 Console](ChainConsoleStatus.txt):cursor40, compilationFailed=false, 해당 세션 errors0/warnings0. Play와 두 override 복구.
과거 FinalStackVerification/VerifyStackTiming은 이전 수용 기준 자료로 보존하며 현재 검사에 그대로 쓰지 않는다. 정량 성능/실제 인지·재미·전체 해상도/Player 검증은 미완료다.

후속 비용/행동 분리 검증은 [독립 스킬 결과](IndependentSkills/Results.md)를 따른다. 연쇄 회귀 재실행에서 기존 순서 화면3장(full/폭발/순서 퍼센트)은 비용50 UI가 포함된 현재 작업 폴더로 다시 캡처됐다. 초기·이전 형상 화면은 별도 파일로 보존하며 이 화면을 과거100 비용 UI의 증거로 해석하지 않는다.
