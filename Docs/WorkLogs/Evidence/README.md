# 증거·적용 버전·보존 한계

작성: 2026-11-27 KST. [목록·SHA-256](Inventory.md), [Git 스냅샷](GitHistory.md), [명령 결과 전사·로그 관찰](Observations.md).

## 보존 정책

.tmp 원본의 PNG 17개와 verify*.cs 11개, 총 28개·3,180,706바이트를 Retrospective에 복사했다.
복사할 때 원본/복사 SHA-256 일치를 확인했다.
원본 수정 시각은 실제 실행 시각·성공·특정 커밋 귀속 증거가 아니다.
복사본은 당시 파일 그대로 보존하며 최신 규칙에 맞춰 덮어쓰지 않는다.
민감정보가 섞일 수 있는 Editor 로그 전체·계정 설정·빌드 덤프는 복사하지 않았다. 핵심 예외만 경로를 정리해 전사했다.

## 적용 범위

| 자료 | 확인 가능한 역할·시기 | 해석 제한 |
|---|---|---|
| setup·attack·brush·enemy·formation·battle·parry PNG | 11/23 수정 시각의 초기 외형 자료 | 당시 승인·통과·커밋 동일성은 파일만으로 미확인 |
| formation-four·formation-seven-colors·seven-color-roster-final | 11/24 편성 확장 자료 | 이번 소급 작업에서 전부 시각 재판정하지 않음 |
| reaction-low·reaction-high·paint-stacks-and-effects·residue-paint | 11/24 농도·혼합·잔색 자료 | 저농도 반응은 이후 100% 규칙과 다름 |
| team-healing-vfx·charge-delivery-vfx | 11/24 지원 외형 자료 | 수신자·수치·완료 여부는 별도 검사 필요 |
| verify-all-effect-geometry.cs | 11/24 21혼합 저/고·7단색 형상 검사 의도 | 최신 null/100% 규칙과 비호환. 해당 버전에서만 검토 |
| verify-persistent-effects·verify-team-heal·verify-charge-trail·verify-residue-and-trails | 11/24 지원/형상/잔색 검사 의도 | 실행 성공 원본 없음, 당시 상태 주입 가정 확인 필요 |
| verify-paint-live·verify-chain-finish·verify-target·verify-target-hit | 11/25 초기 레이어·연쇄·표적 검사 의도 | 준비 phase/체력·타이밍 가정, 최신 사망 중단과 차이 있음 |
| VerifyPresentation.cs | 이 대화의 화살표·복귀·붓·pause 검사 | 293/148샘플 결과는 대화 전사. 반복 전체 플레이 검사 아님 |
| VerifyLethalPresentation.cs | 치명 효과 유지·후속 취소·사라짐 검사 | 96샘플 결과는 대화 전사. 런타임 상태를 수정함 |

.cs는 Unity Editor Pipeline script eval에 전달하는 코드이며 일반 MonoBehaviour나 플레이어 코드가 아니다.
실행 전에 [구조·재현 절차](../Architecture.md)와 내부 클래스/필드·phase 조건을 확인한다.
자료의 존재만으로 PASS를 새로 작성하지 않는다.

## 보존하지 못한 원본

11/25 대화에서 저장·열람했던 Temp/UIReview/target-arrow.png·target-arrow-final.png·chain-effects.png·lethal-final-effect.png는 11/27 없다.
해당 이미지의 바이트/해시를 복원하거나 오래된 PNG로 대체하지 않았다.
초기 Temp/restore 백업과 마지막 dotnet 빌드 전체 stdout도 별도 원본으로 확보하지 못했다.
후자는 대화상 0오류·12경고 결과와 .tmp 산출물만 남았으며 최신 Player 빌드로 해석하지 않는다.
원래 첫 3단계의 사용자 대화·개별 시도·완전한 테스트 출력은 없다.

## 새 증거 추가

새 작업 날짜·커밋·실행 조건·원본 출처와 민감정보 검토 여부를 적는다.
원본 전사인지 실측 파일인지 구분하고 파일 해시·크기·명령을 연결한다.
같은 파일 이름의 기존 증거를 덮어쓰지 않는다.

## Git의 원본 바이트 보존

[증거 속성](.gitattributes)은 Retrospective의 C# 원본에 -text를 적용한다.
초기 스테이징에서 11개 중 5개의 원본/인덱스 blob이 달랐고 적용 후 0개로 확인했다.
따라서 운영체제별 Git 줄바꿈 변환이 보존 스크립트의 SHA-256을 바꾸지 않도록 했다.
PNG는 저장소 기존 Git LFS 규칙을 사용하며 본문 커밋 푸시에서 17개 업로드 완료를 확인했다.
LFS 자료를 받지 않고 pointer만 있는 checkout은 이미지 해시 검사를 통과하지 않는다.
