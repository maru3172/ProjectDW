# 명중 동시 적용·행동 식별·접촉감·배합색 후속 검증

2026-12-02 Asia/Seoul. 기준 `8feac77b6f1c091df4e597a5a4ff5219afe6817a`. [전체 과정](../../../2026-12-02_전투-임팩트와-지역별-공략.md), [파일별 증거/해시](Inventory.md), [소스 스냅샷](SourceState.csv). 최종 게시 해시는 전체 기록 마지막에 갱신한다.

## 목적과 최종 구조

사용자 요구: 평타 완료를 문구/체크 없이 식별, 사용 가능한 스킬은 밝게 유지, 선택 원이 HP를 가리지 않게 내부 배치/아군 확대, 공격·스킬 명중에서 피해/색을 동시에 반영, 100% 선표시 후 별도 색 효과, 스킬명과 피해 숫자 표시, 스킬 자체 게이지 유지, 자동 효과 Perfect! 제거. 정확 공격/막기/패링의 손맛과 순색 한방을 강화하고 실제 비율의 배합색을 사용하되 보호막/충전의 기존 게이지 색·영롱함을 복구한다.

`입력/타이밍 판정 → ResolveHit(Contact+색 Steps 계획) → Playback.Defer → 실제 붓 접촉(HP+색 입력+숫자/스킬명+게이지 보간 시작) → 복귀/지원 수신 → 100% 완료 확인 → 색 Steps 수신 → 생존 시 초과분 → 처치/다음 행동`.

- 100%를 만드는 일반 타격과 스킬 본체 피해는 색 피해에 합치지 않는다. Contact 대상/광역/아군 수신은 각각 1회, 치명 타격 이후 추가 색 연쇄 중단. 스킬50 비용/기존 충전량 유지.
- 스킬 본체는 실제 붓 접촉에 전달하고, 이미 전달한 스킬의 후속 연출은 본폭발/피해/색을 반복하지 않는다. 색이 덜 찬 스킬도 게이지를 유지한다. HUD는 같은 callback에서 변화량22% 즉시 반응, 나머지120ms 보간. 100% 완료 프레임 후 색 폭발 때만 숨기고 마지막 잔량을 복원한다.
- 평타 미사용은 붓을 든 자세, 사용했으면 붓을 쉬는 자세. 스킬 가능하면 몸을 밝게/청록 오라 강조, 둘 다 불가하면 몸30% 음영. 스킬만 사용하면 평타 완료 상태를 만들지 않는다. 다음 턴 초기화, 공유 material은 MPB로 보호한다.
- 아군 HP 반경.80/.63, 내부 선택.58/.41+외곽.025. 일반 적.60/.43, 보스1.2/1.02. 검정/종이색 대비와 분홍/금색을 유지한다. 아군 HP 글자 z=-1.20, 일반 적 숫자/rail만 Canvas40 아래로 이동한다.
- 성공 접촉 국소 홀드 Good25ms/Perfect65ms/반격40ms, 패링의 적 반동/방어자 튕김과 막기/패링 음향 구분. 판정창/피해/입력/카메라/TimeScale은 유지한다.
- 순색은 같은 1회 피해로 응집 본폭발·굵은 방울·70ms 뒤 짧은 여파·추가45ms 접촉 강조/더 무거운 피격과 저음. 혼색 크기 상한/농도·비중 규칙 유지. atlas/20mesh 풀 재사용, 새 패키지/이미지 없음.
- 본폭발 색은 실제 두 색/비율의 RYB 근사, 원래 색 방울도 비율대로 유지. 빨강+노랑=주황/노랑+파랑=초록/빨강+파랑=보라, 흰색은 밝힘, 보색은 갈색. 물리 스펙트럼 모델은 아니다. 실제 보호막은 `Palette.Shield`, 스킬 충전/잔광은 `Palette.SkillResource`를 따른다. 전역 셰이더는 기준 버전 그대로 복원했다.

관련 구현은 CombatModel/CombatImpactPlayback/CombatController, BattleStage/CombatFeedback/BattleHud 및 Editor 회귀4파일이다. 별도 서버·저장/배포 파이프라인은 없다. 기존 Unity6000.6.10f1/URP17.6.0, Windows Editor Play, 실제 현재 Game view 크기를 사용한다. 스틸은 도중 일시정지 후 수동 callback 상태를 캡처하고 실제 frameCount 증가를 별도로 검사한다.

## 실행과 증거

모델 [정상 셰이더 최종 결과](ModelChecks-Restored.txt): 모델2960/수신2141(68시나리오)/지역191/독립스킬587/배합1637/잔상195 = **7711 assertions**. [최종 컴파일](Compile-ContactFrameFinal.json). shader는 C#과 별도 검사, 정상 복원 결과 messages=[] 및 supported=true를 함께 확인했다.

- [명중 검사](VerifyContacts.cs): [최종88조건 통과](ContactChecks-Complete.txt). [프레임/HP/색/팝업 원본](ContactTrace.csv). Good9/Perfect12+순색20, 스킬Good21/Perfect24+순색20, 100 전후/45/115→15, 광역·보호막 스킬의 계획 대비 실제 수신 합, 치명 종료. 정상 shader·빈 평타 yield 제거·충전색 수정 후 결과다.
- [식별/선택 검사](VerifyReadability.cs): [163조건 통과](ReadabilityChecks.txt). [3지역/일반 적/보스 36개 링 측정](SelectionMeasurements.csv): 아군 외곽.605<HP빈영역.63, 일반적.625<.64, 보스1.225<1.28; 현재화면 stroke약7.3~7.8px. 숫자의 실제 glyph box와 선택 외곽 box 분리. 사람의 식별 성공률은 아니다.
- [전체 전투/Good·Perfect 방어 검사](VerifyPlayback.cs): [99조건 통과](PlaybackChecks.txt), 마지막 기본/색 치명→죽음·보스·예고 반격·Good/Perfect 막기/패링/반격·보호막 흡수/파괴·잔불사망·3지역HUD.
- [물감 메시/배합/순색 검사](VerifySizes.cs): [65조건/14접촉 통과](SizeChecks.txt), [현재 측정 원본](Measurements.csv). 순색7/배합 비율/실제 방울색 할당·1회 callback·크기상한·하늘색보호막·충전/20메시풀 유지. [순색빨강](Pure-Red.png), [혼색50:50](RedBlue-50.png), [기존 하늘색 보호막](Regression-ShieldAbsorb.png), [패링 접촉](Regression-Defense-ParryContact.png)을 직접 열어 물감 형태/색을 확인했다. 단발880×440이며 이전784×464 측정과 화면 조건이 달라 A/B 수치 비교를 하지 않는다.
- [원래 폭발의 동시 주변 묻음 검사](VerifyBurstCoats.cs): [49조건 통과](BurstCoatChecks.txt), 숲/설원·한폭발에 주변Coat/피해·이동선/전송방울 없음·수신자100% 선확인/2연쇄·초과5·갑옷·풀20 유지.
- [최종 상태](FinalFeedbackState.txt): shader오류0, Shield `9CDAF4`/Skill `35D6C7`, 생성된5타격음 peak≤.32/길이.12~.29초. 청취·음량 안전성 평가를 대신하지 않는다. [Console](Console-Final.json)은 현재컴파일실패false/Editor오류0·경고0; 버퍼의 과거실패6/경고1은 보존되어 있으므로 전체이력오류0이라고 쓰지 않는다. [현재cursor 이후 신규오류0](Console-NewErrors.json). [Editor 정리](Editor-Final.json): 자체Play stopped/runInBackgroundfalse, auto_tickfalse 복원.

재현: Editor stopped 확인 → `unity recompile --project-path . --format json` 성공/ShaderUtil 확인 → `unity command editor set_auto_tick --project-path . --enabled true` → runInBackground=true → Play start → `unity command script eval --project-path . --timeout 120 -- --file Docs/WorkLogs/Evidence/2026-12-02/ActionReadability/VerifyContacts.cs --timeout 110` → Readability/Playback/Sizes/BurstCoats → console → 자신의 Play stop/설정false. 스킬/평타 판단은 fixture가 실제 Controller.Proceed/UseSkill→Resolve→Coroutine/Stage callback을 거치며, 타이밍 입력만 목표 시각으로 고정한다. 자연 플레이 및 사람 반응 시간 검사는 아니다.

## 실패·판단 변경 보존

- [지역 변수 CS0136](Compile-All.json), [스킬 분기 재발](Compile-Immediate.json): 이름 충돌 수정. 실패 후 옛 assembly를 통과로 쓰지 않았다. 이전 compilationFailed 잔여 플래그는 현재 상태/새 코드 검사로 구분한다.
- [반격 fixture 누락](CounterTestOrderFailure.txt): Contact 전송을 새 API에 맞춤. [갑옷 기대값 변경](ArmorExpectationChange.txt): 기본 타격은 갑옷4 감쇠, 이후 색 효과는 별도라는 실제 규칙 변경.
- [fixture의 동기 callback 가정 오류](ContactFixtureTimingFailure.txt): Resolve 직후 이미 명중하는 평타를 미적용으로 기대했다. 반대로 스킬은 후속 이펙트 수신에서만 일치했으므로 사용자 관찰을 받아 실제 붓 접촉 기준으로 옮겼다. 옛68/73/Colors88 중 오류 shader 시기의 검사는 논리 상태만 증명한다.
- [선택 하위 경로 오류](ReadabilityFixturePathFailure.txt), [아군 숫자 겹침](SelectionOverlapFailure.txt), [적 숫자 겹침](EnemySelectionOverlapFailure.txt): 경로 fixture와 실제 배치 문제를 구분하고 숫자 위치 수정 후 전체163 재검사.
- [색 공간 shader 오류](ShaderColorFailure.txt), [실제 분홍 사각형](Rejected-ShaderError.png): `SRGBToLinear` 미선언. C# 컴파일과 isSupported=true만 믿은 검사 공백. 전역 shader 변경은 기각/전부 복원했고 shader messages=[]와 실제 wet 캡처를 재확인했다. [atlas 경계 alpha 원본](AtlasEdgeAlpha.txt)은 원인 배제 자료다. 원래 보호막/충전 게이지색 유지.
- [빈 평타 coroutine 한 프레임 대기](EmptyPaintFrameFailure.txt): 색 효과 없는 PlayPlayerEffect의 빈 선행 yield를 제거해 일반 평타도 접촉 즉시 처리. 최종 재검사 결과를 아래 추가한다.

## 의도·방향성 대비 달성도와 한계

| 의도/구분 | 관찰 가능한 기준 | 실제 결과/근거 | 달성 정도 | 남은 격차 |
|---|---|---|---|---|
| 기능: 명중과 HP/색 일치 | 평타·스킬 접촉 callback에 HP/색·숫자 동시 | 모델수신2141/실제88, 프레임 원본 | 검사범위 달성 | 자연 입력/Player/모든 해상도 |
| 기능: 스킬/색 폭발 구분 | 스킬명·피해, 게이지 유지/100 선행·잔량 | 실제 Contact fixture | 검사범위 달성 | 장시간 플레이 |
| 기능: 행동/선택 식별 | 붓 자세/오라/음영·체력 glyph 미간섭 | 실제163·36링 측정 | 검사범위 달성 | 사용자 인지/색각 다양성 |
| 실제 행동 유도 | 평타 후 가능한 스킬을 알아보고 사용 | 가능한 상태/API와 시각 단서 확인 | 부분 달성 | 사람의 실제 선택/혼동 빈도 미측정 |
| 사용성/재미·효과 | 성공 조작/순색 한방의 손맛·물감 배합 차이 | 구현·회귀/스틸, 사용자 중간 문제 반영 | 미검증 | 최종 사용자 청감/재미/눈부심·밸런스 |

**정량 검증 미완료**. 동일 조건 반복 전후 성능/인지·재미 기준값이 없다. 아래 수치는 구현 범위/단발 관측이며 개선율을 만들지 않는다.

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| 아군 HP 외경 설정(월드 단위) |1.42|1.60|+0.18|성능/체감 개선율 아님|코드값 확인 각1 |
| 선택 stroke/glyph box 겹침 |이전 전체 기준 없음|36링에서 겹침 없음|비교 불가|산출 불가|현재 각1 |
| Resolve 접촉 전/후 관찰 사이 추가 프레임 |동일 조건 미측정|0프레임, HP/색/HUD 동시 반영|비교 불가|산출 불가|현재4조건 각1 |

국소 홀드/순색 여파는 행동당 짧은 연출 시간이 추가되고 굵은 여파 메시로 overdraw 비용이 있을 수 있으나 CPU/GPU/메모리·GC는 미측정이다. 사람의 타격감 향상률이나 복잡도 개선을 주장하지 않는다. 사용자 기여는 요구/관찰·기각·색 복구 방향 결정, AI 기여는 코드 조사/수정·원인 검증·fixture/실제 플레이·실패 보존·기록이다. 후속은 최종 사용자 체감 확인 → 자연 원정/지원·광역 밸런스 → Windows Player/다양 해상도/성능 반복 측정 순서다. 이전 작업 기록·실패를 삭제하지 않았다.

구현 [cb35fd34ad311a0246e8dc894042a1a04aadbb2b](https://github.com/maru3172/ProjectDW/commit/cb35fd34ad311a0246e8dc894042a1a04aadbb2b) 커밋·origin/main 게시 완료. [푸시 원문](Push-Code.txt), LFS64객체6.3MB/ls-remote 해시 일치 확인. 사람의 최종 평가/Player/반복 성능은 미검증으로 남긴다. 실제 게시 상태를 담은 문서 후속도 함께 커밋·푸시한다.
