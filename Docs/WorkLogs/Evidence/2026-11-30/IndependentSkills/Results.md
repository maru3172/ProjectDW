# 독립 스킬·50 비용 검증 결과

2026-11-30 KST. 기준:5b14331 이후 작업 폴더(직전 연출/연쇄 변경 포함), 커밋 전. Unity6000.6.10f1/URP17.6.0/uGUI2.6.0/Pipeline1.0.1, Windows x64 Editor. Game View784×464.

## 실제 실행

| 검사 | 실제 결과 | 근거 |
|---|---|---|
| PlayerTurnSkillTests.RunAll |587 assertions,18캐릭터의 행동 전/후·비용/회수·반복·부족/사망/적 턴·마지막 행동/종료/처치 |[출력](ModelChecks.txt), Assets/ProjectDW/Editor/PlayerTurnSkillTests.cs |
| CombatModelTests.RunAll |2667 assertions,15원정/편성 조합 포함 |[출력](RuleRegression.txt) |
| CombatImpactPlaybackTests.RunAll |1818 assertions/68시나리오, 비용만 먼저 지불·지원/회수는 수신 순간 |[출력](ImpactRegression.txt) |
| VerifyIndependentSkills |UI·Controller5조건 모두 통과 |[스크립트](VerifyIndependentSkills.cs), [출력](LiveChecks.txt) |
| VerifyChainGaugeTiming |7조건, 첫 예고1회/후속 재충전 없음·최종 이월/0숨김·반복색 순서 |[출력](ChainRegression.txt), 상위 폴더의 스크립트 |
| VerifyIncomingAndCounter |실제 피격1·반격1 |[출력](IncomingRegression.txt), 상위 폴더의 스크립트 |
| Console/종료 |cursor54, errors0/warnings0/compilationFailed=false. Play 종료·auto_tick/runInBackground=false |[출력](ConsoleStatus.txt) |

이번 자동 검사 총5,072 assertions. 동적 개수는 독립 시나리오 수나 커버리지/성능 개선율이 아니다. 기존 보간195는 앞 작업의 결과이며 이번 재실행에 합산하지 않는다.

UI5조건:100→50→0에도 일반 행동4 유지 후 일반공격으로3; 행동 완료 캐릭터도2회 스킬 사용·공격/대기 불가·예산3 유지; 행동0에서 스킬/턴종료 선택·종료시50 보존; 마지막50 사용 후0이면 Enemy;49/사망 거부.
회수 없는 루비의100→50→0과 모네의 비용50+회수25(100→75)는 구분한다. 후자는 기존 캐릭터 효과 유지이며 비용을 덜 차감한 것이 아니다.

## 화면

- [행동 완료지만 스킬 선택 가능](acted-skill-ready.png)
- [한 번 쓴 뒤50 남음](remaining-fifty.png)
- [일반 행동0에서 스킬 또는 턴 종료](last-action-skill-or-end.png)

AI가 직접 열어 상태·비용/버튼·막대 잔여를 확인했다. 실제 사용자 전략/인지/재미 검증은 아니다. fixture 전환 때 이전 일시 피드백을 지워 최신 상태만 캡처했다.

## 실패·재현·한계

- 기존 Monet 테스트는 전체 소모 후 회수25를 기대해 실패. 새 규칙100-50+25=75로 수정했다. 지원/회수 기능은 유지한다.
- 저장 직후 실행이 이전 assertion을 반환했다. unity recompile --project-path . --timeout 60 으로 up_to_date/errors0을 확인한 뒤 규칙 검사 통과.
- 첫 UI 검사는 레이아웃 확정 전 비용 라벨 overflow 판정 실패. Canvas.ForceUpdateCanvases 이후 실제 rect280.68×62.33/선호192.34×20.01/overflow=false를 확인하고 사전 조건을 수정했다. 게임 폰트 크기를 임의 변경하지 않았다.
- 라이브 재실행도5조건 통과했다. 상태를 직접 준비하고 입력을 일시 중지하는 fixture이므로 본인 Play 세션에서만 실행한다.

~~~powershell
unity recompile --project-path . --timeout 60
unity command script eval 'return ProjectDW.Editor.PlayerTurnSkillTests.RunAll();' --project-path .
unity command script eval 'return ProjectDW.Editor.CombatModelTests.RunAll();' --project-path .
unity command script eval 'return ProjectDW.Editor.CombatImpactPlaybackTests.RunAll();' --project-path .
unity command editor set_auto_tick --project-path .
unity command editor.playmode set_run_in_background --project-path .
unity command editor.playmode start --project-path .
unity status --until-ready --project-path .
unity command script eval --file Docs/WorkLogs/Evidence/2026-11-30/IndependentSkills/VerifyIndependentSkills.cs --timeout 60 --project-path .
unity command editor.playmode stop --project-path .
unity command editor.playmode set_run_in_background --enabled false --project-path .
unity command editor set_auto_tick --enabled false --project-path .
~~~

Player 패키지/전체 자연 플레이·다양한 해상도·사용자 인지/재미·전후 성능은 미검증. **정량 검증 미완료**. [상세 기록·의도 대비 평가](../../../2026-11-30_플레이어-턴-자유-스킬.md), [해시 목록](Inventory.md).
