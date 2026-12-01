# 2026-12-01 커밋 전 검사

기준:5b14331 이후 전체 작업 폴더. Windows x64/Unity6000.6.10f1, 현재 프로젝트 설정 포함. 12/01에 새 Editor를 열어 실제 재실행했다. 기존11/30 Play Mode 결과와 구분한다.

- [Compile](Compile.json):up_to_date, errors0/warnings0.
- [자동 검사](PreCommitChecks.txt):전투2667+전달1818+보간195+독립 스킬587=5,267 assertions 통과. 개수는 성능/커버리지 백분율이 아니다.
- [Console](ConsoleStatus.txt):새 세션 cursor6, compilationFailed=false/errors0/warnings0.
- Editor는 Play를 시작하지 않았으며 stopped/runInBackground=false를 확인했다.
- [문서 검사](DocumentValidation.json):링크/필수 기록 주제/기존 보존28파일 검사. 당시 출력의 검사 시각/개수를 따른다.
-11/30 현재 증거56개 크기/SHA256 일치. 변경 대상 텍스트65파일에서 알려진 토큰/개인키 패턴 검출0(휴리스틱이며 완전한 비밀정보 감사는 아님).
- git diff --check 통과. LF/CRLF 안내와 실제 whitespace 오류를 구분한다.
- Git 변환으로 증거 해시가 달라지지 않게11/30·12/01 증거 폴더에 `* -text`를 적용한다. 소스 일반 개행 규칙을 바꾸지 않는다.

~~~powershell
unity recompile --project-path . --timeout 60 --format json
unity command script eval 'return ProjectDW.Editor.CombatModelTests.RunAll()+"\n"+ProjectDW.Editor.CombatImpactPlaybackTests.RunAll()+"\n"+ProjectDW.Editor.HealthDamageTrailTests.RunAll()+"\n"+ProjectDW.Editor.PlayerTurnSkillTests.RunAll();' --project-path .
unity command console status --project-path .
& Docs/WorkLogs/Validate-WorkLogs.ps1
git diff --check
~~~

라이브 플레이/Player 패키지·성능·사용자 인지/재미는 이번 게시 작업에서 새로 실행하지 않았다. 기존 기록의 미완료를 유지하며 **정량 검증 미완료**다. [게시 기록](../../2026-12-01_개발사항-통합-커밋과-푸시.md).
