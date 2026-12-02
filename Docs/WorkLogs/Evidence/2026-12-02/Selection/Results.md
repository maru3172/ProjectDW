# 선택 원 검증 근거

- 코드/대상:58552c6 이후 BattleStage.cs, Unity6000.6.10f1/URP17.6/uGUI2.6,Windows Editor/Forest784×464. 본인Play fixture로4아군·일반2/3적·보스를 준비. 전체 자연 플레이/다른맵/Player 미실행.
- [Compile.json](Compile.json):오류0/경고0. [LiveChecks.txt](LiveChecks.txt):35항목 통과(재시도 정리 추가2 포함). [VerifySelection.cs](VerifySelection.cs):선택 대상 전환·공격자/방어자·사망/라운드/승리 숨김·보스 생성·Overlay계층·선택 원 폭/앞쪽경계. HUD체력/보호막/스택표시 화면 직접 확인.
- 최초fixture는캡처용pause를해제하지않고Proceed를호출해3적라운드검사 실패했다. [실패](PausedFixtureFailure.txt)보존. 제품 코드를 바꾸지 않고Proceed전에unpause를복구한 뒤같은검사통과.
- [변경 전](Before.png)은이전턴검증동일해상도화면. [일반2적](Minions.png), [보호막14/파랑60%](ShieldAndPaint.png), [적공격자·방어자](EnemyAndDefender.png), [3적](ThreeEnemies.png), [보스](Boss.png).체력/상태/스택은Overlay로선택mesh보다앞에표시됨. 현재화면에서겹쳐가려지는글자는관찰하지못했다. 가운데빈발밑원이며HUDraycast를추가하지않음.
- [ConsoleStatus.txt](ConsoleStatus.txt)와 [최종Editor](FinalEditorStatus.json)은검증종료시점조회.이전누적에러와구분한다.

명령은턴검증의동일CLI설정/시작/종료흐름을사용하고eval파일만아래로변경했다.
~~~powershell
unity command script eval --project-path . --timeout 55 -- --file Docs/WorkLogs/Evidence/2026-12-02/Selection/VerifySelection.cs --timeout 45
~~~

## 투영 기하 확인 및 한계

기존radius/position을현재카메라에서재구성한기준과새실제mesh투영폭/앞쪽Y를비교했다.아래수치는동일환경geometry연산관찰이며전후렌더가독성실험이아니다.각객체1회,실제6객체의원본은LiveChecks.txt.화면Y는아래0이므로높을수록체력쪽으로덜내려온다.폭기준은기존보다15%이상넓되앞쪽Y가0.5px이상내려가지않는것으로설정했다.

| 지표 | 변경 전(재구성) | 변경 후(mesh투영) | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---:|---:|---:|---|---|
| 아군0선택외곽폭(px) |70.0996|84.2106|+14.1110|가독성개선율산출안함|객체1×1회|
| 일반적0외곽폭(px) |79.2034|95.1352|+15.9318|가독성개선율산출안함|객체1×1회|
| 아군0앞쪽Y(px) |173.6451|174.6675|+1.0224|기준미실측|객체1×1회|
| 일반적0앞쪽Y(px) |178.9210|180.0109|+1.0899|기준미실측|객체1×1회|

나머지아군3/적1도폭/앞쪽경계조건통과.기하표본이며인지/처리시간의반복통계가아니므로평균편차·성과율을만들지않는다.기존렌더실측기준·사람가독성반복평가가없어 **정량 검증 미완료**.선굵기/외곽크기증가의비용은선택원당추가Mesh1/Renderer1(원래1→2)이며런타임GPU성능은미측정.깜빡임/큰패널/입력영역을추가하지않았다.

[작업기록](../../../2026-12-02_선택-원-가시성과-UI-간섭.md), [증거해시](Inventory.md).

보스 선택 원의 root재사용 정리를 코드리뷰에서 보완한 후 재컴파일/재시도2검사를 추가해35항목 최종 통과. 앞선33결과는 [BeforeRetryChecks.txt](BeforeRetryChecks.txt)에 보존. 전체 경위는 작업기록 참조.


## 사용자 요청에 따른 최종 아군 색상

이 문서의 Minions/ShieldAndPaint/ThreeEnemies/Boss/35검사는 청록 상태의 크기·대상 추적·가림 검사다. 이후 사용자가 기본 물감색과 별도의 아군 색을 요청해 #FF3BA7 형광 분홍 고정색으로 변경했다. 색만 바뀌었으므로35검사를 재실행하지 않았다. [ColorCompile.json](ColorCompile.json):오류0/경고0, [미리보기 스크립트](PreviewPlayerSelection.cs)/[실행 결과](ColorPreview.txt)에서 실제 선택 소재 FF3BA7을 읽고 [최종 화면](MagentaSelection.png)을 직접 확인했다. [이전 청록](CyanBefore.png) 보존.7기본색과 다른 고정색·어두운 테두리이며 체력/상태 글자는 그대로 보인다. [색상검사 Console](ColorConsoleStatus.txt) errors0/warnings0. 사용자 최종 구분 가능성·색각/다른 해상도는 미검증.

첫색상캡처는라벨위치가어긋나 [PreviewBeforeLayoutSettled.png](PreviewBeforeLayoutSettled.png)에보존했다. 원인미확정.레이아웃대기/강제갱신후재촬영한MagentaSelection.png는전투효과진행중장면으로이전정지사진과동일조건의전후가독성비교가아니다.최종Editorstopped를후속조회로확인했다.
