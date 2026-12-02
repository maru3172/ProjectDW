# 턴 UI 검증 결과

2026-12-01 23:21 KST, 기준58552c6 이후 현재 작업 폴더. Windows x64/Unity6000.6.10f1/URP17.6.0/uGUI2.6.0/Pipeline1.0.1. Game View775×453(캡처 실측). 커밋 전.

- [컴파일](Compile.json):completed, errors0/warnings0/compilationFailed=false.
- [실제 Play 검사](LiveChecks.txt):33항목 통과, [재현 스크립트](VerifyTurnHud.cs).
- [Console](ConsoleStatus.txt):새 세션 cursor16, errors0/warnings0/compilationFailed=false.
- 직접 확인한 화면:[중앙1턴](turn-one-center.png), [사라진 뒤 왼쪽 유지](turn-one-corner.png), [상승·접힘·페이드 도중](turn-page-departure.png).

## 실제 확인한 범위

1. 처음1라운드1턴·중앙 등장/페이드·왼쪽 지속·클리핑 없음·입력 비차단.
2. pause에서 age/alpha와 페이지 위치/각도 동결.
3. 캐릭터/표적 선택·소리 토글·일반 행동·행동 완료 캐릭터의 추가 스킬에서 재등장 없음.
4. 적 단계에서 같은 턴 번호와 적 차례, 실제 CompleteResolution 후 다음 플레이어2턴 알림.
5. Controller.Proceed 타이밍 시작 시 중앙 숨김, 실제 Resolve/복귀 후 같은 턴에서 다시 나오지 않음.
6. 실제 라운드 완료/전환 후2라운드1턴, 재시도에서 같은1턴 숫자라도 새 알림.
7.123턴·Setup 정리·상단 선택 헤더 숨김.
8. 퇴장 중 alpha0.1~0.9, 위로10참조px 이상 이동·15° 이상 회전·상단 pivot을 관찰.

## 실패와 재검증

첫 실행은 고정230ms 뒤의 중앙 alpha>.9 검사에서 실패. 직후 age1.2/alpha0/inactive였고 실패 순간 delta는 미측정이다. 긴 프레임/초기 준비 지연 가능성이 있어 표시 delta를0.05초로 제한하고, 실제 표시/소멸을5초 한도 내 관찰하도록 바꿨다. 이후30항목 통과. 사용자 페이지 퇴장 요청 반영 후 최종33항목 통과했다.
표시 설정은 전체2초/퇴장1.2초, 상승58참조px, 상단 축 X최대-68°/Y-12°/Z-3°다. 설정값이며 전후 성능 실측치가 아니다.20FPS보다 느리면 표시 체류 시간이 늘 수 있다. 입력을 시작하면 알림은 즉시 숨겨 실제 전투를 기다리게 하지 않는다.

~~~powershell
unity recompile --project-path . --timeout 60 --format json
unity command editor set_auto_tick --project-path .
unity command editor.playmode set_run_in_background --project-path .
unity command editor.playmode start --project-path .
unity status --until-ready --project-path .
unity command script eval --file Docs/WorkLogs/Evidence/2026-12-01/TurnUI/VerifyTurnHud.cs --timeout 45 --project-path .
unity command editor.playmode stop --project-path .
unity command editor.playmode set_run_in_background --enabled false --project-path .
unity command editor set_auto_tick --enabled false --project-path .
~~~

fixture는 모델 상태/HP를 직접 준비하고 실제 턴 완료/라운드/재시도/일부 Controller 경로를 호출한다. 자연스럽게 전체 원정을 플레이한 증거가 아니다. 검증 Play 종료·auto_tick/runInBackground=false 복구를 확인했다. 이전5267 모델 검사는 이번 UI 수정에서 다시 실행하지 않았다.
실제 사용자 인지·자연스러움/재미·모든 해상도·Player 패키지·전후 성능은 미검증, **정량 검증 미완료**다. [작업 기록](../../../2026-12-01_턴-시작-알림과-현재-턴-UI.md), [증거 목록](Inventory.md).

## 후속 스케치북 구현·검증 대기

위33항목은 기존 느린 대각선 카드의 결과다. 사용자가 그 움직임과 형태를 수정 요청하여, 최신 코드는 스케치북 표지/뒷장·밝은 종이·여백/줄·정적 스프링 제본과 앞장만의 빠른 수평 넘김으로 바뀌었다. 왼쪽도 작은 스케치북이다.0.16초 펼침/0.8초까지 읽는 구간/0.38초 넘김(총1.18초 설정), Y/Z기울기/떠오르는 이동은 제거됐다. 새 SketchbookBinding.cs/.meta가 추가됐다.
[별도 C# 빌드](SketchbookStaticBuild.txt):오류0/경고12, 임시.csproj에 새 파일을 포함해 --no-restore 실행. Unity 실제 화면 통과가 아니다. 기존 화면은 [대각선 퇴장](slow-diagonal-page.png), [어두운 중앙](plain-turn-center.png), [어두운 왼쪽](plain-turn-corner.png), [이전 스크립트](VerifySlowTurnHud.cs), [33결과](SlowPageChecks.txt)에 보존했다.
현재 사용자의 Play 중이어서 도구로 중지·시작·진행 상태/시간 설정을 변경하지 않았다. 소스 자동 재컴파일 후 모델이Choose→Setup, codeLoadCount3→4로 바뀐 것을 관찰했으며 새 상수/타입은 로드됐지만 정상 재생 초기화는 아직 안 됐다. 실제 게임 진행 보존 여부는 확인할 수 없다.
새 스케치북 [검증 스크립트](VerifyTurnHud.cs)는 준비했으나 미실행이다. Play 재시작 승인 요청에 답변 대기 중이며, 승인 시 컴파일→검증 Play→화면 확인→override 복구로 재개한다. 이 시점의 실제 스케치북 모양/애니메이션·사용자 감각은 **미검증**이며 **정량 검증 미완료**다.
