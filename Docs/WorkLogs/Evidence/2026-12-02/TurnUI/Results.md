# 12/02 턴 UI 검증

- 기준:58552c6 이후 현재 CombatModel/BattleHud/CombatModelTests/SketchbookBinding. Unity6000.6.10f1,URP17.6,uGUI2.6,Windows Editor/Forest,784×464. 실제 Play fixture이며 자연 전투 완주/Player 검증 아님.
- [Compile.json](Compile.json):오류0/경고0. [ModelChecks.txt](ModelChecks.txt):2736 assertions(신규69 포함), [초기 잘못된 보스 기대값 실패](ModelFailure.txt). 보스 첫 패턴은 EnemyIntents[0]이므로 검사 기대값 수정 후 통과했다.
- [LiveChecks.txt](LiveChecks.txt):최종50항목, [VerifyTurnHud.cs](VerifyTurnHud.cs). 정렬 이전40결과/스크립트는 [BeforeAlignmentChecks.txt](BeforeAlignmentChecks.txt)/[VerifyBeforeAlignment.cs](VerifyBeforeAlignment.cs).50은 기능/조건 수이지 성공률/품질 개선율이 아니다.
- Time.frameCount2176→2198 확인 후 첫 Play를 진행했다(120ms 요청대기 단일관찰,처리시간 측정 아님). 최종정렬Play는0.55초hold/1.75초departure에 도달하는 UI age 변화로 실제 진행 확인했다.
- [중앙](turn-sketchbook-center.png), [넘김](turn-sketchbook-departure.png), [왼쪽 잔류](turn-sketchbook-corner.png). 정렬 전 화면은 before-alignment-*.png. 네 글자와 종이/책·제본·줄 중심0.1px미만 기준 통과/이미지 직접 확인.
- [ConsoleStatus.txt](ConsoleStatus.txt):live console errors0/warnings0. 이전 누적error544는검사 전부터 있던 이력, cursor580→585는log5 증가. [종료 전환 중](StopTransitionStatus.json)은stop 직후 아직playing, 후속 [FinalEditorStatus.json](FinalEditorStatus.json)은stopped. auto_tick/runInBackground=false 복구.

~~~powershell
unity recompile --project-path . --timeout 60 --format json
unity command script eval --project-path . --code 'return ProjectDW.Editor.CombatModelTests.RunAll();'
unity command editor set_auto_tick --project-path . --enabled true
unity command editor.playmode set_run_in_background --project-path . --enabled true
unity command editor.playmode start --project-path .
unity status --until-ready --project-path . --format json
unity command script eval --project-path . --timeout 55 -- --file Docs/WorkLogs/Evidence/2026-12-02/TurnUI/VerifyTurnHud.cs --timeout 45
unity command console status --project-path .
unity command editor.playmode stop --project-path .
unity command editor.playmode set_run_in_background --project-path . --enabled false
unity command editor set_auto_tick --project-path . --enabled false
unity command editor status --project-path . --format json
~~~

기능 구현은 검사 조건에서 달성. 실제 행동 유도·사용자 속도/자연스러움 평가는 미검증.1.18→2.1초는설정값으로 동일조건 반복 측정한 성과가 아니며 **정량 검증 미완료**. [작업 기록](../../../2026-12-01_턴-시작-알림과-현재-턴-UI.md), [해시 목록](Inventory.md).
