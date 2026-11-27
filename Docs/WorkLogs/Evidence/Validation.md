# 기록 문서 검사

검사 대상: 문서·링크·증거 무결성·필수 항목·최종 사용자 규칙.
게임 테스트, Windows Player, 링크가 가리키는 원격 웹 페이지 가용성은 이번 검사 대상이 아니다.

- 도구: [Validate-WorkLogs.ps1](../Validate-WorkLogs.ps1).
- 증거 기준: [Inventory](Inventory.md)의 28개 경로·바이트·SHA-256.
- 사실/실행 근거 구분: [Observations](Observations.md).
- 기록/범위: [이번 작업](../2026-11-27_개발-기록-규칙과-과거기록-복원.md).

## 재현

프로젝트 루트에서 실행한다. 파일/링크를 읽는 검사이며 게임 상태나 소스는 수정하지 않는다.

~~~powershell
& ./Docs/WorkLogs/Validate-WorkLogs.ps1
git diff --check -- AGENTS.md Docs/WorkLogs
~~~

로컬 링크는 대상 존재를 검사한다. 제목 anchor·원격 URL·모든 내용의 사실성까지 자동 증명하는 것은 아니다.
민감정보 검사는 Markdown의 흔한 자격증명 패턴만 보는 휴리스틱이며 완전한 감사가 아니다.
2026-11-27 최초 검사: Markdown 14개, 단계/현재 기록6개, 로컬 링크82개, 증거28개·3,180,706바이트, 실패0.
그 뒤 이 결과 문서를 추가하여 다시 검사한 최종 수치는 아래에 저장한다.

## 최종 실행 결과

~~~json
{
  "checkedAtKst": "2026-11-27 10:23:35 +09:00",
  "markdownFiles": 15,
  "stageAndCurrentLogs": 6,
  "localLinkTargets": 87,
  "brokenLinksOrOtherFailures": 0,
  "evidenceFiles": 28,
  "evidenceBytes": 3180706,
  "credentialPatternScan": "Markdown only; heuristic, not a complete secret audit",
  "failures": []
}
~~~

## 범위와 한계

- 저장소의 5개 개발 커밋과 이번 기록 작업6건을 문서로 구분했다.
- 실제로 확인 가능한 최근 명령 출력·코드·커밋 보고·미실행을 구별했다.
- 초기 단계 사용자 의도·시행착오·실측 전후 성과가 소실된 부분은 미확인으로 남겼다.
- 기존 로그의 예외를 이번 작업에서 해결하거나 게임 실행으로 재현하지 않았다.
- 사용자 행동 유도·재미·사용성·인계 시간 개선율은 측정하지 않았다.
- 문서·무결성 검사는 달성, 실제 후속 사용성/재미·효과는 미검증이다.
