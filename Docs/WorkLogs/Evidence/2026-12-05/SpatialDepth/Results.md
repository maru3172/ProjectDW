# 2.5D 공간감·액션감 / 안정된 시점 검증

후속 직접 명중 사망(dd11830 원격 반영): 평타·스킬의 HP0 접촉에서도 같은 사망을 즉시 시작하도록 보완했다. 직접80조건/치명8개 모두 같은 프레임, 생존4조건 보존. 기존 색효과22·명중88·전체재생127/카메라1171프레임 무변동·모델7711 통과. [후속 증거/재현](DirectContact/Inventory.md), 상세 판단·실패는 전체 작업 기록 말미. 아래 b1e4621 시점과 구분한다.

2026-12-05 Asia/Seoul, 기준 `12a3cb0fcdde0f71051f78dc35205ff0f5eac058`. [전체 과정/판단/인계](../../../2026-12-05_2.5D-공간감과-입체-전투-연출.md). Unity6000.6.10f1/URP17.6.0/Cinemachine6.6.0/uGUI2.6.0/Pipeline1.0.1, Windows Editor,880×440. 게임 규칙/팔레트/종이 미술/기존 wet shader를 유지하고 카메라·공간 배치·행동 표현만 변경했다.

## 구현과 흐름

| 관련 파일 | 책임/변경 |
|---|---|
| [BattleStage.Spatial.cs](../../../../../Assets/ProjectDW/Scripts/Presentation/BattleStage.Spatial.cs) | 기존 Cinemachine에 고정 원근 구도, 겹친 종이 지형의 실제 측면4층, 지역별 접지/전경 소품,6슬롯 바닥 물감 풀/XYZ비산/소멸, 지면에 남는 그림자 |
| [BattleStage.cs](../../../../../Assets/ProjectDW/Scripts/Presentation/BattleStage.cs) | 앞뒤 아군2.1/적1.9 배치, 대상z로 파고드는 우회 이동/가까운 접촉, 타격 방향의 XZ밀림·적근접/패링반동·연속 복귀, 피해 callback과 같은 시점의 바닥 반응 |
| [CombatFeedback.cs](../../../../../Assets/ProjectDW/Scripts/Presentation/CombatFeedback.cs) | 방어/패링은 물감 없는 짧은 섬광, 반격 물감은 작게/상대 명중만 |
| [GroundPaint.shader](../../../../../Assets/ProjectDW/Resources/GroundPaint.shader) | 바닥 전용 젖은 채움/atlas능선·경계feather, 기존 shader 보존 |
| [BattleStage.Defeat.cs](../../../../../Assets/ProjectDW/Scripts/Presentation/BattleStage.Defeat.cs) | 치명색폭발/광역묻음과동시에1회사망시작, 완료join·몸복원가드 |
| [CombatController.cs](../../../../../Assets/ProjectDW/Scripts/Combat/CombatController.cs) | 기존CM을 초기화하고 같은 원근 화각 유지. 예전 타이밍 정사영 줌 제거 |

`기존 입력/판정 → 동일한 HP·색 수신 callback → 배우/입체 비산·바닥 물감 → 원래 자리 복귀 → 동일100%/연쇄·지원·처치`. 바닥 반응은 시각 전용이며 추가 피해/색 부여가 없다. 실제 게임은 종이 cutout+XZ 전장이며 사실적 3D 캐릭터로 교체한 것이 아니다. 지형/배치로 입체감을 표현하고 기존 unlit 재질/조명/후처리/체력·스킬 UI 및 지원색은 보존했다.

카메라는 (0,7.6,-16.5)에서(.05,.72,.35)를 보는 고정CM, 세로FOV33.8°. 선택·평타·스킬·방어/패링·연쇄로 위치/각도/화각을 변경하지 않는다. 비율1.7보다 좁은 창은 전체전장폭을 보존하도록 최초/창크기변경 시 세로화각을 조정한다. 전투 중 회전·진동·반복 줌/화면 펄스·전역 시간정지는 추가하지 않았다. 기존 국소 접촉 홀드/배우 피격/물감의 탄성을 사용한다. 개인의 멀미가 없음을 보장하거나 사람 평가로 확인한 것은 아니다.

바닥 물감은 슬롯당 눕힌10얼룩+입체9방울, 총6슬롯/114renderer 재사용. 약/보통/강은5/7/9개만 활성화하고 굵은 방울을 빠르게 뻗어 착지점에 얼룩을 남긴다. 약.24~.39초 비행/착지 팝 뒤1.05초까지 유지,1.9+시각위력×.3초에 소멸한다. 바닥전용 shader는 기존 atlas의 젖은 능선과 불규칙하게 채워진 중심부·셀 경계 feather로 면적/대비를 살린다. 실제 그리기높이.018은 HP링.035 아래, 중심을 발밑보다앞으로 조금 보내 몸/발에 전부 가려지지 않게 한다. RGB는 공격/배합색, 보호막은 기존하늘색/충전은기존청록색이다. 새 이미지/패키지는 없고 기존 전역 shader는 유지했다. 바닥 전용 GroundPaint.shader/공유 재질1개를 추가했다.

## 측정 / 확인된 범위

[변경 전](Before-Measurements.csv), [변경 후](After-Measurements.csv), [동일조건 캡처명령](CaptureBefore.cs)/[이후](CaptureAfter.cs). 원근 지표는 같은1월드단위 높이(y1→2)를 z=-1.5/2에서 투영한 화면 높이의 비율(가까움/멀어짐)이다. 공간 크기 차이가 보이는 방향은 높음이나 커질수록 무조건 좋은 지표는 아니다. 동일Gameview880×440/각지역 같은 입력/한번씩, 카메라 고정. 3지역 모두 같은 기하값이며 독립된 사람 평가/반복 성능 측정이 아니다.

| 지표 | 변경 전 | 변경 후 | 변화량(후-전) | 개선율 | 측정 횟수 |
|---|---|---|---|---|---|
| 동일 높이의 앞/뒤 투영비 |1.000|1.167806|+.167806|기하 비율16.78%증가, 체감 개선율 아님|각지역 전1/후1 |
| 가까운1단위 화면높이(px) |41.961|41.431|-.530|단순 크기 관측|각지역 전1/후1 |
| 먼1단위 화면높이(px) |41.961|35.477|-6.484|단순 크기 관측|각지역 전1/후1 |
| 전투 중 카메라 위치/각도/FOV 변화 |동일조건미측정|CameraTrace/전체전투원본 참조|비교불가|산출하지않음|실제 기록 참조 |

**정량 검증 미완료**: 시간/FPS·CPU/GPU/메모리/할당·사람의 공간감/인지·멀미·재미의 동일조건 반복비교와 편차가 없다. 기하비율을 재미/멀미 개선율로 해석하지 않는다. 원근으로 원거리 배우/선택 stroke는 작아지는 비용이 있다. 실제 선택검사에서는 색/검정·종이키라인과 stroke최소5.5px 기준을 사용했다(기존 정사영 검사의7px 고정기준을 물리 크기 차이에 맞춰 조정, 원문 측정값 보존). 렌더러/측면이 추가된 overdraw/빌드비용은 미측정이다.

## 실행 결과

- [C# 최종 컴파일](Compile-SimultaneousDefeat.json): 오류0/경고0. [최종6종/렌더검사](FinalChecks-Simultaneous.txt):2960/2141/191/587/1637/195 합7711 assertions. 전투 규칙 변경 없음.
- [실제 공간/카메라/바닥](SpatialChecks-Complete.txt):40조건. [fixture](VerifySpatialMotion.cs), [고정카메라원본](CameraTrace.csv). 깊이 접근·접촉거리<1.8/그림자접지·피해9/색30동시·원위치복귀·XYZ물감·보이는동안fade/소멸·30회발동후고정6슬롯·HP불변. [접근](Action-DepthApproach.png),[접촉](Action-SpatialContact.png),[옅어짐](Ground-Fading.png),[소멸](Ground-Cleared.png).
- [HP/선택/행동식별](ReadabilityChecks.txt):163조건/3지역·보스의36링. [원본](SelectionMeasurements.csv),[fixture](VerifyReadability.cs). glyph/선택 box 분리, 스킬만사용/기본공격완료/오라·음영/다음턴복구. 이후 fix pass는 이동 중 우회/바닥스탬프만 바꿔 idle 배치/UI는 유지했다.
- [명중 수신](ContactChecks-Final.txt):88조건. [fixture](VerifyContacts.cs). 평타/스킬 Good·Perfect 기본피해 분리/동시색채움·100%선행·스킬명/숫자·잔량·치명취소·광역/지원1회.
- [실제 방어/반격/전투](PlaybackChecks-Simultaneous.txt):112조건,카메라724관측. 방어/패링의UV0가비어있지않고모든z=0(물감atlas아닌섬광),방어바닥분출없음,반격은상대HP감소시작은Counter물감/낮은위력만있음. [프레임원본](CameraPlaybackTrace.csv). 조건부반복검사수는실행프레임수에따라달라지며성능지표가아니다.
- [동시 광역](BurstCoatChecks.txt):49조건,이동묻힘없음/원폭발동시Coat/2차100%/잔량/갑옷/풀유지. 이후방어표현만변경했고광역모델은변경하지않았다. [최종렌더](FinalRenderState.txt) 및 [shader](ShaderChecks-GroundFill.txt):새/기존shader오류0,기본Default-Material없음,보호막9CDAF4/스킬35D6C7. [Console-Final](Console-Final.json)의오류0/경고0,컴파일실패false. [카메라통계](CameraStability.json)는724관측/724서로다른Unity프레임에서위치0·각도0·FOV33.8고정. [Editor](Editor-Final.json)는자체Play stopped/runInBackgroundfalse,auto_tickfalse복원.

재현: stopped확인→recompile성공→auto_tick/runInBackgroundtrue→Play→`unity status --until-ready --project-path .`→CaptureAfter(formation진입)→SpatialMotion→Readability→Contacts→Playback→BurstCoats→Console/ShaderUtil→자신의Playstop/임시설정복원. eval: `unity command script eval --project-path . --timeout 120 -- --file Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/VerifyPlayback.cs --timeout 110`. fixture는 실제Controller/Coroutine을 사용하며 타이밍 입력시각만 고정한다. 사용자 소유Play를 중단하지 않는다. Windows Player 빌드 검사는 이번 단일 연출 개선에서 미실행.

## 방어 가독성과 실제 명중 제한

최종 사용자 정정: 방어/반격 때는 덜 튀고 캐릭터가 보여야 하며, 반격도 상대를 때릴 때만 물감이 나올 것. Block/Parry는 물감 없이 작은 접촉 섬광·반동/음향만 유지한다. 방어·피격의 바닥 분출은 없앴다. Counter는 상대 실제 명중 callback 뒤3개의작은물감,낮은시각위력.16/짧은약.85초 흔적만 남는다. 적의특수반격도명중뒤작은Counter모양이다. 큰비산은평타/스킬/100%색반응명중에집중한다. 보호막고유색/광택유지.

[위력별 착지 원본](PaintRanges.csv):반격.16/3개,약.28/5개,강1.25/9개. 동일seed1에서약.89605/강2.01037월드단위(약2.24배)로강한쪽이더멀리남는다. 이는서로다른위력설정의비교이며전후개선율이아니다. 바닥 마스크/비산전용보완후 [최종약](Ground-Weak.png)/[최종강](Ground-Strong.png)/[반격](Ground-Counter.png)을직접열어면적·차이를확인했다.

반격은측정최대.49309월드단위/3개/작고짧은흔적으로줄였다. [반격](Ground-Counter.png)·[방어접촉](Regression-Defense-ParryContact.png)·[상대반격명중](Regression-Defense-PlayerCounter.png)을직접열어캐릭터가보이고물감은상대명중에서만나오는것을확인했다.

## 추가 치명 색 효과·동시 사망

[동시사망22조건](SimultaneousDeathChecks.txt)/[fixture](VerifySimultaneousDeath.cs)/[HP0 프레임 원본](SimultaneousDeathTrace.csv): 일반적·보스의치명색폭발과사망등록/Defeat방출이같은프레임, 광역Coat도치명수신과동시시작. 마지막폭발은보이고연쇄는취소,균일축소/사망1회/완료대기0. [동시명중](Simultaneous-R1-Impact.png)/[쓰러지는중](Simultaneous-R1-Collapse.png)/[보스](Simultaneous-R3-Collapse.png)/[광역](Simultaneous-Area-Impact.png)직접확인. 이전serial기준은[기존fixture](VerifyPlayback-BeforeSimultaneousDeath.cs)에보존.

최신 [전체전투112/카메라724](PlaybackChecks-Simultaneous.txt),[명중88](ContactChecks-Simultaneous.txt),[모델7711/렌더/activeDefeats0](FinalChecks-Simultaneous.txt). 이전152/1073은동시사망추가전시점이며조건부반복관측수와합산/개선율비교하지않는다. 최신CameraStability는724관측/724프레임의위치0·각도0·FOV33.8고정이다. [Console](Console-Final.json)오류0/경고0,[Editor](Editor-Final.json)stopped/runInBackgroundfalse/auto_tickfalse복원. 추가생성은사망당코루틴1회,성능영향미측정. 직접평타/잔불기존사망도회귀통과. 사용자제안→HP0동시두연출/마지막폭발/단일사망기준→22/112/88/프레임원본→기능검사범위달성·사람자연스러움/박력은미검증.

## 판단 변경과 평가

초기 선택 따라 움직이는 카메라는 사용자의 멀미 제약이 들어와 [기각](Rejected-MovingCameraDraft.cs), [초안](Draft-MistForest.png)/[측정](Draft-Measurements.csv)으로 보존했다. 첫 원근 시점에서 앞줄 HP가 설명패널과 닿아 화면 구도를 올리는 fix pass를 수행했다. 중간 접근에서 아군과HP가 겹치는 [초안](Draft-ApproachOverlap.png)을 보고 뒤쪽으로 우회하도록 변경했다. 바닥 얼룩은발밑원에가려져보이는범위가작아앞쪽/옆쪽으로조금더흩어지게확장했다. 규칙/카메라는그때바꾸지않았다. 첫 소멸 fixture는 늦은 fade샘플이 이미꺼진슬롯의마지막alpha를읽을수있어, active중alpha감소와명시적lifetime소멸을각각검사하도록강화했다. 기능 실패와검사보완을구분한다.

| 의도/구분 | 기준→실제 근거 | 달성 정도 | 남은 격차 |
|---|---|---|---|
| 기능:2.5D 공간 |원근투영/두께/앞뒤배치→3지역비율1.168/캡처 |검사범위달성|다른해상도/Player |
| 기능:액션·바닥 |공간접근/명중/물감생성→최종40조건/스틸 |검사범위달성|장시간플레이/혼잡도 |
| 기능:안정시점 |선택/타격에도CM불변→실제724관측/고정trace |검사범위달성|사람멀미평가미검증 |
| 행동 유도 |깊이를보고대상을고르고공격을읽음→기능·단서존재 |부분달성|사람선택/인지관찰없음 |
| 사용성/타격감·멀미 |손맛/공간감은올리고불편은낮춤→주관적후속평가필요 |미검증|개인멀미·청감·재미/피로 |

AI의 제한된시각평가(게임전체완성도/사람평가아님), 기존종이팔레트/카메라/VFX범위:

palette: 4/5 → 4/5 — 기존 팔레트/보호막·충전색 유지.
style: 3/5 → 3/5 — 종이 cutout/겹친 종이전장/지역일관성.
depth: 1/5 → 3/5 — 동일크기 정사영에서 실제 투영차/지형측면·앞뒤배치로 개선.
silhouette: 3/5 → 3/5 — 원거리 약간작아짐, 배우비율 유지.
ui: 3/5 → 3/5 — 앞줄HP패널간섭 fix/36링glyph검사.
feedback: 3/5 → 4/5 — 가까운실제접촉/방향밀림/바닥비산·잔광과소멸.

적용 지침: craft-game-floors camera-rigs/vfx/scene-lighting/visual-scorecard, unity-cli playmode loop. scene-lighting의 사실적재질/새Volume 기본값은 기존unlit종이미술과 사용자시점안정제약을 우선하여 적용하지 않았다. Cinemachine6.6 설치문서/API를 읽었고 패키지를 업그레이드하지 않았다. 미술추가물은코드nativemesh/기존atlas재사용으로이미지생성없음. 사용자기여는2.5D/액션방향·안정시점/바닥소멸요구, AI기여는조사·구현/판단변경·시각fix·회귀·측정·기록이다.

후속: 사용자 공간감/타격감/어지러움 확인→여러해상도/자연원정→Player→성능·인지반복측정. 물리전략/높낮이규칙은사용자가선택하지않아보류. [소스/메타 해시](SourceState.csv),[증거 목록](Inventory.md). 구현·기록된검증완료,실제게시커밋은전체기록에추가한다.

게시: 코드/기록/증거 [b1e4621e9dea88f4a2d56778b28fccbd56f6f621](https://github.com/maru3172/ProjectDW/commit/b1e4621e9dea88f4a2d56778b28fccbd56f6f621)을 원격 main에 푸시하고 ls-remote 일치를 확인했다. [push 원본](Push-Code.txt). SourceState는 이 코드의 작업 폴더 바이트(줄바꿈 포함)이며 Git의 텍스트 정규화 blob 해시와 구분한다. 게시 결과 갱신은 후속 문서 커밋이다.
