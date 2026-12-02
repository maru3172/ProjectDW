# 폭발에 함께 맞아 묻힘·조합 합산 비중 검증

게시 추적 갱신(12/02 22시대): 구현 [8feac77b6f1c091df4e597a5a4ff5219afe6817a](https://github.com/maru3172/ProjectDW/commit/8feac77b6f1c091df4e597a5a4ff5219afe6817a)는 이전 실행에서 origin/main 푸시와 원격 해시 일치를 확인했다. [푸시 원문](Push-Code.txt), LFS54객체5.4MB. 후속 기록 쓰기만 당시 사용량 제한으로 중단되어 이번에 연결을 복구했다. 이후 명중/식별 후속은 [별도 결과](../ActionReadability/Results.md)와 구분한다.

기준 e1fdf6c4261839b949bfd3b4e0964b889e64a212 이후 작업 폴더. Windows Unity6000.6.10f1/URP17.6.0/uGUI2.6.0/Pipeline1.0.1,784×464,2026-12-02 Asia/Seoul. [결정·수정 과정](../../../2026-12-02_전투-임팩트와-지역별-공략.md),[원본 목록/SHA256](Inventory.md),[소스 스냅샷](SourceState.csv).

## 최종 동작

주폭발 contact callback에서 주변 수신자도 함께 물감을 맞아 움찔하고 작은 젖은Coat가 튄다. 적 사이 비행방울/선/이동시간은 없다. 단순 번짐은 같은 callback에 HP·색15%·갑옷파괴,추가100%반응이있는수신자는같은순간Coat를맞고그다음자기100%확인후기존색반응이적용된다. 해당수신자의두번째색반응은Coat/전송을반복하지않는다. 기존충전지원트레일은현상유지이며적간물감전송과구분한다. 주폭발음한번+작은피격음,후속색반응은자기조합비중의폭발음. 금색패시브/Perfect/몸비율/하늘색보호막은유지한다.

조합의100내부비율과실제100중물감량을분리했다. MixReaction.BasePercent+FinishPercent/TotalPercent는조합내정규화100,ContributionPercent는원래두층합,Fullness=ContributionPercent/100. FillPaint가실제두층합을보존하므로Red40/Blue30/Yellow30→RB70/BY60이며내부비율은4:3/1:1. 한게이지100을한번만소비하고공유색은인접쌍각각에참여한다. 실제반응피해/회복/보호막·제어/잔향에비중을반영,기본공격/타이밍보너스와충전은기존이다. 예시실제VFX power=.8229805/.707962. 순색100은큰응집폭발로유지,일반혼색/부분조합은작게. 이결정은이전'모든연쇄쌍Fullness1'에서사용자지시로바뀐것이다.

## 최종 검사

| 검사 | 결과 | 근거/범위 |
|---|---|---|
| 새조합/기존모델 |1296+5740 통과 |[ModelChecks](ModelChecks.txt).새70/60원래량·성격비율/위력·크기축소·게이지1회.기존2951/지역189/수신1818/독립스킬587/잔상195.시뮬레이션길이변화로기존모델검사수가달라짐. |
| 실제 Stage14프로필 |65 통과 |[SizeChecks](SizeChecks.txt),[fixture](VerifySizes.cs),[원본CSV](Measurements.csv).크기/색별방울/7순색/풀20·충전.68·지원량.시각프로필은후속동시callback수정과동일하다. |
| 실제70/60 두반응 |17 통과 |[WeightChecks](WeightChecks.txt),[fixture](VerifyWeights.cs),[CSV](WeightedMeasurements.csv).최초100후실수신2회/각기여량·power/몸비율/Perfect없음/게이지1회소비. |
| 폭발동시묻힘 |49 통과 |[BurstCoatChecks](BurstCoatChecks.txt),[최종fixture](VerifyBurstCoats.cs).숲/설원3시나리오,공통폭발에서주대상/일반주변HP/15%색동시적용,비행방울0/선0,Coat2/공통압력1,추가반응100후2회/5%초과분/새전파없음,얼룩유지/갑옷/clip/풀20. |
| 광역처치 |숲7/설원7 통과 |[FinalAreaChecks](FinalAreaChecks.txt),[FinalSnowAreaChecks](FinalSnowAreaChecks.txt).동시공통폭발수신→3처치/병렬퇴장→RoundCleared,스킬50·허위반격없음. |
| 일반Controller회귀 |98 동적조건 통과 |[FinalPlaybackChecks](FinalPlaybackChecks.txt),[fixture](VerifyPlayback.cs).치명첫효과뒤연쇄취소/보스/막기·패링·반격/보호막흡수·깨짐/화상/3지역HUD. |
| 컴파일/Console/정리 |현재오류0/경고0·컴파일실패false |[Compile-Simultaneous](Compile-Simultaneous.json),[Console](Console-Final.txt),[Editor](Editor-Final.json).누적버퍼오류1은아래초기CS0165이력.본인Play종료/auto_tick·runInBackground=false/stopped. |

자동fixture의HP500은죽지않는연쇄/묻힘검사용이고게임수치를변경하지않았다. 1HP광역은처치검사용. actualController는실제수신callback을사용하지만자연원정·사람입력검사가아니다. polling검사수44/155/98차이를개선율로쓰지않는다. 최종사진Burst-ForestPlain/Mixed/SnowPlain와Settled,Weighted-Step1/2를직접확인했다.

## 전후 크기 관측

이전구현0747281의[원본](../ConcentrationFeedback/Measurements.csv)과동일VerifyConcentration기반fixture/seed0/age.1초/동일카메라·784×464를비교했다. 조합별프로브는게임상태를바꾸지않는Stage정지시점이며각1회다. 외곽은실제메시의투명atlas쿼드여백도포함,실제물감픽셀면적이아니다. '전반적으로큼'을줄이려는국소지표로낮음방향을정했지만작을수록언제나좋은뜻은아니다.

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| RedBlue-50 외곽폭(px) | 207.011 | 145.692 | -61.319 | 29.62% 범위축소 | 전1/후1 |
| RedBlue-90 외곽폭(px) | 272.772 | 225.681 | -47.091 | 17.26% 범위축소 | 전1/후1 |
| Pure-Red 외곽폭(px) | 357.238 | 317.648 | -39.590 | 11.08% 범위축소 | 전1/후1 |

수치는범위축소율이며타격감/성능/재미개선율이아니다. [전14항목·변화량원본](SizeComparison.csv). 전후각1회여서평균/편차/중앙값·상위지연값을추정하지않는다. **정량 검증 미완료**: 반복A/B·사람평가·CPU/GPU/메모리/GC/프레임/장기밸런스·Windows Player없음. 작은조합을약하게했으므로기존다색연쇄총피해/회복/제어가줄어들며실제자연원정밸런스는후속검증사항이다. 스킬충전량/비용은유지했다. 같은12event+ready4+spent4풀과기존wet atlas를써새패키지/이미지·입력·카메라·시간정지없음. 단발Coat메시가추가되지만실제성능비교는미측정이다.

## 기각·실패·변경 이력

- 초기안은 .28초 부채꼴 비행 후 수신.37/44조건·전투155·광역7+7에통과했으나사용자가'옮겨가는것이아닌터진물감을맞는느낌'이라고바로잡아기각했다. [이동형코드](RejectedMovingSplashDraft.cs),VerifySpread/SpreadChecks/SpreadFinalChecks와Forest*-Flight/Coated사진은그당시이력이다. 최종코드는이동형을포함하지않는다. 옮겨묻히는연쇄아이디어는사용자가나중에주기로해보류했다.
- 새모델회귀에서단락평가 out result의CS0165발생: [Compile-Tests](Compile-Tests.json). 두Check로분리했다. 쉘이실패후eval을실행해이전assembly의경계검사가실패한 [StaleAssemblyCheckFailure](StaleAssemblyCheckFailure.txt)는최신기능결과가아니다. 컴파일exitcode를확인해재검사했다.
- [Compile-Fixed](Compile-Fixed.json)는오류0/failedfalse인데이전compilationFailedtrue가남았다. Editor currentgroundTruthfalse/새1296실행/최종Compile-Simultaneousfalse로현재상태를구분했다. 옛플래그를통과근거로사용하지않음.
- 작은수치일지라도추가가중치를피해에중복곱하지않는다. ContributionPercent로기존Scale에한번반영하고VFX의크기곡선은별도다. 100미만에서발동시키거나게이지를여러번소비하지않는다.

## 재현/인계

Editorstopped→recompile성공확인→ModelChecks의6종RunAll→auto_tick/runInBackgroundtrue→Play→VerifySizes.cs→VerifyWeights.cs→VerifyBurstCoats.cs→Final-VerifyAreaContacts.cs→Final-VerifySnowAreaContacts.cs→VerifyPlayback.cs→Console→Playstop/설정false. eval형식: unity command script eval --project-path . --timeout 120 -- --file Docs/WorkLogs/Evidence/2026-12-02/SpreadFeedback/VerifyBurstCoats.cs --timeout 110. 파일header가formation진입/실제frame진행을확인한다. 이전VerifySpread/VerifyAreaContacts는기각된이동형검사이므로최종재현에는쓰지않는다. 사용자Play를중단하지않는다.

기능은검사범위달성,사용자최종체감·자연플레이전략행동/재미·모든해상도/Player·장기밸런스/반복성능검증은미검증. 사용자가원하는동작·합산기준과기각결정을제공했고AI가모델/연출/검사·실패수정/증거보존을수행했다. 상세의도표·기여·교훈은작업기록의마지막절.
