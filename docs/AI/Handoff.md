# 작업 인수인계

## 2026-12-03 MainScene 보스 원형 공격: 폭발 VFX 모으기→폭발과 피해 타이밍 일치

- 요청: 원형 공격 폭발 VFX가 모으다가 터질 때 피해가 들어가게. 기존에는 예고(1.5초)가 다 찬 순간 피해와 함께 Implosion 51프레임(30fps, 1.7초)을 **처음부터** 재생해, 화면상 폭발(섬광 프레임 31)이 피해보다 약 1.03초 늦었다.
- 프레임 확인: `Assets/Resources/BossAttackVfx/Implosion_00~30`은 에너지가 모이는 구간, `Implosion_31`이 섬광(폭발 시작), 32~50은 확산·소멸이다(이미지 직접 확인).
- 변경: **피해 시점은 그대로**(예고가 다 찬 순간, 프리팹 값 `phaseTwoAreaDelay` 1.5초)이고 그림을 앞당겼다. `BossController.PerformPhaseTwoAreaAttack`이 예고 중 매 프레임 `BossAttackHitVfx.ShowAreaImplosionCharge(radius, 남은 시간)`를 호출해 남은 시간에 맞는 모으기 프레임(0~30)을 보여 준다. 예고 1.5초 기준으로 시작 0.47초 뒤부터 모으기가 보인다. 피해 순간 `ShowAreaBurst`는 프레임 31(섬광)부터 재생한다. 피해 없이 중단(대상 소실·사망·비활성)되면 `CancelAreaImplosionCharge`로 모으던 그림만 지운다. 등장 연출(보스 숨김→붉은 등장 폭발)과 패턴 순서·피해량·반경은 바꾸지 않았다. 남은 시간 기준이라 일시정지 중에는 그림도 멈춘다.
- Inspector: `BossAttackHitVfx > Implosion Impact Frame`(기본 31). 예고가 1.03초보다 짧으면 모으기 앞부분이 생략된 채 시작한다. 씬·프리팹은 수정하지 않았다.
- 이전 기록(12-01)의 "예고 시작 시점 선행 재생", "Implosion_32부터 재생"과는 다르다. 남은 시간에 맞춰 섬광 프레임을 피해 순간에 고정했다.
- 검증: `RunCompile.ps1` 7개 어셈블리 exit 0(첫 시도에서 테스트의 `LogAssert`가 Assembly-CSharp에서 참조 불가해 컴파일 실패 → 제거 후 통과). 격리 Unity 6000.5.0f1(`%TEMP%\sbs-boss`, Combat/Enemy/Boss 소스 + Implosion 프레임 + 사본 전용 테스트 asmdef)에서 `BossAreaFollowupTests` PlayMode **11/11 통과, 실패·생략 0**(기존 10 + 새 1: 모으기 전 숨김, 남은 31/15/1프레임 → `Implosion_00/16/30`, LateUpdate가 지우지 않음, 피해 순간 `Implosion_31`, 폭발 후 취소 무시, 중단 시 취소). 실제 애니메이터를 거친 BossController 전체 흐름과 원본 MainScene 화면은 미확인이다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → `Boss Encounter` 메뉴 `다음 보스 즉시 소환` → 보스 HP를 절반 이하로 깎아 원형 패턴 유도. 주황 원이 차오르는 동안 보스 중심에 에너지가 모이고, 원이 다 차는 순간 섬광이 터지며 원 안에 있으면 그때 피해를 받아야 한다. 섬광이 피해보다 늦거나 빠르면 `Implosion Impact Frame` 값을, 그림이 없으면 Console 첫 오류와 `Assets/Resources/BossAttackVfx` 임포트(Sprite)를 확인한다.

## 2026-12-03 MainScene 보스 등장 3초 전 타이머 흔들림

- 요청: 보스 등장 3초 전부터 1초마다 크게 한 번씩 흔들리는 느낌. `EncounterTimerView`에 `보스 등장 직전 흔들림` 항목을 추가했다. 남은 시간 3·2·1초가 되는 순간마다 `Canvas > Timer` 전체(배경+숫자)가 0.4초 동안 감쇠 진동(폭 14px, 12Hz, 가로 위주·세로 0.6배)하고 크기가 최대 115%로 튄 뒤 제자리로 돌아온다. 남은 시간은 진행 시간 기준이라 일시정지·레벨업 팝업 중에는 같은 자세로 멈추고, 보스 등장 순간·비활성화 시 원위치·원래 크기로 복구한다. 위치는 직전 오프셋만 되돌리는 방식이라 다른 레이아웃 코드의 위치 변경을 덮어쓰지 않는다. 깜박임(10초 전)과 함께 동작한다.
- Inspector: `Boss Shake Lead Seconds`(3, 0이면 끔), `Amplitude`(14), `Duration`(0.4), `Frequency`(12), `Punch Scale`(0.15). **모두 기획 미정의 임시값.** 씬·프리팹은 수정하지 않았다.
- UI 연출 에셋 조사: `Assets`(Plugins·ThirdParty·2.Resources·Resources·UI), `Packages/manifest.json`, 모든 브랜치 Git 이력에서 DOTween·PrimeTween·LeanTween·Feel(MoreMountains)·UIEffect 등 UI 트윈/연출 에셋을 찾지 못했다. 있는 것은 AllIn1SpriteShader(스프라이트 셰이더 효과), GamePeek(기기 미리보기 도구), Unity Timeline·2D Animation 패키지뿐이다. 그래서 기존 `DamageNumberDisplay`처럼 코드로 구현했다. 새 에셋 도입은 하지 않았다.
- 검증: `RunCompile.ps1` 7개 어셈블리 exit 0. 격리 Unity 6000.5.0f1(`%TEMP%\sbs-enc`) `BossEncounterScheduleTests` PlayMode **29/29 통과, 실패·생략 0**(직전 28 + 흔들림 1: 3.5초 전 정지, 3·2·1초 박자마다 흔들림과 사이 휴지, 흔들림 중 비활성화 복구, 보스 등장 시 원위치·`timeScale` 1 유지; Lead 0 테스트에 흔들림 꺼짐 추가). 원본 MainScene Play·Android 미확인.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → 팝업 닫기 → `EnemySpawnDirector` 메뉴 `테스트/진행시간 30초 앞으로`로 2:50 근처까지 → 2:57·2:58·2:59에 타이머가 한 번씩 크게 흔들리고 3:00에 제자리로 멈춘다. 너무 크거나 작으면 `Canvas > Timer`의 `Encounter Timer View` 값을 조정한다. 흔들림 후 위치가 어긋나 있으면 Console 첫 오류와 Timer Rect Transform의 Pos(-250,-30)를 확인한다.

## 2026-12-03 MainScene 보스 등장 전 타이머 깜박임 예고(1단계)

- 피드백 "보스 등장 전 미리 알림" 중 사용자가 고른 **1단계만** 구현했다. 경고 배너·경보음·안내 멘트·카메라 연출·스폰 감소는 하지 않았다(미정).
- `BossEncounterController.SecondsUntilNextBoss`(읽기 전용)를 추가했다. 일반 전투 중이고 다음 회차가 있을 때만 남은 진행 시간이고, 보스전·남은 회차 없음·비활성이면 무한대다.
- `EncounterTimerView`에 `보스 등장 예고` 항목을 추가했다: `Boss Warning Lead Seconds`(기본 10, 0이면 끔), `Boss Warning Color`(기본 빨강 1,0.23,0.23), `Boss Warning Blink Interval`(기본 0.5). 남은 시간이 Lead 이하가 되면 숫자 색이 경고 색으로 시작해 간격마다 원래 색과 번갈아 바뀌고, 보스 등장 순간 원래 색(씬의 하늘색)으로 돌아온다. **10초·색·간격은 기획 미정의 임시 기본값이다.** 깜박임은 진행 시간 기준이라 일시정지·레벨업 팝업과 보스전 진행 정지 때는 멈춘다. `Time.timeScale`은 바꾸지 않는다.
- 씬·프리팹은 수정하지 않았다. 새 필드는 MainScene YAML에 없어서 코드 기본값이 적용된다.
- 검증: `tools/AndroidReadinessValidation/RunCompile.ps1`로 7개 어셈블리 별도 컴파일 exit 0. Unity 6000.5.0f1 격리 프로젝트(`%TEMP%\sbs-enc`, Combat/Enemy/Boss/Encounter 소스 + Encounter 테스트)에서 `BossEncounterScheduleTests` PlayMode **28/28 통과, 실패·생략 0**(기존 26 + 새 2: 예고 전·깜박임 교대·보스전 해제·다음 회차 재예고·비활성 시 색 복구, Lead 0이면 꺼짐). 새 API가 없던 수정 전 코드로는 테스트가 컴파일되지 않아 실패 재현은 따로 하지 않았다. 원본 MainScene Play·Android는 미확인이다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` → Play → Hierarchy에서 `EnemySpawnDirector` 컴포넌트 메뉴 `테스트/진행시간 30초 앞으로`로 2:50 근처까지 진행(팝업은 닫아 둔다). 2:50부터 타이머 숫자가 빨강↔하늘색으로 0.5초마다 깜박이고, 3:00에 보스가 나오면 하늘색으로 고정돼야 한다. 처치 후 5:50부터 다시 깜박인다. 값은 `Canvas > Timer`의 `Encounter Timer View`에서 바꾼다. 안 깜박이면 Console 첫 오류, Timer의 Encounter 참조, Lead Seconds가 0이 아닌지 확인한다.

## 2026-12-03 타이머 위치 기록 정정과 보스 예고 피드백 검토

- `2026-11-17 MainScene 타이머 배경·TMP 디지털 폰트 적용` 항목의 위치 설명을 실제 MainScene 값(우측 상단 앵커, (-250,-30), 208.5×99)으로 정정했다. 문서만 수정했고 씬·코드 변경, Unity 실행, 테스트는 없다(0개). 미커밋 5개 파일(셰이더 2, URP 전역 설정, EditorBuildSettings, ProjectSettings)은 줄바꿈 표시만 다르고 내용 해시는 HEAD와 같다.
- 피드백 "3분 보스 등장 전 경보·안내 멘트·등장 연출로 미리 알림"은 **진행(검토 중)**이다. 2026-11-06에 사용자가 "별도 배너·카메라 연출 없이 기존 원형 패턴 등장만"으로 확정한 결정을 바꾸는 사안이라 구현하지 않았다. 예고 시작 시각(등장 몇 초 전), 문구, 경보음 리소스는 미정이다.
- 직접 확인: `docs/AI/Handoff.md`의 해당 11-17 항목 문장이 위 값과 같은지, MainScene `Canvas > Timer` Inspector의 Rect Transform 값과 일치하는지 본다.

## 2026-12-02 MainScene 데미지 숫자 크기·기준 피해량 Inspector 조절

- `DamageNumberDisplay`에 `숫자 크기 (피해량 구간별)` 항목을 추가했다. 중간 기준 피해량(기본 32), 큰 기준 피해량(기본 62), 작은·중간·큰 글자 크기(기본 52.5 / 67.5 / 82.5)를 Inspector에서 바꾼다. 기본값은 기존 고정식 `(42/54/66) × 1.25`와 같아 값을 바꾸기 전까지 화면은 그대로다. 큰 기준이 중간 기준보다 작으면 중간 기준으로 맞춘다.
- 시작 시 사용자가 바꿔 둔 프리팹 값(Font = PressStart2P Damage SDF, maxNumbers = 24)은 그대로 두었다. 새 필드는 프리팹 YAML에 아직 없으며 코드 기본값이 적용된다.
- 검증: `tools/AndroidReadinessValidation/RunCompile.ps1`로 7개 어셈블리 별도 컴파일 exit 0. 구간 경계는 기존 식과 코드로 대조했다. Unity Play·테스트 러너 0개.
- 직접 확인: Play를 끈 상태에서 `Assets/1.Prefabs/DamageNumberDisplay.prefab` 선택 → Inspector `숫자 크기 (피해량 구간별)` 값 변경 → `Tools > Play From Title` 해제 → `MainScene` Play → 적 공격 또는 `샘플 숫자 표시 (Play 중)`(123.4는 큰 크기). 피해량 구간에 맞는 크기로 보여야 한다. 크기는 숫자가 나타날 때마다 다시 정하므로 Play 중 값 변경도 다음 숫자부터 반영된다. 항목이 안 보이면 Console 컴파일 오류를 확인한다.

## 2026-12-02 MainScene 데미지 숫자 폰트 후보 4종 추가와 줄바꿈 수정

- 사용자가 비교 페이지에서 고른 Chakra Petch(Bold), Orbitron(Black 900), Press Start 2P, Silkscreen(Bold)을 숫자 0~9 정적 SDF로 만들어 `Assets/UI/Fonts`에 `<이름> Damage SDF.asset`으로 추가했다. 원본 ttf와 각 `<이름>-OFL.txt`를 함께 두었다(모두 SIL OFL 1.1). Orbitron은 공식 저장소에 가변 폰트만 있어 Google Fonts 배포본의 900 고정 파일을 사용했다. 프리팹 Font는 Black Han Sans 그대로이며, 사용자가 Font 칸을 바꿔 비교한 뒤 하나를 고를 예정이다.
- 버그: 숫자 칸 폭 240에서 TMP 줄바꿈이 켜져 있어 Press Start 2P는 3자리, Orbitron·Silkscreen은 4자리, Black Han Sans·Chakra Petch도 5자리부터 숫자가 두 줄로 나뉘었다. `DamageNumberDisplay.CreateNumber`에 `textWrappingMode = NoWrap`을 추가했다.
- 검증: Unity 6000.5.0f1 격리 프로젝트(`%LOCALAPPDATA%\Temp\bhs`)에서 4종 모두 숫자 10/10, 정적 모드, 모바일 SDF 셰이더 확인. 게임 설정(굵게, 테두리 0.375, 240×80, 52.5/67.5/82.5)으로 27~99999를 측정해 수정 전 두 줄 재현, NoWrap 적용 시 5종 모두 한 줄 확인. 아틀라스 이미지로 글자 모양 확인. 새 GUID 8개 중복 없음. 원본 MainScene Play, Unity 테스트 러너 0개. 저장소 회귀 테스트는 추가하지 않았다(대상 코드가 Assembly-CSharp라 테스트 asmdef에서 참조 불가, 격리 측정으로 대체).
- 직접 확인: Play 중이 아닐 때 Project의 `Assets/1.Prefabs/DamageNumberDisplay.prefab` 선택 → Inspector `Font` 칸에 비교할 `<이름> Damage SDF`를 넣음 → `Tools > Play From Title` 해제 → `MainScene` Play → `GameManager` 아래 `DamageNumberDisplay`의 `샘플 숫자 표시 (Play 중)`와 실제 전투. 숫자는 한 줄이어야 한다. 숫자 오브젝트는 처음 만들 때 폰트를 정하므로 Play 중 Font를 바꾸면 이미 만든 숫자에는 반영되지 않는다. 최종 선택 후 쓰지 않는 후보 파일 정리가 필요하다.

## 2026-12-02 MainScene 데미지 숫자 폰트를 OFL 폰트로 교체

- 이유: K_Damage 폰트 3종(인벤 와우 데미지폰트 공유글 출처)은 파일 정보상 MD으뜸M(모리스디자인), YDI2002(윤디자인)와 그 변형으로, 상업적 사용·앱 포함 허가 근거가 없다.
- 교체: Google Fonts 공식 저장소의 **Black Han Sans**(SIL OFL 1.1)를 `Assets/UI/Fonts/BlackHanSans-Regular.ttf`로 추가하고, 라이선스 원문을 `BlackHanSans-OFL.txt`로 함께 두었다. 숫자 0~9만 담은 정적 SDF `BlackHanSans Damage SDF.asset`(80pt, 패딩 8, 512×512, SDFAA, TMP 모바일 SDF 셰이더)을 만들어 `DamageNumberDisplay.prefab`의 Font에 연결했다. 크기·굵기·테두리·색·애니메이션 코드는 그대로다.
- 검증: Unity 6000.5.0f1 격리 프로젝트(`%LOCALAPPDATA%\Temp\bhs`)에서 생성 후 숫자 10/10, 정적 모드 확인. 실제 표시 설정(굵게, 테두리 0.375, 82.5pt)으로 `1234567890` 메시 생성 10/10, 누락 글자 0, 테두리 키워드 켜짐. 아틀라스 이미지를 꺼내 0~9 글자 모양을 육안으로 확인했다. 새 GUID 2개는 기존 에셋과 겹치지 않는다. 원본 MainScene Play와 테스트 러너는 실행하지 않았다(0개).
- 사용자 결정에 따라 참조 0개를 확인한 뒤 `K_Damage (1)/(2)/(9)`의 ttf·SDF와 meta 12개 파일을 삭제했다. 커밋 `f05f2802` 이력에 남아 있어 필요하면 복구할 수 있다.
- 직접 확인: Unity가 새 파일 임포트를 끝낼 때까지 기다림 → `Tools > Play From Title` 해제 → `MainScene` → Play → `GameManager` 아래 `DamageNumberDisplay` 컴포넌트 메뉴의 `샘플 숫자 표시 (Play 중)`. 흰색·빨강·파랑 123이 Black Han Sans 굵은 글꼴과 검은 테두리로 보여야 한다. 네모(□)나 빈칸이면 프리팹 Font가 `BlackHanSans Damage SDF`인지, Console 첫 오류를 확인한다.

## 2026-12-02 인수인계 문서 머지 충돌 표시 정리

- 11-18 항목 사이에 남아 있던 `<<<<<<<`/`=======`/`>>>>>>>` 표시 3줄만 제거했다. 양쪽 기록(거리 소품~시연 발표자료, 레벨업 셔플 오류 수정)은 모두 그대로 남겼다. 코드·씬 변경 없음, Unity 실행·테스트 0개.

## 2026-12-01 MainScene 보스 원형 폭발 타이밍 변경 취소

- 앞당겨 재생하는 변경과 Implosion_32부터 재생하는 변경을 모두 취소했다. 예고 종료와 피해 판정 시점에 전체 Implosion 시퀀스가 첫 프레임부터 재생되는 기존 방식이다.
- 두 보스 코드 파일이 작업 전 Git 내용과 일치함을 확인했다. Unity 실행과 테스트 0개. 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → Boss Encounter의 다음 보스 즉시 소환 → 보스 HP 절반 이하다. 예고가 끝난 뒤 기존 순서로 이펙트가 재생되며 이상이 있으면 Console 첫 오류와 BossAttackHitVfx를 확인한다.

## 2026-12-01 MainScene 보스 원형 예고 완료와 섬광 동기화

- 예고가 차는 동안은 원형 경고를 표시한다. 다 찬 순간 피해 판정과 같은 호출에서 Implosion_32 섬광부터 재생하고 이후 확산 프레임을 보여 준다. 등장용 붉은 확산 경로를 유지한다.
- Implosion 스프라이트를 비교해 폭발 섬광 시작 프레임을 선택했다. Boss.Runtime 별도 컴파일과 변경 파일 diff 공백 검사 통과. Unity 재생과 테스트 러너 실행 0개. MainScene 및 NanumGothic 에셋의 작업 트리 변경은 보존했다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → Boss Encounter의 다음 보스 즉시 소환 → 보스 HP 절반 이하 순서다. 원이 다 차는 순간 섬광과 피해가 함께 발생해야 한다. 섬광이 없으면 Console 첫 오류와 Implosion_32의 Sprite 임포트를 확인한다.

## 2026-12-01 MainScene 보스 2페이즈 원형 폭발 선행 재생

- 야수 좀비의 일반 2페이즈 원형 폭발 그림을 예고 시작 시점으로 이동했다. MainScene 일정 프리팹의 예고는 1.5초로, 기존 양손 모션 시작과 피해 시점보다 1.5초 일찍 그림이 시작한다. 패턴이 타격 전에 중단되면 그림을 정리한다. 등장용 붉은 확산은 기존 타격 시점에 호출한다.
- Boss.Runtime 별도 컴파일 및 diff 공백 검사 통과. Unity 플레이와 테스트 러너 실행 0개. 실제 폭발 그림과 피해 타이밍은 MainScene에서 확인해야 한다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → Boss Encounter의 다음 보스 즉시 소환 → 보스 HP 절반 이하다. 예고 시작과 폭발 그림 시작이 같고, 피해는 예고가 다 차고 양손 모션이 시작할 때 발생한다. 그림이 안 보이면 Console 첫 오류와 BossAttackHitVfx, Implosion 스프라이트 임포트를 확인한다.

## 2026-12-01 MainScene 데미지 숫자 테두리 절반

- 검은 테두리의 TMP 설정을 0.75에서 0.375로 줄였다.
- Assembly-CSharp 별도 컴파일 통과. Unity 재생과 테스트 러너 실행 0개. Tools > Play From Title 해제 → MainScene > Play → DamageNumberDisplay의 샘플 숫자 표시 (Play 중)에서 검은 테두리가 얇아졌는지 확인한다. 표시가 없으면 프리팹 Font와 Console 첫 오류를 확인한다.

## 2026-12-01 MainScene 데미지 숫자 글꼴 K_Damage 9번

- ZIP의 K_Damage (9).ttf로 숫자 0~9를 담은 정적 TMP SDF를 만들어 데미지 표시 프리팹에 연결했다. 숫자 크기는 기존 1.25배인 52.5 / 67.5 / 82.5다.
- Unity 6000.5.0f1 격리 프로젝트에서 숫자 글리프 10개 및 굵은 123 메시 생성을 확인했다. 테스트 러너 실행 0개. 실제 MainScene 화면 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 9번 글꼴로 123이 보인다. 이상이 있으면 프리팹 Font가 K_Damage (9) SDF인지와 Console 첫 오류를 확인한다.

## 2026-12-01 MainScene K_Damage 2번과 데미지 숫자 1.25배

- ZIP의 K_Damage (2).ttf로 숫자 0~9를 담은 정적 TMP SDF를 만들어 데미지 표시 프리팹에 연결했다. 숫자 크기 구간은 52.5 / 67.5 / 82.5다.
- Unity 6000.5.0f1 격리 프로젝트에서 숫자 글리프 10개 및 크기 82.5의 123 메시 생성 확인. Assembly-CSharp 별도 컴파일 통과. 테스트 러너 실행 0개. 실제 MainScene 화면 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 2번 글꼴의 더 큰 123이 보인다. 이상이 있으면 프리팹 Font가 K_Damage (2) SDF인지와 Console 첫 오류를 확인한다.

## 2026-12-01 MainScene Sprint 쿨타임 Fill Amount 감소

- Sprint 사용 직후 원형 덮개 Fill Amount가 1에서 시작해 쿨타임이 끝날 때 0이 된다. 기존 반시계 방향과 남은 초를 사용한다. 버튼 자체 Image를 사용하는 구성은 준비 상태에서 Simple로 표시한다.
- Unity 참조로 Assembly-CSharp 컴파일 통과. Unity 재생과 테스트 러너 실행 0개. 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → Sprint 버튼 탭이다. Cooldown Image가 가득 찬 상태에서 줄어들고 준비되면 사라진다. 이상이 있으면 Cooldown Image 참조와 Console 첫 오류를 확인한다.

## 2026-12-01 MainScene Sprint 쿨타임 원형 방향 반전

- SprintCooldownUI의 Sprint 원형 채움은 12시에서 반시계 방향으로 진행한다. 같은 컴포넌트를 쓰는 전략 버튼은 시계 방향으로 진행한다. 남은 초 표시와 쿨타임 진행률 계산은 유지했다.
- Unity 기존 참조로 Assembly-CSharp 별도 출력 컴파일 통과. Unity 실행 및 테스트 러너 실행 0개. 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → Sprint 버튼 탭이다. 숫자는 남은 초를 표시하고 원형은 반시계로 차오른다. 보이지 않으면 Console 첫 오류와 SprintCooldownUI의 Cooldown Image 참조를 확인한다.

## 2026-12-01 MainScene 데미지 숫자 포물선 좌우 무작위

- 표시할 때마다 포물선의 왼쪽·오른쪽 방향을 같은 확률로 정하고 사라질 때까지 유지한다. 숫자 풀에서 다시 꺼낼 때 다시 정한다.
- Unity 6000.5.0f1 격리 프로젝트에서 64회 표시·재사용 중 양쪽 이동을 확인했다. 기존 1초 회수와 Punch Scale도 확인했다. 테스트 러너 실행 0개. 실제 MainScene 화면 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)를 여러 번 누르는 것이다. 숫자가 왼쪽과 오른쪽으로 섞여 튀며, 같은 방향이 연속 나올 수 있다. 이상이 있으면 Animation Style이 Arc Bounce인지와 Console 첫 오류를 확인한다.

## 2026-12-01 MainScene 데미지 숫자 1초 포물선 낙하

- 프리팹과 스크립트 기본 표시 시간을 1초로 줄이고 Animation Style 기본값을 Arc Bounce로 설정했다. 숫자는 크기를 유지하며 오른쪽으로 포물선을 그려 최초 위치보다 낮은 곳까지 내려가고 사라진다. Punch Scale은 Inspector 선택지로 보관했다.
- Unity 6000.5.0f1 격리 프로젝트에서 포물선 상승·하강과 종료 좌표, 1초 회수, Punch Scale 전환, 색·테두리를 확인했다. 테스트 러너 실행 0개. 실제 MainScene 화면 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 세 숫자가 오른쪽 위로 튀었다가 아래로 내려오며 약 1초 후 사라진다. 결과가 다르면 프리팹 Animation Style, Lifetime, Console 첫 오류를 확인한다.

## 2026-12-01 MainScene 데미지 숫자 표시 시간 1.4초

- 스크립트 기본값과 데미지 숫자 프리팹의 표시 시간을 1.4초로 변경했다. 최대 크기는 표시 시간의 25%인 0.35초에 도달한다.
- 프리팹 연결과 값, Git diff 공백을 확인했다. Unity 실행·테스트 0개. 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 약 1.4초 뒤 사라져야 한다. 시간이 다르면 프리팹의 Lifetime을, 표시가 없으면 Console 첫 오류를 확인한다.

## 2026-12-01 MainScene 데미지 숫자의 두꺼운 검은 테두리

- 데미지 숫자의 TMP 검은 테두리 두께를 0.15에서 0.75로 올렸다. 모바일 SDF 셰이더의 외곽선 키워드를 숫자별 머티리얼에 켜고 메시 패딩을 갱신한다.
- Unity 6000.5.0f1 격리 프로젝트에서 검은색, 두께 0.75, 외곽선 키워드와 기존 색·스케일·좌표 검증 통과. 테스트 러너 실행 0개. MainScene의 실제 가독성 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 흰색·빨강·파랑 123에 굵은 검은 테두리가 보여야 한다. 테두리가 안 보이면 Console 첫 오류와 프리팹의 Font 참조를 확인한다.

## 2026-12-01 MainScene 데미지 숫자의 상승 제거

- 데미지 숫자의 위쪽 이동을 제거했다. 표시 시작 위치에서 50% → 150% → 50%로 변하며 서서히 사라진다.
- Unity 6000.5.0f1 격리 프로젝트에서 시작·최대·종료 시점의 표시 좌표가 같고 색상과 크기 변화가 동작하는 것을 확인했다. 테스트 러너 실행 0개. MainScene 화면 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 숫자가 처음 위치에서 커졌다 작아지며 사라진다. 표시가 없으면 Console 첫 오류와 프리팹의 Font 참조를 확인한다.

## 2026-12-01 MainScene 데미지 숫자 속성 색과 펀치 스케일

- 기본 자동탄·무속성·물리 피해는 흰색이다. 스킬 피해는 전투 표의 속성을 전달해 불은 빨강, 물은 파랑으로 표시한다. 얼음·바람·땅·번개·에너지는 기존 스킬 시각 계열의 색을 사용하고 플레이어 피격은 기존 빨강을 사용한다.
- 데미지 숫자는 기본 표시 시간 0.8초의 첫 0.2초 동안 50%에서 150%로 커지고 남은 시간에 50%로 줄어든다. 위로 올라가고 페이드되는 기존 동작과 정수 반올림 표시를 사용한다.
- Unity의 기존 참조를 사용해 Enemy.Runtime과 Assembly-CSharp를 별도 출력으로 컴파일했다. 격리 Unity 프로젝트에서 실제 데미지 표시와 EnemyHealth로 흰색·빨강·파랑, 50%·150%·50%, 풀 재사용 시 시작 크기를 확인했다. 테스트 러너 실행 0개, MainScene 실제 화면 및 실전 스킬 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay 컴포넌트 메뉴의 샘플 숫자 표시 (Play 중)이다. 왼쪽부터 흰색·빨강·파랑 123이 각각 커졌다 줄어든다. 기본 자동탄·불 스킬·물 스킬로 적을 공격해 실제 피해 표시를 확인한다. 이상이 있으면 Console 첫 오류와 프리팹 Font, 해당 스킬의 전투 표 속성을 확인한다.

## 2026-12-01 MainScene 데미지 숫자에 K_Damage 적용

- DamageFont.zip의 첫 파일 K_Damage (1).ttf로 숫자 0~9를 포함한 정적 TMP SDF를 생성해 DamageNumberDisplay 프리팹에 연결했다. 직전 정수 반올림 표시를 사용한다.
- Unity 6000.5.0f1 격리 프로젝트에서 저장된 폰트를 다시 읽어 숫자 글리프 10개와 굵은 샘플 123의 TMP 메시 생성을 확인했다. 자동 테스트 러너 실행 0개. MainScene 화면 확인은 남았다.
- 직접 확인은 Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay의 샘플 숫자 표시 (Play 중)이다. 새 글꼴의 노란색 123이 보여야 한다. 표시가 없으면 Console 첫 오류와 프리팹 Font의 K_Damage (1) SDF 연결을 확인한다.

## 2026-12-01 MainScene 데미지 숫자 글꼴과 정수 표시

- 피해 숫자는 정수 자릿수로 반올림해 표시한다. 실제 피해량과 글자 크기 구간은 원래 값을 사용한다. 데미지 프리팹의 폰트는 LiberationSans SDF로 교체하고 굵게 표시한다.
- 프리팹의 폰트 GUID와 숫자 글리프를 정적으로 확인했다. Unity 실행·컴파일·테스트 0개. MainScene Game 뷰의 글꼴 및 외곽선 확인이 남았다.
- 직접 확인: Tools > Play From Title 해제 → MainScene > Play → GameManager 아래 DamageNumberDisplay 인스턴스의 컴포넌트 메뉴에서 샘플 숫자 표시 (Play 중) 선택. 샘플 피해량 123.4는 검은 외곽선의 굵은 노란색 123으로 보여야 한다. 추가로 적을 공격하거나 피격되어 정수 표시를 확인한다. 표시가 없으면 Console 첫 오류와 프리팹 Font 및 MainCamera 태그를 확인한다.

## 2026-12-01 MainScene 기본 광탄 분홍색

- 플레이어 기본 자동탄의 비행에 쓰이는 `BasicLightBolt`를 분홍색으로 굽고 흰 중심을 유지했다. 원본 팔레트는 `tools/PixelFxBake/skills/basic.js`에 있다.
- 생성된 12프레임의 색과 기존 크기·투명도·흰 중심을 검사했다. Unity 6000.5.0f1 격리 복사본에서 MainScene에 연결된 기본 탄환의 초기화, 시트 참조, 풀 반환을 확인했다. EditMode 필터는 테스트를 발견하지 못했으며 실제 전투 화면 확인은 남았다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene > Play` → 사거리 안에 적이 들어올 때 자동탄이 흰 중심을 가진 분홍색으로 날아가는지 확인한다. 문제가 있으면 Console 첫 오류와 Player의 `Bullet Prefab`, `BasicLightBolt` 텍스처 임포트를 확인한다.

## 2026-12-01 MainScene 인게임 메뉴와 스킬 관리

- 스킬 탭의 보유 아이콘에서 이름을 제거하고, 좌측 하단에 `Lv.1` 형식의 흰 글자와 검은 테두리를 적용했다. 이름은 상세 카드에서 확인한다. Unity 6000.5.0f1 분리 복사본에서 수정 전 새 표시 조건 실패를 재현했고, 수정 후 스크립트 컴파일과 대상 PlayMode **7/7**이 통과했다. MainScene Game 뷰에서 아이콘별 글자 대비를 육안으로 확인하는 작업이 남았다.
- 인게임 일시정지 메뉴를 `스킬`·`스탯`·`유물` 탭으로 구성했다. 메뉴는 스킬 탭부터 연다. 기존 설정의 음량·조작 위치·스크린샷은 톱니바퀴 버튼에 있다. 보유한 증강은 유물 탭의 하단에서 확인할 수 있다.
- 공격 스킬 아이콘 좌측 상단 원에 전투 표의 속성 아이콘을 표시한다. 일반 마법과 집중 마법의 키워드는 각각 `일반`, `집중`이다. 전략 스킬은 속성을 표시하지 않는다. 슬롯을 한 번 누르면 기존 레벨업 카드 뷰로 선택한 스킬을 보여 준다.
- 한 판의 `PlayerLoadout`에서 일반·집중·전략별 첫 획득에 한해 자동 장착한다. 같은 종류의 스킬은 상세 카드에서 장착해 교체할 수 있다. 장착 중 제거를 시도하면 안내가 뜨고, 장착을 해제한 스킬은 확인 후 제거한다. 실제 제거 성공 시에만 공용 3회 한도에서 차감하며, 제거된 ID는 그 판의 공격·전략 레벨업 최초 추첨과 리롤에서 제외한다.
- 현재 `main` 작업 트리에 구현과 회귀 검사가 있다. Unity 6000.5.0f1 분리 복사본에서 스크립트 컴파일과 대상 PlayMode **7/7** 통과(실패·생략 0). MainScene 일시정지 버튼, 카드 흐름, 공격·전략 추첨 제외, 세 종류 장착 배지를 확인했다. 독립 검사에서 보유 모델 **9/9**, 전투 표·추첨 **35/35**가 통과했다. 화면 배치 육안 확인과 Android 실기기 터치 검증이 남았다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` → `Play` → 오른쪽 위 일시정지 버튼. 탭 전환과 실제 스탯을 확인하고, 첫 일반·집중·전략 스킬 획득 후 장착 표시를 본다. 카드에서 장착 중 `제거` 안내, `장착 해제` 후 `제거` 취소·확인, 횟수 감소, 목록 갱신을 차례로 확인한다. 문제가 있으면 Console 첫 오류, `CombatUI`의 `CombatPopupController` 참조와 `Player Data`의 보유·장착을 확인한다.

## 2026-11-18 MainScene 거리 소품 정리와 인벤토리 장착 표시

- `MainScene > Ground > Street Props`에서 신호등 2개와 가로등 3개를 남겼다. 정류장·자판기·건물·나무 등 배치 12개와 해당 Hierarchy 참조만 제거했다. 타일맵 데이터와 기존 씬의 다른 블록, 소품 원본은 그대로다.
- 인벤토리 슬롯은 아이콘이 장착 배경색을 덮고 기존 글자가 그림 위에 직접 올라가 구분이 어려웠다. 공격·전략 슬롯의 아이콘 위에 불투명한 민트색 `장착 중` 배지를 배치했다. `PlayerLoadout`의 약공격·강공격·전략 장착 ID를 표시하며, 기존 `Changed` 갱신과 슬롯 클릭 동작을 사용한다.
- Unity 6000.5.0f1 분리 사본에서 수정 전 장착 표시 회귀 검사 2개 실패로 재현했다. 수정 후 약공격·강공격·전략의 초기 장착, 교체, 해제 PlayMode 검사 **3/3 통과**. 씬 YAML 검사로 삭제 대상 12개와 자식 참조만 제거됐음을 확인했다. 다음은 원본 MainScene Game 화면과 Android에서 글자 가독성 확인이다.
- 직접 확인: Unity 컴파일 완료 → `Tools > Play From Title` 해제 → `MainScene` → `Play`. 거리에는 신호등과 가로등만 보인다. 스킬 획득 후 오른쪽 위 일시정지 버튼으로 인벤토리를 열고 같은 분류 스킬 2개를 번갈아 선택한다. 해당 슬롯에만 배지가 보이고 다시 클릭해 해제하면 배지는 사라지며 아이콘은 남는다. 표시가 이상하면 Console 첫 오류, `Street Props` 또는 `Player Data > Loadout`의 장착 ID와 `EquippedBadge`를 확인한다.

## 2026-11-18 비스트 보스 모션을 3D 파이프라인 원본으로 복귀

- 요청: 수정 중 모션이 방향마다 어그러져, 비스트 보스 에셋을 `origin/feature/soul-pipeline-3d`의 수정 전 모션으로 되돌리고 다시 연결한다. 지금 변경은 따로 보관한다.
- 보관: `Document/BeastBossMotionArchive/2026-11-18-before-3d-restore`. 되돌리기 직전의 PNG, 스프라이트 설정, 양손 공격 16프레임 클립 8개, 추가 프레임 8~15, `run/east_run.png`가 있다. Unity 임포트 대상이 아니다.
- 복귀: 그림이 다른 비스트 PNG와 그에 맞는 스프라이트 영역·PPU를 3D 파이프라인 내용으로 교체했다. 스프라이트 GUID와 internalID는 유지해서 기존 클립 연결이 그대로다. 양손 공격 클립 8개는 8프레임·12fps 원본으로 되돌렸고 클립 GUID는 유지했다. 컨트롤러가 참조하던 스프린트 6방향(북, 남, 대각 4방향) PNG가 빠져 있어 파이프라인 원본을 다시 넣었다. 클립 73개의 스프라이트 참조 1,108개가 현재 메타의 GUID·fileID와 일치한다. 그림이 같고 압축 설정만 다르던 메타 144개는 그대로 뒀다.
- 씬, 프리팹, 보스 코드, 컨트롤러 구조는 수정하지 않았다. Unity 컴파일·Play·테스트 0개. 시작 시 있던 MainScene, 타일, 셰이더, 프로젝트 설정, 발표자료 변경은 유지했다.
- 직접 확인: Play를 끄고 Unity 임포트가 끝날 때까지 기다린다. Project에서 `Beast_Zombie_Boss/Animator/Boss.controller`를 연 뒤 BossRun, BossWalk, BossSprint, body-charge, Boss_Swipe, BossSwipeBoth를 방향별로 재생한다. 수정 전 자세여야 하고 스프라이트 Missing이 없어야 한다. 이어서 `Tools > Play From Title`을 해제하고 `MainScene`에서 보스를 소환해 추격, 돌진, 할퀴기, 양손 공격을 본다. 이전 그림이 남으면 해당 폴더를 Reimport하고 Console 첫 오류를 확인한다. 보관본을 다시 보려면 위 Document 폴더의 같은 상대 경로를 연다.

## 2026-11-18 발표자료 시각적 구성 개선

- Document/1팀 Sozome 발표자료 - 발표 구성 최종본.pptx 27장. 밝은 본문 톤을 유지하며 동일 카드 반복을 줄였다. 큰 게임 화면, 18분 시간축, 전투 동작 흐름, 캐릭터 중심 보스 소개, 패링·가드 모션 비교, 성장 이미지, 사건 흐름·엔딩 분기, 단계별 개발 계획으로 배치를 달리했다. 5~6장은 원본 역할 분배표와 3주차 일정표를 사용했다.
- 실제 프로젝트 스프라이트와 기존 게임 화면을 사용했다. 추가 보스의 구현 예정과 보유 프리팹 상태, 개발 계획, 발표자 메모 포함. PPTX 패키지·레이아웃 검사와 PowerPoint 렌더 확인. Unity 실행·테스트 0개.
- 직접 확인: 슬라이드 쇼 > 처음부터, 5~6장 원본 표 → 7장 시간축 → 9장 전투 동작 → 16장 방어 비교 → 24장 개발 순서. 같은 카드 배열이 계속 보이면 파일명이 발표 구성 최종본인지 확인한다. 시연은 26장 메모의 MainScene 순서를 따른다.

## 2026-11-18 팀원 소개·일정표 원본 양식 복원

- Document/1팀 Sozome 발표자료 - 밝은 톤 양식 복원본.pptx의 5·6장에 원본 팀 PPT 4·5장의 역할 분배 행과 3주차 간트형 일정표를 복원했다. 27장 구성. PowerPoint 원본 디자인을 복사하고 패키지·레이아웃 검사를 통과했다. 게임 실행·테스트 0개.
- 직접 확인: PowerPoint에서 5장 팀원 소개 및 역할 분배, 6장 팀 일정 요약 (3주차)을 연다. 이름·역할·업무가 행으로 표시되고 일정은 주차별 막대로 보여야 한다. 이전 카드형이면 파일명이 밝은 톤 양식 복원본인지 확인한다.

## 2026-11-18 발표자료 밝은 톤 적용

- 산출물은 Document/1팀 Sozome 발표자료 - 밝은 톤 최종본.pptx, 27장이다. 첫 장 표지를 유지하고 2~27장을 흰색 배경, 연회색 영역, 짙은 글자와 진한 분홍 강조색으로 변경했다.
- PPTX 구조·레이아웃 검사와 PowerPoint 전체 렌더링 완료. 표지 PNG 동일, 2~27장 흰색 배경 확인. Unity 실행·테스트 0개.
- 직접 확인: PowerPoint 슬라이드 쇼 > 처음부터. 첫 장 다음부터 밝은 톤이어야 한다. 계속 어두우면 파일명이 밝은 톤 최종본인지 확인한다.

## 2026-11-18 MainScene 교차로 타일맵

- `MainScene`의 `Ground > Ground`를 70×37 전체가 채워진 도로·인도·광장·주차장·화단 배치로 다시 칠했다. 시작 지점 동쪽의 교차로에 횡단보도와 연석을 놓고, 서쪽 인도에 정류장과 자판기, 상점을 배치했다. 새 타일 55종은 `Assets/2.Resources/Art/Tiles/Stage1_NeonAlley/Street`에 있다. 기존 `CityPeaceful` 스프라이트를 이용한 소품 17개는 `Ground > Street Props`에 있으며 배경 정렬과 충돌 없는 장식으로 설정했다.
- 기존 `RepeatingGround`가 같은 바닥 배치를 계속 이어 붙인다. 반복 경계의 도로 폭과 연석 위치를 맞췄고, 소품은 시작 지역의 고정 좌표에 두었다. 시작 상태 `main` / `4b4778d2`의 사용자 변경과 작업 중 추가된 발표자료 기록을 보존했다.
- 정적 검사 6항목 통과. Unity 6000.5.0f1 분리 프로젝트에 실제 씬에서 추출한 Ground를 임포트해 2,590칸, 타일 55종, 소품 17개를 확인했다. 기존 `RepeatingGround`의 카메라 위치 6곳에서 화면 내 타일이 채워지고 멀어진 타일이 지워졌다. 임시 기본 스프라이트 머티리얼로 렌더링해 횡단보도 줄과 타일 경계 이음새를 보정한 결과를 확인했다. 원본 MainScene PlayMode 실행 0회, 원본 전체 컴파일·보스전 가독성·Android 미확인. 로컬 검사와 렌더는 `.utmp/neon-street`에 있다.
- 직접 확인은 Unity 임포트 완료 → `Tools > Play From Title` 해제 → `MainScene` → `Play` → `Game` 순이다. 시작 위치에서 위쪽 정류장과 오른쪽 횡단보도를 보고, 가로·세로로 이동해 타일 경계에서 도로와 인도가 이어지는지 확인한다. 보스 공격 범위가 바닥 위에서 또렷한지도 확인한다. 분홍색 바닥은 `Ground > Ground`의 Tilemap Renderer 머티리얼, 빈 바닥은 Console 첫 오류와 `RepeatingGround`의 World Camera, 누락된 소품은 `Ground > Street Props`의 Sprite 참조를 확인한다.
- 다음은 원본 MainScene에서 이동과 보스 교전, 실제 해상도별 가독성 확인이다.

## 2026-11-18 발표자료 전체 디자인 정리

- `Document/1팀 Sozome 발표자료 - 디자인 개선본.pptx` 27장. 전체를 짙은 남색 배경, 분홍 강조색, 동일 제목·본문·여백 규격으로 재작성했다. 보스 이미지는 왼쪽, 패턴은 오른쪽, 구현 상태는 하단으로 통일했다. 장문의 설명은 핵심 문장으로 줄이고 원래 발표자 메모를 유지했다. 소울류 보스 공방, 후속 보스 3종과 구현 예정, 성장·스토리·개발 계획을 포함한다.
- PPTX 구조·레이아웃 검사와 PowerPoint 렌더링으로 확인했다. Unity 테스트 0개, 게임 실행 미실행. 시작 시 사용자의 MainScene, 타일 리소스, 셰이더·프로젝트 설정 변경을 확인했다.
- 확인 순서: PowerPoint `슬라이드 쇼 > 처음부터` → 4장 게임 방향 → 8~13장 보스전 → 24~25장 개발 계획 → 26장 시연 메모. 모든 페이지가 같은 배경·제목 규격으로 보여야 한다. 구 양식이 보이면 파일명의 `디자인 개선본`을 확인한다. 라이브 시연은 기존 MainScene 리허설 순서를 따른다.

## 2026-11-18 시연 발표자료 보스 기획 보강

- `Document/1팀 Sozome 발표자료 - 보스 기획 보강본.pptx` 27장. 소울류 보스 공방을 핵심 전투로 두고, 뱀파이어 서바이버즈 계열 웨이브와 카드 성장을 보스전 준비로 설명했다. 야수 좀비 전조·패링/대시·반격을 먼저 소개한 다음, 독성 좀비·좀비 군주·좀비 슬라임의 보스별 패턴을 프로젝트 스프라이트와 함께 한 장씩 배치했다.
- 보스 3종의 기획은 `Document/Zomso_Monster_기획서.pptx` 18~20장을 참고했다. 군주 소환·투사체와 슬라임 추적·접촉 피해는 별도 프리팹 구현 범위다. 모두 MainScene 6회차 정규 일정에는 미연결이다. 독성 좀비와 각 후속 패턴은 구현 예정으로 표시했다. 보스 통합 및 최종 결과, 성장·융합, 스토리·엔딩, Android 확인 과제를 적고 등장 회차·수치·히든 보스 조건은 미정으로 남겼다.
- 검증: PPTX 27장 패키지·슬라이드 크기 검사와 PowerPoint 렌더링. 이번 변경은 발표자료와 인수인계만 대상이며 Unity 컴파일·Play·Android 미실행, Unity 테스트 0개. 시작 시 확인한 사용자 변경과 열려 있던 21장 시연본은 보존했다.
- 다음 확인: 11~13번 `구현 예정`, 24~25번 후속 개발 및 26번 시연 메모를 확인한다. 라이브 시연은 `Tools > Play From Title` 해제 → `MainScene` Play → `CombatPopupController`의 `테스트/경험치 13 획득` → 카드 선택 → `Boss Encounter`의 `다음 보스 즉시 소환` 순이다. 보스 등장 시 진행 시계는 멈추고 이동·전투가 이어져야 한다. 소환 실패 시 열린 팝업과 Console 첫 오류를 확인한다.

## 2026-11-18 1팀 프로토타입 시연 발표자료

- `Document/1팀 Sozome 발표자료 - 시연본.pptx` 21장. 원본 팀 PPT의 표지, 기본 양식, 일정표와 전투 화면을 사용했다. 임동진·김기웅 개인 발표자료, 기획서, MainScene 및 런타임 코드에서 확인한 팀 역할, 조작·성장, 일반 웨이브와 야수 좀비, 부활·결과, 다음 개발 과제를 반영했다. 각 슬라이드에 발표자 메모를 추가했다.
- 현재 MainScene의 보스 일정은 3~18분 6회이고, 모두 야수 좀비 계열 프리팹이다. 다른 보스 후보, 전투 중 스킬 융합 발동, 최종 회차 이후 결과 연결은 시연에서 완료로 안내하지 않는다. 부활과 게임 오버 이미지는 `tools/RevivePopupValidation` 미리보기를 사용했다.
- 검증: PPTX 패키지와 21장 순서·화면 크기를 검사했고 PowerPoint에서 렌더링을 확인했다. 시작 `main` / `4b4778d2`, 기존 미추적 팀 초안 보존. 임시 프로젝트의 Unity 6000.5.0f1 실행은 라이선스 권한 확인에서 중단됐다. Unity 컴파일·Play·Android 검증 미실행, Unity 테스트 0개. 원본 씬·프로젝트 설정·게임 코드는 수정하지 않았다.
- 시연 리허설: 20번 발표자 메모 확인 → Unity `Tools > Play From Title` 해제 → `MainScene` Play → 이동·자동 사격 → `CombatPopupController`의 `테스트/경험치 13 획득` → 카드 선택 후 전투 재개 → `Boss Encounter`의 `다음 보스 즉시 소환`. 보스전에는 진행 시계가 멈추고 이동·패링·대시가 가능해야 한다. 소환이 작동하지 않으면 닫히지 않은 팝업과 Console 첫 오류를 확인한다. 라이선스 상태를 먼저 확인한 뒤 리허설을 진행한다.

## 2026-11-18 레벨업 팝업 셔플 코루틴 오류 수정

- 시작 기준은 `main` `b01b1507`이다. 경험치 획득 시 컨트롤러가 비활성 `CombatLevelUpPopup`에 카드 데이터를 준비하는 동안 뷰가 셔플 코루틴을 시작해 Unity 오류가 발생했다.
- `LevelUpSelectionPanel`은 준비한 카드 수를 보관하고 `OnEnable`에서 셔플을 시작한다. 열려 있는 팝업에 이어지는 새 선택지는 즉시 셔플하며, 리롤은 바뀐 카드만 등장한다. 변경 범위는 뷰 코드, PlayMode 회귀 테스트와 인수인계다.
- Unity 6000.5.0f1의 임시 최소 프로젝트에서 해당 UI 소스로 컴파일하고 `LevelUpPopupTests`를 실행했다. 수정 전 1개 실패로 동일 오류를 재현했다. 수정 후 1/1 통과, 실패·생략 0, 종료 코드 0이다. 전투 시간이 0이어도 셔플 종료 후 카드와 리롤이 활성화되고 선택 콜백이 호출되는 것을 확인했다.
- 직접 확인 순서는 Play 종료 및 컴파일 완료 → `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy의 `CombatUI`에서 `CombatPopupController` 컴포넌트 메뉴 `테스트/경험치 13 획득`이다. 셔플 후 리롤과 카드 선택이 되고 선택 후 전투가 재개되어야 한다. `테스트/경험치 30 획득 (연속 레벨업)`으로 두 번째 선택지에도 셔플이 시작되는지 확인한다. 이상 시 Console의 첫 오류와 Hierarchy의 `CombatLevelUpPopup` 활성 상태를 확인한다.
- 다음 검증은 실제 `MainScene`의 경험치 아이템 획득·연속 레벨업·리롤 및 원격을 끈 Android 로컬 APK 패키징이다. 전체 프로젝트 테스트, 실제 씬 플레이와 Android 빌드는 이번 검증 범위 밖이다.

## 2026-11-18 Test와 원격 리소스 브랜치를 main에 통합

- 통합 기준 main 4b4778d2, Test 5fe54e5f, adressable-resources-loading 702db357. MainScene의 bulletSpeed는 사용자 확인대로 8, Use Remote Content는 꺼짐(0)이다.
- Test의 보스 패턴·방어·카드 연출과 main의 햅틱·스킬 융합을 함께 반영했다. 셔플 중에는 카드 등장 연출이 위치를 덮어쓰지 않으며 리롤은 바뀐 카드만 등장 연출한다. MainScene 외 씬과 Test의 임시 복구 씬은 통합 범위에서 제외했다. 충돌한 TMP 폰트는 Test의 일관된 아틀라스 전체를 사용했다.
- 통합본에서 .NET 콘솔 검증 8개 묶음 143/143 통과. MainScene 오브젝트 ID·새로 끊긴 로컬 참조·탄속·로컬 모드와 이전 에셋 네 개 및 meta가 기존 main과 동일한지 확인했다. Unity 컴파일·Play·APK 빌드는 이번에 실행하지 않았다.
- 다음 확인: Tools > Remote Content > Settings에서 Use Remote Content 꺼짐 확인 → MainScene에서 Tools > Play From Title 켜고 Play → 타이틀 시작 → 로비 → 전투. 다운로드 창 없이 진입하고 수살 아이콘·효과와 기본탄을 확인한다. 레벨업 카드 선택/리롤과 보스 패링·가드도 확인한다. 이상 시 Console 첫 오류와 MainScene 직렬화 참조, SkillPilot 에셋을 확인한다. 이후 원격을 끈 Android 로컬 APK 패키징을 확인한다.

## 2026-11-17 작업 트리 커밋·푸시

- `main` `415c0f21`을 `origin/main`에 푸시했다. 이전 커밋은 `6e62a5e`. 메시지: 보스 모션과 한 판 전투 흐름을 현재 기준으로 맞춘다. 1456 files.
- 포함: 비스트 달리기·이동·돌진·할퀴기·양손 모션과 선명도, 스킬 아이콘 76종, 부활·게임 오버 팝업, 기존 UI만 1.3배, 패링·가드·피격·직접 공격 햅틱, 스킬 융합(액티브 만렙+해당 패시브)과 보유 패시브 설명, 레벨업 셔플·인벤토리 닫힘·범위 시작점·보스 피격, 관련 기획서·표.
- 커밋에서 제외해 작업 트리에 남김: `Document/~$스킬 별 UI.pptx`(오피스 잠금 파일), `Assets/layout1.wlt`(에디터 창 배치). 내용 해시가 `6e62a5e`와 같은 ProjectSettings·URP·올인원 셰이더는 변경이 없어 빠졌다.
- 이 커밋 자체의 Unity 컴파일·Play는 실행하지 않았다. 항목별 검증 한계는 아래 기록을 본다.
- 다음 수정 우선순위: 돌진 잔여조각 → Move 반복 박자 → Run West 외형/NE방향 유지. 승인된 Run 모션을 전면 재생성하지 말 것.

## 2026-11-17 비스트 부자연스러운 모션 점검(수정 없음)

- 요청은 확인. 런타임 PNG/meta/클립/코드는 수정하지 않고 현재 연속프레임8시트와 클립73개 키 시각을 점검했다. 상세 근거/프레임/확인절차는 tools/BeastClarity/motion-audit/README.md, 시트와 measurements.json. 재현 도구 audit-motion.mjs.
- 우선 항목: Body-charge South0/SE0 등 몸과 떨어진 상단 이미지 조각; BossWalk8방향 마지막7번 자세0.1667초 유지(다른 프레임0.0833초); Run West만 구외형; Run NE2/6에서 가슴이 더 드러나는 시점 변화. 시각적 끊김 체감은 실제 재생 미확인.
- 추가 후보: Move N/S 팔 움직임 부족, SwipeBoth SE/SW6→7 손 위치 큰 변화. 일반Swipe3번0.4167초 hold는 의도한 준비일 수 있어 오류로 확정하지 않음. 현재 코드 원형피해는 재생 직후 직접 호출하므로 과거 기록의 마지막프레임 피해 설명을 현재 동작으로 간주하지 않는다.
- 이번 자동 모션품질 테스트0개, Unity컴파일/Play/영상재생 미실행. 정적 시트 육안/키 시각 확인을 재생검증으로 주장하지 않음. 앞선577통과는 알파/크기/참조 검사이며 Body-charge 잔여조각을 탐지하지 못했음.
- 직접 확인: Animation BossWalk_South7→0 → BossRun_NE1→2→3/5→6→7 → West/East외형 → body-charge_South0. Tools > Play From Title 해제 후 MainScene 추격/방향전환/돌진/공격 확인. 정상은 일정한 걷기 박자·방향·체형 및 분리된 조각 없음. 다른 그림은 Reimport/Sprite참조/Console첫오류 확인.
- 다음 수정 우선순위: 돌진 잔여조각 → Move 반복 박자 → Run West 외형/NE방향 유지. 승인된 Run 모션을 전면 재생성하지 말 것.


## 2026-11-17 비스트 보스 나머지 모션 전체 선명도

- 사용자 요청: 다른 부분도 가능한 전부 선명하게. 비스트 폴더 PNG577개 점검. 기존 소스에서 Run64/Body-charge88/Swipe64+FrameSources24/SwipeBoth128 =368 PNG를 두 배 해상도로 직접 재추출. 새 이미지 생성 없음. Run identity-v3와 현재 SwipeBoth East 원본, SW 반전 관계, Swipe North6 정리 패치 유지.
- 264 또는352px 및 PPU200/Rect변경으로 기존 월드캔버스 크기 유지. 픽셀 반올림에 따른 미세 윤곽 차이는 존재. 전체577개 PNG의 압축을 None으로 통일(추가145개 설정 변경). Move64 포함 나머지209 PNG는 원본 바이트 유지. 더 큰 소스 없는 Idle/rotations/Sprint/Swipe-left 등은 압축 손실만 제거. 원본 묘사 한계는 남으며 메모리 증가/기기 측정 미실행.
- 실행검증 tools/BeastClarity/validate.mjs: PNG577/577 검사 통과, 재추출368의 규격/알파/외곽, 월드크기, meta허용필드외 동일. 다른209PNG/PNG·meta외226파일 바이트동일. 클립/이벤트 변경 없음. comparison.png 육안 확인. Unity 컴파일/Play/Android 미실행.
- 현재 공통 재생성 tools/BeastClarity/bake.mjs. Run/Charge/Swipe/SwipeBoth 기존 bake.mjs는 이 파이프라인으로 연결하여 낮은 PNG와 PPU200이 섞이지 않게 함. 이전 구현 bake-before-clarity.mjs는 기록용. Move 고해상도 도구는 별도 유지. 원본/검증/대상 목록/비교/상세 설명은 tools/BeastClarity. 시작 main/6e62a5e 및 사용자 변경 보존, 씬/프리팹 변경 없음. 시작백업 .utmp/beast-clarity/before.
- 직접 확인: Play 종료 → 임포트 완료 → BossRun/Body-charge/Swipe/SwipeBoth Animation 재생 → Tools > Play From Title 해제 → MainScene 일반추격/돌진/공격. 크기/속도/타격시점은 같고 얼굴·무늬 선명도 증가가 정상. Idle도 압축으로 색이 흐트러지지 않는지 확인. 크기 이상 시 PPU200/Rect264·352, 구 그림/Missing이면 Reimport와 Sprite 참조/Console 첫 오류 확인.
- 다음: MainScene 전환·타격 시각, Android 실기기 시각/메모리 확인.


## 2026-11-17 비스트 Move 선명도 개선

- 직전 Move 뭉개짐 제보에 이어 선명도 개선 요청. Move 64 PNG를 축소 출력본이 아니라 기존 원본 시트에서 직접 220px 칸으로 추출, 22px 여백/264캔버스로 출력. N/S는 gait-source 첫 두 행을 직접 사용하여 보폭 보정 유지. 새 그림 생성이나 모션 재설계 없음. Run/공격/Idle PNG는 수정하지 않았다.
- PPU100→200 및 full Rect132→264로 월드 캔버스1.32/피벗/방향/재생타이밍 유지. Default/Standalone/Android textureCompression을0(None)으로 변경. Point/mipmap off 유지. GUID/internalID 및 나머지 meta 필드 동일 검사. 메모리 사용량 증가하며 기기 측정 미실행.
- 시작 main/6e62a5e, 기존 사용자 변경 보존. .utmp/move-clarity에 이전 PNG/meta와 상태 기록. 현재 생성 진입점 tools/BeastMoveArt/bake.mjs → bake-hires.mjs. 소스/변경이유/비교는 README.md 및 clarity-comparison.png(위 이전/아래 개선).
- 실제 검증 validate-hires.mjs 64/64 통과: 규격/알파/22px여백/압축None/월드크기/클립GUID/허용필드외 meta동일. 같은 표시 크기 비교 이미지 육안 확인, 얼굴/가슴 무늬 디테일 증가. Unity 컴파일/Play/Android 미실행.
- 직접 확인: Play 종료 → 임포트 완료 → move/south/0.png Inspector에서 264px, Point, Compression None, PPU200 확인 → Animation 창 BossWalk_South/East/North 재생 → Tools > Play From Title 해제 → MainScene 보스 일반 추격. 걷기 크기/속도는 유지되고 얼굴·가슴 선이 더 또렷해야 한다. 크기가 달라지면 PPU200/Rect264, 구 이미지면 Reimport 및 Console 첫 오류 확인.
- 다음: 실제 MainScene Walk/Idle/Run 전환과 Android 시각/메모리 확인. 과거 BeastChargeArt/bake 실행 후에는 Move bake를 마지막에 재실행해야 N/S 저해상도 덮어쓰기를 방지한다.


## 2026-11-17 Run 모션 유지 기준으로 원본 캐릭터 외형 보정

- 사용자: 현재 모션은 좋지만 캐릭터가 바뀜. 첨부한 Idle/rotations의 south/south-east/east/north/north-east를 외형 기준으로 사용했다. v2 모션 시트를 편집 대상으로 built-in imagegen으로 6방향 시트 제작, SW는 기존처럼 SE 반전. 두꺼운 상체/팔, 짧은 다리, 괴물 얼굴, 붉은 가슴·등 무늬, 어깨·무릎 상처/짙은 바지를 원본에 맞추는 보정. 생성 편집이라 프레임별 관절 픽셀 완전 동일은 아니다.
- run 56 PNG 교체. 이번 시작 대비 meta 64/64 및 West PNG 8/8 SHA256 동일 확인. 8프레임 순서·12fps·클립·게임 로직·씬·프리팹 변경 없음. 시작 main/6e62a5e, 기존 사용자 변경 보존. .utmp/run-identity에 시작 상태/PNG 백업.
- tools/BeastRunArt의 *-identity-v3.png, prompts-v3.md, bake-v3.mjs, contact-v3.png 및 GIF가 현재 산출물. bake.mjs는 v3로 연결. v2는 과거 기록으로 남김.
- 실행 검증: validate-v2.mjs 64/64 통과(현재 PNG 규격/고유 그림/알파/여백/클립 참조/12fps/loop). 이번 전후 해시 비교 56 PNG 변경/64 meta 동일/West8 동일. 출력 contact sheet 육안 확인. 최초 SW PNG 쓰기 오류 후 재시도 로직 추가, 전체 재출력 성공. Unity 컴파일/Play 및 GIF 실제 재생 관찰 미실행.
- 직접 확인: Unity 임포트 완료 → Animation 창 BossRun_South/East/North/대각선 재생. 원본 rotations와 얼굴·두꺼운 체형·가슴/등 붉은 무늬를 비교하고 기존 팔 교대/발 디딤이 유지되는지 확인한다. Tools > Play From Title 해제 → MainScene → 2페이즈 돌진에서 Idle/Run 외형 연결 확인. 구 그림이면 run 폴더 Reimport 및 Console 첫 오류/클립 Sprite 참조 확인.
- 다음: 실제 MainScene에서 외형 일치와 승인한 모션 유지 체감 확인.


## 2026-11-17 Run 방향별 자세와 팔 교대 보정

- 요청: East 쏠림, South/North 팔 움직임 부족, 대각선 중간 끊김. 기존 원본/실제 N/S 보정 PNG와 12fps 8프레임 클립을 확인하고 built-in imagegen으로 방향별 4×2 시트를 다시 제작했다. 초반 통합 시트 2개는 미적용. 소스/정확한 프롬프트/현재 bake/미리보기는 tools/BeastRunArt에 보존.
- East 기울기 완화 자세, N/S 가슴~골반 팔 교대, 대각선 고정 방향 자세로 교체. 골반 중심 x66 정렬, 방향 내 배율 고정, 기본 바닥 y116, 체공 3/7프레임 2px 상승. SW 생성이 오른쪽을 향하여 해당 시트를 SE에 사용하고 SW에는 좌우 반전. 전체 캐릭터가 재생성되어 팔 이외의 픽셀도 달라졌다.
- run PNG 56장 교체. West 8장/64개 meta/GUID/internalID/클립/12fps/반복길이/로직 유지. 시작 main/6e62a5e 및 다수 사용자 변경 보존. 씬/프리팹 저장 없음. 작업 전 기록/백업 .utmp/run-feedback. 기존 bake는 v2 진입점으로 바꾸어 이전 gait override가 재적용되지 않게 했다.
- 실제 검사: validate-v2.mjs 64/64 통과(규격, 고유그림, binary alpha, 여백, 클립 참조/12fps/loop, 작업 전 meta/West 바이트 동일). 출력 contact sheet 육안 확인. Unity 컴파일/EditMode/Play 및 GIF 재생 관찰 미실행. 모션 자연스러움까지 자동 검증했다고 간주하지 않는다.
- 직접 확인: Play 종료 → Unity 임포트 완료 → Animation 창 BossRun_East/South/North 및 대각선 4개를 Samples12로 반복 재생. East 몸 중심/기울기, N/S 양팔 교대, 대각선 3→4와 7→0 연결을 확인한다. Tools > Play From Title 해제 → MainScene Play → 2페이즈 원거리 돌진으로 Run/Idle 크기 및 발 위치 전환 확인. 구 이미지면 run 폴더 Reimport, Console 첫 오류와 Sprite 참조 확인.
- 다음: 실제 MainScene 반복 모션 체감과 Idle 연결 검증. 남아 있는 시각적 불연속은 해당 방향/프레임을 기준으로 추가 보정한다.


## 2026-11-17 SwipeBoth East 앞팔 고정/끝 자세 튐 수정

- 사용자 East 이상 지적. 실제 출력 16장 비교에서 앞팔 고정, 뒤팔 머리 위 들기 반복, 14번에서 팔이 갑자기 하강하는 문제 확인. built-in imagegen으로 East 4×4 시트를 다시 생성하고 East PNG16장만 교체했다. 오른쪽 전방으로 팔을 뻗어 하강→회수하는 자세로 수정. 이펙트 없음. 소스/프롬프트/미리보기는 tools/BeastSwipeBothArt/README.md 및 east-contact.png, east-preview.gif, east-slow.gif.
- bake.mjs에 단일 방향 인자를 추가. 다른 방향 PNG와 클립은 재저장하지 않는다. 시작 상태 main/6e62a5e 및 다수 사용자 변경 보존, 씬/프리팹 변경 없음. 백업 .utmp/beast-east-fix.
- 실제 검증: 변경 전후 SHA256 비교로 런타임 East PNG16장만 변경, 모든 meta/모든 클립/다른 방향 동일. 기존 정적 검사 재실행 128/128프레임 및 8/8클립 통과. 출력 contact sheet 16자세 확인. Unity컴파일/EditMode/Play 및 GIF재생 관찰은 미실행.
- 직접 확인: 임포트 완료 후 BossSwipeBoth_East를 Animation 창에서 Samples24로 재생 → Tools > Play From Title 해제 후 MainScene에서 보스가 오른쪽을 보고 공격하도록 확인. 앞팔이 전방을 긁고 회수되며 끝에서 아래로 갑자기 꺾이지 않는지 확인. 구 이미지면 East PNG Reimport 및 Console 첫 오류 확인. 다음 검증은 실제 Play에서 동작 가독성/Idle 연결.

## 2026-11-17 기획서에 스킬 융합 조건 반영

- 요청: 바꾼 스킬 융합 규칙을 기획서에 넣고 고친다.
- `Document/SBSAcademy_Team01_기획서.docx` 4.3.2 시너지 조합. 스킬 융합은 액티브 만렙(MaxLevel)과 해당 패시브 카드 획득(Acquire)이다. 태양 검(10007)은 화염 강타(10003) 만렙과 화염 강타 패시브다. 플레어 탄환은 재료가 아니다. 슬롯 통합·고유 판정·계수 상승의 기존 문장은 남기고, 패시브 카드의 슬롯 점유는 미정으로 적었다. 유물·증강 융합 표는 유지한다고 적었다. 개정 이력 26.11.17을 추가했다. 작성자 칸은 비웠다.
- `Document/Zomso_Skill_기획서.docx`에 용어, 레어도 표 다음의 스킬 융합 절, 테스트 표 다음의 확인 문장, 개정 이력 26.11.17을 넣었다. 전투 중 융합 발동은 아직 연결하지 않았다고 적었다.
- 검증: 두 문서 XML을 다시 읽어 위 문장이 해당 위치에 있는지 확인했다. Unity·Play는 실행하지 않았다.
- 직접 확인: 두 기획서가 열려 있었다면 저장하지 말고 닫은 뒤 다시 연다. 본 기획서는 4.3.2, 스킬 기획서는 용어 정의와 레어도 표 다음을 본다. 예전 문장 “두 가지 이상의 스킬, 유물, 또는 증강”이 스킬 조건으로 남아 있으면 저장 전 파일이다.
- 다음: 전투에서 융합이 실제로 일어나게 할지는 아직 정하지 않았다.

## 2026-11-17 SwipeBoth 16프레임/24fps 및 발 기준 정렬

- 사용자 '장수를 늘려도 되니까 좀 자연스럽게' 요청. 기존8장을 방향별16장으로 확대. imagegen으로 방향별4×4 시트8개를 따로 제작해 중간 팔꿈치/손목, 반대팔 전환, 후속 회수 추가. 이펙트 없음. SW 생성안은 정면에 가까워 최종 SW는 SE 시트를 좌우 반전했다. 다른7방향은 각 시트. 소스/프롬프트 요지는 tools/BeastSwipeBothArt/README.md.
- 배치: 176×176, 방향 내 배율 고정, 발 중심x88/바닥y148. 긴 팔이 여백에 닿는 최초 배치는 에셋 출력 전 거절하고, 방향 전체 최대 폭을 반영해128장 안전 여백을 확보했다. 복제 프레임으로 수를 늘리지 않았다. bake는 이전8장/효과 소스를 읽지 않는다.
- 8클립 12→24fps, 고유Sprite8→16. 총길이0.6666667초, 14번 키와 AreaDamage이벤트0.5833333초, 종료/비반복/피해 횟수/수치 유지. 기존0~7 PNG64장 meta/GUID보존, 8~15 PNG64장+meta신규. 다른 모션·씬·프리팹 변경 없음.
- 실제 검증: 이전 클립8개가 모두8Sprite였음을 확인. 수정 후128/128 고유그림·규격·binary alpha·여백·바닥y148·키GUID/internalID일치 통과. 클립8/8은16Sprite/24fps이며 이벤트/설정블록은 이전과 동일. 기존64meta바이트동일, 신규64GUID는 Assets전체에서 각각1회. 대상 diff공백검사 통과. GUID검색 최초0건은 CRLF끝줄정규식 문제였으며 수정한 검색64/64확인. Unity회귀테스트 SwipeBothHasSixteenFramesWithoutChangingDamageTiming 추가했지만 Unity컴파일/EditMode/실제Play 미실행. 일반/느린GIF 생성, 시트/출력첫프레임 확인만 수행했으며 실제GIF재생 관찰 미실행.
- 백업 `.utmp/beast-smooth/before`, `clips-before`. 다른 작업(스킬퓨전 등)/Handoff기록 유지.
- 직접 확인: Play종료→임포트/컴파일완료→BossSwipeBoth_South의 Animation Samples24, 0~15프레임 재생. 다른7방향도 중간 손이 튀거나 발이 흔들리는지 확인. preview.gif 위 N/NE/E/SE 아래 S/SW/W/NW, preview-slow.gif는 점검용.
- Tools>Play From Title해제→MainScene원형공격. 약0.583초 두번째rake피해/약0.667초종료 유지, Idle전환의 크기/발위치 확인. Missing이면 새8~15PNG/meta임포트, 클립키참조, Console첫오류 확인. 다음은 실제Play 공격가독성/전환검증.

## 2026-11-17 부활 아이콘 지팡이 상위 티어 외형

- 요청: 기존 지팡이에서 상위 티어로 진화한 느낌의 비주얼. built-in image_gen으로 금빛 네 갈래 별 확대/면 분할, 각진 은빛 테두리, 보라색 그립, 금속 고리와 은빛 끝장식을 추가했다. 하트/리본/분홍 장식 없이 날개·후광의 디자인과 배치 유지.
- 적용: `Assets/Resources/UI/ReviveAngel.png` 1774×887 투명 RGBA. meta/GUID·RunEndPopup.cs SHA-256은 시작과 동일. 부활 아이콘 외 실제 플레이어 스프라이트/게임 등급/수치/씬·프리팹은 변경하지 않았다. 기존 다른 작업 보존. 프롬프트·미리보기는 `tools/RevivePopupValidation`.
- 이번 검증: 별도 Unity 프로젝트 컴파일/PlayMode **4/4 통과**(upgraded-wand.xml). 투명 알파·규격·meta/UI 코드 불변 및 실제 uGUI 1600×900 렌더 육안 확인. 원본 MainScene Play·Android 미실행.
- 직접 확인: Unity 임포트 완료 → MainScene Play → GameManager 컴포넌트 메뉴 `테스트/사망 후 부활 팝업 (Play 중)`. 중앙 지팡이가 더 큰 금빛 별과 은빛 테두리/끝장식을 가진 모습이어야 한다. 이전 작은 별이면 ReviveAngel.png Reimport 후 Play 재시작, Console 첫 오류 확인. 다음은 실제 전투 배경에서 아이콘 크기와 톤 확인.

## 2026-11-17 스킬 퓨전은 액티브 만렙과 해당 패시브 카드

- 요청: 스킬 퓨전을 액티브 만렙 + 액티브 만렙에서, 액티브 만렙 + 해당 패시브 카드 획득으로 바꾼다. 표와 데이터를 모두 바꾼다.
- 표: `Document/SkillDatatable.xlsx`의 `FusionSkilltable`. 재료 스킬 A/B 열을 액티브(만렙)와 패시브 카드로 바꿨다. 조건 열은 `MaxLevel`, `Acquire`다. `Column_Description` 29~32행에 키 설명을 넣었다.
- 데이터: 태양 검(10007)은 화염 강타(10003) 만렙과 화염 강타 패시브 카드(같은 10003, 이름 `화염 강타 패시브`) 획득이다. 예전 두 번째 액티브인 플레어 탄환(10006)은 퓨전 재료에서 뺐다. 플레어 탄환 스킬 자체는 그대로다. 만렙 숫자 7은 새로 정하지 않았고, 조건 값만 `MaxLevel`이다.
- 배포: `Assets/Resources/Data/CombatSkillTable.json`의 `fusions` 1건. 변환기가 같은 시트를 읽는다. 전투 중 융합 발동은 이번 범위가 아니다.
- 그대로 둔 표: `Strengthentable.xlsx`의 증강 퓨전(불타버린 추방자)과 유물 퓨전(봉황의 깃)은 액티브 두 장이 아니라서 바꾸지 않았다.
- 검증(이번 변경에 실제 실행): `CombatSkillTableValidation` **33/34**. 새 검사 `fusion is the active at max level plus that skill's passive card`는 통과했다. 실패 1개는 `shipped JSON keeps combat values and blank passive columns`로, 10001 아이콘이 빈 칸이길 기대하는 기존 검사이며 이번 퓨전과 무관하다. Unity 컴파일·Play는 실행하지 않았다.
- 직접 확인: 엑셀이 `Document/SkillDatatable.xlsx`를 열고 있었다면 저장하지 말고 닫은 뒤 다시 연다. `FusionSkilltable` 3행은 태양 검 / 화염 강타 10003 / 화염 강타 패시브 10003 / MaxLevel / Acquire다. 플레어 탄환은 이 행에 없다.
- Play 종료 → Unity 임포트 후 `Tools > Parse Combat Skill Table`. Console에 `전투 스킬 76개, 등급 7개, 퓨전 1개`가 보여야 한다. `Assets/Resources/Data/CombatSkillTable.json`의 `fusions`도 같은 값이다. 전투 중에 태양 검으로 합쳐지지는 않는다.
- 이상 시: Console 첫 오류, 엑셀 G3 수식 `=E3`, JSON `PassiveCardId` 10003. 예전 두 액티브가 보이면 엑셀이 저장 전 복사본을 연 것이다.
- 다음: 전투에서 만렙과 패시브 카드 획득을 실제 융합으로 연결할지는 아직 정하지 않았다. GiungScene·Android 검증 제외.

## 2026-11-17 패링·가드·피격·직접 공격 햅틱

- 요청: 패링과 비슷한 타격 순간에 햅틱을 넣는다.
- 이미 있던 패링 성공 진동(약 40ms)은 유지한다. 가드를 누르고만 있는 동안에는 여전히 울리지 않는다. 가드 중에 공격이 막힌 순간에만 짧은 진동이 난다.
- 추가: 플레이어 체력이 실제로 깎일 때(사망 타격 포함). 보호막이 피해를 전부 흡수해 체력이 그대로면 울리지 않는다. 직접 누른 약공격·강공격이 적에게 들어가 체력을 깎을 때. 보유 자동 발사와 대시는 울리지 않는다.
- 세기: 패링이 가장 강하고, 피격, 가드 막기, 공격 적중 순이다. 가드와 적중은 직전 진동 뒤 90ms가 지나야 다시 울린다. 한 번에 여러 명이 맞아도 그 간격 안에서는 한 번이다. 패링과 피격은 그 간격을 무시하고 울린 뒤, 이어지는 가벼운 진동을 90ms 미룬다.
- 기기: 에디터와 PC에서는 재생하지 않는다. 안드로이드는 기존 `VIBRATE` 권한(`ParryHaptics.androidlib`)을 그대로 쓴다. 짧은 클릭을 지원하는 기기(API 30+)는 패링·가드·적중에 그 효과를 쓰고, 아니면 길이 진동이다. 피격은 길이 진동이다. iOS는 `Assets/Plugins/iOS/ImpactHaptics.mm`의 짧은 임팩트다. 예전의 긴 `Handheld.Vibrate`는 쓰지 않는다.
- 씬·프리팹·전투 수치·판정은 바꾸지 않았다. 다른 진행 중 작업은 보존했다.
- 검증: `tools/HapticValidation` **6/6 통과**. `RunCompile.ps1` 7개 어셈블리 컴파일 exit 0. Unity Play·Android/iOS 기기는 실행하지 않았다.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene** Play. 에디터에서는 진동이 느껴지지 않는 것이 정상이다.
  1) 안드로이드 또는 iOS 기기에 빌드한 뒤, 적 공격 순간에 패링이 성공하면 짧은 강한 진동.
  2) 가드를 유지해도 가만히 있으면 진동이 없고, 그 상태로 공격을 막으면 패링보다 약한 진동이 한 번 난다.
  3) 공격을 맞아 체력이 줄면 중간 세기. 체력이 안 줄면(무적, 대시, 보호막이 전부 막음) 그 진동은 없다.
  4) 약공격·강공격 버튼을 눌러 적이 맞으면 가벼운 진동. 보유만 해서 자동으로 나가는 공격에는 없다.
- 이상 시: Console 첫 오류, 안드로이드 진동 권한, iOS에서 `ImpactHaptics.mm`가 iOS 플러그인으로 임포트됐는지. 빌드가 androidlib 때문에 실패하면 `ParryHaptics.androidlib`을 먼저 확인한다.
- 다음: 기기에서 네 가지 세기가 구분되는지 확인한다. 너무 잦거나 약하면 간격과 길이만 조정한다.

## 2026-11-17 글자 1.3배는 기존 UI에만 고정

- 요청: 보스 등장 이름처럼 나중에 넣은 UI까지 전역 1.3배에 밀려 커진다. 새 UI를 넣을 때마다 빠지게 하지 말고, 기존 UI만 큰 상태가 유지되게 한다.
- 변경: 씬 로드 때 모든 TMP를 키우던 `UiFontScaleBootstrap`을 제거했다. 11월 12일 배율 이전에 있던 TMP는 저장 크기에 1.3을 곱해 두었다. 대상은 MainScene의 기존 글자, LobbyScene, LoadScene, `CombatUI` 프리팹이다. `BossName` 62와 타이머 `Digits` 46은 곱하지 않았다. 타이머에 붙였던 `UiFontScaleExempt`도 제거했다. HP/MP 숫자, 상태창, 전략 횟수, 대시 쿨타임처럼 코드로 만들던 글자는 기존 `UiFontScale.Size`를 유지한다. 새로 씬에 넣는 TMP는 지정한 fontSize 그대로다. GiungScene 파일은 수정하지 않았다.
- 검증: Unity 컴파일·Play·자동 테스트는 이번 변경에서 실행하지 않았다.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene**.
  1) `BossName` Font Size는 62다. Play 후 보스가 나올 때도 62이고 약 80으로 커지지 않는다.
  2) `Canvas > Timer > Digits`는 46이고 Play에서도 46이다.
  3) 쿨타임 숫자처럼 예전 HUD 글자는 Inspector에 이미 1.3배가 들어가 있고, Play에서도 그 크기다.
  4) 새 TMP를 만들고 Font Size를 40으로 두면 Play에서도 40이다.
- 이상 시: Console 첫 오류, `BossName` 62, `Digits` 46. 예전 글자가 갑자기 작으면 해당 TMP의 Font Size가 1.3배 값인지 확인한다.
- 다음: MainScene Play에서 보스 이름과 타이머, 기존 HUD 글자 크기를 비교한다.

## 2026-11-17 Swipe-both 교차 이펙트 제거·MVC식 좌우 교대 액션

- 최종 사용자 명시: '교차 이펙트는 넣지 말고, Marvel Vs Capcom 의 울버린처럼 교차 액션'. 앞서 넣은 밝은 X자/발톱 궤적은 전부 폐기한다. 향후 이 모션에 효과선을 임의로 다시 넣지 않는다.
- 참고: Fighters Generation `https://www.fightersgeneration.com/characters4/wolverine-a3.html`의 wolvie-bb.gif 5프레임/60ms 및 wolvie-berserker.gif 프레임을 실제 추출해 자세를 확인했다. 한 팔이 내려긁는 동안 반대쪽 어깨가 다음 공격을 준비하는 비대칭 교대를 기존 좀비에 적용했다. 원작 애니메이션의 완전 재현은 아니며 참고해 생성한 동작이다.
- 최종 그림: imagegen `mvc-action-source.png` 및 별도 북쪽 `mvc-north-source.png`로 64장 교체. 한쪽 손 높게/반대 손 낮게, 어깨 회전과 대각선 rake를 번갈아 표현. 흰 궤적·X표시·붉은 오라·잔상 없음. 최초 북쪽 두 프레임이 셀 경계에 닿아 출력 전 검사가 실패했고, 에셋 적용 없이 북쪽 행을 다시 생성한 뒤 최종 통과했다.
- 제작: `tools/BeastSwipeBothArt/bake.mjs`는 위 두 소스만 사용. 이전 효과 포함 source들은 실행 입력에서 제외. 176×176/binary alpha/여백16px, 기존 meta64장 SHA-256 동일. 모든 프레임 경계를 검사한 뒤 에셋을 출력한다. README는 폐기된 설명을 정리하고 최종 상태 기준으로 다시 썼다. GIF 갱신.
- 검증: 64/64 원본과 다른 고유 그림·크기·alpha·여백·Rect/다른 meta 필드 보존 통과, 최종 셀 경계 통과. 전체 클립/meta146파일 시작과 SHA-256 동일. 공격 시간·피해 이벤트/횟수·게임 판정 변경 없음. 대상 diff 공백 검사 통과. 실제 south/5·south/7 육안 확인. Unity 컴파일·자동 테스트·MainScene Play·GIF 실제 재생 관찰은 미실행.
- 적용 전 백업 `.utmp/beast-mvc/before`, 참고자료는 같은 임시 폴더. 사용자 다른 작업(부활 팝업 등)과 Handoff 기록은 보존했다. 다른 모션·씬·프리팹 변경 없음.
- 직접 확인: Play 종료 → Unity 임포트 → BossSwipeBoth_South/East 미리보기. 팔짱 자세/X자 효과 대신 낮춘 상체에서 좌우 팔이 엇갈려 긁어야 한다. North를 포함한 다른 방향에서도 손 잘림/등 위 손이 없는지 확인. Tools > Play From Title 해제 → MainScene 원형 공격에서 확인. 시각적으로 교대하지만 피해 횟수는 기존 그대로다. 이전 효과가 남으면 swipe-both 폴더 Reimport 및 Console 첫 오류 확인. 별도 런타임 원형 범위/폭발 VFX는 변경하지 않았다. 다음은 실제 모션 가독성/전환 체감 검증이다.

## 2026-11-17 천사 중앙을 플레이어 지팡이로 변경

- 요청: 천사 아이콘 가운데 불을 플레이어가 들고 있는 지팡이로 변경. 실제 Pretty_Magical_Girl/Idle/rotations/south.png를 확대 확인해 금빛 네 갈래 별·연보라색 손잡이를 참고했다. built-in image_gen 편집으로 중앙 불씨를 세운 지팡이로 교체, 은빛 날개·후광 디자인 유지.
- 적용: `Assets/Resources/UI/ReviveAngel.png` 1774×887 RGBA, 투명 배경. 기존 meta/GUID 및 RunEndPopup.cs SHA-256은 시작과 동일. 씬·프리팹·게임 규칙 변경 없음. 최종 프롬프트는 `tools/RevivePopupValidation/README.md`, 실제 uGUI 미리보기는 같은 폴더 preview-revive.png.
- 이번 검증: 별도 Unity 프로젝트 컴파일/PlayMode **4/4 통과**(wand.xml), PNG 투명 알파·규격 및 meta/UI 코드 불변 확인, uGUI 렌더에서 지팡이 육안 확인. 원본 MainScene Play·Android 미실행.
- 직접 확인: Unity 임포트 완료 → MainScene Play → GameManager 메뉴 `테스트/사망 후 부활 팝업 (Play 중)`. 중앙에 금빛 별/보라 손잡이 지팡이, 양옆 은빛 날개가 보여야 한다. 불씨가 남아 있으면 ReviveAngel.png Reimport 후 Play 재시작, Console 첫 오류 확인. 다음은 실제 전투 배경에서 확인.

## 2026-11-17 부활 팝업 공주풍 제거

- 사용자 피드백: 이전 천사/팝업이 너무 공주풍. built-in image_gen으로 하트·보석·리본·분홍색 대신 은빛 날개·후광·청록 불씨의 도트풍 천사를 재제작했다. `Assets/Resources/UI/ReviveAngel.png` 1774×887 RGBA, 투명 알파 및 기존 meta/GUID 유지.
- `RunEndPopup` 3개 창을 남색 바탕·청록 주요 버튼·회청색 보조 버튼·밝은 회색 글자로 변경. 부활/광고 안내/결과 동작과 MainScene/프리팹은 이번에 변경하지 않았다. 다른 진행 중 작업 및 인수인계 항목 보존.
- 이번 검증: 별도 Unity 검증 프로젝트 컴파일 및 PlayMode `RevivePopupTests` **4/4 통과**(restrained.xml). 실제 uGUI 1600×900 렌더로 천사·부활창·게임 오버 글자/버튼 확인. 미리보기 3장은 `tools/RevivePopupValidation/preview-*.png`, 최종 프롬프트는 같은 폴더 README. 실제 MainScene Play/Android 미실행.
- 직접 확인: Unity 임포트 완료 → Tools > Play From Title 해제 → MainScene Play → GameManager 컴포넌트 메뉴 `테스트/사망 후 부활 팝업 (Play 중)`. 은빛 도트 천사와 남색 창이 보여야 하며 예/광고 안내 확인은 부활, 아니요는 같은 남색 게임 오버. 이전 그림이면 ReviveAngel.png Reimport 후 Play 재시작, Console 첫 오류 확인. 다음은 실제 전투 배경에서 색 대비/톤 확인.

## 2026-11-17 액티브 스킬의 보유 패시브 설명

- 요청: 카드 예시처럼 액티브와 같은 행동을 주기로 반복하는 패시브 설명을 엑셀에 구조로 추가한다.
- 구조: `Document/SkillDatatable.xlsx` 약공격·강공격 시트의 AP열. 1행은 `보유 패시브 설명`, 2행 키는 `Passive_Desc`. 기존 AE~AO 열은 옮기지 않았다. `Column_Description` 28행에 같은 키를 적었다.
- 문장: 기본 설명과 같은 행동 앞에 `{Passive_Cooldown}초에 한 번`을 넣었다. 카드에서는 이 토큰이 AH열 초로 바뀐다. 예시 그림의 4초는 목업이고, 불꽃 탄환의 표 값은 3초라 카드에는 `3초에 한 번`으로 나온다. 66개 약·강 스킬을 채웠다.
- 전략 스킬(30000대)은 보유 자동 발사가 없어 패시브 설명을 비웠다. 비어 있으면 카드의 패시브 칸은 숨겨진다.
- 연결: 변환기가 AP열을 `PassiveDescription`으로 읽고, 레벨업 카드의 패시브 칸에 표시한다. 배포 JSON도 같은 문장이다. 피해·쿨타임·판정은 바꾸지 않았다.
- 검증(이번 변경에 실제 실행): `CombatSkillTableValidation` **32/33**. 새 검사 `passive description repeats the active action on the owned interval`과 엑셀·JSON 필드 일치는 통과했다. 실패 1개는 `shipped JSON keeps combat values and blank passive columns`로, 10001 아이콘이 빈 칸이길 기대하는 기존 검사이며 이번 문장과 무관하다. Unity 컴파일·Play는 실행하지 않았다.
- 직접 확인: 엑셀이 열려 있었다면 저장하지 말고 닫은 뒤 다시 연다. 약공격 시트 AP열에서 `불꽃 탄환`은 `불꽃 탄환 1발을 적에게 {Passive_Cooldown}초에 한 번 쏜다.`이다. Play 종료 → Unity 임포트·컴파일 후 Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene** Play → `CombatUI`의 `CombatPopupController` 메뉴 `테스트/원하는 카드 고르기`.
  1) `불꽃 탄환`(10001) 액티브는 기존 피해 문장이고, 패시브는 `불꽃 탄환 1발을 적에게 3초에 한 번 쏜다.`
  2) `불꽃 난사`(10002) 패시브는 `4.5초에 한 번`, `불기둥`(20009)은 `7초에 한 번`이다.
  3) `급속 회복`(30003)처럼 전략 카드에는 패시브 칸이 없다.
- 이상 시: Console 첫 오류, JSON `10001`의 `PassiveDescription`, 엑셀 AP3. 패시브 칸이 비면 Unity가 이전 JSON을 읽은 것이다. Play를 끄고 `Assets/Resources/Data/CombatSkillTable.json`을 Reimport한다.
- 다음: MainScene에서 문장 길이와 줄바꿈을 본다. GiungScene·Android 검증 제외.

## 2026-11-17 레벨업 셔플, 인벤토리 닫힘, 리롤 위치, 범위 시작점, 보스 피격

- 요청: 레벨업 카드가 뜨자마자 눌리는 문제, 인벤토리 창의 버튼이 아닌 곳을 누르면 닫히는 문제, 리롤 횟수가 손에 가려지는 문제, 범위 스킬 시작선, 플레이어 중심 범위의 중심, 보스 피격점.
- 레벨업: 카드가 가운데 더미에서 0.5초(실제 시간) 동안 자리로 퍼진 뒤에만 선택·정보·리롤이 된다. 레벨업은 시간을 멈추므로 `Time.timeScale`과 무관하다. 리롤 총횟수 `리롤 N`은 창 오른쪽 아래에서 제목 오른쪽 위로 옮겼다.
- 인벤토리: 일시정지 상태창의 회색 바깥만 닫는다. 창 안쪽의 빈 곳, 스탯, 슬롯 사이는 닫지 않는다. 뒤로가기와 설정은 그대로다. 레벨업은 카드를 고르기 전에는 바깥을 눌러도 닫히지 않는다.
- 범위: 원·고리·탄환은 플레이어 그림의 정중앙에서 시작한다. 예전처럼 사거리의 35%만큼 조준 방향으로 밀지 않는다. 직선·부채·호는 그 중심에서 그림이 끝나는 선부터 시작한다. 몸 안쪽은 판정에 넣지 않는다. 사거리 숫자와 각도는 바꾸지 않았다.
- 보스: `BeastZombie`와 6·9·12·15·18분 프리팹의 피격 원과 몸통 캡슐을 대기 그림의 불투명 몸에 맞췄다. 피격 원은 중심 (0, 0.01), 반경 0.41. 몸통 캡슐은 중심 (0, 0.01), 크기 0.66×0.88. 예전 원은 반경 0.5로 몸 옆이 비었고, 캡슐은 발 아래에 있었다. 옆을 보는 프레임은 몸이 더 좁아 원이 조금 남을 수 있다. 슬라임·호드 로드는 측정하지 않았다.
- 스킬 레벨 7과 4레벨부터의 특수 강화(투사체·사거리·범위·각도·타격)는 11월 16일 구현이 그대로다. 이번 요청으로 수치를 다시 정하지 않았다.
- 검증: Unity 컴파일·Play·자동 테스트는 실행하지 않았다. 씬 파일은 바꾸지 않았다.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene** Play.
  1) `CombatUI`의 `CombatPopupController` 메뉴 `테스트/경험치 13 획득`. 카드가 가운데서 퍼지는 동안에는 눌리지 않고, 멈춘 뒤에만 고를 수 있다. `리롤 N`은 창 위쪽, 제목 오른쪽에 있다.
  2) 오른쪽 위 일시정지 → 상태창의 스탯·빈 칸·슬롯 사이를 눌러도 창이 닫히지 않는다. 회색 바깥이나 `뒤로가기`만 닫는다.
  3) `테스트/원하는 카드 고르기`에서 `화염 고리`(10014)는 플레이어 그림 한가운데에서 퍼진다. `화염 부채`(10011)·`화염창`(10005)은 몸 바깥에서 조준 방향으로 시작한다.
  4) 같은 메뉴로 `불꽃 탄환`(10001)을 반복해 4번째 카드부터 `투사체` 또는 `사거리`가 뜨는지 본다. 7이면 그 카드는 더 나오지 않는다.
  5) 보스가 나오면 몸통에 맞을 때만 피해가 들어가고, 몸 옆 빈 공간의 예전 큰 원에는 맞지 않는다.
- 이상 시: Console 첫 오류. 카드가 바로 눌리면 `LevelUpSelectionPanel`의 셔플이 도는지. 창 안을 눌러 닫히면 `UI_CombatPopup`이 패널 안쪽을 거르는지. 범위가 몸에 겹치면 `SkillOrigin`. 보스 피격이 예전 크기면 `BeastZombie` 프리팹의 Circle 반경 0.41과 Capsule 0.66×0.88을 확인한다.

## 2026-11-17 부활·게임 오버 팝업 프로토타입

- 요청: 첨부 도안의 사망→부활 선택→거절 시 게임 오버, 예/광고 후 부활, 마법소녀 천사 이미지. 사용자 후속 승인: 광고 SDK는 미정, 광고 없음 안내의 확인 후 부활, HP 100%·부활권 무소모는 프로토타입 전용이다. `Document/SBSAcademy_Team01_기획서.docx`의 부활 후 HP/광고 횟수 미정과 구분한다.
- 구현: MainScene의 기존 `GameManager`가 `RunEndPopup`을 런타임에 생성한다. 기존 씬/프리팹/직렬화 참조 수정 없음. `ReviveOffer` 상태에서 전투 정지, 예→`Player.TryRevive`로 HP/입력/오브젝트 복구, 광고 후 부활→광고 없음→확인→같은 부활, 아니요→Defeat 결과. 결과 예→기존 RestartGame(LoadScene), 아니요→ReturnToTitle. 부활 시 MP/레벨/보유 목록 유지, 사망 OnDisable에서 전략 사용 잔여 횟수가 리셋되지 않게 보완했다.
- 결과: 실제 일반 몬스터 처치 누계(`EnemySpawnDirector.TotalKills`), 보스 전투도 포함한 생존 시간(팝업 정지 제외), 레벨, 유물/증강/스킬 목록. 처치 수는 **일반 몬스터만**이며 보스를 포함한 전체 집계는 아니다. 점수/골드는 미정 표시, 보상 지급 없음. 목록은 세로 스크롤. 부활권 지급·소모/광고 횟수/광고 SDK/유물 자동 부활/부활 무적은 미구현·미정이다.
- 디자인: 아이보리·핑크·라일락 팝업, 배경 입력 차단, safe area 반영. built-in image_gen으로 하트 보석·천사 날개·금빛 헤일로·리본의 투명 PNG 제작. `Assets/Resources/UI/ReviveAngel.png`, 프롬프트/검증 실행기/미리보기는 `tools/RevivePopupValidation`.
- 실제 검증: 최종 `tools/AndroidReadinessValidation/RunCompile.ps1`의 7개 어셈블리 컴파일 exit 0. 별도 짧은 임시 프로젝트에서 Unity 6000.5 PlayMode `RevivePopupTests` **4/4 통과, 실패·생략 0**. 반복 사망/부활, 중복 차단, HP/입력 복구, MP/전략 잔여 횟수, 거절 결과, 광고 안내의 확인 전 정지/확인 후 부활 검사. 실제 uGUI 1600×900 카메라 렌더 3장 육안 확인(검증용 배경이며 실제 MainScene 플레이 화면 아님).
- 초기 검증 복사본의 ScreenCapture 모듈/글꼴 셰이더 누락을 실행기에서 보완했다. 재실행에서 4/4 통과 및 글자 렌더 확인. 최종 XML은 `.utmp/RevivePopup/verified.xml`, 영속 테스트 소스는 `Assets/Tests/PlayMode/SceneFlow/RevivePopupTests.cs`. 원본 MainScene Play, 결과 버튼의 실제 씬 로드, Android/기기는 이번에 검증하지 않았다.
- 상태: 시작 main / 6e62a5e. 보스 그림·스킬 아이콘·LightSkillFx·UiFontScale·MainScene·ProjectSettings·기획 엑셀 등 기존 사용자 변경 보존. 커밋/브랜치 전환 없음. 기존 GameManager API·결과 UI 참조 보존, GiungScene 제외.
- 직접 확인: Play 종료→Unity 임포트/컴파일 완료→`Tools > Play From Title` 해제→**MainScene** Play→GameManager 컴포넌트 메뉴 `테스트/사망 후 부활 팝업 (Play 중)` 또는 몬스터에게 사망. 가드/대시 중에는 테스트 피해가 막힐 수 있으므로 정지 상태에서 실행한다.
  1. 천사 부활창에서 전투가 멈추고 예를 누르면 HP 만피, 플레이어/조작 복구. 재사망 후에도 동작해야 한다.
  2. 광고 후 부활→광고 없음 안내, 확인 전까지 정지 유지, 확인 후 부활. 실제 광고는 재생하지 않는다.
  3. 재사망→아니요→GAME OVER, 실제 레벨/시간/보유 목록. 예는 LoadScene을 거쳐 재시작, 아니요는 TitleScene으로 돌아간다.
- 이상 시: Console 첫 오류, 씬 이름 MainScene, GameManager의 Player/PlayerData 참조와 Play 중 자식 RunEndCanvas, `Resources/UI/ReviveAngel` Sprite 임포트, CombatUI의 Nanum 폰트 확인. 다음 작업은 실제 MainScene에서 반복 부활·전투 복귀·두 결과 버튼의 씬 전환 확인이다.

## 2026-11-17 Swipe-both 울버린식 X자 교차 할퀴기

- 요청: swipe-both 공격이 이상하며, 이어서 '울버린처럼 교차로 긁어줘'로 방향 지정. 기존 머리 위로 손 올리기/손짓 그림을 확인하고 built-in imagegen으로 두 발톱이 가슴 앞에서 X자로 교차하는 8방향×8프레임을 제작했다. 첫 아래로 긁는 시안은 적용하지 않았다. 손톱/기존 캐릭터 유지, 금속 칼날/별도 X자 이펙트 추가 없음.
- 북쪽 시안에서 손이 등 위로 교차하는 해부학 오류가 있어 북쪽 8프레임을 별도 보정했다. 뒤에서는 교차한 손이 앞가슴 쪽 몸통에 가려지고 등은 보인다. 소스/프롬프트 요지/재생성 도구/GIF는 `tools/BeastSwipeBothArt`에 보존한다.
- 적용: `Idle/animations/swipe-both` PNG 64장 및 meta full Sprite Rect. 176×176, 그림 144px+16px 여백, binary alpha. GUID·internalID·PPU·기존 클립 참조 유지. 7번 프레임에 교차 타격, 기존 AreaDamage 이벤트 0.5833333초 및 종료 이벤트 0.6666667초 유지. 게임 수치·판정·준비시간·씬·프리팹 변경 없음. 다른 보스 모션 변경 없음.
- 실제 검증: 원본 셀 경계에 alpha>=200 픽셀 없음 검사 64장 통과(재생성 도구도 잘린 셀을 거절). PNG 64/64 원본과 다른 고유 프레임·크기·binary alpha·여백·full Rect 및 Rect 외 meta 불변 검사 통과. 전체 애니메이션 클립/meta 146파일 SHA-256 시작과 동일. 대상 diff 공백 검사 통과. 적용 south/7 교차 및 north/7 등 가림 육안 확인. Unity 컴파일·자동 테스트·MainScene Play·GIF 실제 재생 관찰은 미실행이다.
- 적용 전 에셋/클립 백업은 `.utmp/beast-swipe-both`. 시작 swipe-both 경로 Git 변경 없음. 다른 기존 변경 유지.
- 직접 확인: Play 종료 → Unity 임포트 완료 → `Animator/Clips/BossSwipeBoth_South` 미리보기 재생. 양팔 준비 후 가슴 앞 X자 교차 타격이 보여야 한다. North는 손이 등 위에 붙지 않아야 한다. 나머지 6방향도 확인. `tools/BeastSwipeBothArt/preview.gif`는 위 N/NE/E/SE, 아래 S/SW/W/NW.
- 이어 Tools > Play From Title 해제 → MainScene Play → 보스 원형 공격(등장 또는 2페이즈 진입 등)에서 확인. 피해 이벤트와 마지막 교차 자세가 맞는지, 다른 모션 전환 크기/발 위치 확인. 구버전이면 swipe-both 폴더 Reimport, BossSwipeBoth 클립 참조 및 Console 첫 오류 확인. 런타임 범위/폭발 VFX는 별도이며 이번 작업에서 바꾸지 않았다. 다음은 실제 Play 모션 및 타격 체감 검증이다.

## 2026-11-17 Body-charge 일관성 및 북·남 팔자 보행 보정

- 요청: Body-charge를 앞서 수정한 그림과 일관되게 맞추고, 북·남의 과한 팔자걸음을 수정. 기존 body-charge 11프레임과 Move/Run N/S의 발 벌림을 확인했다.
- 구현: built-in imagegen으로 body-charge 11×8 시트와 Move/Run N/S 8×4 보정 시트를 제작했다. Body-charge는 같은 보스 체형/회색 팔/국소 어깨 상처, 0~3 준비·4~10 낮춘 돌진 루프. N/S는 무릎과 발끝이 진행 방향으로 향하고 골반 아래의 좁은 평행 보폭으로 교대한다. 팔/다리 외 픽셀도 재생성되어 원본과 동일하지 않다.
- 적용: body-charge PNG 88장 및 meta full Rect, Move/Run north/south PNG 32장. 132×132 캔버스/전체 Rect, 110px 그림 +11px 여백, binary alpha. GUID·internalID·PPU·애니메이션 클립·준비/반복 상태·타이밍·돌진 이동/피해는 유지했다. 다른 Move/Run 방향은 기존 출력 그대로이며 Idle/Swipe·씬·프리팹 변경 없음.
- 재생성: `tools/BeastChargeArt`에 원본/프롬프트 요지/도구/미리보기/보정 프레임 보존. 기존 BeastRunArt와 BeastMoveArt bake는 gait-frames의 N/S 보정본을 우선 읽도록 수정하여 구버전 보폭 재발을 방지한다. 두 도구 재실행 후 새 보정 유지 검사 통과. 이전 `.utmp` 복사 도구는 사용하지 않는다.
- 실제 검증: 120/120 고유 변경 그림·규격·binary alpha·투명 여백·full Rect·Rect 외 meta 보존 검사 통과. 발 영역(각 프레임 불투명 높이 하위20%) 평균 폭은 Move N 40.3→22.5, Move S 36.5→21.0, Run N 26.6→20.5, Run S 25.3→18.6 px. 이는 발 벌림 감소 검사이며 모션 자연스러움을 자동 검증했다는 의미는 아니다. 원본/생성 시트 및 적용 body-charge east/5·move south/3 육안 확인. 대상 diff 공백 검사 통과, 클립 diff 없음. Unity 컴파일·자동 테스트·Play·GIF 실제 재생 관찰 미실행.
- 백업: `.utmp/beast-charge/before` 및 move-north/move-south/run-north/run-south에 적용 전 파일 보존. 기존 다른 사용자 변경 유지.
- 직접 확인: Play 종료 → 임포트 완료 → `Animator/Clips/body-charge_North`, `body-charge-loop_North` 및 South 미리보기. 준비 후 낮춘 돌진으로 이어지고 반복 중 일어서지 않아야 한다. `BossWalk_North/South`, `BossRun_North/South`는 발을 옆으로 크게 벌리지 않아야 한다. Body-charge 나머지 6방향도 확인한다.
- 이어 Tools > Play From Title 해제 → MainScene Play → 북/남으로 보스 추격 유도 → 1페이즈 원거리 돌진, 2페이즈 Run 돌진 비교. Idle/Move/돌진 전환의 몸 크기·발 위치 확인. 이전 그림이면 body-charge와 Move/Run N/S Reimport, Sprite Rect 및 Console 첫 오류 확인. 다음은 실제 Play 모션 체감/전환 검증이다.

## 2026-11-17 Swipe North 6번의 떨어진 손끝 조각 제거

- 사용자 제보를 8프레임 확대 시트에서 확인했다. 생성 원본 시트의 앞 프레임 손끝이 north/6 왼쪽 가장자리로 넘어온 것으로, 본체와 떨어진 불필요한 조각이다.
- 수정: built-in imagegen으로 조각 제거 시안을 만든 뒤 왼쪽 32×176 투명 영역만 사용해 본체는 원래 픽셀 그대로 유지했다. `tools/BeastSwipeArt/north-6-left-cleanup.png`와 bake의 north/6 전용 합성에 보존하여 재생성 시 재발하지 않는다. 최종 실제 에셋 변화는 `Idle/animations/swipe/north/6.png` 한 장이며 모든 다른 Swipe PNG/meta는 시작 SHA-256과 동일하다. GIF 갱신. 클립/이벤트/씬/프리팹 변경 없음.
- 검증: 수정 전 조각 존재, 수정 후 왼쪽 스트립 alpha 전부 0 및 영역 밖 전체 RGBA 동일 검사 통과. 128개 Swipe PNG/meta 중 변경 1개 확인. 수정본 north/6 육안 확인. Unity 컴파일·자동 테스트·Play 및 GIF 실제 재생 관찰은 미실행.
- 직접 확인: Unity 임포트 완료 → `Animator/Clips/Boss_Swipe_North` 미리보기 → 약 0.83초의 6번 프레임. 왼쪽에 떨어진 손끝이 없어야 한다. `Tools > Play From Title` 해제 → MainScene 북쪽 공격에서도 확인한다. 이전 조각이 보이면 north/6 PNG Reimport 후 Console 첫 오류 확인. 다음은 실제 연속 재생 확인이다.

## 2026-11-17 Swipe 할퀴기 및 붉은 팔 이펙트 정리

- 요청: Swipe가 가위바위보처럼 보이는 손동작과 팔에 남은 붉은 기운을 수정. 기존 시트에서 손 펼쳐 보이는 준비 및 붉은 궤적을 확인했다. built-in imagegen으로 동일 보스의 굽힌 발톱·팔 당기기·타격·회수 시트를 제작하고 붉은 오라/선/궤적을 제외했다. 어깨의 국소 상처는 유지한다. 전체 그림을 재생성했으므로 팔 밖 픽셀도 동일하지 않다.
- 적용: `Idle/animations/swipe` PNG 64장과 full Sprite Rect. 동/서/북동이 실제 사용하는 `FrameSources/SwipeEastWestFullFrame`, `SwipeNorthEastFullFrame` PNG 사본 24장도 같은 그림으로 동기화했다. 사본 meta는 바꾸지 않았다. 그림 144×144 + 16px 여백, 176×176 전체 Rect, binary alpha. GUID·internalID·PPU·이벤트·클립 시간 유지. swipe-left/swipe-both·Move·Run·Idle·씬·프리팹 변경 없음.
- 기존 Boss_Swipe_East의 3번 프레임은 약 0.25~0.6667초 준비 유지, 5번 프레임 약 0.75~0.8333초에 피해 이벤트 0.791666673초가 있다. 이 순서에 맞춘 그림이며 코드/타격 이벤트 변경 없음. `tools/BeastSwipeArt`에 생성 원본·프롬프트 요지·재생성 도구·약 1.083초 반복 미리보기 GIF 보존. 실제 공격 클립은 비반복이다.
- 실제 검증: 64/64 원본과 다른 고유 그림·크기·binary alpha·여백·Rect 및 Rect 외 meta 보존 검사 통과. 사본 PNG 일치/사본 meta 불변 24/24 통과. 전체 클립/meta 146파일 SHA-256이 시작 시와 동일. 원본/생성 시트·적용 east/5와 south/5 육안 확인. 대상 diff 공백 검사 통과. Unity 컴파일·자동 테스트·MainScene Play·GIF 실제 재생 관찰은 미실행. 기존 BeastZombieArtTests의 FullFrameCopiesMatchTheSourceArt는 이번에도 적용되는 검사지만 Unity에서 실행하지 않았다.
- 적용 전 Swipe와 FrameSources/Clips는 `.utmp/beast-swipe`에 백업했다. 기존 사용자 변경과 다른 작업은 보존했다.
- 직접 확인: Play 종료 → Unity 임포트 완료 → `Animator/Clips/Boss_Swipe_East` 미리보기 재생 → 다른 7방향 확인. 손을 내밀어 가위바위보하는 대신 발톱 공격/회수가 보이고 팔 주변 붉은 궤적이 없어야 한다. `tools/BeastSwipeArt/preview.gif`도 확인 가능.
- 이어 Tools > Play From Title 해제 → MainScene Play → 보스 근처에서 일반 할퀴기 유도. 기존 준비 시간과 공격 피해 시점을 유지하는지, 걷기/대기 전환에서 몸 크기·발 위치 확인. 구버전이 보이면 swipe와 위 FrameSources 두 폴더 Reimport, Console 첫 오류 및 Boss_Swipe_* 참조를 확인한다. 별도 런타임 공격 VFX와 어깨 상처는 이번 제거 대상이 아니다. 다음은 실제 Play 모션/피해 시점 체감 확인이다.

## 2026-11-17 특수 아이템 드롭률 공유, 힐팩은 체력 비율

- 요청: 특수 아이템 드롭률을 공유하고, 체력 아이템은 저체력과 고체력의 비율로 유동적으로 떨어지게 한다.
- 규칙: 힐팩 0.7%·자석 0.4%·폭탄 0.3%는 그대로 기준 몫이다. 합 1.4%가 일반 몬스터 처치 1회당 특수 아이템 공유 드롭률이다. 새 확률 숫자는 넣지 않았다. 힐팩 몫은 저체력(최대−현재), 자석·폭탄 몫은 고체력(현재)에 비례하고, 다시 1.4% 안으로 맞춘다. 체력이 절반이면 기준 몫과 같다. 만피면 힐팩은 0이고 자석 0.8%·폭탄 0.6%다. 체력이 0이면 힐팩이 1.4% 전부다. 힐팩 기준이 0이면 체력이 낮아도 힐팩은 나오지 않는다. 플레이어 체력을 모르면 기준 몫 그대로다. 회복량 30%·자석·폭탄 효과·동시 12개는 그대로다.
- 코드: `FieldItemDropSettings.SharedChances`·`Roll(roll, current, max)`. `SceneEnemyPool`이 처치 때 플레이어 체력을 넣어 굴린다. 씬·프리팹은 바꾸지 않았다.
- 커밋: `6e62a5e` `힐팩이 체력 비율에 따라 공유 드롭률을 나누게 한다.` 대상은 `FieldItemDropSettings.cs`, `SceneEnemyPool.FieldItems.cs`, `tools/FieldItemValidation/Program.cs` 세 파일. `origin/main`에 푸시함(90c00c0..6e62a5e). 베기·불기둥, 보스 그림, 아이콘, 씬, 이 인수인계 문서는 넣지 않았다.
- 검증(이번 변경에 실제 실행): `tools/FieldItemValidation` **48/48**. 기존 46개에 체력 비율 계산 1개, 만피/빈사 처치 드랍 1개를 더했다. Unity 컴파일·Play는 실행하지 않았다.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene** Play → Hierarchy `Enemy Spawn System`의 `Scene Enemy Pool` → `Field Items`.
  1) 힐팩·자석·폭탄 확률이 0.007·0.004·0.003인지 본다. 시작 직후 만피에서 몬스터를 잡아도 힐팩은 거의 없고, 자석·폭탄만 가끔 나온다.
  2) 체력을 절반쯤 낮춘 뒤 처치하면 세 종류가 예전 비율로 나온다. 체력이 더 낮으면 힐팩이 늘고 자석·폭탄은 줄어든다.
  3) 빠른 확인은 컴포넌트 메뉴 `테스트/힐팩|자석|폭탄 떨어뜨리기 (Play 중)`이다. 이 메뉴는 확률을 건너뛰고 지정한 종류를 바로 떨어뜨린다.
- 이상 시: Console 첫 오류, `Scene Enemy Pool` 활성, `Max Field Items`. 만피에서도 힐팩이 나오면 `Roll`에 현재 체력이 들어가는지 확인한다.
- 다음: MainScene에서 체력별 체감. 공유 1.4% 자체가 적거나 많으면 그때 기준 몫만 조정한다. GiungScene·Android 검증 제외.

## 2026-11-17 Move 팔 동작 보정

- 요청: Move도 팔이 부자연스러워 수정. 기존 일부 프레임의 양손 내밀기/옆 벌리기를 확인하고, imagegen으로 기존 move 8×8 시트를 참고해 몸 옆의 작은 팔 스윙을 사용하는 걷기 시트를 제작했다. 팔만 픽셀 합성한 방식이 아니라 전체 시트 재생성이라 몸/다리 표현도 미세하게 달라진다.
- 적용: `Idle/animations/move`의 64 PNG와 meta의 Sprite Rect. 132×132 공통 캔버스/전체 Rect, 내부 그림 110×110과 투명 11px 여백. GUID·내부 ID·PPU·클립 참조/재생 시간·이동 속도·씬·프리팹은 그대로다. Run과 좌우 아이들 복근은 건드리지 않았다. 제작 원본/프롬프트 요지/재생성 스크립트/GIF는 `tools/BeastMoveArt`에 보존한다.
- 검증: 64/64가 수정 전과 다름, 방향당 8개 고유 프레임, 크기·binary alpha·투명 여백·full Rect·Rect 외 meta 필드 보존 검사 통과. 원본/생성 시트 및 적용 east/3 육안 확인. 대상 diff 공백 검사 통과. Unity 컴파일·자동 테스트·MainScene Play·GIF 실제 재생 관찰은 미실행이다. 자동 검사는 동작 자연스러움의 증거로 간주하지 않는다.
- 시작 시 move 경로 자체는 Git 변경 없음. 기존 다른 작업(스킬 데이터/코드·Handoff 포함)은 보존했다. 적용 전 move PNG/meta는 `.utmp/beast-move/before`에 백업했다.
- 직접 확인: Play 종료 → 임포트 완료 → `Animator/Clips/BossWalk_East` 미리보기 재생 → 다른 7방향 확인. 팔을 몸 가까이 두고 작게 움직여야 한다. `tools/BeastMoveArt/preview.gif`는 위 N/NE/E/SE, 아래 S/SW/W/NW 순서다.
- 이어 `Tools > Play From Title` 해제 → MainScene Play → 보스 일반 추격에서 걷기, 정지 시 Idle, 2페이즈 돌진 시 Run 전환을 확인한다. 새 그림의 크기/발 위치와 방향 전환 연결도 확인한다. 이전 그림/잘림이 보이면 move 폴더 Reimport, Sprite Editor의 full 132×132 Rect, Console 첫 오류 확인. 다음은 MainScene 실제 모션 체감 검증이다.

## 2026-11-17 베기 범위 확대, 불기둥 1타 잔존 판정

- 요청: 화염 부채·태양 강타와 다른 베기류는 범위가 너무 짧다. 불기둥은 레어에서 가장 강하므로, 다단 히트를 빼고 기둥이 남아 있는 동안 들어온 적만 `TakeDamage` 하게 하고, 범위를 줄이고 쿨을 조금 늘린다.
- 베기: 부채·호 판정의 `Range`를 2 늘렸다. 각도·피해·MP·타격 수는 그대로다. 불 스킬은 범위 시트의 반경도 같이 맞춰 표와 판정이 어긋나지 않게 했다. 물 베기는 범위 시트 반경이 0이라 `Range`만 바꿨다. 화염 연사(10013)는 실행 시 정면 연사라 범위를 건드리지 않았다. 플레이테스트용 폭이며 확정 밸런스가 아니다.
  - 태양 검 3.5→5.5, 화염 부채 3→5, 화염 베기 2.5→4.5, 태양 강타 3→5, 홍련 횡베기 3.2→5.2.
  - 급류 부채 3.2→5.2, 심해 일섬 3.5→5.5, 수압 일섬 3.2→5.2, 급류 돌파 3.5→5.5, 횡단 수류 3.5→5.5, 절해 일섬 4→6.
- 불기둥(20009): 타격 3→1, 반경 6→4, 보유 자동 시전 `PassiveCooldown` 6→7초. 카드 문구는 3회 연타가 아니라 한 번 태우는 설명이다. 구운 그림 길이(24프레임, 30fps, 약 0.8초) 동안 범위 안의 적과 그 뒤에 들어온 적을 한 번씩만 `TakeDamage` 한다. 같은 적은 그 기둥에서 다시 맞지 않는다. 레벨 4 이후 `타격 +1` 강화를 고르면 기존처럼 0.18초 간격으로 한 번 더 맞힐 수 있다. 장착 강공격 버튼의 차징 0.65초와 MP 14는 그대로다. 그 버튼에는 별도의 재사용 대기시간이 없다.
- 데이터: `Document/SkillDatatable.xlsx`와 `Assets/Resources/Data/CombatSkillTable.json`. 코드: `LightSkillFx`가 20009만 잔존 판정으로 처리한다. 다른 다단 히트 스킬은 이전과 같다. 씬·프리팹·이펙트 그림은 바꾸지 않았다.
- 검증(이번 변경에 실제 실행): `CombatSkillTableValidation` **31/32**. 새 검사 `slashes reach farther and the flame pillar hits once`와 엑셀·JSON 필드 일치는 통과했다. 실패 1개는 `shipped JSON keeps combat values and blank passive columns`로, 10001 아이콘이 빈 칸이길 기대하는데 JSON은 `SkillIcons/SkillIcon_10001`이다. 변경 전 인수인계와 같은 기존 검사이고 이번 범위·불기둥 변경과 무관하다. Unity 컴파일·Play·자동 테스트는 실행하지 않았다.
- 변경 보존: 시작 시 main/90c00c0. 스킬 아이콘·보스 달리기 그림·MainScene·ProjectSettings·UiFontScale 등 기존 로컬 변경은 유지했다. 커밋·브랜치 전환 없음.
- 직접 확인: 엑셀이 `Document/SkillDatatable.xlsx`를 열고 있었다면 저장하지 말고 닫은 뒤 다시 연다. Play 종료 → Unity 임포트·컴파일 후 Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene** Play → Hierarchy `CombatUI`의 `CombatPopupController` 메뉴 `테스트/원하는 카드 고르기`.
  1) `화염 부채`(10011)·`태양 강타`(20010)·`화염 베기`(20006)·`태양 검`(10007)·`홍련 횡베기`(20011)는 조준 방향 부채·호가 이전보다 약 2 더 멀다. 각도는 그대로이고 뒤의 적은 맞지 않는다.
  2) `급류 부채`(10028)·`심해 일섬`(10035)·`수압 일섬`(20017)·`급류 돌파`(20018)·`횡단 수류`(20025)·`절해 일섬`(20029)도 같은 폭으로 길다.
  3) `불기둥`(20009) 바닥 원은 이전보다 작다. 안에 있던 적과, 기둥이 보이는 동안 새로 들어온 적은 한 번만 맞는다. 그 자리에 계속 서 있어도 추가 타격은 없다. 보유만 한 상태의 자동 발사는 약 7초마다다.
- 이상 시: Console 첫 오류. JSON `20009`의 `Hits` 1, `Range`·`Radius` 4, `PassiveCooldown` 7. `10011`의 `Range`는 5. 기둥이 한 번 터지고 바로 사라지면 `Assets/Resources/LightSkills/Fx/Frames/FlamePillar.json`이 임포트됐는지 확인한다.
- 다음: MainScene Play에서 베기 거리와 불기둥 한 방 체감. 아직 짧거나 세면 폭만 다시 조정한다. GiungScene·Android 검증 제외.

## 2026-11-17 Run 체조 동작 제보 후 전용 달리기 그림 제작

- 사용자 확인: 이전에 Run으로 복사한 Sprint도 몸 방향 회전·옆으로 다리 벌리기가 있어 체조처럼 보였다. 앞선 '정상 달리기' 판단은 잘못되었으며 아래 Sprint 재사용/재복사 기록은 폐기된 접근이다. `.utmp/beast-run-fix`의 apply/reapply는 다시 실행하지 않는다.
- 최종: built-in imagegen으로 기존 보스 디자인을 참고한 Run 전용 8방향×8프레임을 새로 만들었다. 행마다 방향을 유지하고 팔을 허리~가슴 아래에 둔 채 다리를 앞뒤로 움직이도록 요청했다. 원본·프롬프트 요지·재생성 스크립트·12fps GIF는 `tools/BeastRunArt`에 보존한다. Run PNG 64장과 meta의 Sprite Rect를 적용했다. 132×132 공통 캔버스/전체 Rect, 그림 110×110 + 11px 투명 여백, binary alpha. GUID·내부 ID·클립 이름/재생 속도·게임 로직 유지. 이전 아이들 복근·씬·프리팹 변경 없음.
- 검증: 새 PNG 64/64가 Sprint와 다르고 방향마다 8장 고유함, 132×132, 알파 0/255, 투명 외곽 여백, full Rect, Rect 외 meta 필드 보존 검사 통과. 원본 시트의 연속 프레임 및 실제 Run east/3 육안 확인. GIF 생성 완료. 대상 diff 공백 오류 없음(줄바꿈 변환 경고 있음). 기존 Sprint 바이트 일치 Unity 회귀 검사는 전용 그림/고정 전체 Rect 검사로 변경했다. Unity 컴파일/자동 테스트/실제 Play 및 GIF 실제 재생 관찰은 미실행이다. 그림의 동작 품질을 자동 검사로 검증했다고 간주하지 않는다.
- 첫 파일 출력은 Unity 접근 중으로 추정되는 PNG 쓰기 오류로 중단됐으며 메모리 인코딩+짧은 쓰기 재시도로 64장 전체 재출력/검증 완료. 시작 run 백업은 `.utmp/beast-run-cycle/before`에 있다.
- 직접 확인: Play 종료 → Unity 임포트/컴파일 완료 → `Animator/Clips/BossRun_East` 미리보기 재생 → 다른 7방향 확인. 이전처럼 몸이 다른 방향을 보거나 팔을 머리 위로 들며 다리를 옆으로 벌리지 않는지 본다. `tools/BeastRunArt/preview.gif`로 8방향 연속 동작을 비교할 수 있다.
- 이어 `Tools > Play From Title` 해제 → MainScene Play → 보스 HP 50% 이하에서 원거리 돌진 유도. 새 달리기와 Idle 전환 시 몸 크기/발 위치도 확인한다. 이전 그림이 남으면 run 폴더 Reimport, Console 첫 오류와 BossRun 클립의 Sprite 참조를 확인한다. 다음 검증은 MainScene 실제 모션 체감·전환이다.

## 2026-11-17 Run 동쪽 8프레임 이전 버전 복원 실수 재교체

- 사용자 요청으로 재적용. 실제 확인 시 run/east의 0~7 PNG만 낮춘 팔 sprint 원본과 달랐고 다른 56장은 일치했다. Run 64장의 PNG/Rect를 다시 동기화했으며 GUID·Rect 외 meta 필드를 보존했다. BossRun의 원래 Run 클립 연결 유지. 아이들 복근·씬·프리팹·게임 로직 변경 없음.
- 이번 정적 검사: 적용 전 그림 일치 56/64 → 적용 후 그림/Rect 일치 및 다른 meta 필드 보존 64/64 통과. 대상 diff 공백 검사 통과. Unity 컴파일·테스트·Play 실행 0개.
- 재적용 직전 백업: `.utmp/beast-run-fix/reapply-59350b27f5fd45fb823ff7d63c206fe4` (임시). 기존 최초 백업은 보존했다.
- 직접 확인: Play 종료 → Unity 임포트 완료 → run/east 0~7 이미지 → BossRun_East 미리보기 재생. 팔을 낮춘 달리기여야 한다. 이어 Tools > Play From Title 해제 → MainScene에서 2페이즈 돌진 확인. 구버전이 보이면 run 폴더 Reimport 및 Console 첫 오류 확인. 다음은 실제 게임 재생 확인이다.

## 2026-11-17 Run 원본에도 낮춘 팔 달리기 적용 (앞 항목 보완)

- 사용자 첨부처럼 Run을 직접 열면 머리 위로 팔을 든 그림이 남아 있었다. 직전 변경은 BossRun 상태의 클립 연결만 Sprint로 우회했기 때문이다. 이번에는 `Idle/animations/run` 8방향×8프레임 PNG 자체를 기존 같은 방향/번호의 sprint 그림으로 교체했다. 새 이미지 생성은 하지 않았다.
- 각 run meta는 본체 Sprite Rect만 해당 sprint Rect와 같게 바꿨다. 그림 캔버스도 sprint 원본 규격을 사용한다. run의 GUID·internalID·이름·피벗·PPU·임포트 설정은 보존했고, 기존 BossRun 클립은 그대로 이 에셋을 읽는다. Boss.controller의 앞선 Sprint 우회 8줄은 원래 BossRun 클립 참조로 되돌려 정상 연결했다. 씬·프리팹·게임 로직·돌진 속도/피해 변경 없음. 좌우 아이들 복근은 유지한다.
- 시작 시 run/east 8장에 추가 로컬 변경이 있었으므로 `.utmp/beast-run-fix/original-run`에 현재 run PNG/meta 전체를 백업한 뒤 요청한 교체를 적용했다. 다른 기존 변경은 유지했다. 이 백업은 임시 보존물이며 최종 에셋의 근거는 실제 run PNG/meta다.
- 실제 정적 회귀 확인: 수정 전 낮춘 팔 그림 일치 0/64, 수정 후 PNG 일치·Rect 일치·Rect 외 meta 필드 보존 **64/64 통과**. Run east/5 실제 파일 육안 확인 및 앞서 확인한 sprint 전체 64프레임과 파일 해시 일치 확인. 대상 diff 공백 검사 통과. Unity 테스트는 추가/갱신했지만 이번 Unity 컴파일·테스트·실제 재생 실행 0개다.
- 확인 순서: Play 종료 → Unity 임포트 완료 → Project `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/run/east`의 0~7 그림 확인 → `Animator/Clips/BossRun_East` 미리보기 재생. 이제 Run 원본/클립에서도 팔이 머리 위로 올라가지 않아야 한다. 다른 7방향도 동일하다.
- 실제 확인: `Tools > Play From Title` 해제 → MainScene Play → 보스 HP 50% 이하, 원거리 돌진 유도. 오류 시 run 폴더 Reimport, Console 첫 오류, Sprite Editor의 Rect와 BossRun 방향별 참조를 확인한다. 다음은 MainScene에서 방향 전환/모션 연결/발 위치 확인. GiungScene 및 Android 검증 제외.


## 2026-11-17 비스트 좀비 좌우 아이들 복근 및 달리기 팔 동작 수정

- 요청: 좌우 아이들에서 배가 나온 모습을 복근으로 바꾸고, 달릴 때 팔을 머리 위로 응원하듯 흔드는 동작을 고친다.
- 아이들: `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/idle/{east,west}/0~3.png` 8장의 노출 복부만 교체했다. built-in imagegen으로 4×2 시트의 복근 시안을 만들고 System.Drawing으로 복부 영역만 원본에 합성했다. 최종 프롬프트 요지: 원래 회색 피부 픽셀 스타일·자세·8프레임 위치를 유지하고 둥근 복부만 선명한 복근/옆구리 근육으로 교체, 투명 배경. 실제 원본 크기는 east 96×96, west 96×95이며 그대로 보존했다. meta·GUID·Sprite Rect·아이들 클립·씬·프리팹 변경 없음.
- 달리기 원인: `BossController.StartDashAnimation`은 2페이즈 돌진에 `BossRun`을 사용하며 기존 run 그림에 머리 위로 팔을 드는 프레임이 있다. 이미 있는 sprint 64프레임은 팔을 몸 옆에 두고 달린다. `Animator/Boss.controller`의 `BossRun Directions` 안 8개 클립 참조만 같은 방향 `BossSprint_*`로 바꿨다. 상태 이름·방향 좌표·돌진 속도·피해·1페이즈 body-charge·기존 원본 run/sprint 그림은 유지했다.
- 실제 검증: PNG 8/8의 원본 크기·알파 0/255·복부 밖 보이는 픽셀 동일·meta SHA-256 동일 확인. 완성 시트 육안 확인. 달리기 참조 정적 회귀 검사는 수정 전 0/8, 수정 후 8/8이며 8방향 재생 길이·sample rate·loop 값이 기존 run과 동일하다. controller diff는 참조 8줄 교체뿐이다. 대상 코드/controller diff 공백 검사 통과.
- Unity 회귀 테스트 `BeastZombieArtTests.PhaseTwoRunUsesLoweredArmSprintInEveryDirection`을 추가했지만 Unity 컴파일·EditMode 테스트·MainScene Play는 실행하지 않았다(이번 Unity 테스트 실행 0개). Android 빌드/기기 미검증. 이미지 합성 중 최초 복사 방식 및 west 높이 가정의 검사 실패를 수정한 뒤 최종 8/8 검사에 통과한 파일만 적용했다.
- 변경 보존: 시작 main/90c00c0. 기존 스킬 아이콘 152장·관련 도구/UI 코드·MainScene·ProjectSettings·layout·Handoff의 변경을 보존하며 커밋/브랜치 전환 없이 작업했다.
- 직접 확인: Play 종료 → 임포트/컴파일 완료 → Console 첫 오류 확인 → Project에서 Beast_Zombie_Boss/Animator/Boss.controller 열기 → `BossIdle` BlendTree의 FacingX/FacingY를 (1,0), (-1,0)으로 미리보기하면 배가 복근으로 보여야 한다. `BossRun` BlendTree는 8방향 모두 `BossSprint_*` 연결이며 재생 시 팔을 머리 위로 들지 않아야 한다.
- 실제 게임: `Tools > Play From Title` 해제 → **MainScene** Play → 보스 등장 → HP 50% 이하로 2페이즈 진입 후 원거리에서 돌진 유도. 낮춘 팔로 달리고 돌진 이동/타격은 기존대로여야 한다. `Window > General > Test Runner > EditMode`에서 BeastZombieArtTests 실행 가능.
- 이상 시: Console 첫 오류, PNG 및 Boss.controller Reimport, 실제 보스 Animator Controller 참조, BossRun의 8개 Sprint 연결을 확인한다. 다음 작업은 MainScene 실제 재생에서 아이들/돌진 전환·방향 전환·발 위치 확인이다. 임시 미리보기/검사 스크립트는 `.utmp/beast-abs`이며 영속 결과는 실제 PNG·controller·회귀 테스트다.


## 2026-11-17 인게임 스킬 아이콘 76종 교체

- 요청: 빈약한 인게임 스킬 아이콘을 각 스킬 컨셉에 맞게 전부 교체한다. 약공격 36·강공격 30·전략 10종을 반영했다. 불꽃·물결·얼음·바람·암석·전기, 탄환·창·파문·고리·파도, 회복·MP·방어·공격 역할을 큰 문양과 속성색으로 구분한다. 등급 테두리와 강공격 상단 마름모를 사용한다. 전략의 빈 등급은 중립 테두리로 표시하며 등급 데이터는 변경하지 않는다.
- 에셋: `Assets/Resources/SkillIcons/Skill_<ID>.png` 76개(카드·장착 기본 그림), `Assets/2.Resources/Art/SkillIcons/SkillIcon_<ID>.png` 76개(투명 문양)를 256×256으로 교체했다. 기존 파일명·meta·GUID·Sprite Single·Point 설정은 보존했다. 스킬 JSON·엑셀·피해·MP·쿨타임·VFX는 변경하지 않았다. `SkillCardIcons`의 실행 로직은 그대로이며 PPT 원본이라는 낡은 주석만 갱신했다.
- 제작: 기존 코드 기반 아이콘 제작 방식을 확장한 `tools/SkillIconArt/bake.mjs`. SVG 도형·그라데이션을 sharp 0.35.5로 PNG 렌더링한다. 외부 이미지/AI 이미지 생성은 사용하지 않았다. 재생성·검사 명령은 해당 README. 구형 `tools/WaterSkillIcons/bake.mjs`를 실행하면 물 그림이 구버전으로 돌아가므로 새 도구를 사용한다.
- 검증: `tools/SkillIconValidation/Run.ps1` **7/7 통과**. 실제 `SkillCardIcons.cs`를 Unity 최소 대역과 함께 .NET에서 컴파일하여 로딩 우선순위·76개 fallback, 152개 PNG 규격·서로 다른 파일 내용·Sprite meta·GUID 중복 없음을 검사했다. 누락된 Validation.csproj와 그 파일의 Git ignore 예외를 추가하고, PPT와 바이트가 같아야 한다는 기존 검사를 새 디자인 규격으로 교체했다. `node tools/SkillIconArt/bake.mjs --check` **152/152 바이트 일치**. 전체 미리보기 육안 확인 완료. Unity 컴파일·실제 임포트·MainScene Play·Android 빌드/기기 검증은 이번 작업에서 실행하지 않았다.
- 실행 중 제한: 첫 재출력에서 일시적 PNG 파일 접근 오류가 있어 짧은 재시도를 추가한 뒤 152개 재출력·검사 완료. 검증 도구 중복 실행으로 생긴 중간 DLL 잠금 오류는 중복 실행 종료 후 단독 재실행 7/7 통과로 확인했다. 이 환경 오류를 제품 실패로 계산하지 않는다.
- 변경 보존: 시작 시 main/90c00c0, ProjectSettings.asset 사용자 변경 1개가 있었다. 해당 파일 SHA-256은 시작/종료 확인 때 동일하다. 작업 중 다른 작업의 MainScene 타이머 배율 제외·관련 스크립트·Handoff 기록과 layout1.wlt 파일이 추가된 것을 확인했으며 그대로 보존했다. 이 아이콘 작업에서는 씬·프리팹·meta를 수정하지 않았다. 전체 diff 공백 검사는 다른 작업의 MainScene `m_Name:` 공백을 보고했으며 이 작업의 코드·검증 파일 검사는 통과했다. 커밋·브랜치 전환 없음.
- 직접 확인: Play 종료 → Unity 임포트 완료 및 Console 첫 오류 확인 → `Tools > Play From Title` 해제 → **MainScene** Play → Hierarchy `CombatUI`의 `CombatPopupController` 컴포넌트 메뉴 `테스트/원하는 카드 고르기`. 불꽃 탄환(10001), 물줄기(10022), 심연 소용돌이(10033), 화염 망치(20001), 대해 파도(20030), 급속 회복(30003), 물의 방패(30009)를 차례로 확인한다. 작은 중앙 점 대신 큰 속성 문양이 표시되어야 한다. 카드를 장착하고 상태창의 장착 스킬 그림도 확인한다.
- 이상 시: Console 첫 오류, 해당 `Resources/SkillIcons/Skill_<ID>.png`의 Texture Type Sprite (2D and UI)·Sprite Mode Single 확인. 구형 그림이 남으면 Play 종료 후 해당 PNG를 Reimport하고 다시 Play한다. 명시 아이콘 캐시가 사용되는 경우 `2.Resources/Art/SkillIcons/SkillIcon_<ID>.png`도 갱신되었는지 확인한다.
- 다음: MainScene 실제 Play에서 카드·상태창 축소 가독성과 화면 비율별 표시 확인. 전체 미리보기/목록은 `.utmp/skill-icons`에 생성되지만 영속 근거는 도구·실제 PNG·검증 코드다.

## 2026-11-17 타이머 글자는 전역 1.3배에서 제외

- 요청: 전역 글자 배율이 타이머처럼 그림에 맞춰 둔 글자까지 키워서 어색하다.
- 변경: `UiFontScale.ApplyTo`는 자신이나 부모에 `UiFontScaleExempt`가 있으면 크기를 바꾸지 않는다. `MainScene`의 `Canvas/Timer`에만 이 컴포넌트를 붙였다. `Digits`의 46은 그대로다. 다른 TMP의 1.3배, GiungScene, 타이머 배경·폰트·시간 표시는 바꾸지 않았다.
- 검증: Unity 컴파일·Play·자동 테스트는 이번 변경에서 실행하지 않았다.
- 직접 확인: Play 종료 후 Unity 임포트·컴파일, Console 첫 오류 없음 → `Tools > Play From Title` 해제 → **MainScene** → `Canvas > Timer`에 `UiFontScaleExempt`가 있는지 확인 → Play. 타이머 숫자는 46으로 배경 안에 있고, 다른 UI 글자는 이전처럼 약 1.3배다. Play를 끄면 `Digits` Font Size는 46이다.
- 이상 시: Console 첫 오류, Timer의 `UiFontScaleExempt`, Digits Font Size 46. 제외 컴포넌트가 Missing이면 스크립트 임포트가 안 끝난 것이다.
- 다음: MainScene Play에서 타이머가 배경에 맞는지, 나머지 HUD 글자 크기를 확인한다.
## 남은 작업 체크리스트 (2026-11-18 갱신)

현재 완료 범위는 원격 로딩 기반, 실제 스킬 네 에셋 시범, 개발용 APK 빌드 및 전투 표 검사 불일치 정리다. 이번에는 전투 표 검사만 다시 실행했다.

- [ ] PC 원본 게임 통합 확인: MainScene만 열고 Tools > Play From Title → 타이틀 시작 → 다운로드 승인 → 로비 → 전투를 확인한다. 수살 그림·아이콘·동작, 로딩 UI 한글/배치를 육안 확인한다. 서버 중단 시 오류/다시 시도, 서버 복구 후 진행, 캐시 재사용 시 0바이트도 확인한다. 오류는 Console 첫 오류 → URL/호환 값 → 서버/포트 → Windows 타깃/기본 카탈로그 순으로 본다. 상세 명령은 `tools/SkillPilotValidation/README.md`.
- [x] 전투 표 검사 불일치 정리: 사용자 확인에 따라 스킬 10001의 아이콘 키를 `SkillIcons/SkillIcon_10001`로 검사한다. 수정 전 30/31, 수정 후 31/31 통과. 배포 JSON과 아이콘 파일은 그대로 사용한다.
- [x] 실제 스킬 이전 구현 커밋 존재 확인: 이번 조회 HEAD는 `e773eb2 실제 스킬 에셋 이전`, 브랜치는 `addressable-resources-loading`이다. 에이전트가 새 커밋/체크아웃하지 않았다. 이전 본문의 `9d80a66`/미커밋 설명은 당시 기록이다.
- [ ] 현재 원격 설정 변경의 용도 확인·정리: 이번 조회의 유일한 미커밋 변경은 `Assets/Resources/RemoteContentSettings.asset`이다. 사용자 변경으로 보존한다. 구현 전체가 미커밋이라고 다시 안내하지 않는다. 테스트용 설정과 배포용 설정을 구분해 검토한다.
- [ ] 리소스 이전 범위 확대·용량 최적화: 큰 에셋부터 포함 관계와 의존성을 조사하고 앱에 남길 최소 리소스/원격 대상을 정한다. 네 파일 외의 전체 이전은 미완료다. 확대 후 실제 APK 포함 내역과 크기를 다시 측정한다. 목표 크기와 모든 에셋의 원격 이전 여부는 미확정이다.
- [ ] 운영 HTTPS 호스팅/CDN 및 배포 구성: 서비스/비용/주소를 결정하고 개발 loopback 주소를 운영 구성과 분리한다. 운영 콘텐츠 배포·접근 검증은 미완료다. 유료 가입·배포를 이미 승인/실행한 것으로 간주하지 않는다.
- [ ] 리소스 단독 패치와 복구 운영: 앱/콘텐츠 호환, 구버전 앱 지원, 릴리스 보관/게시 순서, 오프라인 허용 범위, 이전 정상 릴리스 복구 정책을 확정하고 필요한 구현·검증을 수행한다. 현재 캐시 재사용과 재시도만으로 오프라인/롤백이 완성됐다고 보지 않는다. 빌드 결과는 임시 `.utmp` 외의 릴리스 보관 경로도 마련한다.
- [ ] Android 실기기 검증: 기기가 준비됐을 때 설치/첫 다운로드/중단·재시도/앱 재실행/캐시/터치·화면 비율을 확인한다. 현재 사용자 범위는 기기 없는 APK 빌드까지이며 기기 검증 성공 기록은 없다.
- [ ] 출시용 빌드·배포 검증: 운영 설정과 출시 서명, Release APK/AAB 생성 및 Google Play 배포 경로를 검증한다. 현재 산출물은 debug 서명의 Development APK다. 스토어 제출·출시 완료로 간주하지 않는다.

다음 우선순위는 PC 실제 게임 통합 확인이다. 기기·호스팅·운영 정책에 의존하는 작업은 준비/결정 상태를 명시하고 진행한다.

## 2026-11-18 Android 비교 빌드 `local-clean` 실패 조사

- 사용자 실행에서 `local-clean` 종료 코드 1. Unity 로그에서 임시 `sbsp-*` 복사본의 패키지 캐시에 `.meta` 누락이 다수 확인됐고, NUnit과 Unity UI 참조가 컴파일에 실패했다. 누락이 발생한 원인은 확인되지 않았다.
- 복사본에 대응 에셋이 남아 있는 `.meta` 4,307개를 채웠으나 대응 에셋이 없는 항목도 2,980개였다. 현재 복사본을 재사용하지 말고 `BuildRemote.ps1`을 `-ReuseBaseline` 없이 실행해 새 복사본을 만든 다음 `BuildComparison.ps1`을 실행한다. 두 APK와 각 `.report.json`의 `result: Succeeded`를 확인한다. 재발 시 `.utmp/skill-pilot/local-clean.log`의 첫 컴파일 오류를 확인한다.
- 사용자 요청에 따라 Unity 빌드 재실행 0회, 테스트 실행 0개. 원본 프로젝트와 APK 비교 스크립트에는 변경을 가하지 않았다.

## 2026-11-18 스킬 10001 아이콘 검사 수정

- 현재 브랜치 `adressable-resources-loading`, HEAD `f2f4222c`. 기존 `AGENTS.md`와 AllIn1SpriteShader 셰이더 두 파일의 사용자 변경을 보존했다.
- 전투 표 콘솔 검사에서 빈 아이콘 키 기대값으로 인한 실패를 재현한 뒤, 배포 JSON의 `SkillIcons/SkillIcon_10001`을 기대하도록 수정해 31/31 통과했다. 샌드박스의 사용자 NuGet 설정 접근 제한은 임시 설정과 오프라인 복원으로 우회했다.
- 직접 확인은 `tools/CombatSkillTableValidation/Run.ps1` 실행 후 `Result: 31/31 passed`를 확인한다. Unity 화면 확인은 MainScene에서 Play 후 레벨업 선택에 스킬 10001이 나오면 카드 아이콘을 확인한다. 아이콘이 비면 Console 첫 오류와 `SkillIcon_10001.png` 리소스 연결을 확인한다. 이번 작업에서는 Unity Play 및 APK 검증을 실행하지 않았다.

## 2026-11-17 실제 수살 에셋 원격 이전·기기 없는 APK 빌드

- 사용자 요청: 실제 스킬 이전 다음 단계 진행. 기기 연결 질문에는 **기기 없이 APK 빌드까지만** 진행하라고 답했다. 설치/실기기/유료 호스팅/운영 배포는 하지 않았다. 시작·최종 조회 `addressable-resources-loading` / `9d80a66`. 커밋·브랜치 전환 없음.
- 이전: CombatSkillTable.json, WaterArrow Texture/Frames JSON, Skill_10025.png와 meta를 `Assets/RemoteContent/SkillPilot`로 이동했다. 네 파일/메타 내용·GUID를 보존했다. 소비자와 생성/검사 도구 경로를 갱신했다. 원격은 명시 주소와 타입을 쓰고, 로컬 Editor는 AssetDatabase, 로컬 APK는 빌드 전용 holder로 유지한다. 원격 APK에는 holder를 넣지 않는다.
- 준비: 앱 호환/contentProfile `skill-pilot-v1`을 함께 요구한다. 다운로드 후 추가 바이트 0 확인 → 타입별 메모리 로딩 → 전투 표/수살 형태와 프레임 검증 → Ready다. 실패 시 로컬 대체 없이 재시도를 기다린다. Resource.Clear는 정적 표/파생 Sprite를 원본 핸들보다 먼저 정리한다. 실제 번들에서 Sprite의 Object 요청이 Texture2D로 반환되던 문제를 타입별 요청으로 수정했다. 수치·MP·보상·씬 동작은 바꾸지 않았다.
- 상태 보존: 시작 사용자 변경 MainScene, NanumGothic Combat SDF, Addressable 정렬 설정과 meta, RemoteContentSettings와 meta 6개의 hash 일치. 원본 설정은 꺼짐/기존 URL 그대로다. 원본 Packages/Project Settings diff 없음. 씬 재저장·GiungScene 확인/수정 없음.
- 검증: 최종 격리 Windows HTTP PlayMode **48/48 통과, 실패·생략 0**(`.utmp/remote-download/skill-verified.xml`). 원본 C# 7개 어셈블리 exit 0(`.utmp/skill-pilot/compile-latest.log`). 표 검사 **30/31**, 기존 `shipped JSON keeps combat values and blank passive columns: expected , actual SkillIcons/SkillIcon_10001` 실패 유지. 독립 리뷰 4개 지적을 수정하고 검증했다. 테스트 캐시 간섭은 고유 캐시 이름/정리로 분리했고 최종 테스트는 Android 빌드 종료 후 단독 수행했다.
- Android: 임시 복사본에서 ARM64 IL2CPP Development APK 실제 성공. baseline 76,430,118바이트, 같은 코드 로컬형 76,437,686바이트, 원격형 **76,433,550바이트**. 동일 코드 차이는 4,136바이트다. BuildReport에서 로컬형의 네 에셋/holder 포함과 원격형 제외 확인. 초기 증분 ZIP 잔여 데이터는 최종 새 패키징으로 제외했다. 네 파일 시범이며 전체 설치 용량 최적화가 아니다.
- 콘텐츠: Android 표준 Addressables 카탈로그·네 번들(합계 22,551바이트), release.json, content state와 Build Layout 생성. SHA 일치/중복 에셋 없음 확인. 보관용 state/layout은 개발 HTTP 서버에서 404로 비공개다. 원본 Addressables 그룹은 운영 구성으로 전환하지 않았다. Windows는 실제 파일로 만든 격리 테스트 fixture다.
- 산출물: `.utmp/skill-pilot/SkillPilot-remote-clean.apk`와 `.report.json`, `server/Android` 콘텐츠. 임시 생성물이므로 영속 근거는 `docs/AI/SkillPilotBuildValidation.md`에 수치·검증 범위를 기록했다. 재생성은 `tools/SkillPilotValidation/README.md`, 계획은 `docs/superpowers/plans/2026-11-17-skill-pilot-android.md`.
- 직접 확인: README의 검증 명령 실행 → 도구 종료 후 별도 fixture 서버 실행 → Tools > Remote Content > Settings의 Windows `/pilot/release.json`, `skill-pilot-v1`, 개발 HTTP 허용 → MainScene에서 Tools > Play From Title 켜고 Play → 타이틀 시작 → 용량/다운로드 승인 → 스킬 준비 후 로비. 캐시가 있으면 0바이트 정상. 첫 다운로드 재확인은 Play/서버 종료 → 검증 도구 실행(같은 fixture는 SkipFixture 가능) → 서버 재실행 → Play. 전체 캐시 삭제 불필요. 확인 후 원격 끄고 직접 MainScene은 Play From Title 해제.
- 오류/다음: Console 첫 오류, URL의 `/pilot/`, 호환 값, Windows 타깃과 기본 카탈로그, 개발 HTTP, 18763 포트를 확인한다. 원격 APK는 개발 loopback 주소라 현재 상태를 일반 설치·배포용으로 보지 않는다. 다음은 실제 MainScene 로딩/스킬 육안 확인, 사용자가 기기를 준비했을 때 설치/다운로드/재시작 검증이다. 이후 운영 HTTPS 호스팅 선정과 단독 패치/오프라인/이전 정상 릴리스 복구 정책을 확정·검증한다. AAB·기기·운영 CDN·실제 앱 재실행·화면 배치는 미검증이다.

## 2026-11-17 선택적 원격 시작·카탈로그·동의/재시도 연결

- 요청: 사용자가 다운로드 기반 확인 후 다음 단계 진행을 요청했다. 승인한 원격 배포 설계에 따라 기존 로딩 경로에 선택적 원격 준비를 연결했다. 계획은 `docs/superpowers/plans/2026-11-17-remote-startup.md`다.
- 상태 보존: 시작 조회는 `adressable-resources-loading`/`90c00c0`와 이전 단계 미커밋 변경·사용자 두 씬/meta 삭제였다. 작업 도중 이전 단계가 `de76099 다운로드 기반 API 구현`으로 커밋된 것을 확인했다. 에이전트가 커밋/체크아웃/복구하지 않았고 현재 HEAD는 `de76099`다. GiungScene은 읽거나 검증하지 않았다.
- 설정: 새 `RemoteContentSettings`는 기본 꺼짐이며 자동 asset 생성/운영 연결이 없다. `Tools > Remote Content > Settings`를 명시적으로 선택할 때만 꺼진 `Assets/Resources/RemoteContentSettings.asset`을 생성·선택한다. URL·앱 호환 계열·개발 HTTP 허용을 설정한다. HTTP는 Editor/Development Build와 설정 허용이 모두 필요하다. 원본 패키지/Project Settings/씬/프리팹은 변경하지 않았다.
- 원격 정보: `RemoteContentRelease`의 formatVersion=1, 정확한 플랫폼/앱 호환, contentVersion, catalogUrl, catalogSha256(64 hex), requiredLabel을 검증한다. ResourceManager partial은 HTTP manifest→SHA-256 확인된 카탈로그 디스크 캐시→로컬 Addressables 등록을 수행한다. manifest 64KiB/catalog 16MiB 수신 상한은 DownloadHandlerScript에서 넘치는 청크를 저장하지 않는 방식으로 제한한다. 요청 timeout 15초, redirect 금지다. 현재 설치 버전의 기본 바이너리 카탈로그를 사용한다.
- 수명: 같은 실행에서 하나의 릴리스 identity를 고정한다. Resource.Clear는 HTTP 요청을 abort/dispose하고 loaded locator를 제거한다. 등록 중 카탈로그는 취소 표시 후 실제 완료 콜백에서 늦은 locator와 handle을 정리하며, 새 등록은 이 정리가 끝나기를 기다린다. 디스크 캐시는 전체 삭제하지 않는다.
- 진입: Managers partial이 옵션 snapshot·이번 실행 릴리스·영속 준비 코루틴을 소유한다. 상태는 Disabled/CheckingRelease/LoadingCatalog/CheckingSize/AwaitingConsent/Downloading/Ready/Failed다. LoadScene은 원격 Ready/Disabled 이전에 기존 PrepareGame/목적지 전환을 호출하지 않는다. 실패는 TestReady로 우회하지 않고 버튼 재시도를 기다린다. 원격 Ready는 필수 번들의 디스크 준비이며 GameDataReady/실제 전투 표 준비와 다르다.
- UI: UI_LoadScene이 원격 모드일 때만 기존 로컬 TMP 폰트의 상태 패널을 런타임 생성한다. 추가 용량이 있으면 다운로드 동의를 받고, 바이트 진행과 실패·다시 시도 버튼을 표시한다. 기본 로컬 모드에는 생성하지 않는다. 기술 검증용 안내이며 게임 기획 팝업 내용을 확정한 것이 아니다. 실제 포인터 터치·화면 비율·한글 배치는 아직 눈으로 검증하지 않았다.
- 실제 검증: 변경 전 릴리스/카탈로그 API 부재로 24개 중 기존 14 통과/새 10 실패, Managers 연결 전 30개 중 24 통과/6 실패, LoadScene/UI 연결 전 32개 중 30 통과/2 실패를 확인했다. 최종 격리 Windows Editor PlayMode **40/40 통과, 실패·생략 0**. 실제 HTTP 릴리스·카탈로그·번들, 동의 전 미다운로드, UI 승인/재시도, 메타데이터 크기/redirect/hash, 등록 중 Clear→재등록→locator/handle 반환, 동의 대기/Ready 후 Clear, 다른 릴리스 거부를 확인했다. `.utmp/remote-download/startup-final.xml/.log`는 Git 제외다.
- 리뷰·컴파일: 독립 리뷰의 수신 메모리 상한 지적을 반영하고 빠진 수명 회귀를 보강했다. 원본 C# 7개 어셈블리 컴파일 exit 0(`startup-final-compile.log`). 격리 테스트는 Managers 주변 Data/UI/Sound/Scene 서비스만 경계로 대체하므로 원본 게임 전체 PlayMode/씬 검증은 아니다. 실제 Android APK/AAB·번들·기기·운영 CDN·앱 프로세스 재실행은 미검증이다. 유료 가입/결제/운영 배포는 하지 않았다.
- 직접 확인: 루트 PowerShell에서 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\RemoteContentValidation\RunUnity.ps1 -ResultName result` 실행 → XML Passed, 실패·생략 0 확인. 이전 사용자 PowerShell 실행 정책 오류는 이 실행에 한정한 예외로 해결한다. 처음/fixture 변경 후에는 SkipFixture를 쓰지 않는다. 상세 설정과 직접 Editor 확인은 `tools/RemoteContentValidation/README.md`에 있다.
- Editor 확인 순서: 검증 fixture 생성 → 별도 터미널에 loopback 서버 실행 → Play 종료/컴파일 완료 → Tools > Remote Content > Settings에서 Windows용 개발 설정 → 필요 시 현재 Windows 타깃의 로컬 기본 Addressables 카탈로그 빌드(Build Remote Catalog는 꺼짐 유지) → MainScene만 열고 Tools > Play From Title을 켜 Play → 타이틀 시작 영역 → 기존 로딩 화면의 용량·다운로드 버튼 → 승인 후 로비. 캐시가 있으면 0바이트로 동의 없이 진행할 수 있다. 서버를 끈 뒤 실패 안내, 서버 재시작 후 다시 시도를 확인한다. 확인 후 Use Remote Content를 끄고 MainScene 직접 테스트는 Play From Title을 해제한다.
- 오류 확인: Console 첫 오류, 설정 asset 이름/Use Remote Content/URL/HTTP 개발 허용, 원본 로컬 Addressables 기본 빌드·타깃, 18763 포트와 server-error.log, manifest/catalog.bin이 같은 빌드인지 순서대로 확인한다. 이 fixture는 Windows 전용이고 Android의 127.0.0.1은 PC가 아니므로 APK에 그대로 사용하지 않는다. 전체 캐시 삭제·씬 재저장·GiungScene 수정은 하지 않는다.
- 다음: 작은 실제 스킬 묶음(CombatSkillTable와 수살 10025 Texture/Frames/아이콘)의 공급 경로를 GUID 보존하며 이전하고 데이터·파생 Sprite 준비를 연결한다. 이번 전송 시범은 합성 TextAsset이며 실제 게임 리소스 원격 이전이나 설치 용량 절감이 완료된 상태가 아니다. 이후 Android 실제 크기 기준선·APK 기기 다운로드·실제 앱 재실행·리소스 단독 패치/복구 검증을 계속한다. 영속 정상 릴리스·오프라인/롤백 정책은 미정이며 자동 폴백하지 않는다.

## 2026-11-17 원격 다운로드 기반 API 및 HTTP 검증

- 사용자 승인: 설계 검토 완료 후 다음 단계 진행을 요청했다. 전체 원격 전환 중 첫 구현 단위를 다운로드 기반 API와 실제 HTTP 번들 검증으로 정했다. `docs/superpowers/plans/2026-11-17-remote-download-foundation.md`에 범위·인터페이스·후속 작업을 기록했다.
- 시작 상태: 브랜치 `adressable-resources-loading`, HEAD `90c00c0`. 이전 조사 문서 변경 외에 사용자가 삭제한 `GiungScene.unity`, `dongjinScenes.unity`와 각각 meta가 있었다. 삭제를 보존했으며 해당 씬 내용 확인·복구·체크아웃·커밋은 하지 않았다.
- 구현: 기존 `ResourceManager`를 partial로 확장하고 `ResourceManager.Downloads.cs`에 `GetDownloadSizeAsync(label, Action<long,string>)`, `DownloadDependenciesAsync(label, Action<long,long>, Action<bool,string>)`를 추가했다. 빈/누락 라벨 실패, 라벨/작업 종류별 동시 요청 공유, 실패 후 재시도, 바이트 진행, Clear 세대 방어, 대기자 이탈 후 핸들 정리를 지원한다. 다운로드는 디스크 캐시만 준비하며 기존 Load/Preload API와 메모리 캐시는 유지한다. `ResourceManager.Clear`에서 다운로드 요청도 정리하되 디스크 캐시는 삭제하지 않는다.
- 게임 연결 범위: LoadScene·씬·프리팹·설정·패키지·에셋 위치·게임 수치·MP는 변경하지 않았다. 현재 게임이 자동으로 원격 서버에 연결되는 상태는 아니다. 카탈로그 선택·사용자 동의 UI·릴리스 호환/복구·실제 스킬 공급 경로 이전은 아직 후속 단위다. 새 전역 매니저나 런타임 asmdef 이동은 없다.
- 검증 도구: `tools/RemoteContentValidation/RunUnity.ps1`가 원본과 별개 `.utmp/remote-download/project`에서 실제 ResourceManager를 컴파일한다. 표준 Addressables 공급자와 loopback HTTP 검증 번들로 확인한다. 원본 프로젝트의 두 번째 Unity는 열지 않았다. 처음 sandbox 실행은 라이선스 초기화 대기라 테스트 미시작이었다. 해당 검증 프로세스만 종료하고 권한을 허용한 격리 실행으로 검증했다. 원본 Play From Title 설정은 변경하지 않았다.
- 테스트: API가 없는 변경 전 PlayMode **9/9 실패**를 확인했다(새 API 부재 단언). 구현 후 기본 **9/9**, 취소·캐시·이탈·예외·복구 확대 후 **14/14 통과**했다. 독립 리뷰의 실제 전송 중 취소 지적에 따라 `0 < received < total` 시점의 Clear와 같은 라벨 새 요청 완료를 검증하도록 보강했고, HTTP 실패 구간은 예상 `/missing`의 404 예외만 허용했다. 대기자 이탈 시 레지스트리 제거와 작업 핸들 반환도 추가 확인한다. 최종 XML·로그는 `.utmp/remote-download/final.*`이며 Git 제외다. 전체 원본 프로젝트 PlayMode/씬 테스트는 이번에 실행하지 않았다.
- 컴파일: 기존 `tools/AndroidReadinessValidation/RunCompile.ps1`로 변경 전·후 7개 어셈블리 컴파일 exit 0(플러그인, Combat, Enemy, Boss, Encounter, Assembly-CSharp, Assembly-CSharp-Editor). 새 partial도 포함했다. 이는 전체 원본 소스의 C# 컴파일이며 실제 Android Player 빌드가 아니다. Android SDK/NDK/OpenJDK와 플랫폼 34/36 디렉터리는 확인했으나 도구 실행·APK/AAB·Android 번들·기기·운영 CDN은 미검증이다.
- 직접 확인: 프로젝트 루트 PowerShell에서 `& tools/RemoteContentValidation/RunUnity.ps1 -ResultName result` 실행 → `.utmp/remote-download/result.xml`의 Passed/실패·생략 0 확인. 번들 생성 후 재검증은 `-SkipFixture`를 사용할 수 있다. 원본 Unity Test Runner에서 이 HTTP 클래스는 환경 안내와 함께 생략된다. 실패 시 fixture-build.log, 결과 로그 첫 오류, server-error.log와 18763 포트 점유를 순서대로 본다. 전체 캐시는 삭제하지 않는다.
- 게임 보존 확인: Play 종료 → Console 첫 컴파일 오류 확인 → Tools > Play From Title 해제 → MainScene Play. 기존 HUD·스킬 동작이 유지돼야 하며 새 다운로드 UI는 아직 없다. 이번 세션에서 실제 MainScene Play를 검증했다고 주장하지 않는다. GiungScene은 제외한다.
- 다음: 호환 릴리스 정보와 카탈로그 선택·다운로드 동의/재시도 UI를 기존 Managers/LoadScene에 연결하고, 작은 실제 스킬 묶음 공급 경로를 이전한다. Android 실제 크기 기준선·APK 기기 다운로드·캐시 재실행·리소스 단독 업데이트·복구 검증을 계속한다. 유료 호스팅 가입/결제·운영 배포는 하지 않았다.

## 2026-11-17 Android 첫 다운로드·원격 리소스 패치 조사 및 설계 초안

- 사용자 목표: Android 출시 시 작은 최초 설치, 첫 실행 콘텐츠 다운로드, 출시 후 스킬 수치·그림·사운드의 앱 업데이트 없는 패치. 이번 승인 범위는 포함 경로·용량 조사와 설계 문서 작성까지다. 런타임 이전이나 원격 배포는 하지 않았다.
- 시작 상태: 실제 조회한 브랜치 `adressable-resources-loading`, HEAD `90c00c0`, 시작 시 Git 변경 없음. 브랜치 전환·커밋은 하지 않았다. Unity 6000.5.0f1 / Addressables 2.9.1 유지. GiungScene 내용은 읽거나 검증하지 않았다.
- 산출물: `docs/AI/AndroidResourceLoadingAudit.md`, `docs/AI/ResourceLoadingInventory.csv`(3,327행), `docs/AI/ResourceLoadingInventory.json`, `docs/superpowers/specs/2026-11-17-android-remote-content-design.md`. 문서는 검토용 초안이며 구현 승인은 아직 받지 않았다.
- 조사: meta·GiungScene을 제외한 Assets 원본 75.87 MiB. 실제 런타임 Resources는 513개/11.60 MiB이고 `Assets/2.Resources`는 자동 포함 폴더가 아니다. 4개 활성 씬과 Resources에서 시작한 GUID 후보 합집합은 원본 34.68 MiB다. 이는 APK/AAB·설치 크기·실행 메모리·절감량이 아니다. 도달하지 않은 파일을 미사용/삭제 가능으로 판단하면 안 된다. CSV·JSON에 집계 기준과 제한을 기록했다.
- 현재 코드: 타이틀→로딩→로비→로딩→MainScene. LoadScene은 preloadLabel 빈 값/requireSkillData=false다. Addressables 그룹은 비어 있고 Build Remote Catalog 꺼짐, Remote.LoadPath 미정이다. Assets/0.Scripts에서 직접 Resources.Load/LoadAll 호출 20곳/11파일. 실제 CombatSkillTable·PlayerStatTable을 별도 SkillData 준비와 혼동하지 않는다.
- 설계 방향: 기존 Managers/ResourceManager를 확장한다. 호환 릴리스 선택 → 디스크 다운로드 → 필요한 에셋 메모리 로딩 → 파생 Sprite/데이터 검증을 분리한다. 프로세스 단위 릴리스 고정, 구버전 앱 분리, 카탈로그 자동 갱신 제어, 이전 정상 릴리스 보존과 재시작 복구를 제안했다. CDN 업체·목표 용량·오프라인 정책·팝업 문구는 미정이며 수치·MP·전투 규칙은 바꾸지 않는다.
- 다음 구현 시범 후보: 기존 CombatSkillTable.json과 수살(10025)의 WaterArrow Texture+Frames JSON 및 실제 Skill_10025.png. 표의 SkillIcon_10025 키는 현재 fallback에 의존하므로 매핑 계약부터 확인한다. MainScene 전체 원격 이전은 첫 시범 범위가 아니다.
- 검증: 문서·CSV/JSON 수치 일치, 3,327행, 코드 호출 수 20, 로컬 문서 링크 6개 확인. 별도 구현 관점 검토에서 중요 미해결 질문 없음. 실제 Unity 컴파일·자동 테스트·Play 실행 0개. Android SDK/빌드 지원·AAB·카탈로그·번들·CDN·기기는 미검증이다. 과거 테스트 통과 수를 이번 결과로 재사용하지 않는다.
- 직접 확인: 조사 보고서 → 설계 초안 순서로 읽는다. Unity Play 종료 → Window > Asset Management > Addressables > Groups에서 빈 그룹, Settings의 Build Remote Catalog 꺼짐을 읽기만 확인한다. Tools > Play From Title 해제 후 MainScene의 기존 HUD/적 참조를 Inspector에서 확인할 수 있다. 이번 변경으로 버튼·씬·게임 동작이 바뀌면 안 된다. 불일치 시 현재 Git 상태/Build Profile/해당 meta GUID와 Console 첫 오류를 확인한다. 씬 저장·GiungScene 검증은 하지 않는다.
- 다음: 사용자의 설계 검토 후 구현 계획 작성. 이어서 Android 실제 크기 기준선과 작은 원격 다운로드 시범을 검증한다. 기존 MainScene 타이머 실플레이·화면 비율 검증도 그대로 남아 있다.

## 2026-11-17 MainScene 타이머 배경·TMP 디지털 폰트 적용

- 사용자 작업 기준: 앞으로 씬 작업은 **MainScene만** 한다. GiungScene은 무시하고 수정·검증하지 않는다. 로컬 `AGENTS.md`에도 기록했다.
- 요청: Canvas Timer를 첨부 이미지처럼 표시하고 `2.Resources`의 타이머 배경을 사용한다. Legacy Text를 TMP로 교체하고, 보스 등장 시 안내 문구 대신 03:00·06:00·09:00·12:00·15:00·18:00 숫자를 유지한다.
- 구현: `MainScene/Canvas/Timer`는 기존 타이머 배경 Sprite(`Assets/2.Resources/UI/실제 사용 UI/Ingame_UI_TImer.png`)의 Image다. 자식 `Digits`는 하늘색 `TextMeshProUGUI`이며 고정 크기 46, 중앙 정렬, 줄바꿈 없음이다. 앵커·피벗은 **우측 상단**(Anchor 1,1 / Pivot 0.5,1), 위치는 (-250, -30), 크기는 배경 비율에 맞춘 208.5×99, 스케일 1이다. (정정 2026-12-03: 기존 기록의 "상단 중앙의 기존 앵커·위치 유지"는 사실과 달랐다. 커밋 `90c00c05`에서 상단 중앙 앵커(0.5,1)·위치 (50,-30)·600×70·스케일 1.5가 위 값으로 바뀌었다.) 배경과 글자는 Raycast Target을 끈다. 기존 Timer·뷰·label fileID와 Boss Encounter 참조는 보존했다. 씬을 전체 재저장하지 않고 Timer 블록만 교체했다. GiungScene 파일은 수정하지 않았다.
- 폰트: 제작자 공식 배포 `https://github.com/keshikan/DSEG/releases/tag/v0.46`의 `DSEG7Classic-Regular.ttf`와 `DSEG-LICENSE.txt`를 `Assets/UI/Fonts`에 임포트했다. 이미지와 같은 7세그먼트 형태로 선택했으며, 이미지의 정확한 원본 폰트명으로 확정한 것은 아니다. Unity에서 `DSEG7 Classic Timer SDF.asset`을 생성했다. 512×512 정적 SDF, 숫자 0~9와 콜론 11글자가 포함되어 OS 폰트에 의존하지 않는다. 라이선스는 SIL OFL 1.1이다.
- 코드: `EncounterTimerView.label`은 `TMP_Text`다. `DisplayChanged`로 기존 진행 시간을 표시하며 보스 안내 문구와 OS 동적 폰트 생성을 제거했다. Encounter 및 테스트 asmdef에 `Unity.TextMeshPro` 참조를 추가했다. 보스 일정·진행 타이머 정지·처치 후 재개는 이미 구현돼 있어 수정하지 않았다. 보스 때문에 `Time.timeScale`을 0으로 설정하지 않는다.
- 기존 상한: Director의 진행 시간은 18분이 최대다. 3~15분 보스 처치 후 숫자가 재개되고, 마지막 보스 처치 후에도 기존 규칙대로 18:00을 유지한다. 최종 승리 연결이나 게임 진행 시간 연장은 이번 범위에서 변경하지 않았다.
- 검증: Unity 6000.5.0f1의 별도 최소 검증 프로젝트에서 실제 Combat·Enemy·Boss·Encounter 코드를 컴파일했다. 새 회귀 테스트가 수정 전 `03:00` 대신 `보스를 처치하세요.`를 출력하며 실패함을 확인했다(26개 중 25 통과·1 실패). 변경 후 `BossEncounterScheduleTests` PlayMode **26/26 통과, 실패·생략 0**. 새 테스트는 6개 등장 시각의 숫자 유지, 전투 시간 흐름, 처치 후 Director 재개와 3~15분 숫자 재개, 뷰 재활성화를 확인한다.
- 에셋 검증: MainScene의 실제 Timer 직렬화 블록을 추출해 격리 Unity에서 읽고 TMP·label·배경·정적 폰트·11글자·머티리얼/셰이더 참조 및 18:00 글자 폭을 확인했다. 별도 Canvas에서 03:00 미리보기를 렌더링해 배경·글꼴을 눈으로 확인했다. 전체 MainScene Play, 화면 비율별 HUD, Android 빌드/기기는 미검증이다. 임시 XML·로그·미리보기는 `.utmp/timer`에 있으며 Git에 추가하지 않는다.
- 변경 보존: 시작 시 사용자 변경이 있던 두 AllIn1SpriteShader 셰이더, URP 전역 설정, EditorBuildSettings, ProjectSettings는 SHA-256이 시작 시와 같다. 브랜치는 확인 시 `main`, HEAD `ed148e6`이며 커밋·브랜치 전환하지 않았다.
- 직접 확인: Play 종료 후 Unity 임포트 완료 → Console 첫 오류가 없는지 확인 → `Tools > Play From Title` 해제 → **MainScene** 열기 → Hierarchy `Canvas > Timer > Digits`의 `TextMeshProUGUI`와 `DSEG7 Classic Timer SDF` 연결 확인 → Play. 상단 Timer가 파란 테두리 배경과 하늘색 `00:00`으로 시작하고 시간이 증가해야 한다.
  1. 빠른 확인은 Hierarchy에서 `EnemySpawnDirector` 컴포넌트를 찾아 Inspector의 컴포넌트 메뉴 `테스트/진행시간 30초 앞으로`를 사용한다. 레벨업/일시정지 팝업은 먼저 닫는다. 현재 시간 기준으로 3분 경계까지 진행한다.
  2. 보스 등장 때 `03:00`이 유지되고 안내 문구는 없어야 한다. 플레이어와 보스는 계속 움직여야 한다.
  3. 보스를 처치하면 `03:01` 이후로 다시 증가한다. 이후 06:00·09:00·12:00·15:00에서도 동일하다. 마지막 18:00은 기존 진행 상한이다.
- 이상 시: Console 첫 오류, Timer의 Encounter 참조, Digits의 TMP Font Asset/Material, Timer Image의 Source Image를 확인한다. 숫자가 안 바뀌면 일시정지·레벨업 팝업과 `EnemySpawnDirector.IsPaused`를 확인한다. 이전 Legacy 표시가 보이면 MainScene을 다시 열고 확인한다.
- 다음: MainScene 실제 Play에서 HUD 배치·화면 비율 및 보스 처치 후 재개를 확인한다. 이후 작업도 GiungScene은 제외한다.

## 2026-11-16 물 스킬 원·고리·부채·탄환을 pixelfx로 구분

- 요청: 모양을 나눈 것은 유지하고, 불 그림에 물 색만 입히지 말고 pixelfx로 불 스킬과 다르게 보이게 한다.
- 그림: 관통 직선 10개는 기존 물줄기다. 나머지 20개는 같은 파일 이름으로 다시 구웠다. 탄환은 파란 물방울이 꼬리를 끌며 반복한다. 원은 잔물결·채워진 수압·물기둥·소용돌이다. 고리는 속이 빈 거품 띠다. 부채는 여러 갈래 물줄기, 호는 휘어진 물 장막이다. 불꽃 혀·불씨는 없다. 피해·판정·사거리·MP는 바꾸지 않았다. 플레이테스트용 그림이며 확정 연출이 아니다.
- 에셋: `Assets/Resources/LightSkills/Fx`의 해당 20장과 `Frames` JSON. 탄환 5개는 loop·reach 0. 범위 15개는 한 번 재생·reach 80·피벗은 원·고리는 가운데, 부채·호는 시전자. Point·무압축·PPU 32. 기존 meta가 있어 GUID는 유지된다. 직선 10장과 불 이펙트는 다시 굽지 않았다.
- 굽기: `tools/PixelFxBake/skills/water-shapes.js`. `water.js`는 직선 10개만 남긴다. repo 루트에서 `node tools/PixelFxBake/export-skills.mjs --only WaterArrow,RapidCurrent,...`(이름은 소스의 `effects`). `--preview`는 `.utmp/pixelfx-preview`만 만든다.
- 코드: `LightSkillVisuals.BakedClipName`이 물 스킬 30개를 다시 연결한다. 탄환은 반복 그림이라 날아가고, 원·고리는 돌리지 않으며 원점에서 reach까지가 사거리다.
- 검증(이번 변경에 실제 실행): 미리보기 8종을 눈으로 확인한 뒤 20장을 구웠다. JSON의 loop·reach·피벗이 위와 같다. Unity 임포트·Play·자동 테스트 0. 스킬 표는 안 바꿔서 표 검증은 다시 돌리지 않았다.
- 직접 확인: Play 종료 → Unity가 `Assets/Resources/LightSkills/Fx`를 다시 읽은 뒤 Console 오류 없음. `PressureLance`가 Sprite·Point·PPU 32·Compression None·Max Size 2048인지 본다. `Tools > Play From Title` 해제 → `MainScene` Play → `테스트/원하는 카드 고르기`.
  1) `수살`(10025)은 파란 물화살이 날아가다 처음 맞는 적에서 멈춘다. 불꽃이 아니다.
  2) `수압 파문`(10029)은 발밑이 채워진 푸른 원이다. `잔물결`(10023)은 동심 물결, `심연 소용돌이`(10033)는 소용돌이, `대해의 고리`(10032)는 속이 빈 거품 띠다.
  3) `급류 부채`(10028)는 좁게 갈라진 물줄기, `심해 일섬`(10035)은 넓은 물 장막이다.
  4) `물줄기`(10022)는 예전 관통 물줄기다.
- 이상 시: Console 첫 오류와 `[LightSkillVisuals] 구운 시트 크기가 정보와 다릅니다`. 불꽃이면 `BakedClipName`이 그 ID를 반환하는지, 흐리면 Filter Mode, 원 크기가 판정과 다르면 JSON `reach`가 80인지 확인한다.
- 다음: 실제 Play로 원·고리·부채가 판정과 같은 크기인지 본다.

## 2026-11-16 물 스킬을 관통만 쓰지 않게 나눔

- 요청: 물 스킬이 관통 직선만 반복해서 스킬끼리 차이가 없다.
- 데이터: 약공격 10022~10036, 강공격 20016~20030. 30개 중 관통 직선은 10개만 남겼다. 나머지는 이미 있는 판정으로 나눴다. 탄환은 날아가다 처음 맞는 적에서 멈추고, 여러 발은 조금씩 벌어진다. 원은 발밑, 고리는 몸 둘레의 띠, 부채는 좁은 전방, 호는 넓은 전방이다. 피해·MP·차징·등급·슈퍼아머·패시브 쿨타임은 그대로다. 플레이테스트용 배치이며 확정 밸런스가 아니다.
  - 직선: 물줄기, 삼연 물창, 수창, 창류, 대해의 창, 물결 찌르기, 대해 창격, 심연 관통, 천수 관통, 종언의 물줄기.
  - 탄환: 수살 1발, 연속 물살 3발, 사중 관류 4발, 이중 수창 2발, 긴 수주 1발.
  - 원: 잔물결, 수압 파문, 연타 수주, 심연 소용돌이, 수압 연타, 심해 파문, 대해 파도.
  - 고리: 대해의 고리, 해일 고리.
  - 부채: 급류 부채, 급류 돌파. 호: 심해 일섬, 수압 일섬, 횡단 수류, 절해 일섬.
- 이름: 모양이 달라진 것만 바꿨다. 급류 관통→급류 부채, 수압 창→수압 파문, 대해의 선→대해의 고리, 심연창→심연 소용돌이, 해일 직선→해일 고리, 심해 수창→심해 파문, 대해 관통→대해 파도.
- 그림: 당시에는 직선 10개만 기존 물줄기이고, 나머지는 기본 그림에 물 색을 입혔다. 카드 아이콘은 원·고리·부채·여러 발로 다시 그렸다. 그 20개는 바로 위 항목에서 pixelfx로 다시 구웠다.
- 검증(이번 변경에 실제 실행): `CombatSkillTableValidation` **30/31**. 새 검사 `water skills use shots, bursts, fans and rings as well as lines`와 엑셀·JSON 필드 일치는 통과했다. 실패 1개는 `shipped JSON keeps combat values and blank passive columns`로, 10001 아이콘이 빈 칸이길 기대하는데 JSON은 `SkillIcons/SkillIcon_10001`이다. 변경 전과 같은 기존 검사이고 이번 모양 변경과 무관하다. Unity 임포트·Play·자동 테스트 0.
- 직접 확인: 엑셀이 `SkillDatatable.xlsx`를 열고 있었다면 저장하지 말고 닫은 뒤 다시 연다. Unity 임포트 후 Console 오류 없음 → `Tools > Play From Title` 해제 → `MainScene` Play → `CombatUI`의 `테스트/원하는 카드 고르기`.
  1) `물줄기`(10022)는 예전처럼 조준 방향 직선 안의 적을 관통한다. 옆의 적은 맞지 않는다.
  2) `수살`(10025)은 날아가다 처음 맞는 적에서 멈춘다. 그 뒤의 적은 맞지 않는다. `연속 물살`(10026)은 세 발이 조금 벌어진다.
  3) `잔물결`(10023)은 발밑 원 안의 적만 맞는다. `대해의 고리`(10032)는 몸 바로 옆이 아니라 둘레 띠만 맞는다.
  4) `급류 부채`(10028)는 좁은 전방, `심해 일섬`(10035)은 더 넓은 전방이다. 뒤의 적은 맞지 않는다.
- 이상 시: Console 첫 오류, JSON `10023`의 `AreaType`이 `Circle`인지, `10022`는 `Line`인지. 직선이 아닌 스킬에 물줄기가 보이면 `LightSkillVisuals.BakedClipName`이 그 ID를 아직 반환하는지 확인한다.
- 다음: 실제 Play로 원·고리·부채의 크기 체감. 전용 물 그림은 위 항목에서 구웠다.

## 2026-11-16 물속성 스킬 pixelfx 관통 이펙트

- 요청: 만든 물 스킬에 pixelfx 인게임 이펙트를 붙인다.
- 그림: 약공격 10022~10036, 강공격 20016~20030. 시전자에서 조준 방향으로 뻗는 파란 물줄기이고, 끝에서 물보라가 난다. 연타는 표의 타격 수·간격마다 다시 뻗는다. 화살·창·물기둥·일섬·두 줄은 머리 모양이 다르다. 피해·판정·사거리·MP·쿨타임은 바꾸지 않았다. 첫 프레임에 이미 상당 부분 뻗어 있고, 맞는 시점은 예전과 같이 바로다. 플레이테스트용 그림이며 확정 연출이 아니다.
- 에셋: `Assets/Resources/LightSkills/Fx/<이름>.png` 30장과 `Fx/Frames/<이름>.json`. 전부 Point·무압축·PPU 32·reach 240·30fps·한 번 재생. 가장 긴 시트는 TidalLine(29프레임). 구울 때 기존 불 이펙트 시트는 다시 쓰지 않았다.
- 굽기: `tools/PixelFxBake/skills/water.js`. pixelfx 물 팔레트와 물방울(`bead`)을 쓴다. repo 루트에서 `node tools/PixelFxBake/export-skills.mjs --only WaterJet,RipplePierce,...`(이름은 소스의 `effects`). `--preview`는 `.utmp/pixelfx-preview`만 만든다. 기존 meta가 있으면 GUID를 유지한다.
- 코드: `LightSkillVisuals.BakedClipName`에 30개 ID를 연결했다. `LightSkillFx`는 구운 그림이 있으면 그 시트를 조준 방향으로 돌리고, 원점에서 끝까지가 스킬 사거리가 되게 같은 비율로 키운다. 시트나 JSON이 없으면 예전 직선 그림에 물 색이 입혀진다.
- 검증(이번 변경에 실제 실행): 미리보기 6종을 눈으로 보고 반투명 점선을 불투명 물줄기로 고친 뒤 30장을 다시 구웠다. 시트 크기와 JSON 격자 일치, reach 240, loop 아님, Point·PPU 32, 코드 이름 30개 일치, 새 GUID 60개 충돌 0. Unity 임포트·Play·자동 테스트 0. 스킬 표 수치는 안 바꿔서 표 검증은 다시 돌리지 않았다.
- 직접 확인: Play 종료 → Unity가 `Assets/Resources/LightSkills/Fx`의 새 PNG·JSON을 읽은 뒤 Console 오류 없음. Project에서 `WaterJet`이 Sprite·Point·PPU 32·Compression None·Max Size 2048인지 본다. `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `CombatUI`의 `CombatPopupController` 메뉴 `테스트/원하는 카드 고르기`.
  1) `물줄기`(10022)는 조준 방향으로 파란 물줄기가 사거리 끝까지 뻗고, 끝에서 물보라가 난다. 옆의 적은 맞지 않는다.
  2) `삼연 물창`(10024)은 같은 직선을 세 번 다시 뻗는다. `연타 수주`(10031)는 마디가 있는 물기둥이다.
  3) `수살`(10025)은 화살촉, `천수 관통`(20026)은 가는 바늘, `대해 관통`(20030)은 두 줄이다.
  4) 강공격 `물결 찌르기`(20016)는 차징 뒤 더 짧은 사거리의 두꺼운 물결이다.
- 이상 시: Console 첫 오류와 `[LightSkillVisuals] 구운 시트 크기가 정보와 다릅니다`(해당 PNG의 Max Size). 예전 직선 그림이면 `Fx/<이름>.png`와 `Fx/Frames/<이름>.json`이 둘 다 임포트됐는지, 흐리면 Filter Mode, 길이가 판정과 다르면 JSON `reach`가 240인지 확인한다.
- 다음: 실제 Play로 두께·길이·연타 간격 체감. 소스 수정 후 위 굽기 명령으로 다시 구울 수 있다.

## 2026-11-16 물속성 스킬 아이콘 30개

- 요청: 물 약공격 10022~10036, 강공격 20016~20030 데이터로 카드 아이콘을 만든다.
- 그림: 32×32 투명 픽셀 문양을 등급 테두리 64×64 중앙 (16,16)에 붙였다. 문양은 `Assets/2.Resources/Art/SkillIcons/SkillIcon_<ID>.png`, 카드 그림은 `Assets/Resources/SkillIcons/Skill_<ID>.png`. 등급 색은 기존 프레임과 같다. Common 회색, Uncommon 초록, Rare 파랑, Epic 보라, Legendary 금색, Mythic 주황빨강. 다시 구우려면 `node tools/WaterSkillIcons/bake.mjs`. 기존 meta가 있으면 GUID를 유지한다.
- 연결: JSON `Icon`과 엑셀 Skill_Icon(G열)은 `SkillIcons/SkillIcon_<ID>`. 약공격 LightSkilltable 24~38행, 강공격 HeavySkilltable 18~32행. 화면은 그 키가 Resources에 없으면 `SkillIcons/Skill_<ID>`를 쓴다. 기존 46개 아이콘·PPT는 바꾸지 않았다. 물 그림은 PPT에 넣지 않았다.
- 모양: 오른쪽 위를 향한 파란 관통선이다. 연타는 선을 겹치고, `연타 수주`(10031)·`긴 수주`(20022)만 세로 물기둥이다. 플레이테스트용 그림이며 확정 아트가 아니다.
- 검증(이번 변경에 실제 실행): 문양 30장 32×32, 카드 30장 64×64. meta 60개의 GUID 충돌 0, Sprite·Point·PPU 100. JSON 30개와 엑셀 G열 30개가 같은 경로. `CombatSkillTableValidation` **29/30**. 실패 1개는 `shipped JSON keeps combat values and blank passive columns`로, 10001 아이콘이 빈 칸이길 기대하는데 JSON은 `SkillIcons/SkillIcon_10001`이다. 변경 전에도 같았고 물 아이콘과 무관하다. `tools/SkillIconValidation`은 `Validation.csproj`가 없어 실행하지 못했다. Unity 임포트·Play·자동 테스트 0.
- 직접 확인: 엑셀이 `Document/SkillDatatable.xlsx`를 열고 있었다면 저장하지 말고 닫은 뒤 다시 연다. G24가 `SkillIcons/SkillIcon_10022`여야 한다. Unity가 새 PNG를 읽은 뒤 Console 오류 없음 → `Tools > Parse Combat Skill Table`은 전투 스킬 76개이고, 다시 내보내도 물 아이콘 칸이 비면 안 된다. `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `CombatUI`의 `CombatPopupController` 메뉴 `테스트/원하는 카드 고르기`.
  1) `물줄기`(10022)는 회색 테두리에 파란 대각 물줄기.
  2) `삼연 물창`(10024)은 초록 테두리에 세 줄.
  3) `연타 수주`(10031)는 보라 테두리에 세로 물기둥.
  4) 강공격 `물결 찌르기`(20016)는 회색 테두리에 짧고 두꺼운 물줄기.
- 이상 시: Console 첫 오류, `Assets/Resources/SkillIcons/Skill_10022` 임포트가 Sprite·Point인지. 표의 Icon이 비어 있으면 같은 폴더의 `Skill_<ID>`로 대신 그려진다. 엑셀을 연 채로 두었다면 예전 파일을 저장해 G열이 지워졌을 수 있다.
- 다음: 실제 Play로 카드와 보유 목록에 같은 그림이 보이는지 확인. 타격 이펙트는 위 `물속성 스킬 pixelfx 관통 이펙트`에 있다.

## 2026-11-16 인게임 설정 버튼 이미지를 Pause로 교체

- 요청: 게임 안 설정 버튼 그림을 `Ingame_UI_Button_Pause`로 바꾼다.
- 변경: `Assets/1.Prefabs/CombatUI.prefab`의 `PauseButton` Image만 교체. 기존 톱니(`Ingame_UI_Button_System_0`) 대신 세 줄 메뉴(`Ingame_UI_Button_Pause_0`, GUID `6906aba2`). 위치·크기 80×80·클릭·색 전환은 그대로다. 씬 Override는 이 스프라이트를 덮어쓰지 않는다. 일시정지 팝업 안의 다른 설정 버튼은 바꾸지 않았다.
- 검증: Unity 임포트·Play·자동 테스트 0. 스프라이트 참조만 변경.
- 직접 확인: Play 종료 → Unity가 프리팹을 다시 읽은 뒤 Console 오류 없음 → `Tools > Play From Title` 해제 → `MainScene` Play. 화면 오른쪽 위 설정 버튼이 톱니 대신 보라색 세 줄 메뉴여야 한다. 누르면 기존처럼 일시정지 창이 열린다.
- 이상 시: Hierarchy `CombatUI` > `PauseButton`의 Image 스프라이트가 `Ingame_UI_Button_Pause_0`인지, 씬에 스프라이트 Override가 생겼는지 확인한다.

## 2026-11-16 공격 스킬 레벨 3→7, 4부터 특수 강화

- 요청: 스킬 레벨 상한을 7로 올리고, 4부터는 범위·투사체 개수 같은 특수 강화가 붙게 한다. 이어서 그 종류는 레벨 번호와 상관없이 무작위로 나오게 했다.
- 규칙: 1=피해 ×1, 2=×1.2, 3~7=×1.5. 4~7은 피해를 더 올리지 않는다. 카드를 만들 때 모양별 후보 둘 중 하나를 균등하게 고르고, 그 문구가 선택 결과에 그대로 저장된다. 리롤하면 스킬과 함께 다시 뽑는다. 같은 종류가 여러 번 나와도 되며, 한 번은 항상 같은 폭이다. 플레이테스트 초기값이며 기획 확정 수치가 아니다. 버튼 시전·보유 패시브·강공격 해제가 저장된 강화를 같이 쓴다. 플레이어 스탯 카드의 투사체 수·기술 범위는 그 위에 그대로 곱해진다.
  - 투사체(화염 연사처럼 시전 시 탄환으로 바뀌는 스킬 포함): 발수 +1, 사거리 ×1.25. 탄 두께는 그대로다.
  - 원·고리·직선: 범위 ×1.25(직선은 길이·두께), 타격 +1.
  - 부채·호: 범위 ×1.25, 각도 ×1.25.
- 코드: `PlayerLoadout.MaxAttackSkillStack=7`, `attackSkillUpgrades`에 고른 순서를 저장. `LightSkillCast.RollUpgrade`·`WithUpgrade`·`DescribeNext`. `Player.PrepareSkill`이 저장된 강화 뒤에 스탯 배율을 넣는다. 전략 스킬은 예전처럼 1회 등록이다. 씬·프리팹·표 수치·엑셀은 바꾸지 않았다.
- 검증(이번 변경에 실제 실행): `PlayerLoadoutValidation` **6/6**. `CombatSkillTableValidation` **29/30**. 실패 1개는 `shipped JSON keeps combat values and blank passive columns`로, 10001 아이콘이 빈 칸이길 기대하는데 JSON은 `SkillIcons/SkillIcon_10001`이다. 변경 전 인수인계와 같은 기존 검사이고 이번 무작위 강화와 무관하다. 새 검사 `special upgrades roll by shape and stack independent of level`는 통과했다. Unity 임포트·Play·자동 테스트 0.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 오류 없음 → `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `CombatUI`의 `CombatPopupController` 메뉴 `테스트/원하는 카드 고르기`.
  1) `불꽃 탄환`(10001)을 세 번까지는 `강화 1→2 (피해 ×1.2)`, `강화 2→3 (피해 ×1.5)`다. 네 번째부터는 `투사체 1→2` 또는 `사거리 ×1.25` 중 하나가 뜬다. 카드에 적힌 대로 발사된다.
  2) 같은 스킬을 다시 고르면 4·5·6·7 어느 레벨이든 두 종류가 다시 나올 수 있다. 같은 종류가 겹치면 그 폭만큼 더 붙는다. 7이면 그 카드는 빠지고 상태창은 `Lv.7`이다.
  3) `화염 강타`(10003)·`화염창`(10005)은 `범위`/`길이·두께` 또는 `타격 +1`. `화염 부채`(10011)는 `범위` 또는 `각도`. 리롤하면 그 칸의 문구가 바뀔 수 있다.
- 이상 시: Console 첫 오류, 카드의 `강화 n→n+1` 문구, 상태창 `Lv.n`. 고른 효과와 발사가 다르면 그 스킬의 저장 강화와 `PrepareSkill`을 확인한다.
- 다음: 실제 Play로 발수·사거리·연타가 카드와 맞는지 체감. 후보를 늘리거나 배율을 바꾸려면 별도 확정.

## 2026-11-16 물속성 약·강공격 15개씩 추가

- 요청: 불은 폭발, 물은 관통. 약공격·강공격 물 스킬을 15개씩 데이터로 만든다.
- 데이터: `Document/SkillDatatable.xlsx`와 `Assets/Resources/Data/CombatSkillTable.json`. 약공격 10022~10036, 강공격 20016~20030. 전부 `ELEM_WATER`, 범위 `Line`. 직선 안의 적을 한 번에 맞히고, 타격 수가 2 이상이면 같은 직선을 다시 때린다. 너비는 두께, 길이는 거리. 약공격은 Instant·쿨타임 0, 강공격은 Charge 0.45~0.95초. 기존 불·얼음·바람·땅·전기·전략 46개의 수치·아이콘은 바꾸지 않았다.
- 수치: 같은 등급 불 스킬의 현재 표 폭(MP·기본 피해·계수·패시브 쿨타임)에 맞춘 것이다. 기획이 확정한 밸런스가 아니다. 카드 아이콘은 `물속성 스킬 아이콘 30개`, 타격 그림은 `물속성 스킬 pixelfx 관통 이펙트`에 있다. 프리팹·사운드는 비었다.
- 등급: 약공격 Common 2, Uncommon 3, Rare 3, Epic 3, Legendary 3, Mythic 1. 강공격 Common 2, Uncommon 2, Rare 3, Epic 3, Legendary 2, Mythic 3. 슈퍼아머는 대해 창격·해일 직선·심연 관통·횡단 수류·천수 관통·심해 수창·종언의 물줄기·절해 일섬·대해 관통만 켜 두었다.
- 검증(이번 변경에 실제 실행): 기존 46개 필드 비교 불일치 0. `CombatSkillTableValidation` **28/29**. 실패 1개는 10001 아이콘이 빈 칸이길 기대하는 기존 검사이고, 변경 전 JSON도 `SkillIcons/SkillIcon_10001`이라 이번 물 스킬과 무관하다. 나머지 28개는 통과(엑셀·JSON 필드 일치, 관통 수치, 등급별 패시브 쿨타임, 레벨업 강공격 19장). Unity 임포트·Play·자동 테스트 0. 아이콘 검증 프로젝트 파일(`tools/SkillIconValidation/Validation.csproj`)이 없어 그 도구는 실행하지 못했다.
- 직접 확인: 엑셀이 `SkillDatatable.xlsx`를 열고 있었다면 저장하지 말고 닫은 뒤 다시 연다. Unity 임포트 후 `Tools > Parse Combat Skill Table`을 누르면 Console에 전투 스킬 76개가 보여야 한다. `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `CombatUI`의 `CombatPopupController` 메뉴 `테스트/원하는 카드 고르기`.
  1) 약공격 `물줄기`(10022)를 고르면 조준 방향으로 얇고 긴 직선 안의 적이 맞는다. 옆의 적은 맞지 않는다.
  2) `삼연 물창`(10024)은 같은 직선을 세 번 때린다.
  3) 강공격 `물결 찌르기`(20016)는 차징 후 더 짧은 직선을 관통한다.
- 이상 시: Console 첫 오류, JSON의 10022 `AreaType`이 `Line`인지, 엑셀 LightSkilltable 24행 이름이 `물줄기`인지. 타격 그림이 없으면 기존 직선 그림으로 대신 그려진다. 카드 아이콘 확인은 위 아이콘 항목을 본다.
- 다음: 실제 Play로 길이·두께·연타 간격 체감. 타격 그림은 위 `물속성 스킬 pixelfx 관통 이펙트`를 본다.

## 2026-11-16 보스 2페이즈 범위 타격 VFX를 pixelfx implosion으로 교체

- 요청: pixelfx `explosions/implosion`(`createFrame` → `createFx(implosion)` → `update`/`draw`/`composite`)으로 보스 2페이즈 원형 공격 타격 이펙트를 바꾼다.
- 에셋: `Assets/Resources/BossAttackVfx/Implosion_00`~`50`(208×184, Point, PPU 32, 피벗 중앙, 30fps, 약 1.65초). 빨강/암흑 팔레트로 구웠다. 안쪽 빨강 고리가 모이며 입자들이 빨려 들어가고, 잠깐 멈춘 뒤 십자 섬광과 충격파가 터진다. 마지막 프레임은 거의 비어 있다.
- 굽기: `tools/PixelFxBake/export-boss-implosion.mjs`. `.utmp/pixelfx`에 patch-gg/pixelfx(MIT)를 클론한 뒤 repo 루트에서 `node tools/PixelFxBake/export-boss-implosion.mjs`(`--preview`면 Assets에 쓰지 않고 `.utmp/pixelfx-preview/boss-implosion.png`만). 기존 meta는 유지해 GUID가 보존된다.
- 코드: `BossAttackHitVfx.ShowAreaBurst`가 Resources의 `Implosion_` 프레임을 이름순으로 재생한다. 크기는 기존과 같이 피해 반경(지름)에 맞춘다. 프레임이 없으면 예전 빨간 확산(`areaBurstSprite`)으로 대체한다. **등장 폭발(`ShowEntranceBurst`)·예고 원·충전 원·피해·판정·쿨타임·프리팹 직렬화 필드는 바꾸지 않았다.** 씬·프리팹·ProjectSettings·패키지 변경 없음.
- 실제 상태: main / `9e41d80` 기준 작업. 커밋·푸시·브랜치 전환 없음. 시작 시 미추적 `Document/~$SkillDatatable.xlsx`(Excel 잠금)만 있었고 건드리지 않았다.
- 검증(이번 변경에 실제 실행): 굽기 51프레임·미리보기 시트로 눈으로 확인, 신규 GUID 52개 프로젝트 내 충돌 0. Unity 임포트·컴파일·Play·자동 테스트 미실행(0개).
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 오류 없음 → Project에서 `Assets/Resources/BossAttackVfx/Implosion_00`이 Sprite·Point·PPU 32인지 확인 → `Tools > Play From Title` 해제 → `MainScene` Play → BeastZombie HP를 50% 이하로 낮춘다.
  1) 2페이즈 원형 예고(바깥 원 + 안쪽 충전)는 이전과 같다.
  2) 타격 순간에 예전 빨간 원 확산 대신 빨강 흡입→순간 정지→십자 섬광/충격파(약 1.65초)가 피해 반경 크기로 재생되어야 한다.
  3) 보스 등장의 큰 빨간 확산은 이전과 같아야 한다.
- 이상 시: Console 첫 오류, `BossAttackVfx/Implosion_*` 임포트, `BossAttackHitVfx`의 Area Burst Sprite(등장용), Phase Two Area Radius. 다시 구우려면 위 굽기 명령을 실행한다.
- 다음: 실제 Play로 크기·지속 시간 체감 확인. 예고 원까지 implosion 흡입 구간과 맞추거나 등장 폭발도 바꾸려면 별도 요청.
## 2026-11-17 BossController 간소화와 네 가지 오류 수정

- BossController를 899줄에서 752줄로 줄였다. 할퀴기·돌진 범위는 Assets/Editor/BossAttackRangeGizmos.cs의 DrawGizmo 콜백이 공개 범위 값을 읽어서 그린다. 기존 씬과 프리팹에서 연결 작업이 필요 없다. 직접 만든 Gizmo Mesh의 생성·캐시·파기 및 중복 사망 정리를 없앴다.
- 반복 원형은 패턴 1 한 타와 패턴 2 두 타의 실제 타격 콜백이 모두 실행됐으며 피해·패링 성공이 없을 때 예약한다. 할퀴기는 범위에 들어온 콜라이더에서만 수신자를 중복 제거한다. 돌진은 물리 대기 직후 타깃을 다시 확인하고 종료 경로에서 애니메이션을 정리한다. 스폰 세대가 바뀌면 기본 이동속도를 복원한다. 피해와 패턴 간격은 기본 필드를 덮어쓰지 않고 페이즈에 맞게 계산한다.
- 검증: Unity 참조 기반 Roslyn 어셈블리 6개와 새 기즈모 스크립트 컴파일 성공. 별도 최소 프로젝트의 Unity 6000.5.0f1 EditMode 10/10 통과, 실패·생략 0. 변경 전 동작은 소스로 대조했고 변경 전 격리 실행은 라이선스 서비스 연결 타임아웃으로 결과 없음. 원본 MainScene Play, Scene 뷰 렌더링, Android 검증은 미실행.
- 직접 확인: Tools > Play From Title 해제 → MainScene Play → Boss Encounter Controller의 ⋮ > 다음 보스 즉시 소환. BeastZombie 2페이즈에서 일반 할퀴기 3타를 모두 피하면 반복 원형을 쓰고, 한 타에 피해를 입거나 패링하면 패턴 1로 돌아간다. Scene 뷰 Gizmos를 켜면 빨간 할퀴기 부채꼴과 돌진 도착 반경이 보인다. 이상 시 Console 첫 오류, Animator의 ApplySlashDamage 이벤트, ActivePattern 및 Gizmos 토글을 확인한다.

## 2026-11-17 BossController 전체 코드 리뷰

- Test / 1ea7146의 작업 트리 기준으로 BossController 전체와 EnemyFollow, EnemyHealth, BossEncounterController, BeastZombie 프리팹과 패턴 테스트를 정적으로 확인했다. 게임 코드와 에셋 변경 없음. Unity 및 테스트 실행 0회.
- 검토 결과: 공격 애니메이션·타격 이벤트가 실행되지 않아도 패턴 1·2가 완료되어 반복 원형을 예약할 수 있다. 할퀴기 충돌체 중복 제거가 각도·거리 검사 전에 있어 멀티 콜라이더 대상은 유효 충돌체를 건너뛸 수 있다. 돌진은 FixedUpdate 대기 뒤 타깃 수명을 검사하지 않고 위치를 읽는다. 인스턴스 재사용 시 페이즈를 초기화하지만 2페이즈에 변경한 피해·이동속도·패턴 간격은 복원하지 않는다. 현재 일정은 회차별 새 인스턴스를 생성한다.
- 다음 확인: MainScene에서 Boss Encounter Controller의 다음 보스 즉시 소환으로 2페이즈 패링/일반 가드를 확인한다. 별도 테스트 복사본에서 할퀴기 이벤트 누락, 멀티 콜라이더, 돌진 도중 타깃 제거를 재현하고 Console 및 ActivePattern을 확인한다.

## 2026-11-17 레벨업 카드 선택 연출

- 카드 선택 즉시 122%로 키우고 창이 닫힐 때까지 크기를 유지한다. 0.08초 뒤부터 창 전체를 0.38초 동안 페이드아웃한다. 선택 즉시 보상은 한 번 적용되고, 팝업 완료는 연출이 끝난 뒤 처리한다. 연속 레벨업은 전투를 정지한 채 다음 카드로 교체한다.
- 검증: Unity 참조 기반 Roslyn 어셈블리 6개 컴파일과 diff 공백 검사 통과. Unity Play 및 테스트 실행 0회.
- 직접 확인: Tools > Play From Title 해제 → MainScene Play → CombatUI > CombatPopupController의 ⋮ → 테스트/경험치 13 획득 → 카드 선택. 선택 카드가 커진 상태로 창과 함께 사라져야 한다. 경험치 30 획득은 전투가 멈춘 채 두 번째 카드가 보여야 한다. 이상 시 Console 첫 오류와 단일·연속 레벨업 중 어느 경우인지 확인한다.

## 2026-11-17 레벨업 카드 등장 연출 시험

- 기존 레벨업 창에서 카드를 22 UI 단위 아래로부터 0.35초 동안 띄우고 페이드인한다. 사용자가 처음 0.30초 연출이 빠르다고 해 왼쪽부터 0.15초씩 시작을 늦춰 세 장 기준 약 0.65초로 늘렸다. 첫 개방의 제목은 페이드인하고 연속 레벨업은 카드만, 리롤은 해당 칸만 다시 연출한다. 정지 중에도 unscaledDeltaTime으로 재생하며 등장 중 해당 카드 입력은 CanvasGroup으로 막는다. 씬·프리팹과 보상 규칙은 변경하지 않았다.
- 검증: 기존 Unity 참조 기반 Roslyn 어셈블리 6개 컴파일 및 diff 공백 검사 통과. Unity Play와 실제 렌더링 확인 0회.
- 직접 확인: Tools > Play From Title 해제 → MainScene Play → CombatUI > CombatPopupController의 ⋮ → 테스트/경험치 13 획득. 카드가 왼쪽부터 차례로 올라오고 나타난다. 리롤 버튼은 바꾼 칸만 움직인다. 테스트/경험치 30 획득 (연속 레벨업)으로 다음 카드 묶음도 확인한다. 이상 시 Console의 첫 오류와 문제 동작이 첫 개방·연속·리롤 중 어느 경우인지 확인한다.

## 2026-11-17 NanumGothic TMP 재임포트 경고 조사

- Unity 임포트 로그의 이 폰트 GUID 비교에서 의존성 해시와 기록된 생성 파일 해시가 일치하고 임포트 결과 ID가 달랐다. 같은 새 결과로 반복 재임포트해도 이전 ID와 비교하며 경고가 재발했다. 폰트·meta·코드는 수정하지 않았다. Unity 재실행 및 새 Library에서의 확인은 남아 있다.
- 직접 확인: Unity 종료 후 다시 열고 MainScene의 한글 카드 표시를 확인한다. 재발하면 Unity 종료 상태에서 Library 폴더를 백업 이름으로 옮긴 뒤 새 캐시로 같은 폰트의 Reimport 및 한글 표시를 확인한다. 새 캐시에서도 재발하면 Import Activity의 해당 에셋 Produced Files와 로그의 ConsistencyChecker 줄을 확인한다.

## 2026-11-17 패링 대시 쿨타임 초기화와 버튼 표시 정리

- `Player.HandleParrySucceeded`에서 실제 패링에 성공하면 `PlayerMovement.ResetDashCooldown`을 호출한다. 대시를 다시 쓸 수 있는 시각만 현재로 되돌린다. 다음 대시는 기존 입력·MP·재사용 규칙을 사용한다.
- `SprintCooldownUI`의 숨김 경로와 RectTransform 설정 중복을 정리했다. 대시/전략 버튼의 기존 쿨다운 값과 입력 연결을 사용한다. 씬·프리팹 수정 없음.
- 사용자 요청으로 패링 보호막 보상은 보류. 기존 `PlayerShieldBar`가 보호막이 있는 동안 캐릭터 위에 잔량을 표시한다. 패링 보호막 체력·지속시간 미정.
- 검증: PlayerMovement 소스를 사용한 대시 쿨다운 검사 9/9 통과. Unity 참조 기반 Roslyn 런타임·에디터 6개와 SceneFlow.PlayModeTests 컴파일 성공. 실제 패링에서 대시 가능 상태와 UI 숨김을 확인하는 PlayMode 사례 1개 추가, Unity 실행 0회.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → 대시 버튼을 눌러 남은 초가 보이는 동안 가드 버튼으로 적의 타격을 패링한다. 정상은 대시 숫자/덮개가 바로 사라지고 MP가 충분하면 대시를 다시 쓸 수 있는 것이다. 일반 가드에서는 남은 시간이 흐른다. 이상 시 Console 첫 오류, `[패링 성공]` 로그, 남은 MP와 Sprint 버튼의 `SprintCooldownUI`를 확인한다.


## 2026-11-17 BeastZombie 할퀴기 판정과 Scene 핸들 간소화

- 반복 원형 결정에는 피해 또는 패링의 발생 여부만 필요하다. 결과 열거형과 중간 집계를 제거하고, 기존 플레이어 피해 처리에서 받은 bool을 패턴 한 회차에 기록한다. 패턴 1을 시작할 때 초기화한다. 내부 패링 전달 메서드의 미사용 진입점과 Scene 뷰에서 반경 하나만 그리는 범용 핸들 메서드도 정리했다. 기존 공개 피해 함수, 보스 발동 규칙, 씬·프리팹은 유지했다.
- 검증: diff 공백 검사 및 Unity 참조 기반 Roslyn 어셈블리 6개 컴파일 성공. 중복 단언을 합친 패턴 테스트 6개를 컴파일했으며 Unity 테스트 실행과 Scene/Play 확인은 0회다.
- 직접 확인: `MainScene` Play → BeastZombie 2페이즈 진입 → 할퀴기 3타를 회피하거나 일반 가드하면 반복 원형, 한 타를 패링하면 패턴 1로 돌아간다. Play 종료 후 BeastZombie를 선택해 `Show Scene Area Range`의 주황색 반경 핸들이 동작하는지 본다. 이상 시 Console 첫 오류, 패링 성공 로그, 반경 Inspector 값을 확인한다.


## 2026-11-17 BeastZombie Scene 뷰 원형 핸들 오류 수정

- 원형 발동 거리 필드 제거 뒤 `BossPatternRangeViewEditor.OnSceneGUI`가 해당 직렬화 속성의 `vector2Value`를 계속 읽어 NullReferenceException이 발생했다. 발동 거리 조회와 핸들을 제거했고, 실제 원형 피해 반경 핸들과 0.01 최솟값은 유지했다. 색·변경 감지는 예외에도 정리되는 Unity 스코프를 쓴다.
- 검증: 수정 전 누락 속성 접근을 소스 대조로 확인했다. 수정 후 거리 접근 제거 및 피해 반경 읽기·쓰기 경로 정적 확인, diff 공백 검사, Unity 참조 기반 Roslyn 어셈블리 6개 컴파일 성공. Unity Scene 뷰 조작 및 테스트 실행 0회.
- 직접 확인: Unity 컴파일 후 Console의 Clear를 누르고 `MainScene`의 BeastZombie나 Project의 BeastZombie 프리팹을 선택한다. `Boss Pattern Range View > Show Scene Area Range`를 켜고 Scene 뷰에서 주황색 `원형 피해 반경` 핸들을 움직이면 Console 오류 없이 `BossController > Phase Two Area Radius`가 변해야 한다. 확인 후 Ctrl+Z로 원래 반경을 복원한다. 오류가 다시 나오면 Clear 후 첫 예외, 선택한 보스, 스택의 파일과 줄 번호를 확인한다.


## 2026-11-17 BeastZombie 2페이즈 반복 원형 발동 조건 변경

- 기준은 `Test` / `1ea7146`. 작업 시작 시 `ProjectSettings/ShaderGraphSettings.asset` 수정이 있었으며 보존했다.
- `BossController`의 반복 원형은 발동 거리 대신 2페이즈 할퀴기 패턴 1과 패턴 2의 피해 결과를 사용한다. 패턴 2의 두 타격까지 포함해 피해와 패링 성공이 모두 없으면 기존 패턴 대기와 원형 쿨타임이 끝난 뒤 거리에 관계없이 원형을 쓴다. 한 번이라도 HP 또는 보호막에 피해를 주거나 플레이어가 해당 할퀴기를 패링하면 패턴 1로 돌아간다. 빗나감·일반 가드·무적·대시는 반복 원형 조건에 포함된다. 패링 여부는 해당 타격의 실제 패링 성공 판정에서 받는다.
- 기존 HP 50% 진입 시 1회 원형과 등장 원형은 기존 경로를 사용한다. 일반 추격 돌진과 원거리 돌진은 반복 원형이 예약되지 않았을 때 기존 조건을 사용한다. 이전 원형 발동 거리 Inspector 필드와 Scene 뷰의 거리 표시를 제거했다. 실제 피해 원은 표시한다. 씬·프리팹 편집 없음.
- 검증: Unity 6000.5.0f1 참조를 이용한 Roslyn 빌드에서 Combat.Runtime, Enemy.Runtime, Boss.Runtime, Encounter.Runtime, Assembly-CSharp, Assembly-CSharp-Editor 6개 성공. 패링 성공 시 반복 원형을 건너뛰는 사례를 포함해 BossAreaFollowupTests의 7개 사례를 컴파일했다. Unity Test Runner·MainScene Play·Android 실행 0회.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → BeastZombie 체력을 50% 이하로 낮춰 진입 원형을 본다. 이후 근거리에서 패턴 1과 패턴 2를 시작하게 하고 세 번의 할퀴기를 전부 피하거나 일반 가드로 막는다. 기존 대기·쿨타임 후 원형 예고가 나와야 한다. 다음 회차에서 할퀴기 한 번을 패링하고 나머지를 피하면 다시 패턴 1로 이어져야 한다. 한 타에 HP나 보호막을 잃은 경우도 같다. 아예 접근하지 않으면 거리만으로 반복 원형이 나오지 않아야 한다. 오류가 나면 Console 첫 예외, 패턴 진행 순서, 패링 성공 로그, 각 타격 뒤 HP·보호막 변화, `BossController > Phase Two Area Cooldown`을 확인한다. 다음은 실제 Play에서 위 절차와 애니메이션 피해 이벤트 확인이다.


## 2026-11-16 기본 자동탄 공격력 연동

- `PlayerCombat`의 기본 자동탄은 발사 시 `PlayerData.AttackDamage`를 읽는다. Inspector의 기본 공격력과 런 중 `데미지` 스탯 카드 증가분을 합산한 값이다. 발사된 탄환은 그 시점의 값을 보관한다. 장착 패시브 탄환은 기존 스킬 표의 피해를 사용한다.
- 직접 확인: `Tools > Play From Title` 해제 → MainScene Play → `Player > PlayerData > 공격 설정 > Attack Damage`를 4로 설정 → 일반 적에게 기본 자동탄을 맞혀 4 표시 확인. `CombatPopupController`의 컴포넌트 메뉴 `테스트/원하는 카드 고르기`에서 `데미지` 카드의 첫 단계를 선택하면 다음 자동탄은 5가 된다. 이상 시 Console 첫 오류, Player의 Bullet Prefab, 스탯 화면의 공격력과 피해 숫자를 확인한다.
- `tools/LevelUpMixedDraftValidation/Run.ps1` 14/14 통과. 실제 스탯 표를 사용해 증가량 합산과 제거 후 복원을 검증했다. 발사와 충돌 핸들러에 4 → 5가 전달되는 Unity 회귀 테스트를 추가했으며 Unity 테스트와 MainScene Play는 미실행이다.

## 2026-11-16 보스 처치 자석 드랍

- `BossEncounterController`에서 실제로 처치된 보스의 위치를 필드 아이템 풀에 전달한다. 일정의 각 회차 또는 기존 단일 보스를 처치하면 자석 한 개가 생성된다. 보스 자석은 확률과 동시 개수 제한을 우회하고, 일반 몬스터 드랍은 기존 확률과 한도를 사용한다.
- 직접 확인: `Tools > Play From Title` 해제 → MainScene Play → Hierarchy `Boss Encounter` → `Boss Encounter Controller`의 ⋮ → `다음 보스 즉시 소환`. 등장 연출 후 보스를 처치하면 사망 위치에 자석 한 개가 생긴다. 가까이 가면 같은 씬의 경험치가 끌려온다. 이상 시 Console 첫 오류와 `Enemy Spawn System > Scene Enemy Pool` 활성 상태, Director의 Pool Provider를 확인한다.
- `tools/FieldItemValidation/Run.ps1` 47/47 통과. 확률 0이고 필드가 가득 찬 경우에도 자석이 지정 위치에 생기는지 확인했다. 회차별 1회 전달과 사망 위치를 확인하는 Unity PlayMode 단언을 추가했으며 Unity 컴파일·테스트·MainScene Play는 미실행이다.

## 2026-11-16 플레이어 피격 숫자 보정

- `Player.TakeDamage`의 숫자 표시 이벤트가 원래 공격력을 전달하던 경로를 수정했다. `PlayerData.ApplyDamage`에서 방어력·방어막과 남은 체력을 반영해 구한 실제 HP 감소량을 넘긴다. 방어막이 모두 흡수하면 플레이어 숫자가 표시되지 않는다. 피격 연출 이벤트는 기존 방식으로 전달된다.
- 직접 확인: `Tools > Play From Title` 해제 → MainScene Play → Hierarchy `Player` → `PlayerData > 플레이어 기본 설정 > 테스트용 추가 방어력`을 0과 10으로 바꿔 같은 공격에 맞는다. 빨간 숫자가 실제 HP 감소량과 소수점 한 자리 기준으로 맞아야 한다. 이상 시 Console 첫 오류 및 `감소한 체력` 로그, 방어막과 무적 상태를 확인한다.
- `tools/LevelUpMixedDraftValidation/Run.ps1` 14/14 통과. 방어력 적용 후 보고값, 방어막 전부/일부 흡수, 치명타로 남은 HP까지만 줄어드는 경우를 확인했다. Unity MainScene 실제 폰트 확인은 남아 있다.

## 2026-11-16 플레이어 방어력 테스트 입력

- `PlayerData > 플레이어 기본 설정`의 `테스트용 추가 방어력`은 Edit Mode와 Play Mode 모두 표시된다. 기본값은 0이며 에디터에서 스탯 카드 방어력에 합산한다. Play 전에 입력하고 씬·프리팹을 저장하면 테스트값도 저장된다. Play 중 단일 선택 시 `플레이 중 스탯 > 현재 적용 방어력`에서 합계를 볼 수 있다. 실제 피격과 일시정지 스탯 화면이 같은 합계를 읽는다.
- 직접 확인은 `Tools > Play From Title` 해제 → MainScene → Hierarchy `Player` → Inspector `PlayerData > 플레이어 기본 설정`. 방어력 카드와 방어막이 없는 상태에서 테스트값 0과 10으로 같은 공격의 HP 감소량을 비교한다. 10이면 0일 때보다 약 23.1% 적게 감소한다. 항목이 안 보이면 컴포넌트 펼침 상태와 Console 첫 컴파일 오류를 확인한다. 비교 시 가드·패링·대시·무적을 피한다.
- `tools/LevelUpMixedDraftValidation/Run.ps1` 실제 실행 13/13 통과. 테스트값 0·10의 HP 감소 차이와 카드 합산·제거를 검증했다. Unity Inspector 표시와 MainScene Play 확인은 남아 있다.

## 2026-11-16 현재 프로젝트 정적 분석

- 확인 시점은 `Test` / `9e41d80`. 로컬 `main`과 로컬에 기록된 `origin/main`, `origin/Test`도 같은 커밋이다. 시작부터 셰이더 두 파일, `EditorBuildSettings.asset`, `UniversalRenderPipelineGlobalSettings.asset`이 수정 상태였다. Git 내용 diff는 URP Global Settings의 `m_RuntimeSettings.m_List`가 빈 목록으로 바뀐 것만 표시한다. 렌더링·빌드 영향은 실측이 필요하다.
- Unity `6000.5.0f1`, URP `17.5.0`, Addressables `2.9.1`, Input System `1.19.0`. 현재 `activeInputHandler=1`. 실제 씬 흐름은 `TitleScene → LoadScene → LobbyScene → LoadScene → MainScene`. `Managers`는 씬 전환·리소스·풀·사운드·UI·데이터를 담당한다. `LoadScene` 기본값은 빈 preload 라벨과 `requireSkillData=false`이며, 로컬 Addressables 그룹은 비어 있다. 전투 스킬 표는 `Resources/Data/CombatSkillTable.json`에서 별도로 읽는다.
- `Player`는 이동·HP/MP·가드/패링·스킬을, `CombatPopupController`는 레벨업·일시정지 UI를 맡는다. `EnemySpawnDirector`는 18분 진행 시계와 일반 스폰을, `SceneEnemyPool`은 적·경험치·필드 아이템 재사용을 맡는다. `BossEncounterController`는 보스전 동안 일반 스폰과 진행 시계만 멈춘다. `GameManager`는 결과 화면과 재시작·타이틀 복귀를 맡는다.
- `Enemy Spawn System` 프리팹에 4종 × 6단계, 90초 전환, 30초 웨이브, 일반 적 동시 130마리 제한이 연결돼 있다. `MainScene`에서 앞 세 종류의 Early Weight와 네 종류의 Late Weight가 5이며 마지막 종류의 Early Weight는 프리팹 값 1을 상속한다. 따라서 MainScene 시작 비율은 첫 세 종류 각각 31.25%, 마지막 종류 6.25%다. 아래 11월 14일 기록의 균등 가중치는 프리팹 기본값이다.
- `MainBossEncounterSchedule`에는 3분 야수와 6·9·12·15·18분 야수 변형 프리팹이 모두 연결돼 있다. `BossEncounterSchedule.md`의 2~6회차 빈 슬롯 안내는 초기 상태다. 일정 종료를 `GameManager`의 승리로 연결한 호출은 없으며, 현재 `victorySource`는 `ButtonForEvent`의 테스트 경로다. 최종 회차 승리 조건은 별도 기획·연동 항목이다.
- 이번 작업은 코드·씬·프리팹·설정의 정적 확인과 문서 기록이다. Unity 컴파일·EditMode·PlayMode·APK 빌드 실행 0회. 다음 검증은 현재 `MainScene`의 스폰 혼합·보스 등장/처치·레벨업 일시정지·결과 화면 전환이며, Android 렌더링·조작과 실제 Addressables 카탈로그/번들은 별도 확인 대상이다.
- 직접 확인: 전체 진입은 `Tools > Play From Title` 활성화 → Play → 타이틀 입력 → 로비 시작 버튼 → MainScene. 전투만 보려면 메뉴 해제 → MainScene → Hierarchy `Enemy Spawn System` → Inspector `Enemy Spawn Director`. 웨이브 8(03:30)은 구 단계 합계 약 67%와 새 단계 약 33%, 웨이브 10(04:30)은 새 단계만 표시된다. Play 중 컴포넌트 메뉴 `테스트/진행시간 30초 앞으로`로 03:00에 도달하면 보스가 등장하고 시계가 멈추며 이동·공격은 가능하다. 처치 후 시계와 일반 스폰이 재개된다. 이상 시 Console 첫 오류, Build Profiles의 Scene List, Director 모드·씬 Overrides, `Boss Encounter > Schedule`과 타깃 참조를 확인한다.

## 2026-11-14 몬스터 6단계 혼합 스폰 구현

- 사용자 승인: `_3min`=0–3분용부터 `_18min`=15–18분용까지 6단계. 각 3분 경계부터 90초에 걸쳐 이전/현재 단계를 혼합한다. 네 종류의 초반/후반 가중치 초기값은 모두 1이며 Inspector에서 조절한다. 이는 승인된 플레이테스트 초기값이고 최종 밸런스 확정값은 아니다.
- `EnemySpawnProgression`이 단계/종류 비율을 계산하고 기존 `EnemySpawnDirector`의 가중 스케줄러가 사용한다. 비율은 30초 웨이브마다 갱신한다. 3:00 새 단계 0% → 3:30 약33% → 4:00 약67% → 4:30 100%. 이미 필드에 나온 적은 바꾸지 않는다. 스폰 예산·130 활성 제한·18분 종료·XP·보스전/전투 일시정지 계약은 유지했다.
- `EnemySpawnDirectorEditor`에 폴더 자동 등록과 웨이브별 실제 프리팹/비율 미리보기를 추가했다. Temp_enemy의 4종류 × 6단계 = 24개를 한 번에 연결한다. 누락/중복/필수 컴포넌트 오류면 기존 설정을 유지하고, 성공 시 기존 전환 시간/종류별 가중치를 보존한다. Undo 지원. Play 중 편집은 막고 현재 웨이브의 비율을 표시한다.
- `Assets/1.Prefabs/Enemy Spawn System.prefab`의 Director에 혼합 모드와 24개 참조만 추가했다. MainScene은 새 설정을 상속하며 기존 수동 waves Override는 보존했다. 씬·몬스터 프리팹·기존 GUID·ProjectSettings·패키지 변경 없음. 수동 모드/기존 공개 API도 유지했다.
- 실제 상태: main / `2bbb71e`, 커밋·푸시·브랜치 전환 없음. 이 대화 시작 시 워킹트리는 깨끗했고, 구현 시작 때는 앞 턴의 설계/Handoff 변경만 있었다. 현재 관련 코드·스폰 프리팹·테스트·도구·문서가 미커밋 상태다.
- 검증(이번 변경에 실제 실행): `.NET` 계산/Director **23/23**, 에셋/상속/GUID 검사 **6/6**, Unity 6000.5.0f1 실제 Combat/Enemy 코드와 24개 프리팹을 복사한 격리 프로젝트의 **EditMode 21/21**, 실패0·생략0. 등록/직렬화 왕복·Undo·누락/중복 원자성·실제 EnemySpawner 혼합/진행정지/큰 Tick/cap·기존 7:3 수동 웨이브 회귀 포함. Unity Roslyn 실제 참조로 Combat/Enemy/Boss/Encounter/Assembly-CSharp/Editor **6개 어셈블리 오류0·경고0**. .NET 대역 빌드에는 Unity 직렬화 필드의 기존 미할당/조건부 미사용 경고가 있다.
- 테스트 선행: 신규 계산/Director 22개는 기능 없음으로 실패하고 수동 기준1개는 통과한 뒤 구현 후23개 통과했다. 에셋 연결 전 모드 미설정 실패도 확인했다. 별도 리뷰의 테스트 폴더 정리 위험은 기존 동명 폴더 삭제로 21개 중1개 실패를 재현하고 고유 폴더/생성 소유권 추적으로 수정한 뒤21/21 통과했다. 게임 로직·직렬화에 남은 차단 지적은 없다.
- 검증 도구: `tools/EnemyStageMixingValidation/{Run.ps1,ValidateAssets.ps1,RunCompile.ps1,RunUnity.ps1}`. 격리 Unity는 `.utmp/stagemix`에서 실행했다. 처음 샌드박스 내 실행은 Licensing Client 연결이 실패했고, 해당 검증 프로세스의 PID/프로젝트 경로를 확인해 그 프로세스만 종료한 뒤 샌드박스 밖에서 성공했다. 사용자의 원본 프로젝트/Unity 프로세스는 열거나 종료하지 않았다. 결과 XML/로그는 생성물이며 인수인계의 유일한 근거로 쓰지 않는다.
- 미검증: 실제 MainScene Play에서의 전체 풀/보스 통합과 난이도·화면·성능, Android 빌드·기기. 이번 Unity 실행은 EditMode이며 PlayMode 실행0개다. 90초/균등 비율의 밸런스 적합성은 실제 플레이로 판단한다.
- 직접 확인: Play 종료·컴파일 완료 → MainScene → Hierarchy `Enemy Spawn System` → Inspector `Enemy Spawn Director`. `몬스터 구성 모드=StageMixing`, 단계 혼합 설정 `Transition Seconds=90` 확인. 아래 미리보기 웨이브1은 `_3min`만 각각25%, 웨이브8(3:30)은 `_3min` 합계약67%/`_6min` 약33%, 웨이브10(4:30)은 `_6min`만, 웨이브34(16:30)는 `_18min`만 나와야 한다. 다시 연결하려면 **폴더에서 24개 자동 등록 · 단계 혼합 사용**. 종류별 Early/Late Weight로 초반/후반 비율을 조절하고 씬 또는 의도한 프리팹 변경을 저장한다.
- 실제 Play 확인: `Tools > Play From Title` 해제 → MainScene Play → 현재 웨이브 미리보기/새 생성 적 이름 확인. 이전 적 잔류는 정상이며 보스전 진행시간 정지 중에는 혼합도 멈춘다. 오류 시 Console 첫 오류, 모드/단계 슬롯/가중치 끝점 합계/전환 시간, 씬의 새 필드 Override 및 기존 풀·플레이어·카메라·스포너 참조를 확인한다. 자세한 설정·정상 결과는 `docs/AI/EnemySpawning.md`.
- 다음: 실제 MainScene 플레이로 강화 단계와 종류 비율을 조정한다. 36개 수동 웨이브를 다시 작성하거나 기존 시스템을 재구현하지 않는다. 설계/계획은 `docs/superpowers/specs/2026-11-14-enemy-stage-mixing-design.md`, `docs/superpowers/plans/2026-11-14-enemy-stage-mixing.md`.

## 2026-11-12 ElevenLabs API 키 적용

- Cursor Marketplace `elevenlabs` 플러그인 설치. 프로젝트 루트 `.env`에 `ELEVENLABS_API_KEY` 저장, `.gitignore`에 `.env` 추가. Windows 사용자 환경 변수에도 동일 키 설정.
- `GET /v1/user`로 키 유효성 확인됨(구독 creator·active). 키 값은 문서·로그에 적지 않음. Unity 씬·코드 변경 없음.
- 직접 확인: Cursor를 한 번 재시작한 뒤 ElevenLabs MCP/스킬로 TTS·효과음 등을 요청한다. 실패 시 MCP 로그인(OAuth) 또는 `.env`의 키·환경 변수를 확인한다. 채팅에 키를 붙여 넣었으므로 노출이 걱정되면 ElevenLabs에서 키를 재발급한다.

## 2026-11-12 현재 main으로 Android APK 빌드

- 브랜치 main, HEAD `9a871df`. 원본 프로젝트는 Unity 6000.5.0f1이 이미 열고 있어서 같은 프로젝트를 다시 열지 않았다. `Assets`·`Packages`·`ProjectSettings`만 `C:\utmp\sbs`로 복사한 뒤, 저장된 Android 빌드 프로필로 배치 빌드했다. 프로필의 Development Build가 켜져 있어 결과 APK는 debuggable이다. 씬·코드·ProjectSettings는 바꾸지 않았고, 빌드 후 원본 `git status`는 깨끗했다.
- 산출물: `Builds/Android/ZombieSoul.apk` (84,040,306바이트). Unity 로그 `Build Finished, Result: Success.` 포함 씬은 Title, Load, Lobby, Main이다.
- APK 내용: 패키지 `com.SoZome.ZombieSoul`, versionName 1.0, versionCode 1, minSdk 26, targetSdk 36, `arm64-v8a`만, `android.permission.VIBRATE` 포함, activity `screenOrientation`은 userLandscape(가로 좌우). `aapt dump badging`으로 확인했다.
- 기기: 빌드 전후 `adb devices`가 비어 있어 설치와 실행은 하지 않았다. Play·실기기 조작은 미검증이다.
- 직접 확인: APK를 폰으로 옮기거나 USB 디버깅 후 `adb install -r Builds\Android\ZombieSoul.apk`. 안드로이드 8.0 이상, 64비트 기기. 예전 서명이 다르면 기존 ZombieSoul을 지운 뒤 설치한다. 정상은 가로 화면으로 타이틀이 뜨고 터치로 진행되는 것이다. 이상 시 설치 오류 문구, 기기 ABI, Logcat 첫 예외를 확인한다.

## 2026-11-12 3D를 제외한 브랜치를 메인에 합침

- `feature/boss-appear-6-times`와 `iOS-Build-Test`는 같은 커밋이라 한 번에 합쳤다. 3분마다 보스 등장, 시간별 강화, 화면 안전 영역, 모바일 조작 위치, 전략 쿨타임 표시가 들어왔다.
- `Test`의 보스 2페이즈 붉은 테두리, 체력·자원 게이지 연출, 보스 공격이 잠깐 보였다가 사라지는 연출을 합쳤다.
- `feature/gameplay-feel-polish`는 이미 메인에 들어 있어 다시 합치지 않았다.
- `feature/soul-pipeline-3d`는 제외했다.
- 대시 시간과 배율은 메인의 0.25초·3배를 유지했다. 전투 폰트는 글자를 실행 중에 만드는 쪽을 유지했다. 전략 남은 횟수와 쿨타임 표시, 스크린샷 버튼과 조작 위치는 같이 남겼다.
- 이번 병합 후 Unity 컴파일과 Play는 실행하지 않았다.

## 2026-11-12 미커밋 작업을 main에 반영

- 사용자 요청으로 로컬 main에 커밋한 뒤 `origin/main`에 푸시했다. `origin/main`은 `5109a21`. 공격 스킬 이펙트는 `eedcf4f`, 몬스터 속도·패링 진동·사망 보스 체력·레벨업 리롤은 `7ed28a0`. 이전에 로컬에만 있던 필드 아이템 그림 `a395a7f`·`5ed80d0`도 같이 올라갔다.
- AllIn1 셰이더·URP Global Settings·ProjectSettings는 내용 차이가 줄바꿈뿐이라 커밋하지 않았다. 워킹트리에 수정으로 남을 수 있다. `.utmp`·`Library`는 생성물이라 넣지 않았다.

## 2026-11-12 일반 몬스터 속도·패링 진동·사망 보스 체력·레벨업 리롤

- 브랜치 main, 기능 커밋 `7ed28a0`. 시작 시 있던 AllIn1 셰이더·URP·ProjectSettings 변경과 다른 세션의 필드 아이템 그림·공격 스킬 이펙트 작업은 건드리지 않았다. 스킬 컨트롤러 위치 반전은 요청에 완료로 적혀 있어 이번 작업에 넣지 않았다.
- 일반 몬스터 추격 속도는 프리팹 속도 × 0.6이다. `Enemy Spawn System` 프리팹의 `Scene Enemy Pool > Normal Move Speed Scale`. 풀에서 꺼낼 때마다 프리팹 속도를 기준으로 다시 곱하므로 재사용해도 더 느려지지 않는다. 보스 이동은 이 배율을 타지 않는다. 플레이어 기본 속도 5 기준 임시 체감값: 느린 좀비 2→1.2, 기본 3→1.8, 빠른 4→2.4, 들개 5→3. 기획 확정값이 아니다.
- 패링이 성공한 순간에만 짧은 기기 진동(약 40ms). 에디터·PC에서는 재생하지 않는다. 안드로이드 진동 권한은 `Assets/Plugins/Android/ParryHaptics.androidlib`에 넣었다. 가드를 누르고 있는 동안에는 진동하지 않는다.
- 사망 화면은 보스 체력바를 끄지 않는다. 보스전 중이면 페이드를 멈추고 알파를 1로 둔 뒤, 죽음 패널보다 뒤에 둔다. 보스전이 아니면 바는 그대로 숨겨져 있다.
- 레벨업 카드 아래마다 `리롤`이 있다. 한 번에 그 칸만 바꾸고, 지금 보이는 카드와 겹치지 않는다. 한 판에 10회. 남은 횟수는 레벨업 창 오른쪽 아래 `리롤 N`. 0이면 버튼이 비활성이다. 다른 카드가 없으면 횟수를 깎지 않고 Console에 한 줄 남긴다. 씬을 다시 열면 10으로 돌아간다.
- 검증: Unity 6000.5.0f1 Roslyn으로 Combat/Enemy/Boss/Encounter.Runtime 오류 0. Assembly-CSharp는 캐시 응답에 없는 `SunBarrageCrest`와 필드 아이템 소스를 넣어 다시 컴파일했고 오류 0, 기존 경고 3개(CS0252 1, CS0618 2). Unity Play·안드로이드 빌드·기기는 미실행.
- 직접 확인: Play 종료 → 임포트·컴파일 후 Console 오류 없음 → `Tools > Play From Title` 해제 → `MainScene` Play.
  1) 일반 몬스터가 이전보다 느리게 따라오고, 걸어가면 거리가 벌어진다. 보스 추적·돌진 속도는 이전과 같다. 더 느리거나 빠르면 `Enemy Spawn System`의 `Normal Move Speed Scale`(0.6)을 조절하고 씬을 저장한다.
  2) 보스전 중 사망하면 죽음 글자 뒤, 화면 아래 보스 체력바가 남아 있다. 보스 전에 죽으면 바가 없다.
  3) `CombatUI > CombatPopupController` 메뉴 `테스트/경험치 13 획득`으로 레벨업. 카드 아래 `리롤`을 누르면 그 카드만 바뀌고 오른쪽 아래가 `리롤 9`가 된다. 10번 쓰면 `리롤 0`이고 버튼이 눌리지 않는다.
  4) 패링 진동은 에디터에서 느껴지지 않는다. 안드로이드 기기에서 패링이 성공하는 순간에만 짧게 울려야 한다.
- 이상 시: Console 첫 오류, `Normal Move Speed Scale`, 보스전인지, 레벨업 창의 `리롤 N`, 안드로이드 진동 권한. 안드로이드 빌드가 이 androidlib 때문에 실패하면 `ParryHaptics.androidlib`을 먼저 확인한다.

## 2026-11-12 필드 아이템 정식 그림·폭탄 폭발 연출

- 브랜치 main, 커밋 `a395a7f`(+ 이 문서 커밋). **로컬 커밋만 했고 푸시하지 않았다**(사용자 지시 없음, origin/main은 `1359809`). 다른 세션의 미커밋 작업(`LightSkillFx`·`LightSkillVisuals`, `Assets/Resources/LightSkills/Fx/`, `tools/PixelFxBake/export-skills.mjs`·`skills/`, 이 문서의 "공격 스킬 이펙트 pixelfx 통일" 항목)과 시작부터 있던 AllIn1 셰이더·URP·ProjectSettings 변경은 건드리지 않았고 커밋에도 넣지 않았다. 씬·프리팹·ProjectSettings·패키지 변경 없음. 드랍 규칙·수치는 바꾸지 않았다.
- 에셋: `Assets/Resources/FieldItems/`에 `HealPack`·`Magnet`·`Bomb`(32×32, Point), `BombBlast_00`~`13`(160×160, Point, 30fps, 마지막 프레임은 빈 그림), `BlastRing`(128×128, Bilinear) PNG 18장 + meta. 전부 단일 스프라이트·PPU 32·무압축·밉맵 없음. 기존 `Item_*.png`와 같은 32픽셀·어두운 외곽선 화풍이다.
- 굽기: `tools/FieldItemArt/bake.mjs`(Node만 필요, 의존성 없음, 결과가 항상 같다). 그림을 고치려면 스크립트의 그리기 함수를 수정하고 repo 루트에서 `node tools/FieldItemArt/bake.mjs`. `--check`는 저장된 파일이 스크립트 결과와 같은지만 확인한다. `--out <폴더>`·`--sheet <png>`로 Assets 밖에 미리보기를 만들 수 있다. GUID는 파일 이름에서 만들어 다시 구워도 유지된다. **Unity에서 PNG를 직접 고치면 다음 굽기 때 덮어쓴다.**
- 코드: `FieldItemSprites.Get`·`BlastRing`이 `Resources/FieldItems`의 그림을 먼저 쓰고 없으면 기존 코드 그림(`FieldItemPixelArt`, 코드 고리)으로 대신한다. `BlastFrames()` 추가. `FieldItemBlastFx`는 뿌리에 폭발 그림(1.25배, 약 6유닛)을, 자식 `Ring`에 화면 대각선까지 퍼지는 고리를 둔다. 둘 다 실제 시간으로 진행하고 폭발 프레임이 없으면 고리만 재생한다. 수명은 고리 0.35초와 폭발 약 0.47초 중 긴 쪽이다. `Field Items`의 Sprite 칸에 넣은 그림이 여전히 우선한다. 파일 이름(`HealPack`/`Magnet`/`Bomb`/`BlastRing`/`BombBlast_`)은 `FieldItemSprites`의 상수·`ResourceName`과 굽기 스크립트가 같아야 한다.
- 검증(실제 실행): `tools/FieldItemValidation` **46/46**(기존 36 + 10: 구운 그림 우선·대체, 프레임 정렬, 고리 지름, 폭발 재생·정리, 실제 PNG 크기·내용과 meta 설정·GUID 중복·이름 일치), `ExperienceAttractionValidation` **25/25**, `bake.mjs --check` 37/37 일치. 일부러 결함을 넣은 사본 24종(기존 12 + 신규 12)에서 24종 모두 실패 확인. Unity 6000.5.0f1 Roslyn으로 커밋 `a395a7f`의 트리만 따로 꺼내 9개 어셈블리 컴파일 오류 0, 경고는 기존 3개(CS0252 1, CS0618 2). 새 GUID 19개는 프로젝트 안에서 겹치지 않는다. 그림은 미리보기 시트로 눈으로 확인하며 조정했다.
- 미검증: **Unity 임포트·Play를 하지 않았다.** 따라서 임포트된 스프라이트의 실제 모습, 게임 화면에서의 크기·밝기·정렬 순서, 폭발 크기 체감, Android 빌드·기기는 확인하지 않았다. 검증 도구는 PNG·meta 파일 내용과 Unity 대역만 본다. PlayMode/EditMode 테스트 실행 0개.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 오류 없음 → Project에서 `Assets/Resources/FieldItems/Bomb` 선택해 Texture Type Sprite·Pixels Per Unit 32·Filter Mode Point·Compression None 확인 → `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `Enemy Spawn System` → Inspector `Scene Enemy Pool` 오른쪽 위 ⋮ → `테스트/힐팩|자석|폭탄 떨어뜨리기 (Play 중)`.
  1) 힐팩은 빨간 십자가 있는 흰 구급상자, 자석은 빨간 말굽자석(끝이 은색), 폭탄은 불붙은 심지가 달린 검은 공으로 보인다. 크기는 예전과 같은 약 0.9칸이다.
  2) 폭탄을 먹으면 플레이어 자리에서 불덩이가 커졌다가 연기로 흩어지고(약 0.5초), 동시에 옅은 노란 고리가 화면 끝까지 퍼진다. 레벨업 창이 바로 떠도 연출이 남지 않고 끝난다.
- 이상 시: Console 첫 오류. 예전 16픽셀 임시 그림이나 고리만 보이면 `Assets/Resources/FieldItems`의 PNG가 Sprite로 임포트됐는지(Texture Type·Sprite Mode Single), 그림이 흐리면 Filter Mode, 크기가 다르면 Pixels Per Unit과 `Item Scale`을 확인한다.
- 다음: 실제 Play로 그림 크기·밝기·폭발 크기 확인 후 조정(`bake.mjs` 수정 → 다시 굽기). 효과음·회복 숫자 표시와 드랍 수치 확정은 여전히 미정이다. 이 커밋은 위 "미커밋 작업을 main에 반영" 푸시에 포함된다.

## 2026-11-12 공격 스킬 이펙트 pixelfx 통일

- 브랜치 main, 기능 커밋 `eedcf4f`. 작업 중 다른 세션이 `5ae1bb0`·`1359809`(필드 아이템)를 올렸고, 당시 워킹트리에 그 세션의 미커밋 변경이 있었다. 그것들과 시작부터 있던 AllIn1 셰이더·URP·ProjectSettings 변경은 건드리지 않았다. 씬·프리팹·ProjectSettings·패키지 변경 없음.
- 내용: 예전 시트(lightfirebolt/lightfireblast/lightthrust/lightslash/lightflamering + 색조 이동)를 쓰던 공격 스킬 30종의 그림을 pixelfx(patch-gg/pixelfx 0.3.1, MIT)로 스킬 컨셉에 맞게 새로 구워 바꿨다. 이미 pixelfx였던 10014 화염 고리·10015 작열 구체·10016 태양 탄막·10017 절멸의 불은 그대로다. **피해·판정·사거리·타격 간격·MP는 바꾸지 않았다.** 그림만 판정에 맞췄다(범위 그림은 원점에서 판정 끝까지가 Range, 다단 히트 시각은 표의 HitDelay).
  - 탄환 12(반복 0.4초): 10001 FireBullet, 10002 FireDart, 10004 FireOrb(+맞으면 FireballBurst), 10006 FlareShot, 10008 HeatGust, 10009 FlameArrow, 10010 EmberPellet, 10013 FireTracer, 10018 IceShard, 10019 WindArrow, 10020 RockShot, 10021 VoltArrow.
  - 직선 3: 10005 FlameSpear, 10012 LavaShards(3타), 20014 Annihilation.
  - 부채·호 5: 10007 SunBlade(2타), 10011 FlameFan, 20006 FlameSlash, 20010 SunSmash, 20011 CrimsonLotus.
  - 원·고리 10: 10003 FlameSmash, 20001 FlameHammer, 20003 GreatExplosion, 20004 FireStorm(4타), 20005 MeteorSword, 20007 LavaEruption, 20008 HeatWave(고리), 20009 FlamePillar(3타), 20013 Hellfire, 20015 SunCollapse(2타).
  - 제외: 전략 스킬 30001~30010은 원래 전용 이펙트가 없어 바꿀 그림이 없다. 20002 화염 돌진·20012 화염 십자는 시전 자체가 미지원이라 만들지 않았다.
- 에셋: `Assets/Resources/LightSkills/Fx/<Name>.png`(시트 31장, Point·무압축·PPU 32) + `Fx/Frames/<Name>.json`(프레임 크기·열 수·개수·피벗·fps·loop·reach) + meta. 디스크 약 6.3MB, 메모리는 전부 합쳐 무압축 약 60MB지만 **처음 쓰는 스킬의 시트만** 읽는다(가장 큰 Hellfire 7.4MB).
- 굽기: `tools/PixelFxBake/export-skills.mjs`(신규) + `tools/PixelFxBake/skills/{_kit,shots,lines,slashes,bursts}.js`. `.utmp/pixelfx`에 pixelfx를 클론한 뒤 repo 루트에서 `node tools/PixelFxBake/export-skills.mjs`(`--preview`면 Assets에 쓰지 않고 `.utmp/pixelfx-preview`에 접촉 시트만 만든다, `--only A,B`로 일부만). 기존 meta는 유지해 GUID가 보존된다.
- 코드: `LightSkillVisuals`에 `BakedClip`, `Baked(name)`(시트+JSON을 처음 쓸 때 `Sprite.Create`로 자르고 캐시), `BakedClipName(skillId)`, `FireballBurstClip`. `LightSkillFx.Play`는 구운 그림이 있으면 `BlazeMaterial`로 그리고 없으면 예전 시트로 대신한다(탄환이 아닌 그림이 탄환 스킬에 연결되면 무시). 구운 그림은 시간 기준으로 재생하고 한 번 재생하는 그림은 끝나면 숨긴다. 탄환은 스탯 배율만큼만 키우고 충돌 반경에 기존 탄환 배율을 곱해 맞는 크기는 예전과 같다. 원형은 돌리지 않고, 직선·부채는 Z축으로만 돌린다. 기존 공개 API·`projectileSize`·`WithStatUpgrades`·전용 분기(작열 구체 등)는 그대로다.
- 검증(실제 실행): 구운 31종을 접촉 시트로 눈으로 확인하며 조정. 시트 크기와 JSON 격자 일치·2048px 이하·코드 매핑 31개 모두 파일 존재를 스크립트로 확인(불일치 0, 안 쓰는 시트 0). Unity 6000.5.0f1 Roslyn 격리 컴파일: Enemy.Runtime → Assembly-CSharp 오류 0, 경고는 기존 3개(CS0252 1, CS0618 2). 캐시 응답 파일이 오래돼 `SunBarrageCrest`와 필드 아이템 소스 6개를 추가하고 Enemy.Runtime 참조를 새로 빌드해 물렸다(워킹트리의 다른 세션 미커밋 변경 포함 상태). `CombatSkillTableValidation` 23/23, `PlayerLoadoutValidation` 6/6, `DashCooldownValidation` 8/8.
- 미검증: Unity 임포트·Play, 실제 게임 화면에서의 크기·정렬 순서·판정과 그림의 일치 체감, 패시브가 여러 개 겹칠 때 프레임·메모리, Android 빌드·기기. PlayMode/EditMode 테스트 실행 0개.
- 알려 둘 점: MeteorSword·Hellfire·FlameHammer는 낙하 연출 때문에 충격이 3번째 프레임(약 0.07초)에 보이지만 피해는 기존대로 즉시 들어간다. 낙하물 꼬리는 첫 1~2프레임에 그림 위쪽 끝에서 잘린다. 태양 탄막 미사일의 충돌 반경은 발사체 크기 스탯이 두 번 곱해지는 기존 식 그대로 뒀다(이번 범위 밖).
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 오류 없음 → Project에서 `Assets/Resources/LightSkills/Fx/FireStorm` 선택해 Filter Mode Point·Compression None·Max Size 2048 확인 → `Tools > Play From Title` 해제 → `MainScene` Play → `테스트/원하는 카드 고르기`로 스킬을 하나씩 장착.
  1) 탄환류: 불꽃 탄환·화염구·홍염 화살 등이 서로 다른 모양으로 날아가고, 얼음·바람·암석·전기는 각 속성 색이다. 화염구는 맞으면 불 폭발이 난다.
  2) 화염창·용암 파편·멸화 일섬: 조준 방향으로 사거리 끝까지 뻗는다.
  3) 태양 검·화염 부채·화염 베기·태양 강타·홍련 횡베기: 조준 방향 부채꼴 안의 적만 맞는다.
  4) 화염 강타·대폭발·화염 폭풍·불기둥·업화 강림·태양 붕괴 등: 바닥 고리 안의 적이 맞고, 고리가 판정 범위와 같다. 열파 충격은 불 띠 부분만 맞는다.
- 이상 시: Console 첫 오류와 `[LightSkillVisuals] 구운 시트 크기가 정보와 다릅니다` 경고(→ 해당 PNG의 Max Size·NPOT 설정), 그림이 예전 것으로 나오면 `Fx/<Name>.png`와 `Fx/Frames/<Name>.json`이 둘 다 임포트됐는지, 그림이 흐리면 Filter Mode, 크기가 판정과 다르면 JSON의 `reach`.
- 다음: 실제 Play로 크기·밝기·지속 시간 체감 확인 후 조정(소스 수정 → 다시 굽기). 커밋 `eedcf4f`는 위 "미커밋 작업을 main에 반영" 푸시에 포함된다.

## 2026-11-12 필드 아이템 드랍 (힐팩·자석·폭탄)

- 브랜치 main, 기능 커밋 `5ae1bb0`. 시작 시 HEAD는 `8f137da`였고 작업 중 다른 세션이 `19a42be`(태양 탄막)를 올려 그 위에 커밋했다. 시작부터 있던 AllIn1 셰이더·URP·ProjectSettings 변경과 다른 세션의 미추적 `tools/PixelFxBake/export-skills.mjs`·`skills/`는 건드리지 않았고 커밋에도 넣지 않았다. 씬·프리팹·ProjectSettings·패키지 변경 없음.
- 동작: `SceneEnemyPool`이 소유한 일반 몬스터가 죽으면 난수 한 번으로 힐팩→자석→폭탄 중 하나를 죽은 자리에 떨어뜨린다. 플레이어가 획득 거리 안으로 들어오면 한 번만 효과가 난다. 레벨업·일시정지로 `timeScale`이 0인 동안에는 획득하지 않는다. 화면 밖 회수·보스전 반납처럼 사망이 아닌 제거와 보스 처치는 드랍하지 않는다.
  - 힐팩: 최대 체력 × 비율만큼 회복. 체력이 가득 차 있어도 소모된다.
  - 자석: 먹는 순간 이 씬에 떨어져 있던 모든 경험치(DNA)가 획득 범위·기본 흡입 속도와 무관하게 끌려온다. 이후에 떨어진 경험치는 대상이 아니다.
  - 폭탄: 카메라 화면 안(여유 거리 포함)의 일반 몬스터를 즉시 처치한다. 일반 사망과 같이 경험치가 떨어지고 처치 수에 집계되며 피해 숫자는 뜨지 않는다. 보스는 대상이 아니다. 폭탄으로 죽은 몬스터는 아이템을 다시 떨어뜨리지 않는다(연쇄 방지).
- **수치는 전부 임시값이며 기획 확정값이 아니다.** Hierarchy `Enemy Spawn System`의 `Scene Enemy Pool > Field Items`에서 조정한다. 씬에 값이 저장돼 있지 않아 코드 기본값이 보인다: 힐팩 0.7%·자석 0.4%·폭탄 0.3%(처치 1회당), 동시 12개, 힐 비율 0.3, 자석 최소 속도 18, 폭탄 여유 0.5, 획득 거리 0.9, 크기 0.9. Inspector에서 바꾸고 씬을 저장하면 그 씬에만 저장된다.
- 그림: 프리팹 없이 코드로 만든 16×16 임시 픽셀 그림(`FieldItemPixelArt`). `Field Items`의 Heal Pack/Magnet/Bomb Sprite에 스프라이트를 넣으면 그것을 쓴다. 정렬 레이어는 DNA와 같은 `Entity`. 폭탄 파동은 코드 생성 고리(`FieldItemBlastFx`)다. 효과음·회복 숫자 표시는 없다. (이후 정식 그림과 폭발 연출로 바꿨다. '필드 아이템 정식 그림·폭탄 폭발 연출' 항목 참고. 코드 그림은 불러오기 실패 시 대체용으로 남아 있다.)
- 코드: `Assets/0.Scripts/Game/Item/`(`FieldItemDropSettings`, `FieldItemPickup`, `FieldItemPixelArt`, `FieldItemSprites`, `FieldItemBlastFx`), `SceneEnemyPool.FieldItems.cs`(partial, 드랍·효과 연결). `SceneEnemyPool`은 `partial`이 됐다. `EnemyHealth`에 `Defeated` 이벤트와 `Kill()`, `ExperiencePickup`에 `BeginMagnetAttraction(float)`을 추가했다. 기존 공개 API와 직렬화 필드는 그대로다. 새 전역 매니저·싱글톤은 없다.
- 검증(실제 실행): `tools/FieldItemValidation` **36/36**(신규, 실제 소스 + Unity 대역, 드랍 판정·획득·힐/자석/폭탄 연결), `ExperienceAttractionValidation` **25/25**(기존 10 + 자석 15). 일부러 결함을 넣은 사본 12종에서 필드 아이템 도구가 12종 모두 실패함을 확인했다. Unity 6000.5.0f1 Roslyn으로 커밋 `5ae1bb0`의 트리만 따로 꺼내 Combat/Enemy/Boss/Encounter.Runtime, Assembly-CSharp, Assembly-CSharp-Editor, 테스트 어셈블리 3개까지 9개 컴파일 오류 0, 경고는 기존 3개(CS0252 1, CS0618 2). 캐시 응답 파일에 아직 없는 새 소스 7개(이번 6개 + `SunBarrageCrest`)는 스크립트가 추가했다. 임시 그림은 실제 바닥 타일 3종 위에 렌더링해 눈으로 확인했다.
- 미검증: Unity 임포트·Play, 실제 렌더링·정렬 순서·획득 거리 체감, 대량 처치 시 프레임, Android 빌드·기기. PlayMode/EditMode 테스트 실행 0개. 다른 검증 도구(대시·장착·전투 표·혼합 추첨·보스 등장·피격)는 변경 소스를 포함하지 않아 이번에 다시 실행하지 않았다.
- 직접 확인: Play 종료 → Unity 임포트·컴파일 후 Console 오류 없음 확인 → `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `Enemy Spawn System` 선택 → Inspector `Scene Enemy Pool` 오른쪽 위 ⋮.
  1) `테스트/힐팩 떨어뜨리기 (Play 중)`: 플레이어 오른쪽 2칸에 흰 구급상자. 피해를 입은 뒤 먹으면 HP가 최대의 30% 오른다.
  2) `테스트/자석 떨어뜨리기 (Play 중)`: 경험치를 몇 개 남겨 두고 먹으면 멀리 있는 것까지 전부 날아온다.
  3) `테스트/폭탄 떨어뜨리기 (Play 중)`: 먹으면 고리 파동과 함께 화면 안 일반 몬스터가 모두 죽고 경험치가 남는다. 보스는 죽지 않아야 한다.
  4) 자연 드랍은 `Field Items`의 확률을 Play 중 1로 올리고 몬스터를 처치해 확인한다(Play 중 변경은 종료 시 원복).
- 이상 시: Console 첫 오류, `Scene Enemy Pool`이 활성인지, `Max Field Items`에 걸렸는지, 아이템이 안 보이면 Sorting Layer `Entity` 유무와 `Item Scale`, 폭탄이 화면 밖까지 죽이면 `Recycle Camera` 연결을 확인한다. 메뉴가 안 보이면 임포트가 끝나지 않은 것이다.
- 다음: 실제 Play로 확률·회복량·획득 거리·그림 크기 체감 확인 후 기획 수치 확정. 정식 스프라이트·효과음·회복 표시, 보스에게 폭탄 피해를 줄지는 기획 미정이라 넣지 않았다.

## 2026-11-12 태양 탄막 2D 그래픽 main 반영

- `origin/feature/soul-pipeline-3d`의 태양 탄막(10016) 2D만 main에 가져왔다. SoulArena 3D·휴머노이드 본선은 포함하지 않았다.
- 에셋: `Resources/LightSkills/Blaze/SunCrest_*`(28)·`SunFlare_*`(7)·`SunMissile_*`(12) 및 meta. 굽기 소스 `tools/PixelFxBake/sun-crest.js`.
- 코드: `SunBarrageCrest`, `LightSkillCatalog.SunBarrage`, `LightSkillVisuals` 태양 상수, `LightSkillFx` 유도 미사일/`PlayHoming`, `Player` 문양→가시 끝 발사. 기존 `projectileSize` 스탯 배율은 유지.
- 검증: Assembly-CSharp 격리 Roslyn 컴파일(기록). Unity Play는 미실행.
- 직접 확인: Play From Title 해제 → MainScene → `테스트/원하는 카드 고르기`로 태양 탄막(10016) → 플레이어 둘레에 태양 문양 후 가시 끝에서 흰 미사일이 적을 쫓음.
- 이상 시: Console 첫 오류, `Blaze/SunCrest_00`·`SunMissile_00` 임포트(Point), 스킬 ID 10016.

## 2026-11-12 안드로이드 캡처·패링 무적·패시브 피해·전략 횟수 UI

- 브랜치: `feature/gameplay-feel-polish` 계속. 기존 셰이더·ProjectSettings 사용자 변경은 보존.
- 안드로이드 OS 캡처: `AndroidCapturePermit`이 Activity window의 `FLAG_SECURE`를 clear. 포커스/pause 복귀 때도 재적용. 인게임 F12/`GameScreenshot`은 보조로 유지.
- 패링 성공 시 `parryInvulnerableDuration`(기본 0.5초) 무적. `TakeDamage`/`ApplyDamage`가 무적 중 피해·피격 반응을 무시.
- 패시브 피해: 기존 산출(`damage×PassiveScale×스택`)에 `Player.PassiveDamageFactor(0.3)`를 곱함. 표 PassivePassiveScale` 자체는 유지.
- 전략 횟수: CostType `Count` 스킬은 스테이지당 최대 5회(`TacticalStageMaxUses`). 시전 성공 시 CostAmount만큼 차감. Skill 버튼에 `xN` 표시, 0이면 버튼 비활성. 스테이지 전환 신호는 아직 없어 플레이어 비활성 시 횟수 맵만 비움(재시작·재입장 시 다시 5).
- 검증: Assembly-CSharp 격리 Roslyn 컴파일 성공(기존 경고 3). `DashCooldownValidation` 8/8, `CombatSkillTableValidation` 23/23, `PlayerLoadoutValidation` 6/6. Unity Play·Android 실기기 캡처는 미실행.
- 직접 확인: Play From Title 해제 → MainScene Play.
  1) 패링 성공 직후 0.5초간 피격 무시.
  2) 패시브만으로 보스 체력이 이전보다 훨씬 느리게 감소(대략 30%).
  3) Skill 버튼 `x5`→사용마다 감소, 0에서 더 이상 시전 불가.
  4) 안드로이드 빌드 기기에서 전원+볼륨(또는 제스처) 시스템 캡처가 검은 화면/차단 없이 나와야 함.
- 이상 시: Console 첫 오류, `@Managers`의 AndroidCapturePermit, Player의 parryInvulnerableDuration=0.5, PassiveDamageFactor, Skill의 TacticalUses 라벨 확인.
- 다음: 실기기 캡처·체감 확인. 스테이지 전환 시 전략 횟수 리셋 신호 연결은 별도.

## 2026-11-12 조작감·캡처·복귀 지연·폰트 (feature/gameplay-feel-polish)

- 브랜치: `feature/gameplay-feel-polish` (main `556ff93`에서 분기). 시작 시 있던 AllIn1 셰이더·URP/ProjectSettings 변경은 이번 작업과 무관해 건드리지 않았다.
- 대쉬: `dashDuration` 0.15→0.25(코드 기본값 + MainScene/GiungScene). 이동속도×배율×시간 기준 거리 약 1.67배. 쿨타임·MP·배율은 유지.
- 캡처: 당시에는 인게임 `GameScreenshot`(F12/설정 버튼)을 넣었고, 이후 항목에서 안드로이드 OS 캡처 허용으로 보완했다.
- 레벨업 보상 후: 마지막 레벨업 창이 닫히면 월드 `timeScale`을 기존값의 **1%(99% 감소)** 로 0.5초 유지한 뒤 복구. 연속 레벨업 중(다음 카드)에는 적용하지 않음.
- 일시정지/옵션/상태창(인벤 역할) 복귀: 창이 모두 닫힌 뒤 **0.5초간 timeScale 0 유지** 후 재개. 승패·사망 시에는 즉시 정리.
- 전화 등 OS pause: `OnApplicationPause(true)` 때 전투 중이면 일시정지 창 강제 오픈. 이미 일시정지/레벨업 중이면 겹치지 않음.
- 폰트: `UiFontScale.Factor=1.3`. 씬/프리팹 TMP는 로드 시 배율, 코드 생성 UI·피해 숫자·HP/MP 라벨·스프린트 쿨 글자도 동일. 마커로 중복 배율 방지.
- 검증: Assembly-CSharp 격리 Roslyn 컴파일 성공(기존 경고 3개). `DashCooldownValidation` **8/8**. Unity Play/기기/Android 기본 캡처 재현은 미실행.
- 직접 확인: Play 종료 → 임포트/컴파일 → `Tools > Play From Title` 해제 → `MainScene` Play.
  1) 대쉬 거리가 이전보다 길게 느껴지는지.
  2) F12 또는 일시정지→설정→스크린샷 후 Console에 저장 경로, 폴더에 PNG.
  3) 레벨업 카드 선택 직후 약 0.5초 슬로모션 뒤 정상 속도.
  4) 일시정지/설정 닫은 뒤 0.5초 정지 후 재개.
  5) UI·피해 숫자 글자가 이전보다 큼(약 1.3배).
  6) 에디터에서 전화 pause는 재현이 어려우니 기기에서 수신 시 일시정지 창이 뜨는지 확인.
- 이상 시: Console 첫 오류, `dashDuration` 0.25, `@Managers`의 GameScreenshot/UiFontScaleBootstrap, timeScale이 재개 후에도 0·0.01에 남는지 확인.
- 다음: 실제 Play 체감 후 대쉬 거리·지연 초를 조정할지 결정. 원격 푸시는 요청 시.

## 2026-11-12 전략 버튼 통합·쿨타임 표시·좌우 조작 설정

- 사용자 요구 3개 완료: 전략 버튼을 강공격 위로 합치기, 대시와 같은 쿨타임 표시, 일시정지 톱니바퀴 설정에서 이동/버튼 묶음 좌우 변경. 사용자가 좌우 설정은 앱 재실행 후에도 유지하도록 저장을 선택했다. 기준 브랜치 `feature/boss-appear-6-times`, HEAD `00f4c85`이며 앞선 세션/사용자/Unity 변경을 보존하고 현재 작업 트리에 구현했다. 설계/실행: `docs/superpowers/specs/2026-11-12-mobile-controls-design.md`, `docs/superpowers/plans/2026-11-12-mobile-controls.md`.
- MainScene: Skill의 GUID/버튼 참조를 보존하며 MobileUI/Button의 첫 자식으로 재배치했다. 위부터 전략/강공격/약공격/가드/대시 5개이며 기존120 크기를 유지한다. 묶음은 왼쪽 중앙 (85,-80),120×712, 간격28로 화면 안에 들어가고 기존 HUD 아래에 위치한다. 기존 조이스틱 오른쪽 중심 여백은 유지한다. MobileUI에 MobileControlLayout을 연결하고 조이스틱 Background의 stripped 참조만 추가했다. 프리팹 원본·입력 액션·전투 수치는 변경하지 않았다.
- 쿨타임: Player의 기존 nextTacticalReadyTime 규칙을 유지하고 성공 시전 당시 표의 기간을 저장해 TacticalCooldownRemaining/Progress를 노출한다. 기존 SprintCooldownUI에 전략 바인딩을 추가해 원본 아이콘 위 원형 어두운 덮개와 남은 초를 표시한다. 실패는 타이머를 시작하지 않고 게임 시간 정지 중 유지한다. 전략 입력은 기존 PointerDown/Submit만 소유하며 Click 해제 때 중복 시전하지 않는다. 매 프레임 재연결/소유자 변경/비활성 버튼 초기화에서 표시가 중복되지 않는다. 전략 미장착 시 기존 물의 방패30009 대체 동작과 표의6초를 유지했으며 새 수치를 정하지 않았다.
- 좌우 설정: PlayerStatusPanel의 기존 음량 설정 안에 `조작 위치` 버튼을 추가하고 제목을 `설정`으로 바꿨다. 기본 `버튼 왼쪽 · 이동 오른쪽`, 반전 `이동 왼쪽 · 버튼 오른쪽`을 표시하고 즉시 적용한다. MobileControlLayout이 씬 내부 배치와 PlayerPrefs `MobileControls.Swapped` 저장을 소유한다. CanvasSafeArea는 원본 앵커/위치/pivot 기준 반전 API를 제공해 inset 누적 없이 대응한다. 조이스틱 Background 위치도 반전하지만 아이콘/텍스트/버튼 순서는 뒤집지 않는다. 변경 시 기존 조이스틱 입력을 초기화하고 팝업/Time.timeScale 소유권은 바꾸지 않는다.
- 새 검증: 실제 Unity6000.5.0f1 격리 PlayMode MobileReadinessTests는 최초8/12(4개 기능 부재)→12/12. 확장 시 headless TMP의 그래픽 장치 오류1건을 환경 문제로 분류하고 `RunUnity.ps1 -Graphics`의 그래픽 포함 배치 실행으로 검증했다. 재연결 덮개 중복 및 독립 리뷰의 비활성 버튼 Awake 이전 null/CanvasSafeArea 단독 재활성화 반전 유실을 회귀로 재현(13/16,3실패) 후 수정해 **최종16/16 통과·실패/생략0**. 회귀는 실제 전략 시전/재사용 거절/정지·실패/표시/중복 방지, 설정 버튼 클릭/재열기/저장·새 객체 복원, 반복 반전/컷아웃/루트·안전 영역 단독 재활성화, 실제 VariableJoystick 입력 초기화, 기존 대시 표시를 포함한다. 원본 프로젝트 전체 테스트 수가 아니다.
- 별도 새 검증: DashCooldownValidation **8/8 통과**. CheckMobileLayout.mjs는 실제 씬의 5개 순서·새 컴포넌트 참조와6개 화면 조건의 정적 좌표 **30/30 통과**. RunPlayerCompile.ps1로 실제 원본 캐시 Android 조건의 Assembly-CSharp 직접 컴파일 성공(exit0), 기존 경고3개(CS0252 1·CS0618 2), 생성 DLL의 NUnit 참조/EnemyPhysics 테스트 타입0 확인. 새 Mobile 소스의 캐시 누락을 보완했다. Editor 조건 컴파일은 격리 Unity가 실제 수행했다. 변경 코드/테스트/문서 공백 검사 통과이며 원본 씬의 기존 CanvasSafeArea 빈 문자열 후행 공백4곳은 그대로다.
- 환경/검토: 첫 샌드박스 임시 Unity의 라이선스 IPC 정체를 확인해 직접 띄운 검증 PID만 종료하고 정상 권한으로 실행했다. Dash 도구의 NuGet 사용자 설정 접근 제한도 정상 권한에서 해소했다. 원본 에디터/전역 Play From Title·원본 Library DLL을 변경하지 않았다. 코드 리뷰의 두 지적을 수정하고 재검토에서 중요한 추가 문제 없음. 임시 결과 `%TEMP%/sbs-android-readiness/mobile-controls-final.xml`; 영속 근거는 위 테스트/실행 도구와 기록이다.
- 남은 검증/직접 확인: Play 종료 후 수정된 MainScene을 재로드 → `Tools > Play From Title` 해제 → MainScene Play → 버튼 순서 확인 → 전략 시전 후 원형 덮개/남은 초·쿨타임 중 재사용 거절 확인 → 일시정지 → 설정(톱니바퀴) → `조작 위치` 클릭 → 이동 왼쪽/버튼 오른쪽 전환 확인 → 뒤로가기/재개 후 동시 조작 → 다시 설정에서 복원 및 게임/앱 재시작 후 선택 유지 확인. `File > Build Profiles > Android > Build And Run`으로 새 APK를 설치해 좌우 가로 회전/컷아웃/홈 복귀도 확인한다. 정상은5개 버튼 순서·표시·저장된 좌우 배치가 유지되고, 일시정지 중 쿨타임과 게임이 진행되지 않으며 전환 후 이전 이동 입력이 남지 않는 것이다. 이상 시 Console/Logcat 첫 예외, MobileUI의 새 컴포넌트와 Button/Joystick/Background 참조, 씬 재로드·새 APK 설치, PlayerPrefs 선택과 설정 문구를 확인한다. 이번 새 전체 Android 빌드/원본 MainScene 렌더링/실기기 조작감은 미검증이다.

## 2026-11-12 Android 실기기 모바일 조작 UI 위치 수정

- 사용자 사진/보고: 왼쪽 스킬 버튼이 화면 끝에 붙지 않고, 오른쪽 이동 컨트롤러가 모서리에 몰려 조작이 어려우며, 전략기 위치도 어색하다. 사진은 촬영 방향이 세로인 가로 게임 화면이다. 앞선 가로 방향 재빌드 이후 실제 UI 배치 피드백으로 취급한다.
- 원인: MainScene MobileUI/Button(4개 버튼 묶음)이 중앙 앵커에 X=-875, 전략기 Skill도 중앙 앵커에 (916,-200) 고정 좌표라 와이드 화면에서 가장자리 기준 간격이 변한다. 조이스틱은 오른쪽 아래 앵커의 root와 Background 오프셋 합으로 오른쪽에서 약179·아래186(기준 좌표)에 위치해 256 크기 컨트롤의 바깥 여백이 작았다. CanvasSafeArea 자체를 변경하지 않고 잘못된 기준점과 오프셋을 바로잡았다.
- 수정: 버튼 묶음은 왼쪽 중앙 앵커, (85,80)으로 변경해 기존 버튼 순서·크기·세로 배치를 유지했다. 조이스틱 root는 오른쪽 아래 (-960,0), Background는 (660,280)으로 변경해 중심을 안전 영역 오른쪽에서300·아래에서280 위치에 둔다. 전략기는 오른쪽 아래 (-300,500), 120×120으로 조이스틱 위 중앙에 정렬했다. 조이스틱 바깥 여백은 오른쪽172·아래152, 전략기와 컨트롤 사이 간격은32(1920×1080 기준)다. 좌우 역할·프리팹 원본·기존 GUID·입력 참조·쿨다운/전투 동작은 보존했다.
- 새 영속 회귀: `node tools/AndroidReadinessValidation/CheckMobileLayout.mjs`가 실제 MainScene/조이스틱 프리팹의 직렬화 좌표를 읽어 CanvasSafeArea/Expand의 안전 영역 스케일과 VerticalLayoutGroup 배치를 계산한다. 16:9·20:9·좌 컷아웃·우 컷아웃+하단 제스처 영역·4:3 태블릿·720p의 6조건에서 왼쪽 밀착/4개 버튼 수직 범위/조이스틱 여백/전략기 정렬·겹침·크기를 검사한다. 수정 전 **9/30 통과·21 실패 → 수정 후 30/30 통과**. 정적 좌표 회귀이며 Unity 렌더링·터치·실기기 검증이 아니다. 기존 PlayMode 8/8을 재실행하지 않았고 새 컴파일/Unity 자동 테스트/Android 빌드는 **0회**다.
- 변경 보존: 시작 시 MainScene의 Guard 직렬화 순서·PlayerController 활성화 및 CanvasSafeArea 빈 문자열 공백 등 사용자/Unity 변경이 있었고 그대로 보존했다. ProjectSettings·셰이더·기타 기존 수정과 생성 파일도 건드리지 않았다. 전체 scene diff 공백 검사는 시작 시 존재하던 CanvasSafeArea 빈 문자열의 후행 공백 4곳을 계속 보고하며 이번 UI 좌표 변경의 추가 공백 문제는 없다.
- 직접 확인: Play 종료 후 외부 씬 변경을 재로드하고 `Assets/9.Scenes/MainScene.unity` 열기 → `Tools > Play From Title` 해제 → Game 뷰 16:9/20:9 및 Device Simulator 컷아웃에서 Play → `File > Build Profiles > Android > Build And Run`. 정상은 스킬 4개가 왼쪽 안전 영역 가장자리를 따라 유지되고 오른쪽 이동 컨트롤러가 모서리에서 떨어지며, 전략기가 그 위에 겹침 없이 표시되는 것이다. 조이스틱을 누른 채 반대 손가락으로 공격·Guard·Sprint·전략기 입력, 기기 좌우 회전·홈 복귀도 확인한다. 전략기 발동은 기존 획득 조건을 따르며 새 보상/스킬을 자동 부여하지 않았다. 이상 시 씬 재로드 여부, MobileUI/Button·Skill 앵커/좌표, Variable Joystick의 씬 override와 CanvasSafeArea 활성, 새 APK 설치 여부 및 Logcat 첫 예외를 확인한다. 다음은 실기기 배치·엄지 도달 범위 확인이며 실제 편안함은 좌표 검사로 확정하지 않는다.

## 2026-11-12 Android 기기 실행 후 가로 방향 설정 수정

- 사용자가 Android 빌드 및 기기 실행 완료를 보고했다. 이는 앞선 NUnit 링크 수정 이후 사용자 확인 결과이며 에이전트가 전체 빌드를 실행한 결과로 확대하지 않는다. 실행 화면이 세로로 나온다는 추가 문제가 있다.
- 원인 근거: 현재 PlayerSettings가 Auto Rotation(`defaultScreenOrientation: 4`), 세로 정방향/역방향 및 가로 양방향 모두 허용, OS 회전 설정 따름(`useOSAutorotation: 1`)이었다. 직전 생성 Android Manifest의 activity도 `screenOrientation="fullUser"`였다. 런타임 소스에서 Screen.orientation/autorotate를 덮어쓰는 코드는 발견되지 않았고 Android 프로필의 PlayerSettings override는 비어 있다.
- 최소 수정: ProjectSettings의 Portrait/Portrait Upside Down 허용만 `0`으로, useOSAutorotation을 `0`으로 변경했다. Auto Rotation과 가로 좌/우 허용은 유지하므로 센서 기준 가로 양방향을 지원한다. 기존 회사명/제품명·입력 preloadedAssets·Android 배칭/압축 등 사용자 변경은 보존했다. 런타임·씬·프리팹·생성 Manifest는 수정하지 않았다.
- 검증: 직렬화 설정 및 변경 diff 정적 확인만 수행했다. 이번 수정 후 새 컴파일·자동 테스트·Android 빌드·기기 실행은 **0회**다. 직전 빌드 Manifest는 원인 근거이며 수정 후 산출물이 아니다.
- 직접 확인: Unity `Edit > Project Settings > Player > Android > Resolution and Presentation`에서 Default Orientation=Auto Rotation, Portrait/Portrait Upside Down 해제, Landscape Left/Right 선택, Auto Rotation Behavior=Sensor를 확인 → `File > Build Profiles > Android > Build And Run`으로 재빌드/재설치 → 휴대전화를 세로로 잡고 앱 시작 및 홈 복귀, 좌/우 가로 회전, Title/MainScene 확인. 정상은 게임이 가로를 유지하고 양쪽 가로 방향에서 버튼/HUD가 안전 영역 안에 표시되는 것이다. OS 회전 잠금 켜짐/꺼짐도 확인한다. 이상 시 설치된 APK가 새 빌드인지, 위 PlayerSettings 및 프로필 override, 새 생성 Manifest의 screenOrientation, Logcat 첫 예외를 확인한다.

## 2026-11-12 Android UnityLinker NUnit 누출 수정

- 사용자 실제 빌드 로그: 11:00:06~11:03:08 Android 빌드가 ManagedStripped 단계에서 실패했다. `Assembly-CSharp.dll` 안의 `BossAreaFollowupTests` 처리 중 `nunit.framework` 해석 실패(IL1005)가 직접 원인이다. 앞선 USB 기기 검출 문제와 별개이며 기기 연결 해결 여부는 미확인이다.
- `Assets/Tests/EnemyPhysics`의 테스트 5개가 별도 테스트 asmdef나 에디터 조건 없이 기본 게임 어셈블리에 포함되어 있었다. 각 파일 전체에 `UNITY_EDITOR` 조건만 추가해 에디터 테스트 소스와 GUID·기존 런타임 구조를 보존했다. NUnit을 앱에 추가하거나 stripping 수준을 낮추지 않았다. 기존 사용자/Unity의 씬·셰이더·프로필·ProjectSettings 변경과 생성 파일은 보존했다.
- 영속 회귀 도구 `tools/AndroidReadinessValidation/RunPlayerCompile.ps1` 추가: 실제 Android player 캐시 응답을 사용하되 NUnit 참조를 제거하고 게임 어셈블리를 별도 임시 경로로 컴파일한다. 수정 전에는 위 5개 테스트의 NUnit/테스트 특성 누락으로 실패(exit 1), 수정 후에는 성공(exit 0, 기존 경고 3개: CS0252 1·CS0618 2). 에디터 조건의 Assembly-CSharp 직접 컴파일도 성공(exit 0, 같은 경고 3개).
- Unity.Cecil로 새 DLL 검사: Android 조건은 NUnit 참조 **0**, 해당 테스트 타입 **0**; 에디터 조건은 NUnit 참조 **1**, 해당 테스트 타입 **5**. Android 도구에 NUnit 참조·테스트 타입 부재 검사를 포함했다. 이번 자동 검증은 컴파일/어셈블리 구성 검사이며 NUnit 테스트 실행 수는 **0**이다. 원본 Library DLL을 덮어쓰거나 두 번째 Unity를 열지 않았다.
- 남은 검증/직접 확인: 원본 Unity가 임포트·컴파일를 마칠 때까지 기다린 뒤 `File > Build Profiles > Android`에서 동일 Development Build를 재시도한다. 정상은 `ManagedStripped`에서 위 NUnit/IL1005 오류가 사라지고 빌드가 다음 단계로 진행하는 것이다. 전체 Gradle/IL2CPP/APK 및 기기 실행은 이번에 재실행하지 않았다. 실패하면 Console/Editor.log의 **새 빌드 첫 오류**를 확인하고, 기기 오류가 다시 나오면 Run Device Refresh·USB 디버깅/승인 상태를 확인한다. 에디터 테스트 목록 보존은 `Window > General > Test Runner`에서 해당 클래스 이름으로 확인할 수 있으며 실제 테스트 성공은 별도 실행이 필요하다.

## 2026-11-12 USB 연결 후 Android 기기 미인식 조사

- 사용자 보고: USB 연결 상태에서도 Unity가 기기 연결/USB 드라이버 확인 오류를 표시한다. Unity 6000.5.0f1 내장 SDK의 `adb devices -l`을 실제 실행했으며 `List of devices attached` 아래 기기 목록이 비어 있었다. 따라서 현재 이 ADB에서는 배포 대상이 검출되지 않는다. APK 컴파일 성공/실패 여부는 이 결과로 판단하지 않는다.
- Windows 현재 장치의 WPD 및 Android/ADB/주요 휴대전화 이름 필터에서도 항목이 나오지 않았다. 이 필터 결과만으로 드라이버 문제라고 확정하지 않는다. 휴대전화 USB 디버깅·승인, 데이터 지원 케이블·직결 포트, 제조사 드라이버를 순서대로 확인해야 한다. Unity에서 실제 선택한 SDK 경로는 아직 미확인이다.
- 이번 조사 중 씬·셰이더·렌더링 설정·Android 프로필·ProjectSettings 등의 수정 및 Addressables/PerformanceTestRun 생성 파일이 관찰되었다. 기존 사용자/Unity 변경으로 보존하고 변경·되돌리기·스테이징하지 않았다. 이번 수정은 이 인수인계 기록뿐이다. 새 컴파일/테스트/빌드/기기 실행은 0회다.
- 직접 확인: 휴대전화 잠금 해제 → 개발자 옵션의 USB 디버깅 활성 → USB 재연결 후 디버깅 허용 → Unity `File > Build Profiles > Android > Run Device > Refresh`. 정상은 기기 이름이 나타나 선택 가능하고 ADB 상태가 `device`인 것이다. 계속 비어 있으면 데이터 케이블/다른 포트와 장치 관리자를 확인하고, `unauthorized`면 휴대전화 승인 팝업을 확인한다. 기종 확인 후 제조사 공식 드라이버 경로를 안내한다.

## 2026-11-12 Android 작업 재개 전 상태 확인

- 사용자 요청은 어제 Android 빌드 준비 작업의 상태 확인이다. 실제 시작 상태는 `feature/boss-appear-6-times`, HEAD `00f4c85` (`fix: Android 입력 및 화면 안전 영역 대응`), 작업 트리 깨끗함. 로컬에 기록된 upstream과 ahead/behind `0/0`이며 이번에 원격 fetch는 하지 않았다.
- 어제 완료된 터치 Guard 연결·취소 처리, New 입력 모듈, MainScene 두 Canvas의 1920×1080/Expand 및 CanvasSafeArea 연결, 플러그인 UNITY_EDITOR 보호가 현재 코드·씬·설정에 존재함을 정적으로 대조했다. 기존 구현을 반복하거나 씬·설정·런타임 코드를 수정하지 않았다.
- Android 설정은 IL2CPP/ARM64, 최소 API 26, Target SDK 자동(`0`), activeInputHandler `1`이다. Android 프로필은 전역 씬 목록을 사용하며 현재 Development Build와 App Bundle은 모두 꺼져 있다. 전역 활성 씬은 Title/Load/Main/Giung/Lobby 순서다. GiungScene 포함은 현 상태 기록이며 임의로 제외하지 않았다.
- 이번 실행은 정적 대조와 diff 공백 검사뿐이다. 새 컴파일·자동 테스트·Play·APK/AAB 빌드·기기 실행은 **0회**다. 아래 8/8 및 컴파일 성공은 11월 11일 결과이며 오늘 재실행 결과가 아니다. SDK/NDK/JDK 설치, 실제 카탈로그·번들, 기기 성능은 이번에 확인하지 않았다.
- 다음 우선순위/직접 확인: Unity 재시작 후 Console 첫 오류 확인 → `Tools > Play From Title` 해제 → `Assets/9.Scenes/MainScene.unity` Play에서 Guard 짧게 누름/유지/해제 및 화면비·안전 영역 확인 → `File > Build Profiles > Android`에서 Development Build를 켜고 연결 기기로 `Build And Run`. 정상은 패링→홀드 가드→해제, 조이스틱과 다른 버튼의 동시 조작, 팝업/홈 복귀 후 고착 없음, HUD/버튼의 안전 영역 유지다. 실패 시 Console/빌드 로그의 첫 오류, Guard 참조와 InputSystemUIInputModule, Android Logcat 첫 예외, Screen.safeArea 및 Profiler CPU/GPU/GC Alloc을 확인한다.

## 2026-11-11 Android 호환 수정 및 종료 인수인계

- 사용자 요청: Android 점검 문제 수정에 이어 컴퓨터 종료 전 진행 사항 정리·커밋·push. 기준 브랜치 `feature/boss-appear-6-times`, 시작 HEAD `fe3b0cf`. 시작 시 Handoff의 앞선 점검 변경만 있었고 보존했다. 브랜치 전환·사용자 Unity 재실행·원본 씬 자동 저장은 하지 않았다.
- 완료: MainScene Guard 버튼을 새 PlayerGuardButton에 연결했다. 기존 Player.TryParry/PlayerDefense를 재사용해 터치 누름→패링→홀드 가드→소유 손가락 해제로 동작한다. 다른 손가락 해제·정지 중 눌림 예약을 방지하고, 버튼 비활성화·팝업 정지·앱 포커스 손실·앱 일시정지·Player 비활성화·대시 때 터치 방어를 정리한다. 기존 키보드/게임패드 경로·전투 수치 유지.
- 완료: Active Input Handling을 New(`1`)로 변경하고 BaseScene의 EventSystem 자동 생성도 InputSystemUIInputModule로 맞췄다. 기존 빌드 씬의 UI 입력 모듈은 이미 New였다. MainScene MobileUI/Canvas를 1920×1080·Scale With Screen Size·Expand로 맞추고 CanvasSafeArea를 연결했다. 안전 영역에 기존 자식 앵커를 매핑하며 화면 변경 때 재계산하고 전체 화면 stretch 배경은 유지한다. 계층·기존 버튼/슬라이더·프리팹 GUID는 보존했다. 실제 Android 컷아웃 화면은 미검증이다.
- 예방 수정/앞선 판단 정정: MissingScriptsRemover의 using UnityEditor를 UNITY_EDITOR로 보호했다. 수정 전 직접 컴파일도 통과하여 기존 using이 실제 빌드를 막는다고 재현하지 못했다. 앞선 점검의 확정적인 빌드 위험 설명은 이 결과로 제한한다. 예방 정리이며 실제 APK 빌드 성공을 뜻하지 않는다.
- 성능 판단 정정: MainScene은 `Enemy Spawn System` 프리팹을 참조하고 그 안의 Director.poolProvider는 SceneEnemyPool이다. 일반 적/XP는 이미 Managers.Pool 경로를 사용한다. 기존 단독 스포너·드롭의 Instantiate fallback을 무작정 교체하지 않았다. OverlapCircleAll의 배열 할당 및 실제 Android CPU/GPU/GC·발열은 여전히 측정 대상이며 성능 개선 완료라고 주장하지 않는다.
- 새 검증: Unity 6000.5.0f1 격리 PlayMode `MobileReadinessTests` **수정 전 0/8 통과·8 실패 → 수정 후 8/8 통과**, 실패/생략 0. 터치 패링/홀드/소유 포인터 해제·빠른 해제·정지 중 입력·포커스 손실·버튼 비활성화·팝업 정지 후 복귀·안전 영역 반복 변경 및 전체 화면 배경·New EventSystem 자동 생성/중복 방지를 다룬다. 영속 소스 `Assets/Tests/PlayMode/SceneFlow/MobileReadinessTests.cs`, 실행 도구 `tools/AndroidReadinessValidation/RunUnity.ps1`. 프로젝트 전체 테스트를 실행한 것은 아니다.
- 새 컴파일: `tools/AndroidReadinessValidation/RunCompile.ps1`로 플러그인 1개(UNITY_EDITOR 제외 조건) 및 Combat.Runtime/Enemy.Runtime/Boss.Runtime/Encounter.Runtime/Assembly-CSharp/Assembly-CSharp-Editor 6개 컴파일 통과. 기존 경고 3개(CS0252 1, CS0618 2). 캐시 응답을 활용한 직접 C# 컴파일이며 Gradle/IL2CPP 전체 Android 빌드와 구분한다. diff 공백 검사 통과.
- 검증 환경: 원본과 별개인 짧은 임시 프로젝트에서 실제 런타임 소스·기존 데이터 JSON·로컬 패키지 캐시를 사용했다. 샌드박스의 라이선스 IPC 초기화 정체로 임시 검증 PID만 경로 대조 후 종료하고 정상 사용자 권한에서 실행했다. 첫 검증의 필수 데이터/패키지 누락과 새 partial 스크립트 meta GUID 길이 오류를 보완한 뒤 위 최종 결과를 얻었다. 원본 Unity·전역 Play From Title은 변경하지 않았다. 임시 결과 XML은 `%TEMP%/sbs-android-readiness/green-fixed-meta.xml`이며 영속 근거는 위 테스트 소스와 결과 요약이다.
- 중단 지점/다음 우선순위: 사용자가 종료를 요청해 추가 변경·Android 빌드 시작은 멈췄다. 수정 내용은 구현 및 위 회귀 검증까지이며, 실제 MainScene 화면 회귀·Android APK/AAB 전체 빌드·기기 설치·카탈로그/번들·멀티터치·CPU/GPU/GC·발열 검증은 남아 있다. 다음 세션에서 이미 완료된 보스 일정 작업이나 터치 연결을 처음부터 반복하지 않는다.
- 직접 확인 순서: Unity 재시작(입력 백엔드 변경 반영) → Console 첫 오류 확인 → `Tools > Play From Title` 해제 → `Assets/9.Scenes/MainScene.unity` Play → Guard를 짧게 누르면 패링, 유지하면 가드, 떼면 종료 확인. 조이스틱 유지 중 다른 손가락으로 약/강공격·Sprint·Skill을 확인하고 팝업/홈 이동 후 복귀에서 가드가 고착되지 않아야 한다. MobileUI/Canvas의 CanvasSafeArea 활성과 CanvasScaler를 확인한 뒤 Game 뷰 16:9·20:9·다른 해상도 및 Device Simulator 컷아웃을 확인한다. 정상은 HUD/버튼이 화면 안전 영역 안에 있고 결과 배경은 전체 화면을 덮는 것이다. 이어 `File > Build Profiles > Android > Development Build > Build And Run`으로 실제 기기 확인. 오류 시 Console 첫 오류/Guard 참조/InputSystemUIInputModule, 기기의 Android Logcat 첫 예외, 화면 크기/Screen.safeArea, Profiler CPU/GPU/GC Alloc부터 확인한다.

## 2026-11-11 Android 빌드 위험 정적 점검

- 기준: `feature/boss-appear-6-times`, HEAD `a89c09e`, Unity `6000.5.0f1`. 시작 시 `docs/AI/Handoff.md`에 기존 변경이 있었으며 보존했다. 코드·씬·프리팹·설정은 수정하지 않았다.
- 우선순위 1(높음, 코드 확인/빌드 재현 전): `Assets/Plugins/AllIn1SpriteShader/Demo/Scripts/MissingScriptsRemover.cs:1`의 `using UnityEditor;`가 조건부 컴파일 밖에 있다. 상위 AllIn1SpriteShaderAssembly.asmdef는 플랫폼 제한이 없어 플레이어 빌드 컴파일 오류가 예상된다. 메서드 내부의 UNITY_EDITOR만으로 using은 제외되지 않는다. Android 전용 문제가 아니라 플레이어 빌드 공통 위험이다.
- 우선순위 2(높음, 연결 부재 확인): MainScene Guard 버튼에 패링 호출이 없고 런타임 버튼 연결에서도 패링 경로가 없다. Player/Parry 바인딩은 키보드 E·게임패드 buttonNorth뿐이다. Player.TryParry의 가드 유지 판정도 InputAction.IsPressed에 의존하므로 터치 누름/해제 연결을 함께 다뤄야 한다. 이동·약/강공격·전략 버튼 경로는 이미 존재하므로 모바일 입력 전체를 미구현으로 취급하지 않는다.
- 우선순위 3(설정 확인, 기기 영향 미검증): ProjectSettings의 activeInputHandler=2(Both). Unity 공식 Android 안내/이슈에서 지원 제한과 입력·성능 위험이 확인된다. New 전환 전 UI 입력 모듈·플러그인 의존성을 확인해야 한다.
- 우선순위 4(중간, 화면 영향 미검증): MainScene MobileUI 및 Canvas의 CanvasScaler가 Constant Pixel Size/Scale Factor 1이며 자체 코드에 Screen.safeArea 대응이 없다. 고해상도·화면비·컷아웃 기기에서 버튼 크기와 배치를 확인해야 한다.
- 성능 후보(미측정): EnemySpawner의 Instantiate, EnemyHealth의 경험치 오브젝트 Instantiate, PlayerCombat/LightSkillFx의 OverlapCircleAll 결과 배열 할당이 있다. 다수 적/투사체에서 GC·프레임 저하를 측정할 필요가 있으나 성능 장애로 단정하지 않는다. LightSkillGlow는 Resources 머티리얼과 GLOW_ON/HSV_ON 키워드가 있어 이름 검색만을 근거로 셰이더 누락이라고 판단하지 않았다.
- 긍정/호환 범위: Android IL2CPP·ARM64, 최소 API 26, Title/Load/Main/Lobby 씬 등록 및 Android 프로필 확인. ARM32·API 25 이하 단말은 현재 설정의 지원 대상 밖이다. SDK/NDK/JDK 설치·Gradle·IL2CPP 실제 컴파일·카탈로그/번들·서명·설치·기기 성능은 확인하지 않았다. 이번 컴파일/자동 테스트/Android 빌드/기기 실행은 모두 0회다.
- 다음 순서/직접 확인: 위 빌드 컴파일 위험 정리 → File > Build Profiles > Android에서 Development Build로 Build And Run → TitleScene에서 게임 시작 → MainScene에서 조이스틱을 유지하며 약/강공격·Sprint·Skill·Guard 동시 조작 → 레벨업/일시정지·홈 이동 후 복귀·보스전 확인. 정상은 입력 누락 없이 의도한 행동과 HP/MP/UI가 유지되는 것. Guard 터치 경로는 현재 미연결 상태이므로 연결 후 검증한다. 실패 시 Console/Editor.log의 첫 컴파일 오류, 기기 Android Logcat의 첫 예외, Guard 이벤트·입력 모듈, CanvasScaler/안전 영역, Profiler의 GC Alloc/CPU/GPU를 확인한다. 사용자 요청 시 최소 수정 후 실제 Android 빌드·기기 검증으로 이어간다.

## 2026-11-11 사용자 MainScene 확인 완료 및 현재 상태 정정

- 실제 Git 상태: `feature/boss-appear-6-times`, HEAD `a89c09e` (`보스 3분마다 등장, 3분마다 몬스터와 보스 강해짐`). 이번 기록 시작 시 작업 트리는 깨끗했다. 아래 구현 당시의 미커밋·HEAD 기록은 과거 상태다.
- 현재 `MainBossEncounterSchedule.asset`에는 3/6/9/12/15/18분 모두 보스 프리팹이 연결되어 있다. 2~6회차의 생성 오프셋은 `(0,0,0)`이다. 보스 및 일반 적 프리팹은 `Assets/1.Prefabs/Boss`, `Assets/1.Prefabs/Normal Enemy` 아래로 정리되어 있다. 아래 기록 및 `BossEncounterSchedule.md`의 나머지 5칸 미지정·예상 경고 5개 설명은 초기 설정에 한정된다.
- 사용자는 직전 안내한 MainScene의 보스 6회 등장·처치 후 재개·구간별 강화 확인에 대해 "그거 확인 했어"라고 응답했다. 사용자 직접 확인 완료로 기록하며 동일 확인을 다음 우선순위로 반복하지 않는다. 세부 측정값이나 개별 애니메이션까지 별도로 검증했다고 확대하지 않는다.
- 이번 작업은 상태 확인과 인수인계 갱신이며 새 컴파일·자동 테스트·Unity Play 실행은 0개다. 아래 25/25 등은 이전 구현 당시 결과로, 현재 프리팹·씬 변경 전체를 새로 검증한 결과가 아니다. 실제 카탈로그·번들·Android 빌드·기기 검증은 남아 있다.
- 다음: 이번 보스 일정 작업의 확인은 완료로 취급한다. 후속 게임 기능은 관련 기획과 구현을 대조해 정하며, 마지막 보스 처치 후 승리·보상·히든 보스 조건은 합의 없이 추가하지 않는다. 통합/배포를 진행할 경우 최신 프리팹·씬 구성을 포함한 검증을 수행한다.
- 문서 확인: 이 최신 항목의 브랜치·커밋 및 6개 프리팹 연결 상태를 실제 Git/에셋과 대조한다. 기존 게임 확인 절차는 아래에 보존하며 오류가 발생하면 Console 첫 오류와 해당 회차의 프리팹·대상·HP바 참조를 확인한다.

## 2026-11-11 보스 6회 일정 구현

- 현재 브랜치 `feature/boss-appear-6-times`, HEAD `28102a9`. 시작 시 코드/씬 변경은 없었고, 앞선 설계 문서와 인수인계 변경을 보존했다. 이번 구현은 미커밋 상태이며 브랜치 전환·커밋·push는 하지 않았다.
- 사용자 승인 설계: `docs/superpowers/specs/2026-11-11-boss-encounter-schedule-design.md`, 실행 기록: `docs/superpowers/plans/2026-11-11-boss-encounter-schedule.md`, 사용법: `docs/AI/BossEncounterSchedule.md`.
- `BossEncounterSchedule`에 회차별 등장 시각·보스 프리팹·월드 생성 오프셋을 분리했다. Controller는 기존 Director 단일 시계로 다음 경계를 예약하고, 비활성 상태에서 새 보스의 대상·HP바를 준비한 뒤 등장 연출을 시작한다. 처치 후 다음 회차와 일반 전투를 재개한다. 기존 공개 API/직렬화 필드를 보존했고 Schedule 없는 씬은 기존 단일 등장 경로다. EnemyHealth에 공용 Slider 연결/해제 API, ZombieSlimeBoss에 명시적 SetTarget을 추가했다. Encounter asmdef는 기존 Combat.Runtime을 직접 참조하며 런타임 코드를 다른 asmdef로 옮기지 않았다.
- MainScene 변경은 Boss Encounter의 schedule/bossTarget 참조 두 줄이다. `Assets/3.Datas/MainBossEncounterSchedule.asset`의 시각은 180/360/540/720/900/1080초이며, 3분에 기존 BeastZombie(오프셋 0,9.26,0)만 연결했다. 나머지 5회차는 사용자 승인대로 미지정이다. 미지정은 경고 후 건너뛰며 다른 보스로 대체하지 않는다. 시각 양수·유한값·오름차순, 프리팹 구성, Director 시간 한도를 검사하며 오류가 시계를 잠그지 않게 했다. 자동 승리·보상·히든 보스는 추가하지 않았다.
- 실제 Unity 6000.5.0f1 PlayMode: 새 기능 전 **1/17 통과·16 실패**(모두 일정 기능 부재), 구현 후 **17/17**, 확장 후 **22/22**. 독립 코드 리뷰의 여러 회차 경과 후 과거 경계를 예약하는 정지를 새 테스트로 재현(**22/25 통과·3 실패**)하고, 이미 지난 회차를 즉시 순서대로 처리하도록 고쳐 최종 **25/25 통과**, 결과 Passed/프로세스 exit 0. 범위는 서로 다른 프리팹 6회·1080초 경계·타이머 정지/재개·반복 프리팹의 새 체력·누락/오류·활성 프리팹 초기화 순서·3종 대상 연결·공용 HP바·비활성/제거·여러 과거 회차·기존 단일 경로다. 영속 테스트: `Assets/Tests/PlayMode/Encounter/BossEncounterScheduleTests.cs`.
- 추가 새 실행: `BossEntranceValidation` **6/6**, `PlayerHitFeedbackValidation` **7/7**. 최종 Unity Roslyn으로 Combat.Runtime/Enemy.Runtime/Boss.Runtime/Encounter.Runtime/Assembly-CSharp/Assembly-CSharp-Editor **6개 컴파일 성공**, 기존 경고 3개(CS0252 1, CS0618 2). 변경 diff 공백 검사 및 신규 meta/씬 참조 대조 통과. 프로젝트 전체 Unity 테스트를 실행했다고 주장하지 않는다.
- 환경: 원본 Unity가 열려 있어 임시 프로젝트에 실제 관련 4개 런타임 소스와 테스트를 복사해 실행했다. 최초 샌드박스 실행은 라이선스 IPC 거부로 테스트를 시작하지 못했으며, 해당 검증 프로세스만 경로/PID 대조 후 종료하고 정상 사용자 권한에서 실행했다. 사용자 에디터·전역 Play From Title 옵션·원본 씬 전체 저장·프리팹·패키지·Project Settings는 건드리지 않았다. 원본 프로젝트 화면, 실제 프리팹별 애니메이션/리소스, 실제 18분 플레이, 카탈로그/번들, Android 빌드/기기는 미검증이다. 임시 결과는 `.utmp/BossSchedule`에 있지만 위 영속 소스·결과 요약이 검증 근거다.
- 직접 확인: 사용자 씬 변경 보존 → Play 종료/임포트 완료/Console 첫 오류 확인 → `Tools > Play From Title` 해제 → `Assets/9.Scenes/MainScene.unity` 다시 열기 → `Boss Encounter > Boss Encounter Controller > Schedule` 또는 Project의 `MainBossEncounterSchedule.asset` 선택. Entries 0~5의 시각·Boss Prefab·Spawn Offset을 확인하고 미정 회차는 필요 시 직접 지정한다. Play 중 `Enemy Spawn System > EnemySpawnDirector > 테스트/진행시간 30초 앞으로`로 03:00 진입 → 야수 등장/진행 시계·일반 스폰 정지/전투 지속/등장 뒤 HP바 페이드 → 처치 뒤 재개를 확인한다. 기본 설정의 미지정 경고 5개는 예상 결과다. 다른 회차를 지정하면 해당 보스와 HP바, 18:00 마지막 등장까지 확인한다.
- 이상 시: Console의 회차·시각별 오류, Schedule과 Boss Target/Anchor/HP바 참조, 프리팹 루트 EnemyHealth·지원 보스·야수 패턴 선택기, Director 진행 한도를 확인한다. 다음은 실제 MainScene 화면 회귀 확인과 남은 5회차의 보스/생성 위치 지정이며 순서·수치·승리 조건은 임의 확정하지 않는다.

## 2026-11-12 보스 타격 직전 빨간 섬광

- 후속 요청으로 타격 직전 빨간 섬광 연출과 관련 Inspector 설정·프리팹 참조를 제거했다. 기존 공격 범위 표시와 원형 확산은 유지한다. MainScene에서 할퀴기·돌진 전에 빨간 섬광이 나오지 않는지 확인한다. 이상 시 Console 첫 오류 및 해당 보스의 활성 VFX를 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- 빨간 섬광이 표시 초반에 작아졌다가 최대 밝기까지 커지도록 했다. `Pre Hit Flash Width`는 최대 너비다. `Tools > Play From Title` 해제 → `MainScene` Play → 할퀴기·돌진 직전 크기와 밝기 변화를 확인한다. 짧아서 구분이 어려우면 예고 시간을 0.5초로 늘리고, 이상 시 Console 첫 오류와 Width를 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- 빨간 `ParryFlash_00`에도 투명 → 최대 밝기 → 투명 사이클을 추가했다. `Range Fade In Duration`과 `Range Fade Out Duration`의 비율을 타격 전 남은 예고 시간에 맞춰 적용한다. `MainScene`에서 할퀴기·돌진 직전 한 번 반짝이는지 확인한다. 이상 시 Console 첫 오류와 `Pre Hit Flash Lead Time` 및 페이드 값을 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- 후속 요청으로 BeastZombie의 `Pre Hit Flash Textures`에 `MagicBarrier/ParryFlash_00`만 남겼다. MainScene에서 할퀴기·돌진 직전 빨간 이미지 한 장이 유지되다가 타격 때 사라지는지 확인한다. 이상 시 Console 첫 오류와 Inspector의 배열 항목을 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- 프레임 소스를 `Art/Pretty_Magical_Girl/VFX/MagicBarrier`의 원본 PNG `ParryFlash_00`~`04` 다섯 장으로 수정했다. BeastZombie의 `Pre Hit Flash Textures`가 순서를 지정한다. 03·04의 분리된 불꽃 조각이 함께 나오도록 PNG 전체를 한 프레임으로 사용한다. Unity 컴파일·Play·자동 테스트 미실행(0개). MainScene에서 할퀴기·돌진 직전에 다섯 장의 빨간 애니메이션을 확인한다. 이상 시 Console 첫 오류와 Inspector 배열 순서를 확인한다.

- 후속 요청으로 등장·2페이즈 원형 공격에서 빨간 섬광을 제외했다. 할퀴기·돌진은 `ParryFlash_00`~`16`을 이름순으로 남은 예고 시간에 맞춰 한 번 재생한다. Inspector의 예고 시간과 너비는 기존 필드를 유지한다. `Tools > Play From Title` 해제 → `MainScene` Play → 등장·2페이즈 원형은 기존 연출만, 할퀴기·돌진은 타격 직전 빨간 애니메이션을 확인한다. 이상 시 Console 첫 오류, 예고 시간(예: 0.5초)과 프레임 Sprite 임포트를 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- BeastZombie의 할퀴기·원형(등장 포함)·돌진에 기존 `Resources/PlayerDefenseVfx/ParryFlash_00` 한 장을 빨간색으로 표시한다. `Boss Attack Hit Vfx > 타격 직전 빨간 섬광`의 `Pre Hit Flash Lead Time` 기본 0.25초(0이면 끔), `Pre Hit Flash Width` 기본 1.5 월드 단위다. 할퀴기는 피해 애니메이션 이벤트, 원형은 충전 완료 시각, 돌진은 추적 대상의 현재 위치로 예측한 도착 시점을 기준으로 한다. 기존 피해 판정과 타이밍을 유지한다.
- `git diff --check` 통과. Unity 컴파일·Play·자동 테스트 미실행(0개). `Tools > Play From Title` 해제 → `MainScene` Play → 보스 패턴 직전 보스 위치에 빨간 섬광이 표시되고 타격 순간 사라지는지 확인한다. 이상 시 Console 첫 오류, VFX Inspector의 예고 시간, ParryFlash_00의 Sprite 임포트 및 할퀴기 클립의 피해 이벤트를 확인한다.

## 2026-11-12 보스 범위 깜빡임과 등장 섬광

- 추가 요청으로 등장 원형 예고와 타격 순간의 흰색 범위 깜빡임도 제외했다. 기존 등장 확산 VFX와 원형 충전은 유지한다. 현재 깜빡임은 할퀴기·돌진 착지에 적용한다. `Tools > Play From Title` 해제 → `MainScene` Play → 30초 등장 때 원형 예고가 유지되고 안쪽 원이 차오른 뒤 기존 확산이 재생되는지 확인한다. 이상 시 Console 첫 오류와 `Range Material`을 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- 후속 요청으로 2페이즈 원형 패턴(진입 직후와 반복)을 깜빡임에서 제외했다. 기존처럼 바깥 원이 유지되고 안쪽 원이 차오른다. 보스 등장 예고·타격 섬광, 할퀴기, 돌진의 깜빡임은 유지했다. 직접 확인은 `MainScene` Play → 보스 HP 50% 이하 → 원형 예고가 계속 보이고 안쪽 원이 차오르는지 확인한다. 이상 시 Console 첫 오류와 `Boss Attack Hit Vfx > Range Material`을 확인한다. Unity 컴파일·Play·자동 테스트 미실행(0개).

- `BossAttackHitVfx`의 할퀴기·원형 예고와 돌진 착지 범위가 투명에서 최대 밝기까지 올라갔다가 투명해진다. Inspector의 `공격 범위 깜빡임`에서 `Range Fade In Duration`(기본 0.07초), `Range Fade Out Duration`(기본 0.23초)을 조절한다. 돌진은 기존 `Dash Display Duration`을 전체 길이로 쓰고 같은 페이드 비율을 적용한다.
- 등장 원형 타격 프레임에 실제 피해 반경으로 흰색 범위 깜빡임을 시작하고 기존 확산 VFX를 함께 재생한다. 공격 판정과 타이밍은 그대로다. “팅–쾅”은 시각 연출로 적용했다.
- 정적 코드 확인 및 diff 공백 검사. Unity 컴파일·Play·자동 테스트 미실행(0개). 직접 확인은 `Tools > Play From Title` 해제 → `MainScene` Play → 30초 등장 전 주황색 범위 깜빡임과 등장 타격 때 흰색 섬광 확인 → BeastZombie Inspector에서 페이드 시간 조정 후 재시작이다. 이상 시 Console 첫 오류, `Range Material` 및 `Range Color`의 Alpha를 확인한다.

## 2026-11-11 Player 컴파일 경고 정리

- 전략 버튼 자동 검색의 구버전 `FindObjectsSortMode` 인자를 제거하고, 패링 줌 중 활성 카메라 비교에 `ReferenceEquals`를 사용했다. 기존 보호막 버튼 호환 메서드 `TryUseShieldSkill`은 유지했다.
- Assembly-CSharp 재컴파일 오류 0, 경고 0. Unity Play 및 자동 테스트 미실행(0개).
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → `Skill` 버튼으로 장착 전략 스킬 사용 → 적 공격 직전에 E로 패링해 카메라 줌 복귀 확인. 이상 시 Console 첫 오류, `Shield Button` 연결과 Cinemachine의 활성 카메라를 확인한다.

## 2026-11-11 보스 HP 피해 잔량 표시

- GameManager에서 `Boss Health Gauge Preview`를 빼고 `BeastZombie` 프리팹에 옮겼다. 보스 컴포넌트는 자신의 `EnemyHealth`에 이미 연결된 Slider를 사용한다. 플레이어 HP·MP·EXP는 Player의 `Resource Gauge Preview`에서 갱신한다. 피해로 줄어든 보스 HP는 AllIn1SpriteShader UI Mask Hit Effect의 흰색으로 잠시 남았다가 줄어든다. `Boss Hp Speed` 기본값은 0.2다.
- Enemy.Runtime과 Assembly-CSharp 컴파일 성공(기존 경고 3개). Unity Play·셰이더 렌더링·자동 테스트 미실행(0개).
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → 보스를 공격한다. 빨간 바가 먼저 줄고 흰색 잔량이 뒤따라 줄어야 한다. 안 보이면 보스의 `Enemy Health > Health Slider`, `Boss Health Gauge Preview > Boss Hp Damage Material`, Console 첫 오류를 확인한다.

## 2026-11-11 2페이즈 진입 원형 패턴 무적

- BeastZombie가 2페이즈에 진입할 때 예약하는 첫 원형 패턴의 예고 시작부터 공격 모션이 끝날 때까지 보스 피해를 차단한다. 등장 원형 공격과 이후 반복 원형에는 적용하지 않는다. 패턴 종료·중단, 비활성화 및 재스폰 때 무적을 정리한다.
- Enemy.Runtime·Boss.Runtime C# 컴파일과 변경 파일 공백 검사 통과. Unity Play 및 자동 테스트 미실행(0개). 다음은 타격을 계속 넣으며 보스 HP 변화를 확인하는 것이다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → 보스 HP를 50% 이하로 낮춘 뒤 첫 원형 예고·공격 중 공격한다. 보스 HP가 유지되다가 모션 종료 후 다시 줄어야 하고, 이후 반복 원형에서는 공격 중에도 HP가 줄어야 한다. 이상 시 Console 첫 오류와 `2페이지 돌입!` 로그, 최초 원형 여부를 확인한다.

## 2026-11-11 BeastZombie 2페이즈 붉은 테두리

- 최종: 흰 테두리와 붉은 몸체 제보에 따라 몸체 머티리얼 교체와 안쪽 발광을 제거했다. AllIn1SpriteShader `Only render outline?` 머티리얼을 몸체 뒤의 별도 렌더러에 연결해 붉은 바깥 테두리만 표시한다. BeastZombie 프리팹의 피격 색상도 기존 붉은색에서 흰색으로 바꿨다. Boss.Runtime 컴파일 통과, Unity Play·셰이더 렌더링 및 자동 테스트 미실행(0개). `MainScene`에서 HP 50% 이하로 낮춰 몸의 원래 색과 붉은 테두리를 함께 확인한다. 안 보이면 2페이즈 진입 로그, `Phase Two Outline` 자식 렌더러의 머티리얼 및 Console 첫 오류를 확인한다.

- 후속: 별도 `Only Inner Outline` 렌더러 적용 후 보스 몸 전체가 붉게 보인다는 제보로 해당 변경을 되돌렸다. 아래의 기존 URP 2D 테두리 머티리얼 교체 방식을 복원했다. 기존 방식에서 제보된 진입 순간의 파란색은 Unity 화면에서 추가 확인이 필요하다.

- `Test` `556ff93` 기준. `BeastZombie` 프리팹의 `BossController > 2페이즈 테두리`에 AllIn1SpriteShader URP 2D 머티리얼을 연결했다. HP 50% 이하 진입 시 몸체에 2픽셀 붉은 바깥 테두리와 약한 안쪽 발광을 적용한다. 비활성화·재스폰 시 원래 몸체 머티리얼을 복원한다. 공격 예고와 피격 코드 변경 없음.
- Boss.Runtime C# 컴파일과 변경 파일 공백 검사 통과. Unity 임포트·셰이더 렌더링·Play·자동 테스트는 실행하지 않았다(0개). 다음은 애니메이션 방향별 테두리 두께와 실제 피격 화면 확인이다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → BeastZombie HP를 50% 이하로 낮춘다. 2페이즈 진입 때 붉은 테두리가 생기고 이후 이동·공격 중 유지되어야 한다. 이상하면 Console 첫 오류, `2페이지 돌입!` 로그, `Phase Two Outline Material` 참조를 확인한다. 색·두께·밝기는 `BeastZombiePhaseTwoOutline.mat`에서 조절한다.

## 2026-11-11 HP·MP·EXP 게이지 변화 연출

- EXP 레벨업 점멸의 흰색 구간에만 `ExpLevelUpFlash.mat`의 AllIn1SpriteShader UI Mask `Hit Effect`를 연결했다. `MainScene` Player의 `Resource Gauge Preview > Exp Level Up Flash Material`에서 참조한다. 타이밍은 카드 선택 완료 후 기존 3회다. Assembly-CSharp 재컴파일 성공, 기존 경고 3개. Unity 임포트·셰이더·Play 및 자동 테스트는 미실행(0개). 직접 확인 시 카드 선택 후 흰색 점멸을 보고, 이상 시 Console의 셰이더 오류와 머티리얼 참조 및 Hit Effect 활성 상태를 확인한다.

- 추가: 실제 레벨 증가를 감지하면 EXP 바 점멸을 예약한다. 카드 선택 창이 전투를 멈춘 동안 점멸 시간을 소비하지 않으며, 전투가 재개되면 EXP 바 전체가 0.1초 간격으로 흰색과 기존 색을 번갈아 총 3회 점멸한다. 이후 이월 EXP까지 기존 `Exp Speed`로 돌아간다. `CombatUI > CombatPopupController > 테스트/경험치 13 획득`으로 창을 띄우고 1초 이상 기다린 뒤 카드를 선택해 확인한다. 이상 시 실제 레벨 증가, `Resource Gauge Preview` 활성 상태, 전투 재개 여부와 Console 첫 오류를 확인한다. Assembly-CSharp 컴파일 성공, 기존 경고 3개, Unity Play 및 테스트 실행 0개.

- `Test` `556ff93` 기준. `MainScene`의 Player에 실험용 `ResourceGaugePreview` 컴포넌트를 연결했다. 증가 시 흰색이 새 목표까지 먼저 표시되고 컬러가 뒤따라 채워진다. 감소 시 빠진 영역이 흰색으로 남았다가 목표값까지 줄어든다. HUD 수치와 Slider 값은 즉시 갱신되고, 흰색·컬러 연출은 별도 이미지로 재생한다. 레벨업 팝업이 시간을 멈춰도 UI 연출은 진행한다.
- Player Inspector의 `Resource Gauge Preview`에서 `Hp Speed`, `Mp Speed`, `Exp Speed`를 각각 조절한다. 1은 초당 게이지 전체 길이이며 기본값은 각각 1.5다. 컴포넌트를 끄면 기존 즉시 표시를 사용한다.
- Unity 6000.5.0f1의 캐시 응답 파일에 신규 소스를 포함해 Assembly-CSharp 컴파일 성공, 기존 경고 3개. Unity Play 및 자동 테스트는 실행하지 않았다(0개). 다음 검증은 실제 HUD의 위치, 흰색 구간, 레벨업 시 EXP 표시다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → Player의 속도를 0.5로 낮춘다. 피격과 복원 치유로 HP, 강공격과 패링으로 MP, 경험치 구슬로 EXP를 확인한다. 이상 시 Console 첫 오류, 컴포넌트 활성 상태와 Player의 각 Slider 및 Fill Rect 참조를 확인한다.

## 2026-11-11 패링 성공 이펙트 크기 조절

- `Test` `556ff93` 기준. Player Inspector의 `패링 이펙트 설정 > 패링 이펙트 크기`를 추가했다. 기존 크기 1.75가 기본값이며, 패링 성공 섬광 재생 시마다 값을 읽고 섬광 중심이 같은 위치에 오도록 세로 오프셋에도 적용한다. 일반 가드 크기는 기존 값을 사용한다.
- Unity 6000.5.0f1의 캐시 응답 파일로 C# 어셈블리 6개 컴파일 성공, 기존 경고 3개. Unity Play 및 자동 테스트는 실행하지 않았다(0개). 기존 피해 숫자 프리팹과 셰이더 두 파일 변경을 보존했다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → Player의 해당 값을 1.75와 2.5로 바꿔 각각 적 공격 직전에 E로 패링 성공. 두 번째 섬광이 같은 중심에서 더 크게 보여야 한다. 이상 시 Console 첫 오류, 패링 성공 로그 및 선택한 Player의 Inspector 값을 확인한다. 다음 검증은 Unity 화면에서 크기와 위치를 비교하는 것이다.

## 2026-11-11 main에 3개 브랜치 로컬 병합

- 시작: main `b6a51d8`, 작업 트리 깨끗함. origin fetch 후 main과 origin/main 일치, 첫 두 브랜치의 로컬/원격 끝점도 일치함을 확인했다.
- 순서: `origin/Effect,HP,MP,EXP` (`6fa3822`) → `origin/feature/pixelfx-parry-blaze-vfx` (`bad9b50`) → `origin/feat/player-stat-card` (`ffbe211`). 병합 커밋은 각각 `7fd1145`, `2267ad0`, `3b68f35`. 세 원격 끝점이 모두 main의 조상임을 확인했다. 원격 푸시와 브랜치 삭제는 수행하지 않았다.
- 충돌: 인수인계는 양쪽의 서로 다른 제목 기록을 모두 보존했다. pixelfx 엑셀은 main과 셀 값·수식이 같아 main 파일을 유지했고, 최종 엑셀은 스탯 카드 데이터·내보내기 코드와 일치하는 stat 브랜치 파일을 채택했다. `TacticalSkillEffect.cs.meta`는 먼저 통합한 pixelfx GUID를 유지했다(두 GUID의 씬·프리팹·asset 직렬화 참조 검색 0건).
- 카드 선택: 일반 레벨업은 스킬·스탯 혼합 및 개별 적용 액션을 유지하고, 원하는 스킬 카드 테스트 메뉴도 같은 `ApplySkillChoice` 획득 경로로 연결했다. null/전투 진행 가드를 유지했다. MainScene은 전략 버튼 연결과 기본 이동속도 5를 모두 포함한다. Effect 브랜치의 보스 등장 원형 피해·충전 완료 타격·2페이즈 Run 돌진 변경도 함께 들어왔다.
- 새 검증: `LevelUpMixedDraftValidation` 9/9, `PlayerLoadoutValidation` 6/6, `CombatSkillTableValidation` 23/23, `BossEntranceValidation` 6/6, `PlayerHitFeedbackValidation` 7/7, `DashCooldownValidation` 8/8, `ExperienceAttractionValidation` 10/10. 합계 69/69 통과. Attraction 하네스의 직렬화 필드 미할당 경고 2개가 있었다.
- C# 검증: Unity 6000.5.0f1 Roslyn으로 Combat.Runtime, Enemy.Runtime, Boss.Runtime, Encounter.Runtime, Assembly-CSharp, Assembly-CSharp-Editor 6개 컴파일 성공, 경고 3개(CS0252 1개, CS0618 2개). 기존 RunCompile.ps1의 캐시 응답 파일에는 신규 소스가 빠져 첫 시도에서 타입 누락이 났다. 임시 응답 생성 스크립트에 새 런타임/에디터 소스와 TacticalSkillEffect를 추가해 재실행했다. Library DLL 및 검증 도구 원본은 변경하지 않았다. 마지막 병합의 staged diff 공백 검사 통과(폰트 YAML 공백 3곳 정리). 시작점부터 전체 병합 diff를 검사하면 pixelfx에서 가져온 meta 및 생성 스크립트의 줄 끝 공백이 보고된다. GUID/에셋을 광범위하게 손대지 않고 보존했다.
- 검증 제한: PlayerExperienceValidation/Run.ps1은 시작 커밋에도 없던 PlayerExperienceValidation.csproj를 요구해 실행 불가(테스트 실행 0개). Unity Editor 임포트·셰이더 컴파일·Play·EditMode/PlayMode, 실제 번들·Android 빌드·기기는 미검증이다. 임시 컴파일 산출물은 .utmp에 있으며 위 기록이 영속 검증 요약이다.
- 직접 확인: Play 종료 → Unity 임포트/컴파일 완료 및 Console 확인 → `Tools > Play From Title` 해제 → `Assets/9.Scenes/MainScene.unity` 다시 열기 → Play. HP/MP/EXP의 현재/최댓값 표시와 Skill 버튼을 확인한다. CombatUI의 CombatPopupController 메뉴 `테스트/경험치 13 획득`으로 레벨업 후 스탯 카드 선택·수치 반영, 일시정지 상태창의 Lv.n/등급 테두리를 확인한다. `테스트/원하는 카드 고르기`에서 불 계열 스킬을 획득해 새 이펙트, E 패링 섬광을 확인한다. 보스 등장/2페이즈 충전 원이 다 차면 타격 1회, 2페이즈 원거리 돌진은 Run 모션으로 동작해야 한다.
- 이상 시: Console 첫 오류·셰이더 오류·Missing Script를 먼저 확인하고 MainScene 재열기, Player Data Speed 5, shieldButton 참조, PlayerStatTable.json 및 ParryAdditive 셰이더를 확인한다. 다음: 위 실제 화면 회귀 확인 후 필요하면 main을 원격에 push한다.

## 2026-11-10 일시정지 스킬 레벨과 등급 테두리

- `feat/player-stat-card` `654fc69` 기준. 일시정지 상태창 공격·전략 스킬 칸의 하단에 `Lv.n`을 표시하고, 테두리에 전투 스킬 표의 등급 색을 적용한다. 약·강공격은 보유 스택 1~3, 전략은 1이다. 등급이 비어 있는 전략 스킬은 기존 추첨과 같이 Common을 쓴다. 등급 정보를 찾을 수 없거나 비어 있거나 잠긴 슬롯은 기본 테두리다. 장착은 칸 상단과 기존 녹색 배경으로 표시한다.
- 검증: Unity 6000.5.0f1 Roslyn 런타임 컴파일 오류 0, 기존 경고 3개. `CombatSkillTableValidation` **23/23**, `PlayerLoadoutValidation` **6/6**. PlayMode 표시 회귀 소스를 추가했고 실행하지 않았다. 변경 파일의 `git diff --check` 통과. 시작부터 있던 `NanumGothic Combat SDF.asset` 변경은 보존했다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → 레벨업에서 공격 스킬 선택 → 일시정지의 `공격 스킬`에서 하단 `Lv.1`과 테두리 색 확인. 같은 공격 스킬 카드를 다시 고르면 `Lv.2`, 전략 칸은 `Lv.1`이다. 스킬을 클릭하면 상단에 장착 표시가 나와야 한다. 이상하면 Console 첫 오류, 보유 스택과 `CombatSkillTable.json`의 등급 및 `ColorHex`를 확인한다. 다음은 실제 화면에서 글자와 테두리 가독성 확인이다.

## 2026-11-10 이동속도 Inspector 표시와 최대 체력 카드 보정

- `PlayerData` Inspector의 `플레이 중 스탯 > 현재 이동속도`에 키보드·모바일 이동 및 상태창이 쓰는 `MoveSpeed`를 표시한다. 기본 `Speed`는 씬 설정값이다. 단일 Player를 선택한 Play 상태에서 현재값을 읽을 수 있다.
- 최대 체력 카드 선택 시 증가분만큼 현재 체력도 올리고, 변경된 현재·최대 체력을 한 번 알린다. 예를 들어 80/100에서 첫 카드를 고르면 130/150이 된다. 아래 이전 작업의 현재 체력 유지 동작을 대체한다.
- 검증: `LevelUpMixedDraftValidation` 수정 전 8/9, 수정 후 **9/9**. Unity 6000.5.0f1 Roslyn 런타임·Editor 컴파일 오류 0, 기존 경고 3개. Unity PlayMode 회귀 소스는 보강했고 실행은 하지 않았다. 다음은 실제 Inspector·HUD 표시 확인이다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → `CombatUI > CombatPopupController > 테스트/경험치 13 획득`으로 이동속도 카드 선택 → Player 선택 → Inspector의 `Player Data > 플레이 중 스탯 > 현재 이동속도` 및 일시정지 상태창에서 5.25 확인. 적에게 피해를 입은 상태에서 최대 체력 카드도 선택해 HUD와 상태창의 현재·최대 체력이 같은 양만큼 늘어나는지 본다. 이상하면 Console 첫 오류와 Play 중 선택한 Player가 맞는지 확인한다.

## 2026-11-10 PlayerDatatable 레벨업 스탯 카드 연결

- `feat/player-stat-card` `e807a92`의 사용자 수정 엑셀·기본 이동속도 5·기존 임시 피해량 제거와 미추적 meta를 보존했다. Unity `Tools > Parse Player Stat Table` 또는 `tools/LevelUpMixedDraftValidation/Run.ps1 -Export`에서 `Player_Stats_Card`의 값과 가중치를 키로 검증하고 `Assets/Resources/Data/PlayerStatTable.json`을 생성한다. 배포 JSON은 현재 엑셀에서 생성했다.
- 카드 후보 13종. 스킬과 스탯이 둘 다 있으면 각 카드 자리의 스탯 비율은 기존안 25%이며, 스킬 안에서는 기존 전략 25%를 유지한다. 표의 가중치로 후보를 뽑고 같은 스탯의 카드가 한 묶음에 반복되지 않는다. 선택 시 해당 스탯만 1단계 오르며 최대 레벨이나 제한치에 도달한 카드는 후보에서 빠진다. 스킬 슬롯이 가득 차도 스탯을 고를 수 있다. 병합에서 빠졌던 지원 강공격 카드 후보와 상태창 수동 장착을 복구했다.
- 최대 체력 카드는 최대치만 올린다. 이동속도는 씬 기본값에 카드 증가율을 곱하고, 피해량 배율은 스킬 기본값과 계수를 합한 뒤 적용한다. 방어력은 보호막 처리 전 피해를 감소시킨다. 체력·MP 회복, 패시브 쿨다운, 속성 피해, 스킬 투사체 수·크기, 비투사체 기술 범위, 경험치 및 DNA 흡입 반경을 기존 계산에 연결했다. 카드 레벨은 한 판의 PlayerData가 보관한다.
- 검증: Unity 6000.5.0f1 Roslyn 런타임·Editor 컴파일 성공, 오류 0, 기존 경고 3개. 스탯·혼합 **9/9**, 전투 표 **23/23**, 장착 **6/6**, 흡입 **10/10**, 회피 쿨다운 **8/8**. 격리 PlayMode는 라이선스 초기화 시간 초과 후 재연결 단계에서 멈춰 검증 프로세스만 종료했다. 결과 XML 없음, 실행된 Unity 테스트 0개. 실제 Unity 플레이·렌더링은 미검증이다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy `CombatUI`의 `CombatPopupController` 메뉴에서 `테스트/경험치 13 획득` → `스탯 강화` 카드의 현재→다음 값을 읽고 선택 → 일시정지의 스탯 값 확인. 이동속도 Lv.1은 5→5.25, 최대 체력 Lv.1은 100→150이며 현재 체력은 유지된다. 첫 묶음에 스탯 카드가 없으면 다음 레벨업에서 확인한다. 문제가 있으면 Console 첫 오류, `Resources/Data/PlayerStatTable.json` 임포트, Excel 저장 후 `Tools > Parse Player Stat Table` 결과를 확인한다. 다음은 에디터에서 카드 선택과 실제 전투 체감 확인이다.

## 2026-11-10 MainScene 기본 이동속도 5 반영

- 사용자 지정에 따라 `MainScene`의 Player Data `speed`를 7에서 5로 변경했다. 씬 diff는 이 값 한 줄이다. `git diff --check` 통과, Unity 플레이·테스트 실행 0개.
- 사용자가 다시 저장한 `Document/PlayerDatatable.xlsx`를 확인했다. 기본 이동속도는 5이고 카드 이동속도 값은 0~0.25, 방어력 감소율은 `DEF/(DEF+33.34)`, 경험치 배율은 2레벨 1.14 및 제한치 1.5다. 카드 키 13개가 기본 스탯에 각각 대응하고 가중치는 모두 1이다. 다음 작업은 엑셀 데이터 내보내기와 레벨업 추첨·스탯 적용 연결이다.
- 직접 확인: Unity에서 씬 변경을 반영한 뒤 `MainScene`의 Player 선택 → Inspector의 Player Data `Speed`가 5인지 확인한다. `Tools > Play From Title` 해제 후 Play하여 이동을 확인한다. 값이 7이면 현재 열린 씬을 다시 열어 Inspector를 확인하고, 임포트 문제가 있으면 Console의 첫 오류를 확인한다.

## 2026-11-10 PlayerDatatable 스탯 카드 데이터 점검

- `feat/player-stat-card`의 `e807a92`에서 사용자 수정 `Document/PlayerDatatable.xlsx`와 미추적 `TacticalSkillEffect.cs.meta`를 보존했다. 기존 임시 피해량 카드의 등급별 상수와 생성 경로를 제거했고, 혼합 추첨 구조는 입력값을 받도록 남겼다.
- 새 `Player_Stats`는 기본 스탯 15개, `Player_Stats_Card`는 강화 카드 13종의 0~5레벨 값·제한치·가중치를 담는다. 투사체 개수는 3레벨까지다. 두 시트의 `number`가 중간부터 달라 `Player_Stats` 키를 기준으로 매핑해야 한다. 현재 엑셀을 런타임 데이터로 변환·로드하거나 선택 시 플레이어에게 반영하는 경로는 없다.
- 다음 작업 전에 확인할 값은 `Player_Stats_Card`의 이동속도 기본 5와 이후 0.05~0.25가 기본 속도에 대한 비율인지, `MainScene` 속도 7과 표의 5 중 어느 것을 기준으로 하는지, 경험치 획득 2레벨 1.04와 제한치 0.5의 의미, `Player_Stats!E7` 방어력 수식의 분모다. 피해량 `ATK`는 표에서 배율이므로 현재 스킬의 ATK 계수 입력과 별도 처리 위치를 정한다. 확인한 값을 기준으로 내보내기·카드 추첨·보상 반영을 연결한다.
- 검증: 두 시트를 읽기 전용으로 점검했고 `LevelUpMixedDraftValidation` **5/5**. Unity 플레이는 실행하지 않았다. 직접 확인은 Excel에서 `Player_Stats_Card!D6:J6`, `D14:J14`, `Player_Stats!E7`을 열고 `MainScene`의 Player Data `Speed`와 대조한다. `Tools > Play From Title` 해제 후 `MainScene` 레벨업에서는 기존 스킬 카드가 표시된다. 이상하면 Console의 첫 오류와 레벨업 팝업의 스킬 카드 표시를 확인한다.

## 2026-11-10 화염 고리를 pixelfx 불 회오리로 교체

- 요청: 화염 고리(10014)를 히오스 번개 회오리 같은 불 속성 연출로 바꾼다. 같은 pixelfx 방식으로 만든다.
- 이펙트: pixelfx에 새로 쓴 `fire/flame-whirl`(`.utmp/pixelfx/src/fx/fire/flame-whirl.js`)을 구워 `Assets/Resources/LightSkills/Blaze/FlameWhirl_00`~`24`(184×176, 30fps, 약 0.83초, 피벗 92,112 = 바닥 고리 가운데)를 쓴다. 발밑에서 흰 섬광과 함께 바닥 고리가 번지고, 플레이어를 둘러싼 불 벽이 소용돌이치며 올라온다(나선 띠, 회전 방향으로 기운 불꽃 혀). 가운데에서 바깥 벽까지 번개처럼 갈라지는 불 팔 3개가 매 프레임 지직거리며 휘감고, 불똥이 돌며 튄다. 끝으로 갈수록 붉은 잔불로 식으며 마지막 프레임은 비어 있다. 돌·연기는 없다.
- 코드: `LightSkillCast.FlameWhirl`(ID 10014), `LightSkillVisuals.FlameWhirlPrefix` / `FlameWhirlReachPixels`(80, 굽기 옵션 reach와 같아야 함), `LightSkillFx.Play`·`ApplyScale`·`Animate`. 그림은 가운데에서 불 벽까지가 `Range`가 되도록 `Range / 2.5`배로만 키우고(Range 2.5면 1배), 반복하지 않고 한 번 재생한다. 수명은 프레임 수 × 1/30초다. 구운 그림이 없으면 기존 `lightflamering` 바닥 고리로 대신한다. 강공격 열파 충격(20008)의 고리는 그대로다.
- 피해: 바꾸지 않았다. 시전 즉시 기존 고리(안쪽 `Range - Width` ~ 바깥 `Range`) 안의 적에게 한 번 들어간다. 불 벽은 반경의 약 80~100% 구간이라 판정과 비슷하게 맞춰져 있다. 그림은 바닥을 세로 0.72배로 찌그러뜨린 타원이라 위아래 판정 거리는 그림보다 길다.
- 다시 굽기: `.utmp/pixelfx`에서 `node export-blaze.mjs`. 기존 GUID는 유지된다(새 프레임만 새 GUID). 확인용은 `node preview-whirl.mjs 3,7,12,18 3 2`가 `preview-whirl.png`를 만든다.
- 검증: pixelfx `tools/check.mjs` 통과(프레임당 약 9ms, 설명 길이 경고만), 대표 프레임 9장과 전체 25프레임을 눈으로 확인했다. Unity 임포트·컴파일·Play·테스트는 실행하지 않았다.
- 직접 확인: Unity 임포트가 끝나면 Console에 오류가 없는지 본다. `Resources/LightSkills/Blaze`의 `FlameWhirl_*` PNG 25장이 Sprite로 임포트되고 Filter Mode가 Point인지 본다. `Tools > Play From Title`을 끄고 MainScene Play. `테스트/원하는 카드 고르기`로 화염 고리를 고르거나 장착해 공격하면, 플레이어 주위에 불 벽이 소용돌이치며 서고 안쪽에서 번개 같은 불줄기가 3갈래로 휘돈 뒤 붉게 식으며 사라진다. 이전의 납작한 고리 그림이 보이면 구운 그림 로드 실패이니 Console 첫 오류와 `Blaze` 폴더의 `FlameWhirl_` PNG 유무, 스킬 ID 10014를 확인한다. 크기·위치가 어색하면 알려 주면 `reach`·`SY`를 조정해 다시 굽는다.

## 2026-11-10 절멸의 불을 pixelfx 불 균열로 교체

- 요청: 절멸의 불(10017)을 히오스 스랄 궁극기(Sundering)처럼 전방 직선을 가르는 균열로 만들되, 대지 연출(파편·흙먼지·바위·어두운 바닥)은 없애고 균열을 불로 채운다.
- 이펙트: pixelfx에 새로 쓴 `fire/sundering-fire`(`.utmp/pixelfx/src/fx/fire/sundering-fire.js`)를 구워 `Assets/Resources/LightSkills/Blaze/SunderFire_00`~`27`(288×112, 30fps, 0.9초, 피벗 16,56)을 쓴다. 흰 불씨 선이 0.2초에 끝까지 달려 나가고, 그 뒤를 불길이 따라가며 균열을 채워 가운데는 금빛·흰 심, 가장자리는 붉게 일렁인다. 양쪽 벽에서 불꽃 혀가 들쭉날쭉 솟고 불똥이 튀며, 뿌리부터 붉은 잔불로 식는다. 돌·먼지·연기는 없다.
- 코드: `LightSkillCast.SunderingFire`(ID 10017), `LightSkillVisuals.SunderFirePrefix` / `SunderFireReachPixels`(256, 굽기 옵션 reach와 같아야 함), `LightSkillFx.Play`와 `ApplyScale`. 균열 그림은 가로세로를 따로 늘리지 않고 `Range / 8`배로만 키운다(Range 8이면 1배). 그림 수명은 프레임 수 × 1/30초다. 구운 그림이 없으면 기존 `lightthrust` 직선으로 대신한다.
- 피해: 바꾸지 않았다. 기존처럼 시전 즉시 가로 Range × 세로 Width 상자 안의 적에게 한 번 들어간다. 그림은 0.2~0.3초에 걸쳐 끝까지 번지므로 먼 적은 불이 닿기 전에 피해를 받는다. 균열 진행에 맞춰 피해를 늦출지는 기획 확인이 필요해 건드리지 않았다.
- 다시 굽기: `.utmp/pixelfx`에서 `node export-blaze.mjs`. 기존 GUID는 유지된다. 확인용은 `node tools/render.mjs fire/sundering-fire --all --zoom 2`.
- 검증: pixelfx `tools/check.mjs` 통과(프레임당 약 5ms 경고만), 28프레임을 눈으로 확인했고 마지막 프레임이 비는 것을 확인했다. Unity 임포트·컴파일·Play·테스트는 실행하지 않았다.
- 직접 확인: Unity 임포트가 끝나면 Console에 오류가 없는지 본다. `Resources/LightSkills/Blaze`의 `SunderFire_*` PNG 28장이 Sprite로 임포트되고 Filter Mode가 Point인지 본다. `Tools > Play From Title`을 끄고 MainScene Play. `테스트/원하는 카드 고르기`로 절멸의 불을 고르거나 장착해 적 쪽으로 쏘면, 플레이어에서 조준 방향으로 흰 선이 번지고 그 뒤로 주황·금빛 불이 균열을 채우며 양옆으로 불꽃이 솟았다가 붉게 식는다. 돌·먼지가 보이면 안 된다. 이상하면 Console 첫 오류, 스킬 ID 10017, `Blaze` 폴더의 `SunderFire_` PNG 유무를 확인한다.

## 2026-11-10 테스트에서 원하는 레벨업 카드 고르기

- CombatUI의 `CombatPopupController` 컴포넌트 메뉴에 `테스트/원하는 카드 고르기`를 추가했다. Play 중 목록에서 스킬을 누르면 그 카드만 레벨업 창에 열리고, 카드를 고르면 기존 획득·강화 경로로 등록된다. 경험치는 소모하지 않는다.
- 목록은 약공격·강공격·전략 전체다. 이름 또는 ID로 거를 수 있다. 시전이 연결되지 않은 전략은 `(시전 미연결)`로 표시되며, 고르면 슬롯에는 들어가지만 효과는 나가지 않는다. 자동 레벨업이 열려 있는 동안에는 지정 카드로 바꾸지 않는다.
- 검증: Unity 컴파일·Play·테스트는 실행하지 않았다.
- 직접 확인: Unity 임포트 후 Console 오류 없음 → `Tools > Play From Title` 끄기 → MainScene Play → Hierarchy의 `CombatUI` 선택 → Inspector `CombatPopupController` 오른쪽 위 ⋮ → `테스트/원하는 카드 고르기` → 목록에서 스킬 클릭 → 레벨업 카드 한 장만 보이면 그 카드를 클릭. 일시정지 상태창의 보유 칸에 그 스킬이 있어야 한다. 이상하면 Console 첫 경고, 전투가 진행 중인지(승패·일시정지 아님), 공격 슬롯 6칸·전략 슬롯 5칸이 가득 찼는지 확인한다.

## 2026-11-10 작열 구체를 pixelfx로 교체 — 비행 plasma-shot, 폭발 시 불줄기 6~8가닥

- 요청: 작열 구체(10015)를 pixelfx `projectiles/plasma-shot`으로 바꾸고, 맞아서 터지면 불줄기가 6~8가닥으로 순식간에 퍼지며 피해는 1회. 처음 만든 `LineRenderer` 선은 빈약해서 폐기했다.
- 비행: Unity는 JS를 실행하지 않으므로 plasma-shot을 불 팔레트(`#2a0c0a`~`#ffffff` 8색)·size 9로 구워 `Assets/Resources/LightSkills/Blaze/PlasmaOrb_00`~`23`(144×60, 30fps 루프, 피벗 108,30)을 쓴다. 속성 색조 이동 없이 `Sprites/Default` 재질로 구운 색 그대로 보여 준다. 크기는 기존 탄환과 같은 배율(폭 1.1 → 1.8)이다.
- 폭발: pixelfx 소스를 새로 쓴 `fire/blaze-fork`(`tools/PixelFxBake/blaze-fork.js`)를 구워 `BlazeFork_00`~`21`(120×76, 30fps, 약 0.73초, 피벗 8,38)을 쓴다. 두꺼운 불꽃 혀 7개 부채가 0.06초에 뻗고, 흰 폭발·불덩이·불똥이 튀며 붉은 잔불로 식는다. 맞는 순간 6~8개(무작위)를 360도로 고르게 돌려 놓고 일부는 위아래로 뒤집는다.
- 피해: 줄기마다 뿌리~끝 캡슐(길이 2.2×두께 0.7)에 닿은 적에게 기존 피해를 준다. 한 적은 몇 줄기에 닿아도, 처음 맞은 탄환 피해와 합쳐서도 한 번만 맞는다. 줄기 길이는 표에 반경이 없어 기존 임시 반경 2.2, 두께 0.7도 임시값이다. 줄기 사이 빈 곳의 적은 맞지 않는다. 구운 그림이 없으면 예전 원형 폭발로 대신한다.
- 화염구(10004)는 그대로다. 사거리 끝에서 저절로 터지지는 않는다.
- 다시 굽기: `.utmp/pixelfx`(patch-gg/pixelfx 복제본)에 `blaze-fork.js`를 `src/fx/fire/`로, `export-blaze.mjs`를 루트로 복사한 뒤 `node export-blaze.mjs`. `preview-blaze.mjs`는 확인용 contact sheet를 만든다. 기존 GUID는 유지된다.
- 검증: pixelfx 렌더 프레임 24+22장을 눈으로 확인했다. Unity 임포트·컴파일·Play·테스트는 실행하지 않았다.
- 직접 확인: Unity 임포트가 끝나면 Console에 오류가 없는지 본다. `Resources/LightSkills/Blaze`의 PNG가 Sprite로 임포트되고 Filter Mode가 Point인지도 본다. `Tools > Play From Title`을 끄고 MainScene을 Play한다. 작열 구체를 장착해 적이 뭉친 곳에 쏘면 초록이 아닌 주황 불덩이가 꼬리를 끌며 날아가고, 맞는 순간 두꺼운 불길 6~8갈래가 사방으로 확 퍼졌다가 붉게 식는다. 줄기에 닿은 적만 한 번씩 피해를 입는다. 화염구는 예전 둥근 폭발이어야 한다. 이상하면 Console 첫 오류, `Blaze` 폴더 PNG 46장, 스킬 ID 10015를 확인한다.

## 2026-11-10 전략 스킬 버튼이 안 먹히던 문제

- 재현: 전략을 장착한 뒤 모바일 `Skill`을 눌러도 회복·보호막이 안 들어갔다.
- 원인: `Skill` 버튼이 Inspector에 연결되지 않았고(`shieldButton` 비움), 런타임 `onClick`만 붙이는 경로가 약했다. 시전에 약공격 `IsInputLocked` 검사까지 들어가 잠금 중에는 아예 거절됐다. 재생 치유는 첫 회복이 1초 뒤라 반응이 없어 보이기도 했다.
- 수정: `PlayerTacticalSkillButton`을 약공격과 같이 포인터 다운으로 시전. MainScene Player에 `Skill` 버튼을 직접 연결. `IsInputLocked` 거절 제거(기존 보호막과 동일). 재생 치유는 즉시 1회 회복 후 나머지를 간격으로 적용.
- 검증: Unity Play·테스트는 실행하지 않았다. 코드 경로와 씬 참조만 확인.
- 직접 확인: Unity 임포트 → `Tools > Play From Title` 끄기 → MainScene Play. 피격으로 체력을 깎은 뒤 일시정지에서 복원/재생 치유를 장착하고 `Skill`을 누른다. 체력 바가 바로 오르거나(복원) 즉시 회복 후 이어져야 한다. 미장착이면 물의 방패 막대가 떠야 한다. 이상하면 Console 첫 오류, Player의 Shield Button이 Skill인지, 장착 ID가 30001~30003·30007·30009인지 확인한다.

## 2026-11-10 패링 이펙트를 pixelfx parry로 교체

- 요청: 지금 패링 섬광을 pixelfx `impacts/parry`로 바꾼다. 보여 준 코드는 `createFrame` → `createFx(parry)` → `update` / `draw` / `composite`다.
- 구현: Unity는 그 JS를 실행하지 않으므로 같은 이펙트를 기본 팔레트·시드·height 30으로 구워 `Assets/Resources/PlayerDefenseVfx/ParryFlash_00`~`16`(200×112, 30fps, 피벗은 바닥 원점 100,96)를 한 번 재생한다. 떨어지는 스파크 팬은 빼고 섬광·고리·작은 별만 남겼다. 보이는 구간은 약 0.57초다. 충돌 섬광이 플레이어 스프라이트 중심에 오도록 원점보다 30픽셀 위를 맞췄고 크기는 1.75이다. 글로우는 `SBSAcademy/Sprite Additive`로 더하고 `ParryAdditive` Tint는 `#eb4799`이다. 가드 보호막 5프레임, 가드 색, 패링 판정·히트스톱은 그대로다. 히트스톱 중에는 이 프레임도 같이 멈춘다. `MagicBarrier` 원본과 보스 테스트용 `ParryFlash_03_Red`는 바꾸지 않았다.
- 검증: 구운 26장의 크기가 200×112이고, 0번 흰 별의 중심이 원점보다 30픽셀 위인 것을 픽셀로 확인했다. Unity 임포트·Play·테스트 러너는 실행하지 않았다.
- 직접 확인: Unity 임포트가 끝날 때까지 기다린 뒤 Console에 셰이더 오류가 없는지 본다. `Tools > Play From Title`을 끄고 `MainScene`을 Play한다. 적의 공격이 들어오는 순간에 `E`(게임패드는 북쪽 버튼)로 패링이 성공하면 캐릭터 가운데에 흰 십자 섬광이 나고, 금색 고리가 갈라진 다음 불꽃이 아래로 떨어진다. `E`를 계속 누르는 가드는 예전 보호막이 반복되어야 한다. 이상하면 Console 첫 오류, `ParryFlash_00`이 200×112인지, `ParryAdditive` 머티리얼의 셰이더가 `SBSAcademy/Sprite Additive`인지를 확인한다.

## 2026-11-10 2페이즈 돌진 Run·이동시간 절반

- 사용자 요청으로 2페이즈 돌진 시작 시 기존 Animator `Base Layer.BossRun`(8방향 BlendTree)을 재생한다. 1페이즈는 body-charge→기존 루프를 유지한다. 도착 시 기존 StopDashAnimation으로 Idle 복귀한다. Controller/클립/씬/프리팹 수정 없음.
- 돌진 시작 시 보간 기준 시간을 `Dash Duration × (2페이즈 0.5 / 1페이즈 1)`로 계산한다. Inspector 원본값을 반복해서 곱하지 않는다. 현재 프리팹1.5초면 2페이즈0.75초다. 여전히 강제 종료시간이 아니며 도착 거리·피해·충돌·추적 방식은 유지한다. 기존 사용자 변경 보존.
- 검증: 기존 BossRun 상태/8방향 BlendTree 및 자동 전환 없음 확인. RunCompile.ps1 6개 어셈블리 컴파일 성공, 기존 경고3개. diff 공백 검사 통과. 자동 테스트·실제 Play 실행0회.
- 직접 확인: Play 종료→컴파일 완료→Play From Title 해제→MainScene Play→1페이즈 원거리 돌진(body-charge) 확인→HP50% 이하 2페이즈 진입 원형 종료 후 원거리 유도. 돌진이 Run 모션으로 더 빠르게 접근하고 도착 뒤 Idle/다음 패턴으로 돌아가야 한다. Inspector Dash Duration1.5는 유지되어야 한다. 이상하면 Console 첫 오류·BossRun 상태 누락 경고·실제 CurrentPhase/Animator 연결/Dash Duration/Dash Arrival Distance를 확인한다. 다음은 사용자 실제 Run/속도 확인이다.

## 2026-11-10 패링 줌 비율 상한 100%

- 요청에 따라 Player.ParryCamera의 Parry Zoom Ratio Inspector Range와 실행 Clamp 상한을0.2→1로 늘렸다. 기존 씬 설정값·기본값·줌 시간은 유지하며 Inspector에서0~1로 조절한다. 비율1이면 목표 렌즈0을 피하는 기존 최소0.01이 적용되어 매우 가까이 확대된다.
- 검증: RunCompile.ps1 6개 어셈블리 컴파일 성공, 기존 경고3개. diff 공백 검사. 자동 테스트·실제 Play 실행0회. 기존 사용자 변경·씬·프리팹 보존.
- 직접 확인: 컴파일 완료→MainScene Player 선택→패링 성공 카메라 줌/Parry Zoom Ratio를 원하는 값(1=100%)으로 지정→Play From Title 해제→Play에서 패링 성공 시 확대·복귀 확인. 이상하면 Console 첫 오류·실제 Player 비율·Main Camera/Cinemachine 연결 확인. 영구 값은 Play 종료 후 저장한다. 다음은 사용자 화면 체감 확인이다.

## 2026-11-10 원형 패턴 스프라이트를 보스 뒤로 정렬

- 요청에 따라 BossAttackHitVfx의 고정 예고 원은 보스 sortingOrder-2, 확장 예고 원과 타격 확산은 보스-1로 설정했다. 같은 Sorting Layer에서 세 원형 스프라이트 모두 보스 뒤에 표시된다. 확산 렌더러를 공유하는 등장 빨간 확산도 뒤로 간다. 크기·시간·피해·기존 사용자 변경은 보존하고 씬·프리팹은 편집하지 않았다.
- 검증: RunCompile.ps1의 6개 어셈블리 컴파일 성공, 기존 경고3개. diff 공백 검사 통과. 자동 테스트·Unity Play 실행0회.
- 직접 확인: Play 종료→컴파일 완료→Play From Title 해제→MainScene Play→등장/2페이즈 원형 패턴. 보스 몸이 고정 원·확장 원·타격 확산보다 앞에 보여야 한다. 이상하면 Console 첫 오류와 실제 보스 및 VFX 자식 SpriteRenderer의 Sorting Layer/Order를 확인한다. 다음은 사용자 화면 확인이다.

## 2026-11-10 원형 예고 이중 원·충전 완료 타격

- 요청에 따라 기존 최대 범위 원 위에 같은 Sprite/Material의 `Boss Area Charge VFX` 렌더러를 추가했다. Phase Two Area Delay(현재 프리팹1.5초) 동안 반경0→해당 공격 반경으로 선형 확장한다. 겹친 부분은 색이 진해져 남은 예고 진행을 보여준다. HitFlashExcluded·부모배율 보정·기존 범위색을 재사용한다.
- 예고가 완전히 차면 BossSwipeBoth 모션을 시작하고 같은 시점에 원형 타격/피해를1회 적용한다. 기존 normalizedTime0.5 타격 보완은 제거했다. 뒤에 오는 클립 타격 이벤트는 기존 attackHitApplied 가드로 추가 피해를 주지 않는다. 기존 종료 이벤트/상태이탈 정리·추격복귀는 유지한다.
- 공통 원형 경로이므로 등장반경3.5/기존Damage30과 전투반경14에 각각 적용된다. 등장 공개·큰 빨간 확산·HP바 시작 역시 충전완료/모션시작 시점으로 당겨진다. 큰 확산 크기·수명, 돌진 설정은 유지한다. 중단·사망·비활성 시 기존 HideArea/Hide 경로가 두 예고 원을 함께 숨긴다. 씬·프리팹 편집 없이 기존 변경 보존.
- 검증: RunCompile.ps1 6개 어셈블리 컴파일 성공, 기존 경고3개. diff 공백 검사 통과. 자동 테스트 실행0개, 실제 Unity Play/표시·패링·정지/재개·기기는 미검증이다.
- 직접 확인: Play 종료→컴파일 완료→Play From Title 해제→MainScene Play→등장/2페이즈 원형 공격. 고정 원 안에 두 번째 원이 점차 커지고, 전체를 채우는 순간 모션·확산·피해가1회 발생해야 한다. 중간 일시정지는 원 확장도 멈추고 복귀 시 이어져야 한다. 공격 종료/보스사망 시 두 예고 원이 사라져야 한다. 이상하면 Console 첫 오류·Phase Two Area Delay/반경·Boss Area Charge VFX 렌더러·범위 Material·Target/Animator/EnemyFollow를 확인한다.
- 다음: 사용자 실제 화면에서 충전 완료와 피해 타이밍·이후 추격 확인. 현재 타격은 내려찍기 중간이 아니라 충전완료/모션시작이다.

## 2026-11-10 돌진 도착 거리 독립 설정

- 요청에 따라 BossController `특수 돌진 패턴`에 `Dash Arrival Distance`를 노출했다(기본4, 최소0.01). 돌진 이동 루프 종료와 한 물리 프레임 뒤 최종 도착/피해 여부 검사 두 곳에 동일하게 적용한다. 일반 Close Range는 근접 선택·일반 추격 정지·추격 돌진 시작 조건에 계속 사용한다. 도착 후 일반 추격 정지점 역시 Close Range다. 피해 원 중심·반경과 돌진 선택 조건은 유지했다.
- 게임 확정값을 새로 정하지 않고 기존4를 초기값으로 두었다. 새 거리를 몸체 충돌로 접근할 수 있는 거리보다 작게 두면 막혀 종료되며 도착 피해가 생기지 않을 수 있다. 씬·프리팹 편집 없이 기존 변경 보존.
- 검증: RunCompile.ps1 6개 어셈블리 컴파일 성공, 기존 경고3개. diff 공백 검사. 자동 테스트·실제 Play 실행0회.
- 직접 확인: 컴파일 완료 → Play From Title 해제 → MainScene의 BeastZombie 선택 → BossController/특수 돌진 패턴/Dash Arrival Distance 조절 → Play 후 원거리 돌진 유도. 해당 거리에서 돌진 종료/피해 판단이 바뀌고 일반 근접 Close Range는 유지되어야 한다. 이상하면 Console 첫 오류·실제 거리/Collider 간격·Inspector 값·Target 확인. 영구 저장값은 Play 종료 후 조절한다. 다음은 사용자 체감 확인이다.

## 2026-11-10 보스 돌진 구조 분석

- 요청에 따라 현재 돌진 선택·추적 보간·충돌·시작/루프 애니메이션·종료 피해·추격 재개를 분석했다. 상세는 `docs/AI/BossDashAnalysis.md`. 게임 코드·씬·프리팹 수정 없이 기존 변경 보존.
- 현재 프리팹: 근접4/원거리14.01/추격지연4초/보간시간1.5초/종료피해반경3. 돌진은 플레이어 실시간 추적형이며 Duration은 강제 종료시간이 아니다. moveSpeed와 독립적인 시작위치→현재타깃 Lerp로 이동한다. 도착 후 플레이어 현재 위치 중심 원형피해(Damage30,2페이즈 통상45)·0.2초 표시를 실행한다.
- 돌진 전용 후딜·실패쿨타임 없음. 벽 차단 뒤 원거리면 재선택 가능. 플레이어 중심 피해 유지/벽 재시도 보류는 이전 결정이므로 이번에 임의 수정하지 않았다. 분석만 수행했고 컴파일·테스트·Play 실행0회.
- 직접 확인: Play From Title 해제→MainScene 보스 등장→원거리14.01 밖/중간거리4초 추격에서 돌진 확인→옆 이동 추적·도착원/피해·패링·종료 후 후속 공격 확인. 오류 시 Console 첫 오류/돌진 시작 로그/실제 Target·몸체·충돌·Animator 상태 확인. 다음은 필요 시 실제 움직임·피해 체감 확인이다.

## 2026-11-10 등장 예고·피해 반경 3.5 연결

- 사용자가 등장 때만 예고를 기존 14의 1/4인 반경3.5로 줄이고 피해30을 주도록 확정했다. BossController에 `등장 원형 공격 > Entrance Area Radius`(기본3.5)를 추가했다. 등장 중에는 이 값을 저장해 예고와 실제 피해에 같이 사용하고, 기존 공개/타격 시점에 보스의 패턴 Damage(현재 프리팹30)로 원형 피해를 1회 적용한다. 피해량은 별도 고정 상수가 아니라 기존 Damage와 연동한다.
- 전투 원형 반경14, 큰 빨간 등장 확산 크기·지속시간, 준비·모션·몸체공개·HP바·추격재개 경로는 유지했다. 공격 중복 가드와 수신자 기준 중복 피해 방지를 재사용했다. 씬·프리팹을 편집하지 않았고 기존 사용자 변경을 보존했다. 아래 분석의 '등장 피해 없음/예고반경14'는 이번 승인 전 동작이다.
- 검증: RunCompile.ps1의 6개 런타임·에디터 어셈블리 컴파일 성공, 기존 경고3개. diff 공백 검사 통과. Unity 자동 테스트·실제 Play·피해/패링 입력 검증은 이번 실행0회다. 과거 보스 정지 원인을 이번 변경으로 해결했다고 주장하지 않는다.
- 직접 확인: Play 종료 → 컴파일 완료 → `Tools > Play From Title` 해제 → MainScene Play → 보스 등장(저장설정180초). BeastZombie의 BossController에서 Entrance Area Radius=3.5, Damage=30 확인. 작은 예고 안에 있으면 공개 타격 시 HP30 감소(가드·패링·보호막 등 기존 방어 규칙 적용), 반경3.5 밖이면 큰 빨간 확산이 보여도 해당 등장 피해가 없어야 한다. 별도 실행에서 안/밖을 확인하며 콜라이더가 경계에 걸치지 않게 한다. 공개 후 추격·공격, 이후 전투 원형 반경14도 확인한다. 이상하면 Console 첫 오류·실제 인스턴스 반경/Damage·Target·Animator 진행률·EnemyFollow 활성을 확인한다.
- 다음: 사용자 실제 등장 피해와 전투 연결 확인. 설계 분석 문서에는 변경 전 분석임을 표시했다.

## 2026-11-10 보스 연출 구조·설계 분석

- 사용자 요청으로 MainScene/BeastZombie의 등장·애니메이션·VFX·공개/피해 분기·추격·HP바 구조를 분석해 `docs/AI/BossPresentationAnalysis.md`에 기록했다. 게임 코드·씬·프리팹 수정 없음. 시작 시 보스 Header/기본 damage·프리팹 조정과 PlayerView·셰이더 변경을 보존했다.
- 핵심: 등장은 2페이즈 원형 공격을 재사용한다. 예고 원·빨간 확산은 별도 그림이다. 타격 시점에 몸체 공개/HP바 페이드가 시작되며 등장은 피해를 주지 않는다. 추격은 모션 종료 후 재개하고 빨간 확산 4초 완료를 기다리지 않는다.
- 현재 MainScene 등장180초·HP바페이드0.5초, 프리팹 예고1.5초/반경14·등장확산최소반경200/4초다. Minimum Size는 반경 하한이며 카메라 모서리 거리×4로 더 커질 수 있다. 8방향 양손 클립은 0.6667초·타격0.5833초/종료 이벤트가 있으나 코드 normalizedTime>=0.5 보완이 먼저 타격/공개할 수 있다.
- 검증: 8개 클립의 길이·비반복·각 이벤트1개를 정적 확인. 이번 컴파일·자동 테스트·Play 실행 0회. 과거 사용자 보스 정지 보고의 원인은 미확정이며 해결됐다고 간주하지 않는다. 다음은 필요 시 실행 중 Target·Animator 진행률·ActivePattern·EnemyFollow 상태를 계측해 정지 구간을 좁히는 것이다.
- 직접 확인: Tools > Play From Title 해제 → MainScene Play → 180초 보스 등장 → 예고/공개·폭발·HP바/모션 종료 후 추격 순서 확인. 이상하면 Console 첫 오류와 실제 BeastZombie Target·Animator 진행률·EnemyFollow 활성, VFX Sprite/Material을 확인한다.

## 2026-11-10 HP·MP·EXP 숫자 표시 재적용

- 사용자가 이전 변경을 되돌린 뒤 자원 표시만 재요청했다. PlayerView에 연결된 세 Slider 중앙의 런타임 TMP 숫자를 다시 추가했다. 표기는 `50 / 100`(현재값/최대값), 자원 이름 생략, 소수는 한 자리까지다. 기존 자원 변경 이벤트와 초기·재활성 갱신에 연결했다. 텍스트는 흰색 굵은 글씨·자동 크기 12~22·레이캐스트 비차단이다.
- 시작 상태: `Effect,HP,MP,EXP` / `34eacf7`, 기존 셰이더 2개 변경 보존. 이번 코드 수정은 PlayerView만이며 보스·패링·씬·프리팹·설정은 수정하지 않았다.
- 검증: RunCompile.ps1의 6개 어셈블리 컴파일 성공(오류 0, 기존 경고 3개). 자동 테스트 실행 0개. 실제 Unity Play·해상도별 가독성·기기는 미검증이다.
- 직접 확인: Play 종료 → 컴파일 완료 → `Tools > Play From Title` 해제 → MainScene Play → HP·MP·EXP 바 중앙의 현재/최대 숫자 확인. 피격·스킬 MP 소모/회복·DNA 흡수 시 바와 숫자가 함께 갱신되어야 한다. 이상하면 Console 첫 오류, Player의 각 Slider 참조, Play 중 각 바의 ResourceValueText와 LiberationSans SDF 폰트를 확인한다.
- 다음: 사용자 실제 HUD 확인. 기존 강공격·전략 후속 우선순위는 유지한다.

## 2026-11-10 강공격 카드 자동 장착 제거

- 레벨업 강공격 카드는 보유 등록이나 중복 강화만 처리한다. 기존 장착을 유지하며 강공격 슬롯이 비어 있어도 그대로 둔다. 상태창의 공격 스킬 슬롯에서 직접 장착한다. 아래 공통 시전 기록의 즉시 장착 설명은 이 변경 전 동작이다.
- 검증: `CombatSkillTableValidation`은 수정 전 21/22, 수정 후 **22/22**. `PlayerLoadoutValidation` **5/5**. Unity Play는 실행하지 않았다. 다음은 실제 씬에서 보유 및 수동 장착을 확인한다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → `CombatUI > CombatPopupController` 메뉴의 `테스트/경험치 13 획득` → 강공격 카드 선택 → 일시정지 상태창. 새 강공격은 보유 목록에만 추가되고 기존 장착 표시가 유지되어야 한다. 빈 장착 슬롯에서 시작하면 직접 장착 전까지 `C_Attack`이 차징을 시작하지 않아야 한다. 이상하면 Console 첫 오류와 상태창의 장착 표시를 확인한다.

## 2026-11-10 강공격 카드와 공통 시전 연결

- 기준은 `main`의 `13e2e0a`. 시작 시 태양 검 JSON·검증 도구·인수인계 변경이 있었으며 보존했다. 기존 범위 판정을 사용하는 첫 적용 범위로 강공격 13종을 약공격과 함께 추첨한다. 화염 돌진(20002)과 화염 십자(20012)는 전용 이동·십자 판정 연결 전까지 후보에서 제외했다. 공통 시전은 범위 피해를 적용하며 밀치기는 후속으로 남겼다. 밀치기 데이터가 있는 카드에는 이 제한을 표시한다.
- 강공격 카드 선택 시 보유·강화 후 `C_Attack`에 즉시 장착한다. 상태창에서 지원하는 보유 강공격을 교체·해제할 수 있고 약공격 장착은 독립적이다. 보유 슬롯이 가득 차면 강화 가능한 보유 스킬만 후보에 남고 최대 스택은 제외한다.
- `C_Attack` 또는 Q로 차징을 시작하면 배포 JSON의 해당 MP를 한 번 차감한다. 표의 `CastTime`이 최대 차징 시간이며 기존 씬의 중간 단계 시간 비율과 단계별 피해 증가량을 사용한다. 해제하면 공통 범위 타격에 차징·보유 스택 배율을 곱한다. 차징 중 이동·자동 공격을 멈추고 성공한 방어·회피 또는 슈퍼아머 없는 피격은 취소한다. 씬·프리팹은 수정하지 않았다.
- 검증: 설치 Unity 6000.5.0f1 Roslyn으로 `Assembly-CSharp` 컴파일 성공, 오류 0, 기존 경고 3개. `CombatSkillTableValidation` **22/22**, `PlayerLoadoutValidation` **5/5**, `LevelUpMixedDraftValidation` **5/5**. Unity PlayMode와 실제 에디터 입력·렌더링·기기는 미검증이다. 배포 JSON을 대상으로 후보·비용을 검증했다. 현재 엑셀에서 화염 망치의 `CostType`·`CastType`·`AreaType`을 읽으면 빈 값이므로 표를 다시 내보내기 전에 데이터 차이를 확인해야 한다.
- 직접 확인: `Tools > Play From Title` 해제 → `MainScene` Play → `CombatUI`의 `CombatPopupController` 메뉴에서 `테스트/경험치 13 획득`을 실행 → `액티브 C` 카드가 나오면 선택한다. 적 가까이에서 `C_Attack` 버튼이나 Q를 길게 눌렀다가 뗀다. 누를 때 MP가 한 번 줄고 차징 표시가 바뀌며, 뗄 때 공격 범위 안 적의 체력이 줄어야 한다. 이상하면 Console 첫 오류, 상태창 강공격의 장착 표시, 현재 MP, Player의 `Heavy Attack Button` 및 차징 `Configured`를 확인한다. 다음은 직접 플레이 확인과 전용 이동·십자·밀치기 연결이다.

## 2026-11-10 태양 검 패시브 쿨타임 동기화

- 사용자 지정에 따라 배포 JSON의 태양 검(10007) `PassiveCooldown`을 엑셀과 같은 2초로 수정했다. 전투 표 회귀 검증도 2초 및 보유 패시브 활성화를 기대하도록 갱신했다.
- `tools/CombatSkillTableValidation/Run.ps1`에서 JSON 수정 전 18/19, 수정 후 **19/19 통과**. Unity 플레이는 실행하지 않았다. 다음 스킬 UI 작업은 상세의 MP·쿨다운 표시다.
- 직접 확인은 Unity에서 `Assets > Refresh` 후 Console 첫 오류 확인, `Tools > Play From Title` 해제 후 `MainScene` Play 순서다. 기본 레벨업 추첨에서 태양 검이 나오지 않는 상태가 정상이다. 값은 배포 JSON의 ID 10007 행과 `Document/SkillDatatable.xlsx` 약공격 시트 AH9에서 확인한다.

## 2026-11-10 현재 main의 전투 스킬 연결 점검

- 기준은 `main`의 `13e2e0a`이며 시작 작업 트리는 깨끗했다. 전투 JSON에 약공격 21개·강공격 15개·전략 10개가 있다. 약공격은 레벨업 카드 획득 → 상태창의 보유 슬롯에서 장착·해제 → 약공격 버튼 시전으로 연결되어 있다. 보유 패시브는 장착과 별개로 발동하며, 같은 스킬을 다시 고르면 액티브·패시브 피해에 스택 배율이 적용된다.
- 강공격 버튼은 차징·방향 표시·해제 이벤트까지 연결되어 있다. 해제 이벤트를 받아 실제 강공격을 시전하는 코드는 아직 없다. 강공격을 보유하면 지원하는 도형에 한해 패시브로 발동하지만 기본 레벨업 후보는 약공격만 제공한다. 화염 십자(20012)의 `Cross` 도형은 미지원이다. 전략 버튼 `Skill`은 물의 방패(30009)에 연결되어 있으며 장착한 전략 스킬을 공통으로 실행하는 경로는 아직 없다.
- 남은 연결은 상태창 스킬 상세의 MP·쿨다운 표시, 강공격 해제 후 실제 공격 실행, 전략 스킬 공통 실행, 레벨업 스킬·스탯 혼합 지급이다. 상태창 슬롯을 조회 전용으로 설명한 11월 5일 기록과 달리 현재 약공격 슬롯은 클릭으로 장착·해제된다. 현재 전투 표는 `Resources` JSON을 사용하며 `LoadScene`의 Addressables `SkillData` 필수 설정은 꺼져 있다.
- 이번 검증은 `tools/CombatSkillTableValidation/Run.ps1` **17/19 통과**. 실패 2개는 태양 검(10007)의 `PassiveCooldown`이 엑셀 2초, 배포 JSON 0초인 데서 발생한다. 다음 데이터 작업 때 사용할 값을 정한 뒤 두 파일을 동기화한다. Unity 컴파일·PlayMode·Android는 이번에 실행하지 않았다.
- 직접 확인은 `Tools > Play From Title` 해제 → `MainScene` Play → `CombatUI`의 `CombatPopupController` 메뉴에서 `테스트/경험치 13 획득` → 약공격 카드 선택 순서다. 화면 안에 적이 있으면 미장착 상태에서도 MP 소모 없이 패시브가 발동한다. 일시정지 상태창에서 획득한 약공격 슬롯을 눌러 장착한 뒤 전투로 돌아와 약공격 버튼을 누르면 MP를 소모하고 시전한다. 이상하면 Console 첫 오류, 장착 표시, 적의 `Enemy` 태그와 사거리, 배포 JSON의 해당 스킬 행을 확인한다.

## 2026-11-10 야수 좀비 보스 스프라이트 잘림·참조 오류 수정

- 재현: `body-charge/east` 0·1·4, `body-charge/west` 4, `swipe/north-east` 3의 주 Sprite Rect 밖에 각각 17·9·102·149·5픽셀이 있었다. `body-charge-loop_NorthEast`의 8.png 키는 본체 대신 6×7 조각을 참조했고, 레거시 `BossIdle`은 삭제된 임시 Square 스프라이트를 참조했다.
- 수정: 5개 주 Rect를 대칭 확장해 원본 좌표상 중심과 기존 Sprite ID/GUID를 보존했다. 북동 돌진 8.png 키는 본체를, 레거시 대기는 남쪽 대기 0.png를 참조하도록 키와 바인딩을 맞췄다. 예전 스파크 제거가 적용되기 전 원본을 쓰던 `Animator/FrameSources`의 할퀴기 사본 38장은 대응하는 현재 PNG로 교체해 48장 모두 일치시켰다.
- 검증: PNG 560장과 클립 73개의 Sprite 키 554개를 파일 검사했다. 주 Rect 밖 알파, 누락 참조, 작은 조각을 쓰는 키 모두 0건. Rect 수정 전후를 눈으로 비교했고 `git diff --check` 통과. `BeastZombieArtTests` EditMode 12개를 추가했다. 격리 Unity 6000.5.0f1이 유효한 에디터 라이선스를 찾지 못해 종료(198)했으므로 Unity 테스트 실행 0개, 실제 임포트·재생 미확인이다.
- 직접 확인: Unity 임포트 완료 → `MainScene`에서 `BeastZombie` 선택 → `Window > Animation > Animation` → `body-charge-loop_NorthEast`의 약 0.33초에 보스 본체가 표시되는지, `body-charge-loop_East`와 `body-charge-loop_West` 첫 프레임에서 발이 온전히 나오는지 확인한다. `Boss_Swipe_NorthEast`와 `Boss_SwipeLeft_West`에서 할퀴기 중 예전 스파크가 다시 튀지 않는지도 확인한다. 이상하면 해당 PNG와 클립의 `Reimport`, `Sprite Editor`의 본체 Rect와 Console의 첫 임포트 오류를 확인한다.
- 남은 확인: 원본 PNG 캔버스 가장자리에 발·손 픽셀이 닿는 대기 11장과 양손 할퀴기 4장은 원본 자체의 잘림 여부를 별도로 판단해야 한다. 에디터에서 `Window > General > Test Runner > EditMode`의 `BeastZombieArtTests`를 실행하고 MainScene에서 실제 재생을 확인한다.

## 2026-11-10 전략 스킬(회복·보호막·무적) 연결

- 요청: 회복이 없어 힘드니 전략 스킬을 추가한다.
- 시전: 모바일 `Skill` 버튼이 장착한 전략 스킬을 쓴다. 미장착이면 기존처럼 물의 방패(30009)로 대체한다. 지원 EffectType은 `Heal`(복원 치유), `HealOverTime`(재생 치유), `Recover`(급속 회복/MP), `Shield`(물의 방패), `Invulnerable`(수호 기도). 버프·오라(방어/공격 태세, 바람의 가호, 축복, 불타는 갑주)는 아직 시전하지 않으며 레벨업 추첨에서도 뺀다. 스테이지당 횟수(표 설명의 5회)는 데이터 칸이 없어 쿨타임만 적용한다.
- 획득: 레벨업 카드에 약공격과 전략을 섞는다(임시 비율 약공격 0.75 / 전략 0.25). 전략은 등급 칸이 비어 있어도 Common 가중으로 추첨한다. 첫 전략 획득 시 Tactical 버튼에 자동 장착한다.
- 장착: 일시정지 상태창의 전략 칸을 클릭하면 Skill 버튼 장착/해제. 보유·장착 표시는 약공격과 같다.
- 코드: `TacticalSkillEffect`, `PlayerData` 체력 회복·지속 회복·무적, `Player.TryUseTacticalSkill`, `LevelUpSkillReward` 전략 등록, `CombatPopupController` 혼합 추첨, `PlayerStatusPanel` 전략 장착.
- 검증: `tools/PlayerLoadoutValidation/Run.ps1` **6/6**. `tools/CombatSkillTableValidation/Run.ps1` **18/20**(신규 전략 획득 1건 포함 통과). 실패 2건은 태양 검(10007) 패시브 쿨타임 엑셀·배포 JSON 불일치로 이전부터 있던 항목이며 이번 범위에서 고치지 않음. Unity 컴파일·Play·PlayMode는 실행하지 않았다.
- 직접 확인: Unity 임포트 후 Console 오류 없음 → `Tools > Play From Title` 끄기 → MainScene Play. 시작 직후 `Skill`은 물의 방패(보호막 막대). 경험치로 레벨업해 재생/복원 치유·급속 회복·수호 기도·물의 방패 카드가 나오면 선택 → 일시정지에서 전략 칸에 등록·[장착] 표시 → 재개 후 `Skill`로 해당 효과 확인(체력/MP 회복, 보호막, 1.5초 무적). 이상하면 Console 첫 오류, 장착 ID 30001~30003·30007·30009, 쿨타임 6초를 확인한다.
- 다음: 버프·오라 시전, 스테이지당 사용 횟수 칸, 스킬 자세히 보기의 MP·쿨다운.

## 2026-11-09 화염구 폭발과 경험치 구슬 흔들림

- 화염구(10004)와 작열 구체(10015)는 적에게 맞으면 기존 원형 폭발 그림으로 터진다. 맞은 대상과 주변은 그 스킬의 기존 피해를 한 번씩 받는다. 표에 폭발 반경이 없어 가로 폭의 두 배를 임시 반경으로 쓴다. 화염구 1.8, 작열 구체 2.2. 탄환·화살·산탄은 그대로 한 점 피격이다. 사거리 끝에서 저절로 터지지는 않는다.
- 경험치 구슬은 추적 위치와 별도로 좌우 0.07, 크기 약 7%로 흔들린다. 흡수 계산은 흔들림 전 위치를 쓴다.
- 검증: `tools/ExperienceAttractionValidation/Run.ps1` **10/10**. Unity Play·PlayMode는 실행하지 않았다.
- 직접 확인: Unity 임포트 후 Console 오류 없음 → `Tools > Play From Title` 끄기 → MainScene Play. 화염구·작열 구체를 장착해 적이 뭉친 곳에 맞추면 폭발이 보이고 맞은 적과 바로 옆 적이 같이 피해를 입는다. 불꽃 탄환은 폭발 없이 한 명만 맞는다. 바닥에 떨어진 DNA는 가만히 있어도 좌우로 흔들리고 살짝 커졌다 작아진다. 이상하면 Console 첫 오류, 스킬 ID 10004·10015, DNA 프리팹의 스케일 1.5를 확인한다.
- 노션: https://app.notion.com/p/413283dd2479817b9552cf96224dec6b 개발, 플레이어·성장·밸런싱, 중간, 2026-11-09, 할당 비움, 커밋 c612021.

## 2026-11-09 전투 피드백 — 팝업·등장·DNA·연사·산탄·보호막·보스

- 팝업: 전투 팝업의 회색 바깥을 클릭·터치하면 뒤로가기와 같이 닫힌다. ESC도 최상단 팝업의 뒤로가기다. 설정 화면이 열려 있으면 ESC는 상태창으로 한 단계만 돌아간다. 자동 레벨업은 기존처럼 선택 전에는 닫히지 않는다.
- 보스 등장: 1안. 큰 등장 폭발과 모습 공개는 유지하고, 등장 순간의 원형 피해는 넣지 않는다.
- DNA: 한 번 흡수 범위에 들어오면 플레이어가 벗어나도 따라온다. 프리팹 속도 1→10, 가속도 3→18. 플레이어 이동 속도는 7이다.
- 화염 연사(10013): 호 모양 베기 대신 정면으로 4발을 짧게 연사한다.
- 불씨 산탄(10010): 4발을 한 번에 흩뿌리고, 이동 잠금은 0.15초만 남긴다.
- 보호막: 모바일 `Skill` 버튼이 표의 물의 방패(최대 체력×0.3, 8초, 쿨타임 6초)를 건다. 유지 중 캐릭터 위에 남은 보호막 체력 막대가 보이고, 피해는 보호막부터 깎인다. 일시정지 스탯의 방어막 체력도 같은 값이다.
- 보스 추격: 근거리와 원거리 돌진 사이에서 공격 없이 2.5초(Inspector `Chase Dash Delay`) 추격하면 돌진한다.
- 2페이즈 양손 공격: 피해 시점을 클립 후반(회복 자세)에서 내려찍는 중간(정규화 시간 0.5)으로 옮겼다. 보이는 내리찍기와 패링 판정이 맞는다.
- 사망: 패배 팝업이 열리면 떠 있던 피해 숫자를 지우고 새로 띄우지 않는다.
- 검증: `tools/ExperienceAttractionValidation/Run.ps1` **10/10**. Unity 컴파일·Play·PlayMode는 실행하지 않았다.
- 직접 확인: 아래 사용자 안내를 따른다.
- 노션: `팀프로젝트 - 1팀 / 작업`에 동일 제목으로 완료 기록. https://app.notion.com/p/413283dd247981fb9fcffdf82af2f907 개발, UI·보스·플레이어, 중간, 시작일·완료일 2026-11-09. 할당 대상은 비움. 커밋 `d924514`.

## 2026-11-09 브랜치 병합

- `MapObject`에 `main`(`14cd586`, 11/09_1)과 `passive-inspection`(`9f16782`)을 병합했다. 원격에는 푸시하지 않았다.
- 씬 파일은 main의 이름 `MainScene`, `GiungScene`을 유지했다. `MainScene`에는 MapObject의 보스 HP 페이드(`bossHealthFadeDuration` 0.5)와 `SprintCooldownUI`를 합쳤다. `GiungScene`은 main 내용을 유지했다. 자동 병합이 MapObject의 `MainTestScene` 변경을 `GiungScene`에 붙이려 해서 그 결합은 버리고, `MainTestScene`과 `MainScene`만 다시 맞췄다.
- `NanumGothic Combat SDF`는 아틀라스 좌표가 서로 달라 main 쪽 파일을 유지했다.
- `BeastZombie`는 이름과 `Enemy.Runtime`을 유지하고, MapObject에서 나중에 저장한 체력 1000, 공격력 30, 원형 반경 14, 등장 폭발 최소 크기 200, 등장 폭발 시간 4를 남겼다. main의 체력 500·공격력 15는 넣지 않았다.
- `ZombieHound` 접촉 피해는 5, 스크립트 이름은 `Enemy.Runtime`이다.
- 이번 병합의 Unity 컴파일·테스트는 실행하지 않았다. 씬 이름이 `MainScene`으로 바뀌었으므로, 열려 있던 `MainTestScene`은 저장하지 말고 `MainScene`을 다시 연다.

## 2026-11-09 레벨업 스탯 혼합 — 구조만 추가(미연결)

- 요청: 레벨업 3장에 스킬+스탯을 섞고(C), 스탯은 Uncommon~Mythic 차등. OOP·함수형으로 **나중에 꽂을 구조만** 추가. 팝업·전투·증강 실지급은 연결하지 않음.
- 추가: `Assets/0.Scripts/Game/UI/LevelUp/` — `ILevelUpReward`, `LevelUpSkillChoice`, `LevelUpStatChoice`/`LevelUpStatKind`, `LevelUpStatBonusTable`(temporary 피해 가산), `LevelUpMixedDraft.DrawChoices`(순수, 기존 `LevelUpSkillDraft` 재사용), `ILevelUpRewardApplier`/`NullLevelUpRewardApplier`.
- 임시 가산(확정 아님): Uncommon 0.05 / Rare 0.08 / Epic 0.12 / Legendary 0.18 / Mythic 0.25. Common·Fusion 없음. 기본 혼합 비율 상수 스킬 0.75·스탯 0.25.
- 건드리지 않음: `CombatPopupController.PrepareLevelUpChoices`, `LevelUpSkillReward`, `Player` 피해식, 씬·프리팹. 기존 레벨업은 스킬만 그대로.
- 검증: `tools/LevelUpMixedDraftValidation/Run.ps1` **5/5**. Unity Play·PlayMode 회귀 미실행.
- 직접 확인: Unity 임포트 후 Console 컴파일 오류 없음 → MainScene 레벨업은 **이전과 같이 스킬 카드만**. 스탯 카드·증강·피해 증가는 아직 없어야 정상. 이상하면 Console 첫 오류와 `LevelUp` 폴더 스크립트 Missing Script를 확인.
- 다음 연결 시: `PrepareLevelUpChoices` → `LevelUpMixedDraft.DrawChoices`, 선택 시 실 `ILevelUpRewardApplier`, 피해에 배율 한 지점.
- 노션: `팀프로젝트 - 1팀 / 작업`에 동일 제목으로 완료 기록. https://app.notion.com/p/413283dd2479813ba2fad3aae626733b 개발, 성장·플레이어, 중간, 시작일·완료일 2026-11-09. 할당 대상은 비움. 커밋 `33da77b`.

## 2026-11-09 레벨업 동일 스킬 중복 강화(1.2·1.5배)

- 요청: 레벨업 보상에서 같은 스킬을 다시 고르면 피해가 강해지게 한다.
- 규칙: 1스택=×1, 2스택=×1.2, 3스택=×1.5. 최대 3스택. 슬롯을 추가하지 않고 기존 보유 칸의 스택만 올린다. 최대 스택인 스킬만 추첨에서 제외한다. 빈 슬롯이 있으면 신규+강화, 없으면 강화만, 강화 여지도 없으면 슬롯 가득 참 안내.
- 적용: 장착 약공격 버튼 시전(`CastLightSkill`)과 보유 패시브 자동발사(`TickOwnedPassives`) 피해에 스택 배율을 곱한다. 패시브의 `PassiveScale`(기본 0.2)은 그대로 두고 그 결과에 스택 배율을 추가한다.
- 코드: `PlayerLoadout`에 `attackSkillStacks`, `TryAddOrUpgradeAttackSkill`, `GetAttackSkillStack`, `GetAttackSkillDamageMultiplier`, `IsAttackSkillAtMaxStack`, `DamageMultiplierForStack`. `LevelUpSkillReward.TryAcquire`는 업그레이드 경로를 쓴다. `CombatPopupController.PrepareLevelUpChoices`는 최대 스택만 제외하고, 강화 카드 설명에 `강화 1→2 (피해 ×1.2)` 문구를 붙인다.
- 검증: `tools/PlayerLoadoutValidation/Run.ps1` **5/5**. `tools/CombatSkillTableValidation/Run.ps1`에서 이번 스택 관련 5건(획득·중복 강화·슬롯 가득 시 강화·제외·최대 스택 제외)은 통과. 같은 실행의 다른 2건(`PassiveCooldown` 엑셀·배포 JSON 불일치)은 이전 패시브 쿨타임 작업 잔여로 보이며 이번 범위에서 고치지 않음. Unity 에디터 Play·전체 PlayMode 회귀는 실행하지 않음.
- 직접 확인: MainScene Play → 경험치로 레벨업 → 같은 약공격을 두 번·세 번 고른다. 두 번째 카드에 강화 문구가 보이고, 슬롯 수는 늘 않으며, 버튼 시전과 보유 패시브 피해가 커져야 한다. 세 번 강화한 뒤에는 그 스킬이 카드에 나오지 않는다. 이상하면 Console 첫 오류와 일시정지 상태창의 보유 칸 수를 확인한다.
- 노션: 팀 작업 DB에 동일 제목으로 기록함.
- 다음: 스킬 자세히 보기의 MP·쿨다운, 로딩·로비 배경 원본 아트, 탭·아이콘 화면 연결.

## 2026-11-09 타이틀·로딩·로비 씬 UI 연결

- 기준: `Document/씬 별 UI.pptx` 2~7번 슬라이드(타이틀·로딩·로비). 와이어프레임(2·4·6번)의 구성을 따르고, 시안 이미지(3·5·7번)는 모양 참고로만 썼다. 로딩·로비 시안은 글자·버튼 프레임이 그림에 구워져 있어 배경으로 쓸 수 없다.
- 흐름: `TitleScene`(터치) → `LoadScene` → `LobbyScene`(게임 시작) → `LoadScene` → `MainScene`. `SceneManagerEx.LoadSceneThroughLoading(목적지)`가 목적지를 예약하고 로딩 씬이 준비 후 한 번만 꺼내 쓴다. 예약이 없으면 `MainScene`으로 가므로 `GameManager`의 재시작(`LoadScene` 경유)은 그대로다. `Define.EScene`에 `LobbyScene`을 맨 끝에 추가했고 기존 값·빌드 목록 순서는 보존했다(로비는 목록 맨 끝, GUID `a7ae3e61…`).
- 타이틀: `Assets/2.Resources/UI/씬 UI/Title_Background.png`(시안 이미지를 1920×1080으로 변환, 로고·GAME START·저작권이 그림에 포함)을 전체 배경으로 깔았다. 임시 "Title Scene" 문구와 "Touch to start" 문구는 제거했다. `StartTouchArea` 버튼은 그대로다.
- 로딩: 팁 문구(기획서 예시 그대로)와 우하단 회전 고리+좀비 소녀(`UI_LoadScene`). 배경은 **임시 그라데이션**이다. 기존 "Loading . . ." 문구는 시안에 없어 제거했다.
- 로비(`UI_LobbyScene`): 좌상단 프로필(초상·이름·골드), 우상단 설정·우편·알림, 중앙 캐릭터(`Pretty_Magical_Girl/Idle/rotations/south`), 게임 시작, 하단 탭(상점·장비·메인·업그레이드·도감, 메인 강조). 배경은 **임시 그라데이션**이다. 이름은 "플레이어 이름", 골드는 0 고정이며 `SetProfile(이름, 골드)`로 나중에 연결한다. **동작하는 것은 게임 시작뿐**이다. 탭·아이콘은 대상 화면이 정해지지 않아 눌러도 아무 일도 없다.
- 미정으로 둠: 탭·아이콘의 화면(상점·장비·업그레이드·도감·설정·우편·알림), 프로필·골드 데이터, 로딩 팁 목록, 로딩·로비의 실제 배경 아트(글자·UI가 없는 깨끗한 원본이 필요하다).
- 씬은 Unity에서 한 번 생성했다. 이후에는 직접 편집하면 된다. 생성 도구는 저장소에 넣지 않았다.
- 변경 보존: 작업 전 사용자 변경 4건(`AllIn1SpriteShaderLit*.shader` 2개, `NanumGothic Combat SDF.asset`, `EditorBuildSettings.asset`의 줄바꿈만 다름)은 건드리지 않았다. 빌드 설정에는 로비 한 줄만 추가했다. TitleScene·LoadScene은 Unity가 다시 저장해 직렬화 순서·ID가 일부 바뀌었다.
- 검증: 별도 검증 복사본(`.utmp/sv`, Git 제외)에서 Unity 6000.5.0f1 PlayMode 신규 `SceneFlowTests` **4/4 통과**(타이틀→로비, 로비 UI 구성, 로비→메인, 목적지 없는 로딩→메인). 씬을 이미지로 렌더링해 세 화면을 눈으로 확인했다. 기존 전체 PlayMode 회귀는 실행하지 않았다. 실기기·Android·해상도별 확인 없음.
- 직접 확인: Unity에서 임포트 완료 → `Tools > Play From Title` 켜기 → Play → 타이틀 화면 아무 곳이나 클릭 → 로딩 화면 → 로비(프로필·캐릭터·탭이 보임) → 게임 시작 → 로딩 → `MainScene`. 정상이면 로비의 탭·아이콘은 눌러도 반응이 없다. 이상하면 Console 첫 오류, `File > Build Profiles`의 Scene List에 `LobbyScene`이 있는지, 로비 Canvas에서 `UI_LobbyScene`의 Missing Script 여부, 한글이 네모로 나오면 TMP 폰트(`NanumGothic Combat SDF`)를 확인한다. 에디터 `Window > General > Test Runner > PlayMode`의 `SceneFlowTests`(테스트 중에는 Play From Title을 끈다)로도 확인된다.
- 다음: 로딩·로비 배경 원본 아트 교체, 탭·아이콘 화면 정의 후 연결, 로비에서 플레이어 이름·골드 데이터 연결, 기존 "스킬 자세히 보기의 MP·쿨다운" 작업.

## 2026-11-06 보스 등장에 맞춰 HP바 페이드인

- 요청: 보스 HP바도 천천히 나타나게 한다. BossEncounterController에 Boss Health Fade Duration(기본 1초, 0은 즉시 표시)을 추가했다. 기존 Boss Health Slider 오브젝트에 런타임 CanvasGroup을 확보하고 알파를 0→1로 올린다. 원형 등장 연출 동안은 투명하게 유지하고 BossController.IsEntering이 끝나는 공개 타격 시점부터 페이드한다. 별도 등장 패턴이 없는 다른 보스는 활성화 직후 페이드한다. 체력 수치/Slider value는 건드리지 않아 기존 EnemyHealth 표시와 충돌하지 않는다.
- 보스 사망/Encounter 비활성 시 진행 중 페이드 코루틴을 정리하고 HP바를 숨긴다. 재활성 시 보스전이 진행 중이면 다시 표시 경로를 시작한다. Time.deltaTime을 써 일시정지 중 페이드도 멈춘다. 기존 CanvasGroup이 있으면 알파만 사용하며 상호작용/레이캐스트 설정은 변경하지 않는다. 씬·프리팹은 저장하지 않았다. 이전 미커밋 작업 및 사용자의 DNA(EXP)/ZombieHound 변경을 보존했다.
- 검증: 설치 Unity 6000.5.0f1 Roslyn으로 관련 런타임/Editor 6개 컴파일 모두 종료 코드 0, 기존 Player.ParryCamera.cs:56 CS0252 경고 1개. git diff --check 통과. 이번 페이드 변경 Unity 테스트 0개, 실제 렌더링·시점·일시정지는 미검증이다.
- 직접 확인: Unity 컴파일 완료 → MainTestScene의 Boss Encounter > Boss Health Fade Duration 지정 → Tools > Play From Title 해제 → Play → 보스 등장. 원형 예고 동안 HP바는 보이지 않고 보스 공개와 함께 약 1초에 걸쳐 선명해져야 한다. 보스 피격 시 기존 체력 값이 반영되고 처치 시 바로 숨겨져야 한다. 오류 시 Console 첫 오류, Boss Health Slider 참조, 해당 오브젝트의 상위 활성 상태/CanvasGroup 알파, Boss Health Fade Duration 및 씬 Overrides를 확인한다.

## 2026-11-06 등장 폭발 지속 시간 별도 설정

- BossAttackHitVfx에 `Entrance Area Burst Duration`(entranceAreaBurstDuration)을 추가했다. 양수면 등장 폭발만 해당 초 동안 확산·페이드하며, 0이면 기존 Area Burst Duration을 사용해 기존 설정을 보존한다. 일반 원형 공격은 기존 Area Burst Duration을 계속 사용한다. 등장 전 예고 시간/보스 공개 타격 시점/공격 범위는 바꾸지 않았다.
- BeginBurst에서 선택한 시간을 activeBurstDuration으로 보관해 남은 시간뿐 아니라 확산·알파 진행률에도 동일하게 적용한다. 표시 중 Inspector 값을 바꿔도 현재 VFX의 진행률은 바뀌지 않고 다음 실행부터 적용한다. 씬·프리팹은 수정하지 않았다.
- 검증: Unity 6000.5.0f1 설치 Roslyn으로 관련 런타임/Editor 6개 어셈블리 컴파일 모두 종료 코드 0, 기존 Player.ParryCamera.cs:56 CS0252 경고 1개. git diff --check 통과. 이번 설정 변경 Unity 테스트 0개, 실제 표시 시간/화면은 미검증이다.
- 직접 확인: Play 종료 → Unity 컴파일 완료 → 보스 오브젝트 또는 BossMvp 프리팹의 Boss Attack Hit Vfx → 등장 연출 전용 VFX > Entrance Area Burst Duration에 원하는 초 지정 → MainTestScene Play → 보스 등장 폭발이 지정한 시간 동안 확산·사라지는지 확인. 예를 들어 2는 2초, 0은 기존 Area Burst Duration 사용이다. 이후 일반 원형 패턴은 기존 지속 시간이어야 한다. 이상 시 Console 첫 오류, 씬 인스턴스 Overrides와 실제 보스의 두 Duration 값, Time.timeScale 및 폭발 Sprite 참조를 확인한다. 기존 사용자 변경은 보존했다.

## 2026-11-06 기존 원형 패턴으로 보스 등장·등장 폭발만 크게 표시

- 사용자 확정: 별도 등장 리소스/배너/카메라 연출을 만들지 않고 기존 원형 패턴을 그대로 쓴다. 보스 모습을 숨기고 원형 타격 VFX가 터질 때 공개한다. 이 등장 연출의 폭발 VFX만 맵 어디에 있든 보이도록 크게 한다. 초기 아이디어의 별도 3초 대기/피해 없는 새 패턴은 추가하지 않았다.
- 연결: BossEncounterController가 기존 보스를 켜기 직전 BossController.QueueEntrance를 호출한다. 현재 MainTestScene의 BossController 야수 보스에 적용한다. HordeLordBoss/ZombieSlimeBoss처럼 해당 원형 패턴이 없는 다른 보스는 기존 등장 경로를 유지한다. 씬·프리팹·애니메이션·meta는 이번 요청으로 수정하지 않았다.
- BossController: 등장에서 추적을 끄고 보스 SpriteRenderer.forceRenderingOff와 Collider2D.enabled의 원래 상태를 보관해 숨긴다. HitFlashExcluded가 붙은 기존 VFX는 숨기지 않는다. EnemyHealth.EnsureInitialized를 공개해 원래 피격/몸체 캐시를 먼저 준비한 뒤 콜라이더를 임시 비활성화한다. 실제 기존 PerformPhaseTwoAreaAttack(예고→양손 공격 애니메이션→타격 이벤트)을 재사용한다. AnimationEvent_ApplyAreaDamage에서 보스 모습/콜라이더를 복원하고 등장용 큰 VFX를 실행한다. 원형 피해는 원래 activeAreaRadius로 처리한다. 애니메이션 종료 후 일반 패턴 루프로 이어진다. 중단/비활성/타격 이벤트 누락 시 finally와 OnDisable에서 숨김 상태를 복원한다.
- VFX: BossAttackHitVfx.ShowEntranceBurst만 별도로 큰 표시 크기를 계산한다. Inspector의 Entrance Burst Minimum Size 기본 100(시각 연출용)을 하한으로 하며, Main Camera 뷰포트 네 모서리까지의 최대 거리×4까지 확장한다. 기존 폭발 스프라이트/색/확산 시간은 그대로 사용한다. 일반 전투 ShowAreaBurst, 예고 원 반경, 피해 반경은 확대하지 않는다. 커진 VFX는 원래 패턴 반경 밖까지 보이지만 그 밖에 피해를 추가하지 않는다. 카메라가 없으면 최소 표시 크기를 사용한다.
- 검증: tools/BossEntranceValidation에서 실제 BossAttackHitVfxShape의 최소 크기/원거리 카메라/보스 위치 오프셋/가장 먼 모서리 유지/기존 공격 직경/부모 배율 보정 6/6 통과. Unity API 계산 경계는 대역이므로 화면 검증이 아니다. 기존 양손 클립의 타격/종료 이벤트와 BossMvp의 폭발 Sprite 참조를 정적 확인했다. 설치 Unity 6000.5.0f1 Roslyn으로 Combat.Runtime→EnemyMvp.Runtime→Boss.Runtime→Encounter.Runtime→Assembly-CSharp→Editor 6개 컴파일 모두 종료 코드 0. 기존 Player.ParryCamera.cs:56 CS0252 경고 1개. 결과는 .utmp/BossEntrance/Compile 생성물. git diff --check 통과. Unity 테스트 0개. 실제 씬/애니메이션 진행/중단/렌더링/기기는 미검증이다.
- 보존: 시작 시 직전 Sprint 코드/테스트/.gitignore/Handoff 미커밋 변경 및 사용자의 DNA(EXP).prefab·ZombieHound.prefab 변경을 보존했다. 사용자 변경과 별개로 씬이나 프리팹을 재저장하지 않았다.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 기존 보스 등장 시각까지 진행. 보스는 보이지 않고 원형 예고만 나타난 뒤 타격 폭발과 함께 모습을 드러내야 한다. 이후 추적/공격으로 이어져야 한다. 멀리 떨어진 위치에서도 큰 폭발이 보이는지 확인한다. 이후 HP 절반 이하의 기존 원형 패턴 폭발은 원래 크기여야 한다. 큰 등장 VFX의 바깥 시각 영역만으로 추가 피해를 받으면 안 된다(원래 반경 안에서는 기존 피해가 있다). 등장 중 일시정지는 기존처럼 Time.deltaTime에 따라 멈춘다.
- 오류 확인: Console 첫 오류, Boss Encounter의 Boss/Target 참조, Boss Animator의 Base Layer.BossSwipeBoth 및 AnimationEvent_ApplyAreaDamage, BossAttackHitVfx의 Range Material/Area Burst Sprite/MainCamera 태그를 확인한다. 과하게 크면 BossAttackHitVfx의 Entrance Burst Minimum Size를 조절할 수 있지만 카메라 거리 기반 하한도 적용된다. 실제 플레이 검증과 기존 스킬 자세히 보기 MP·쿨다운 후속은 남아 있다.

## 2026-11-06 Sprint 쿨타임 남은 초 표시

- 후속 요청: Cooldown 이미지와 같은 표시 수명으로 숫자도 표시한다. SprintCooldownUI에 TMP_Text cooldownText를 추가했다. Inspector에서 기존 TMP 텍스트를 연결할 수 있고, 미지정이면 Awake에서 Cooldown Image 아래 중앙 정렬의 Cooldown Seconds(TextMeshProUGUI, 36 크기, 흰색 Bold)를 생성한다. 별도 폰트 에셋은 만들지 않는다. 생성 텍스트는 컴포넌트 파괴 시 함께 제거한다.
- 동작: 실제 DashCooldownRemaining을 올림 정수로 표시한다(3초라면 3→2→1). 0초와 미사용/플레이어 없음에는 텍스트를 비우고 표시 컴포넌트·별도 오브젝트를 끈다. 쿨타임 중에만 이미지와 함께 켠다. 스크립트 비활성 시에도 숨기며, TMP raycastTarget=false로 클릭을 가로채지 않는다. Sprint 버튼 자신이나 이를 포함한 상위 오브젝트는 끄지 않는다. 이미지의 0→1 시계방향 진행은 유지한다.
- 검증: Unity 6000.5.0f1 설치 Roslyn + 격리 runtime.rsp로 Assembly-CSharp 컴파일 종료 코드 0, 오류 0, 기존 Player.ParryCamera.cs:56 CS0252 경고 1개. git diff --check 통과. Unity 테스트 0개, 실제 TMP 렌더링/모바일 조작은 미검증. 씬·프리팹은 수정하지 않았다.
- 직접 확인: Unity 컴파일 완료 → Sprint의 SprintCooldownUI에서 기존 Player/Cooldown Image 연결 유지 → Cooldown Text는 비워 자동 생성하거나 직접 만든 TMP 텍스트 연결 → Play. 시작 때 숫자 숨김, 대시 성공 시 남은 초 표시, 쿨 종료 시 이미지와 숫자 모두 숨김, 재사용 시 다시 표시되어야 한다. 일시정지 중 숫자도 그대로여야 한다. 안 보이면 Console 첫 오류, TMP 기본 폰트/지정 폰트, 텍스트 RectTransform 크기·부모 활성 상태, Player/Cooldown Image 참조를 확인한다.

## 2026-11-06 Sprint Cooldown 오브젝트 표시 수명

- 후속 요청에 따라 SprintCooldownUI의 별도 Cooldown Image 오브젝트는 미사용/쿨타임 완료/플레이어 없음에는 비활성, 실제 남은 쿨타임이 양수일 때만 활성화한다. 쿨타임 중 Fill Amount 0→1과 시계방향 설정은 유지한다. 스크립트 비활성 시에도 별도 표시를 숨긴다.
- 스크립트는 계속 켜져 있는 Sprint 버튼에 두고, Cooldown Image는 별도 자식(또는 버튼을 포함하지 않는 별도 오브젝트)의 Image를 연결한다. 버튼 자신이나 버튼을 포함한 상위 Image를 연결한 경우에는 버튼/갱신 루프를 끄지 않기 위해 오브젝트 비활성화를 생략한다. 기존 자신 Image 대체 경로는 호환용으로 남겼다. 씬·프리팹은 수정하지 않았다.
- 검증: 설치 Unity Roslyn으로 변경 소스를 포함한 Assembly-CSharp 컴파일 종료 코드 0, 오류 0, 기존 Player.ParryCamera.cs:56 CS0252 경고 1개. git diff --check 통과. 이번 표시 변경 Unity 테스트 0개, 실제 클릭/화면 미검증.
- 직접 확인: Sprint 버튼의 SprintCooldownUI > Cooldown Image에 자식 Cooldown Image 지정 → Play 시 Cooldown 꺼짐 → 대시 성공 시 켜지고 0→1 → 쿨타임 종료 시 꺼짐 → 재사용 시 다시 켜짐. MP 부족 등 실패 때는 켜지지 않아야 한다. Sprint 버튼은 계속 활성 상태여야 한다. 이상 시 Console 첫 오류, 스크립트가 Sprint 버튼에 있는지, Cooldown Image가 별도 오브젝트인지, Player 참조와 실제 대시 성공 여부를 확인한다.

## 2026-11-06 Sprint 모바일 버튼 시계방향 쿨타임 Image 연결

- 요청: 사용자가 만든 Sprint 모바일 UI의 회전 쿨타임 Image를 실제 대시와 연결하는 스크립트.
- 완료: `Assets/0.Scripts/Mobile/SprintCooldownUI.cs`와 meta 추가. Sprint Button에 붙이고 Player/Cooldown Image를 Inspector에서 지정한다. Player 미지정 시 같은 씬 플레이어를 찾고, Image 미지정 시 버튼 자신의 Image를 사용한다. Image는 Filled/Radial360/Top/Clockwise로 설정하며 대시 성공 직후 0에서 재사용 가능 시 1까지 시계방향으로 채운다. 자식 표시 Image는 raycastTarget을 꺼 클릭을 가로채지 않게 한다. 버튼 자체 Image의 클릭 수신은 유지한다.
- 연결: PlayerMovement의 실제 nextDashTime과 승인된 쿨타임 길이로 DashCooldownRemaining/Progress를 읽는다. Player는 이를 읽기 전용으로 공개하고 TryUseDash()로 현재 조준 방향의 기존 TryDash를 호출한다. SprintCooldownUI는 Button.onClick에 활성/비활성 수명에 맞춰 리스너를 연결/해제한다. 별도 UI 타이머가 없으므로 키보드 대시도 반영하고, Time.time 정지 중 UI도 진행하지 않는다. MP 부족/행동 잠금/재사용 대기 등 기존 대시 실패는 타이머를 시작하지 않는다. UI만을 이유로 Button.interactable은 변경하지 않는다.
- 보존: 시작 시 main / b98949a, git status 깨끗함. 셰이더와 Project Settings는 수정하지 않았다. 씬/프리팹은 수정하지 않았다. 현재 저장된 MainTestScene/GiungTestScene의 Sprint는 Image/Button만 있고 이벤트가 비어 있어서 사용자가 새 컴포넌트를 붙이는 단계가 필요하다. 별도 Button On Click 등록은 하지 않는다(스크립트가 자동 등록).
- 검증: `tools/DashCooldownValidation`에서 실제 PlayerMovement와 Unity 시간/이동 대역으로 8/8 통과(초기/성공/절반·완료/재입력 실패/방향 없음/0쿨/시간 정지/재사용). UI 클릭·렌더링은 대역 검증 범위 밖이다. Unity 6000.5.0f1 Roslyn + 현재 Bee 응답 파일에 새 UI 소스를 포함해 Assembly-CSharp 종료 코드 0, 오류 0, 기존 Player.ParryCamera.cs:56 CS0252 경고 1개. 출력은 `.utmp/DashCooldown`로 격리. git diff --check 통과. Unity 테스트 0개, 실제 화면·모바일 기기는 미검증이다.
- 직접 확인: Play 종료 → Unity 컴파일 완료 → Hierarchy MobileUI 아래 Sprint 선택 → Add Component > Sprint Cooldown UI → Player 칸에 씬 Player 드래그 → Cooldown Image에 사용자가 만든 회전용 Image 드래그(비우면 Sprint 자신의 아이콘이 채워짐) → Play. 방향 입력 후 Sprint 클릭 시 실제 대시와 함께 Image가 0→1로 시계방향 채워져야 한다. 키보드 대시도 같은 표시, 쿨 중 연타는 표시를 초기화하지 않음, 일시정지 중 진행 정지를 확인한다. 기존 Button On Click에 TryUseDash를 중복 등록하지 않는다.
- 오류 확인: Console 첫 오류, SprintCooldownUI 활성 상태/Player와 Image 참조, 대시용 MP와 방향 입력, Player Dash Cooldown, Image Source Image와 색상 알파, 상위 UI의 raycast 차단 여부를 본다. 이번 표시는 쿨타임 준비만 나타내므로 가득 차 있어도 MP 부족이나 다른 행동 중에는 대시가 거절될 수 있다.

## 2026-11-06 보유 패시브 연결 검증

- 기준은 `passive-inspection`의 `6b5deeb`이며 시작 작업 트리는 깨끗했다. `MainScene`의 `CombatUI`가 경험치로 레벨업 창을 열고, 카드가 약공격을 보유 슬롯에 추가한다. `Player.TickOwnedPassives`는 장착과 별개로 보유 ID를 런타임 JSON에서 찾아 자동 시전한다. 대상이 있으면 기본 피해 공식에 배율 0.2를 적용하고 MP를 소모하지 않는다. 강공격도 보유하면 이 경로를 쓰지만, 현재 기본 레벨업 추첨은 약공격만 제공한다. 카드의 패시브 설명 필드는 채워지지 않는다.
- 배포 JSON의 약·강 공격 36개 중 35개에 양수 쿨타임이 있다. 그중 화염 십자(20012)는 7초가 설정되어도 `LightSkillCast.TryShape`가 `Cross`를 지원하지 않아 건너뛴다. 태양 검(10007)은 엑셀 약공격 시트 AH9가 2초, 런타임 JSON은 0초라 게임에서 발동하지 않는다. 두 파일의 패시브 쿨타임·배율 비교에서 이 한 행만 달랐다. 엑셀과 JSON 중 태양 검 값을 어느 쪽에 맞출지는 검증 범위 밖으로 남겼다.
- Unity 6000.5.0f1에서 격리 복사본 컴파일 성공. 처음 배치 실행은 라이선스 IPC 실패로 중단했고, 재시도에서 `MainScene` 대상 임시 PlayMode 3개를 실행해 2개 통과·1개 실패·생략 0. 기본 자동 공격을 분리한 상태에서 경험치 13 → 레벨업 카드 클릭 → 미장착 전기 화살(10021) 피해 1.85 및 MP 100 유지, 화염 망치(20001) 보유 등록 API → 피해 3.3 및 MP 100 유지를 확인했다. 화염 십자(20012)는 같은 등록·표적 조건에서 피해 0회를 재현했다. `.utmp/PassiveInspection/playmode.xml` 및 `unity-retry.log`에 결과가 있다. `tools/CombatSkillTableValidation/Run.ps1`은 16/18 통과. 실패 2개는 태양 검의 Fusion 쿨타임 0 기대 및 엑셀과 JSON 일치 검사다.
- 직접 확인은 Unity `Tools > Play From Title` 해제 → `MainScene` Play → Hierarchy의 `CombatUI` → Inspector에서 `CombatPopupController` 메뉴의 `테스트/경험치 13 획득` → 약공격 카드 선택 → 공격 버튼을 누르지 않고 화면 안의 적에 접근하는 순서다. 일시정지의 공격 스킬 목록에 선택한 스킬이 보이고 미장착 상태에서도 해당 효과와 피해가 생기며 MP가 줄지 않아야 한다. 시작 직후 보이는 기본 탄환은 별도 동작이다. 문제가 있으면 Console 첫 오류, 보유 목록 등록, 표적의 화면 안 위치·사거리·`Enemy` 태그를 확인한다. 이후 확인할 항목은 전체 스킬의 반복 발동 주기와 화면 연출이며, 이번에는 Windows 에디터의 배치 PlayMode만 검증했다. 원본 게임 코드·씬·데이터는 수정하지 않았다.

## 2026-11-06 야수 좀비 보스 스프라이트의 주먹 스파크 일괄 분리

- 요청: 주먹에 그림으로 구워진 붉은 스파크(VFX)를 모든 방향·동작에서 떼어 낸다. 스파크는 나중에 별도 이펙트로 붙인다.
- 완료: `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations`의 idle·move·run·sprint·swipe·swipe-both·swipe-left·body-charge 중 이미 작업한 3곳(body-charge/east, move/north-east, move/east)을 뺀 477장을 자동 처리했다. 픽셀이 실제로 바뀐 것은 395장이다. 나머지는 스파크가 없어 HEAD 바이트 그대로 되돌렸다. `rotations/`는 원래 스파크가 없어 건드리지 않았다.
- 방법(생성물, Git 제외 `.utmp/BeastSpark`): ① 몸 밖으로 뻗은 가는 붉은 줄과 밝은 빨강(R≥225) 스파크 덩어리를 찾는다. ② 그 주변의 붉은 틴트·가는 줄을 지운다. ③ 몸 안쪽은 프레임 안의 원래 피부·바지 팔레트 색 중 밝기가 비슷한 색으로 바꾸고, 몸 밖은 투명 처리한다. ④ 5×5 이상 덩어리 붉은 상처(어깨·무릎)는 보호한다. ⑤ 몸에서 떨어진 20픽셀 미만 조각은 지운다. idle 옆모습 일부(east, west, north-east, north-west)는 주먹 영역을 손으로 지정했고, sprint/south-west 2·3번은 얼굴·가슴 영역을 보호했다. 캔버스 크기·알파(0/255)·meta는 그대로다.
- 유지함: 어깨·무릎의 붉은 상처, 가슴·등의 붉은 핏줄, 얼굴 피, 팔뚝의 분홍 흉터 줄, 스와이프의 붉은 베기 궤적(별도 이펙트로 볼 수 있어 이번에 지우지 않았다. 지우려면 따로 요청). 스프라이트 GUID·애니메이터·프리팹·코드는 바꾸지 않았다.
- 알려진 한계(자동 처리라 완벽하지 않다): ① run·sprint·body-charge 일부 프레임에서 주먹이 은은한 붉은 장갑색으로 남았다. ② (해결) body-charge/south-west 3~10번 주먹 주변의 검은 가시·테두리 덩어리는 디자인이 아니라 스파크의 검은 테두리가 남은 것이라는 사용자 확인에 따라 주먹 영역(박스 `36,60,76,106;100,82,142,116`)에서 가장자리부터 벗겨 냈다(검정·짙은 빨강 픽셀 중 몸 색 이웃이 없는 것을 반복 제거 후 얇은 검은 줄 제거). 다른 방향·다른 동작은 같은 검사에서 가시가 나오지 않아 건드리지 않았다. south-west 0~2번은 가시가 적어 제외. ③ 스파크가 얼굴·가슴을 덮은 프레임은 얼굴 피·핏줄이 일부 지워졌을 수 있다. ④ 팔레트 색으로 메운 부분이 평평해 보일 수 있다. 어색한 프레임은 수작업 보정이 필요하다.
- 백업·되돌리기: 원본은 Git HEAD에 있다(이 폴더는 이후 커밋에서 바뀐 적 없음). 변경은 커밋 전이다. 되돌릴 프레임은 해당 PNG만 `git checkout -- 경로`로 복원한다.
- 확인용 문서(`Document/`, 미추적, 기존 MotionCheck 덱과 같은 형식, PowerPoint COM으로 생성, 생성 스크립트는 `.utmp/BeastSpark/mkdeck.ps1`): `BeastZombie_MotionCheck_rotation_SparkRemoved.pptx`(방향 8장, 행=동작·열=프레임), `BeastZombie_MotionCheck_SparkRemoved.pptx`(프레임 0~10, 11장, 행=동작·열=방향), `BeastZombie_SparkRemoval_Compare.pptx`(동작별 8장, 프레임 0·3의 원본(HEAD)/수정 비교). 기존 MotionCheck 두 덱은 스파크가 있는 수정 전 상태라 그대로 A/B 비교에 쓴다. PNG를 다시 고치면 이 덱은 다시 생성해야 한다.
- 검증: 전/후 비교 시트를 눈으로 확인했다. Unity 컴파일·테스트는 하지 않았다(테스트 0개). Unity 재생, 실제 씬 표시, Android는 확인하지 않았다.
- 다음 확인: Unity가 PNG를 다시 임포트할 때까지 기다린다. Project에서 `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/idle/south`의 0~3번을 열어 주먹 주변 붉은 번개가 없는지 본다. 이어 `run`, `sprint` 아래 여러 방향도 열어 본다. 보스 프리팹을 씬에 두고 Play하면 대기·이동·돌진 때 주먹 스파크가 없고 어깨 상처·핏줄은 남아 있어야 한다. 그림이 비거나 분홍이면 해당 폴더를 우클릭해 Reimport하고 Console 첫 오류를 확인한다. 별도 스파크 VFX 제작과 남은 주먹 장갑색 보정은 다음 작업이다.

## 2026-11-06 보유 패시브 쿨타임 등급별 값

- 사용자 요청으로 약·강 스킬 35개의 `PassiveCooldown`을 등급별로 넣었다. 약공격 기준: Common 3 / Uncommon 3.5 / Rare 4 / Epic 5 / Legendary 6 / Mythic 7초. 강공격은 같은 등급에서 +1초. 탄 수×타격 수가 3 이상이면 +1초, 2면 +0.5초(10002·10010 4.5, 10012 5, 10013 6, 10016 7, 20004 7, 20009 6, 20015 8.5). 피해가 이미 20%라 등급이 오를수록 쿨타임만 조금 늘렸다. 확정 수치가 아니라 테스트 후 조정할 초기 균형값이다. `PassiveScale`은 그대로 비워 0.2를 쓴다.
- 비워 둠: Fusion 등급 태양 검(10007)은 획득 확률 0이고 규칙이 없어 쿨타임 0(자동 발사 없음). 전략 스킬 제외.
- 알려진 한계: 화염 십자(20012)의 범위 모양이 `Cross`인데 현재 약공격 도형에 없어 버튼·패시브 모두 발사되지 않는다.
- 상태: `Assets/Resources/Data/CombatSkillTable.json`과 `Document/SkillDatatable.xlsx`(AH열) 모두 반영됐다. 엑셀이 열려 있어 사용자가 닫은 뒤 사본으로 원본을 교체했다. 엑셀과 JSON의 쿨타임이 다르면 검증 도구가 실패한다(의도한 감지). 앞으로 엑셀을 고치면 JSON도 같은 값으로 맞춘다.
- 검증: `tools/CombatSkillTableValidation/Run.ps1` 18/18 통과(교체 후 원본 엑셀 기준). Unity 컴파일·재생은 하지 않음. `SKILL_WORKBOOK` 환경변수로 다른 엑셀 파일을 지정해 검증할 수도 있다.

## 2026-11-06 씬과 보스·적 에셋 이름 정리

- 씬 파일 네 개는 `TitleScene`, `LoadScene`, `MainScene`, `GiungScene`으로 변경했다. 빌드 목록 경로, `Define.EScene`, 씬 전환 코드, Play From Title, PlayMode 테스트의 씬 참조를 맞췄다. 씬 meta GUID와 enum 값·빌드 목록 순서는 보존했다. 기존 Giung 씬의 빌드 목록 GUID만 씬 meta의 실제 GUID로 맞췄다. 이전 작업 기록에서 쓰인 당시 이름은 유지했다.
- `BossMvp` → `Boss`, `EnemyMvp`와 이동 속도 변형 → `Enemy`와 해당 변형으로 변경했다. 프리팹의 루트 이름과 씬의 Boss 이름 오버라이드, 관련 폴더 이름, `Enemy.Runtime` 어셈블리명과 참조를 맞췄다. 프리팹·어셈블리·폴더 meta를 옮기고 기존 GUID를 보존했다. MainScene의 데미지 숫자 프리팹 및 기존 사용자 설정도 보존했다.
- 검증: 기존 meta·빌드 GUID·빌드 순서·enum 값 확인, 활성 에셋·빌드 설정·도구에서 이전 이름 0건, Overlay Canvas 정렬 4개 통과. Unity 설치본 Roslyn으로 런타임/에디터/PlayMode 테스트 어셈블리 총 7개 컴파일 종료 0. 기존 Player.ParryCamera CS0252 경고 1개. 실제 Unity 테스트 0개, 에디터 Play·빌드 미실행.
- 직접 확인: Unity 임포트 완료 → `Tools > Play From Title` 켜기 → Play → 타이틀의 시작 버튼 → `LoadScene` → `MainScene`. 승패 화면에서 재시작 또는 타이틀 버튼을 눌러 이동을 확인한다. Project의 `Assets/1.Prefabs`에서 Boss와 Enemy를 열어 이름과 스크립트가 정상인지 확인한다. 이상하면 Console 첫 오류, `File > Build Profiles`의 Scene List, 프리팹의 Missing Script 표시를 확인한다.

## 2026-11-06 GameManager의 데미지 숫자 표시 생성

- `MainTestScene`의 기존 독립 표시 오브젝트 설정을 `Assets/1.Prefabs/DamageNumberDisplay.prefab`으로 옮겼다. 기존 `GameManager.Awake`가 프리팹이 연결된 씬에서만 자식으로 한 번 생성한다. 씬이 내려가면 인스턴스와 숫자 풀이 정리된다. `GiungTestScene`은 프리팹 미연결 상태다.
- 표시 스크립트는 `Assets/0.Scripts/Game/UI/DamageNumberDisplay.cs`로 옮기고 기존 meta GUID를 보존했다. 클래스, Canvas 및 메뉴 이름에서 Test를 제거했다. 수동 배치용 Tools 메뉴는 제거했고 런타임 컴포넌트의 `샘플 숫자 표시 (Play 중)`는 카메라 중앙에서 동작한다.
- 프리팹은 기존 나눔고딕 폰트와 색상·크기·지속시간·최대 개수 설정을 사용한다. 카메라는 첫 표시 때 `MainCamera` 태그로 찾는다. 저장된 폰트 에셋과 스폰·회수 설정 변경은 보존했다.
- 검증: Unity 설치본 Roslyn으로 Assembly-CSharp와 Assembly-CSharp-Editor 컴파일 종료 0, 기존 Player.ParryCamera CS0252 경고 1개. 임시 .NET 풀링 검증 3/3, Overlay 정렬 검증 4개, 씬→프리팹 컴포넌트 참조·원본 스크립트 GUID·설정·다른 씬 데이터 보존 확인. Unity 테스트 0개, 에디터 Play 및 Profiler 미실행.
- 직접 확인: Unity 임포트 완료 → `Tools > Play From Title`이 켜져 있으면 해제 → `MainTestScene`에서 GameManager Inspector의 Damage Number Prefab 확인 → Play. GameManager 아래 `DamageNumberDisplay(Clone)`이 한 개 생기고 첫 타격 또는 컴포넌트의 `샘플 숫자 표시 (Play 중)`에서 숫자가 떠야 한다. 재시작 뒤에도 인스턴스는 한 개여야 한다. 문제가 있으면 Console 첫 오류, 프리팹 참조, 폰트, 활성 카메라의 `MainCamera` 태그를 확인한다.

## 2026-11-06 데미지 숫자 풀링

- `DamageNumberTest`가 자기 Canvas 안에서 숫자와 외곽선 머티리얼을 재사용한다. 처음 필요한 만큼 생성하고, 만료된 숫자는 숨겨서 반납한다. 동시 한도(씬 기본 48)에 도달하면 가장 오래된 표시를 새 타격에 재사용한다. 대여할 때 표시값·위치·색·경과 시간·그리기 순서를 갱신한다. 컴포넌트를 끄거나 씬에서 내리면 사용 중 및 대기 중 머티리얼과 Canvas를 정리한다.
- 기존 씬의 폰트·카메라·색·0.8초 지속시간·Canvas 정렬을 그대로 사용한다. 사용자 변경인 `MainTestScene.unity`와 `NanumGothic Combat SDF.asset`은 수정하지 않았다.
- 검증: 실제 컴포넌트 소스를 링크한 임시 .NET 검증에서 재사용 관련 2건의 수정 전 실패를 확인했고 수정 후 만료 재사용·초과 시 교체 순서·비활성화/재활성화 정리 3/3 통과. `tools/ValidateDamageNumberSorting.ps1` 통과(두 씬의 Overlay Canvas 4개). Unity 설치본 Roslyn으로 Assembly-CSharp 컴파일 종료 0, 기존 `Player.ParryCamera.cs` CS0252 경고 1개. Unity 테스트 0개. 실제 씬 재생과 Profiler 프레임 시간은 미확인.
- 직접 확인: Unity 임포트 완료 → `MainTestScene` Play → `DamageNumberTest` Inspector의 컴포넌트 메뉴에서 `테스트/샘플 숫자 표시 (Play 중)`를 띄우고 숫자가 사라진 뒤 반복한다. Canvas 아래 기존 `DamageNumber` 자식이 비활성화됐다가 다시 켜지고, 같은 동시 표시 수에서 개수가 계속 늘지 않아야 한다. 광역 공격과 플레이어 피격 때 색과 외곽선도 확인한다. 이상하면 Console 첫 오류와 컴포넌트의 Font·Target Camera 연결을 확인한다.

## 2026-11-06 플레이 렉 조사 — 데미지 숫자와 발밑 그림자

- `main`의 `6a2cbec`에서 조사했다. 사용자가 저장한 `MainTestScene`의 `DamageNumberTest` 오브젝트와 컴포넌트는 활성 상태이며 `NanumGothic Combat SDF`와 `Main Camera`가 연결되어 있다. 씬과 폰트 에셋의 사용자 변경을 보존했다.
- 다중 타격 때 끊긴다면 데미지 숫자를 먼저 비교한다. 타격마다 TMP 오브젝트와 외곽선용 머티리얼 인스턴스를 생성하고, 표시 중에는 매 프레임 좌표와 알파를 갱신하며 만료 시 파괴한다. 동시 48개 제한은 생성 빈도를 제한하지 않는다. 저장된 동적 폰트에는 숫자·마침표 글리프와 두 번째 아틀라스가 추가되어 있다. 첫 타격에서만 튀는 경우에는 Canvas 최초 생성과 반복 타격 비용을 분리해서 본다.
- 적이 쌓일수록 계속 느려진다면 그림자를 분리한다. `GroundShadow`는 공유 스프라이트를 쓰며 발밑 크기·위치를 처음에만 계산한다. 활성 유닛마다 `LateUpdate`의 렌더러 속성 갱신과 반투명 스프라이트 렌더링이 남는다. 같은 씬 저장에서 스포너 수 5→10, 화면 밖 스폰 여유 10→5, 회수 여유 20→10이 바뀌었으므로 비교 중에는 이 값들과 활성 적 수를 통제한다.
- 검증은 씬·코드·로컬 TMP 패키지 소스 확인까지 했다. Unity 테스트 0개, Play 재현 및 Profiler 캡처 미실행. 다음은 `MainTestScene` Play → `Window > Analysis > Profiler` → `CPU Usage > Timeline`과 `Rendering`에서 기준 프레임을 기록한다. Play 중 `DamageNumberTest` 컴포넌트만 꺼서 숫자와 타격 프레임 스파이크가 함께 사라지는지 본다. 그림자 비교는 숫자를 끈 상태에서 Play 중 `Ground Shadow` 오브젝트들만 꺼서 그림자가 사라지고 유닛은 계속 움직이는지 확인한 뒤 같은 밀도의 프레임을 비교한다. 새로 스폰된 그림자와 Console 반복 경고를 확인한다. 실제 원인은 프레임 비교 후 확정한다.
## 2026-11-06 보유 약·강 스킬의 패시브 칸

- 완료: `Document/SkillDatatable.xlsx` 약공격·강공격 시트에 `Passive_Cooldown`(AH), `Passive_Scale`(AI)을 추가했다. 데이터 칸은 비었다. 변환기와 배포 JSON도 같은 두 칸을 읽는다. 쿨타임이 0이면 자동 발사하지 않고, 배율이 비어 있으면 피해만 기존 공식의 0.2다. 탄 수·범위·타격 횟수·모양은 그대로다. MP와 입력 잠금은 쓰지 않는다. 보유 중이면 장착 여부와 상관없이 동작하고, 버튼 시전은 기존 수치를 유지한다.
- 유지함: 액티브 비용·피해·쿨타임. 넉백·슈퍼아머는 자동 시전에 넣지 않았다. 패시브 초는 정하지 않았다. 전략 스킬은 대상이 아니다.
- 검증: `tools/CombatSkillTableValidation/Run.ps1` 18/18 통과. Unity 컴파일·씬 재생은 하지 않음. 엑셀과 배포 JSON은 이번 이전부터 아이콘·회복 효과·강공격 반경이 다르다. 전체 변환을 다시 돌리면 배포 JSON의 기존 전투 수치가 엑셀의 빈 칸으로 덮인다.
- 다음 확인: 아래 사용자 절차. 자동 발사를 보려면 해당 스킬 JSON의 `PassiveCooldown`만 임시로 채운다. `Tools > Parse Combat Skill Table`은 돌리지 않는다.

## 2026-11-06 야수 좀비 보스 돌진(body-charge) 동쪽 붉은 오라 제거

- 완료: `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/body-charge/east`의 0~10.png(188×188). 사용자가 블러로 번지게 지운 0·1·8·9·10번은 버리고, Git HEAD 원본 11장에서 다시 작업했다. 주먹·팔뚝·몸통 주변의 붉은 피 튀김·오라 픽셀을 지우고 주변 피부·바지 색(원래 팔레트 색만 사용)으로 채웠다. 외곽선은 유지하고 알파는 바뀌지 않았다. 몸에서 떨어진 붉은 파편 5픽셀만 투명 처리했다(9번).
- 유지함: 어깨의 둥근 붉은 상처와 무릎의 붉은 표식(디자인 요소로 판단. 북동쪽 이동 작업과 같은 기준). 이것까지 지우려면 따로 요청해야 한다. 어깨 원 하단과 일부 프레임(2·4번)에 오라 잔여 픽셀이 몇 개 남을 수 있다.
- 바꾸지 않음: meta, 다른 방향·동작, 코드, 프리팹. 파일 용량은 저장 방식 차이로 HEAD보다 줄었다. Unity 테스트 0개. 에디터 재생은 확인하지 않음.
- 백업: 사용자 블러본은 에이전트 저장소(`BeastZombieBoss_bodycharge_east_userblur_backup`)에 있다. 이 폴더 11장은 커밋 전이다.
- 다음 확인: Unity에서 폴더 0~10을 열어 주먹·팔 주변에 붉은 오라가 없고 어깨 상처만 보이는지 본다. 같은 보스의 body-charge 다른 방향(north-east 등)이 같은 상태인지는 아직 확인하지 않았다.

## 2026-11-06 BossRevise와 플레이어 성장 브랜치 병합

- 로컬 main의 시작점은 b26e7f0이며 작업 트리는 깨끗했다. BossRevise(3a7fc60)에 이어 feature/player-growth-design(6f83583)을 병합했다. 두 브랜치의 인수인계 기록을 함께 보존했다.
- BossMvp의 Capsule은 main 쪽 기존 fileID를 사용했다. MainTestScene은 BossRevise 쪽 이동 속도·HP·사거리·MP 회복 설정을 유지하고 성장 브랜치의 기본 공격 간격 0.333초·공격력 1·탄속 6 및 XP 공식·회수 설정을 반영했다. 스킬 표 변경은 main의 Document/SkillDatatable.xlsx 경로에 반영됐다. 내보내기 도구의 기존 루트 경로 참조는 후속 확인 대상이다.
- 검증은 Unity 설치본 Roslyn으로 런타임·에디터 어셈블리 6개를 컴파일했다. 오래된 Bee 응답 파일에 빠진 ZombieSlimeBoss.cs를 검증용 사본에 추가했으며 기존 CS0252 경고 1개가 남았다. .NET 9 임시 프로젝트에서 성장·스폰 계산 28/28 통과. Unity 테스트 0개, 원본 씬 Play·Android 빌드·기기 미검증. 수정 대상 프리팹/두 테스트 씬 YAML 객체 ID 중복 및 충돌 표시 0건을 확인했다.
- 다음 확인은 Unity 임포트 완료 → Tools > Play From Title 해제 → MainTestScene Play 순서다. 기본 탄환이 사거리 내 적에게 자동 발사되는지 확인한다. CombatUI의 CombatPopupController에서 테스트/경험치 13 획득을 실행하면 Lv.2 카드가 열려야 한다. 보스 HP를 절반 이하로 낮추면 2페이즈 원형 패턴이 한 번 시작되는지 확인한다. 이상 시 Console 첫 오류와 PlayerData·CombatPopupController 연결, BossMvp Capsule 및 Animator를 확인한다.
- 원본 씬 통합 확인 후 기존 스킬 자세히 보기 MP·쿨다운 작업과 성장 브랜치의 실제 스폰·처치·회수율 계측을 이어간다.

## 2026-11-05 야수 좀비 보스 북동쪽 이동 어깨 상처·팔 흉터 복원

- 완료: `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/move/north-east`의 0~7.png. 붉은 오오라(주먹 주변 피 튀김)는 이미 지워진 상태를 그대로 두고, 오오라를 지우며 같이 회색으로 덮인 어깨의 붉은 상처 안쪽과 팔의 연한 분홍 흉터 줄만 10/28 커밋(`a4faa2b`)의 같은 프레임에서 픽셀 단위로 복원했다. 어깨는 x72~85, y35~47 영역, 팔 흉터는 원본이 옅은 분홍인 픽셀만 대상으로 했다. 프레임 0의 어깨도 같은 원본으로 통일했다.
- 바꾸지 않음: 주먹의 붉은 색(오오라에 가까워 지운 상태 유지), 등의 붉은 선, 무릎 표식, 다른 방향·대기·공격, meta, 프리팹, 코드. 캔버스는 128×128 그대로. Unity 테스트 0개. 에디터 재생은 확인하지 않음.
- 알아 둘 점: 이 폴더의 8장은 커밋 전이다. 저장 방식이 달라져 파일 용량이 약 4KB에서 약 8KB로 늘었다. 그림 자체는 프레임 1~7이 HEAD와 같았다.
- 다음 확인: Unity에서 해당 폴더 0~7을 열어 어깨가 붉은 상처로 보이고 주먹 주변에 붉은 튀김이 없는지 본다. 주먹 붉은 색도 살리려면 그 부분만 따로 요청한다.

## 2026-11-05 오늘 작업 커밋과 origin/main 병합

- 로컬 커밋은 기획 문서와 데이터 표를 `Document/`로 옮기고, 화염 고리를 조준과 상관없이 가로로 두며, 좀비 슬라임 보스를 추가하고, 야수 보스 이동·회전 그림을 갱신했다.
- origin/main 10커밋을 병합했다. 보스 재작업, 스킬 표, 레벨업, 콜라이더 변경이 들어왔다. PlayMode 테스트 삭제는 원격 상태를 따랐다.
- `CombatSkillTableExporter`와 검증 도구는 아직 프로젝트 루트의 `SkillDatatable.xlsx`를 읽는다. 표 파일은 `Document/SkillDatatable.xlsx`에 있다.

## 2026-11-05 야수 좀비 보스 동쪽 이동 재제작

- 완료: `Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/move/east`의 0~7.png를 다시 그렸다. 예전 8장은 몸통의 붉은 선이 겹쳐 픽셀을 고칠 수 없었다. 기준은 같은 폴더의 깨끗한 `rotations/east.png`다. 캔버스는 144×144, 반투명 픽셀 없음, 색은 프레임당 48~49개. 스프라이트 GUID는 그대로 두고, 잘리지 않게 각 meta의 자르기 영역만 새 몸 크기에 맞췄다.
- 바꾸지 않음: 다른 방향, 대기, 공격, 프리팹, 코드. Unity 테스트 0개. 에디터 재생은 확인하지 않음.
- 다음 확인: Unity 임포트가 끝나면 Project에서 그 폴더의 0~7을 연다. 어깨 상처는 동그란 덩어리고, 몸통을 가로지르는 붉은 긁힌 선이 없어야 한다. 4번 프레임은 앞발이 뻗고 주먹이 앞으로 나가 있다. 그림이 비거나 분홍이면 그 폴더를 우클릭해 Reimport한다.

## 다음 작업 — 스킬 자세히 보기의 MP·쿨다운

- 상태: 아직 안 함. 2026-11-05에 사용자가 나중에 하라고 남김. 이 기록만 추가했고 코드·씬·프리팹은 바꾸지 않음.
- 할 일: 스킬 자세히 보기에서 그 스킬의 MP 소모량과 쿨다운을 보여 준다.
- 현재: 일시정지 상태창의 공격·전략 슬롯은 `PlayerStatusPanel.Refresh`가 `StatusPanelUI.Cell.Show`로 이름과 아이콘만 그린다. 자세히 보기 버튼은 코드에 없다.
- 수치: 실행 데이터는 `Data.SkillData`의 `MPCost`, `CoolTime`이다. 엑셀 전투 표는 `CombatSkillRecord`의 `CostAmount`, `Cooldown`이다. 표에 없는 값은 만들지 않는다. 약공격 쿨타임은 기획상 0이다. 강공격 20001~20005와 전략 스킬은 비용·쿨이 비어 있을 수 있다.
- 유지: 상태창 슬롯은 조회용이다. 클릭으로 장착하거나 빼지 않는다. 자원 이름은 MP다.

## 2026-11-05 화염 고리 방향

- 완료: 약공격 화염 고리(10014)가 조준 방향으로 회전해, 위나 아래를 보면 가로 고리 그림이 세로로 서 있었다. `LightSkillFx`는 고리만 회전을 항등으로 두고 플레이어 위치에 그대로 둔다. 탄환·직선·부채꼴·호는 조준 방향을 유지한다. 타격은 원래처럼 시전 위치의 원형 고리다.
- 검증: PlayMode `FlameRingStaysFlatAroundThePlayerForEveryAim`를 작성했다. 배치 모드 Unity는 헤드리스 라이선스가 없어 종료 코드 198로 끝났고, 이 테스트는 실행하지 못했다. 이어서 받은 main이 `Assets/Tests/PlayMode` 스크립트를 삭제한 상태라 그 파일은 병합에서 되돌리지 않았다. 에디터 재생은 확인하지 않음.
- 노션: `팀프로젝트 - 1팀 / 작업`에 `화염 고리 세로 표시 수정`을 완료로 올렸다. https://app.notion.com/p/40f283dd24798185aa7cdedb6c3d7957 개발, 플레이어, 중간, 시작일·완료일 2026-11-05. 할당 대상은 비움.
- 다음 확인: Unity 컴파일 후 Console에 새 빨간 오류가 없어야 한다. 약공격이 화염 고리인 상태에서 위·아래·왼쪽·대각선으로 바라본 뒤 공격(마우스 왼쪽 또는 Enter)한다. 고리는 매번 플레이어 발밑에 가로로 깔려 있어야 한다. 불꽃 탄환은 바라본 쪽으로 날아가야 한다. 고리가 비거나 분홍이면 `Assets/Resources/LightSkills/lightflamering`를 우클릭해 Reimport한다. PlayMode 테스트 파일은 이번 병합에 없다.

## 2026-11-05 뷰 변경 노션 작업

- 완료: `작업` 데이터베이스에 뷰 변경 작업 7개를 추가했다. 카테고리 `뷰 변경`은 원래 있던 태그다. 상태 `시작하지 않음`, 우선순위 `낮음`, 시작일은 비움. 기획 2개는 구동현, 시스템 3개는 김기웅, 메카닉 2개는 임동진. 기존 `도트 그래픽 연출 변경 제안`은 진행 중이라 수정하지 않았다.
- 검증: 노션 조회로 7개의 상태, 우선순위, 할당, 빈 시작일을 확인했다. Unity 테스트 0개. 씬, 프리팹, 코드는 변경하지 않음.
- 다음 확인: 노션 `팀프로젝트 - 1팀 / 작업`에서 카테고리 `뷰 변경`으로 거른다. 새 7개가 시작하지 않음, 낮음이고 시작일이 비어 있으면 된다. 진행 중인 `도트 그래픽 연출 변경 제안`은 이번 추가가 아니다.

## 2026-11-05 3라운드 좀비 슬라임 보스

- 완료: 참고 그림의 시체 더미 슬라임을 위에서 비스듬히 보는 8방향 보스로 만들었다. PixelLab 오브젝트 `d31cd033-0e4a-4d81-9da0-ded7e893ed9a`. 캔버스 128×128. 회전 8장, 숨쉬기·이동 각 8방향 9프레임. 프리팹 `Assets/1.Prefabs/ZombieSlimeBoss.prefab`. 애니메이터는 `IsMoving`, `FacingX`, `FacingY`로 멈춤과 이동을 가른다. 켜지면 같은 씬의 플레이어를 찾아 다가가고, 닿으면 기존 접촉 피해를 준다. `BossEncounterController`에 Zombie Slime 칸을 추가했다. 이 칸만 연결되어 있을 때 그 보스를 켜고, 보스전 정리에서 빼지 않는다. 무리군주나 기존 보스 칸이 채워져 있으면 예전처럼 그 보스가 나온다.
- 수치: 체력 25, 접촉 피해 10, 간격 0.5초, 이동 속도 1.1. 기존 보스 프리팹에 있던 임시 값이다. 슬라임 전용 체력·패턴·보상은 정하지 않았다. 크기는 가로 약 1.5타일에 맞춘 배율 1.2다.
- 넣지 않음: 테스트 씬의 보스 참조와 등장 시각. 씬에 있는 보스는 그대로다. 6번 등장(3·6·9·12·15·18분) 중 세 번째인 9분으로 타이머를 바꾸지 않았다.
- 검증: PNG 152장 모두 128×128, Point 필터 메타 152개, 클립 16개가 컨트롤러와 연결된다. Unity 테스트 0개. 에디터 재생은 확인하지 않음.
- 다음 확인: 열린 Unity의 임포트가 끝나면 `GiungTestScene` 또는 `MainTestScene`을 연다. `ZombieSlimeBoss` 프리팹을 씬에 두고, Boss Encounter의 Boss와 Horde Lord를 비운 뒤 Zombie Slime에 그 오브젝트를 넣는다. Play 후 그 씬의 보스 등장 시각에 초록 슬라임 더미가 나와 플레이어를 따라오면 된다. 서 있으면 몸이 출렁이고, 움직이면 이동 모션이 돌아야 한다. 예전 보스가 나오면 Zombie Slime 칸이 비어 있거나 다른 보스 칸이 남아 있는 것이다. 그림이 비거나 분홍이면 `Zombie_Slime_Boss`를 우클릭해 Reimport하고 Console을 본다.

## 2026-11-05 몬스터 기획서 PPT 이어쓰기

- 시작 상태: `Zomso_Monster_기획서.pptx` 8장. 1.1 기본 좀비만 수치가 있고, 1.2·1.3은 `0 -` 자리표시자, 1.4 이후와 엘리트·보스는 없었다. 4장과 8장은 내용 없는 빈 템플릿이었다.
- 완료: 총 15장. 1.2 여성 좀비·1.3 사무 좀비_남의 수치 칸을 미정으로 바꾸고 가운데 상자 제목 "몬스터 이름"을 실제 이름으로 바꿨다. 1.4 사무 좀비_여, 1.5 연구 좀비_남, 1.6 연구 좀비_여, 1.7 공사장 좀비, 1.8 간호사 좀비를 추가했다(카드 그림은 3장 목록의 그림 사용, 특징 문구는 3장 목록과 같음). 2 엘리트, 2.1 엘리트 접두사, 3 보스, 3.1 보스 등장 순서를 추가했다. 목차와 개정 표(26.11.05)를 갱신했다. 사용한 빈 템플릿 2장은 삭제했다.
- 수치 기준: 사용자 결정에 따라 기본 좀비 외 몬스터 수치는 미정으로 두었다. 슬라이드에 적은 근거는 3장 목록의 특징 문구(공사장=방어형·높은 방어/넉백 저항, 연구_남=자폭형, 연구_여=원거리, 간호사=지원형), 시스템 기획서의 엘리트·보스 규칙(1.5×1.5 타일, 3분 주기 6마리, 타이머 정지), `EnemyDatatable.xlsx`의 엘리트 접두사 2개(강인한 체력 1.1, 빠른 이동속도 1.5)다. 접두사 값은 데이터 표 기재값이며 적용 방식은 미정이라고 적었다.
- 넣지 않음: 엑셀의 여성 좀비(체력 2·공격력 8·이동속도 0.1), 사무 좀비_남 체력 8, 야수 좀비 보스(체력 300·공격력 15·방어력 10). 기획서 문구 "모든 수치가 표준치"와 충돌하거나 확정 여부가 불분명해서다. 보스 순서·이름, 히든 보스, 엘리트 주기·종류도 미정.
- 불일치(고치지 않음): 1.2 카드 부제 "기본형 / 대량 생성"은 3장 목록의 "기본형 / 군집 추적"과 다르다. 1.3 카드 부제 "기본형 / 돌진 가속"은 3장의 "균형형 / 돌발 가속"과 다르다.
- 검증: 파워포인트로 15장 모두 PNG로 내보내 눈으로 확인했다. 원본은 작업 전 `C:\tmp\mon\src.pptx`에 복사해 두었다. Unity 테스트 0개. 씬, 프리팹, 코드는 변경하지 않음.
- 다음 확인: 파워포인트에서 파일을 열어(열려 있던 창은 닫고 다시 연다) 2장 목차, 5~11장 몬스터 카드, 12~15장 엘리트·보스를 본다. 불일치 두 곳과 미정 항목의 확정이 다음 작업이다.

## 2026-11-05 비투사체 약공격의 몬스터 처치 복구

- 시작 상태는 `feature/player-growth-design` / `44210ce`였다. 작업 전부터 수정된 `SkillDatatable.xlsx`와 미추적 엑셀 잠금 파일을 보존했다.
- 비투사체 `LightSkillFx.Play`가 `PoolManager.Pop`의 초기화 콜백 안에서 첫 피해를 줬다. 치명타로 HP가 0이 되어도 같은 풀에서 경험치 보석 대여는 예외, 몬스터 반납은 거절되어 사망한 적이 화면과 활성 목록에 남았다. 투사체 충돌은 초기화가 끝난 뒤 발생한다.
- `LightSkillFx`의 첫 타격을 활성화 후 첫 전투 `Update`로 옮겼다. 후속 타격은 기존 타격 횟수와 간격을 사용한다. 기존 풀의 초기화 제한을 유지했다.
- Unity 6000.5.0f1 격리 PlayMode에서 원형·고리·직선·부채꼴·호형이 모두 같은 풀 예외로 실패했다(53/58 통과). 수정 후 58/58 통과, 실패·생략 0. 다섯 판정 모두 적 사망, 비활성화, 활성 수 감소, 보석 1개 드롭을 검사했다. 프로젝트 응답 파일로 6개 어셈블리를 컴파일했으며 기존 CS0252 경고 1개가 남았다. 테스트 결과는 `.utmp/GrowthUnity/area-skill-red.xml`, `area-skill-green.xml`에 있다.
- 다음 확인은 원본 씬 수동 재생이다. Tools > Play From Title 해제 → MainTestScene Play → 레벨업에서 화염 강타나 화염창 획득 → 일시정지의 보유 스킬에서 약공격으로 장착 → 재개 후 적을 향해 `N_Attack` 또는 `Enter`. 치명 피해를 받은 적이 사라지고 경험치 보석 1개가 떨어져야 한다. 이상 시 Console 첫 오류, 장착 상태와 남은 MP, 적의 `Enemy` 태그와 Collider2D, `EnemyHealth`의 체력과 경험치 프리팹 참조를 확인한다.

## 2026-11-05 불꽃 탄환 시작 보유 제거와 기본 탄환 복구

- `feature/player-growth-design` / `35bf8c5`에서 MainTestScene과 GiungTestScene의 시작 장착을 해제하고 첫 보유 슬롯도 비웠다. 기존 보유 불꽃 탄환의 패시브 설정이 시작 자동탄을 발사하던 원인이었다. 불꽃 탄환은 이후 레벨업에서 획득해 직접 장착할 수 있다. 미추적 엑셀 잠금 파일은 보존했다.
- `PlayerCombat`에서 Player의 기존 `bulletPrefab`으로 기본 자동 공격을 복구했다. 사거리 안의 가장 가까운 적을 향해 풀에서 발사하며 `attackRange`, `attackCooldown`, `attackDamage`, `bulletSpeed`를 사용한다. 기본 자동 공격은 MP를 쓰지 않는다. 입력으로 시전하는 장착 약공격과 보유 패시브의 실행 경로는 별개다.
- 검증 사본에서 기본탄 회귀 2개가 구현 전 실패했고 구현 후 전체 53/53 통과했다. 기존 장착 모델 4/4 통과, 관련 6개 어셈블리 컴파일 성공, `git diff --check` 통과. 기존 CS0252 경고 1개가 남는다. 원본 씬 재생은 수동 확인 항목이다.
- Tools > Play From Title 해제 후 MainTestScene을 새로 재생한다. 일시정지에서 공격 스킬 보유 칸이 비어 있는지 확인한다. 재개 후 사거리 안의 적에게 접근하면 버튼 입력 없이 기본 탄환이 발사되어야 한다. 문제가 있으면 Console 첫 오류, Player의 Bullet Prefab, PlayerData의 Attack Range와 Attack Cooldown, 적의 Collider2D와 Enemy 태그를 확인한다.
- 다음 작업은 스킬 표에서 구현 조건이 정해진 패시브 또는 광역 액티브 후보를 확인하는 것이다.

## 2026-11-05 18분 스폰·처치 보석 풀·회수 보정 통합

- 사용자 요청: 다음 작업도 이어서 전체 진행. 명세의 단계3~5를 구현하고 자동 통합 검증을 실행했다. 실제 시작 `feature/player-growth-design` / `60fd1a4`. 직전 색상 코드/문서/검증 도구의 미커밋 변경을 보존했다. 브랜치 전환·커밋·PR 없음. 기존 씬/프리팹/기존meta·Project Settings·패키지·xlsx·JSON은 변경하지 않았다. 신규 Survival C#3개에만 새 meta를 생성했다.
- 책임: 기존 EnemySpawnDirector가 씬의 단일 진행 시간을 소유한다. BossEncounterController는 연결된 Director.TimeAdvanced에 구독하고 기존 보스 등장 경계를 전달한다. 보스 동안 Director만 정지하며 Time.timeScale은 멈추지 않는다. 처치 후 같은 시계 재개. EncounterTimerView는 기존 encounter.ElapsedTime을 통해 같은 시간을 표시한다. Director 없는 기존 단독 보스 씬은 로컬 시계를 유지한다. 보스 등장 테스트값30초·게임 승패는 변경하지 않았다.
- 설정: Enemy Spawn System의 EnemySpawnDirector > Settings에 `SurvivalBalanceSettings`가 직렬화된다. 기본값은30초36구간, 첫50회/구간증가10회, 프레임당최대8회, 일반활성130, XP180초별2/3/4/6/7/9, 보정 체크180/360/540/720/900초와목표19/35/51/70/87, 차이3ON/1OFF/2유지, 배율1.25다. 1차 플레이테스트용 조정값이며 최종 밸런스가 아니다. 현재시간/레벨/carry/카운트는 설정에 저장하지 않는다.
- 스폰: 목표는 씬 전체이며 기존 spawnerCount5로 곱하지 않는다. 구간의 반 간격부터 분산(첫 구간 첫 시도0.3초, 이후0.6초 간격). 기존 분별 minutes는 적 종류를 계속 제공하며, Director 경로의 수량/간격은 새 생존 설정이 소유한다. 단독 EnemySpawner.Configure/기존 standalone 경로는 보존했다. 상한/풀 실패도 시도를 소비하고, 프레임 한도를 넘긴 예정 시도는 frameSkipped로 폐기하며 보충 큐를 만들지 않는다. 1080초에는 새 일반 스폰이 중단되고 게임 승리/새 보스로 자동 전환하지 않는다. 마지막 예정 시도가1080초 이전이어도 해당 프레임이 종료 경계에 도착하면 생성 없이 frameSkipped 처리할 수 있다. 예정8100과 실제 성공 수를 구분한다.
- 풀/처치: SceneEnemyPool은 일반 생성 시 rawXP를 EnemyHealth.SpawnRawExperience에 고정한다. 실제 죽음만 기존 Managers.Pool로 XP 프리팹을 빌린다. 거리 반환/보스 진입 정리/씬 소유자 비활성에는 드롭하지 않는다. 원본 EnemyHealth 공개 API를 보존하고 일반 풀 초기화 오버로드/선택적 IEnemyExperienceDropper·IPooledExperiencePickup 경계를 추가했다. 보스는 기존 프리팹 보상량을 유지한 채 Encounter에서 같은 드롭 풀을 연결한다. Director/소유자 없는 레거시 비풀 경로는 기존 동작을 보존한다.
- 활성 정산: PooledObject.LeaseEnded 선택적 알림을 추가해 반환/풀Clear/외부Destroy에 SceneEnemyPool의 lease사전을 정산한다. ActiveEnemyCount 조회마다 전체 적 목록을 순회하지 않는다. 보스/XP는 일반130 상한에 포함하지 않으며 풀의 비활성 보관256과도 별개다. XP의 활성 소유권도 추적해 SceneEnemyPool 비활성/파괴 때 미회수 보석을 지급 없이 반납한다.
- 회수: ExperiencePickup은 IPoolable 초기화에서 collected/대상/보고콜백을 초기화하고, Pop 초기화에서 rawXP/색/대상을 받는다. TryCollect/실제 Trigger는 한번만 PlayerData.TryCollectExperience로 지급하며, 성공 후 원래 lease를 반납한다. 색은 보정되지 않은 rawXP 기준이다. 보스와 일반이 같은 프리팹을 재사용해도 원래 프리팹XP와 주입rawXP를 구분한다.
- 보정: PlayerData가 같은 씬의 Director를 한 번 찾아 시간 이벤트에 구독한다. SurvivalExperienceBonus가 체크포인트 히스테리시스와 소수carry를 소유하며 실제 회수 때만 floor 지급한다. 일반 AddEXP/기존 테스트XP 메뉴는 보정하지 않는다. 2XP 두 번+25%는2+3=5, 보정OFF에도carry보존, Lv100에서보정OFF. 이미 떨어진 보석의 rawXP/색은 수정하지 않는다. 처치율85%/회수율90% 가정을 런타임 제거/소멸 기능으로 구현하지 않았다.
- 관측: Director.Sampled/LastSample의 SurvivalWaveMetrics에30초마다 목표·실행시도·성공·상한스킵·상한외실패·프레임폐기·현재/최대활성·일반처치·XP드롭·raw회수·실지급·레벨·보정을 기록한다. Log Wave Metrics 기본false, Editor/Development에서만 CSV출력한다. 컴포넌트 메뉴 `관측/최근 30초 지표 출력`은 헤더와 최근샘플을 출력한다. `테스트/진행시간 30초 앞으로`는 실제Tick을 사용하므로 보스 정지·팝업정지·프레임8회제한을 우회하지 않는다. 빠른 시간점프의 frameSkipped를 정상 플레이 결과로 해석하지 않는다.
- 신규/핵심 파일: EnemyMvp.Runtime의 SurvivalBalanceSettings/SurvivalExperienceBonus/SurvivalWaveMetrics, EnemySpawnDirector/EnemySpawner/EnemyHealth/경계인터페이스, Encounter.Runtime의 BossEncounterController, Assembly-CSharp의 SceneEnemyPool/ExperiencePickup/PlayerData, Core의 PooledObject. 새 전역 매니저·이벤트 버스·풀·런타임 asmdef를 만들지 않았다. 구현 기록 `docs/superpowers/plans/2026-11-05-survival-integration.md`.
- 수치 검증: Run.ps1에서 기존17개+신규11개. 구현 전17/28(신규기능부재11실패)→최종 **28/28통과**. 목표합8100·경계29.999/30·XP179.999/180·종료1080·보정3/1/2·carry 보존·설정/상태분리를 실행했다.
- Unity 검증: 원본 대신 `.utmp/GrowthUnity` 검증 사본. 구현 전40개중33통과/7실패→구현후40/40. 독립리뷰의 보스 비활성 경계잔존·XP알림중재대여 오반납은49개중2실패로재현→수정후49/49. 추가 사망알림중재대여 후 old finally가 새 적을제거하는문제는51개중1실패→세대비교 수정후 **최종51/51통과, 실패/생략0, 종료0**. 실제 PoolManager/PooledObject/SceneEnemyPool/EnemyHealth/EnemyFollow/Spawner/Director/Encounter/PlayerData/PlayerView/UIManager/카드패널을 실행했다. 테스트원본과 사본 소스 해시를 비교한다. 결과 `.utmp/GrowthUnity/survival-final.xml`/`.log`는 생성물이다.
- 확인한 통합: 실제 물리 Trigger의 풀 보석 회수1회, 처치1회드롭/미회수XP0/재대여재획득, 반환·Clear·외부Destroy 카운트복구, 130상한,5스포너전체50회, 상한/풀 실패소비·무보충, 프레임급증8회이하, 보스중전투계속/시계정지·재개,1080일반스폰중단·TimeScale1, 생성XP경계스냅샷, 회수시보정/색불변, 보석→레벨업카드→선택→전투복원. 21,600회의0.05초Tick으로 가속한1080초시계 검사에서36샘플·예정8100·최고활성130을 확인했다. 이는 실제18분플레이나FPS검사가 아니다.
- 컴파일: RunCompile.ps1이 Combat.Runtime→EnemyMvp.Runtime→Boss.Runtime→Encounter.Runtime→Assembly-CSharp→Editor 순으로 설치본Roslyn컴파일. 새 Survival소스와 이번ref DLL을 연결해6개모두종료0. 출력 `.utmp/PlayerExperience/Compile` 격리, Library DLL덮어쓰기없음. 기존Player.ParryCamera CS0252경고1개 유지. 장착4/4통과. 전투표도구8/17통과·기존9실패(엑셀43/기준46·ID/JSON불일치)재확인, 관련xlsx/JSON은 수정하지 않았다. git diff --check 통과. 독립리뷰수명지적2건 수정후읽기재검토에서추가중요발견없음.
- 검증 한계: 사본은 Player의 전투/입력·실제Boss/HordeLord AI·GameManager승패판정·VFX·리소스/사운드·UI_Base바인딩을 경계로 대체한다. 실제MainTestScene 화면/터치/스킬·보스공격·실제씬언로드·카탈로그/번들/Android/기기는미검증. actual18분 처치율/회수율·체크포인트실측Lv·Lv100도달시각·FPS/GC는아직측정하지않았다. 구현과 가속시계 통과만으로16~17분100Lv를보장하지않는다.
- 사용자 확인1: Unity컴파일/임포트완료 → Console첫오류확인 → Tools > Play From Title해제 → MainTestScene Play → 일반적처치 → 파랑2XP DNA드롭 → 회수시만EXP증가 → 레벨업카드자동표시/선택 → 일시정지스탯우측검정Lv와보유등록확인. 선택중시간/적이멈추고선택완료후재개되어야한다. 보유스킬은기존대로직접장착한다.
- 사용자 확인2: 기존30초보스등장 → 일반적정리에는보석추가없음 → 타이머고정/보스와플레이어전투계속 → 보스처치후시계·일반스폰재개. 3분경계전에태어난적은2XP, 이후는3XP로색이구분되며늦게처치해도생성XP유지. 레벨업/일시정지는별도로게임시간정지. Director의Log Wave Metrics를켜30초지표와최대활성130이하를확인한다.
- 사용자 확인3: Enemy Spawn System의Settings에서시도예산·XP·체크포인트/배율/상한을조정한다(미정HP/DPS/보상추가없음). 정상18분에는타이머18:00/새일반생성중단/남은적과보석유지·임의승리전환없음. 오류시Console첫오류, Director의Pool Provider/Player/Camera/Spawner Template/Minutes적종류/Settings유효성, SceneEnemyPool활성, XP프리팹/IPooledExperiencePickup, PlayerData/슬라이더/팝업연결을확인한다. 색설정은DNA(EXP) Experience Colors에서변경한다.
- 다음 우선순위: 원본씬수동통합확인 → 실측130상한빈도·처치율/회수율 → 체크포인트레벨·100도달시각 → FPS/GC와기기. 기존전투표43/46불일치도해결대상이나 이번에임의데이터보충은하지않았다. 완료한성장/카드/색상/풀/시계/보정 구현을처음부터반복하지않는다.

## 2026-11-05 경험치 보석 색상 구간 추가

- 사용자 요청: 경험치량에 따라 보석 색을 구분하고, 임시 색/구간은 Codex가 정하되 이후 변경 가능하게 한다. 실제 시작 상태 `feature/player-growth-design` / `60fd1a4`, 작업 트리 깨끗함. 앞선 성장 구현은 사용자가 커밋한 상태이며 다시 만들지 않았다. 이번 커밋/PR 없음.
- 기존 ExperiencePickup에 `experienceColors` 구간 배열과 선택적 `pickupRenderer` 참조를 추가했다. 기본 구간은 0~3 미만 파랑 `#4DA6FF`, 3~4 미만 초록 `#52D681`, 4~6 미만 노랑 `#FFD45C`, 6~7 미만 보라 `#B58CFF`, 7~9 미만 주황 `#FF9E4A`, 9 이상 분홍 `#FF5E7E`. 현재 프리팹의1XP도 파랑이다. 수치/색은 임시 설정값이며 스킬 등급과 별개다.
- `RawExperience`와 `SetExperienceAmount(float)`를 추가했다. 값 주입과 동시에 색이 갱신되며 음수/NaN/무한값은 거절한다. 기존 Initialize(Transform)과 OnEnable도 현재 경험치량으로 색을 갱신한다. 기존 experienceAmount/attractionSpeed 필드·회수·끌림 동작과 IExperiencePickup 시그니처는 보존했다. 생성시각별 rawXP 주입·풀링/재사용 획득상태 초기화는 아직 다음 단계다.
- 색은 현재 경험치량 이하인 최소값 중 가장 큰 구간을 사용한다. 배열 순서는 무관하고 중복 최소값은 앞 항목 우선이다. null/잘못된 최소값은 건너뛰며 유효 구간이 없으면 tint흰색으로 원본을 표시한다. renderer는 지정 참조→자신→자식 순으로 찾는다. 기존 SpriteRenderer.color만 변경하고 공유 머티리얼·텍스처·셰이더를 만들거나 수정하지 않는다. 원본 DNA가 노랑/초록 그림이므로 화면색은 설정 tint와 원본색/명암이 섞인 결과다.
- 수정: ExperiencePickup.cs, 기존 RunUnity.ps1/검증README. 신규: `tools/PlayerExperienceValidation/Unity/ExperiencePickupColorTests.cs`, `docs/superpowers/plans/2026-11-05-experience-pickup-color.md`. 원본 씬·프리팹·기존 meta/GUID·ProjectSettings·Packages·xlsx·JSON 변경 없음.
- 검증: 색상 기능 구현 전 격리 Unity31개 중 기존15통과/신규16실패(기능 부재). 구현 후 **31/31 통과·실패/생략0·종료0**. 기본/경계/상한초과 색, Inspector 구간 변경/재정렬, 빈 배열, 잘못된 양 거절, Initialize/재활성 외형 복원, 자식 renderer/renderer 누락을 검사했다. 기존 카드/성장 UI15개 포함이며 실제 SpriteRenderer 색 속성으로 검증했다. 결과 `.utmp/GrowthUnity/color-green.xml`/`.log`는 생성물이다. 해당 사본 ExperiencePickup 원본 해시 일치를 확인한다.
- 독립 성장 **17/17 통과**. `RunCompile.ps1`으로 런타임/에디터 컴파일 각각 종료0, 기존 Player.ParryCamera.cs CS0252 경고1개 유지. `git diff --check` 통과. 전투 표8/17(기존9실패)·장착4/4는 앞선 세션 결과이며 이번 색상 작업에서는 해당 두 도구를 재실행하지 않았다.
- 직접 수정/확인: Play 종료 → Project > Assets/1.Prefabs/DNA(EXP) 프리팹 열기 → ExperiencePickup > `경험치별 색상` > Experience Colors 배열의 Minimum Experience/Color 수정 → 컴포넌트 메뉴 `외형/경험치 색상 미리보기`. Experience Amount를2/3/4/6/7/9로 바꾸고 메뉴를 다시 실행하면 구간별 tint가 달라져야 한다. Inspector를 바꾼 직후 자동 미리보기하는 기능은 없으며 메뉴 또는 재활성/Play 시작 때 적용한다. 임시 경험치 변경은 테스트 후 원래 값으로 돌린다. 색을 저장하려면 프리팹의 색상표 변경을 저장한다.
- 플레이 확인: Tools > Play From Title 해제 → MainTestScene Play → 적 처치 → 떨어진 현재1XP DNA의 색 구분 및 회수/기존 EXP 증가 확인. 모든 보석의 양은 아직 기존 프리팹 값이므로 시간 경과만으로 다른 색이 생기지는 않는다. 보석 풀링/시각별rawXP 연결 후 구간별 실제 드롭을 확인한다. 이상 시 Console 첫 오류, 경험치량·Minimum Experience·Color의 알파, Pickup Renderer, SpriteRenderer/머티리얼 색 지원·씬/프리팹 Overrides를 확인한다.
- 검증 한계: 실제 게임 화면/폰트·터치·머티리얼의 최종 렌더링·실제 보석 물리 회수/운영 카탈로그/Android/기기는 이번에 검증하지 않았다. 색 테스트는 실제 SpriteRenderer 속성 검사이며 시각 검증으로 설명하지 않는다. 다음 우선순위는 기존과 같이 3단계 처치→보석→회수다.

## 2026-11-05 레벨·XP 계산과 카드 자동 연결·상태창 레벨 표시

- 사용자 승인: 요구 XP만 차감하고 초과분 이월. 이번에는 18분 명세의 첫 두 단계(계산/기존 카드 자동 연결)와 추가 요청인 스탯 제목 오른쪽 검정색 `Lv.1` 표시를 구현했다. 시작 실제 상태는 `feature/player-growth-design` / `5d34dad`, 작업 트리 깨끗함. 브랜치 전환·커밋·PR은 하지 않았다.
- 읽은 자료: NextCodex-LevelSpawnXP, Handoff, CoreInitialization, ResourceLoading, 기존 카드 계획, Markdown 명세 전체와 루트 ImplementationSpec DOCX 텍스트. 두 명세의 핵심 규칙 차이 없음. 아래 11월4일의 “성장 런타임 미구현”은 당시 기록이며 이번 첫 두 단계에는 더 이상 해당하지 않는다.
- 계산: `PlayerExperienceSettings`가 Inspector에서 조정 가능한 정수 공식 계수를, `PlayerExperienceProgress`가 Lv1~100·잔여 XP·선택 대기를 소유한다. 새 전역 매니저나 asmdef 없음. 기본 Lv1 요구13, Lv2 요구15, 1→100 합33,033. 15XP를 얻으면 Lv2/잔여2, 30XP면 Lv3/잔여2/선택2회. 최대 레벨에서는 추가 선택 없이 남는 XP를 보존한다. 요구량0에서 EXP Slider는 기존 표시 규칙대로0이다. 최대 레벨 보상은 추가하지 않았다.
- PlayerData: AddEXP/SetEXP/EXPChanged와 기존 직렬화 필드명을 보존했다. CurrentLevel/PendingLevelUps/LevelChanged/TryCompleteLevelUp을 추가했다. 실제 요구량은 공식이 소유하므로 `maxEXP` Inspector 구값은 시작 시 요구13으로 갱신된다. `SetEXP(current, maximum)`의 maximum은 유효성 검사만 유지하는 호환 인자이며 요구량을 덮어쓰지 않는다. current는 현재 레벨 XP 지정이며 초과 시 정상 성장한다. 기존 호출 검색에서 외부 런타임 호출은 없었다. InitEXP는 Lv1/0XP/선택0으로 초기화한다. 소수 AddEXP 호출 호환은 유지하며 후속 +25% 보정은 아직 연결하지 않았다.
- 카드: CombatPopupController가 같은 씬 PlayerData에 구독하고 XP 획득 후 자동으로 기존 ShowLevelUp을 연다. 대기 선택마다 기존 약공격 추첨·보유 등록·보유 제외·미장착 정책을 사용한다. 카드 소진/가득 참 확인도1건 완료다. 같은 창에서 다음 프레임에 선택지를 교체해 같은 프레임 중복 클릭/확인과 중간 전투 재개를 막았다. 자동 선택은 일반 닫기 버튼으로 건너뛸 수 없다. 수동 미리보기는 대기 선택을 소비하지 않는다.
- 수명: 컨트롤러 비활성은 구독/코루틴/창을 정리하고 대기는 PlayerData에 남겨 재활성 때 재개한다. 사망/승패 종료는 대기를 취소하고 전투 정지를 복원하지 않는다. 비활성 중 승패 후 재활성 시에도 대기를 정리한다. 완료창 위에 일시정지창이 있는 경우 완료창을 비활성화해 기존 UIManager의 지연 스택 정리를 이용하며 나머지 창의 정지는 유지한다. 보스전/진행 시간 규칙은 변경하지 않았다.
- 표시: PlayerStatusPanel의 기존 스탯 제목 영역을 나눠 오른쪽에 검정색 `Lv.{현재레벨}`을 추가했다. 기존 EXPChanged 경로로 갱신하며 씬/프리팹을 재저장하지 않았다. 기존 meta/GUID·Project Settings·패키지·xlsx·JSON 변경 없음. 새 C# 두 파일에만 새 meta를 추가했다.
- 검증 도구: `tools/PlayerExperienceValidation/Run.ps1`, `RunUnity.ps1`, `RunCompile.ps1`, README와 검증 소스를 추가했다. 원본 Assets/Tests/asmdef는 복원하지 않았다. 구현 전 성장 검증14개 중13개 실패(레벨/요구량/선택 기능 부재), 구현 후 최종 독립17/17 통과. 장착 도구4/4 통과.
- Unity: `.utmp/GrowthUnity` 격리 프로젝트에서 Unity6000.5.0f1 PlayMode 실행. 검증 경계의 Canvas null비교/SetGuard 누락을 수정한 뒤 기능 구현 전9/9실패→구현 후9/9통과. 추가 중첩 사례12개 중1실패→수정 후12/12. 추가 수명 사례15개 중1실패(비활성 중 승리 후 대기 잔존)→순서 수정 후 **최종15/15 통과, 실패/생략0, 종료0**. 실제 PlayerView EXP Slider 이월비율, 실제 UIManager/카드 패널의 자동 열기·획득·연속 선택·중복 클릭/확인·소진/가득 참·중첩 양방향·비활성 재개·사망/승패·초기화·재부모화 팝업 Destroy·검정색 레벨 텍스트 갱신을 확인했다. 사본에 복사한 관련 실제 런타임 소스는 원본과 해시를 비교한다. 결과 `.utmp/GrowthUnity/final-lifecycle.xml`/`.log`는 생성물이다.
- 컴파일: Unity 설치본 Roslyn으로 현재 원본 소스의 Assembly-CSharp와 Editor 각각 종료0. 새 성장 소스를 포함하고 Editor는 이번 런타임 ref DLL을 참조한다. 출력은 `.utmp/PlayerExperience/Compile`로 격리하여 Library DLL을 덮어쓰지 않았다. 기존 Player.ParryCamera.cs CS0252 경고1개가 남는다. `git diff --check` 통과. 독립 리뷰에서 중요 추가 발견 없음; 이후 수명 검증을 보강했다.
- 기존 데이터 실패: CombatSkillTable 도구는 **8/17 통과·9실패**로 인수인계에 기록된 43개/기준46개 불일치가 그대로다. 이번에 엑셀·JSON을 재출력/보충하지 않았다. 실패 항목은 가득 참 획득 fixture, 설명 토큰, 약공격 수, 재생, 강공격, 빈 자원, 범위 분리, inline문자열, JSON 비교다. 이 실패를 새 성장 테스트 통과와 혼동하지 않는다.
- 한계: Unity 사본은 Player 전투/입력·GameManager 승패 판정·방어 VFX·리소스/사운드·UI_Base 바인딩을 경계로 대체했다. 실제 GameManager.LateUpdate/Player 입력 Submit·터치, 실제 씬 언로드·화면 해상도/폰트 시각 확인, 운영 카탈로그/번들, Android/기기는 미검증. 객체 Destroy 검사를 실제 씬 전환 전체 검사로 설명하지 않는다.
- 직접 확인1: Tools > Play From Title 해제 → MainTestScene Play → CombatUI의 CombatPopupController 메뉴 `테스트/경험치 13 획득`. 새 판에서 Lv2/잔여XP0으로 카드가 자동으로 열려야 한다. 카드 본문 선택 → 창 닫힘/전투 재개 → 일시정지 → 스탯 오른쪽 검정색 `Lv.2` 및 보유 스킬 등록 확인. 새 스킬은 자동 장착되지 않으며 클릭 장착 후 N_Attack/Enter로 사용한다.
- 직접 확인2: Play를 재시작하고 같은 메뉴 `테스트/경험치 30 획득 (연속 레벨업)` → Lv3/잔여XP2/요구17, 두 번 선택해야 한다. 첫 선택 뒤 전투가 재개되면 안 되고 마지막 선택 뒤 재개되어야 한다. 보유창을 채운 뒤 같은 메뉴로 가득 참 확인의 연속 처리도 확인한다. `테스트/카드 소진 안내`는 기존 수동 표시 확인용이다. 실제 보석은 현재 Inspector 경험치량이 양수인 기존 보석으로 회수→자동 표시를 확인한다(시각별 rawXP/풀링은 다음 단계).
- 오류 확인: Console 첫 오류 전체, CombatPopupController의 Status Player/두 Popup/ContentRoot/버튼과 PlayerData 연결, Player의 EXP Slider, 보석 experienceAmount 양수 여부를 확인한다. 레벨 글씨는 가로가 좁은 해상도와 Lv100까지 잘리는지 직접 확인한다. 스킬 후보 이상은 기존 엑셀/JSON 불일치와 Skill_Rarity 설정도 확인한다.
- 다음 우선순위: 실제 씬 수동 확인 후 **3단계 처치→보석→회수(생성 시 rawXP 스냅샷/기존 Managers.Pool/획득1회/재사용 초기화)**. 이어 단일 진행 시계·30초 스폰 예산·18분 일반스폰 중단·성장 보정/소수carry·관측을 진행한다. 첫 두 단계와 카드 UI/획득을 다시 만들지 않는다. 설계/실행 기록은 `docs/superpowers/plans/2026-11-05-player-experience.md`.

## 2026-11-05 Player·Boss Capsule Collider 2D 교체 호환성

- 요청: 사용자가 Player·Boss의 Box를 Capsule로 교체하기 전 호환성을 확인하고 장애 코드 수정. 실제 콜라이더 크기·방향·씬·프리팹 교체는 하지 않았다. 시작 상태 `main` / `9d740cc`, 직전 EnemyMvp·ZombieHound Trigger 및 문서 변경을 모두 보존했다.
- 확인/수정: BossController·HordeLordBoss가 요구하는 EnemyFollow가 BoxCollider2D를 강제하고 있었다. Capsule을 먼저 붙여도 EnemyFollow 추가 시 Box가 자동 추가되는 현상을 Unity에서 재현했다. EnemyFollow의 RequireComponent에서 Box만 제거하고 Rigidbody2D 요구는 유지했다. 기존 일반 적의 Box Trigger·Circle 몸체는 그대로 유지된다. 새 적을 구성할 때는 몸체용 비 Trigger Collider2D를 직접 붙여야 한다.
- 경로 조사: PlayerMovement의 일반 이동·대시·밀림과 EnemyFollow/Boss 이동은 CollisionMovement2D의 Collider2D.Cast/Distance를 사용한다. Boss 공격·Player 피격/패링·투사체·EnemyHealth도 몸체의 Box 타입을 요구하지 않는다. LightSkillFx의 Circle 참조는 스킬 이펙트 자체 것으로 이번 몸체 교체 대상이 아니다.
- 회귀 검증 소스: `Assets/Tests/EnemyPhysics/CapsuleColliderCompatibilityTests.cs`(meta 포함). 별도 최소 Unity 6000.5.0f1 프로젝트에서 원본 EnemyFollow·CollisionMovement2D를 복사하고 런타임/테스트 asmdef를 사본에만 생성해 EditMode 실행. 검증 사본의 최초 테스트 구성 오류(Editor 전용 어셈블리에 런타임 컴포넌트를 넣음)를 고친 뒤 수정 전 4/6 통과·2 실패(Box 자동 추가), 수정 후 6/6 통과·실패/생략 0. 세로/가로 Capsule 벽 차단·이탈, Trigger 장애물 통과, Capsule EnemyFollow 이동, 불필요한 Box 부재, 기존 Circle+Box Trigger 이동을 확인했다. 검증한 두 런타임 파일의 SHA-256이 원본과 일치한다. 최종 사본 C# 오류·경고 0, 종료 코드 0. 원본 테스트 asmdef/런타임 어셈블리는 변경하지 않았다.
- 결과 파일은 `.utmp/CapsuleValidation/green.xml`·`green.log`(생성물/Git 제외). 원본 프로젝트 전체 컴파일·전체 테스트·실제 Player/Boss 애니메이션/패링·씬 플레이·Android/기기는 이번에 검증하지 않았다. 최소 프로젝트 결과를 전체 게임 검증으로 해석하지 않는다.
- 사용자 교체 순서: Play 종료 → 컴파일 완료 → 기존 Box의 Size·Offset·Material·레이어 설정 기록 → 같은 Rigidbody2D가 있는 Player/Boss 루트에 Capsule Collider 2D 추가 → Is Trigger 끄기 → 크기·오프셋·방향 설정 → 몸체 Box 제거. Boss에 별도 Circle Trigger가 있으면 보존한다. 기존 Rigidbody2D도 보존한다. CollisionMovement2D와 EnemyHealth가 초기화 때 콜라이더를 캐시하므로 실행 도중 교체하지 않는다. 보스는 기본 프리팹뿐 아니라 씬 인스턴스의 Overrides도 확인한다.
- 직접 검증: Tools > Play From Title 해제 → MainTestScene Play → Player 이동·벽/보스와 접촉·대시 → 보스 등장 후 추적·돌진·할퀴기·E 패링 → 스킬 피격·처치/재스폰 확인. 정상은 몸체 통과 없이 이동하고 피해/패링/사망 처리가 유지되는 것. Capsule의 둥근 끝 때문에 Box와 모서리 접촉 위치는 달라질 수 있다. 몸체를 크게 늘리면 중심 거리 기반 보스 공격 거리 밖에서 막힐 수 있으므로 기존 Size·Offset 기준부터 조정한다. 이상 시 Console 첫 오류, 중복 비 Trigger 몸체, Capsule Is Trigger/활성 상태, Direction·Size·Offset, 레이어 충돌과 Overrides를 확인한다.
- 다음 작업: 사용자가 실제 Capsule 크기/방향으로 교체한 뒤 위 플레이 검증. 기존 데이터 표 불일치 등 구현 우선순위는 유지한다.

## 2026-11-05 Box 감지·Circle 몸체 역할 적용

- 사용자 요청에 따라 `Assets/1.Prefabs/EnemyMvp.prefab`·`ZombieHound.prefab`의 BoxCollider2D만 `m_IsTrigger: 1`로 변경했다. CircleCollider2D는 `m_IsTrigger: 0` 유지. 크기·오프셋·GUID·파일 ID·meta·씬·런타임 코드는 변경하지 않았다. 직전 조사 문서 변경을 보존했다. 시작 상태는 `main` / `9d740cc`다.
- 기존 CollisionMovement2D가 Trigger를 이동 검사에서 제외하므로 Circle이 몸체 충돌을 담당한다. EnemyContactDamage는 기존 Trigger/Collision Stay 경로와 공통 피해 간격을 유지한다. 기존 공격 코드는 Collider 타입을 한정하지 않아 Box 외에 Circle도 피격 검색 대상이 된다. Box만 피격 대상으로 강제하는 변경은 하지 않았다. `docs/EnemyMvp.md`의 역할 설명도 현재 설정으로 수정했다.
- 검증: 두 프리팹의 Box Trigger/Circle 비 Trigger·활성 상태 정적 확인, 프리팹 diff가 각 Is Trigger 한 줄뿐임을 확인. Assets/9.Scenes의 m_IsTrigger 프리팹 오버라이드 검색 0건. Unity 테스트 0개, 컴파일·에디터 임포트·Play 동작 미검증. 신규 테스트 코드 없이 설정을 직접 검사했다.
- 직접 확인: Unity 임포트 완료 → Project > Assets/1.Prefabs > 각 프리팹 더블클릭 → Box Collider 2D의 Is Trigger 켜짐·Circle은 꺼짐 확인. Tools > Play From Title 해제 → MainTestScene Play → EnemyMvp에 접근해 몸체 통과 방지·접촉 피해·공격 피격 확인. ZombieHound는 테스트 씬에 배치해 같은 순서로 확인한다. 플레이어 쪽 무적/피해 간격도 있으므로 최종 HP 변화 주기를 적의 0.5초 설정만으로 판단하지 않는다. 오류 시 Console 첫 오류·씬 인스턴스 Overrides·콜라이더 활성 상태·플레이어 피해 수신 설정을 확인한다.
- 남은 작업: 위 실제 플레이 검증. 기존 구현 우선순위·데이터 표 불일치 후속 작업은 유지한다. 아래 조사 섹션의 “둘 다 비 Trigger”는 적용 전 상태 기록이다.

## 2026-11-05 EnemyMvp·ZombieHound 이중 콜라이더 조사

- 시작 상태: `main` / `9d740cc`, 작업 트리 깨끗함. 조사만 요청받아 코드·프리팹·씬은 변경하지 않았다.
- 원래 역할은 CircleCollider2D의 공격/접촉 감지 Trigger와 BoxCollider2D의 몸체 충돌 분리다(`docs/EnemyMvp.md:19`, 최초 프리팹 커밋 `d20210e`). 그러나 `803dac7`에서 EnemyMvp 원형의 Is Trigger가 1→0으로 변경됐고, ZombieHound는 최초 추가 `a94be70`부터 두 콜라이더가 모두 비 Trigger다. 변경 이유를 역할 재설계로 확정할 근거는 없다.
- 현재 EnemyMvp는 박스 0.16×0.16·원 반지름 0.13, ZombieHound는 박스 0.32×0.32·원 반지름 0.16이며 둘 다 같은 루트, 오프셋 0, 활성 상태다. EnemyFollow는 BoxCollider2D를 RequireComponent로 요구하고 CollisionMovement2D는 모든 비 Trigger 콜라이더를 이동 검사에 사용한다. EnemyContactDamage는 Trigger/Collision Stay 모두 처리하며 공통 nextDamageTime을 사용한다. 현재는 두 모양 모두 몸체 충돌·접촉 판정에 참여하는 구조로, 문서의 역할 분리와 다르다.
- 검증: 프리팹 YAML·관련 코드·Git 이력 정적 조사. 이번 Unity 실행/컴파일/자동 테스트 0개. 다음 변경은 요청 시 현재 이동·접촉·피격 판정을 검증한 뒤 결정한다. 기존 데이터 표 불일치 등 다음 구현 우선순위는 그대로다.
- 직접 확인: Project > Assets/1.Prefabs > 각 프리팹 더블클릭 > 루트 Inspector의 Circle/Box Collider 2D 확인. 현재 정상 관찰값은 둘 다 활성·Is Trigger 해제이며 크기는 위와 같다. 씬 인스턴스가 다르면 Inspector의 Overrides와 Console 첫 오류를 확인한다. 조사 결과는 실제 Play 동작 검증을 대신하지 않는다.

## 2026-11-05 main에 보스·스킬 표 브랜치 병합

- 시작: `main` / `6d42f15`, 작업 트리 깨끗함. `git fetch origin` 후 origin/main과 일치 확인. 요청한 원격 끝점은 BossBeastZombie `d44c94c`, feature/skill-data-table `3c1c3d4`다. 원격 push와 브랜치 삭제는 하지 않는다.
- 보스 병합: `f60b46b`. main의 할퀴기·돌진 VFX를 보존하고 보스 브랜치의 공격 애니메이션 중단/종료 복구·추적 복귀·돌진 애니메이션과 패링 히트스톱/밀림/카메라 연출을 함께 반영했다. GiungTestScene의 main 최신 객체들을 보존하면서 폐기 BossParry 참조만 제거했다. main에서 삭제한 _Recovery/0.unity와 0 (1).unity는 삭제를 유지한다.
- 스킬 병합 충돌: 데이터 표 기반 TryUseLightSkill 경로와 main의 강공격 중 입력 방지를 함께 유지했다. MainTestScene의 보스 콜라이더 크기/오프셋과 스킬 브랜치의 타일링 속성을 모두 보존했다. 보스 등장 시간은 두 브랜치의 서로 다른 테스트 값(1초/60초) 대신 작업 전 main의 30초를 유지했다. 이는 게임 정식 기획 수치 확정이 아니다. 양쪽 인수인계의 고유 제목 섹션을 보존했다.
- 데이터 검증: 장착 모델 도구 4/4 통과. 스킬 표 도구는 현재 main 엑셀에서 8/17 통과·9 실패(기준 46개 대비 실제 43개 및 검증 대상 ID 누락/JSON 불일치). 동일한 병합 검증 실행 파일에 feature/skill-data-table 원본 엑셀·JSON을 입력하면 17/17 통과. 현재 main의 SkillDatatable.xlsx를 덮어쓰지 않았다. 다음 작업은 현재 엑셀의 의도한 스킬 목록과 생성 JSON/검증 기준을 맞추는 것이다. 실패를 숨기기 위한 재출력이나 데이터 보충은 하지 않았다.
- 정적 검증: 충돌 표시 및 폐기 BossParry 타입/GUID 잔존 0건. MainTestScene 233개·GiungTestScene 233개·BossMvp 13개 YAML 객체 ID 중복 0건. 코드·문서 whitespace 검사 통과(빈 YAML 값의 Unity 생성 공백은 보존; 전체 기본 diff --check에는 유입 브랜치의 해당 공백 경고가 있다).
- Unity 검증: 별도 짧은 경로의 사본에서 Unity 6000.5.0f1 C# 컴파일 성공. 원본 프로젝트는 Unity로 열거나 저장하지 않았다. 사본에만 테스트 asmdef 두 개와 PlayFromTitle 배치 가드를 넣었다. 기존 TouchGizmoOverlay.cs CS0618 및 유입 Player.ParryCamera.cs CS0252 경고는 남아 있다. PlayMode 결과는 아래 최종 검증 항목을 참조한다.
- 최종 PlayMode: 73/73 통과, 실패 0/생략 0, 약 9.36초. 첫 실행 72/73의 실패는 LightSkillCastTests가 미장착 자동 발사를 기대하던 구동작 테스트였다. feature 브랜치의 명시적 장착 정책을 확인한 뒤 이 테스트를 미장착 거절/MP 보존 → 장착 발사/표 MP 소비/입력 잠금 해제 → 장착 해제 후 거절/MP 보존 순서로 갱신했다. 런타임 동작은 테스트에 맞춰 되돌리지 않았다. 최종 사본 코드·테스트 해시 일치 확인. 자료는 `C:/tmp/sbs-merge-20261105/final.xml`·`final.log`(생성물, Git 제외)다. 데이터 도구의 9개 실패는 여전히 남아 있으며 이 PlayMode 통과와 별개다.
- 직접 확인: Unity 임포트 완료 → Console 첫 오류 확인 → Tools > Play From Title 해제 → MainTestScene Play → 일시정지에서 보유 약공격을 장착하고 복귀 → N_Attack/Enter 시 장착 스킬 발사·MP 차감 확인 → 레벨업 카드 선택 후 보유 등록 확인 → 30초 보스 등장 후 돌진/할퀴기·E 패링과 카메라 복귀 확인. 공격 없이 E만 누르면 성공 연출이 없어야 한다. 오류 시 Console 첫 오류, Player 입력 에셋·MP·장착 상태, Boss.controller 연결과 스킬 JSON/엑셀 불일치를 확인한다.
- 남은 검증: 원본 씬 실제 UI/터치·그래픽 확인, 운영 카탈로그·번들, Android 빌드/기기는 미검증이다. 브랜치 이력의 과거 테스트 수는 이번 결과로 재사용하지 않는다.
## 2026-11-04 다음 Codex용 18분 성장·스폰 명세 인수인계

- 사용자 요청은 시간이 부족하므로 다음 Codex에게 넘길 문서 작성이다. [NextCodex-LevelSpawnXP.md](NextCodex-LevelSpawnXP.md)에 원본 명세 위치, 승인된 카드/슬롯 동작, 실제 코드 연결 지점, 단계별 권장 작업, 시간/보스·다중 선택·어셈블리 주의점, 검증 기준과 다음 채팅 시작 문구를 정리했다.
- 실제 상태 확인: 브랜치 `feature/Player-Growth-Design`, HEAD `521ef10` (`레벨 업 패널에서 스킬 선택, 획득`). 시작 시 미추적 원본 Markdown 명세와 루트 DOCX를 보존했다. 다음 세션에서는 Git 상태를 다시 확인한다.
- 문서 작성 종료 시 PowerPoint 잠금 파일 `~$씬 별 UI.pptx`가 Git에서 D 상태로 관찰됐다. 이번 작업의 파일 조작 대상은 인수인계 문서 두 개뿐이며 잠금 파일 상태는 그대로 보존한다.
- 원본 `docs/VampireSurvivor_18min_LevelSpawnXP_Codex_Spec_v0.1.md`를 전부 읽고 일부 기존 코드를 조사했다. 요구 XP 총33,033·스폰 목표8,100·가정상 획득XP38,762.55는 직접 산술 검산으로 일치했다. 루트 DOCX 비교는 수행하지 않았다.
- 이번 변경은 인수인계 Markdown만이다. 18분 명세 런타임 구현·자동 테스트·컴파일·Unity 플레이는 이번 문서 작업에서 실행하지 않았다. 기존 검증17/17·4/4는 과거 구현 결과이며 새 검증으로 재사용하지 않는다. 커밋·PR 없음.
- 다음 우선순위: 사용자가 재개하면 인수인계와 원본 명세를 읽고 레벨/XP 계산→기존 카드 자동 연결부터 진행한다. 현재 별도인 보스/스폰 시간을 조사해 단일 시간 권위를 정하되 기존 보스전 진행 정지와 전투 정지를 구분한다.

## 2026-11-04 레벨업 카드 선택 획득·후보 제외·소진 안내

- 시작 상태: `feature/Player-Growth-Design`, HEAD `3c1e8e7` 위의 직전 가중 추첨 미커밋 변경과 사용자 PowerPoint 잠금 파일을 보존했다. 사용자 승인: 선택한 약공격은 일시정지 보유창에 등록하고 보유 스킬은 추첨에서 제외한다. 후보가 없으면 제목 `카드 없음`, 내용 `카드가 소진되었습니다.`로 임시 표시한다. 슬롯 가득 참은 별도 질문에 ‘가득 참 안내 후 확인으로 종료’를 선택했다.
- 완료: `LevelUpSkillReward.TryAcquire`가 표의 ID/이름/설명/아이콘 키를 기존 Data.SkillData 보유 항목으로 등록한다. `PlayerLoadout.TryAddAttackSkill`의 분류·중복·빈 슬롯 제한과 Changed 알림을 사용한다. 자동 장착은 하지 않으며, 일시정지 창에서 새 보유 약공격을 클릭해 Light 버튼에 장착할 수 있다. 표에 없는 패시브 주기/피해·애니메이션 설정은 만들지 않았고 액티브 실행은 기존 ID 기반 CombatSkillTable 경로를 사용한다.
- 완료: 팝업을 새로 열 때 현재 보유 공격 스킬 ID 집합을 추첨기의 제외 인자로 전달한다. 이후에도 소유 중인 스킬은 나오지 않는다. 후보가 1~2개면 있는 만큼 표시한다. 후보 0개는 `카드 없음 / 카드가 소진되었습니다.` 안내와 확인을 표시하며, 확인 시 기존 CompleteLevelUp으로 닫고 전투를 복원한다. 실제 수치 대체 보상은 지급하지 않는다.
- 완료: 슬롯이 가득 차면 `스킬 슬롯 가득 참 / 공격 스킬 슬롯이 가득 찼습니다.` 안내와 확인을 표시한다. 표시 중 슬롯이 차는 경우에도 기존 항목을 덮어쓰지 않고 같은 안내를 표시한다. 성공한 선택만 즉시 보유 등록 후 닫는다. 중복 선택/확인은 뷰의 가드로 한 번만 처리한다. 선택 중 이미 보유된 항목 등 등록 실패는 실패 안내 후 확인으로 종료한다.
- 검증: 신규 획득·가득 참·제외/소진 검증 3개는 구현 전 부재로 실패했고, 구현 후 통과했다. 추가 통합 검증은 실제 표에서 추첨→획득→보유 ID 제외→다음 추첨→Light 장착까지 실행했다. `tools/CombatSkillTableValidation/Run.ps1` 17/17, 기존 `tools/PlayerLoadoutValidation/Run.ps1` 4/4 통과. Unity 6000.5.0f1 설치본 Roslyn으로 신규 소스를 포함해 Assembly-CSharp와 Assembly-CSharp-Editor 각각 종료 코드 0, C# 오류·경고 0. 출력은 `.utmp/LevelUpAcquisition`으로 격리했다. `git diff --check` 통과.
- 검증 한계: 실행한 Unity 테스트 0개. 실제 에디터 임포트·카드 클릭·일시정지 표시·확인 버튼·겹친 팝업·Android/기기는 미확인이다. 씬·프리팹·기존 meta·Project Settings·xlsx·패키지를 변경하지 않았다. Assets/Tests/asmdef를 복원하지 않았다.
- 독립 리뷰: 선택 중복, 획득 실패, 정지/복원 연결, 후보 제외, 안내 확인, 기존 명시적 선택지 오버로드를 검토했으며 중요 지적 없음. 화면·입력 실행 검증을 대신하지 않는다.
- 사용자 직접 확인: MainTestScene/GiungTestScene에서 Play From Title 끄고 Play → CombatUI 선택 → CombatPopupController 컴포넌트 메뉴 `테스트/레벨업 팝업 열기` → 약공격 카드 본문 클릭. 팝업이 닫히고 전투가 재개되어야 한다. 일시정지에서 선택한 스킬이 빈 보유 칸에 나타나야 하며 클릭 장착 후 N_Attack/Enter로 해당 약공격을 사용할 수 있어야 한다. 다시 레벨업 팝업을 열면 기존 보유·선택 획득 스킬은 제외되어야 한다. 등록을 반복해 기본 6칸이 차면 가득 참 안내와 확인을 확인한다.
- 소진 안내 직접 확인: 재생 중 레벨업 창을 닫은 상태에서 같은 컴포넌트 메뉴 `테스트/카드 소진 안내` → 정확한 제목/내용 확인 → 확인 버튼으로 전투 복원. 이 메뉴는 안내 화면만 미리 보는 기능이다. 실제 후보 0개 반환은 독립 테스트로 검증했으며 현재 원본 표는 빈 슬롯보다 스킬 수가 많아 보통 소진 전 슬롯 가득 참 안내가 먼저 뜬다.
- 오류 확인: Console 첫 오류, Controller의 Status Player 또는 같은 씬 Player/PlayerData, 현재 보유 슬롯 수를 확인한다. 등록했는데 버튼이 발동하지 않으면 일시정지에서 장착 여부·MP·CombatSkillTable JSON을 확인한다. 카드 없음이 예상보다 일찍 뜨면 Skill_Rarity 양수 가중치와 후보의 보유 여부를 확인하고 표 변환 후 Play를 다시 시작한다.
- 다음 작업: 실제 Unity에서 선택→일시정지 등록→장착→발동 및 반복 열기를 확인한다. 실제 EXP/레벨업 발생 이벤트, 수치 대체 보상, 강공격 구현은 아직 별도다. 현재 보유 항목을 제거하면 다시 후보가 될 수 있으며 영구 획득 이력은 추가하지 않았다.

## 2026-11-04 약공격 레벨업 카드 가중 추첨

- 시작 상태: 실제 브랜치 `feature/Player-Growth-Design`, HEAD `3c1e8e7`. 미추적 PowerPoint 잠금 파일은 사용자 생성물이라 그대로 보존했다. 사용자 요청은 SkillDatatable.xlsx/Skill_Rarity 가중치로 스킬을 랜덤 표시이며, 이번에는 약공격만·향후 강공격도 연결하도록 확인했다.
- 완료: 기존 전투 표 변환기에 Skill_Rarity C~G열의 등급 ID·이름·실수 가중치·프레임 키·색을 추가했다. JSON은 기존 46개 스킬 필드/값을 보존하고 등급 7개를 추가했다. 가중치는 60/23/11/4/1.7/0.3/0이며 시너지(Fusion)는 추첨되지 않는다. 엑셀의 Mystic 스킬 표기는 등급표 Mythic으로 매칭한다. 엑셀 원본은 변경하지 않았다. 음수·NaN·무한/비숫자 가중치나 중복 등급은 변환 오류로 처리한다.
- 완료: `LevelUpSkillDraft.Draw`는 먼저 후보가 남은 등급을 가중 추첨하고 그 등급 안에서 스킬을 균등 추첨한다. 동일 묶음의 스킬 ID는 중복되지 않는다. 가중치 0/알 수 없는 등급은 제외하고 후보 부족 시 있는 만큼 반환한다. 기본 호출은 10000 이상 20000 미만의 약공격 최대 3장이다. 범위 인자를 받아 향후 강공격에도 재사용 가능하다.
- 완료: 새 `ShowLevelUp()` 호출은 실제 표의 약공격 이름·등급·색·AF열 툴팁(토큰을 수치로 치환)·AG열 설명을 카드에 표시한다. 고정 예시 3장은 제거했다. 이미 열린 창 재요청/일시정지 복귀는 기존 카드를 유지하며, 완료 후 다시 열 때 새로 추첨한다. 표에 없는 패시브 설명은 만들지 않았다. 아이콘 키가 빈 현재 스킬은 기존 빈 아이콘 자리를 사용한다. 보유 스킬의 재등장·획득·강화 규칙은 이번에 확정하지 않았으며 **현재 기본 무작위 카드 경로는 추첨/조회만 한다. 실제 선택·획득과 레벨업 발생 이벤트는 아직 미연결**이다. 기존 명시적 선택지/콜백 오버로드는 보존했다.
- 검증: 구현 전 신규 4개가 등급/추첨기 부재로 실패하고 기존 7개는 통과했다. 구현 후 `tools/CombatSkillTableValidation/Run.ps1` 전체 13/13 통과(실제 등급 7개·0.3 가중치·색, 등급 우선 경계, 등급 내 균등, 중복/0/미등록/강공격 제외, 후보 소진, Mystic 호환, 설명 토큰, 기존 스킬 모든 필드 대조 포함). `-Export`로 등급 데이터를 생성했고 기존 스킬 숫자 표기까지 보존해 JSON 변경은 등급 추가 51줄이다. 장착 모델 검증도 4/4 재실행 통과.
- 검증: Unity 6000.5.0f1 설치본 Roslyn 및 기존 응답 파일에 신규 소스를 포함해 Assembly-CSharp와 Assembly-CSharp-Editor 각각 종료 코드 0, C# 오류·경고 0. 출력은 `.utmp/WeightedLevelUp`에 격리했다. 독립 코드 리뷰에서 중요 지적 없음. `git diff --check` 통과. 실행한 Unity 테스트 0개. 실제 임포트·Unity 메뉴·팝업 조작·Android/기기는 미검증이다.
- 보존: 씬·프리팹·기존 meta·Project Settings·패키지·xlsx는 변경하지 않았다. 신규 추첨기 C#과 meta만 추가했다. Unity 테스트 asmdef는 복원하지 않았다.
- 사용자 직접 확인: Play 종료 → 엑셀 저장 → Unity `Tools > Parse Combat Skill Table` → Console `전투 스킬 46개와 등급 7개` 확인 → MainTestScene/GiungTestScene에서 Play From Title 끄고 Play → CombatUI의 CombatPopupController 컴포넌트 메뉴 `테스트/레벨업 팝업 열기`. 서로 다른 약공격 카드 3장이 표의 이름·등급·색·설명으로 떠야 한다. 같은 창 열기를 다시 눌러도 카드가 유지되어야 한다. `테스트/레벨업 선택 완료` 후 다시 열기를 여러 번 반복하면 새로운 추첨 결과가 표시될 수 있다(무작위이므로 같은 조합도 가능). 강공격·전략·Fusion은 나오지 않아야 하며 i로 표 설명을 확인한다.
- 오류 확인: Console 첫 오류와 JSON의 rarities 배열 확인. `레벨업에 표시할 약공격이 없습니다`이면 변환 메뉴 재실행 후 Play를 다시 시작한다. 표 수정은 실행 중 캐시를 자동 갱신하지 않으므로 Play 종료→변환→다시 Play 순서로 확인한다. 확률 수치를 몇 번의 육안 추첨 빈도로 판단하지 않는다.
- 다음 작업: 실제 팝업 표시·반복 열기 검증. 실제 레벨업 이벤트·선택 획득/보유 중복/슬롯 가득 참 정책은 별도 연결이 필요하다. 강공격 후보 확장은 이후 사용자 요청 시 같은 추첨기의 ID 범위를 사용한다.

## 2026-11-04 레벨업 패널 참고 이미지 적용

- 시작 상태: 브랜치 `feature/Player-Growth-Design`, HEAD `b55f733`. 직전 약공격 장착 관련 미커밋 변경을 모두 보존했다. 기존 레벨업 프리팹은 제목과 빈 ContentRoot만 있고 레벨업 이벤트/보상 선택은 아직 미연결이다.
- 완료: `LevelUpSelectionPanel`이 기존 레벨업 ContentRoot에 남색 배경, 청록 제목, 가로 3장 카드, common/Uncommon/Rare 테두리색, 아이콘 자리, 이름·등급, 액티브 N·패시브 구획, 설명·하단 문구·정보 버튼을 생성한다. 정보 버튼은 해당 카드에 제공된 텍스트를 상세 창에 표시하고 닫기를 제공한다. 실제 이미지 아이콘은 도안처럼 빈 자리이며 새 그림은 만들지 않았다.
- 완료: `CombatPopupController.ShowLevelUp()`에 생성 경로를 연결했다. `ShowLevelUp(IReadOnlyList<LevelUpCardData>, Action<int>)`로 실제 선택지 최대 3장과 선택 콜백을 공급할 수 있다. 선택 콜백은 한 SetChoices당 한 번 실행되며, 보상 적용과 CompleteLevelUp 호출은 성장 담당자가 소유한다. 인자 없는 호출은 사용자 도안의 불꽃 탄환/피해량 증가/화염 심장을 표시 예시로 보여 준다. 이 예시의 수치·문구는 실제 보상 정의나 전투 수치를 변경하지 않으며 예시 카드를 클릭해도 지급/완료하지 않는다.
- 보존: 기존 UIManager 등록·팝업 수명·Time.timeScale 정지/복원·CompleteLevelUp API를 사용한다. 기존 프리팹 제목만 숨기고 외부 ContentRoot 콘텐츠는 제거하지 않는다. 씬·기존 프리팹·기존 meta·Project Settings·패키지는 변경하지 않았다. 신규 C#과 그 meta만 추가했다.
- 독립 리뷰: 겹친 일시정지창에서 돌아올 때 기존 closeButton=null 레벨업 Focus가 선택을 지우는 문제를 찾아 새 카드 뷰 Focus로 연결했다. 실제 선택 데이터가 있으면 카드, 예시 화면이면 정보 버튼, 상세창이 열려 있으면 닫기 버튼으로 복귀한다. 실제 입력 검증은 남아 있다.
- 검증: Unity 6000.5.0f1 설치본 Roslyn 및 기존 응답 파일에 신규 소스를 포함해 Assembly-CSharp/Assembly-CSharp-Editor 각각 종료 코드 0, 오류·경고 0. 출력은 `.utmp/LevelUpPanel`로 격리했다. 기존 독립 검증은 장착 모델 4/4, 전투 표 7/7 재실행 통과. `git diff --check` 통과. 이번 표시 변경 전용 자동 테스트나 Assets/Tests는 추가하지 않았다. 실행한 Unity 테스트 0개.
- 검증 제한: 열린 MainTestScene Unity 창이 최소화되어 UI 캡처 도구가 `window is minimized`로 연결에 실패했다. 두 번째 에디터를 열지 않았다. 실제 임포트·플레이 화면·한글 줄바꿈·정보 버튼 조작·해상도별 배치·Android/기기는 미확인이다.
- 사용자 직접 확인: Unity 복원 → 컴파일 완료 → MainTestScene/GiungTestScene에서 Play From Title 끄고 Play → Hierarchy의 CombatUI 선택 → Inspector의 CombatPopupController 컴포넌트 메뉴 → `테스트/레벨업 팝업 열기`. 전투가 정지하고 가로 3장 카드와 상단 레벨 업 제목이 보여야 한다. 각 카드 우측 i를 누르면 제공된 설명이 뜨고 닫기로 카드 화면에 복귀해야 한다. 예시 카드 자체는 보상 선택을 완료하지 않는다. 닫기는 컴포넌트 메뉴 `테스트/레벨업 선택 완료`를 사용한다. 전투가 원래 시간 배율로 복원되어야 한다.
- 오류 확인: Console 첫 컴파일 오류, CombatPopupController의 Level Up Popup/ContentRoot 참조를 확인한다. 옛 제목만 보이면 Unity `Assets > Refresh` 후 재생을 다시 시작한다. 카드 내용이 잘리면 Game 뷰 해상도와 실제 화면을 확인한다.
- 다음 작업: 실제 Unity 화면 검증. 레벨업 발생/실제 선택지 추첨·획득·보상 효과는 별도 미구현이며 임의 확정하지 않았다. 향후 실제 성장 시스템에서 데이터와 콜백을 공급한다.

## 2026-11-04 일시정지 창 약공격 장착/해제

- 시작 상태: 실제 브랜치 `feature/Player-Growth-Design`, HEAD `b55f733`, 작업 트리 깨끗함. 사용자는 우선 약공격만 연결하고 향후 강공격은 강공격 버튼에 할당하도록 요청했다.
- 완료: 일시정지 창의 보유 약공격 셀 클릭으로 Light 버튼에 장착하고, 같은 셀을 다시 누르면 해제한다. 다른 약공격을 누르면 교체한다. 장착 셀은 녹색과 `[장착]`으로 표시한다. 빈 칸·잠금 칸·강공격은 클릭 불가다. 강공격 효과는 추가하지 않았고 기존 TryEquip의 Light/Heavy/Tactical 분류 검증을 보존했다.
- 완료: `PlayerLoadout.TryUnequip`은 보유 스킬을 제거하지 않고 버튼 참조만 비운다. 기존 `Changed`로 UI를 갱신하며 팝업을 다시 열어도 클릭 리스너를 중복 등록하지 않는다. 버튼의 `TryUseLightSkill`과 키보드/마우스는 같은 `TryCastLightSkill` 표 경로를 사용한다. 미장착 시 불꽃 탄환 10001로 대체 발사하던 처리를 제거해 입력 시전·MP 차감 없이 종료한다. 기존 공개 콜백과 직렬화 필드는 보존했다. 자동 패시브는 보유 기준 별도 실행이므로 해제 후에도 발사할 수 있다.
- 검증: 새 독립 모델 검증은 구현 전 1/4 통과(해제 API 부재로 3개 실패), 구현 후 4/4 통과. `tools/PlayerLoadoutValidation/Run.ps1`에서 실제 Loadout과 SkillData 코드로 보유 유지·교체·독립 Heavy 할당·잘못된 분류·알림·잠금·제거를 검증한다. 기존 `tools/CombatSkillTableValidation/Run.ps1`도 7/7 통과. Unity 6000.5.0f1 설치본 Roslyn과 기존 응답 파일로 Assembly-CSharp/Assembly-CSharp-Editor 컴파일 각각 종료 코드 0, 오류·경고 0. 출력은 `.utmp/PlayerLoadout`으로 격리해 Library DLL을 덮어쓰지 않았다. `git diff --check` 통과.
- 실행한 Unity 테스트 0개. 실제 에디터 임포트·UI 클릭·플레이·Android 빌드·기기는 확인하지 않았다. 씬·프리팹·meta·Project Settings·패키지는 변경하지 않았다. Assets/Tests와 테스트 asmdef도 복원하지 않았다.
- 사용자 직접 확인: Unity 컴파일 완료 → `MainTestScene` 또는 `GiungTestScene` 열기 → Play From Title 끄기 → Play → 일시정지 → 공격 스킬의 불꽃 탄환 클릭. 녹색 `[장착]` 표시 후 뒤로가기 → `N_Attack` 버튼 또는 Enter를 눌러 불꽃 탄환과 MP 5 소모 확인. 다시 일시정지 → 같은 셀 클릭해 표시 해제 → 복귀 후 같은 입력을 눌렀을 때 추가 액티브 발사·MP 차감이 없어야 한다. 자동 패시브 탄환과 구분한다. 다른 보유 약공격이 있으면 교체 후 해당 효과가 나오는지, 빈/잠금/강공격 칸이 장착되지 않는지 확인한다.
- 오류 확인: Console 첫 컴파일 오류, Player의 `lightAttackButton` 연결, PlayerData의 보유 ID/Light 장착 ID, `Assets/Resources/Data/CombatSkillTable.json` 유무를 확인한다. 표가 없으면 엑셀 저장 후 `Tools > Parse Combat Skill Table` 실행. 이번부터 버튼도 표 비용을 쓰므로 씬의 과거 SkillData.MPCost 10 대신 현재 표의 불꽃 탄환 비용 5가 적용된다.
- 다음 작업: 실제 플레이에서 위 절차 확인. 이후 강공격 구현 시 기존 Heavy 분류와 강공격 버튼/차징 기반을 연결한다. 단계별 배율·시간, 최대 차징 시간 충돌, 취소 MP 정책은 여전히 미정이며 임의 확정하지 않는다.

## 2026-11-04 전투 스킬 효과 데이터 확장

- 시작 상태: `main`, HEAD `1706cda`, 작업 트리 깨끗함. 사용자 요청은 테이블 기반 다음 구현 진행이다. 이번 단계는 기존 엑셀 변환기의 실행 데이터 보완이며 강공격·전략 실제 시전 구현은 후속이다.
- 완료: `CombatSkillRecord`에 대상, 효과 종류, 지속 시간, 상태이상 ID, 슈퍼아머, 넉백/군중제어, 등급, 아이콘·애니메이션·VFX·사운드 키, 설명을 추가했다. `Area_Typetable`의 반경·길이는 Radius·Length로 별도 보존한다. 기존 Range 및 약공격 수치와 해석은 유지한다. 빈 연출 키는 빈 문자열, None 지속 시간은 0, None 슈퍼아머는 false다.
- 완료: 실제 파서에서 inlineStr 문자열과 `/xl/...` 절대 시트 관계 경로도 지원한다. `Assets/Resources/Data/CombatSkillTable.json` 46개(약 21, 강 15, 전략 10)를 다시 생성했다. 엑셀 원본·씬·프리팹·meta·Project Settings·패키지는 변경하지 않았다. 신규 전역 매니저나 런타임 테스트 asmdef도 없다.
- 검증: 확장 전 독립 검증 6개 중 5개가 필드 누락·시트 경로 문제로 실패했고 구현 후 전체 7/7 통과했다. 현재 HEAD의 JSON과 비교해 46개 모든 기존 필드 값 동일. openpyxl 읽기 전용으로 새 효과·대상·연출·설명 값 644개를 실제 엑셀과 별도 대조해 일치했다. Unity 6000.5.0f1 설치본 Roslyn 및 기존 Unity 응답 파일을 사용해 Assembly-CSharp와 Assembly-CSharp-Editor 컴파일 각각 종료 코드 0, 오류·경고 0. 출력은 `.utmp/CombatSkillData`로 격리했고 Library DLL은 덮어쓰지 않았다. `git diff --check` 통과.
- 검증 도구: `tools/CombatSkillTableValidation/Run.ps1`(.NET SDK 9, 외부 NuGet 패키지 없음). 기존 자동 테스트 삭제 결정을 유지해 Assets 밖에서 실제 변환기 코드를 실행한다. `-Export`는 검증 통과 후 JSON을 재생성한다. 콘솔 JSON 직렬화는 System.Text.Json이므로 Unity JsonUtility·AssetDatabase·Resources 동작을 검증한 것은 아니다. 해당 csproj만 `.gitignore` 예외로 추가했다.
- 실행한 Unity 테스트 0개. Unity 메뉴 직접 호출·열린 에디터 임포트·플레이·Android 빌드·기기는 확인하지 않았다.
- 다음 구현: 기존 Player 차징 기반에 강공격 실행을 연결하고 이후 전략 효과·쿨타임·횟수·스테이지 초기화를 연결한다. 강공격 단계별 배율/시간 칸 부재, 최대 차징 0.8초 기준과 20013~20015의 0.85/0.9/0.95초 충돌, 취소 시 MP 정책, 전략 버프 중첩/재사용 규칙은 아직 미정이다. 임의로 확정하지 않는다. 기존 약공격의 키보드/마우스 표 경로와 버튼의 SkillData 경로 차이도 남아 있다.
- 사용자 직접 확인: Unity 컴파일을 기다린 뒤 엑셀 저장 → `Tools > Parse Combat Skill Table` → Console의 `전투 스킬 46개` 메시지 확인. Project에서 `Assets/Resources/Data/CombatSkillTable.json`을 열어 30001 재생 치유의 `EffectType: HealOverTime`, `TargetType: Self`, `EffectDuration: 5`, 20001 화염 망치의 `CrowdControl: Knockback`, `Radius: 2.2`, 20015의 `SuperArmor: true`를 확인한다. MainTestScene에서 Play From Title을 끄고 Play, 미장착 기본 상태에서 Enter/마우스 왼쪽을 눌러 불꽃 탄환과 MP 5 소모를 확인한다. 강공격·전략 효과는 이번 변경만으로 새로 실행되지 않는다. 실패하면 Console 첫 컴파일/변환 오류, 엑셀 저장 여부, JSON 생성 시각을 확인한다.

## 2026-11-04 재시작 컴파일 오류와 자동 테스트 삭제

- 시작 상태: `main`, HEAD `acb7aab`, 작업 트리 깨끗함. 사용자 보고는 에디터 재시작 후 다수 오류이며, 테스트용 씬 복제가 원인인지 확인 요청이었다.
- 원인: 씬을 로드하지 않는 C# 컴파일에서도 동일 오류 재현. `Player.cs`의 `partial` 누락(CS0260), `LightSkillCastTests`의 런타임 어셈블리 직접 참조 및 InputSystem 확장 메서드 using 누락으로 실패했다. 첫 오류를 고친 뒤에는 이전 약공격 버튼·Animator API와 PlayerCombat 생성자 연결 누락, Unity 6000.5에서 금지된 `GetInstanceID()` 호출 오류가 추가로 확인됐다. 확인된 컴파일 오류는 씬 복제에서 발생한 것이 아니다.
- 사용자 요청으로 `Assets/Tests` 전체와 `Assets/Tests.meta` 삭제: C# 26개, 테스트 asmdef 2개 및 관련 meta 포함. 씬·프리팹·asset에서 삭제 대상 GUID 참조 없음 확인. `Assets/0.Scripts`의 테스트용 게임 컴포넌트와 테스트 씬은 유지했다. 자동 회귀 테스트는 현재 저장소에서 제거된 상태이며, 필요하면 이 변경 전 Git 기록에서 복구해야 한다. 과거 문서의 테스트 통과 수는 당시 기록이며 현재 실행 가능 수를 뜻하지 않는다.
- 수정: Player의 partial 선언, 기존 직렬화 필드 `lightAttackButton`, `lightAttackProjectile`, `passiveProjectiles`와 버튼·Animator 콜백 연결을 이전 구현에서 복원. 기존 3인자 PlayerCombat 생성자와 투사체 바인딩 사용. 새 표 기반 `TryCastLightSkill` 경로는 유지했다. LightSkillFx의 중복 피격 식별은 `EntityId`/`GetEntityId()`로 교체했다. 씬·프리팹·Project Settings·패키지는 변경하지 않았다.
- 검증: 설치된 Unity 6000.5.0f1의 Roslyn과 Unity 생성 응답 파일을 사용해 수정 전 Assembly-CSharp/Framework.PlayModeTests 컴파일 실패 재현. 수정 후 Assembly-CSharp 및 Assembly-CSharp-Editor 각각 종료 코드 0, C# 오류·경고 0. 출력은 `.utmp/EditorRestart`로 격리하여 Library의 DLL을 덮어쓰지 않았다. `git diff --check` 통과. 실행한 Unity 테스트 0개. 두 번째 에디터를 열지 않았으며, 열린 에디터의 재임포트·Safe Mode 해제·실제 플레이·빌드·기기는 미확인이다.
- 다음 확인: Unity로 돌아가 임포트/컴파일을 기다린다. 갱신되지 않으면 `Assets > Refresh`를 실행한다. Safe Mode라면 오류가 사라진 뒤 `Exit Safe Mode`를 누른다. Console을 Clear하고 새 빨간 컴파일 오류가 없는지 확인한다. `MainTestScene` 또는 복제한 `GiungTestScene`을 열고 Play From Title을 끈 뒤 Play하여 이동과 Enter/마우스 왼쪽 약공격을 확인한다. MP가 충분하면 불꽃 탄환이 나가고 MP가 소모되며 잠금이 풀려야 한다. 오류가 다시 생기면 Console 첫 빨간 오류의 파일·행과 전체 메시지를 확인한다. 기존 버튼은 장착 SkillData의 ActiveConfigured 및 연결 프리팹·Animator 설정을 사용하는 별도 경로이므로 버튼 플레이 검증도 남아 있다.

## 2026-11-04 전투 수치 엑셀 변환

- 시작 상태: 약공격 21개의 피해·MP·범위는 `LightSkillCatalog` 배열에 적혀 있었고, `SkillDatatable.xlsx`와 따로 놀 수 있었다. 기존 `Tools/ParseExcel`은 `Data.SkillData` 필드 순서로 CSV만 읽어서 이 표에 붙일 수 없다.
- 완료: `Tools > Parse Combat Skill Table`이 프로젝트 루트의 `SkillDatatable.xlsx`에서 약·강·전략 시트와 `Area_Typetable`을 ID로 합쳐 `Assets/Resources/Data/CombatSkillTable.json`에 저장한다. 수식 ID는 저장된 값, `Reach`는 범위 시트의 길이, `Projecttile`은 Projectile이다. 약공격 시전은 이 JSON의 MP·범위·탄수·타격·기본 수치·계수를 읽는다. 그림 5종과 셰이더 색은 그대로다. 강공격·전략은 수치만 들어 있고 실행은 없다. 상태창용 `SkillData`는 바꾸지 않았다.
- 검증: 변환 결과 46줄(약 21, 강 15, 전략 10). 불꽃 탄환은 MP 5, 사거리 7, 폭 0.5, 기본 8, 계수 1.2. Unity 메뉴 재실행, 플레이, 테스트 러너는 실행하지 않음.
- 다음 확인: 엑셀을 저장한 뒤 Unity 메뉴 `Tools > Parse Combat Skill Table`을 누른다. Console에 전투 스킬 46개가 보여야 한다. 이어서 `MainTestScene`에서 Play From Title을 끄고 Play한 뒤 적 앞에서 마우스 왼쪽 또는 Enter를 누른다. MP가 5 줄고 불꽃 탄환이 날아가면 정상이다. Console에 `CombatSkillTable이 없습니다`가 보이면 메뉴를 다시 실행하고, 그림이 분홍 네모면 `LightSkills/LightSkillGlow` 셰이더가 `AllIn1Urp2dRenderer`인지 본다.

## 2026-11-04 약공격 인게임 시전

- 시작 상태: 약공격 표 수치는 있었고, 버튼 시전과 이펙트는 없었다. 약공격 잠금과 MP 차감 API만 있었다.
- 완료: 마우스 왼쪽, Enter, 게임패드 서쪽 버튼의 Attack 입력으로 장착된 약공격을 시전한다. 장착이 없으면 불꽃 탄환(10001)을 쓴다. 비용은 표의 MP, 피해는 기본 수치 + 공격력 × 계수다. 시전 중에는 기존 약공격 잠금이 이동·회피·막기·다음 약공격을 막는다. 자동 탄환은 그대로 따로 나간다.
- 완료: PixelLab 이펙트 5종을 `Assets/Resources/LightSkills`에 넣었다. 탄환 `lightfirebolt`, 원 `lightfireblast`, 직선 `lightthrust`, 부채꼴·호 `lightslash`, 고리 `lightflamering`. Point 필터. `LightSkillGlow`는 `AllIn1SpriteShader/AllIn1Urp2dRenderer`의 Glow와 HSV로 속성 색을 입힌다.
- 검증: 표 수치와 시트 프레임 수를 읽었다. Unity 플레이와 테스트 러너는 실행하지 않음.
- 다음 확인: MainTestScene에서 Play From Title을 끄고 Play한다. 적 앞에서 마우스 왼쪽 또는 Enter를 누른다. MP가 5 줄고 불꽃 탄환이 조준 방향으로 날아가 맞으면 적이 피해를 입는다. 시전 순간에 이동·회피·막기가 안 되고, 잠시 뒤 다시 되면 정상이다. UI 위 클릭은 나가지 않는다. 그림이 분홍 네모면 Console의 셰이더 오류와 `LightSkills/LightSkillGlow` 셰이더가 `AllIn1Urp2dRenderer`인지 본다. 그림이 흐리면 해당 PNG의 Filter Mode가 Point인지 본다.

## 2026-11-04 보스 피격 범위 VFX

- 시작 상태: 보스 스와이프 그림은 피격 부채꼴보다 작고, 빨간 범위 표시는 `BossPatternRangeView`에서 꺼져 있었다. 베기 판정은 선입력 때 고정된 방향의 `slashRange`·`slashAngle`이고, 돌진 판정은 도달한 순간의 플레이어 위치에 `dashEndDamageRadius` 원이다.
- 완료: `BossAttackHitVfx`가 All In 1 URP 2D 셰이더로 그 판정 모양을 그린다. 베기는 스와이프가 시작된 뒤 끝날 때까지 방향이 고정되고, 돌진 원은 타격 순간 0.2초 동안 사라진다. 부모 스케일을 나눠 월드 지름이 반지름의 두 배가 된다. 데미지 계산과 애니메이션 클립은 바꾸지 않았다. 디버그 범위 표시는 그대로 꺼 두었다.
- 연결: `BossMvp` 프리팹. 머티리얼 `Assets/1.Prefabs/Materials/BossAttackHitVfx.mat`는 `RADIALCLIPPING_ON`, `GLOW_ON`. `MainTestScene`의 보스 스케일 4, 베기 반지름 6, 각도 120은 씬 덮어쓰기라 그대로다. 그 씬의 `landingDamageRadius`, `leapDuration`은 현재 필드와 이름이 달라 돌진 반지름은 프리팹 값 2다.
- 검증: 크기 계산 테스트 `BossAttackHitVfxShapeTests`를 추가했다. Unity가 이미 열려 있어 테스트 러너는 실행하지 않음. 에디터 재생, 화면, 빌드, 기기는 확인하지 않음.
- 다음 확인: Unity 임포트가 끝난 뒤 `MainTestScene`을 재생한다. 보스가 가까이서 베면 몸 앞에 주황 부채꼴이 스와이프 동안 유지되고, 플레이어가 움직여도 방향은 그대로여야 한다. 멀리서 돌진해 닿으면 플레이어 자리에 원이 잠깐 보였다가 사라진다. 부채꼴이 안 보이면 Console에 머티리얼 오류가 있는지, 머티리얼 셰이더가 `AllIn1SpriteShader/AllIn1Urp2dRenderer`인지 본다.

## 2026-11-04 강공격 20001~20005와 전략 스킬 수치

- 시작 상태: `main`. HeavySkilltable 20001~20005는 이름·등급·불 속성만 있고, UtilitySkilltable 30001~30010은 이름·속성·자원 Count만 있었다. 20006~20015와 약공격 수치는 이미 채워져 있었다.
- 완료: 20001 화염 망치~20005 운석검에 MP, 쿨타임 0, Charge, 차징 0.5~0.8초, 사거리, 범위, 타격, 기본 수치, ATK 계수, 슈퍼아머, 넉백, 설명을 넣었다. 같은 등급의 20006~20015 위력대에 맞췄고, 기획서의 강공격 최대 차징 0.8초를 넘기지 않았다. 20006~20015는 바꾸지 않았다.
- 완료: 전략 10개에 소모 횟수 1, 쿨타임 6초, Instant, 시전 0초, 효과 종류, 기본 수치, 계수, 지속 시간, 설명을 넣었다. 기획서의 초기 기준은 사용마다 횟수 1, 스테이지당 5회, 쿨타임 6초다. 횟수 상한 칸은 표에 없어 설명에 적었다. 회복·방어막·증가량은 플레이어 최대 체력·마력 비율이다. 등급은 전략 스킬에 없다는 기존 정리를 유지해 비워 두었다.
- 완료: Area_Typetable 34~39행에 화염 망치, 화염 돌진, 대폭발, 화염 폭풍, 운석검, 불타는 갑주의 범위 수치를 추가했다. 자기 자신에게만 쓰는 전략 스킬은 Point라 반경 칸이 없어 범위 표에는 넣지 않았다.
- 수정: 바람의 가호 영문 `Blessing of Wind)`의 닫는 괄호를 뺐다.
- 그대로 빈 칸: 아이콘, 애니메이션, 이펙트 프리팹, 사운드. 상태이상 ID는 None. 차징 1·2·3단계 배율 칸은 이 표에 없다.
- 검증: 저장 파일에서 20001~20005, 30001~30010, 범위 34~39행의 아이디·비용·기본 수치·계수를 다시 읽었다. 20006 기본 수치 14와 20015, 아이디 수식은 유지됐다. Unity 테스트 0개. 전투 로딩은 확인하지 않음.
- 다음 확인: HeavySkilltable 3~7행, UtilitySkilltable 3~12행, Area_Typetable 34~39행. 엑셀을 저장 전에 열어 두었다면 닫을 때 덮어쓰지 말고 다시 연다.

## 2026-11-04 보스 경계 정체 및 할퀴기 중단 복구 수정

- 사용자 승인: 직전 발견의 추적 정지 경계와 리뷰4의 애니메이션 중단 대기를 함께 수정. 리뷰1 돌진 피해 중심은 유지,2 표시 수정은 다른 브랜치 담당,3 벽 재시도는 보류라는 사용자 판단을 유지했다. 이번 런타임 수정은 BossController에만 적용하며 씬/프리팹/공용 이동/피해/표시·패턴 간격은 바꾸지 않았다.
- 경계 수정: FollowStoppingDistance=Mathf.Max(0,closeRange-0.001f). 초기 활성화·SetTarget·할퀴기 복귀·돌진 복귀의 추적 정지점을 이 값으로 통일했다. 근접 공격 선택 조건 distance<=closeRange 자체는 유지하므로 공격 범위를 늘리지 않는다. 실제 이동의 작은 이동량 무시 경계보다 안쪽까지 접근하여4.00005에서 멈추는 현상을 방지한다.
- 중단 복구: PlaySlashAnimation의 Animator 재생/대기를 try/finally로 감싸 공격 실행 플래그와 추적 상태를 정리한다. 대기 중 Animator 비활성화/삭제, runtimeAnimatorController 제거, 현재 상태 변경, 다른 상태로 전이, normalizedTime>=1을 감지해 종료한다. 정상 종료 이벤트는 계속 우선 사용하고, 이벤트 누락 시 피해를 임의로 발생시키지 않는다. 일시정지는 정상 애니메이션 진행을 기다리며 보스 비활성화/사망 시 추적을 재활성화하지 않는다.
- 회귀 테스트: BossAttackRecoveryTests.cs 및 meta 추가(7개). 거리4.00005/3.99 접근 후 근접 선택과 기존 공격 범위 미확장, Animator 해제/컨트롤러 제거/상태 변경 복구, 종료 이벤트 제거 후 복구, 일시정지 유지/재개를 검사한다.
- 실행 결과: Unity6000.5.0f1 별도 최소 복사본 컴파일·PlayMode25/25 통과(신규7+직전 경계 재현2+돌진 시작/루프16), 실패0/생략0, exit0. 동일 테스트7개를 복사본에서만 수정 전 두 로직으로 비교 실행하여2통과/5실패(exit2): 경계4.00005와 중단4종이 의도대로 실패했다. 원본은 계속 수정본을 유지했고 비교 종료 후 복사본도 수정본으로 복구했다. 수정본/테스트 해시 일치 및 대상 diff --check 통과.
- 자료/한계: .utmp/ChargeAnimation/recovery-green.xml/log, recovery-before.xml/log 및 BossController.recovery-green.txt(Git 제외). 원본 씬 실제 조작·전체 프로젝트 회귀·Android 기기는 이번에 검사하지 않았다. 과거50개 검사 결과를 새 검증 수로 재사용하지 않는다.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스가 접근한 뒤 가만히 있어도 기존 패턴 간격 후 계속 공격하는지 확인. 실행 중 할퀴기 준비에서 Animator만 꺼 보면 공격 대기가 해제되고 추적이 복구되어야 한다. 정상 일시정지 후 복귀하면 해당 공격은 계속 진행되어야 한다. 임시 Animator 변경은 Play 종료로 되돌리고 씬을 저장하지 않는다.
- 오류 확인/다음: Console 첫 오류, 실제 중심 거리/closeRange와 EnemyFollow stoppingDistance, Animator 활성/현재 상태/종료 이벤트를 확인한다. 생존·활성 보스에 한해 추적이 켜져야 한다. 다음은 사용자 원본 씬에서 정지 후 패턴 반복 및 중단 복구 체감 확인이다.

## 2026-11-04 보스 추적 정지 경계에서 패턴 미선택 조사

- 사용자 판단 반영: 이전 리뷰1의 플레이어 중심 돌진 피해는 현 상태 허용,2의 범위 방향은 다른 브랜치에서 수정됨,3의 벽 차단 후 반복은 추후 벽 추가 시 검토. 4의 애니메이션 중단 복구는 수정 승인 뒤 사용자가 잠시 보류하고 본 현상 조사를 요청했다. 아직4번 런타임 수정을 시작하지 않았으며 이번에도 원본 코드·씬·프리팹은 변경하지 않았다.
- 현상: 추적하다 범위 안에 온 것으로 보이지만 공격하지 않고 멈추며 플레이어가 움직이면 다시 공격. 유력 원인은 추적 정지 거리와 근접 패턴 시작 거리를 같은 closeRange로 사용하는 경계 정체다. SelectAvailablePattern은 distance>closeRange면 None, EnemyFollow는 remaining만큼 이동하려 하지만 CollisionMovement2D는 이동 제곱값1e-8 이하를 처리하지 않는다. closeRange4에서 실제 거리4.00005가 남으면 추가 이동도 공격 선택도 되지 않는다.
- 재현: 원본 BossController를 별도 최소 Unity6000.5.0f1 검증본에 복사하고 실제 EnemyFollow/CollisionMovement2D로 정지 표적에 대해 FixedUpdate60회 호출. 거리4.00005는 그대로/selected=None/following=True여서 근접 공격 기대 검사가 실패했고, 거리3.99 비교는 selected=Pattern1로 통과했다. 최종2개 중1통과/1실패, exit2. 원본 씬에서 사용자가 목격한 순간의 거리나 nextPatternTime은 측정하지 않아 동일 원인으로 확정하지는 않는다.
- 자료/검증 제한: .utmp/ChargeAnimation/boundary-confirm.xml 및 boundary-confirm.log, .utmp/c/Assets/Tests/BossBoundaryInvestigationTests.cs(Git 제외). 최초 비교 검사는 검증용 Animator 누락으로 불필요한 오류가 있어 표적을 활성화 후 이동하는 비교로 정리하고 최종 검사를 재실행했다. 결과는 동작 검증 통과가 아니라 버그 재현이다. 실제 프레임 진행/원본 씬 플레이 재현이나 수정 후 테스트는 하지 않았다.
- 권장 수정: 공격 반경 자체를 늘리기보다 보스의 추적 정지 거리를 근접 판정 경계보다 작은 오차 여유만큼 안쪽으로 두어 경계 정체를 없앤다. 이번은 조사 요청이므로 적용하지 않았다. 사용자 확인은 MainTestScene Play → 보스 추적 후 가만히 대기 → 장시간 미공격이면 실제 중심 거리와 closeRange/nextPatternTime 확인 → 조금 보스 쪽으로 이동했을 때 공격 재개 여부 확인. 정상 패턴 간 대기1~2초와 지속적인 경계 정체를 구분한다. 오류 시 Console 첫 오류 및 Animator 종료 상태도 함께 본다.

## 2026-11-04 보스 중심 코드 정적 검토

- 사용자 요청은 검토/보고이며 런타임 코드·씬·프리팹을 수정하지 않았다. BossBeastZombie/88f436b 및 기존 다수 변경을 확인하고 보존했다. BossController, PatternSelector/RuleSelector, BossPatternRangeView, BossEncounterController, EnemyHealth, 보스 프리팹과 MainTestScene override 및 테스트 범위를 읽었다.
- 주요 발견1: BossController:344가 돌진 도착 피해 중심으로 target.position을 사용한다. 현재 보스 closeRange4/dashEndDamageRadius2에서 플레이어3거리도 도착으로 판단하고 플레이어 중심 원으로 명중시킨다. 보스 주변 타격 의도라면 중심을 body.position으로 통일하고 범위 표시도 함께 변경해야 한다. 현재 코드는 플레이어 중심 타격이며 보스 중심 반경2 판정이 아니다.
- 주요 발견2: BossController:196은 attackForward를 시작 시 고정하지만 BossPatternRangeView:76~82는 매 프레임 현재 target 방향으로 부채꼴 표시를 회전시킨다. 준비 중 플레이어가 옆으로 움직이면 보이는 범위와 실제 피해 방향이 다르다. 표시가 고정된 공격 방향을 참조해야 한다.
- 주요 발견3: 돌진에서 벽에 막히면 MoveTo 이동0으로 종료하지만 PatternLoop:165가 다음 공격 시간을 즉시 현재 시간으로 설정한다. 벽 너머 표적이 특수 거리 밖에 남으면 반복적으로 돌진을 재시작해 시작 동작/로그가 되풀이된다. 차단 종료 후 재시도 간격 또는 추적 복귀 정책을 정해야 한다. 단순 반복 시작을 피할 필요가 있으며 시간 수치는 임의 확정하지 않았다.
- 조건부 발견4: PlaySlashAnimation:214는 종료 이벤트만 기다리고 Animator 비활성화/상태 교체/이벤트 누락을 감지하지 않는다. 공격 도중 Animator만 꺼지거나 종료 이벤트가 제거되면 follow=false 상태에서 패턴 대기가 끝나지 않을 수 있다. 현재 정상 클립에 종료 이벤트가 있는 것과 중단 복구 부재는 구분한다.
- 현재 흐름: 근접은 규칙 선택기로 단발→연속 할퀴기 교대, 중거리는 추적, 원거리는 돌진. 할퀴기는 애니메이션 이벤트에서 피해, 돌진은 시작1회→지속 루프 및 도착 피해. 보스 출현은 진행 타이머/일반 스폰을 정지시키며 Time.timeScale을0으로 만들지 않는다. 보스 사망 후 AfterBoss/스폰 재개이며 곧바로 최종 승리로 연결하지 않은 기존 설계는 임의로 버그로 분류하지 않았다.
- 검증: 이번 Unity 실행/컴파일/회귀 테스트0개. 위 내용은 소스·직렬화 설정 기반 정적 검토이며 실제 씬 재현 완료로 보고하지 않는다. 과거50/16개 통과는 이번 검토 결과를 대신하지 않는다.
- 직접 확인/다음: MainTestScene에서 보스 할퀴기 준비 중 옆으로 이동해 부채꼴과 실제 타격 비교 → 보스와3거리/몸통 반경2 밖에서 돌진 도착 피해 확인 → 벽 너머로 원거리 유도해 반복 돌진 확인 → 임시 Play 상태에서 공격 도중 Animator만 해제해 추적/패턴 중단 여부 확인. 마지막 조건은 Play 종료로 원복하고 저장하지 않는다. 오류는 Console 첫 오류/패턴3 반복 로그 및 Animator 상태·이벤트·실제 prefab override를 확인한다. 수정 요청 시 위 조건을 회귀 테스트로 먼저 재현하고 판정 중심·표시 동기화부터 처리한다.

## 2026-11-04 돌진 시작/지속 루프 클립 분리

- 사용자 요청: body-charge 전체 반복으로 서 있는 준비 자세가 매번 나오는 부자연스러움 제거. BossBeastZombie의 기존 코드·씬·프리팹·패링/피격/카메라 연출 변경을 보존했다. 이번 변경은 보스 애니메이션 클립과 Boss.controller에만 적용했다.
- 완료: 원본 south 3/4/6/8/10 그림을 확인해 0~3은 준비, 4~10은 몸을 낮춘 돌진 자세로 나눴다. 기존 body-charge_{방향}.anim 8개는 0~3/12fps/비반복(약0.333초)으로 변경하고, 새 body-charge-loop_{방향}.anim 8개는 원본4~10/12fps/반복(약0.583초)으로 만들었다. 원본 PNG/meta 및 기존 클립 GUID는 유지한다.
- Animator: body-charge(기존 진입 상태) → exitTime1/전환시간0 → body-charge-loop(새8방향 BlendTree)로 연결했다. BossController.StartDashAnimation은 기존 이름으로 진입하므로 코드를 바꾸지 않았다. StopDashAnimation은 반복 중에도 기존 Idle로 종료한다. 이동/추적/피해/돌진 시간 규칙은 변경하지 않았다.
- 검증: Unity6000.5.0f1 별도 최소 검증 복사본에서 Animator PlayMode 검사16/16 통과, 실패0/생략0, exit0. 방향별8개는 시작4키/루프7키·참조 PNG번호·반복 여부·길이를 검사, 방향별8개는 실제 Animator 시작→루프 전환 후 여러 반복 동안4~10 PNG만 표시됨과 Idle 종료/새 돌진 재시작을 검사했다. 클립/meta 해시가 검증본과 같고 controller는 검증 후 새 빈값 뒤 공백만 정리했다(그 외 내용 일치). 대상 diff --check 통과.
- 자료/한계: .utmp/ChargeAnimation/split-loop.xml 및 split-loop.log, 임시 검사 .utmp/c/Assets/Tests/ChargeLoopSplitTests.cs(Git 제외). 이번16개는 Animator 자산 검사이며 실제 MainTestScene 전체 돌진·벽 충돌·모바일 기기를 새로 검사한 결과는 아니다. 과거50개 테스트를 이번 실행 수로 재사용하지 않는다.
- 최종 PlayMode: 73/73 통과, 실패 0/생략 0, 약 9.36초. 첫 실행 72/73의 실패는 LightSkillCastTests가 미장착 자동 발사를 기대하던 구동작 테스트였다. feature 브랜치의 명시적 장착 정책을 확인한 뒤 이 테스트를 미장착 거절/MP 보존 → 장착 발사/표 MP 소비/입력 잠금 해제 → 장착 해제 후 거절/MP 보존 순서로 갱신했다. 런타임 동작은 테스트에 맞춰 되돌리지 않았다. 최종 사본 코드·테스트 해시 일치 확인. 자료는 `C:/tmp/sbs-merge-20261105/final.xml`·`final.log`(생성물, Git 제외)다. 데이터 도구의 9개 실패는 여전히 남아 있으며 이 PlayMode 통과와 별개다.
- 직접 확인: Unity 임포트 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스와 거리를 벌려 긴 돌진 유도. 처음에만 몸을 낮추고 이후 돌진 자세가 반복되어 서 있는 자세가 중간에 끼지 않아야 한다. Animator 창에서 body-charge→body-charge-loop 전환을 확인하고 돌진 종료 시 Idle/일반 공격으로 복귀하는지 본다. 8방향도 반복 확인한다.
- 오류 확인/다음: Console 첫 임포트 오류, 보스의 실제 Boss.controller 연결, body-charge 상태 전이 및 body-charge-loop의 방향별 클립 참조를 확인한다. 다음은 원본 화면에서 루프 이음새 체감 확인이며 필요하면 반복 프레임 범위를 조정한다.

## 2026-11-04 패링 성공 카메라 줌인/복귀

- 사용자 요청: 패링 성공 시 Main Camera가 살짝 확대됐다 원래대로 돌아오는 연출. 현재 MainTestScene의 CinemachineBrain과 관련 PlayerCameraTests를 확인했다. 다른 작업으로 이동된 PlayerHitFeedbackTest의 Test 폴더 위치를 유지했다. 씬·프리팹·Cinemachine 설정은 이번에 변경하지 않았다.
- 완료: Player.ParryCamera.cs 부분 클래스를 추가하고 기존 HandleParrySucceeded 성공 경로에서 PlayParryCameraZoom을 호출한다. 기본 줌 비율0.05(렌즈 크기/FOV를95%로), 확대0.06초, 복귀0.18초. Inspector의 패링 성공 카메라 줌에서 조절하며 비율0으로 끈다. 실제 시간 기준으로 부드럽게 변화해 히트스톱 중에도 연출이 진행된다.
- 카메라: Camera.main에 활성 CinemachineBrain이 있으면 ActiveVirtualCamera의 CinemachineCamera.Lens를 조절하여 Brain 덮어쓰기와 경쟁하지 않는다. Brain이 없는 일반 Camera는 orthographicSize 또는 fieldOfView를 조절한다. 위치·회전·추적 대상은 유지한다. 카메라가 없거나 지원되는 활성 가상 카메라가 없으면 게임 로직을 막지 않고 줌만 생략한다.
- 수명: 재발동 전 이전 렌즈를 복원해 누적 확대를 방지하며 플레이어 비활성화/사망 때 진행 중 코루틴을 취소하고 원래 렌즈를 복구한다. 가상 카메라 전환 중에는 새 카메라를 덮어쓰지 않고 기존 렌즈를 복원한다. 가드/일반 피격/공격 없이 누른 패링에는 성공 줌을 연결하지 않았다.
- 검증: Unity6000.5.0f1 별도 검증 복사본 컴파일 및 PlayMode50/50 통과, 실패0/생략0, exit0. 신규 카메라5 + 기존 피격5/패링8/MP·회피19/팝업13. 히트스톱 중 직교 줌/정확 복구, 원근 FOV 복구, 비활성화 즉시 복원, 공격 없는 패링 미발동, 실제 Cinemachine 가상 렌즈와 Main Camera 출력 확대/복귀를 검사했다. 변경 소스/새 테스트 해시 일치, 대상 diff --check 통과.
- 자료/한계: .utmp/ParryFeedback/camera-zoom.xml 및 camera-zoom.log(Git 제외). 이번 검사는 실제 MainTestScene 씬을 로드한 전체 플레이 검사나 화면 캡처가 아니며 실제 원본 씬 조작/모바일 기기는 미검증이다.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스 타격에 맞춰 E키 패링. 짧은 정지 중 화면이 약간 확대됐다 곧 원래 구도로 돌아오고 플레이어 추적/정지/밀림이 유지되어야 한다. Player Inspector의 패링 성공 카메라 줌 세 값으로 체감을 조절한다.
- 오류 확인/다음: Console 첫 컴파일 오류, MainCamera 태그, Brain의 ActiveVirtualCamera가 CinemachineCamera인지, 줌 비율이0인지 확인한다. 다른 카메라 제어기가 렌즈를 변경하는지도 확인한다. 다음은 원본 씬에서 실제 줌 강도와 복귀 시간의 체감 확인이다.

## 2026-11-04 BossParry 사용 폐기 정리

- 사용자 요청: 더 이상 사용하지 않는 BossParry 관련 코드 정리. 시작 상태 BossBeastZombie/88f436b에서 사용자가 BossParry.cs와 meta를 이미 삭제한 상태였다. 삭제는 보존하고 복원하지 않았다. 기존 보스/패링·피격 연출 변경을 유지했다.
- 코드: Player의 BossParry 직렬화 필드 및 PlayerDefense 생성자 인자 제거. PlayerDefense의 BossParry 필드/생성자 의존성과 boss.TryParry 주기 조회를 제거했다. 성공 여부는 실제 TakeDamage 차단 경로에서 받은 parrySucceeded만 사용한다. LastParrySource, 기존 성공 이벤트·MP 회복·히트스톱·밀림·가드 규칙은 유지했다. 참조 없는 옛 색상 타이밍 테스트 BossParryTest.cs와 meta도 삭제했다.
- 직렬화: BossMvp.prefab의 옛 컴포넌트 블록/목록 항목, MainTestScene·GiungTestScene 및 _Recovery의 0.unity/0 (1).unity의 stripped 블록과 해당 컴포넌트 전용 override만 제거했다. Player 스크립트 블록의 폐기된 boss 필드는 dongjinScenes까지 포함해 제거했다. BossEncounterController가 실제 BossController를 참조하는 boss 필드는 유지했다. 씬을 Unity로 전체 재저장하지 않고 나머지 YAML/기존 사용자 프리팹 변경을 보존했다.
- 테스트: 옛 BossParry 전용 성공 테스트를 공격 없이 패링을 눌러도 정지/밀림이 없다는 검사로 교체했다. 실제 공격자 차단 성공 검사는 유지된다. Unity6000.5.0f1 별도 검증 복사본에서 컴파일 및 관련 PlayMode 45/45 통과(피격5·패링8·MP/회피19·팝업13), 실패0/생략0, exit0. 최종 원본 Player/PlayerDefense/수정 테스트는 검증본과 해시 일치. 대상 코드·씬 diff --check 통과. Assets의 C#/씬/프리팹에서 BossParry 이름·두 폐기 스크립트 GUID·폐기 컴포넌트 fileID 잔존 검색0건.
- 자료/한계: .utmp/BossParryCleanup/results.xml 및 validation.log, 직렬화 변경 전 사본(Git 제외). 원본 씬의 실제 재생/Android 기기는 미확인. 새 씬 로드 검사는 이번 별도 코드 테스트에 포함하지 않았다.
- 사용자 확인: Unity 컴파일 완료 → Console에 BossParry 타입 누락 오류가 없는지 확인 → Tools > Play From Title 해제 → MainTestScene Play → 공격 없이 E 입력 시 성공 연출 없음 → 보스 타격을 E로 막으면 MP 회복/히트스톱/밀림 유지 → PlayerHitFeedbackTest 부착 시 일반 피격 빨간색 연출 확인. BossMvp와 두 테스트 씬에서 폐기 BossParry의 Missing Script가 없어야 한다. 오류 시 Console 첫 오류와 실제 Player 입력 에셋을 확인한다. 다음은 사용자 실제 씬 확인이다.

## 2026-11-04 분리형 일반 피격 테스트 연출

- 사용자 요청: 패링 성공 외에도 피격 시 밀림·짧은 정지·빨간색 표시를 테스트용 별도 스크립트로 구현. 기존 변경을 유지하고 씬·프리팹에 자동 부착하거나 저장하지 않았다.
- 추가: PlayerHitFeedbackTest 컴포넌트. Player 오브젝트에 수동 Add Component하면 활성화되고 체크 해제/제거로 끌 수 있다. 기본 빨간색0.25초(scaled), 실제시간 정지0.06초, 공격자 반대 방향 거리0.25/시간0.12초. 색은 기존 alpha를 유지하고 반복 피격/컴포넌트 해제 시 원래 색으로 복구한다. 대상 SpriteRenderer는 Inspector 지정 또는 자식에서 찾는다.
- 연결: Player에 실제 비치명 피해 적용 후 Damaged(float, GameObject) 이벤트만 추가했다. 가드/패링/회피로 막힌 공격 및 무효 피해에는 이벤트가 없고, 치명타는 기존 사망 비활성화 경로를 유지한다. 컴포넌트가 없으면 기존 일반 피격 동작 그대로다. 공격자 정보가 없거나 같은 위치면 임의 밀림 방향을 만들지 않는다.
- 정지/이동 재사용: Player.ParryFeedback의 기존 충돌 이동·시간 소유권 경로에 내부 테스트 진입/취소 함수를 추가했다. 별도 전역 매니저나 두 번째 Time.timeScale 제어 루프는 만들지 않았다. 연출 순서는 패링처럼 정지 후 밀림이며 빨간색 표시는 즉시 시작한다. 실제 피격은 진행 중 반응을 새 피격 기준으로 교체하고, 테스트 컴포넌트 해제는 자신이 시작한 연출만 취소한다. 기존 패링 수치는 유지했다.
- 검증: Unity6000.5.0f1 별도 복사본에서 관련 코드 컴파일 및 PlayMode 45/45 통과, 실패0·생략0, exit0. 새 PlayerHitFeedbackTests5 + 기존 패링8/MP·회피19/전투 팝업13. 실제 피해 시 색·정지·밀림 및 복구, 미부착 시 미발동, 패링 차단 시 빨간색 미발동, 컴포넌트 해제 시 시간/색/입력잠금 복구, 연속 피격 후 원래 색 복구를 검사했다. API 경고 수정 뒤 코드도 이번 실행에 포함했고 이번 연출/수정 검색 호출의 경고는 없었다. 대상 git diff --check 및 테스트 소스 해시 일치 확인.
- 검증 자료/한계: .utmp/ParryFeedback/hit-feedback.xml 및 hit-feedback.log, .utmp/p 복사본(Git 제외). 원본 에디터 화면 재생·실제 MainTestScene 조작·Android 기기는 미실행. 테스트용 컴포넌트는 원본 씬에 아직 부착하지 않았다.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene의 Player 선택 → Add Component > PlayerHitFeedbackTest → Play → 방어 없이 보스/일반 적에게 맞는다. HP가 줄면서 빨간색, 짧은 정지 후 공격자 반대쪽 밀림, 원래 색 복구가 정상이다. 컴포넌트 체크 해제 후 같은 피격에서는 기존 HP 감소만 나와야 한다. 패링 성공 시 기존 패링 연출만 나오고 빨간색 피격 표시는 없어야 한다.
- 오류 확인/다음: Console 첫 오류, 같은 오브젝트의 Player 존재, 컴포넌트 enabled, Target Renderer 및 네 시간/거리 값, attacker/source 유무를 확인한다. 색만 안 바뀌면 실제 화면을 그리는 SpriteRenderer를 Target Renderer로 지정한다. 다음은 사용자 씬에서 연출 체감 조절이며 테스트 종료 시 컴포넌트를 제거하면 된다. 실제 피해/무적/사망 규칙은 변경하지 않았다.

## 2026-11-04 패링 연출 검색 API 경고 수정

- 사용자 지적 확인: 앞선 green.log에 Player.ParryFeedback.cs 및 CombatPopupController.cs의 FindObjectsSortMode 인자 사용에 대한 CS0618 경고가 있었다. 앞선 40/40 통과는 경고가 없다는 의미가 아니며 경고를 놓쳤다.
- 수정: 이번 연출에서 추가한 두 검색만 FindObjectsByType<GameManager>() 및 FindObjectsByType<Player>()로 변경했다. Unity6000.5 컴파일 경고의 공식 대체 호출 안내에 따른 수정이며 씬 필터·승패/팝업 정지 소유권 로직은 유지한다. 관련 없는 기존 호출은 일괄 변경하지 않았다.
- 검증: 변경 호출 정적 확인 및 대상 git diff --check 통과. 이번 컴파일/Unity 테스트 재실행0개. 앞선 40개 결과를 이번 수정의 재실행 결과로 보고하지 않는다.
- 직접 확인: Unity 컴파일 완료 → Console Clear 후 해당 파일의 CS0618이 새로 발생하는지 확인 → MainTestScene에서 패링 성공 및 일시정지/복귀 확인. 해당 두 호출 경고가 사라지고 정지/밀림/팝업 복귀가 유지되면 정상이다. 오류 시 첫 컴파일 메시지와 실제 Unity 버전을 확인한다. 다음은 원본 에디터 컴파일/실제 화면 확인이다.

## 2026-11-04 패링 성공 히트스톱 및 플레이어 밀림

- 사용자 요청: 패링 성공 시 잠깐 게임을 멈추고 플레이어를 보스 반대 방향으로 조금 밀어내는 연출. 시작 브랜치 BossBeastZombie/88f436b. 기존 BossController 복구·사용자 BossMvp.prefab·Animator·할퀴기 및 body-charge 클립 변경을 보존했다. 기존 수정 파일은 작업 전후 SHA-256 동일. 이번에 씬·프리팹·Project Settings·패키지를 수정하지 않았다.
- 완료: Player.ParryFeedback.cs 부분 클래스에서 성공 연출을 소유한다. 기본 정지 0.08초(실제 시간), 정지 해제 후 공격자 반대 방향으로 거리0.35를 0.12초 동안 이동한다. Player Inspector의 패링 성공 연출에서 세 값을 조절한다. 연출 동안 플레이 입력을 잠깐 잠그고 기존 PlayerMovement/CollisionMovement2D를 사용해 벽을 통과하거나 몸통을 밀지 않게 한다. 새 전역 매니저/싱글톤은 추가하지 않았다.
- 연결: PlayerDefense의 기존 ParrySucceeded 이벤트와 무인자 NotifyIncomingAttackBlocked API를 유지했다. LastParrySource 및 NotifyIncomingAttackBlockedFrom으로 실제 피해 공격자 또는 기존 BossParry 참조를 성공 시 전달한다. 가드·실패에는 연출이 없으며 같은 패링의 다중 Collider 접촉은 기존 성공 플래그로 한 번만 연출/MP 회복한다. 공격자 미상/동일 위치면 임의 방향을 만들지 않고 정지만 적용한다. MP 회복 중 비활성화/재활성화된 경우 새 생명주기에 연출을 시작하지 않는다.
- 정지 수명: Player 비활성화/파괴 시 소유한 정지와 연출을 정리한다. 성공 전 시간 배율을 저장해 복구하며 승패 정지는 GameManager.state로 확인해 유지한다. CombatPopupController.AcquirePause는 플레이어 히트스톱을 먼저 종료한 뒤 원래 배율을 저장하고 팝업 정지를 인수한다. 따라서 히트스톱 중 일시정지·레벨업 팝업이 겹쳐도 조기 재개하거나 팝업 종료 후 0배율에 갇히지 않는다. 팝업 중 밀림 진행도 scaled deltaTime으로 정지한다.
- 회귀: PlayerParryFeedbackTests 8개 추가. 구현 전 별도 Unity 복사본에서 8개 중3 통과/5 실패로 정지·밀림 부재 재현(exit2). 구현 후 Unity6000.5.0f1 컴파일 및 PlayMode 40/40 통과, 실패0·생략0, exit0. 새 연출8 + 기존 PlayerResourceActionTests19 + CombatPopupTests13. 실제 피해 경로 성공/중복 접촉, 일반 가드 미발동, 벽 차단, 팝업 중첩과 기존0.4배율 복구, 비활성화 정지 해제, 승패 정지 유지, 기존0.5배율 복구, 구 BossParry 경로를 검사했다.
- 검증 근거: .utmp/ParryFeedback/red.xml/red.log, green.xml/green.log 및 .utmp/p 검증 복사본(생성물 Git 제외). 변경 런타임/새 테스트와 복사본의 SHA-256 동일, 대상 git diff --check 통과. 검증 복사본에는 전체0.Scripts와 Tests 및 Joystick Pack을 복사하고 기존 로컬 패키지 캐시를 사용했다. 복사본 PlayFromTitle에만 batchmode guard가 있으며 원본 옵션을 변경하지 않았다. 전체 게임 회귀·원본 MainTestScene 실제 화면/모바일 기기는 이번에 실행하지 않았다.
- 사용자 확인: Unity 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스의 손 내리기 타격 직전에 Player/Parry 입력 → 성공 순간 약0.08초 멈췄다가 플레이어가 보스 반대쪽으로 조금 밀리는지 확인. 실패/일반 가드에는 정지·밀림이 없어야 한다. 벽을 등지고 성공해도 통과하지 않아야 하며, 성공 직후 일시정지나 레벨업 팝업을 열었다 닫아도 정상 복귀해야 한다.
- 오류 확인/다음: Console 첫 컴파일 오류, Player Inspector의 패링 성공 연출 세 값, 입력 에셋 Player/Parry 연결, 실제 피격 호출의 source/attacker 전달을 확인한다. 밀림 방향이 없으면 공격자가 null이거나 플레이어와 동일 위치인지 확인한다. 다음은 원본 씬에서 정지 길이/거리 체감 및 실제 터치 입력 확인이다. 추가 무적·보스 넉백·보상·패링 수치 규칙은 이번 연출에 넣지 않았다.

## 2026-11-04 삭제된 보스 돌진 애니메이션 코드 복구

- 사용자 요청으로 BossController.cs에서 삭제된 body-charge 연결을 복구했다. 시작 브랜치 BossBeastZombie/88f436b. 기존 BossMvp.prefab·Animator controller·할퀴기 클립·새 body-charge 클립·인수인계 변경은 보존했다. body-charge 상태와 8방향 클립은 남아 있어 다시 만들지 않았다.
- 복구: dashAnimationRunning 필드, 돌진 시작의 StartDashAnimation 호출, 돌진 종료 및 OnDied/OnDisable의 StopDashAnimation 호출, 두 보조 메서드. 현재 피해 중심(target.position)과 돌진 이동 규칙은 유지했다.
- 검증: 복구 코드 SHA-256이 앞선 검증 복사본의 BossController.cs와 일치하고 git diff --check 통과. 이번 Unity 실행 테스트 0개이며 앞선 5/5 결과를 이번 재실행 결과로 취급하지 않는다.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스와 10 이상 거리로 벌려 돌진 유도. body-charge로 돌진하고 종료 후 일반 동작으로 돌아오면 정상. 오류 시 Console 첫 컴파일 오류와 missing body-charge state 경고, Boss.controller 연결을 확인한다. 다음 작업은 원본 씬 실제 재생 확인이다.

## 2026-11-04 보스 돌진 body-charge 애니메이션 연결

- 시작 상태: BossBeastZombie, HEAD 88f436b. 이전 할퀴기 선딜레이 16클립·인수인계 변경과 사용자 BossMvp.prefab 수정을 보존했다. 이번 작업 전후 사용자 프리팹 SHA-256 동일. 브랜치·씬·기존 스프라이트 PNG/meta·이전 공격 클립을 변경하지 않았다.
- 완료: 기존 body-charge 원본 8방향×11장을 사용하는 body-charge_{방향}.anim 8개와 meta 추가. 기존 보스 애니메이션과 같은 12fps, 반복 재생. Boss.controller에 body-charge 상태와 FacingX/FacingY를 쓰는 8방향 BlendTree를 추가했고 기존 상태/전이 내용은 그대로 유지했다.
- 실행 연결: BossController.DashToTrackedTarget에서 돌진 시작 시 body-charge를 한 번 재생한다. 기존 추적 방향 갱신으로 방향이 바뀌어도 재생 시간을 매 프레임 초기화하지 않는다. 돌진 완료·장애물 차단 후 종료·대상 소실에 따른 정상 루프 종료 시 Idle로 복귀하며, 사망/컴포넌트 비활성화 때도 재생 상태를 정리한다. 이동·돌진 시간·피해 수치·도착 피해 시점은 기존 규칙을 유지했다. 상태가 없는 다른 Animator를 쓰는 경우 경고 후 기존 돌진 이동은 유지한다.
- 검증: Unity 6000.5.0f1 별도 최소 검증 프로젝트에서 실제 Boss/NormalEnemy/Combat 소스와 보스 아트를 임포트·컴파일, 임시 PlayMode 검사 5/5 통과(실패0). 8방향 11개 Sprite 참조·반복 설정, 실제 돌진 이동 중 body-charge 진입/종료, 방향 변경 시 재생 진행 유지, 비활성화/재활성화, 일시정지 중 이동/애니메이션 정지 및 복귀를 확인했다. 원본 BossController·controller·새 클립/meta와 검증본 해시 일치. 새 controller ID 중복 없음 및 기존 controller 내용 보존 검사 통과.
- 검증 환경/한계: 최초 샌드박스 실행은 라이선스 IPC 연결 거부/초기화 시간 초과로 테스트에 도달하지 못했다. 승인 후 검증 복사본 에디터만 재실행해 위 5개를 완료했다. 원본 에디터를 추가로 열거나 종료하지 않았다. 결과 .utmp/ChargeAnimation/results.xml 및 validation-elevated.log, 임시 검사 코드는 .utmp/c/Assets/Tests(모두 Git 제외). 전체 프로젝트 회귀·원본 MainTestScene 화면·Android 기기는 미검증이다. 별도 임포트 중 기존 idle/north-west 일부 Sprite Rect 경고가 있었으며 이번 body-charge Sprite 참조 검사는 통과했다.
- 차이 검사: 이번 BossController/Boss.controller의 git diff --check 통과. 전체 diff에는 작업 전부터 있던 사용자 BossMvp.prefab의 빈 YAML 값 뒤 공백 3곳이 있어 이를 임의 정리하지 않았다.
- 사용자 확인 순서: Unity 임포트/컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스 출현 후 10 이상 거리를 벌려 패턴3 돌진 유도 → 돌진 중 옆으로 움직여 방향 전환 확인 → 도착 후 일반 동작/할퀴기 복귀 확인. 정상은 몸을 낮추는 body-charge 동작이 돌진 동안 반복되고 추적 방향을 따라 바뀌며, 돌진 종료 후 그 자세에 고정되지 않는 상태다. 일시정지/복귀도 확인한다.
- 오류 확인/다음: Console 첫 컴파일/임포트 오류와 missing body-charge state 경고, BossMvp Animator의 Boss.controller 연결, Animator 창의 body-charge 상태 및 각 방향 클립 Sprite 참조를 확인한다. 다음은 실제 원본 씬에서 방향별 화면·기존 할퀴기 선딜레이와의 연결 체감 확인이며 돌진 선딜레이·피해 규칙을 추가로 바꾸지는 않았다.

## 2026-11-04 보스 할퀴기 선딜레이 4프레임 추가

- 사용자 요청: 손을 올린 자세를 약 4프레임 늘려 공격을 보고 대응할 시간을 제공한다. 현재 브랜치 BossBeastZombie, HEAD 88f436b. 변경 전 작업 트리는 깨끗했고 브랜치를 전환하지 않았다.
- 완료: Beast_Zombie_Boss/Animator/Clips의 Boss_Swipe 및 Boss_SwipeLeft 각 8방향, 총 16개 클립. south 원본 그림을 확인해 3.png가 손을 올린 자세이고 4.png가 내려치는 동작임을 확인했다. 3번 자세를 기존보다 4샘플 더 유지하도록 4번 이후 키를 4/12초 뒤로 이동했다. 12fps 기준 추가 선딜레이 약 0.333초. 피해 이벤트 0.4583→0.7917초, 종료 이벤트 0.6583→0.9917초, 클립 길이 0.75→1.0833초. 스프라이트 순서·참조·GUID 및 휘두르는 구간의 속도는 보존했다.
- 검증: PowerShell 정적 검사에서 16/16 클립의 키 개수·스프라이트 참조/순서·4샘플 지연·피해/종료 이벤트·클립 길이를 HEAD와 비교해 통과. 시간 필드 외 내용 동일 확인. git diff --check 통과. Unity 실행 테스트 0개이며 실제 Animator 재생·기기 검증은 하지 않았다. 씬·프리팹·meta·런타임 코드는 수정하지 않았다.
- 참고: BossMvp에는 별도의 EnemyContactDamage가 활성화되어 있어 몸통 접촉 피해는 할퀴기 이벤트와 무관하다. 이번 요청에서 접촉 피해 규칙을 변경하지 않았다. 앞선 EnemyContactDamage 리뷰의 활성 상태 검사 누락/풀 재사용 시 타이머 미초기화도 미수정 상태다.
- 사용자 확인: Unity 임포트 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스 출현 후 몸통에 닿지 않는 할퀴기 범위에서 오른손·왼손 공격 확인. 손을 올린 자세가 약 0.33초 더 유지되고 내려치는 시점에 할퀴기 피해가 들어오면 정상. Window > Animation > Animation에서 Boss_Swipe_South 및 Boss_SwipeLeft_South를 선택해도 확인할 수 있다. 오류 시 Console 첫 임포트 오류, 실제 Animator의 Boss.controller 연결, 클립 피해 이벤트 위치를 확인한다. 준비 동작 중 HP가 감소하면 몸통 접촉과 다른 적 공격을 먼저 분리한다.
- 다음 작업: 원본 에디터에서 8방향 공격 예고/피해 동기화 및 패턴2 연속 공격의 체감 확인. 몸통 접촉 피해까지 선딜레이 동안 막을지는 별도 동작 변경이므로 이번에 임의 적용하지 않았다.
## 2026-11-04 main에 EnemyEXP·feat/PlayerSkill 병합

- 사용자 요청: `EnemyEXP`와 `feat/PlayerSkill`을 `main`에 병합. 시작 작업 트리는 깨끗한 `EnemyEXP`, HEAD `f42760d`였다. origin fetch 후 main `53c7b5d`, EnemyEXP `f42760d`, feat/PlayerSkill `3d0974b`가 로컬·원격에서 일치함을 확인했다. 기존 브랜치는 보존한다.
- 병합 순서: main에 EnemyEXP를 `f5a3783` merge commit으로 병합한 뒤 feat/PlayerSkill을 병합했다. 두 병합 모두 실제 충돌은 Handoff.md뿐이었다. main·EnemyEXP·스킬 브랜치의 고유 인수인계 섹션을 모두 보존했으며, 아래 과거 기록의 브랜치·HEAD·테스트 수는 기록 당시 값이다. 현재 작업 방향은 이 최신 항목과 각 기능 상세 문서를 기준으로 판단한다.
- 보존 확인: EnemyHealth의 DNA 드롭과 표시 전용 HP 갱신, PlayerData의 EXP API/획득 거리, 스킬 데이터·약공격/패시브·강공격 차징, main의 기존 아트·데이터 수정이 함께 반영됐다. WorldWrap은 폐기 상태이며 Restart의 정리 프레임 분리는 유지된다. MainTestScene의 보스 출현 30초 및 스킬 설정은 feat/PlayerSkill의 원래 직렬화 값이며 병합 과정에서 새 기획 수치를 정하지 않았다.
- 실행 검증: Unity 6000.5.0f1 별도 전체 프로젝트 복사본. EnemyEXP 기준 **181개 중 163 통과/18 실패**, feat/PlayerSkill 단독 기준 **249개 중 231 통과/18 실패**, 병합 결과 **250개 중 232 통과/18 실패**. 모두 생략 0, exit 2. 병합 결과의 실패 18개는 feature 단독 기준과 이름·실패 메시지가 전부 일치하고 새 실패는 없다. 강공격 차징 32/32, 약공격 13/13, 적 HP 표시 7/7, Restart 회귀 1/1 통과. 실패가 없는 전체 테스트로 보고하지 않는다.
- 현재 실패 목록: `docs/AI/HeavyChargeValidation.md`의 18개 목록과 동일하다. GiungTestScene Player 입력 에셋 참조 누락 16개, `PlayerPassiveSkillTests.OutsideRangeOrViewportDoesNotConsumeReadyShot`(탄환 0 기대/1 관측), `PlayerStatusTests.KeyboardSubmitCanEnterAdjustAndLeaveOptionsWithoutLosingSelection`(MasterVolume 대신 OptionsButton 선택). EnemyEXP 기준의 CombatPausePopup 중복 등록 실패는 병합 결과에서는 통과했다. 서로 다른 시점의 18개 실패를 같은 목록이라고 취급하지 않는다.
- 비교 자료: `.utmp/g/merge-enemy-baseline.xml`, `merge-combined-suite.xml`, `merge-skill-baseline.xml`과 대응 로그(Git 제외). 복사본 PlayFromTitle에만 batchmode guard를 넣었고 원본 씬·프리팹·Project Settings·패키지는 Unity로 자동 저장하지 않았다. 원격 push는 이 요청에서 수행하지 않는다.
- 독립 리뷰: 자동 병합 교차 부분의 DNA+HP 표시, EXP+스킬 모델, 삭제된 스크립트 참조, 씬 연결, WorldWrap 폐기·Restart 처리 보존을 확인했다. 추가 회귀나 자동 병합 결함 지적은 없었다. Unity 직렬화 파일의 원래 빈 값 뒤 공백을 보존하며 문서 충돌 해결에 공백 일괄 정리를 섞지 않았다.
- 사용자 확인 순서: main에서 Unity 임포트/컴파일 완료 → `Tools > Play From Title` 체크 시 해제 → MainTestScene Play → N_Attack 약공격 발사와 C_Attack 홀드/방향/단계 표시·해제 확인 → 적 처치 시 DNA 드롭 확인 → 사망 후 Game Over Restart 반복. 정상 결과는 불꽃 탄환·차징 표시가 동작하고, DNA가 생성되며, Restart 후 새 플레이어로 재진입하는 상태다. DNA 유도 거리/속도/EXP가 0이면 드롭 이후 자동 유도·EXP 증가를 기대하지 않는다. 오류 시 Console 첫 오류, Player의 입력 에셋·버튼 참조·MP, EnemyHealth의 픽업 프리팹 연결을 확인한다.
- 남은 검증/다음 작업: 원본 에디터의 병합 후 실제 UI 입력·터치와 Android 빌드/기기 확인. 강공격의 실제 피해·정식 스킬 실행은 이 브랜치에서도 후속이며 차징 기반을 완료된 피해 구현으로 취급하지 않는다. 기존 GiungTestScene 입력 참조·테스트 격리 실패는 별도 범위로 남긴다.

## 2026-11-04 Restart 네이티브 교착 조사 및 Burst 생성 DLL 복구

- 시작 상태: `EnemyEXP`, HEAD `b5e1ad3`. WorldWrap 삭제·MainTestScene 컴포넌트 제거·기존 테스트 삭제·인수인계 변경·사용자 복구 씬과 meta를 보존했다. WorldWrap은 복원하지 않았다.
- 시작 오류 확정 원인: 사용자 첨부 `Failed to find entry-points / Mono.Cecil.AssemblyResolutionException`의 대상인 `Library/ScriptAssemblies/Unity.RenderPipelines.Core.ShaderLibrary.dll`은 4,608바이트 파일이 있지만 PE 헤더가 손상돼 .NET에서 Unknown file format으로 거절됐다. ScriptAssemblies의 다른 DLL 헤더는 정상이었다. 같은 프로젝트 `Library/Bee/artifacts/1900b0aE.dag/post-processed/`의 동일 어셈블리는 정상이어서 손상본을 별도 보관 후 이 파일 하나만 복구했다. 복구 후 어셈블리 이름 읽기와 SHA-256 일치를 확인했고, 실제 에디터의 후속 컴파일·도메인 리로드에서 Burst 오류가 새로 발생하지 않았다. 손상 원인 자체(강제 종료 등)는 확정하지 않았다. 전체 Library 삭제·패키지/Unity 버전 변경은 하지 않았다.
- Restart 재현: 실제 원본 에디터(6000.5.0f1, Direct3D12)에서 적이 스폰된 MainTestScene의 사망·Restart 버튼 입력 후 정지를 관찰했다. 임시 단계 로그상 scene/pool/UI/sound Clear가 모두 종료되고 native LoadScene(MainTestScene)이 반환된 후 다음 씬 완료 이벤트와 heartbeat가 중단됐다. 로그를 읽을 때 이번 세션의 최신 파일은 `%LOCALAPPDATA%/Unity/Editor/Editor.log`였으며, 프로젝트 `Logs/Editor.log`는 09:53 시점의 오래된 파일이었다. 파일 시각을 먼저 확인해야 한다.
- 네이티브 스택: 메인 스레드가 `DelayedDestroyCallback → SpriteRenderer.MainThreadCleanup → AssetChangedNotifier.UnsubscribeFromAll → PersistentManager.Lock`에서 대기했다. 동시에 로딩 스레드는 `PreloadManager → LoadSceneOperation → RenderSettings.Transfer → PersistentManager.PreallocateObjectThreaded → SetObjectLockForRead`에서 대기했다. 종료·스레드 대기는 로컬 PDB로 확인했으며 사용자 에디터는 강제 종료하지 않았다. 증거는 지연 삭제와 새 씬 읽기의 잠금 교착을 가리킨다. 단순 GPU 정지나 WorldWrap 원인으로 단정하지 않는다.
- 수정: GameManager 결과 화면 전환만 `SceneManagerEx.PrepareSceneLoad`로 검증·정리를 먼저 수행하고, 기존 Managers 소유 코루틴에서 한 프레임 뒤 실제 LoadScene을 시작한다. 이는 임의 시간 지연이 아니라 예약된 Destroy를 끝낼 프레임 분리다. 기존 public LoadScene/LoadSceneAsync API 동작과 기존 isTransitioning 가드를 보존한다. 잘못된 씬의 동기 예외 및 다음 프레임의 실제 로드 예외 모두 기존 시간 배율·재시도 가드를 복구한다.
- 회귀: `RestartSceneTransitionTests.RestartButtonAfterSpawningEnemiesCanReloadThreeTimes` 추가. 실제 MainTestScene에서 적 스폰, 렌더러 등록 프레임, 플레이어 사망, 직렬화된 Restart 버튼 이벤트, 이전 적 삭제 완료·이전 씬 유지 프레임, 새 씬 진입을 3회 검사한다. 수정 전 프레임 보장 조건에서 1개 실패, 수정 후 Direct3D12 활성화 검증 복사본에서 **1/1 통과**, exit 0. batchmode 스트레스만으로는 원래 네이티브 교착이 재현되지 않아, 실제 에디터 스택과 프레임 순서 검증을 함께 근거로 사용했다. `GameResultFlowTests`의 단일 프레임 완료 가정은 씬 교체 완료를 제한 시간까지 기다리도록 수정했다.
- 전체 테스트: 최종 코드의 Unity 6000.5.0f1 컴파일 및 PlayMode **181개 중 163 통과/18 실패**, 생략 0, exit 2. 기존 삭제 후 기준(180개 중 162 통과/18 실패)과 실패 18개의 이름·원인이 동일하고 새 실패는 없다. 아래 과거 조사에 기존 실패의 전체 이름과 원인이 기록돼 있다. 새 Restart 회귀는 전체 실행에서도 통과했다. 생성물 `.utmp/g/restart-barrier-before.xml`, `restart-after.xml`, `restart-final-suite.xml` 및 로그. 로컬 진단 스택·손상 DLL 보관본은 `.utmp/RestartInvestigation`에 있으며 Git 제외다.
- 임시 진단 정리: `RestartInvestigationProbe.cs`와 meta, `[RestartProbe]` 런타임 로그를 모두 제거했다. 진단 중 비활성 창에서도 Play를 진행하기 위해 바꾼 runInBackground는 프로세스 내 런타임 값이며 ProjectSettings의 원래 0은 유지했다. 원본 에디터가 이미 교착돼 실행 중인 메모리에는 제거된 진단 코드가 남을 수 있으므로 재실행 후 확인해야 한다. 씬·프리팹·Project Settings·패키지의 이번 요청 추가 변경은 없다.
- 사용자 확인 완료: 사용자가 Unity 종료·재실행 후 **“시작 오류 없고 Restart도 정상”**이라고 확인했다. 확인 절차는 컴파일 완료 → Console의 ShaderLibrary/Burst 시작 오류 확인 → MainTestScene Play → 적 접촉 사망 → Game Over의 Restart 반복이다. 정상 결과는 시작 오류가 없고 재진입 뒤 새 플레이어 이동이 가능한 상태다. 다시 정지하면 강제 종료 전에 정지 단계와 최신 Editor.log/네이티브 스택을 수집한다. Android 빌드·기기는 미검증이다.
- 독립 코드 리뷰: 실제 변경 파일의 검증·정리 프레임 분리, 기존 공개 API 보존, 중복 전환 가드, 동기/지연 예외 복구, 테스트 정리를 확인했고 추가 수정이 필요한 결함은 없었다. `git diff --check` 통과.
- 다음 우선순위: WorldWrap 폐기 상태를 유지한다. 별도 요청 시 기존 GiungTestScene Input Action Asset 참조 누락 16개 및 팝업 관련 2개 테스트 실패를 조사한다. 운영용 전체 카탈로그·번들·Android 빌드·기기 검증은 남아 있다.

## 2026-11-04 사용자 요청으로 무한 맵 구현 폐기

- 현재 결정: WorldWrap2D 기반 무한 맵을 전부 폐기했다. 아래 세 개의 관련 항목은 과거 조사 기록이며, 경계 래핑·시각 복제·World Bounds 설정을 다시 구현하거나 복원할 지침이 아니다.
- 시작 상태: `EnemyEXP`, HEAD `b5e1ad3`. 이전 작업의 WorldWrap 수정·새 전용 테스트와 기존 사용자 삭제 `WorldWrap2DRestartTests.cs`가 있었고, 새 사용자 파일 `Assets/_Recovery/0 (1).unity` 및 meta가 있었다. 기존 테스트 삭제는 유지했다.
- 제거: `Assets/0.Scripts/Game/WorldWrap2D.cs`와 meta, 새 WorldWrap 전용 테스트 3개와 meta. MainTestScene과 복구 씬에서는 WorldWrap2D MonoBehaviour YAML 블록과 플레이어의 컴포넌트 목록 항목만 제거했다. 복구 씬의 나머지 바이트와 meta, 기본 Ground 타일맵·배치, DNA 드롭·EXP 픽업 코드는 보존했다.
- 현재 동작: 맵 경계를 넘어도 반대편으로 순간이동하지 않고 주변 8장 타일맵을 생성하지 않는다. 맵 밖 이동 제한이나 새로운 경계 처리는 추가하지 않았다.
- 검증: Assets 전체 WorldWrap 이름·스크립트 GUID 참조 0건, 씬의 제거 컴포넌트 fileID 참조 0건, `git diff --check` 통과. 두 씬에서 해당 컴포넌트와 목록 항목을 제거한 것 외의 바이트·복구 씬 meta는 작업 직전과 동일함을 대조했다. 별도 전체 프로젝트 복사본에서 Unity 6000.5.0f1 컴파일 및 삭제 후 PlayMode **180개 중 162 통과/18 실패**, 생략 0, exit 2. 실패 18개는 아래 과거 조사에 명시한 기존 실패와 이름·원인이 동일하며 새 실패는 없다. 결과 파일은 `.utmp/g/removal-suite.xml`, 로그는 `removal-suite.log`(Git 제외). 이전의 5/5 통과 기록은 삭제 전 코드에 대한 기록으로 재사용하지 않는다.
- 다음 확인: Unity 임포트·컴파일 완료 → `Tools > Play From Title` 체크 시 해제 → `Assets/9.Scenes/MainTestScene.unity` 열기 → `Player Target` Inspector에서 WorldWrap2D/Missing Script가 없는지 확인 → Play. 기존 경계를 넘어도 순간이동·반복 맵 생성이 없어야 한다. 적 접촉으로 사망 후 Game Over의 Restart를 선택해 재진입과 정상 이동을 확인한다. 오류 시 Console 첫 오류와 Missing Script 위치를 확인한다. 실제 에디터 정지 재발 여부·화면·Android 빌드·기기는 별도 확인이 필요하다.

## [폐기된 구현 기록] 2026-11-04 사망 물리 콜백의 WorldWrap2D 정리 오류 조사

- 시작 상태: `EnemyEXP`, HEAD `b5e1ad3`. 사용자 변경으로 `Assets/Tests/PlayMode/WorldWrap2DRestartTests.cs`가 이미 삭제돼 있었으며 복원하지 않았다. 씬·프리팹·Project Settings·패키지는 원본에서 변경하지 않았다.
- 조사 대상: `dec1a74`(DNA 드롭/무한 맵), `b5e1ad3`(Restart 정지 대응). 후자에서 `UNITY_EDITOR`이면 Play 중에도 `DestroyImmediate`를 호출하도록 바뀌었다. 실제 `Logs/Editor.log`와 사용자 스택에서 `EnemyContactDamage → Player.TakeDamage → SetActive(false) → WorldWrap2D.OnDisable` 경로로 삭제가 거부됨을 확인했다. 실패 후에도 사본 목록·루트 참조를 비우므로 사망 시 정리되지 않은 맵이 남을 수 있다. DNA 드롭 코드가 이 오류를 발생시킨다는 근거는 없다.
- 수정: `WorldWrap2D.ClearVisualCopies`에서 루트를 비활성화하고 자식 8장을 루트와 함께 한 번에 정리한다. 에디터도 `Application.isPlaying`일 때 `Destroy`를 쓰며, Play 밖에서만 `DestroyImmediate`를 쓴다. 프레임당 사본 1장 생성과 경계 래핑은 유지한다.
- 회귀 테스트: 새 `WorldWrapPhysicsCleanupTests` 4개(실제 Collision2D 콜백 중 비활성화+timeScale 0, 같은 프레임 재활성화 3회, 생성 도중 파괴, 씬 언로드 3회). `WorldWrapContactDisableProbe`는 테스트 어셈블리에만 둔다. 기본 Assembly-CSharp 타입은 reflection으로 접근해 기존 asmdef 구조를 바꾸지 않는다. `WorldWrapGameRestartTests`는 실제 MainTestScene에서 사망/Restart 3회 경로를 검사한다.
- 실행 검증: 별도 최소 프로젝트, Unity 6000.5.0f1에서 수정 전 4개 중 1개가 사용자와 동일한 물리 콜백 DestroyImmediate 오류로 실패(3개 통과), 수정 후 **4/4 통과**, exit 0. 전체 프로젝트 복사본에서 새 테스트를 포함한 PlayMode 185개 실행: HEAD의 수정 전 WorldWrap 코드 **166 통과/19 실패**, 최종 코드 **167 통과/18 실패**, 생략 0, 양쪽 exit 2. 사라진 실패는 물리 콜백 테스트 1개뿐이며 나머지 18개는 이름·실패 원인이 동일하다. 최종 WorldWrap 테스트 **5/5 통과**(실제 MainTestScene의 TakeDamage/RestartGame 직접 호출 3회 포함). 실제 접촉·버튼 입력·화면은 수동 확인이 필요하다. 원본 사용자 에디터를 추가로 열지 않았고, 복사본 PlayFromTitle 초기화에만 batchmode guard를 넣었다.
- 검증 자료 위치(생성물, Git 제외): `.utmp/WrapCleanupCheck/before.xml`, `after.xml`, `.utmp/g/baseline-suite.xml`, `final-suite.xml` 및 각각의 로그. 영속 검증 요약은 이 항목의 수치와 실패 목록을 기준으로 한다. 초기 sandbox 검증은 라이선스 연결에서 진행되지 않아 별도 검증 프로세스를 경로 대조 후 종료했고, 권한 제한 밖의 독립 복사본에서 실제 테스트를 수행했다.
- 기존 실패 16개는 `Player requires an Input Action Asset reference.`로 GiungTestScene 진입 중 발생한다. `CombatPopupSceneTests`: `BossFightKeepsTimerPausedButCombatResumesAfterBack`, `BringingAnOpenPausePopupToFrontRestoresButtonFocus`, `KoreanLabelsRenderAndLevelContentRemainsEmpty`, `PausedPlayerDoesNotStartAutoAttackWhenCooldownReady`, `PopupRaycastBlocksWorldAndBackWorksWhilePaused`, `SceneButtonsFreezeCombatAndResumeOnlyAfterBothPopupsClose`, `SceneUnloadReleasesPauseAndSceneOwnedPopupInstances`. `GameResultFlowTests`: `ActualDeathNotificationIsSentOnce`, `ActualPlayerDeathReachesDefeat`, `DeathWinsWhenBothSignalsArriveInSameFrame`, `InvalidRestartPreservesResultAndAllowsRetry`, `RestartReturnsToGiungWithFreshStateAndOwnedManagers`, `RestoringLoadingRouteReachesMainWithPreparationReady`, `ReturnToTitleCleansPopupsPoolAndSound`, `VictoryClosesBothPopupsAndFocusesResult`. `PooledEnemySpawningTests.GiungSceneUsesPoolAndBossPauseReturnsNormalEnemies`.
- 기존 실패 나머지 2개: `PlayerStatusTests.ActualPausePrefabKeepsPauseThroughOptionsAndResumesOnBack`(CombatPausePopup 중복 등록), `PlayerStatusTests.KeyboardSubmitCanEnterAdjustAndLeaveOptionsWithoutLosingSelection`(MasterVolume 대신 OptionsButton 선택). 이번 맵 정리 수정 범위에서는 변경하지 않았다.
- 판단 제한: 이전 항목의 “지연 Destroy가 에디터 정지의 원인”이라는 설명은 실행 검증 없이 기록된 가설이었고 확정 사실로 사용하면 안 된다. 실제 씬의 사망/Restart 3회 자동 테스트는 수정 전에도 통과했으므로 사용자 환경의 에디터 전체 멈춤 자체는 이번 batchmode 검증에서 재현되지 않았다. 물리 오류의 원인과 수정 효과만 확정할 수 있다. 화면 이음새·Android 빌드·기기는 미검증이다.
- 독립 리뷰: 런타임 변경에 추가 지적 없음. 실제 씬 테스트의 종료 후 씬·영속 루트 정리 누락 1건을 수정하고 재검토 완료. 최종 테스트는 이 정리와 정상 정보 로그를 실패로 취급하던 검사 제거까지 반영한 코드로 실행했다. `git diff --check` 통과.
- 다음 우선순위: 아래 사용자 확인 절차로 원본 에디터의 실제 사망/Restart 정지 재발 여부 확인. 재발하면 클릭 전후 마지막 Console/Editor 로그와 에디터 스택을 수집해 씬 정리·새 맵 생성 중 정지 단계를 분리한다. 별도 작업으로 GiungTestScene 입력 참조 누락과 팝업 테스트 기존 실패 18개를 조사한다.
- 사용자 확인: Unity 컴파일 완료 → `Tools > Play From Title` 체크 시 해제 후 `Assets/9.Scenes/MainTestScene.unity` 열기 → Play → 적 접촉으로 실제 사망 → Game Over의 Restart 선택을 3회 반복 → Play 중지/재진입. 사망 프레임 다음에 `WorldWrap Visuals`가 제거되고, 재시작 뒤 루트 1개와 자식 8개가 다시 생성되며 플레이어 이동/경계 래핑이 동작해야 한다. Console에 물리 콜백 DestroyImmediate 오류가 없어야 한다. 재발 시 첫 오류와 마지막 정상 동작(사망/클릭/씬 로딩/새 플레이어 생성 중 어느 단계인지)을 기록한다. 정지 상태에서 사용자 에디터를 강제 종료하거나 미저장 씬을 덮어쓰지 않는다.
- 자동 테스트 메뉴: `Window > General > Test Runner > PlayMode`에서 `WorldWrapPhysicsCleanupTests`, `WorldWrapGameRestartTests` 실행. 환경에 따라 `Window > Test Runner`로 표시될 수 있다.

## [폐기된 구현 기록] 2026-11-04 WorldWrap2D 리스타트 시 Unity 정지

- 시작 상태: `EnemyEXP`, HEAD `dec1a74`. `main`에는 없고 이 브랜치의 `WorldWrap2D`만 해당.
- 원인: MainTestScene Ground 타일맵(약 2,262칸) Grid를 Play 진입 때 8장 동기 `Instantiate`하고, Play 종료·씬 리스타트 때 `Destroy` 지연 정리에 의존했다. 대용량 Tilemap 사본이 한 프레임에 생성·반쯤 남은 채로 정리되면 에디터까지 멈춘 것처럼 보인다.
- 수정: `Assets/0.Scripts/Game/WorldWrap2D.cs`에서 래핑은 즉시 유지하고, 시각 복제는 프레임당 1장 생성. 사본은 `DontSave`로 씬에 저장되지 않게 하며 `WorldWrap Visuals` 아래에 둔다. `OnDisable`에서 코루틴 중지 후 에디터는 `DestroyImmediate`로 즉시 제거. 사본의 Collider/Rigidbody/MonoBehaviour는 제거해 게임플레이 중복을 막는다.
- 회귀 테스트: `Assets/Tests/PlayMode/WorldWrap2DRestartTests.cs` — 비활성/재활성/파괴 후 `(Wrap …)` 사본과 `WorldWrap Visuals`가 남지 않는지 검사.
- 검증: 코드 정적 확인. batchmode Unity는 라이선스 없음(exit 198)으로 테스트 실행 실패. 에디터 Play 확인은 사용자 환경에서 필요. 실행한 통과 테스트 0개.
- 확인 순서: EnemyEXP에서 Unity로 MainTestScene → Play → 가장자리 통과해 반대편·바닥 반복 확인 → Game Over 리스타트 또는 Play 중지 후 다시 Play. Hierarchy에 `Ground (Wrap …)` / `WorldWrap Visuals`가 Play 종료 후 남지 않고, Unity가 멈추지 않으면 정상. 오류 시 Console 첫 줄과 Player Target의 WorldWrap2D Source Tilemap 연결을 본다.

## [폐기된 구현 기록] 2026-11-04 MainTestScene 반복 맵과 플레이어 경계 래핑

- 작업 시작 시 `EnemyEXP`, HEAD `1952999`. 적 EXP DNA 변경이 작업 트리에 이미 있어 보존했다. MainTestScene은 작업 전 미변경 상태였다.
- `Assets/9.Scenes/MainTestScene.unity`의 `Player Target > WorldWrap2D`가 플레이어 경계 래핑과 반복 타일맵 복제를 담당한다. 경계는 Inspector의 `World Bounds` Rect(X/Y/Width/Height, 월드 좌표)로 지정하며 현재 기본값은 타일맵 크기에 맞춘 (-37, -21, 67, 37)이다. 플레이어가 x/y 경계를 넘으면 반대편 좌표로 래핑한다. Scene 뷰에서 Player Target을 선택하면 청록색 와이어 사각형과 크기 라벨이 보인다.
- 타일맵 Grid는 8방향으로 런타임 복제되어 경계 바깥을 채운다. 실행 중 원본 맵을 설정한 Rect 중앙에 정렬하며, Rect 크기가 실제 타일맵 크기와 다르면 연속 이음새가 맞지 않을 수 있어 경고를 남긴다. 복제 오브젝트는 플레이어 오브젝트가 파괴될 때 정리되며 씬 파일에는 원본 Ground와 플레이어 컴포넌트만 저장된다.
- 확인 순서: Unity 임포트/컴파일 후 MainTestScene의 Hierarchy에서 `Player Target` 선택 → Inspector의 `World Bounds`에서 X/Y/Width/Height 조정 → Scene 뷰의 청록색 사각형이 경계와 일치하는지 확인 → Play → 기존 이동 입력으로 가장자리/모서리를 통과한다. 반대편에서 나타나고 바닥이 이어져야 한다. Play 종료/재시작 후 `Ground (Wrap …)` 런타임 복제물이 남지 않아야 한다. 오류 시 Console 첫 오류, Source Tilemap 연결, Rect와 타일맵 크기 일치 여부를 확인한다.
- 검증: 코드·씬 연결과 `git diff --check` 정적 확인. Unity 컴파일/Play 및 경계 타일의 실제 화면 이음새는 확인하지 않음. 테스트 추가/실행 0개.
- 다음 작업: 위 Inspector·Scene 뷰·Play 절차로 경계 크기 조정과 가장자리 이음새를 확인한다. 적과 투사체 등 다른 월드 오브젝트의 래핑은 이번 범위에 추가하지 않았다.
- 후속 문서화: `WorldWrap2D.cs`의 필드와 Unity 생명주기 메서드, 경계 계산·래핑·타일맵 복제·Scene 기즈모·정리 코드에 한국어 설명 주석을 추가했다. 런타임 동작은 변경하지 않았다.

## 2026-11-04 ExperiencePickup 참조 컴파일 오류 수정

- 사용자 보고: `FindFirstObjectByType<PlayerData>()`가 더 이상 사용되지 않는다는 표시와 `ExperiencePickup` 이름을 찾지 못하는 오류.
- 원인: `EnemyHealth`는 `EnemyMvp.Runtime` asmdef 안에 있고 `ExperiencePickup`은 기본 `Assembly-CSharp`에 있어, asmdef가 기본 어셈블리 타입을 직접 참조할 수 없었다.
- 수정: `EnemyMvp.Runtime`에 `IExperiencePickup` 계약을 추가하고 `ExperiencePickup`이 구현하도록 변경. `EnemyHealth`는 인터페이스만 참조해 픽업 목표를 설정한다. 검색 API는 `FindAnyObjectByType<PlayerData>()`로 변경했다.
- 검증: Unity Editor에서 강제 스크립트 재컴파일 및 도메인 리로드 완료(리로드 프로파일 약 10.4초). 최신 `Logs/Editor.log`에서 `ExperiencePickup`/`IExperiencePickup` 관련 컴파일 오류가 더 이상 보이지 않음. Unity 테스트/Play는 실행하지 않음. `CombatPopupController.cs`의 `FindObjectsByType<T>(FindObjectsSortMode)` obsolete 경고는 별도로 남아 있음.
- 다음 확인: 앞 항목의 DNA 드롭/유도 절차를 진행한다. 해당 경고는 이번 픽업 오류와 별개이므로 별도 정리 작업에서 다룬다.

## 2026-11-04 적 사망 EXP DNA 픽업

- 시작 상태: `EnemyEXP`, HEAD `1952999`, 작업 트리에서 이 작업 전에는 변경 없음. 작업 범위는 적 사망 시 `Ingame_DNA_0` 생성과 플레이어 EXP 획득 반경/유도/회수 연결.
- 완료: `Assets/1.Prefabs/Ingame_DNA_0.prefab`을 기존 `Ingame_DNA_0` 스프라이트로 생성하고 trigger collider와 `ExperiencePickup`을 추가. `EnemyHealth` 사망 시 연결된 프리팹을 사망 위치에서 생성하며, `EnemyFollow.Target`을 픽업에 넘김. EnemyMvp·ZombieHound·BossMvp의 `EnemyHealth`에 해당 프리팹 참조를 연결.
- `PlayerData.experiencePickupDistance`를 추가. 픽업은 플레이어 중심의 설정 거리 안에서 `attractionSpeed`로 이동하고, 플레이어와 접촉하면 설정된 `experienceAmount`를 `PlayerData.AddEXP`로 더한 뒤 사라짐. EXP 요구량을 넘는 값은 현재 모델 계약대로 보존.
- 기획 수치는 미정으로 합의됨: 플레이어 획득 거리, 프리팹 유도 속도, DNA당 EXP를 Inspector 설정으로 노출하고 모두 0으로 둠. 값이 설정되기 전에는 자동 유도/EXP 증가는 작동하지 않음.
- 검증: 코드·프리팹 참조 정적 확인 및 `git diff --check` 통과. Unity 자동 테스트와 에디터 컴파일/Play 검증은 실행하지 않음. `.meta` GUID 및 프리팹 Inspector에서 실제 참조, Trigger 수집 동작은 다음 확인 필요.
- 다음 확인: Unity 임포트/컴파일 후 `Ingame_DNA_0` 프리팹의 Experience Amount와 Attraction Speed, PlayerData의 Experience Pickup Distance를 기획값으로 입력한다. Play에서 적 처치 → 사망 지점 DNA 생성 → 반경 밖에서는 정지 → 반경 안에서는 플레이어로 이동 → 접촉 시 EXP와 HUD 갱신을 확인하고 Console을 확인한다.

## 2026-11-03 EnemyMvp 애니메이션 및 유실 설정 복원

- 시작 상태: EnemyEXP,MAP, HEAD b71b791. Git 변경은 Assets/_Recovery 및 meta만 있었고 이전 대화에서 추가한 애니메이션과 사용자 수정이 사라진 상태였다. _Recovery는 보존했다.
- 복원: Zombie/Animator에 8방향 대기 4프레임·이동 8프레임의 12fps 루프 클립 16개와 Zombie.controller 재생성. EnemyMvp에 Animator와 기존 EnemyDirectionAnimator 연결. 대기·이동 상태 Speed 0.5로 실효 6fps(프레임 간격 약 0.167초).
- 대화에서 확인한 사용자 설정 복원: EnemyMvp의 남쪽 좀비 스프라이트, maxHealth 10, 빨간 피격 색, 콜라이더 oldSize 0.3×0.6, EnemyHealth UI 헤더. 콜라이더 실제 크기와 이동 속도 3 유지. 컴포넌트 직렬화 순서는 현재 순서 유지. 씬과 복구 파일은 수정하지 않음.
- 검증: 클립 16개·소스 스프라이트 96개 참조와 컨트롤러 참조 16개, Speed 0.5 두 상태, 프리팹 ID 중복 없음 검사 통과. Unity 테스트 0개. 에디터 임포트·컴파일·재생 및 빌드·기기 미검증. 이전 Unity 먹통 원인은 확정하지 못함.
- 다음 확인: Unity 임포트 완료 → Assets/1.Prefabs/EnemyMvp 선택 → Animator Controller Zombie, EnemyDirectionAnimator 연결, EnemyHealth Max Health 10과 빨간 Hit Color 확인 → MainTestScene 등 EnemyMvp 사용 씬에서 Play → 8방향 추적 중 이동 모션, 정지 시 대기 모션을 느리게 반복하는지 확인. 오류 시 Console과 Controller 참조 확인. 모르는 미저장 씬 변경은 이 복원에 포함되지 않음.

## 최신 작업 상태 — 2026-11-03 강공격 차징 기반 완료

- `docs/AI/HeavyChargeHandoff.md`, 사용법 `docs/AI/HeavyCharge.md`, 상세 검증 `docs/AI/HeavyChargeValidation.md`를 함께 읽는다. 아래의 ‘종료 요청: 구현 중’ 기록은 이전 세션의 역사이며 현재 상태가 아니다.
- 시작/종료 브랜치 `feat/PlayerSkill`, HEAD `526aaf6` (`강공격 작업중`), 시작 작업 트리 깨끗함. 이전 초안은 이미 커밋되어 있었다. 이번 작업은 미커밋으로 유지했으며 브랜치 전환 없음.
- PlayerView의 빠진 SetHeavyChargeIndicator를 구현했다. 재사용하는 LineRenderer 화살표가 청록/노랑/주황으로 세 단계를 표시하고 진행도에 따라 길이가 늘어난다. 해제/취소/비활성화 시 숨김, Dispose 시 자식과 Material 정리. 이 길이는 피해 범위가 아니다.
- MainTestScene에 C_Attack Button452539071과 승인 설정 MP10/단계0,.4,.8초/증분.1,.1,.5/SuperArmor=false만 13줄 추가했다. 새 런타임3·테스트2개의 Unity 생성 meta를 반영했다. 기존 GUID·다른 씬·프리팹·설정·패키지 보존.
- 리뷰 결함4개를 실패 테스트로 재현 후 수정: 정지 중 Q 해제 즉시취소, 키 해제와 동시 입력된 실제 방어/회피 우선취소, 포커스 복귀 후 누락된 PointerUp 예약 정리, 조이스틱 중립에서 마지막 실제 각도 유지. 실패한 회피는 유지하고 취소 MP는 반환하지 않는다.
- Unity6000.5.0f1 별도 전체 자산 검증본에서 C# 컴파일 성공. 최종 차징 **32/32 통과**(단위12+통합20). 전체 PlayMode **249개 중231통과/18실패/생략0**. HEAD 입력 코드를 검증본에만 적용한 기준 비교는227통과/22실패였고, 차징4개만 통과로 바뀌었으며 나머지18개는 같은 실패다. 원래 HEAD는 View 메서드가 없어 컴파일 불가이므로 기준 비교에도 완성 View를 유지했다.
- 기존18실패: GiungTestScene Player의 InputAction 참조 누락으로 CombatPopupSceneTests7/GameResultFlowTests8/풀링 씬1, 전체 실행 시 이전 씬 카메라·탄환 영향 PlayerPassiveSkillTests1, EventSystem 포커스 간섭 PlayerStatusTests1. 이름과 실제 메시지는 HeavyChargeValidation.md에 기록. 이번 차징 범위 밖의 씬/기존 테스트를 일괄 수정하지 않았다.
- 별도 전체 자산 검증본에서 MainTestScene을 실제 PlayMode 로드해 직렬화된 C_Attack의 PointerDown/Up → MP10 차감 → 3단계/1.7배 해제 → 표시 숨김을 확인했다. 씬 연결 smoke **1/1 통과**. 원본 에디터 수동 조작/실제 터치 검증은 아니다.
- 그래픽 사용 오프스크린 화살표 검증1/1 통과 및 PNG 직접 확인. 독립 리뷰4건 모두 수정·재검증. 실제 원본 에디터 수동 플레이/실제 터치·Android/실제 카탈로그·번들은 미검증. 실제 피해·스킬ID·공격 애니메이션·그로기는 승인된 후속 범위다.
- 직접 확인: Tools > Play From Title 끄기 → MainTestScene Play → C_Attack 홀드 → MP10 한 번 차감·청록→.4초 노랑→.8초 주황·이동 고정/조준 변경 → 해제 시 숨김·이동/패시브 복구. PC는 PlayerController2D를 Play 중 끄고 Q+이동 키. 방어/회피 성공·피격/사망·정지 중 해제/포커스 취소도 확인한다. 오류 시 Console 첫 새 오류와 C_Attack 참조/Configured/배열/MP/입력 소스를 확인한다. 자세한 순서는 HeavyCharge.md.
- 다음: 사용자 실제 조작 피드백 확인. 별도 작업으로 기존 씬 입력 연결/테스트 간 간섭18개를 정리하고, 정식 테이블이 준비되면 강공격 결과 이벤트를 실제 스킬 실행에 연결한다. 미정 수치·보상·피격 경직·그로기 조건은 임의 구현하지 않는다.

## 이전 세션 기록 — 2026-11-03 종료 요청: 강공격 차징 구현 중

**다음 세션은 이 절과 `docs/AI/HeavyChargeHandoff.md`부터 읽는다.** 사용자가 컴퓨터를 끄기 위해 작업을 중단하고 인수인계를 요청했다. 강공격은 아직 완료/컴파일 검증되지 않았다. 아래의 이전 완료 기록을 현재 차징 변경의 통과 결과로 쓰지 않는다.

- 실제 확인한 상태: `feat/PlayerSkill`, HEAD `3da8308` (`테스트용 불꽃 탄환`). 앞선 약공격·패시브·보스 HP 수정은 이 커밋에 포함되어 현재 작업 트리 변경 목록에는 없음. 다음 세션에서도 git 상태를 새로 확인한다.
- 미커밋 변경: Player.cs 및 Mobile/PlayerController2D.cs. 미추적: Player.HeavyCharge.cs, PlayerHeavyCharge.cs, PlayerHeavyAttackButton.cs, PlayerHeavyChargeTests.cs, PlayerHeavyChargeIntegrationTests.cs, 강공격 계획 문서. 이 인수인계 문서 변경도 추가됨. reset/clean/restore 또는 브랜치 전환으로 없애지 않는다.
- 승인 완료: 차징 중 이동 차단·조준 변경 허용. 방어/회피/피격 취소 시 MP 반환 없음. 테스트 MP10, 단계 진입0/.4/.8초, 누적 배율1.1/1.2/1.7. 이 수치는 Inspector에서 변경 가능하게 한다. 정식 데이터 테이블 연결은 준비될 때까지 미룬다.
- 구현 초안: 비용1회/스냅샷/3단계/해제 결과/취소 엔진, C_Attack 포인터 bridge, Player partial 연결, 모바일 이동·조준 분리까지 작성. 실제 강공격 피해/스킬 ID/공격 애니메이션/그로기는 이번 기반 범위가 아님.
- **현재 막힌 지점:** Player.HeavyCharge.cs가 호출하는 `PlayerView.SetHeavyChargeIndicator`가 아직 구현되지 않음. 현 소스는 컴파일 가능한 완료 상태가 아니며 실제 변경 후 컴파일은 아직 실행하지 않았다. PlayerView 표시/정리, MainTestScene의 C_Attack 참조와 승인 설정, 새 파일 meta가 미완료.
- 검증: 구현 전 새 단위 테스트12개 모두 실패(차징 타입 부재)를 확인한 것뿐. 구현 후 재컴파일/통과 테스트/통합 테스트/리뷰는 미실행. 마지막 상태 확인 시 실행 중 Unity 프로세스 없음. 컴퓨터 종료/재시작 명령을 실행한 적 없음.
- 다음 순서: 표시 메서드와 정리 구현 → C_Attack/테스트 설정 최소 연결 → meta 준비 → 별도 검증 프로젝트에 최신 파일 반영 → 차징 단위·통합 및 관련 회귀 테스트 → 코드 리뷰/수정 → 실제 확인 절차·Handoff 갱신. 상세 API/파일/주의점은 HeavyChargeHandoff.md에 기록함.

## 2026-11-03 첫 약공격 불꽃 탄환 연결

- 사용자 요청으로 이전 작업순서1(병합 전체 선행 재검증)을 생략하고2(첫 스킬 연결)를 진행했다. 시작/현재 `feat/PlayerSkill`, HEAD `ccac76f`, 시작 작업 트리 깨끗함. 임의 브랜치 전환·커밋 없음.
- 사용자 확정: 불꽃 탄환10001, MP10, 피해10, 기존 Bullet 재사용+임시 빨간 원, 기존8방향 Attack 프레임, 모바일 버튼 N_Attack. 기타 미정 스킬 수치를 채우지 않았다.
- Data.SkillData에 ActiveConfigured/MPCost/BaseDamage를 추가하고 기존 DamageMultiplier와 함께 실행 설정을 검증한다. PlayerLightSkill이 보유/약공격 장착·리소스·애니메이션·MP를 확인한 뒤 방향/피해/속도/타이밍을 캡처해 시전한다. 메타데이터만 있는 스킬은 무소모·미발동.
- PlayerView와 LightAttackAnimationState가 Animator의 실제 시작/진행/종료를 실행 ID로 연결한다. 초기 즉발 시점0에서 풀의 빨간 탄환을 한 번 발사하고 상태 종료 시 잠금을 해제한다. 약공격 중 이동/공격/방어/회피 거절, 중복/예약 입력 방지, 정지·사망·비활성화/Animator중단 정리. MP 알림 중 pause/Animator무효화는 시작 전 환불하며 수락한 설정은 스냅샷으로 유지한다.
- 기존 Player/Attack을 선택 복제해 PC 입력을 재사용했다. N_Attack은 런타임 PointerDown/Submit bridge로 같은 API를 호출한다. Touchscreen의 일반 tap 입력은 중복 처리하지 않으며 Mouse는 현재 위치 GraphicRaycaster 검사로 UI 클릭을 배제한다. InputAction 에셋·기존 N_Attack onClick은 변경하지 않았다.
- Bullet.InitDirection을 추가하되 기존 Init API와 풀링 계약 유지. 새 FlameBullet은 기존 Bullet/Collider/Rigidbody를 복제 재사용하고 빨간 Sprite로 표시한다. 원본 Bullet.prefab 해시 유지.
- 기존 Player.controller20개 객체를 모두 보존하고 LightAttack 상태/트리/Behaviour/종료 전이4개를 추가했다. Controller meta/GUID 유지. 새8방향 클립은9프레임/12fps, Unity 조회0.75초의 초기 연출값이다. 처음에는 끝 중복 키로0.8333초였음을 검사로 발견해 중복 제거/stopTime 명시 후 재검증했다. 기존 Animator 전체 Generate는 실행하지 않았다.
- MainTestScene의 기존 스탯/MP설정(공격력3, 탄속3, 최대MP100·회복1/s 등)을 유지하고 Player N_Attack Button1415531113/새 투사체 참조, 첫 빈 보유 슬롯10001/LightAttack/MP10/Base10/ActiveConfigured, lightSkillId10001만 최소 변경했다(추가9줄/교체4줄). 이 씬의 승인된 검증 설정이며 모든 PlayerData 기본값에 자동 지급하지 않는다. 전투 피해는 Base10+기본공격력×Multiplier0=10이다.
- 새 리소스 Assets/Resources/SkillProjectiles/FlameBullet.prefab·FlameBulletCircle.png, LightAttack_*.anim8개, Editor의 PlayerLightAttackSetup 및 런타임3개 클래스/테스트 추가. 원본 워크북/다른 씬/기존 프리팹/입력 에셋/패키지 수정 없음. 생성 작업은 이전 검증 복사본에서 Editor API로 수행해 확인 후 원본에 반영했다.
- TDD: 최초7개 실패 → 구현7/7 통과. MP 알림 pause/Animator변경·메타데이터 스냅샷 실패를 추가 재현해 수정. PC WasPressed는 테스트 InputSystem 갱신 프레임에서 검사하도록 보완했다. UI 첫 클릭은 유효한 화면 배치/포인터 캐시 미갱신 상태로 재현해 현재 위치 Raycast로 수정했다.
- 최종 Unity6000.5.0f1 변경 관련 검증 **73/73 통과**, 실패/생략0: 신규 PlayerLightSkillTests13 + MP19 + 탄환6 + HUD12 + 상태창9 + 팝업13 + 임시 그래픽 렌더1. 현재0.Scripts 소스를 검증본에 반영했고 원본에서 삭제된 과거 MVP파일은 검증 복사본에서만 정리했다. 이는 요청대로 전체 병합 회귀/보스 통합 검증은 아니다.
- 독립 리뷰에서 MP 재진입 경계와 클립 길이를 확인해 수정 후 재검증했다. 추가 확정 런타임 결함은 없다는 정적 리뷰 결과를 받았다. 실제 공격 자세/빨간 원을 오프스크린 카메라로 렌더해 픽셀과 이미지로 확인했다. 원본 MainTestScene 실제 플레이/터치·보스 전체·Android 빌드/기기는 미검증.
- 영속 테스트 Assets/Tests/PlayMode/PlayerLightSkillTests.cs(13), 계획 docs/superpowers/plans/2026-11-03-flame-light-skill.md, 사용법 docs/AI/FlameBullet.md. 결과 `.utmp/FlameSkill/red.xml`, `review-red.xml`, `final.xml`, `final.log`, `flame-cast.png`, 검증 위치 validation-path.txt. 렌더 헬퍼는 같은 임시 폴더에만 있으며 원본 테스트 에셋에는 넣지 않았다.
- 직접 확인: 컴파일 완료 → MainTestScene → Play(필요하면 Tools > Play From Title 끄기) → N_Attack → 빨간 직선탄/MP10 차감/Attack 모션 중 이동·연타·패링·회피 거절/종료 후 복구 확인. PC는 PlayerController2D를 끄고 월드 마우스 왼쪽 클릭 또는 UI 선택이 없는 Enter. 이동 입력/마지막 바라본 방향이며 마우스 위치 유도는 아니다. 기존 MP회복1/s는 유지하므로 차감 후 서서히 회복한다. 일시정지 상태창 첫 칸의 불꽃 탄환 보유도 확인한다.
- 오류 시 Console 첫 오류, Player Light Attack Button=N_Attack, Light Attack Projectile=FlameBullet, Loadout10001 장착/ActiveConfigured/MPCost/BaseDamage/AnimName 및 Animator LightAttack Behaviour/Idle 전이를 확인한다. 정상 자동 탄환은 별도로 계속 발사된다. 분리 검증은 Play 중 기존 Player.bulletPrefab만 잠시 비우고 저장하지 않는다.
- 다음 우선순위: 사용자 실제 플레이 확인 후 첫 스킬 연출속도/조준·입력 피드백 조정, 스킬 테이블의 승인 수치/리소스 정식 로딩과 획득 경로 연결. 보유 전체 패시브 발사, 다른 약공격, 강공격·전략·성장·MP 부족 점멸·미정 그로기는 아직 후속이다.

## 2026-11-03 CombatPopupController CS0618 경고 수정

- 현재 브랜치 `main`, HEAD `756c2ee`. 이전 작업은 `dcc8e43`에 커밋됐고 이후 보스 병합이 들어온 상태다. 시작 시 Player_GiungTest 스크립트/asmdef 및 meta 삭제, Boss.controller·MainTestScene·NanumGothic Combat SDF 사용자 변경이 있었으며 건드리지 않았다.
- CombatPopupController.ShowPause의 `FindObjectsByType<Player>(FindObjectsSortMode.None)`를 Unity6000.5의 인자 없는 `FindObjectsByType<Player>()`로 한 줄 변경했다. 같은 씬 필터와 첫 Player 선택 동작은 유지한다. 다른 파일의 검색 호출이나 사용자 변경은 일괄 수정하지 않았다.
- 검증: 이전 임시 Unity6000.5 검증본에 해당 파일을 반영해 C# 컴파일 및 CombatPopupTests13 + PlayerStatusTests9 = **22/22 통과**, 실패/생략0. 해당 파일의 CS0618/컴파일 오류 로그가 없는지 확인했다. git diff --check 통과. 현재 보스 병합·사용자 변경까지 포함한 원본 전체 프로젝트 검증은 아니다.
- 결과 `.utmp/PopupApiWarning/final.xml`, `final.log`. 새 테스트는 추가하지 않고 기존 관련 회귀를 실행했다. 커밋·브랜치 전환 없음.
- 직접 확인: Unity 재컴파일 완료 → Console에서 CombatPopupController의 해당 CS0618 경고가 새로 발생하지 않는지 확인 → MainTestScene → Play → 일시정지 상태창 열기/뒤로가기. 기존과 같이 스탯·보유 목록 표시 및 전투 정지/재개가 정상이어야 한다. 오류가 남으면 파일/줄 번호가 같은지, Console 첫 새 오류와 상세 스택을 확인한다.
- 다음 작업은 기존 우선순위를 유지한다: 실제 스킬 실행/약공격 버튼·애니메이션·타격 연결. 병합 후 전체 프로젝트 기준 검증과 실제 원본 씬/기기 검증은 별도다.

## 2026-11-03 보유/장착 모델·일시정지 상태창·음량 옵션

- 사용자 참고 이미지의 상태창 요청을 구현했다. 첫 이미지는 배치/색상, 두 번째는 영역 설명으로 사용했다. 기존 옵션 창이 없음을 확인한 뒤 사용자에게 음량 옵션 포함 승인을 받았다. `main`, HEAD `f3fd42c` 유지, 커밋/브랜치 전환 없음.
- PlayerData.Loadout과 PlayerLoadout 추가: 공격8칸 중 기본6·해금2, 전략5칸, 유물/증강 각60개, 보유 스킬만 약/강/전략 버튼에 하나씩 장착, 제거 시 장착 참조 정리. 기존 Data.SkillData를 재사용하며 새 전역 인벤토리 매니저를 만들지 않았다. 실제 스킬/유물을 자동 지급하지 않는다.
- 기존 CombatPopupController.ShowPause가 같은 씬 Player를 찾아 pause ContentRoot에 PlayerStatusPanel을 한 번 구성한다. 실제 스탯/보유 데이터 이벤트로 갱신하고 닫기/소스 교체 시 구독 정리. 남색 패널·크림 스탯·색상별 제목·8/5 슬롯·가로 목록·톱니 옵션·우하단 뒤로가기 배치를 참고 이미지에 맞췄다. 모델이 없는 스탯은 —로 표시한다.
- 기존 CloseButton/팝업 정지 소유권/스택을 유지했다. 옵션은 동일 팝업 내부 전환이며 옵션 뒤로가기는 상태창으로만 돌아온다. 옵션 진입 시 전체 음량 Slider, 복귀 시 기존 뒤로가기 버튼으로 EventSystem 선택을 옮겨 키보드/패드 탐색을 유지한다.
- SoundManager에 전체(AudioListener)·BGM·효과음 채널 음량 API를 추가했다. 기존 AudioSource와 씬 재초기화에 설정을 반영한다. 앱 재시작 영구 저장은 추가하지 않았다.
- 씬/프리팹/기존 meta/패키지/설정/엑셀 변경 없음. MainTestScene과 CombatUI.prefab SHA-256이 시작값과 동일함을 확인했다. 상태창은 런타임 생성이므로 비실행 원본 프리팹에는 기존 기본 패널이 보일 수 있다.
- 실제 테이블을 이번에 발견했다: SkillDatatable.xlsx(약11/강5/전략10), Strengthentable.xlsx. 이름·일부 등급/속성은 있으나 비용·계수·애니메이션·프리팹 대부분 비어 있다. 보유/장착/조회만 구현했으며 기본 Bullet을 보유 스킬 전체의 패시브로 바꾸거나 액티브 버튼/약공격 타격을 연결하지 않았다. Fusion10011 중복 정의와 원본 Cooldawn 컬럼 매핑에 향후 주의한다. 이전 ‘xlsx 미발견’ 기록은 과거 상태다.
- TDD: 새 테스트7개 모두 기존 코드에서 실패 확인. 첫 구현에서 새 UI helper meta GUID 길이 입력 오류로 파일이 임포트되지 않아 컴파일 실패했고 새 meta만 올바른32자리로 수정했다. 리뷰에서 옵션 선택 포커스 문제를 찾고 새 Submit/Move 테스트 실패를 확인한 뒤 수정. 실제 CombatUI 프리팹 통합 테스트도 추가했다. 독립 재리뷰에서 추가 수정 필요 결함 없음.
- 최종 검증: Unity6000.5.0f1 임시 검증본에서 **111/111 통과**, 실패/생략0. 기존60 + PlayerStatusTests9 + CombatPopupTests13 + UIPopupTests17 + 씬 비의존 사운드11 + 그래픽 렌더1. C# 컴파일·git diff --check·최종 소스/테스트 해시 일치 확인.
- 검증 제한: 초기에 사운드 씬 전환2개까지 확장한 실행은112개 중110통과/2실패. 최소 복사본의 MainTestScene 입력/스폰 참조 의존성이 누락되어 Player/EnemySpawnDirector 설정 오류가 발생했다. 원본 씬을 고치거나 실패를 숨기지 않고 이2개를 최종 비씬 회귀 집합에서 분리했다. 전체 원본 MainTestScene 실행·실제 터치/기기/Android 검증은 하지 않았다.
- 그래픽 QA: 그래픽 사용 검증 Unity의 오프스크린 카메라에서 빈 상태·보유 테스트 데이터·목록 끝 스크롤·음량 화면 PNG를 렌더해 직접 확인했다. 테스트 데이터는 검증 픽스처에만 존재한다. 첫 캡처에서 잔존 검증 씬 배경이 분홍색으로 나와 미리보기 카메라를 UI 레이어/명시적 배경으로 분리했다. 첫 목록 폭과 스탯 줄바꿈을 보완 후 재렌더했다. 콘텐츠/뷰포트 폭 비1.5, 스크롤바 크기2/3 및 마지막 항목 표시를 확인했다.
- 영속 테스트: Assets/Tests/PlayMode/PlayerStatusTests.cs(9개). 계획 docs/superpowers/plans/2026-11-03-pause-status-loadout.md. 직접 확인/API 설명 docs/AI/PlayerStatus.md. 결과 `.utmp/PlayerStatus/red.xml`, `review-red.xml`, `final.xml`, `final.log`, 미리보기 status-empty/populated/scroll-end/options.png. 검증 프로젝트 위치 validation-path.txt. 임시 렌더 헬퍼는 같은 폴더 StatusPreviewTests.cs이며 원본 런타임/테스트 에셋에는 넣지 않았다.
- 직접 확인: Unity 컴파일 완료 → MainTestScene → Play(필요하면 Tools > Play From Title 끄기) → 오른쪽 위 기존 일시정지 → 스탯/공격6빈칸+잠금2/전략5/유물·증강 가로 목록 확인 → 톱니 → 전체/BGM/효과음 조절 → 옵션 뒤로가기에서 전투 계속 정지 → 상태창 뒤로가기에서 재개 확인. 반복 열기도 확인한다.
- 보유 표시 확인: Play 중 PlayerData.Loadout.Attack Skills 첫 항목을 실제 표의 DataId10001/Name불꽃 탄환으로 설정 후 다시 열면 이름이 보인다. 자동 획득/발사 확인이 아니라 임시 표시 확인이며 저장하지 않는다. 정상 획득 코드는 Loadout.TryAddAttackSkill 등 API를 호출해야 Changed가 즉시 갱신한다. 원본 아이콘 키가 비었거나 사전 로딩되지 않았으면 이름 표시로 대체한다.
- 오류 시 Console 첫 오류, CombatUI Controller의 Pause Popup ContentRoot/CloseButton/Status Player와 PlayerData.Loadout을 확인한다. 데이터 미보유와 잠금은 오류가 아니다. 한글 폰트는 기존 Assets/UI/Fonts의 NanumGothic Combat SDF를 사용한다.
- 다음 작업: 3단계 남은 실제 스킬 실행/약공격 버튼·애니메이션·타격 연결. 첫 스킬의 MP 비용·계수·애니메이션/프리팹 등 미정 값을 확정해야 하며 임의로0비용/효과를 채우지 않는다. 실제 획득/성장/유물·증강 해금 효과와 MP 부족 점멸도 후속 범위다.

## 2026-11-03 HP 입력 버그 수정 및 MP·EXP HUD 연결

- 사용자 요청: Mobile UI/PlayerHUD의 HP·MP·EXP를 PlayerData → PlayerView 흐름으로 통일하고 이동 방향에 HP 표시가 변하는 버그 수정. 시작 브랜치 `main`, HEAD `f3fd42c`; 기존 코드·문서·씬 사용자 변경 보존, 커밋/브랜치 전환 없음.
- 원인 재현: MainTestScene의 Player_HP/MP/EXP Slider가 Interactable=true, Navigation=Automatic이었다. 기존 PlayerView에 연결한 HP Slider 선택 후 좌측 Move 이벤트를 보내면 모델 HP는 50인데 표시가 0.5→0.4로 감소함을 새 테스트로 확인했다. 선택 여부에 따라 재현되는 UI 탐색 입력 문제이며 체력/이동 수식 오류가 아니다.
- 수정: PlayerView에서 세 Slider를 transition=None, navigation=None, interactable=false로 표시 전용 설정하고 모델 값을 SetValueWithoutNotify로 반영한다. 기존 레이아웃·색상·채움 방향 및 사용자 지정 Slider 범위는 유지한다. 최대치 0·비정상 수치는 빈 표시로 처리한다.
- MP는 기존 PlayerData.MPChanged를 구독, EXP는 PlayerData에 maxEXP/CurrentEXP 및 EXPChanged·InitEXP·SetEXP(current,maximum)를 추가해 같은 흐름으로 표시한다. 초과 EXP는 모델에 유지하고 바만 100%로 제한한다. EXP 요구량 기본 0이며 획득/드랍·레벨업·보상 규칙은 추가하지 않았다.
- Player의 기존 healthSlider와 PlayerView 생성자 API를 유지했다. 선택 MP/EXP 참조와 BindResourceSliders를 추가하고 재활성화 때 RefreshResources로 갱신한다. PlayerView.Dispose는 세 데이터 이벤트를 모두 해제한다. 참조가 없는 기존 씬도 안전하게 동작한다.
- MainTestScene의 Player 컴포넌트에 mpSlider=1395659084, expSlider=1801941379 참조 두 줄만 추가했다. 기존 healthSlider=496842392 및 PlayerHUD 자식 Slider fileID를 확인했다. 시작 씬 원본에 정확히 두 줄을 삽입한 결과와 종료 파일이 일치하며 기존 Grid→Ground 사용자 변경도 유지된다. GiungTestScene·프리팹·기존 meta·설정·패키지·InputAction 에셋 수정 없음.
- 검증: 새 HUD 테스트 12/12가 기존 코드에서 실패한 뒤 수정. Unity 6000.5.0f1 임시 검증 프로젝트에서 **60/60 통과**, 실패/생략 0(HUD 12 + MP·행동 19 + 탄환 6 + Core 4 + 씬 비의존 적 풀링 19). C# 컴파일 및 git diff --check 통과. 독립 코드 리뷰에서 수정 필요 결함 없음. 소스/씬 해시가 검증 복사본과 일치한다.
- 범위: 실제 MainTestScene 실행 화면·터치·Android는 이번에도 검증하지 않았다. 씬 참조는 파일ID 정적 검사, UI 동작은 실제 uGUI 컴포넌트 기반 PlayMode 테스트로 검증했다. Player 재활성화 표시 갱신은 코드로 확인했으며 별도 씬 통합 테스트는 없다. EXP 성장 시스템 및 MP 부족 점멸은 후속 범위다.
- 테스트 원본: Assets/Tests/PlayMode/PlayerHudTests.cs. 결과 `.utmp/PlayerHUD/red.xml`, `final.xml`, `final.log`, 검증 위치 validation-path.txt. 계획 docs/superpowers/plans/2026-11-03-player-resource-hud.md.
- 직접 확인 1: Unity 컴파일 완료 → MainTestScene → Play(자동 타이틀 시작이면 Tools > Play From Title 옵션 확인) → PC 검사에서는 PlayerController2D 끄기 → 적 피해를 받지 않는 상태에서 Mobile UI/PlayerHUD/Player_HP 클릭 후 좌우 이동. HP 값과 채움이 그대로이고, 실제 피격 때만 줄어드는 것이 정상이다. HP/MP/EXP는 입력용 Slider가 아니므로 Play 중 Interactable 해제·Navigation=None이 정상이다.
- 직접 확인 2: Play 중 PlayerData에 테스트용 Max MP=10, Dash MP Cost=3, MP Recovery Per Second=0 지정 → 컴포넌트 메뉴 MP > 현재 설정으로 초기화 → MP바가 가득 참 → WASD 이동 중 Left Shift 회피 → MP=7일 때 70% 표시 확인. EXP는 아직 획득 경로가 없으므로 SetEXP(25,100)→25%, SetEXP(125,100)→100% 표시를 자동 테스트로 확인했다. 레벨업/경험치 획득이 이미 연결됐다고 설명하지 않는다.
- 직접 확인 3: Tools > Play From Title 비활성화 → Window > General > Test Runner → PlayMode → PlayerHudTests → Run Selected. HP 선택/좌우 입력, MP 소모/회복, EXP 표시/잘못된 값, 이벤트 해제 테스트 12개 통과 확인.
- 오류 시 Console, Player의 Health/MP/EXP Slider 참조(각 PlayerHUD 자식의 Slider인지), PlayerData의 최대치와 초기화 여부를 확인한다. Inspector에서 필드를 직접 바꾼 것은 데이터 API 이벤트 호출과 다르므로 MP 초기화 메뉴나 SetEXP API로 확인한다. Play 중 테스트값은 저장하지 않는다.
- 다음 우선순위: 원래 3단계 스킬 보유·버튼 장착 및 약공격 애니메이션/타격 연결. EXP 성장 규칙·실제 테이블 미확정은 유지.

## 2026-11-03 2단계 MP 및 행동 제어 기반 완료

- 사용자가 1단계 탄환 풀링 직접 확인 후 두 번째 단계 진행 승인. `main`, HEAD `f3fd42c` 유지, 커밋/브랜치 전환 없음. 이전 탄환 변경과 MainTestScene 사용자 변경을 보존했으며 씬 SHA-256 일치 확인.
- PlayerData에 현재/최대 MP, 유효 비용 차감, 상한 회복, 자연 회복, MPChanged/MPSpendRejected 알림을 추가했다. maxMP·mpRecoveryPerSecond·dashMPCost·parryMPRecovery는 Inspector 설정값이고 미정이므로 기본 0. 실제 게임 수치를 임의 확정하지 않았다. `MP/현재 설정으로 초기화` 컴포넌트 메뉴로 Play 중 설정을 적용할 수 있다.
- 플레이어 소유 PlayerActionGate와 Player.TryBeginLightAttack(cost,out actionId)/CompleteLightAttack(actionId) 계약 추가. 잠금 중 공통 CanAcceptGameplayInput=false로 이동/다른 스킬 시작/방어/회피를 거절한다. 이전 실행 ID 종료는 새 잠금을 풀지 않는다. 사망/비활성화 때 잠금과 진행 코루틴을 정리한다. 다음 단계 스킬 실행부가 시작 성공 후 ID를 애니메이션 실행에 연결해야 한다.
- PC 이동 및 PlayerController2D의 Rigidbody 이동에 같은 잠금을 적용하고 잠금 시작 즉시 모바일 속도를 정리한다. 회피는 방향·쿨타임·진행 상태 확인 후 MP를 차감한다. MP 동기 알림 중 재진입을 예약 상태로 차단하며, 비활성화로 실제 시작하지 못한 회피는 비용을 복구한다. 이는 강공격 차징 취소 환불 정책과 별개다.
- 자연 회복은 전투 시간으로 진행하며 일시정지 중 멈춘다. 패링 성공 알림을 연결해 접촉이 여러 번 와도 한 번만 설정량 회복한다. 패링/가드 모션 중 자동 발사를 중단하며, 약공격 잠금 중 기존 자동 패시브 발사는 유지한다.
- 범위 제한: 실제 약공격 버튼·애니메이션·타격·장착은 3단계. MP HUD 게이지/부족 점멸은 아직 연결하지 않았으며 데이터 이벤트만 제공한다. 가드 MP 부과 방식·강공격 환불·그로기·미정 수치도 이번에 확정하지 않았다. 씬·프리팹·InputAction 에셋·애니메이션·패키지 변경 없음. 테스트 asmdef에 Unity.InputSystem 참조만 추가했다.
- 검증: 기존 코드에서 새 17개 테스트 실패 확인. 첫 구현 16/17 통과 후 PC 키보드 테스트의 배치 포커스 문제를 분리했다. 테스트가 복제한 InputSettings에만 IgnoreFocus/게임뷰 입력을 적용하고 원래 설정을 복구하도록 보완했다. 리뷰에서 찾은 MP 알림 재진입·비활성화 취소를 추가 2개 테스트로 먼저 실패시킨 뒤 수정했다. 최종 Unity 6000.5.0f1 검증 복사본에서 **48/48 통과**, 실패/생략 0(MP·행동 19 + 탄환 6 + Core 4 + 씬 비의존 적 풀링 19). 독립 재리뷰에서 중요한 잔여 결함 없음. C# 컴파일 및 git diff --check 통과.
- 검증 환경은 이전 BulletPooling 임시 소스 프로젝트 재사용. 원본과 같은 개별 패키지 캐시지만 필요한 패키지만 참조하는 최소 구성이다. 실제 원본 씬·그래픽·전체 패키지 조합·Android 빌드/기기 검증은 별도이며 이전 기록을 현재 결과로 재사용하지 않았다.
- 재현 테스트: Assets/Tests/PlayMode/PlayerResourceActionTests.cs. 결과 `.utmp/PlayerMP/red.xml`, `review-red.xml`, `final.xml`, `final.log`; 검증 위치 validation-path.txt. 문서 계획은 docs/superpowers/plans/2026-11-03-player-mp-actions.md.
- 직접 확인 1: Unity 컴파일 완료 → Tools > Play From Title 비활성화 → Window > General > Test Runner → PlayMode → PlayerResourceActionTests → Run Selected. MP 부족 무소모, 애니메이션 종료 ID, PC/모바일 잠금·복구, 사망/비활성화, 회피 재진입, 중복 패링 회복 테스트 19개가 통과하는 것이 정상이다.
- 직접 확인 2: MainTestScene → Play(자동 Title 시작이면 Tools > Play From Title 옵션 확인) → Player 선택 → PC 검증 시 PlayerController2D 비활성화(사용자 확인 방법 반영) → PlayerData에 테스트용 Max MP=10, Dash MP Cost=3, MP Recovery Per Second=0 지정 → 컴포넌트 메뉴 MP > 현재 설정으로 초기화 → WASD 이동 중 Left Shift 회피. Current MP가 10→7→4→1로 줄고 부족한 다음 시도는 추가 회피나 MP 차감 없이 거절되는 것이 정상이다. 회피 쿨타임이 있으므로 각 시도 사이 기존 설정만큼 기다린다. 회복은 MP Recovery Per Second=2 등 명시적 테스트값으로 별도 확인하며 이 값은 확정 기획값이 아니다. Play 중 테스트 설정은 저장하지 않는다.
- 약공격 버튼은 아직 없으므로 실제 버튼으로 입력 잠금을 확인했다고 보고하지 않는다. 잠금은 이번 단계 자동 테스트로 확인했고 다음 단계에서 실제 애니메이션/버튼으로 검증해야 한다. MP 게이지가 아직 변하지 않는 것은 HUD 미연결 상태다. 오류 시 Console·실패 테스트명, PlayerData MP 설정, Player inputActions, PC/조이스틱 제어 모드와 Rigidbody 속도를 확인한다.
- 다음 우선순위: 3단계 스킬 보유/버튼 장착 모델과 약공격 실행·애니메이션 연결. 실제 SkillDatatable.xlsx 미발견 및 개별 스킬 계수 미정은 유지한다.

## 2026-11-03 플레이어 탄환 풀링 구현 완료

- 브랜치 `main`, HEAD `f3fd42c` 유지. 커밋·브랜치 전환 없음. 시작 시 MainTestScene 및 이전 설계/Handoff 변경을 보존했고, 종료 시 MainTestScene SHA-256이 시작값과 같음을 확인했다.
- PlayerCombat.FireAt을 `Managers.Pool.Pop`으로 연결하고 활성화 전 기존 `Bullet.Init(Transform, float, float)` 호출. Bullet은 IPoolable을 구현하며 적중·수명 종료·화면 이탈에 풀로 반환한다. 비풀링 Init 호출은 Destroy 호환 경로를 유지한다.
- 대여/반환 때 피해·속도·방향·남은 수명·적중/초기화 상태와 Rigidbody 속도를 정리한다. 예약 Destroy 대신 수명 카운트다운을 사용한다. 피해 콜백 중 재대여되면 대여 버전으로 새 발사를 보호한다.
- 발사 순간 방향만 저장하고 타깃 참조를 유지하지 않아 표적 이동·소멸·풀 재사용으로 비행 중 방향이나 수명을 바꾸지 않는다. 카메라 부재 시에도 수명으로 회수한다. 화면 기반 타깃 선정·MP·스킬·입력 잠금은 이번 범위에서 변경하지 않았다.
- 씬·프리팹·기존 meta·Project Settings·패키지 변경 없음. 기존 Bullet.Init API와 DeleteTime 직렬화 필드명 유지. 새 PlayMode 테스트/meta 및 구현 계획 문서 추가.
- 검증: Unity 6000.5.0f1 검증 복사본에서 기존 코드의 새 테스트 6/6 실패 확인 후 수정. 첫 수정 검증 9/10에서 비활성 객체 SendMessage 테스트 호출 문제를 수정했다. 최종 탄환 6 + CoreInitialization 4 + 씬 의존 테스트를 제외한 PooledEnemySpawning 19 = **29/29 통과**, 실패/생략 0. C# 컴파일 성공, git diff --check 통과. 독립 정적 리뷰에서 수정 필요 결함 없음.
- 검증 환경: 원본 Unity를 다시 열지 않고 짧은 Temp 경로에 코드·테스트·Joystick Pack·설정 복사본 사용. 라이선스 초기화 지연 후 검증 프로세스만 권한 재실행했다. 복사본에만 PlayFromTitle 배치 guard와 필요한 기존 로컬 캐시 패키지 참조를 적용했다. 원본 패키지 구성 그대로의 전체 프로젝트/씬/그래픽 검증은 아님.
- 결과: `.utmp/BulletPooling/red.xml`, `final.xml`, `final.log`; 검증 위치는 같은 폴더 validation-path.txt. 임시 결과는 참고이며 재현 가능한 테스트 원본은 Assets/Tests/PlayMode/PlayerBulletPoolingTests.cs에 있다.
- 남은 검증: 실제 MainTestScene 물리 충돌·화면 표시, Android 빌드·기기·성능. Rigidbody 속도 초기화 및 피해 콜백 내부 즉시 재대여는 정적 검토했지만 별도 직접 테스트로 계측하지 않았다.
- 직접 확인: Unity 컴파일 완료 → Console 오류 확인 → MainTestScene → Play(자동 Title 시작이면 Tools > Play From Title 옵션 확인) → 적이 범위 안에 있을 때 발사 → Hierarchy `@Managers/@Pools/@BulletPool` 아래 탄환 선택 → 적중/화면 이탈 시 같은 인스턴스가 비활성화되고 다음 발사에 재활성화되는지 확인. 반복 재사용 후에도 적 체력이 줄고 탄환이 회수되는 것이 정상이다. 동시 비행 수가 늘면 필요한 새 인스턴스가 추가되는 것은 정상이다.
- 오류 시 Console 메시지, Player.bulletPrefab, Bullet·PooledObject 컴포넌트, 카메라 MainCamera 태그를 확인한다. PooledObject는 첫 풀 생성 시 자동 부착되므로 프리팹 수동 수정은 불필요하다.
- 다음 우선순위: 승인된 스킬 설계의 MP·행동 제어 구현 범위를 구체화한다. 화면 내 대상 선정 등 탄환 기획 정합성은 별도 작업이며 이번 풀링 완료와 혼동하지 않는다.

## 2026-11-03 스킬 후속 합의 및 설계 초안

- 최신 결정은 `docs/superpowers/specs/2026-11-03-player-skills-design.md`에 정리했다. 아래 초기 검토의 유도탄 설명과 이동 약공격 제안은 이 합의로 대체된다.
- 탄환은 발사 때 화면 내 가까운 일반/엘리트/보스를 다시 선택하되 발사 순간 위치로 직진하며 비행 중 유도·재타겟하지 않는다.
- 약공격 애니메이션 중 이동·공격·전략·방어·회피 입력을 모두 차단하고 종료 후 해제한다.
- 차징 배율은 누적 증가, 시간·배율은 조정 가능한 테스트값, MP는 차징 시작 때 차감. 전략 쿨타임 6초 기준. 보유 스킬은 패시브/액티브를 가지며 슬롯 8개 중 6개 기본 활성, 2개 해금 가능. 버튼당 스킬 하나 장착. 보스 그로기 미정.
- 다음 작업: 설계 초안 기준으로 탄환 정합성·풀링부터 구체적 구현 계획을 작성한다. 자동 패시브의 약공격 중 발사 여부, 장착 제약·개별 효과·취소 환불 등은 확정으로 취급하지 않는다.
- 런타임 코드·씬·프리팹 변경 없음. 사용자 MainTestScene과 Office 잠금 파일 보존. Unity 실행·컴파일·테스트 0개. 문서 변경에 git diff --check 수행.

## 2026-11-03 스킬 기획 구현 방향 검토

- `Zomso_Skill_기획서.docx`와 루트 종합 기획서를 읽고 Player/PlayerCombat/Bullet/PlayerDefense/PlayerData 및 기존 SkillData·리소스·풀·팝업 코드를 비교함. 구현은 요청되지 않아 런타임 코드와 에셋은 변경하지 않음.
- 제안: 기존 Player 구성에 플레이어 소유 스킬 실행·우선순위 중재를 추가하고, MP는 PlayerData, 스테이지별 전략 횟수 초기화 신호는 게임 진행, 로딩과 풀링은 기존 Core를 사용. 데이터 정의와 실행 중 상태를 분리.
- 차이: 현재 Bullet은 범위 내 직선탄·Instantiate/Destroy이며, 화면 내 유도탄·차징/방어 중 자동 발사 중단과 다름. PlayerData는 HP 중심이고 MP 실행 규칙이 없음. 기존 SkillData는 예제 스키마이며 기획 컬럼을 충분히 표현하지 못함. 추적 파일 검색에서 SkillDatatable.xlsx는 발견하지 못함.
- 구현 전 결정할 내용: 비행 중 탄환 재타겟 여부/일반 적과 보스의 타깃 범위, 차징 3단계 임계시간과 배율 누적 방식, MP 차감 시점 및 취소별 환불, 전략 쿨타임 본문 6초와 QA 6~10초 차이, 다중 보유 스킬과 버튼 연결, 보스 그로기 임계값. MP 명칭 통일하며 문서 잔존 구표기는 새 코드에 반영하지 않음.
- 권장 순서: MP·상태 우선순위 → 자동 탄환 정합성·풀링 → 약공격 → 강공격 → 전략 효과·스테이지 초기화 → 데이터 확장·성장 연결·연출. 검증 순서는 MP 부족/이동 약공격/차징 캔슬/전략 제한/일시정지 및 재시작/풀 재대여.
- 이번 검토의 Unity 실행·컴파일·테스트는 0개. 사용자 MainTestScene 변경 보존. 다음은 브리핑의 미정 사항을 확정한 뒤 설계·구현 범위를 정하는 것.

## 2026-11-03 플레이어 Bullet 풀링 확인

- 현재 상태: `main`, HEAD `f3fd42c`. 시작 시 사용자 변경 `Assets/9.Scenes/MainTestScene.unity`가 있었으며 수정하지 않음.
- 확인 결과: 플레이어 Bullet은 풀링되지 않음. `PlayerCombat.FireAt`이 `Object.Instantiate`로 생성하고, `Bullet`은 충돌·화면 이탈·타깃 소멸·수명 종료에 `Destroy`를 사용함. 공통 `PoolManager`와 풀링 예제는 있지만 실제 플레이어 발사 경로에 연결되지 않음.
- MainTestScene의 bulletPrefab GUID는 `Assets/1.Prefabs/Bullet.prefab`와 일치하고 해당 프리팹은 실제 `Bullet` 스크립트를 참조함.
- 검증: 소스 및 씬/프리팹 참조 정적 확인. Unity 실행·컴파일·테스트 0개. 런타임 인스턴스 재사용은 계측하지 않음. 코드·씬·프리팹 변경 없음.
- 직접 확인: MainTestScene에서 Play → 적이 공격 범위에 있는 동안 발사 확인 → Hierarchy에서 Bullet(Clone)이 생성 후 사라지는지 확인. 발사가 없으면 Player의 bulletPrefab, 적 Enemy 태그·Collider2D·공격 범위 및 Console 오류를 확인.
- 다음 작업: 풀링 적용은 아직 요청되지 않았음. 적용 시 생성/반환 경로 전환과 함께 isHit 등 재대여 상태 초기화 및 예약 Destroy 제거를 검토해야 함. 기존 실제 데이터·Android 검증 제한은 유지.

## 2026-11-03 보스 남쪽 Swipe 잘림 수정

- 시작 상태: `BossId`, HEAD `964ff51`. 기존 변경인 UniversalRenderPipelineGlobalSettings.asset, EditorBuildSettings.asset, ShaderGraphSettings.asset는 보존.
- 재현: Beast_Zombie_Boss/Idle/animations/swipe/south의 4~7.png에서 원본의 불투명 픽셀이 Sprite Rect 밖에 있었음. 각각 526/384/224/125픽셀이 영역 밖으로 잘림. Boss_Swipe_South.anim은 해당 Sprite ID를 직접 참조함.
- 완료: 해당 `.png.meta` 4개의 Sprite Rect만 상하좌우 대칭 확장하고 1픽셀 여유 확보. Center 정렬과 원본 좌표상 중심, GUID, spriteID, internalID를 보존. 코드·씬·프리팹·애니메이션 클립·원본 PNG·Collider는 변경하지 않음.
- 새 Rect(x,y,w,h): 4=(29,26,107,110), 5=(28,25,106,110), 6=(28,23,105,114), 7=(29,22,103,116).
- 검증: 원본 PNG 알파와 Rect 비교에서 수정 전 4개 모두 잘림 재현, 수정 후 영역 밖 불투명 픽셀 0. 중심 좌표 동일, Rect 외 메타 내용 동일 확인. git diff --check 통과. Unity 컴파일/테스트 실행 0개이며 실제 재임포트·화면 재생은 미확인.
- 사용자 확인: Unity 자동 임포트 후 Project → Assets/2.Resources/Art/Beast_Zombie_Boss/Idle/animations/swipe/south → 4~7.png → Sprite Editor에서 손끝과 이펙트 전체가 사각형 안에 들어오는지 확인. 보스 선택 → Animation 창 → Boss_Swipe_South의 4~7프레임을 이동해 잘림 없이 중심이 유지되는지 확인. 이전 영역이면 PNG 4개만 Reimport하고 Console 임포트 오류 확인.
- 다음 작업: 실제 Unity 재생 확인. 다른 방향·프레임은 이번 요청 범위 밖으로 유지.

## 2026-11-03 캐릭터 Sprite Rect 추가 검사

- 캐릭터/보스 원본 Sprite PNG 1,410개 검사(배경 CityPeaceful, Items, Tiles 제외), 읽기 오류 0. 영역 밖 알파 픽셀 검사에서 Beast_Zombie_Boss에 추가 57개 발견. 앞서 수정한 south 4~7은 잘림 0 유지.
- 애니메이션 클립이 참조하는 문제 이미지 33개: swipe/north 0~7, north-west 0·3~7, south 0~3, south-east 0·2~7, south-west 0~7.
- 현재 클립이 직접 참조하지 않는 문제 이미지 24개: swipe/east 0~7, west 0~7, north-east 4~7, swipe-both/east 0·2, west 2·4. 대체 FrameSources를 쓰는 경우 원본 결함과 실제 재생 결함을 구분해야 함.
- 다른 캐릭터는 이번 Rect 검사에서 영역 밖 픽셀 없음. 별도로 PNG 캔버스 가장자리에 그림이 닿는 후보 65개(Beast 보스 6, Magical_Girl_Zombie 1, Pretty_Magical_Girl 43, Zombie 7, Zombie_Construction 8)가 있으나 원본 잘림 여부는 미확정. Tight 메시·압축·실제 화면 가림은 이 검사 범위 밖.
- 이번 요청은 추가 확인이므로 에셋 추가 수정 없음. 다음 작업은 사용자 수정 요청 시 위 목록의 Rect 확장. Unity 테스트 실행 0개, 실제 화면 재생 미확인.
- 직접 확인: 보스 선택 → Animation 창 → Boss_Swipe_North / NorthWest / South / SouthEast / SouthWest에서 해당 프레임 확인. Sprite Editor에서 손·이펙트가 Rect 밖이면 같은 문제. 불일치 시 실제 연결 Sprite와 Console 임포트 오류 확인.

## 2026-11-03 추가 발견 57개 Sprite Rect 수정 완료

- 사용자 요청에 따라 위 추가 검사에서 발견한 Beast_Zombie_Boss 이미지 57개의 `.png.meta`를 수정. 현재 클립 참조 33개와 미참조 원본 24개 모두 포함. 앞서 수정한 south 4~7은 그대로 유지하여 총 수정 메타 61개.
- 주 Sprite Rect를 상하좌우 대칭 확장하여 원본의 모든 알파 픽셀과 최소 1픽셀 여유 포함. 중심 좌표·Center 정렬·GUID·spriteID·internalID·기타 메타 설정 보존. 여러 Sprite가 나뉜 원본 12개는 가장 큰 본체 Sprite만 확장하고 나머지 작은 이펙트 Sprite의 Rect/ID는 유지.
- 검증: 57개 수정 전 잘림 재현 보고서 기반으로 수정 후 캐릭터/보스 PNG 1,410개 재검사 → Sprite Rect 밖 알파 픽셀을 가진 이미지 0개, 읽기 오류 0개. 57개 모두 중심 동일·Rect 이외 메타 내용 동일 확인. 코드·씬·프리팹·클립·Project Settings 등 231개 파일의 작업 전후 해시 동일. git diff --check 통과.
- Unity 컴파일/테스트 실행 0개. 실제 에디터 재임포트·애니메이션 재생은 미확인. 캔버스 가장자리 접촉 후보 65개는 원본 이미지 자체의 별도 조사 대상으로 유지하며 이번 수정으로 해결됐다고 판단하지 않음.
- 사용자 확인: Unity 자동 임포트 완료 → 보스 선택 → Window/Animation/Animation → Boss_Swipe의 각 방향 재생. 손끝·공격 이펙트가 잘리지 않고 보스 중심이 유지되는 것이 정상. 변화가 없으면 해당 PNG만 Reimport하고 Sprite Editor의 Rect 및 Console 임포트 오류 확인.
- 다음 작업: 실제 재생에서 수정 결과 확인. 이전 절의 '추가 수정 없음'은 당시 검사 시점 기록이며 이번 절에서 수정 완료함.

## 2026-11-03 남동쪽 걷기 첫 프레임 참조 수정

- 사용자 스크린샷은 swipe가 아닌 move/south-east/0.png의 Sprite 목록이었음. 0_0은 작은 조각(10x8), 0_1은 본체(83x94)인데 BossWalk_SouthEast.anim 첫 프레임이 0_0을 참조하는 문제 확인.
- 수정: 해당 클립의 첫 Sprite 키와 pptrCurveMapping만 본체 0_1(fileID 8745284039982918138)로 변경. GUID, 나머지 프레임·타이밍·이벤트·코드·씬·프리팹·원본 meta 유지.
- 검증: 본체 Rect에 원본의 전체 알파 픽셀이 포함됨 확인. 키와 바인딩의 본체 참조 2곳 일치, git diff --check 통과. Unity 테스트 0개, 실제 재생 미확인.
- 이전 1,410개 검사는 한 PNG의 모든 Sprite Rect 합집합과 원본을 비교한 것이므로, 작은 조각을 애니메이션이 잘못 참조하는 문제까지 검증한 것은 아님.
- 직접 확인: Unity 임포트 후 보스 선택 → Animation → BossWalk_SouthEast → 0프레임에서 보스 본체가 보여야 함. 여전히 조각만 보이면 클립 Reimport 후 첫 Sprite 키가 0_1인지와 Console 오류 확인.

## 2026-11-03 Enemy/Boss 플레이어 접촉 밀림 방지

- 시작 상태: BossId, HEAD 964ff51. 이전 Sprite Rect 메타 61개, BossWalk_SouthEast.anim, Handoff 및 기존 설정 3개 변경을 보존.
- 원인: EnemyFollow.Awake가 일반 적/보스 Rigidbody2D를 Dynamic으로 설정하여 플레이어 충돌의 물리 반발에 밀림. FixedUpdate에서 속도를 0으로 만들어도 다음 물리 스텝의 위치 보정까지 막지는 못했으며 보스 공격 시 Follow 비활성 상태에서도 밀림.
- 수정: 이동/물리 책임을 가진 EnemyFollow에서 bodyType을 Kinematic으로 설정하고 useFullKinematicContacts=true로 접촉 콜백 유지. EnemyContactDamage, BossController, 씬/프리팹/Collider/공격 수치는 변경하지 않음.
- 추가: Assets/Tests/EnemyPhysics에 독립 PlayMode 테스트 어셈블리와 접촉 데미지 수신용 테스트 컴포넌트. 기존 런타임 어셈블리 이동 없음.
- 재현/검증: Unity 6000.5.0f1의 별도 검증 프로젝트에서 실제 EnemyFollow/EnemyContactDamage/IContactDamageReceiver 소스 사용. 수정 전 10개 중 5개 실패(플레이어 Dynamic/Kinematic 각각 Follow 켜짐/꺼짐 밀림 4개, 재사용 후 외부 힘 1개), 수정 후 10/10 통과·생략 0. solid/trigger 접촉 데미지 및 쿨다운 4개, 추적과 정지 거리 1개, Follow 비활성 중 MovePosition 이동 및 재사용 후 외부 힘 저항 1개 포함.
- 초기 검증 6개 중 일부는 테스트 씬 비동기 정리 문제로 실패했으며 UnityTearDown으로 수정한 뒤 위 10개를 다시 실행함. 이를 게임 결함으로 집계하지 않음.
- 검증 경로: .utmp/EnemyPhysics/reproduced.xml, after.xml 및 해당 로그. 원본 씬/프리팹/클립/기존 메타/Project Settings 작업 전후 해시 동일. git diff --check 통과.
- 제한: 전체 프로젝트 컴파일/전체 회귀 테스트/실제 MainTestScene 보스 패턴 재생은 미실행. 테스트는 실제 BossController 전체 대신 Follow 비활성 중 Rigidbody2D.MovePosition 경로를 검증함.
- 물리 동작: Kinematic은 접촉 힘으로 밀리지 않으며 코드로 이동함. 적끼리 및 Kinematic/Static 상대와의 접촉은 콜백은 발생하지만 서로 물리적으로 밀어내거나 분리하지 않음. 실제 군집/벽 및 Kinematic 플레이어 겹침 여부는 씬 확인 필요.
- 직접 확인: Unity 컴파일 완료 → MainTestScene Play → 일반 적/보스의 몸통에 플레이어를 계속 이동. 적/보스가 플레이어 때문에 밀려나지 않고 추적 및 접촉 HP 감소가 유지되어야 함. 보스 공격 대기·공격 중에도 확인. 오류 시 Console 컴파일 오류, 실행 중 Enemy/Boss Rigidbody2D의 Kinematic 및 Full Kinematic Contacts, Collider 활성/Is Trigger, 플레이어 Rigidbody 유형을 확인.
- 다음 작업: 실제 씬에서 밀림 방지·접촉 데미지·공격·돌진·군집 동작 확인. 에디터에서 새로 Play해야 Awake 설정이 적용됨.

## 2026-11-03 밀림 방지 + 몸통 관통 방지 재수정

- 사용자 의도 확정: 플레이어가 Enemy/Boss를 밀 수 없으며 서로의 solid 몸통을 통과해서도 안 됨. 이전 Kinematic 단독 변경은 이 의도를 충족하지 못하므로 이번 수정으로 보완.
- 시작 상태: BossId/964ff51. 기존 코드·이미지 메타 변경 외에 사용자 MainTestScene.unity 및 AddressableAssetSettings.asset 변경이 존재했으며 저장/덮어쓰기하지 않음.
- 공통 CollisionMovement2D(Combat.Runtime)를 추가: 실제 활성 non-trigger Collider2D 형상을 이동 거리 전체에 Cast하여 가장 가까운 solid 앞에서 이동 제한. 접촉면 방향으로 잔여 이동을 다시 검사하여 벽면 이동/모서리 차단 지원. Trigger는 이동 차단에서 제외하고 기존 접촉 데미지 콜백 유지. Collider/레이어 충돌 설정과 IgnoreCollision을 반영. 매 액터 이동 위치를 즉시 반영해 다른 액터의 다음 검사가 갱신된 위치를 보도록 함.
- EnemyFollow: Kinematic+Full Kinematic Contacts 유지(외력에 밀리지 않음), 추적에 위 이동 검사 적용. 공개 MoveTo를 보스 패턴에서도 사용 가능하도록 추가.
- BossController: 돌진의 직접 MovePosition을 Follow.MoveTo로 교체. solid에 막혀 이동이 불가능하면 돌진 루프를 끝내어 장애물 뒤에서 무한 대기하지 않도록 처리. 공격 수치/이벤트/일반 패턴 규칙 변경 없음.
- PlayerMovement: 키보드 Tick과 DashRoutine의 직접 Transform 이동을 같은 검사 경로로 교체. Rigidbody 없는 기존 호출에만 기존 Transform 이동 fallback 유지.
- PlayerController2D: 조이스틱의 직접 속도 이동을 같은 검사 경로로 교체. PlayerMvpMovement도 직접 MovePosition을 같은 검사로 교체. 기존 입력/속도/대시 시간·MP 규칙 유지.
- 재현: 이전 코드에 몸통 차단 검증을 추가한 14개 테스트 중 5개 실패(적→플레이어 관통, 적끼리 관통, 대시 관통, Kinematic 플레이어 관통 2개). 이후 실제 프레임 진행을 검증하는 UnityTest와 벽면/Trigger 검사를 추가.
- 최종 검증: Unity 6000.5.0f1 별도 PlayMode 프로젝트에서 18/18 통과, 생략 0. 실제 EnemyFollow, EnemyContactDamage, CollisionMovement2D, PlayerMovement, PlayerData 소스 사용. Dynamic/Kinematic 플레이어의 밀림·차단, 실제 PlayerMovement 키보드/대시, 적끼리 차단, Follow 비활성 중 보스 MoveTo 차단, 추적 정지 거리, 재사용/외력 저항, solid/trigger 접촉 데미지와 쿨다운, 큰 Trigger 반경 무시, 벽면 이동 및 후퇴 검증.
- 결과: .utmp/EnemyPhysics/blocking-final.xml 및 blocking-final.log. 초기 접촉면 방향 보완 후, UnityTest 프레임 시간과 Cast 접촉 여유를 반영해 최종 재실행. 이전 10개 통과 기록을 재사용한 결과가 아님.
- 한계: 실제 MainTestScene 전투/보스 전체 패턴/조이스틱 입력/프로토타입 InputAction의 화면 재생은 미실행. 별도 프로젝트에서는 공통 이동과 실제 PlayerMovement 경로를 검증했고, 모바일/프로토타입/전체 BossController 시나리오까지 통과했다고 주장하지 않음. 원본 에디터에서 변경된 Runtime/Assembly-CSharp 어셈블리 생성 시간은 확인함.
- 직접 확인: Unity 컴파일 완료 후 Play 재시작 → MainTestScene에서 키보드와 조이스틱으로 적/보스 몸통을 계속 밀기 → 대시로 몸통을 넘으려 하기 → 보스 공격 대기 및 돌진 중 반복. 플레이어는 몸통 앞에서 멈추고 적/보스는 밀리지 않아야 함. 붙은 뒤 반대 방향 이동과 옆 이동은 가능하고 접촉 HP 감소/공격은 유지되는 것이 정상. 적끼리도 관통하지 않아야 함.
- 오류 확인: Console 컴파일 오류, 양쪽의 활성 solid Collider 존재(Is Trigger=false), 충돌 레이어 및 IgnoreCollision, 실행 중 Enemy Rigidbody Kinematic+Full Kinematic Contacts, 이동 스크립트가 최신인지 확인. Collider가 Trigger뿐인 대상은 의도적으로 통과 가능.
- 다음 작업: 사용자 실제 씬에서 모든 입력 경로·군집·벽·보스 공격/돌진 확인. 이번 작업에서 씬/프리팹/Project Settings/패키지를 수정하지 않음.

## 2026-11-03 보유 스킬 패시브 자동 발사 연결

- 시작 상태: feat/PlayerSkill, HEAD ccac76f. 이전 불꽃 탄환 약공격 관련 코드/씬/컨트롤러/리소스/테스트/문서 변경과 열린 테이블의 임시 잠금 파일을 보존. 커밋·브랜치 변경·테이블 수정 없음.
- 사용자 승인: 불꽃 탄환10001 패시브 피해6/간격3초/탄속3/사거리6. 빨간 원 프리팹 재사용. 약공격 MP10/피해10 유지.
- 완료: PlayerCombat의 기본탄 자동 발사를 보유 공격 스킬 순회로 교체. 장착 버튼과 무관하게 각 보유 스킬의 독립 주기로 발사. 빈 보유/미작성 패시브/잘못된 수치/누락 리소스는 발사하지 않음. 스킬 제거·교체 및 Player 비활성화에 실행 상태 반영. 첫 유효 표적에는 즉시 발사하며 지연 프레임의 누적 연사는 하지 않음.
- 조준: 사거리 안이면서 MainCamera 화면 안의 Enemy 태그 대상 중 가장 가까운 위치를 매 발사 시점에 선택. 일반 적과 BossMvp의 Enemy 태그 확인. 이미 발사한 탄환은 기존 Bullet.InitDirection의 직선 비행 유지. 기존 풀을 사용하며 새 매니저/로딩 체계는 추가하지 않음.
- 설정: Data.SkillData에 PassiveConfigured/PassivePrefabKey/PassiveDamage/PassiveInterval/PassiveSpeed/PassiveRange 추가. Player.Passive Projectiles 직접 바인딩 또는 기존 ResourceManager의 준비된 캐시를 사용. MainTestScene에는10001의 승인 설정과 FlameBullet 바인딩만 추가(이 작업의 씬 추가9줄). 기존 기본 공격 수치와 Player.bulletPrefab 참조는 보존하되 기본탄 중복 발사는 제거. bulletPrefab을 비워도 이제 패시브를 끄지 않음.
- 시간/입력: MP 무소모. 일시정지·방어 모션 중 남은 패시브 주기 정지. 약공격 입력 잠금 중에는 기존대로 패시브 허용. 비활성화 후 재활성화는 첫 유효 표적부터 새 주기로 시작.
- 재현/검증: 새13개 테스트가 기존 구현에서13개 실패(빈 보유 상태 기본탄 생성/패시브 정의 부재). 구현 후 관련85/85 통과. 실제 Player 바인딩/빨간 프리팹 물리 충돌 피해6/비활성화/방어와 약공격 잠금/씬 설정 테스트 추가 후 Unity6000.5.0f1 별도 검증 프로젝트에서 최종89/89 통과, 실패0·생략0. 패시브17, 기존 풀6/약공격13/MP행동19/HUD12/상태창9/팝업13. 이번 실행 결과이며 이전73개 기록 재사용 아님.
- 검증 파일: .utmp/PassiveSkill/red.xml, final.xml, final.log. 변경 코드·테스트·MainTestScene은 테스트 복사본과 해시 동일. 전체0.Scripts의 차이는 검증 복사본 PlayFromTitle 배치 guard뿐. git diff --check 통과. 기존 테스트의 CS0618 경고가 남아 있으며 이번 패시브 코드/새 테스트에는 구 FindObjectsSortMode 호출 없음. 독립 코드 리뷰에서 중요한 결함 없음, 지적된 통합 검증 공백을 위 테스트로 보완.
- 한계: 사용자 요청으로 생략한 병합 전체 선행 검증은 수행하지 않음. 실제 원본 MainTestScene 전투/보스 전체 패턴·전체 카탈로그·Android 빌드/기기 미확인. 다른 스킬의 수치·효과·획득/성장·강공격·전략·미정 그로기는 확정하지 않음.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 끄기 → MainTestScene Play → 버튼 없이 화면 안의 적에게 사거리6까지 접근. 빨간 원이 첫 발사 후3초마다 직진하며 MP가 줄지 않는지 확인. 적이 움직여도 기존 탄환은 꺾이지 않고 다음 탄환이 가까운 적을 다시 조준해야 함. N_Attack 약공격은 MP10/피해10·입력 잠금을 유지. 패링/가드 및 일시정지 중 주기가 멈추고 복귀 후 이어지는지 확인. PC 이동은 PlayerController2D 비활성화.
- 오류 확인: Console 첫 오류, Player.Passive Projectiles의 Key=FlameBullet/Prefab=FlameBullet, PlayerData.Loadout의10001 보유와 PassiveConfigured·수치·키 일치, Enemy 태그/활성 Collider/MainCamera 태그·화면·거리를 확인. 패시브만 잠시 끄려면 Play 중10001의 PassiveConfigured를 해제하고 임시 설정은 저장하지 않음.
- 문서: docs/AI/PlayerPassiveSkills.md 및 docs/superpowers/plans/2026-11-03-owned-passive-skills.md. 다음은 실제 플레이 피드백 반영 및 정식 스킬 테이블/리소스·획득 경로 연결, 이후 강공격 차징 구현. 해당 단계의 미작성 수치는 별도 사용자 결정이 필요함.

## 2026-11-03 보스 HP 바 좌우 입력 버그 수정

- 시작 상태: feat/PlayerSkill/ccac76f. 앞선 약공격·패시브 관련 코드/씬/리소스/테스트/문서 및 열린 테이블 잠금 파일을 보존.
- 원인: MainTestScene의 Boss_HP Slider(1137732343553467738)가 Interactable=true, Navigation=Automatic으로 설정되어 있음. 보스는 PlayerView가 아닌 공용 EnemyHealth의 healthSlider 경로를 사용하여 앞선 플레이어 HUD 표시 전용 처리가 적용되지 않았음. 실제 HP와 무관하게 선택된 Slider가 좌우/포인터 입력으로 편집됨.
- 재현: 실제 EnemyHealth+Slider+EventSystem 테스트에서 HP50 상태의 왼쪽 이동만으로 표시 비율0.5→0.4, 숨김 후 표시된 바도0.7→0.6, 포인터/드래그로0.5→1이 됨. 수정 전 새7개 중6개 실패·HP바 없는 적1개 통과.
- 수정: EnemyHealth 초기화/Start/피격/풀 재등장 시 HP 바를 표시 전용으로 설정(Interactable=false, Navigation=None, Transition=None). 비활성 색상 전환을 제거하여 색상 유지. 체력 비율은 Slider의 min/max 범위로 매핑하고 SetValueWithoutNotify로 표시하여 조작 이벤트를 발생시키지 않음. 체력/피해/보스 패턴·스폰 수치 변경 없음.
- 검증: Unity6000.5.0f1 별도 검증 프로젝트에서55/55 통과, 실패0·생략0. EnemyHealthHudTests7 + PlayerHudTests12 + PlayerPassiveSkillTests17 + PlayerBulletPoolingTests6 + PlayerLightSkillTests13. 좌우/포인터 차단, 실제 피격·사용자 지정 범위·이벤트 무발생, 풀 재등장, 숨김/표시, UI 없는 적 검증. 결과 .utmp/BossHealthHud/red.xml 및 final.xml/final.log. 새 결과이며 앞선89개 기록 재사용 아님.
- 보존 확인: MainTestScene/BossMvp.prefab/EnemyMvp.prefab 작업 전후 해시 동일. 변경 소스·테스트는 검증 복사본과 해시 동일. git diff --check 통과. 씬·프리팹·Project Settings 변경 없음. 기존 다른 테스트의 CS0618 경고는 별개로 남아 있음.
- 직접 확인: Unity 컴파일 완료 → Tools > Play From Title 끄기 → MainTestScene Play 재시작 → 보스 출현 후 Boss_HP를 클릭/드래그한 다음 왼쪽·오른쪽 이동. 공격하지 않을 때 바가 입력만으로 줄거나 늘지 않고 실제 보스 피격에만 줄어야 함. 일시정지/복귀 후에도 반복. PC 이동 확인은 PlayerController2D 비활성화.
- 오류 확인: Console 첫 컴파일 오류, 실행 중 보스 EnemyHealth.healthSlider가 Boss_HP Slider를 참조하는지, Boss_HP의 Interactable=false/Navigation=None인지 확인. 기존 Play를 종료하고 재시작하여 새 초기화 적용. 소스만으로 표시 전용을 보장하므로 씬에서 수동 참조 재연결이나 HP값 조정은 필요 없음.
- 한계/다음: 실제 원본 MainTestScene 보스 전투 화면과 Android 기기는 미확인. 위 사용자 재현 절차 확인 후 기존 패시브 피드백/정식 데이터·획득 연결 및 강공격 후속으로 복귀.## 2026-11-05 몬스터 기획서 PPT 이어쓰기

- 시작 상태: `Zomso_Monster_기획서.pptx` 8장. 1.1 기본 좀비만 수치가 있고, 1.2·1.3은 `0 -` 자리표시자, 1.4 이후와 엘리트·보스는 없었다. 4장과 8장은 내용 없는 빈 템플릿이었다.
- 완료: 총 15장. 1.2 여성 좀비·1.3 사무 좀비_남의 수치 칸을 미정으로 바꾸고 가운데 상자 제목 "몬스터 이름"을 실제 이름으로 바꿨다. 1.4 사무 좀비_여, 1.5 연구 좀비_남, 1.6 연구 좀비_여, 1.7 공사장 좀비, 1.8 간호사 좀비를 추가했다(카드 그림은 3장 목록의 그림 사용, 특징 문구는 3장 목록과 같음). 2 엘리트, 2.1 엘리트 접두사, 3 보스, 3.1 보스 등장 순서를 추가했다. 목차와 개정 표(26.11.05)를 갱신했다. 사용한 빈 템플릿 2장은 삭제했다.
- 수치 기준: 사용자 결정에 따라 기본 좀비 외 몬스터 수치는 미정으로 두었다. 슬라이드에 적은 근거는 3장 목록의 특징 문구(공사장=방어형·높은 방어/넉백 저항, 연구_남=자폭형, 연구_여=원거리, 간호사=지원형), 시스템 기획서의 엘리트·보스 규칙(1.5×1.5 타일, 3분 주기 6마리, 타이머 정지), `EnemyDatatable.xlsx`의 엘리트 접두사 2개(강인한 체력 1.1, 빠른 이동속도 1.5)다. 접두사 값은 데이터 표 기재값이며 적용 방식은 미정이라고 적었다.
- 넣지 않음: 엑셀의 여성 좀비(체력 2·공격력 8·이동속도 0.1), 사무 좀비_남 체력 8, 야수 좀비 보스(체력 300·공격력 15·방어력 10). 기획서 문구 "모든 수치가 표준치"와 충돌하거나 확정 여부가 불분명해서다. 보스 순서·이름, 히든 보스, 엘리트 주기·종류도 미정.
- 불일치(고치지 않음): 1.2 카드 부제 "기본형 / 대량 생성"은 3장 목록의 "기본형 / 군집 추적"과 다르다. 1.3 카드 부제 "기본형 / 돌진 가속"은 3장의 "균형형 / 돌발 가속"과 다르다.
- 검증: 파워포인트로 15장 모두 PNG로 내보내 눈으로 확인했다. 원본은 작업 전 `C:\tmp\mon\src.pptx`에 복사해 두었다. Unity 테스트 0개. 씬, 프리팹, 코드는 변경하지 않음.
- 다음 확인: 파워포인트에서 파일을 열어(열려 있던 창은 닫고 다시 연다) 2장 목차, 5~11장 몬스터 카드, 12~15장 엘리트·보스를 본다. 불일치 두 곳과 미정 항목의 확정이 다음 작업이다.

## 2026-11-05 적 기획서 새로 작성

- 원인: `Zomso_Enemy_기획서.docx`는 처음부터 시스템 기획서 본문을 복사한 파일이었다. 파일이 깨진 것이 아니라 내용이 잘못된 문서였다. 이전 내용은 git 이력에 남아 있다.
- 완료: 패링 기획서와 같은 양식(제목, 개정 표 Date/Author/Description, INDEX, 제목 번호, 머리글·바닥글, 표 모양)으로 `적 시스템` 문서를 새로 썼다. 개정 표에는 26.11.05 행 하나만 있다. 1 문서 개요, 2 적 분류와 공통 규칙, 3 일반 몬스터, 4 엘리트 몬스터, 5 보스 몬스터, 6 등장(스폰) 규칙, 7 데이터 표, 8 구현 현황과 기획 차이, 9 미정 사항, 10 테스트 케이스(TC-01~12). 표 16개와 QA 표. 14쪽.
- 근거: 시스템 기획서, `Zomso_Monster_기획서.pptx`, `EnemyDatatable.xlsx`, 10월 20일 팀회의록, `Assets/0.Scripts/Game/Enemy/**`, `Game/Encounter/BossEncounterController.cs`, `Game/Spawning/SceneEnemyPool.cs`. 확정된 값은 기본 좀비 HP 3·공격력 10, 크기 비율, 거리 구간, 동시 130마리 스폰 제한, 보스 3·6·9·12·15·18분과 타이머 정지, 체력바 규칙뿐이다. 나머지 몬스터 수치, 엘리트 주기·보상, 히든 보스 조건, 스테이지와 18분 타임라인의 관계, 적 종족(인간·외계인 대 좀비), 바닥 경고, 그로기는 미정으로 적었다.
- 충돌한 자료(어느 쪽도 고르지 않음): 몬스터 PPT와 엑셀의 여성 좀비(HP·공격력·속도), 사무 좀비 남 HP 8과 특징 설명, PPT 목록의 TYPE 글자 순서, 보스 엑셀의 크기 1·이동 속도 0(자리표시), 보스 공격력 15와 구현 할퀴기 피해 10.
- 코드와 기획 차이(8장 표): 보스 시작 때 일반 몬스터를 모두 거두는 구현과 보스 사망 때 정리한다는 기획, 보스 등장 기본 10초 1회와 3분 6회, 돌진 발동 거리 10(기획 뷰포트 가로 절반 8타일보다 멀다), 접촉 피해 간격 0.5초, 엘리트·그로기·붉은 안광·바닥 경고·잡기는 코드에 없음. 코드는 바꾸지 않았다.
- 검증: 저장 파일을 워드로 다시 열어 제목 번호(1~10, 하위 번호), INDEX, 표 16개, 쪽수 14를 확인했고 PDF로 내보내 페이지를 눈으로 봤다. Unity 테스트 0개. 씬, 프리팹, 코드, 엑셀은 변경하지 않음.
- 남은 일: 패링 기획서 TC-02의 `스태미나 차감` ST 구표기는 이번에 고치지 않았다. 노션은 `기획서 작성` 페이지의 개정 이력 댓글 스레드에 2026.11.05 세부 기획서 답글을 달았다. `세부 기획서 작성`·`점수 구현 기획` 페이지 본문은 고치지 않았다.
- 다음 확인: 워드에서 `Zomso_Enemy_기획서.docx`를 연다. 제목이 `적 시스템`이고, 개정 표에 26.11.05 구동현 한 줄, 2쪽 INDEX가 1~10장, 4쪽부터 본문이 보여야 한다. 시스템 기획서 내용이 보이면 예전 창이므로 닫고(저장 안 함) 파일을 다시 연다. 목차 쪽수가 어긋나 보이면 INDEX를 우클릭해 필드 업데이트 → 전체 업데이트를 한다.

## 2026-11-04 기획서 정합

- 완료: 보스전 중에는 인게임 타이머가 멈춘다는 기준으로 점수식을 적었다. 플레이 타임은 그 타이머이고, 보스전 시간은 넣지 않는다. 18분에 6번째 보스가 나오면 타이머는 1080초에서 멈추므로, 보스전을 오래 해도 클리어 보너스는 음수가 되지 않는다. 18분까지 진행한 클리어의 시간 보너스는 0이다.
- 완료: 시스템 기획서의 끊긴 문장, 오타, 거리 경계, 사망 시 부활 순서, 히든 보스·퀘스트·바닥 경고·골드·스킬 장착·몬스터 개별 수치의 미정 표기, 엘리트 보상 후보 표기. (적 기획서에 시스템 기획서 본문이 복사돼 있었다는 것은 이후 확인됐고, 2026-11-05에 새로 작성했다. 아래 새 항목 참고.) 스킬 기획서는 자동 탄환 대상, 강공격 차징 시간(표의 0.45~0.95초), 전략 쿨타임 6초, 차징 배율 미정, 동작 우선순위를 맞췄다. 빌드 기획서의 융합 예시는 태양 검 10007 = 화염 강타 10003 + 플레어 탄환 10006, 제목과 최대 MP, Uncommon. 패링 기획서는 가드 경감, 10프레임 탭, 2초 가드 해제. 스킬 개요 11장의 0.8/1/1.2 배율은 미정으로 바꿨다. 몬스터 문서에서 여성 좀비는 TYPE C, 사무 좀비 남은 TYPE E. 강공격·전략 표의 헤더 Cooldawn은 Cooldown.
- 넣지 않음: 플레이어 HP/MP, 차징 배율, 히든 보스 조건, 퀘스트 보상, 골드 가격, 20001~20005 차징 시간, 기본 좀비 외 몬스터 수치. 융합 표의 수식은 원래 위 칸을 가리키고 있어 값을 덮어쓰지 않았다.
- 검증: 저장 파일에서 해당 문장을 다시 읽었다. 2026-11-05에 시스템 기획서가 워드에서 열리지 않아, 히든 보스 문장의 닫는 태그가 하나 더 있던 것을 지우고 워드로 다시 열었다. Unity 테스트 0개. 씬, 프리팹, 코드는 변경하지 않음.
- 이력: 2026-11-05 개정 표는 목차 번호와 제목 참조로 다시 썼다. 예: 1.2.1 최종 점수 산정 방식. 제목을 누르면 해당 목차로 이동한다.
- 다음 확인: 워드에서 시스템 기획서의 개정 표 마지막 내용 행이 26.11.05인지, 점수식 다음 문장과 빌드 기획서의 태양 검 10007을 본다. 예전에 열어 둔 창이면 닫고 파일을 다시 연다.

## 2026-11-05 도트 연출 기획서 문체 정리

- 완료: 프로젝트 루트 `Zomso_도트연출_기획서.docx`의 본문을 자연스러운 서술형 문장으로 전부 다시 썼다. 변경 이력 표(작성자·설명), `가칭` 삭제, `들개` 삭제는 사용자가 직접 고친 것이라 그대로 두고, 들개를 문서 어디에도 쓰지 않도록 맞췄다. 장 제목은 2 현재 구현 기준, 3.1 지금 제작 방식의 한계, 3.2 코드로 도트를 만드는 방식, 3.3 참고한 게임 화면, 4.1 도트 제작 기준, 4.2 종류별 제작 기준, 4.3 제작 순서, 5 현재 프로젝트 적용 범위, 6 미정 사항, 7 첫 제작 대상, 8 확인 항목으로 바꿨다. 작업 확인용 문구(파일 위치, 양식 설명)는 본문에서 빼고 8장을 도트 제작 확인 항목으로 바꿨다. 내용상 결정(포켓몬 시트·코드 미사용, 3D 맵 미도입, 수치·색·프레임 수·바닥 경고·상태 표시 위치 미정)은 그대로다.
- 검증: 저장 파일의 전체 문단과 표 3개를 읽었다. 워드 쪽수 8, 바닥글 `페이지 1 / 8`, 목차는 새 제목으로 갱신. Unity 테스트 0개. 씬, 프리팹, 코드, 스프라이트, 엑셀은 변경하지 않음.
- 다음 확인: 워드에서 파일을 열어 읽히는 흐름을 본다. 이전 창이 열려 있으면 닫고 루트의 파일을 다시 연다. 상태 표시 위치, 약·강공격 이펙트를 별도 스프라이트로 둘지, 캔버스 크기는 계속 미정이다.

## 2026-11-04 스킬 개요 PPT

- 완료: `docs/스킬_개요.pptx` 12장. 레어도 테두리 7장 뒤에, 약공격 21·강공격 15는 해당 등급 테두리 안에 문양을 넣은 모습, 전략 10개는 등급이 없어 문양만 넣었다. 이 합성 그림은 PPT에만 있고 프로젝트 아이콘 파일로 추가하지 않았다.
- 검증: 슬라이드 7장과 표 헤더를 읽었다. PowerPoint에서 화면 재생은 확인하지 않음.

## 2026-11-04 스킬 아이콘

- 시작 상태: 스킬 표의 아이콘 경로는 비어 있었다. 상태창은 `SkillData.IconLabel`이 있고 미리 로드된 주소가 있을 때만 그림을 그린다.
- 완료: 스킬별 아이콘 46장을 다시 넣었다. `Assets/2.Resources/Art/SkillIcons/SkillIcon_10001.png`~`SkillIcon_30010.png`. 32×32, 투명 배경, 동그란 배지와 레어도 테두리는 그리지 않았다. 레어도 테두리는 등급당 1장, 총 7장이다. `SkillFrame_{Common,Uncommon,Rare,Epic,Legendary,Mythic,Fusion}.png`. 64×64, 속은 투명, Point 필터. `Skill_Rarity`의 Rarity_Frame_Res와 Rarity_Color_Hex에 경로와 색이 있다. 약공격·강공격·전략 표의 Skill_Icon은 `SkillIcons/SkillIcon_{아이디}`다.
- 검증: 46장 연락표를 눈으로 확인했다. 표의 아이콘 경로 46칸과 약공격 ID 수식을 다시 읽었다. Unity 임포트와 상태창 표시는 확인하지 않음. Addressables 그룹은 비어 있어 아이콘 주소를 넣지 않았다.
- 다음 확인: Unity가 임포트를 끝내면 Project의 `Art/SkillIcons`에서 `SkillIcon_10001` 불꽃 탄환과 테두리 7장이 같이 보이는지 본다. 상태창에 그림이 없고 이름만 보이면 아이콘 주소가 아직 사전 로딩되지 않은 것이다. 엑셀 Skill_Icon이 비어 있으면 파일을 다시 연다.

## 2026-11-04 Area_Typetable

- 시작 상태: `Area_Typetable` 시트만 있고 칸은 비어 있었다. `AreaType`의 관련 수치 목차는 반경, 각도, 너비, 길이 네 가지다.
- 완료: 그 네 목차와 스킬 아이디·이름·범위 모양을 넣고, 범위가 이미 있는 약공격 21개와 강공격 10개(20006~20015)를 기입했다. 모양에 쓰는 칸만 숫자를 넣었다. 투사체·직선은 길이와 너비, 원·기둥은 반경, 부채꼴·호는 반경과 각도, 고리는 반경과 너비, 십자는 길이와 너비다. 불꽃 탄환의 사거리 칸은 단어 Reach라 길이는 같은 기본 탄환과 같이 7로 두었다. 강공격 20001~20005와 전략 스킬은 범위 모양이 없어 넣지 않았다.
- 검증: 저장 파일에서 헤더와 31행의 아이디·모양·해당 수치를 다시 읽었다. Unity 테스트 0개.
- 다음 확인: 엑셀 `Area_Typetable` 1행에 반경·각도·너비·길이가 있고, 3행 불꽃 탄환부터 33행 태양 붕괴까지 이어지면 된다.

## 2026-11-04 약공격 10002 이후 수치

- 시작 상태: `main`. 열린 `SkillDatatable.xlsx`에서 10002~10007과 10018~10021은 이름·등급·속성만 있고 전투 수치가 없었다.
- 완료: 그 10행에 MP, 쿨타임 0, Instant, 사거리, 범위, 투사체, 타격, 기본 수치, ATK 계수, 설명을 채웠다. 10001 불꽃 탄환과 10008~10017, 강공격 표는 수치를 바꾸지 않았다. 아이콘·애니메이션·프리팹·사운드는 그대로 비어 있다.
- 검증: 저장 후 엑셀에서 10행의 ID·MP·기본 수치·계수를 다시 읽었다. Unity 테스트 0개. 전투 로딩은 확인하지 않음.
- 다음 확인: LightSkilltable 4~9행과 20~23행. 강공격 20001~20005는 여전히 수치가 없다.

## 2026-11-03 불속성 스킬 20개 추가

- 시작 상태: `main`, HEAD `99a471d`. `SkillDatatable.xlsx`는 엑셀에서 열려 있었고, 약공격 불꽃 탄환만 전투 수치가 있었다. 약공격 불 스킬 7개, 강공격 불 스킬 5개.
- 완료: 열린 통합 문서에 저장했다. LightSkilltable 10008~10017에 불속성 약공격 10개, HeavySkilltable 20006~20015에 불속성 강공격 10개를 이름·등급·MP·쿨타임·시전·사거리·범위·타격·기본 수치·계수·설명까지 넣었다. 약공격은 쿨타임 0, Instant. 강공격은 쿨타임 0, Charge, 차징 0.45~0.95초. 아이콘·애니메이션·프리팹·사운드는 비워 두었다. 기존 불꽃 탄환~태양 검, 화염 망치~운석검의 빈 수치는 바꾸지 않았다.
- 배치: 약공격 새 행은 태양 검 다음이다. 얼음 탄환·바람 화살·암석포·전기 화살은 21~23행이 아니라 20~23행으로 내려갔고, ID 수식이 10018~10021을 붙였다. 이름 없는 10008행의 Mystic 칸은 열풍 탄이 대신한다. FusionSkilltable은 그대로 태양 검·화염 강타·플레어 탄환을 가리킨다.
- 검증: 엑셀에서 새 20행의 ID·이름·MP·기본 수치·계수를 다시 읽었다. Unity 테스트 0개. 게임 로딩과 전투는 확인하지 않음.
- 다음 확인: 열린 엑셀의 LightSkilltable 10~19행, HeavySkilltable 8~17행을 본다. 저장 후 다시 열어도 같은 이름이면 반영된 것이다. 이 표는 아직 전투 실행에 연결되어 있지 않다.

## 2026-11-03 body-charge 주먹 이펙트

- 시작 상태: `main`, HEAD `99a471d`. `body-charge/east` 0~7.png는 사용자가 주먹의 붉은 이펙트를 지운 상태였다.
- 완료: 8방향 `Idle/animations/body-charge`에서 주먹 밖으로 뻗은 붉은 선을 제거했다. 동쪽 0~7은 사용자 수정이라 그대로 두었고, 동쪽 8~10과 나머지 7방향 0~10을 처리했다. 북서 7~10, 남동 6은 이펙트가 없어 픽셀을 바꾸지 않았다. 어깨·등·가슴·허리·무릎의 빨간 장식은 남겼다. 이펙트가 몸을 덮던 자리는 주변 피부색으로 메웠다. 캔버스 188×188, RGBA 88장 유지.
- 남서 재처리: 첫 통과는 남서의 어두운 붉은 선을 남겼다. `south-west/0.png`~`10.png` 11장을 다시 지웠다. 빈 공간으로 뻗은 붉은 픽셀은 프레임 0의 2개를 빼고 0이다. 어깨 원, 무릎, 팔·가슴의 붉은 상처 선은 남겼다.
- 검증: 남서 0·4·8 프레임을 확대해 주먹 바깥 별 모양 선이 줄었는지 확인. Unity 테스트 0개. 에디터 재생은 확인하지 않음.
- 다음 확인: Unity에서 `body-charge/south-west`를 우클릭해 Reimport한 뒤 0~10 프레임을 본다. 주먹 밖으로 뻗은 붉은 선이 없고 어깨·무릎 장식은 남아 있으면 정상이다. 예전 그림이면 Console 임포트 오류를 확인한다.
- 씬, 프리팹, 코드, 메타는 변경하지 않음.

## 2026-11-03 Aseprite 소스 빌드

- 게임 저장소 파일은 이 작업으로 바꾸지 않음. 실행 파일은 `C:\Users\User\source\aseprite\build\bin\aseprite.exe`.
- 완료: 태그 `v1.3.18.6`, Skia `m124-08a5439a6b` Windows Release x64, Visual Studio 2022의 `vcvars64`와 Ninja로 1562개 타깃 링크. `aseprite -b --version` 결과는 `Aseprite 1.3.18.6-dev`.
- 다음 확인: 그 exe를 더블클릭해 창이 열리는지 본다. PATH에는 넣지 않음.

## 2026-11-03 좀비 하운드 견종 교체

- 시작 상태: `main`, HEAD `b71b791`. 작업 트리의 `Zombie_Hound` 그림은 빠져 있었고, 프리팹 `ZombieHound`만 수정돼 있었다. 직전 들개는 짧은 주둥이의 소형 개였고, 몬스터 기획서의 들개·박쥐 수치는 여전히 없다.
- 완료: 잉글리시 폭스하운드 골격의 좀비 들개로 교체했다. PixelLab 캐릭터 `30e3b20a-c9f2-4ed9-aca7-cda990aae8c0`. 늘어진 귀, 긴 주둥이, 구분되는 앞·뒷다리. 8방향 회전, idle 8프레임, run 8프레임. 캔버스 96×96. 클립·컨트롤러·스프라이트 GUID는 유지하고 PNG와 스프라이트 rect, 프리팹 `oldSize`만 바꿨다. 체력 3, 접촉 피해 10, 이동 속도 3. 박스 콜라이더 0.32, 원 반지름 0.16은 그대로다. 스폰 타임라인에는 넣지 않음.
- 검증: 남·동·북·서·남동 회전과 남·북 idle, 남·동·서·북동 run을 눈으로 확인. PNG 136장 모두 96×96, rect 96인 메타 136개, Point 필터와 GUID 유지. Unity 테스트 0개. Unity가 이미 열려 있어 에디터 재생은 확인하지 않음.
- 다음 확인: 열린 Unity의 임포트가 끝나면 `ZombieHound` 프리팹을 테스트 씬에 두거나 `Enemy Spawn System`의 Enemy Prefabs에 넣는다. 플레이어를 따라 달리면 run, 붙으면 idle. 그림이 비거나 예전 소형 개면 `Zombie_Hound` Reimport. 몸이 접촉 판정보다 커 보이면 콜라이더를 맞춘다.
- 속도·무리 스폰 수치는 기획 미정이라 확정하지 않음.

## 2026-11-03 좀비 들개

- 시작 상태: `main`, HEAD `13e4abe`. 몬스터 기획서에는 기본 좀비 HP 3·공격력 10만 확정돼 있고, 들개·박쥐 대응 수치는 없다. `EnemyDatatable.xlsx`는 엑셀이 열어 둔 상태라 읽거나 수정하지 않음.
- 완료: 8방향 좀비 들개. 앞다리와 뒷다리가 겹쳐 한 쌍처럼 보이던 64px 그림을 버리고, 개 골격으로 앞·뒷다리가 구분되는 92px 그림으로 교체했다. 회전, idle, run 각 8프레임. 클립·컨트롤러·프리팹 GUID는 유지하고 PNG와 스프라이트 rect만 바꿨다. 체력 3, 접촉 피해 10, 이동 속도 3. 스폰 타임라인에는 넣지 않음.
- 검증: 남·동 회전과 남쪽 idle, 남·동 run에서 앞다리와 뒷다리가 따로 보이는지 확인. PNG 136장 모두 92×92, rect 92인 메타 136개. Unity 테스트 0개. 에디터 재생은 확인하지 않음.
- 다음 확인: Unity 임포트 후 `ZombieHound` 프리팹을 테스트 씬에 두거나 `Enemy Spawn System`의 Enemy Prefabs에 넣는다. 플레이어를 따라 달리면 run, 붙으면 idle. 그림이 비면 `Zombie_Hound` Reimport.
- 속도·무리 스폰 수치는 기획 미정이라 확정하지 않음.

## 2026-11-03 Beast Zombie Boss idle 모션

- 시작 상태: `main`, HEAD `7cd15af`. Beast Zombie Boss의 8방향 `BossIdle_*` 클립은 회전 스프라이트 1장을 두 번 붙잡은 정지 클립이었다.
- 완료: PixelLab 캐릭터 `45afeb63-7461-402b-9282-8d0bbcc7bdfe`에 `breathing-idle` 템플릿으로 8방향 4프레임을 생성했다. 그룹 `c0647bc4-943d-4c82-890a-78321270802c`. 프레임은 `Idle/animations/idle/{방향}/0.png`~`3.png` 32장. 기존 `BossIdle_South`부터 `BossIdle_NorthWest`까지 8개 클립이 이 프레임을 12샘플, 1초 루프로 재생한다. 컨트롤러 `Boss Idle Directions`와 클립 GUID는 유지했다.
- 검증: 남·북·동 프레임을 눈으로 확인했고, 같은 보스 자세에서 가슴이 늘었다 줄었다. PNG 32장 모두 96×96, Point 필터 메타 32개, 방향 클립 8개가 각 4프레임을 가리킨다. Unity 테스트 0개. Unity가 꺼져 있어 에디터 재생, 화면, 빌드, 기기는 확인하지 않음.
- 다음 확인: Unity로 프로젝트를 연 뒤 임포트가 끝나면 `Boss.controller`의 BossIdle 상태를 재생하거나, 보스전이 있는 씬에서 보스가 멈춘 채 숨 쉬는 모션이 도는지 본다. 스프라이트가 비면 `Idle/animations/idle` 우클릭 → Reimport 후 Console을 확인한다.
- 씬, 프리팹, 코드, Project Settings, 패키지는 변경하지 않음.

## 2026-11-03 스프라이트 필터 설정

- 시작 상태: `main`, HEAD `b3b0de6`, 작업 트리 깨끗함. 기존 Handoff.md는 없었음.
- 완료: `Assets/2.Resources` 하위 TextureImporter의 Sprite(`textureType: 8`) 1,471개를 확인하고 Bilinear였던 908개의 `.meta`를 Point(`filterMode: 0`)로 변경. 기존 Point 563개 유지.
- 검증: 전체 Sprite 1,471개에서 Point가 아닌 항목 0개. Git diff에서 필터 값 외 변경 0줄. `git diff --check` 통과. GUID와 다른 임포트 설정은 유지.
- 실행한 Unity 테스트: 0개. 설정 파일 검사만 수행했으며 Unity 재임포트, 화면 표시, 빌드와 기기는 검증하지 않음.
- 다음 확인: Unity로 돌아가 자동 임포트 완료 후 Project → Assets/2.Resources에서 스프라이트 선택 → Inspector → Filter Mode가 `Point (no filter)`인지 확인. 이전 값이 보이면 해당 에셋 우클릭 → Reimport 후 Console의 임포트 오류 확인.
- 이번 작업에서 씬, 프리팹, 코드, Project Settings, 패키지는 변경하지 않음.

## 2026-11-05 Beast Boss 애니메이션 연결 조사

- 요청은 연결되지 않은 애니메이션 확인이며 런타임/클립/컨트롤러/씬은 수정하지 않았다. 실제 상태 BossRevise / 5d34dad. 시작 때 수정된 AllIn1SpriteShaderLit.shader·LitTransparent.shader를 보존했다.
- BossMvp의 Animator는 Beast_Zombie_Boss/Animator/Boss.controller를 참조한다. idle·move·swipe·swipe-left·body-charge 클립은 컨트롤러에 참조가 있다. 할퀴기 16상태는 BossController의 Animator.Play 직접 호출로 진입하며 화살표 부재만으로 미연결로 판단하지 않는다. 돌진은 body-charge → body-charge-loop 전환과 코드의 BossIdle 복귀가 있다.
- 미사용 원본 이미지: Idle/animations/run 64장, sprint 64장, swipe-both 64장은 Beast Boss 아래 .anim에서 GUID 참조 0개. 각 동작 전용 상태도 현재 Boss.controller에 없다. BossIdle.anim은 컨트롤러 참조가 없는 옛 단일 이미지 클립이며 실제 BossIdle 상태는 방향별 BlendTree를 사용한다.
- swipe 일부 방향은 Animator/FrameSources의 대체 이미지를 사용하므로 원본 이미지 참조 0을 공격 연결 누락으로 해석하지 않는다. idle 일부 원본 프레임도 대체 GUID를 사용하며 이번에는 화면 품질을 판정하지 않았다.
- 검증은 에셋 텍스트·GUID·코드 호출 대조만 수행. 실행 테스트 0개, Unity 재생/컴파일 미실행. 다음은 사용자가 run/sprint/swipe-both를 어떤 패턴에 사용할지 정한 뒤 필요한 연결 작업. 자동으로 패턴을 추가하지 않았다.
- 직접 확인: Project → Beast_Zombie_Boss/Animator/Boss.controller → Animator에서 BossIdle/BossWalk의 BlendTree, 할퀴기 16상태와 body-charge 두 상태 확인. Idle/animations의 run/sprint/swipe-both는 이미지가 있어도 현재 전용 재생 상태가 없는 것이 조사 결과다. 플레이 검증 시 Tools > Play From Title 해제 → MainTestScene에서 보스 추적/할퀴기/돌진 확인. 이상 시 Console 첫 오류, BossMvp 및 씬 인스턴스 Animator Controller와 Overrides 확인.

## 2026-11-05 Beast Boss 미사용 동작 클립·상태 추가

- 사용자 요청에 따라 run/sprint/swipe-both의 8방향 원본을 사용하는 .anim 24개와 meta를 추가했다. 기존 BossWalk의 12fps 형식을 기준으로 8프레임, 길이 약 0.667초. run/sprint는 반복, swipe-both는 비반복이다. 기존 클립·meta GUID는 유지했다.
- Boss.controller에 BossRun/BossSprint/BossSwipeBoth와 FacingX/FacingY 방향 BlendTree 3개를 추가했다. BossSwipeBoth는 종료 시 기존 BossIdle로 복귀한다. 기존 기본 상태·파라미터·전이·런타임 패턴/피해/이동 속도는 변경하지 않았다. 새 상태는 재생 가능하도록 등록한 단계이며 기존 BossController가 자동 호출하지 않는다. 양손 공격 피해 이벤트는 임의로 추가하지 않았다.
- 정적 검증: 새 24클립의 컨트롤러 참조, 원본 192프레임 GUID/fileID 일치, 각 클립 9키(끝 유지 키 포함), 컨트롤러 YAML 객체 ID 중복 없음 확인. Unity 컴파일/임포트/실행 테스트 0개. 씬·BossMvp 프리팹 사용자 변경 및 셰이더 사용자 변경을 보존했다.
- 직접 확인: Unity 임포트 완료 → Console 첫 오류 확인 → Project에서 Beast_Zombie_Boss/Animator/Boss.controller 열기 → BossRun/BossSprint/BossSwipeBoth 더블클릭 → Inspector BlendTree Preview에서 FacingX/FacingY를 (1,0), (0,1), (-1,0), (0,-1) 및 대각선으로 바꿔 방향별 클립 확인. Run/Sprint는 반복, SwipeBoth는 비반복이어야 한다. 새 동작은 기존 플레이 패턴에서 자동 발동하지 않는다. Missing이면 Console 첫 오류와 클립 Sprite 참조 확인. 다음 작업은 각 동작의 실제 사용 패턴을 정한 뒤 코드 진입·이탈/공격 판정을 연결하는 것이다.

## 2026-11-05 Idle West/NorthWest Missing Sprite 修正

- 사용자 지적대로 BossIdle_West의 0·1프레임과 BossIdle_NorthWest의 2프레임은 프로젝트에 존재하지 않는 GUID를 참조했다. 이전 조사에서 대체 이미지 참조로 추정한 설명을 정정한다. PNG는 존재하며 클립 연결이 깨진 상태였다.
- 해당 3개 참조를 현재 idle/west 및 idle/north-west PNG meta의 GUID와 실제 Sprite fileID로 교체했다. 커브와 pptrCurveMapping 양쪽을 수정했다. 이미지·meta·클립 GUID·재생 타이밍·씬/프리팹 사용자 변경은 보존했다.
- 정적 검증: 두 클립 8/8 프레임 키와 바인딩 매핑이 원본 Sprite GUID/fileID와 일치. Unity 실행 테스트 0개, 임포트·화면 미검증.
- 직접 확인: Unity 임포트 완료 → 보스 선택 → Window > Animation > Animation → BossIdle_West와 BossIdle_NorthWest 선택 → 4개 Sprite 키에 Missing이 없고 Preview 재생 중 사라지는 프레임이 없어야 한다. 남으면 Console 첫 오류, 해당 클립 Reimport, 현재 선택 객체의 Animator Controller를 확인한다.

## 2026-11-05 West/NorthWest Sprite 미생성 원인 수정 및 실제 에디터 확인

- 사용자 재보고로 재조사. 앞선 GUID 수정만으로는 불충분했다. 실제 PNG 8장(west/north-west 각 4장)은 96×95인데 meta의 Sprite rect가 96×96이었다. 열려 있는 Unity에서 강제 임포트 시 rect가 이미지 밖이라 Sprite가 생성되지 않는 경고와 LoadAllAssetsAtPath Sprite 부재를 재현했다.
- 해당 8개 meta의 Sprite rect height만 96 → 95로 수정했다. 이미지·GUID·Sprite internalID는 유지했다. 임시 Editor 도구로 원본을 강제 재임포트하고 실제 Sprite 객체를 두 Idle 클립의 키에 할당해 해당 클립만 저장했다. 도구와 자동 생성 meta는 검증 후 제거했다. 씬·프리팹·셰이더 사용자 변경은 보존했다.
- 실제 검증: 실행 중 Unity 6000.5.0f1에서 임시 도구 컴파일/실행 완료, 두 클립 8/8 키가 null이 아닌 imported Sprite임을 AnimationUtility.GetObjectReferenceCurve로 확인. 정적 PNG 경계 검사 8/8 통과. 실행 PlayMode 테스트 0개, 화면 재생 미검증. 결과 .utmp/BossIdleWestRepair/result.txt는 생성물이며 영속 근거는 이 기록과 meta/클립 변경이다.
- 직접 확인: Project에서 BossIdle_West 선택 → Animation 창에서 Preview → 4개 키에 Sprite가 있고 보스가 사라지는 구간이 없어야 한다. BossIdle_NorthWest도 동일. 안 보이면 Console 첫 오류와 Preview 대상 SpriteRenderer/Animator를 확인한다. 이전 Sprite 영역 오류 로그는 수정 전 재현 기록이다.

## 2026-11-05 그림자 크기·발밑 위치 고정

- 사용자 요청에 따라 GroundShadow의 크기/발밑 위치 계산을 최초 유효 Sprite 배치 때 한 번만 수행하도록 변경했다. 이후 애니메이션 Sprite 변경 때 재계산하지 않고 부모 자식 Transform으로 이동을 따라간다. 최초 크기는 기존 WidthRatio/HeightRatio/FootOverlap 규칙을 유지하므로 캐릭터별 시작 크기를 보존한다. 같은 몸에 Attach 재호출·풀 재활성화에도 고정을 유지한다. 몸 Renderer가 달라지면 다시 초기화한다. 캐릭터 자체 Transform 스케일 변경은 그림자에도 적용된다.
- 회귀 소스: GroundShadowTests.AttackSpriteDoesNotResizeOrMoveShadow 추가. 공격용 큰 Sprite 교체 후 크기·발밑 오프셋 유지, 캐릭터 이동 추종, Attach 재호출 후 크기 유지를 확인한다.
- 실제 검증: 열려 있는 Unity 6000.5.0f1의 임시 Editor 검증 도구로 수정 전 FAIL(attack resized shadow) 재현 → 수정 후 PASS(크기/오프셋 유지·이동 추종·재연결 유지). 원본 프로젝트 C# 재컴파일 완료 후 도구 실행. NUnit 러너 실행은 0개이며 위 결과는 Editor 회귀 검증 1건이다. 임시 도구와 meta는 제거했다. 기존 패키지 HDRP-Editor-ref.asmref 참조 경고는 남아 있다. 결과 .utmp/GroundShadowFixed/result.txt는 생성물이다.
- 사용자 씬·프리팹·애니메이션·meta·셰이더 변경은 보존했다. 이번에는 GroundShadow 런타임·회귀 테스트·이 문서만 영속 변경. 실제 보스 애니메이션 화면/PlayMode/기기 검증은 미실행.
- 직접 확인: 컴파일 완료 후 기존 Play를 종료하고 다시 시작 → Tools > Play From Title 해제 → MainTestScene에서 보스 추적·할퀴기·돌진 확인. 그림자는 처음 크기를 유지하며 발밑을 따라가고 공격 때 넓어지지 않아야 한다. 플레이어/일반 적도 동일. 이상 시 Console 첫 오류, Ground Shadow 중복 여부, 부모 Transform 스케일, 최초 스프라이트 상태를 확인한다. 시작 크기 자체의 미세 조정은 별도다.

## 2026-11-05 보스 공격 범위 VFX 피격 반짝임 제외

- 사용자 승인에 따라 Combat.Runtime에 HitFlashExcluded 표식 컴포넌트를 추가하고 BossAttackHitVfx가 생성하는 할퀴기/돌진 SpriteRenderer 오브젝트에 붙였다. EnemyHealth는 색 수집 때 기존 GroundShadow와 이 표식을 제외한다. 따라서 Flash/RestoreColors/재스폰 색 복원은 몸 렌더러만 처리하고 VFX의 Range Color/알파를 덮어쓰지 않는다. 기존 어셈블리 참조 방향과 씬·프리팹은 변경하지 않았다.
- 회귀 소스 HitFlashExclusionTests 추가: 몸의 흰색 반짝임·원래 색 복원 유지, 제외 VFX의 RGBA가 반짝임·복원·재스폰 동안 유지되는지 확인한다.
- 수정 전 열린 에디터의 임시 검증 도구에서 FAIL: VFX color overwritten by flash를 재현했다. 중단 후 사용자가 검증은 직접 하겠다고 했으므로 수정 후 Unity 실행·테스트 검증은 수행하지 않았다. 임시 Editor 검증 도구 및 meta는 제거했고 영속 회귀 테스트 소스는 유지했다. 코드 diff 공백 검사만 수행했다.
- 직접 확인: 기존 Play 종료 → 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → 보스 할퀴기 중 플레이어 공격으로 보스를 피격. 몸만 잠시 흰색이고 부채꼴은 설정한 Range Color와 투명도를 유지해야 한다. 돌진 충돌 원도 유지되는지 확인한다. 다음 공격과 재스폰 후에도 확인. 이상 시 Console 첫 오류, 생성된 Boss Slash/Dash Hit VFX의 HitFlashExcluded 컴포넌트, Range Material 연결 확인. Range Color Inspector 값 자체 변경이나 Glow 과다 노출은 이번 수정과 별개다.

## 2026-11-05 Beast Boss 2페이즈 진입 로그

- 사용자 요청의 Boss 페이지를 현재 Beast Boss의 페이즈로 해석해 BossController.CurrentPhase(초기 1)를 추가했다. 생존 중 현재 HP가 전체 최대 HP의 50% 이하이면 2로 전환하고 요청 문구 `2페이지 돌입!`을 한 번 출력한다. 공격 패턴·속도·애니메이션·피해·UI는 변경하지 않았다.
- EnemyHealth에 읽기 전용 MaxHealth를 노출해 진입 시점의 남은 HP가 아니라 실제 최대 HP를 기준으로 판정한다. SpawnGeneration 변경 시 1페이즈로 초기화하므로 풀 재스폰에 대응하며 단순 disable/enable만으로 로그를 반복하지 않는다. 사망 타격으로 즉사한 경우에는 페이즈 로그를 출력하지 않는다. HordeLordBoss의 기존 별도 페이즈 로직은 변경하지 않았다.
- 검증: diff 공백 검사만 수행. 사용자 요청대로 Unity 실행/컴파일/자동 테스트는 수행하지 않았으며 새 테스트 결과 0개. 기존 변경 모두 보존.
- 직접 확인: 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → Beast Boss 체력을 줄인다. 최대 HP의 50%를 초과할 때 로그가 없어야 하며 정확히 절반 또는 그 이하가 되는 첫 프레임에 Console `2페이지 돌입!` 한 번. 추가 피격에도 반복되지 않아야 한다. 실제 풀 재스폰 시 다시 1페이즈부터 시작. 오류 시 Console 첫 오류, BossController 활성/EnemyHealth MaxHealth와 CurrentHealth 확인. 2페이즈 패턴은 아직 추가하지 않았다.

## 2026-11-05 2페이즈 패턴 1·2 사이 원형 공격 추가

- 최종 사용자 정정: 패턴 1 대체가 아니라 패턴 1 → 조건부 추가 원형 공격 → 패턴 2(오른손/왼손) → 패턴 1이다. 보스 중심·반경 8·애니메이션 없음·기본 대기 0.8초(Inspector 변경 가능), 기존 돌진 종료 반경 3은 유지하도록 승인받았다.
- BossController에 phaseTwoAreaDistance(4,14), phaseTwoAreaRadius(8), phaseTwoAreaDelay(0.8)를 추가했다. 패턴 1 종료 후 기존 pattern1ToPattern2Delay를 기다린 다음 선택 시점에 거리를 한 번 확인한다. 2페이즈이고 거리 >4 && <=14이면 BossPattern.PhaseTwoArea를 1회 삽입한다. 조건 불충족이면 건너뛰고 기존 일반/돌진 거리 선택으로 돌아간다. 추가 공격 자체는 nextNormalPattern을 바꾸지 않으므로 이후 근거리에서 패턴 2를 이어간다. 원거리 돌진도 기존 일반 패턴 순서를 보존한다.
- 원형 공격 동안 EnemyFollow를 잠시 중지하고 게임 시간 0.8초 후 현재 Rigidbody2D 보스 위치에서 판정한다. 애니메이션·애니메이션 이벤트를 새로 호출하지 않는다. 기존 ShowDashImpact를 반경 8로 호출해 타격 시점에만 원을 표시한다. 피해 수신자별 1회 적용을 기존 돌진과 공통 ApplyCircleDamage로 분리했다. 피해량은 현재 damage(사용자가 추가한 2페이즈 배수 포함)를 사용한다. 일시정지 시 대기 시간도 멈춘다. 사망/비활성화/타깃 소멸 시 늦은 피해를 막고 추적 복원은 기존 생존 가드를 따른다.
- 선택 거리 4~14와 실제 피해 반경 8은 서로 다르므로, 선택 시점에 8~14에 있던 플레이어는 공격 시 반경 밖이면 피해를 받지 않는다. 이는 승인 수치를 그대로 적용한 결과다. 기존 BossPatternRangeView/Gizmo는 기본 패턴 디버그 표시를 유지하며 새 원형 공격의 사전 경고는 추가하지 않았다.
- 사용자 변경인 Multiple2·damage/follow.moveSpeed 배수·기존 Inspector 수치·씬/프리팹/애니메이션 변경은 보존했다. 이번 변경은 BossController/BossPattern/인수인계뿐이다. 사용자 요청대로 Unity 컴파일/플레이/자동 테스트는 실행하지 않았다. diff 공백 검사 통과, 새 실행 테스트 0개.
- 직접 확인: Play 종료 → 컴파일 완료 → Tools > Play From Title 해제 → MainTestScene Play → Boss HP 50% 이하로 2페이즈 진입 → 패턴 1 한 번 할퀴기 후 다음 선택 시점에 플레이어 거리를 4 초과~14로 유지. 보스가 멈춰 0.8초 후 보스 중심에 반경 8 원 표시/피해, 근거리 복귀 후 패턴 2의 두 번 할퀴기, 다음은 패턴 1이어야 한다. Inspector의 2페이즈 추가 원형 공격/Phase Two Area Delay로 시간 변경 확인. 1페이즈·거리4이하·14초과에는 추가 공격이 없어야 하고 기존 돌진 반경은 그대로여야 한다. 이상 시 Console 첫 오류, CurrentPhase/다음 패턴 시점의 거리, BossController의 새 거리·반경·대기값, Range Material과 BossAttackHitVfx 연결을 확인한다.

## 2026-11-05 BossPatternRangeView 2페이즈 범위 연계·Scene 조절

- 사용자 요청에 따라 BossPatternRangeView에 추가 원형 공격 전용 Mesh/Renderer와 최소·최대 발동 거리 선을 연결했다. PhaseTwoArea의 대기 구간 동안 보스 중심에 실제 PhaseTwoAreaRadius의 원을 표시한다. 반경 변경 시 메시를 갱신한다. 거리 선은 2페이즈부터 표시하며 추가 공격 중 이전 할퀴기 잔류 범위는 숨긴다. showInGameRanges와 컴포넌트 비활성화 시 표시를 숨기고 새 메시도 파괴 시 정리한다.
- BossController의 원형 반경·발동 거리 읽기 전용 프로퍼티를 추가했다. 값의 소유권은 BossController에 유지하고 씬·프리팹은 자동 저장하지 않았다.
- Scene 비재생 미리보기: BossPatternRangeView의 Show Scene Area Range가 켜져 있고 보스를 선택하면 Gizmos로 피해 반경 주황색, 발동 최소/최대 거리 청록색 원을 표시한다. 새 Assets/Editor/BossPatternRangeViewEditor는 Inspector는 기본 표시를 유지하고 OnSceneGUI의 슬라이더 핸들로 보스 오른쪽(반경), 왼쪽(최소 거리), 위쪽(최대 거리)을 조절한다. SerializedObject/Property로 BossController 실제 설정을 수정해 Undo/Redo 및 프리팹 Overrides를 지원한다. EditMode용 임시 GameObject/Material/Mesh 생성은 하지 않는다.
- 검증은 diff 공백 검사만 통과. 사용자 요청대로 Unity 실행/컴파일/자동 테스트 미실행, 실행 테스트 0개. UI 핸들·Undo·실제 게임 화면 확인은 사용자에게 남긴다. 기존 사용자 변경 모두 보존.
- 직접 확인: Play 종료·컴파일 완료 → MainTestScene의 BossMvp 선택(아직 없으면 BossMvp 프리팹 모드) → Scene 뷰 Gizmos 켜기 → BossPatternRangeView의 Show Scene Area Range 켜기 → 주황/청록 원과 3개 라벨 핸들 확인. 오른쪽 주황 핸들을 드래그하면 BossController > 2페이즈 추가 원형 공격 > Phase Two Area Radius와 원 크기가 같이 바뀌어야 한다. 왼쪽/위쪽 청록 핸들로 거리 X/Y 변경 후 Ctrl+Z 복원 확인. 대기 시간은 BossController의 Phase Two Area Delay에서 변경한다. Play 중에는 HP 절반 이하 → 패턴 1 이후 거리 조건 충족 시 추가 원형 공격 대기 구간의 원 표시를 확인한다. Play 중 값은 종료 시 돌아가므로 영속 조절은 EditMode에서 저장한다. 안 보이면 Console 첫 오류, Gizmos/컴포넌트 토글/선택 여부, Show In Game Ranges, RangeView의 부착 여부를 확인한다.

## 2026-11-05 2페이즈 원형 공격을 독립 조건부 특수패턴으로 변경

- 사용자 정정에 따라 패턴 1·2 사이 삽입 예약(areaAttackPending)을 제거했다. SelectAvailablePattern에서 거리 기반 특수패턴으로 직접 선택한다. 우선순위는 돌진 거리 조건 → 2페이즈 원형 거리 조건(기본 >4 && <=14) → 근거리 일반 패턴 → 추적이다. Inspector에서 거리 조건이 겹치면 기존 돌진을 우선한다.
- 원형 특수패턴은 nextNormalPattern을 변경하지 않아 기존 패턴 1/2 교대 순서를 보존한다. 진행 중인 공격은 중단하지 않고 기존 nextPatternTime 대기가 끝난 다음 선택한다. 특수패턴 종료 후 별도 쿨타임을 임의로 추가하지 않았으므로 거리 조건이 계속 맞으면 원형 공격을 연속 선택할 수 있다(매번 기존 0.8초 대기). 반경8·보스중심·애니메이션 없음·Inspector 대기 조정 및 BossPatternRangeView/Scene 핸들 연계는 유지했다.
- 변경 파일은 BossController와 이 기록이다. 씬/프리팹 등 기존 변경을 보존했다. diff 공백 검사 통과. 사용자 요청대로 Unity 실행·컴파일·자동 테스트 미실행, 새 실행 테스트 0개.
- 직접 확인: Play 재시작 → MainTestScene → 보스 2페이즈 → 거리 4 초과~14에서 패턴 1/2 차례와 무관하게 원형 특수패턴 선택 확인. 보스 중심에서 설정 대기 후 반경8 피해/범위 표시가 있어야 한다. 근거리 복귀 시 보류 중이던 일반 패턴을 이어가고 원거리에서는 기존 돌진이 나와야 한다. 거리 유지 시 연속 원형 공격은 현재 의도된 조건 선택 결과다. 안 나오면 Console 첫 오류, CurrentPhase, Inspector의 Phase Two Area Distance와 Special Pattern Distance 중복, 기존 일반 패턴 대기시간을 확인한다.

## 2026-11-05 원형 특수패턴 후 일반 패턴 강제 진행·내부 쿨타임

- 사용자 요청에 따라 원형 공격 종료 후 nextNormalPattern을 패턴1로 지정하고 areaFollowupPending 동안 추적/근거리 패턴1→기존 간격→패턴2를 먼저 완료하도록 변경했다. 이 구간에는 돌진·원형 특수패턴이 끼어들지 않는다. 패턴2 종료 후 기존 패턴2→1 간격을 거쳐 특수패턴 거리 선택을 다시 허용한다. 기존 돌진 종료 처리 자체는 변경하지 않았다.
- 사용자 지정 내부 쿨타임 3초를 phaseTwoAreaCooldown(Inspector 변경 가능)으로 추가했다. 원형 공격 종료부터 Time.time으로 계산한다. 일반 패턴1·2 완료와 쿨타임 만료를 모두 만족해야 원형 공격을 재사용한다. 일시정지 중에는 쿨타임도 멈춘다. SpawnGeneration 변경 때 재사용 시간과 후속 일반 패턴 가드를 초기화한다.
- 반경8/대기0.8/거리 조건/Scene 핸들·RangeView는 그대로 유지한다. 씬·프리팹·사용자 배수 변경은 보존했다. 이번 변경은 BossController/인수인계만이다. diff 공백 검사 통과. 사용자 요청대로 Unity 실행·컴파일·자동 테스트 미실행, 실행 테스트0개.
- 직접 확인: Play 재시작 → MainTestScene → 2페이즈·원형 공격 거리 조건 충족 → 원형 공격 후 보스가 추적하여 근거리 패턴1 한 번·패턴2 두 번을 수행하고 나서야 특수패턴을 다시 선택하는지 확인한다. Inspector > 2페이즈 원형 특수패턴 > Phase Two Area Cooldown 기본3초, 늘려 재사용 제한 확인. 거리를 계속 벌리면 근거리 일반 패턴 완료까지 추적하며 특수패턴이 반복되지 않아야 한다. 오류 시 Console 첫 오류, 가까운 거리 도달/장애물 여부, 패턴 간격/쿨타임, 새 필드에 0 등의 씬 인스턴스 값이 저장되어 있는지 확인한다.

## 2026-11-05 원형 특수패턴 표시 수명 정리

- 사용자 최종 지시는 잠깐 타격 표시가 아니라 패턴 시작 때 범위를 보여주고 패턴 종료 때 즉시 숨기는 것이다. BossPatternRangeView의 areaRenderer.enabled = ActivePattern == PhaseTwoArea를 유지해 대기 시작부터 피해 적용/종료까지 보스 중심의 실제 원형 반경을 표시한다.
- PerformPhaseTwoAreaAttack에서 ShowDashImpact 호출을 제거해 종료 후 0.2초 추가로 남는 원형 VFX를 없앴다. 기존 돌진 타격 VFX는 그대로 유지한다. 새로 추가했던 게임 중 발동 최소/최대 거리 선은 제거해 원형 특수패턴에는 실제 피해 원만 표시한다. Scene 뷰 Gizmos/핸들의 최소·최대 거리 및 반경 편집은 유지한다. 기존 일반 근접/돌진 디버그 거리 선은 변경하지 않았다.
- 쿨타임3초·피해반경8·대기0.8·원형 후 일반1/2 진행은 유지. 사용자 씬/프리팹 등 보존. diff 공백 검사만 수행했고 사용자 요청대로 Unity 실행/컴파일/자동 테스트 미실행(실행 테스트0개).
- 직접 확인: Play 재시작 → MainTestScene → 2페이즈 원형 특수패턴 발동. 패턴 시작과 동시에 보스 중심 원이 나타나고 0.8초 후 피해 적용/종료 시 사라져야 한다. 종료 뒤 발광 원이 더 남지 않아야 한다. 표시가 없으면 BossPatternRangeView 활성과 Show In Game Ranges, Console 첫 오류를 확인한다. Scene의 선택 Gizmos는 편집용이며 게임 표시 수명과 별개다.

## 2026-11-05 원형 특수패턴 인게임 표시를 BossAttackHitVfx로 이전

- 사용자 요청에 따라 원형 특수패턴의 인게임 표시 책임을 BossPatternRangeView의 디버그 MeshRenderer에서 BossAttackHitVfx의 전용 Boss Area Hit VFX SpriteRenderer로 옮겼다. 기존 CreateCircleSprite/CreateRenderer/Place를 재사용해 Range Material/Range Color/Glow/Radial 360도 설정을 할퀴기와 통일했다. 전용 렌더러도 HitFlashExcluded 표식을 받으며 같은 Sprite/Texture를 공유한다.
- BossAttackHitVfx.ShowArea/HideArea를 추가했다. BossController가 원형 공격 시작 때 ShowArea를 호출하고 finally에서 HideArea를 호출한다. Hide/OnDisable에도 포함해 중단·사망·비활성화 시 숨긴다. 반경은 공격 시작 때 한 번 저장해 표시와 실제 타격 판정에 같은 값을 사용한다. 보스 자식으로 움직임을 따라간다. 종료 후 지연 페이드나 타격 잔류 원은 추가하지 않았다.
- BossPatternRangeView에서 원형 공격의 인게임 메시 생성/표시/정리를 제거해 중복 표시를 없앴다. 기존 할퀴기·돌진 디버그 표시 및 원형 공격의 Scene Gizmos/편집 핸들은 유지했다. Show In Game Ranges가 꺼져 있어도 새 원형 VFX는 표시된다. 반경/거리/대기/쿨타임은 기존처럼 BossController에서 설정한다. 기존 머티리얼/씬/프리팹/meta를 수정하지 않았다.
- diff 공백 검사 통과. 사용자 요청대로 Unity 실행·컴파일·자동 테스트는 수행하지 않았다(실행 테스트0개). 기존 사용자 변경 모두 보존했다.
- 직접 확인: Play 종료 → 컴파일 완료 → MainTestScene Play → 2페이즈 원형 특수패턴 발동. BossAttackHitVfx의 Range Color로 보스 중심 원이 시작부터 0.8초 동안 표시되고 피해 적용/종료 시 즉시 사라져야 한다. Show In Game Ranges를 꺼도 동일해야 한다. 범위 중 보스를 타격해도 색이 흰색으로 덮이지 않아야 한다. 원형 후 일반1·2 및 쿨타임3초는 유지. 안 보이면 Console 첫 오류, BossAttackHitVfx 활성/Range Material/Range Color 알파, 생성된 Boss Area Hit VFX 렌더러와 카메라 레이어를 확인한다. Scene Gizmos/핸들의 편집 기능은 별도로 확인한다.

## 2026-11-05 2페이즈 원형 후 돌진 차단 수정

- 사용자 재보고 원인: SelectAvailablePattern의 areaFollowupPending 분기가 돌진 거리 조건보다 앞에 있어 원형 공격 후 일반1/2를 마칠 때까지 원거리에서도 None을 반환했다. 조건 순서로 원인을 확인했으며 Unity 실행 재현은 사용자 요청에 따라 수행하지 않았다.
- 돌진 거리 검사를 최우선으로 이동했다. 원형 후 일반 패턴 진행 중에도 원거리면 돌진하여 접근할 수 있고, 돌진은 nextNormalPattern/areaFollowupPending을 변경하지 않아 가까워진 뒤 남은 일반1/2를 이어간다. 원형 재사용은 기존 일반1/2 완료·내부 쿨타임3초 조건을 유지한다. 이전 기록의 돌진도 후속 일반 패턴에 끼어들지 않는다는 동작은 이번 수정으로 변경됐다.
- 회귀 소스 BossAreaFollowupTests 추가: 일반1/2 각각 대기 중 원거리 돌진 허용·일반 순서 보존·중거리 추가 원형 차단·근거리 일반 패턴 선택 확인. 테스트 실행0개, 컴파일/플레이 미실행. diff 공백 검사만 수행했다. 기존 씬/프리팹/사용자 변경 보존.
- 직접 확인: Play 재시작 → MainTestScene → 2페이즈에서 원형 공격 사용 후 플레이어를 Special Pattern Distance 이상으로 이동. 돌진 시작 로그와 접근이 나와야 하고 가까워지면 일반1/2를 이어가야 한다. 원형은 연속 발동하지 않아야 한다. 안 되면 Console 첫 오류, 기존 패턴 종료/대기 여부, 플레이어와 보스 실제 중심 거리 및 Inspector Special Pattern Distance, 이동 장애물을 확인한다.

## 2026-11-05 BossPatternRangeView를 Scene 전용으로 정리

- 사용자 요청에 따라 BossPatternRangeView의 모든 인게임 표시 코드/설정(showInGameRanges, 선 두께·색·알파·지속시간, Awake/LateUpdate, GameObject·Mesh·Material·Renderer 생성·갱신·해제)을 삭제했다. Scene의 선택 Gizmos와 기존 범위 편집 핸들에 필요한 showSceneAreaRange/프로퍼티만 유지했다.
- Gizmos 그리기는 UNITY_EDITOR 내부에서 SceneView 카메라일 때만 허용해 Game 뷰의 Gizmos를 켜도 이 스크립트 표시가 나오지 않도록 했다. 컴포넌트를 끄면 Scene Gizmos/편집 핸들도 숨긴다. 실제 할퀴기·돌진·원형 공격 표시는 기존 BossAttackHitVfx가 그대로 담당한다.
- 씬/프리팹과 GUID/meta는 자동 저장·수정하지 않았다. 기존 YAML에 남은 삭제 필드 값은 Unity가 다음 정상 저장 시 정리하며 더 이상 코드에서 사용하지 않는다. 기존 사용자 변경 보존. diff 공백 검사 통과 및 인게임 생성/갱신 키워드 잔존 없음 확인. 사용자 요청대로 Unity 실행/컴파일/자동 테스트 미실행(실행 테스트0개).
- 직접 확인: Play 종료·컴파일 완료 → MainTestScene 보스 선택 → Scene Gizmos/Show Scene Area Range 켜기 → 주황 반경/청록 발동 거리 원·편집 핸들 확인. Play 재시작 후 Boss Pattern Range Debug 자식이 생성되지 않고 Game 뷰에 이 스크립트의 상시 거리 선·붉은 디버그 면이 없어야 한다. 실제 공격 때 BAHV 표시는 유지되어야 한다. 오류 시 Console 첫 오류, Scene 선택/토글 여부, BAHV 활성/Range Material/알파 확인. BossController의 별도 기존 편집용 Gizmos는 이번 요청 범위에서 변경하지 않았다.

## 2026-11-05 원형 특수패턴 Sprint 테스트 애니메이션·이벤트 피해

- 사용자 요청에 따라 기존 BossSprint 방향 BlendTree를 원형 공격 테스트 모션으로 연결했다. 기존 원형 준비 시간 phaseTwoAreaDelay(기본0.8초) 후 Base Layer.BossSprint를 한 번 재생한다. 범위는 준비 시작부터 모션 종료까지 BAHV로 표시한다. 방향은 Sprint 재생 중 고정한다. 일반1/2 후속·원형 쿨타임3초·피해반경8·2페이즈 배수는 유지한다.
- BossSprint_8방향 .anim을 비반복으로 바꾸고 마지막 원본 프레임 시각0.5833333초에 AnimationEvent_ApplyAreaDamage, 클립 끝0.6666667초에 AnimationEvent_AreaAnimationFinished를 추가했다. 피해 시각은 테스트 초기값이며 Animation 창 이벤트로 조절 가능하다. 기존 0.8초는 준비시간으로 남아 피해는 기본 총 약1.383초 이후 발생한다. Animator 속도 변경 시 이벤트 실제 시간도 달라진다.
- 타이머 직후 직접 피해 경로를 제거했다. 원형 공격 실행 중/생존/활성/현재 패턴 가드와 areaHitApplied로 이벤트 중복 피해를 막는다. 이벤트가 없거나 모션이 중단되면 임의로 피해를 보충하지 않는다. 종료 이벤트·상태 이탈·normalizedTime>=1에 따라 종료하고 StopAreaAnimation에서 Idle 복귀, finally에서 BAHV 숨김/추적 복원한다. 사망/OnDisable에서도 모션을 정리한다. Sprint는 제자리 재생이며 실제 돌진 이동은 추가하지 않았다.
- BossController와 Sprint 클립8개 및 인수인계만 변경. .anim meta GUID/Animator Controller/씬/프리팹 사용자 변경 보존. 정적 검사8/8: 각 클립 피해 이벤트1개·종료 이벤트1개·비반복 설정 확인, 코드 공백 검사 통과. 사용자 요청대로 Unity 컴파일·재생·테스트 실행 미수행(실행 테스트0개).
- 직접 확인: Play 종료 → 임포트/컴파일 완료 → MainTestScene → 2페이즈 원형 공격. 범위 표시/0.8초 준비 → Sprint 단발 → 마지막 프레임에서 반경8 내 피해1회 → 종료 시 Idle/범위 숨김/일반1·2 진행 확인. Animation 창 BossSprint_각방향의 이벤트 마커에서 피해 시각을 옮길 수 있다. 한 방향만 바꾸면 방향별 시각이 달라지므로 필요 시8방향 동일하게 조절한다. 오류 시 Console 첫 오류/AnimationEvent 수신 메시지, Animator BossSprint 상태와 Controller 연결, 각 클립 이벤트 이름/Loop Time, 플레이어가 실제 반경 내에 있는지 확인한다.

## 2026-11-05 Sprint 테스트 연결 제거

- 사용자 요청으로 직전 Sprint 시험 연결만 제거했다. 원형 패턴은 다시 BAHV 범위 표시 → phaseTwoAreaDelay(기본0.8초) 대기 → 보스 중심 피해1회 → 범위 숨김/추적 복원으로 동작한다. 원형 전용 애니메이션 상태 검사·재생·종료·피해 이벤트 메서드와 임시 플래그를 제거하고 기존 방향 갱신을 복원했다.
- BossSprint 8클립의 시험 피해/종료 이벤트를 제거하고 기존 반복 설정으로 복구했다. Sprint 클립/컨트롤러 상태 자체는 유지했다. 범위8·쿨타임3·후속 일반1/2·원거리 돌진 허용·Scene 전용 RangeView는 유지했다.
- diff 공백 검사 수행. 사용자 요청대로 Unity 실행/컴파일/자동 테스트 미실행(실행 테스트0개). 씬/프리팹/meta 및 기존 사용자 변경 보존.
- 직접 확인: Play 종료·컴파일 완료 → MainTestScene → 2페이즈 원형 공격. Sprint 없이 범위가 나타나고 기본0.8초 후 피해/범위 종료여야 한다. 문제 시 Console 첫 오류, Phase Two Area Delay와 BAHV 연결 확인.

## 2026-11-05 원형 패턴을 swipe-both 애니메이션으로 시험 연결

- 사용자 요청으로 원형 패턴에 Base Layer.BossSwipeBoth(기존 8방향 BlendTree)를 연결했다. 기존 phaseTwoAreaDelay 기본0.8초 준비 후 양손 할퀴기를 한 번 재생하고, BAHV 원형 범위는 준비 시작부터 모션 종료까지 유지한다. Sprint는 연결하지 않았다.
- 기존 PlaySlashAnimation에 선택적 useArea 경로를 추가해 일반 할퀴기의 상태 종료/이탈 감지와 추적 중지/복원을 재사용한다. 원형에서는 부채꼴 VFX를 켜지 않고 외부 원형 표시를 유지한다. 공격 중 방향 BlendTree 입력 갱신은 멈춰 방향을 고정한다. 일반 공격은 기존 방식이다.
- BossSwipeBoth_8방향 비반복 클립에 AnimationEvent_ApplyAreaDamage(마지막 원본 프레임0.5833333초)와 AnimationEvent_AttackAnimationFinished(클립 종료0.6666667초)를 추가했다. 피해는 이벤트에서만 발생하고 활성/현재패턴/중복가드로 한 번만 적용한다. 반경은 패턴 시작 때 저장한 값 사용. 기본 준비시간 포함 피해까지 약1.383초(Animator 속도1 기준)이며 이벤트 마커로 시각 조정 가능하다. 일반 할퀴기 이벤트는 원형 패턴에서 피해를 적용하지 않는다.
- 쿨타임3초·원형 후 일반1/2·원거리 돌진 우선·Scene 편집 기능은 유지. 씬/프리팹/meta/AnimatorController 사용자 변경은 보존. 정적 이벤트8클립 연결 및 diff 공백 검사 수행. 사용자 요청대로 Unity 컴파일·재생·테스트 실행 미수행(실행 테스트0개).
- 직접 확인: Play 재시작 → MainTestScene → 2페이즈 원형 발동 → 0.8초 준비 후 swipe-both 단발/범위 유지 → 마지막 원본 프레임 피해1회 → 종료 후 범위 숨김/Idle/일반1·2 진행. Animation 창 BossSwipeBoth_각방향의 ApplyAreaDamage 이벤트를 옮겨 타격 시점 조정 가능. 오류 시 Console 첫 오류/이벤트 수신 오류, Animator BossSwipeBoth 상태·8클립 이벤트·비반복 설정, 실제 반경8 안인지 확인한다.

## 2026-11-05 원형 피해 순간 빨간 ParryFlash 확산 테스트

- 사용자 요청으로 Assets/Resources/PlayerDefenseVfx/ParryFlash_03.png를 Assets/0.Scripts/Game/Enemy/Boss/Test/ParryFlash_03_Red.png로 복제했다. 원본 픽셀/알파는 변경하지 않고 복제본 전체 이미지를 Single Sprite/Point로 임포트하여 BAHV의 빨간 tint로 표시한다. PNG 자체를 다시 그리지 않았으며 Project 미리보기는 원본색이다. 신규 GUID 사용, 원본 meta/GUID 보존.
- BossAttackHitVfx에 areaBurstSprite/areaBurstColor/areaBurstDuration(기본0.2초), 전용 Boss Area Burst Test VFX 렌더러와 ShowAreaBurst를 추가했다. 보스 프리팹의 기존 BAHV에 복제본 참조와 빨강/지속시간만 최소 추가했다. 피해 이벤트 AnimationEvent_ApplyAreaDamage에서 실제 피해 반경과 같은 activeAreaRadius로 재생한다. 처음 지름10%에서 cubic ease-out으로 목표 지름(반경*2)까지 확장하며 알파를0으로 줄이고 숨긴다. 이미지 전체 Sprite bounds 기준 크기이며 원본 PNG의 투명 여백은 유지된다. 대기용 범위와 별도라 패턴 정상 종료 뒤에도 짧은 확산을 마치며, 전체 Hide/비활성화 때는 정리한다.
- 신규 효과는 Unlit Sprite 머티리얼을 사용해 기본색 빨강을 유지한다(URP2D Unlit 우선, Sprites/Default 대체). 몸보다 위 sortingOrder, HitFlashExcluded, 기존 Sprite/Texture 재사용. 생성한 전용 Material은 파괴 시 해제한다. Time.deltaTime이므로 일시정지와 함께 정지한다. 피해/쿨타임/기존 Sprite 애니메이션은 변경하지 않았다.
- 정적 diff 공백 검사 수행. Unity 임포트/컴파일/화면·테스트 실행은 사용자 요청대로 수행하지 않았다(실행 테스트0개). 사용자 기존 프리팹 변경은 유지하면서 새 필드만 추가, 씬 저장 없음. 실제 프로젝트의 원본·복제본 PNG bytes 동일함을 복제 방식으로 보장한다.
- 직접 확인: Play 종료 → 임포트/컴파일 완료 → BossMvp의 BAHV > 테스트용 원형 타격 확산에서 Area Burst Sprite/Color(빨강)/Duration0.2 확인 → MainTestScene → 2페이즈 원형 공격. swipe-both 피해 순간 보스 중심에서 작은 빨간 링이 빠르게 반경8 크기까지 퍼졌다 사라져야 한다. Duration으로 속도 조절 가능. 원본 패링 그림은 변경되지 않아야 한다. 안 보이면 Console 첫 오류, Boss 인스턴스 BAHV 새 Sprite 참조(씬 Overrides 포함), Color 알파/머티리얼 Shader 및 카메라 레이어 확인. Project 이미지 색은 tint 전 원본색임에 유의한다.

## 2026-11-05 2페이즈 패턴2 중간 대기 제거

- 사용자 정정: 패턴2의 첫 할퀴기 → 두 번째 할퀴기 사이 딜레이를 2페이즈에서 없앤다. 첫 PlaySlashAnimation 종료 후 CurrentPhase>=2이면 doubleSlashInterval 대기를 건너뛰고 왼손 두 번째 할퀴기를 바로 시작하도록 조건만 변경했다. 1페이즈의 기존 Inspector 간격과 패턴1/2 사이 대기시간은 유지했다. 애니메이션 자체 재생시간/후딜 프레임은 잘라내지 않는다.
- 변경은 BossController 한 조건과 이 기록뿐이며 기존 사용자 변경 보존. diff 공백 검사 통과. Unity 컴파일/재생/자동 테스트는 요청대로 미실행(실행 테스트0개).
- 직접 확인: Play 재시작 → MainTestScene → 1페이즈 패턴2는 기존 두 타 사이 간격 → HP50% 이하 2페이즈 패턴2는 첫 모션 종료 직후 두 번째 모션 시작 확인. 차이가 없으면 Console 첫 오류, 2페이즈 진입 로그, doubleSlashInterval과 애니메이션 자체 종료 이벤트/후딜 프레임을 확인한다.

## 2026-11-05 2페이즈 패턴2 두 번째 할퀴기 반경1.5배

- 사용자 지정대로 2페이즈 패턴2의 왼손(두 번째) 할퀴기에만 Slash Range의1.5배를 적용했다. 공격 시작 때 activeSlashRange에 범위를 저장하고 BAHV 표시·OverlapCircleAll 후보 조회·중심 거리 필터에 같은 값을 사용한다. Inspector slashRange 자체는 수정하지 않으며 다음 공격 시작 때 다시 기본값으로 초기화한다. 각도·피해·첫 타/1페이즈/원형 공격은 유지했다.
- 변경은 BossController와 인수인계뿐이며 기존 사용자 변경 보존. diff 공백 검사 통과. Unity 실행/컴파일/자동 테스트는 요청대로 미실행(실행 테스트0개).
- 직접 확인: Play 재시작 → MainTestScene → 2페이즈 패턴2. 첫 할퀴기는 원래 반경, 종료 직후 두 번째만1.5배 표시/피해 판정이어야 한다(기본값6이면9). 다음 패턴1은 원래 반경으로 돌아와야 한다. 1페이즈 패턴2는 양쪽 같은 기본 범위. 이상 시 Console 첫 오류, CurrentPhase/패턴2 여부와 Slash Range/BAHV 색·머티리얼을 확인한다. Scene의 기본 할퀴기 Gizmo는 기본 slashRange 표시를 유지한다.

## 2026-11-05 2페이즈 진입 직후 원형 패턴1회

- 사용자 요청에 따라 HP50% 이하 최초 2페이즈 진입 때 현재 패턴 코루틴을 중단하고 이전 돌진/할퀴기 플래그·BAHV 표시를 정리한 뒤 원형 패턴을 즉시 선택한다. phaseEntryAreaPending은 일반 패턴 대기/거리/원형 쿨타임/후속 일반 가드보다 우선해 한 번 소비한다. 타깃 없음/비활성·전투 일시정지 때는 대기하며 정상 조건 복귀 후 한 번 실행한다. SpawnGeneration 변경 시 진입 예약을 초기화한다.
- 즉시 발동은 패턴 시작을 뜻하며 기존0.8초 준비·swipe-both·피해 애니메이션 이벤트는 그대로다. 완료 뒤 일반1/2·쿨타임3초가 그대로 적용되고 이후 원형은 기존 거리 조건으로 선택한다. 사용자가 추가한 2페이즈 배수와 pattern2ToPattern1Delay=1.5 변경을 보존했다.
- BossController/인수인계만 수정. diff 공백 검사 통과. 사용자 요청대로 Unity 컴파일/플레이/자동 테스트 미실행(실행 테스트0개). 씬/프리팹/기존 사용자 변경 보존.
- 직접 확인: Play 재시작 → MainTestScene → 보스 HP를 절반 이하로 낮춘다. 2페이지 돌입 로그와 함께 현재 공격/대기를 중단하고 원형 범위가 표시되어야 한다. 거리 조건 밖에서도 진입1회는 발동하되 실제 반경 밖이면 피해는 없어야 한다. 기존 준비 후 swipe-both 타격 이벤트/빨간 확산 → 일반1/2 확인. 추가 피격마다 강제 원형이 반복되지 않아야 한다. 오류 시 Console 첫 오류, 체력/CurrentPhase, 타깃·일시정지 상태, BAHV/Animator 참조 확인.
