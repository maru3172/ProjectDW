# 아픈 피격·비율 유지·Perfect!·패시브 검증

구현79e0a66cd410dbcdd51c725a45d0c9a8ee4fafd4·origin/main 반영 확인. 기준6db337f0c82dfde1f44832de647cadc4d9fb4f12 이후 변경. 2026-12-02 Asia/Seoul. Windows Unity6000.6.10f1/URP17.6.0/uGUI2.6.0/Pipeline1.0.1, CLI1.1.0. 실제 게임 화면784×464. [과정·의도·기여](../../../2026-12-02_전투-임팩트와-지역별-공략.md), [증거 해시](Inventory.md), [소스 스냅샷](SourceState.csv).

## 최신 결과

| 검사 | 결과 | 실제 범위·근거 |
|---|---|---|
| 피격/표정/Perfect/패시브/충전 유지 |65조건 통과 |[결과](FinalPreserveChargeChecks.txt),[fixture](VerifyFinalFeedback.cs). Good/Perfect 접촉에서 눈/입, 원래 자세 복원, 살아 있는500HP 표적의3연쇄 각각 Age 재시작/강한 피격/과잉 문구 없음, 중첩 피격 원본 자세 보존, 보스·화가 피격, 막기/패링 표정 분리, Canopy의 실제 접촉 보호막4명×1/금색표식/이동추적·만료/비발동없음. 일반 Good충전10 유지·새 충전 이펙트/문구 없음. |
| 실제Controller 회귀 |92동적조건 통과 |[결과](FinalPlaybackChecks.txt),[fixture](VerifyFinalPlayback.cs). 일반/치명 첫효과/보스처치, 100%선행·죽음후연쇄취소, 적가시반격·막기/패링/플레이어반격·하늘색보호막흡수/파괴·화상죽음·3지역 HUD. polling 반복검사 수는 실행속도에 따라 달라진다. |
| C#/shader |C#오류0/경고0 |[Compile-PreserveCharge](Compile-PreserveCharge.json). shader/atlas/패키지는 이번 후속에서 수정하지 않았고 이 버전의 shader 검사는 앞선 wet84에 속한다. |
| Console/정리 |현재Editor 오류0/경고0, 컴파일실패false |[Console](Console-Final.txt),[Editor](Editor-Final.json). 누적버퍼346은 앞선 컴파일오류/반복Play거절의 이력으로 현재 오류와 구분. 본인Play종료/auto_tick·runInBackground=false/Editor stopped. |

모델/피해/충전 수식 파일은 이번 후속에서 수정하지 않았다. 앞선 모델5639결과는 이전 버전의 모델 회귀 이력이며 이번에 다시 실행한 수로 보고하지 않는다. 자동 입력·reflection으로 준비한 Editor 시나리오이며 사용자 자연 플레이·전체 원정/Windows Player 검증은 아니다.

## 시행착오·변경된 결정

1. 첫 pain은 .075~.115초 움츠림 후 .27초 회복, 눈/입을 추가하고46조건을 통과했다. 사용자가 짜부된 생김새를 지적했다. [초기 화면](Pain-Perfect.png)과 [첫 결과](PainChecks.txt)는 실패한 시각 선택의 이력이다. 기능 통과를 체감 달성으로 보지 않는다.
2. 몸 squash를 모든 피격 프로필에서 제거하고 원본 scale 그대로 위치·제한 회전·떨림·표정으로 반응한다. 보스/일반 적 방어·돌진준비·치명대기 squash도 없앴다. 죽음은 균등축소+기울기. [비율 보존47](AspectPreserved/PainChecks.txt)/[이전 재생157](AspectPreserved/PlaybackChecks.txt)은 패시브 시각 변경 전 결과다.
3. 패시브명 설명행은 제거하고 .62초 금색 젖은 물감 인장+공통 '패시브' 한 단어, 발동 캐릭터를 따라가도록 바꿨다. 실제 ApplyTarget 성공 callback에서만 발생한다. 일반 누적 패시브의 보호막/회복도 ApplyAlly 성공 후 기존 지원 VFX를 재사용한다. 금색은 청록 준비오라/하늘색 보호막과 구분한다.
4. [Canopy fixture 실패](CanopyFixtureFailure.txt): Setup에서만 허용되는 SetParty를 Choose에서 호출해 거부됐는데 반환을 확인하지 않아 루비/Ember가 유지됐다. 코드·런타임 화가를 조사한 뒤 Setup 전환/반환값 assertion을 추가, [63조건 재통과](FinalChecks.txt). 제품 패시브 결함으로 분류하지 않는다.
5. 적 힘 흡수식 충전 연출 요청은 곧바로 현상유지로 철회됐다. 충전량·게이지·기존 연출을 변경하지 않는다. 일반접촉 패시브에 추가하려던 충전 particle/문구도 제외해 최종65에서 확인했다. 실제 보호막/회복과 공통 패시브 표식만 보완한다.

## 화면·정량 한계

최신 fixture는 AspectPreserved/의 Pain-Good/Perfect/Chain-1..3/Ally/Boss/Silhouette/Passive-CanopyContact.png에 저장한다. 이 폴더의 동일 이름 화면은 최신65 실행으로 갱신됐고, 하위47 출력은 당시 판정 이력이다. 최종 화면을 직접 열어 압축 없는 실루엣·Perfect 표기·짧은 패시브와 원래 지원 표시를 확인했다. Screenshot은 순간 상태이며 자연 재생의 재미·눈부심을 증명하지 않는다. 일부 fixture는500HP/비공개상태를 써 죽지 않는3연쇄를 확보한다.

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| 강한 중첩 피격의 몸 localScale 변위(norm) |실측기준없음 |원본 대비<0.0001 확인 |산출불가 |산출불가 |후1 |
| 살아있는 표적3효과의 재피격 관측(회) |동일조건실측없음 |3/3 접촉에서 표정·Age 재시작 |산출불가 |산출불가 |후1시나리오 |
| 일반 Canopy Good 충전(점) |수식10·이번전실측없음 |10 확인 |산출불가 |산출불가 |후1 |

검사 임계값/관측 횟수이지 미측정 원값을 꾸민 성과가 아니다. 전후 동등조건 반복 A/B·CPU/GPU/메모리/GC/프레임·사용자 인지/재미는 **정량 검증 미완료**. 더 많은 효과/메시를 새 풀로 만들지 않고 기존20 mesh의12이벤트를 재사용한다. 눈/입 mesh와화가별짧은라벨4개가 추가되며 실제 비용은 미측정. face cache는 target 교체 때만 만들고 반복피격은 같은 원본 pose를 사용한다.

## 재현

Editor stopped를 확인하고 본인Play만 제어한다. 기존 스킬 문서의 CLI/Play frame 진행 확인을 따른다.

~~~powershell
unity recompile --project-path . --format json
unity command editor set_auto_tick --project-path . --enabled true
unity command editor.playmode set_run_in_background --project-path . --enabled true
unity command editor.playmode start --project-path .
unity command script eval --project-path . --timeout 110 -- --file Docs/WorkLogs/Evidence/2026-12-02/PainFeedback/VerifyFinalFeedback.cs --timeout 100
unity command script eval --project-path . --timeout 150 -- --file Docs/WorkLogs/Evidence/2026-12-02/PainFeedback/VerifyFinalPlayback.cs --timeout 135
unity command console status --project-path .
unity command editor.playmode stop --project-path .
unity command editor.playmode set_run_in_background --project-path . --enabled false
unity command editor set_auto_tick --project-path . --enabled false
~~~

구현/관측 범위는 달성, 실제 사람 행동 유도/모든 캐릭터·해상도/재미·인지/Player는 미검증. 사용자 방향 수정과 취소 요청이 최종 구현 기준이며 AI는 구현/자동 재생·이미지 관찰/실패 조사/기록을 담당했다.

게시 증거: [Push-Code](Push-Code.txt), LFS32객체2.9MB/원격 main=79e0a66 일치. 후속 문서 갱신은 기능 코드와 분리한 커밋으로 게시한다.
