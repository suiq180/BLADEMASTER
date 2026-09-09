# BLADEMASTER 작업 일지

## 다음 할 일 (백로그)

- [x] `StageManager` 고급 튜닝(프리셋 타이밍·`forceSingleMonsterInEarlyWaves`) — 2026-08-14 구현 완료, 아래 로그 참고
- [ ] 플레이 검증: 상단 HUD `처치/필드/목표까지/출현대기`·1웨이브·A 평타·3택 보상·I 인벤·Bringer 보스 — 2026-08-14 정적 코드 리뷰로 1차 검증(버그 1건 발견·수정), **Unity 에디터 실제 플레이 검증은 아직 미완료**
- [x] 스테이지 선택 미리보기 이미지 교체/크롭 — 2026-08-14 stage1/stage2 교체 완료, stage0_ruins는 보류(아래 참고)
- [x] 포스트 프로세싱 조정(블룸/컬러 그레이딩/모션 블러) — 2026-08-14 2차 세션에서 구현, 아래 로그 참고. **Unity 에디터에서 실제 화면 확인 아직 미완료**
- [x] 히트스탑/카메라 셰이크 미세 조정 — 2026-08-14 3차 세션에서 구현, 아래 로그 참고. **Unity 에디터 실제 플레이 확인 아직 미완료**
- [x] 전체 버그 목록 정리 — 2026-08-14 3차 세션에서 `BUG_LIST.md` 작성 (프로젝트 루트)
- [ ] 2주차~6주차 항목(공격/피격 모션 추가, 신규 적 2종, 새 구역 레이아웃 구현, 적 AI 패턴 설계, 서브퀘스트 기획) — 스프라이트·프리팹 등 아트 리소스가 필요한 항목은 에디터 없이는 보류. 순수 기획 문서 성격인 "적 AI 패턴 설계"/"서브퀘스트 기획"은 다음에 이어서 가능
- [ ] (신규) 유니티 에디터에서 컴파일 확인 필요 — 이번 세션도 Unity 에디터 없이 코드/에셋 편집만 수행함 (`.mcp.json`의 로컬 Unity MCP 서버 `localhost:56031`은 클라우드 세션에서 원천적으로 접근 불가 — PC의 로컬 Claude Code/Cursor 등에서만 연결 가능)

## 일별 로그

### 2026-09-09 (화) — GATE 14주 주간계획 수립 + 3주차 Part 1: 웨이브 보상 → 레벨업 성장 전환

Unity 에디터 MCP 실연결(6000.4.9f1). 착수 전 에디터가 6000.0.83f1로 다운돼 있어 2D 패키지 컴파일 전면 실패 → `git checkout ProjectSettings/ProjectVersion.txt Packages/packages-lock.json` 후 6000.4.9f1로 재오픈해 정상화.

**계획**: `docs/BLADEMASTER_주간계획_GATE_14주.md` 신규 — GATE 마일스톤(2/5/8/11/14주)에 기존 `출시계획서_v2` 11주 로드맵 매핑. 주차별 트래커 양식 초안 + 2주차 GATE 산출물(MoSCoW/백로그/DoD). §방향 전환: 성장 축을 웨이브 클리어 3택 → 적 처치 XP → 레벨업 3택으로 전환(사용자 결정).

**3주차 Part 1 구현** (스탯 스택 증폭·XP 곡선 튜닝은 4주차 Part 2로 분리):

- **신규 `RunLevelState.cs`** — 정적 런 상태(RunInventoryState 패턴). Level(1부터)·XpIntoLevel·XpToNext·Progress01. 곡선 `BaseXp(20) * level^Exponent(1.35)`(4주 튜닝 예정). `AddXp`가 초과분 이월하며 `while` 루프로 다중 레벨업, `pendingLevelUps` 큐 누적, `Changed`/`LeveledUp` 이벤트. `Clear()` + `[RuntimeInitializeOnLoadMethod]` 리셋.
- **신규 `RunLevelController.cs`** — `RunLevelState.LeveledUp` 구독. 레벨업마다 `WaveBonusManager.BeginLevelUpSelection(...)` 호출, 이전 선택 완료 콜백(`TryShowNext`)에서 큐에 남은 레벨업을 순차 표시(보스 처치 다중 레벨업 대응). `SkillTestSession.FreezeWaveProgression` 시 무시. DontDestroyOnLoad 싱글턴 `Ensure()`.
- **`WaveBonusManager.cs`** — 신규 `BeginLevelUpSelection(player, bladeStorm, playerLevel, onCompleted)` 진입점(공통 로직 `BeginInternal`로 추출, `BeginSelection`은 스킬 테스트 호환 유지). `isLevelUpContext`로 헤더 문구 분기("레벨 N 달성 — 보상 1개 선택"). Pick/인벤 추가·스왑/`ApplyOffer`/`RevokeOffer`는 그대로 재사용. `BuildOffers`는 인자를 레벨로 해석 — 레벨 2 = 첫 스킬(Q) 고정, 3+ = 랜덤 스킬/스탯.
- **`StageManager.cs`** — `AddKill()` → `AddKill(int xpReward)` 오버로드, `xpReward>0 && !FreezeWaveProgression`이면 `RunLevelState.AddXp`. 기존 무인자 `AddKill()`은 `=> AddKill(0)`. `StageClear()`의 `enableWaveBonusSelection` 분기·`BeginWaveBonusSelection`·`OnWaveBonusSelectionComplete`·`enableWaveBonusSelection` 필드 삭제 → 웨이브 클리어는 곧바로 다음 웨이브 자동 전환(성장 보상 없음). 웨이브 클리어 풀피 회복은 유지(4주 재검토 주석).
- **적 6종 XP 데이터화** — `EnemyAI(8)`/`EnemyDashAI(11)`/`EnemyRangedAI(11)`/`EnemyFlyingEyeAI(9)`/`BossAI(200)`/`BringerOfDeathBossAI(200)`에 `[Header("경험치")] public int xpReward` 추가, 사망 지점 `AddKill()` → `AddKill(xpReward)`. 정예 프리팹은 인스펙터에서 값만 상향(코드 분기 없음).
- **`GameHudRoot.cs`** — TopBar(높이 132→150, `LeftHudTopInset` 136→152)에 `Lv.N` 텍스트(우상단) + XP 바(`XpTrack`/`XpFill`, 하단 시안). `LateUpdate` 말미에서 `RunLevelState` 직접 참조로 갱신(플레이어 연결과 무관).
- **`GameSceneRunBootstrap.cs`** — 런 시작 시 `RunLevelState.Clear()` + `RunLevelController.Ensure()` 추가.

**검증 (에디터 Play, `script-execute`로 상태 프로빙)**:
- 컴파일 에러 0, 런타임 예외 0. `RunLevelController`/`WaveBonusManager` 씬 부트스트랩으로 정상 생성. `RunLevelState` 초기값 Level=1, XpToNext=20.
- `AddXp(80)` → Level 1→3, `pending=1`, 패널 표시(`IsSelecting=True`), `timeScale=0`.
- Pick #1 → 인벤 0→1, pending 소비, **2번째 레벨업 패널 자동 표시**(순차 큐 동작).
- Pick #2 → `IsSelecting=False`, `timeScale=1`, 인벤=2. 스탯 실제 적용 확인(`moveSpeed` +5%, `공속+` 5%).
- HUD: `XpTrack`/`XpFill`/`LevelText` 생성 확인. `LateUpdate` 자동 호출은 에디터 비포커스라 프레임이 안 돌아 정체 → `EditorApplication.Step()` 12회 후 `xpFill.fillAmount=0.102`, `LevelText='Lv.3'`로 정상 갱신(코드 정상, 비포커스 아티팩트).

**미해결 / 다음**:
- 기존 EditMode 테스트 `PlayerAttackVfxTests.Attack_InstantiatesEffectPrefabAtSwingStart` 실패 — Initial commit부터 코드-테스트 불일치(`Attack()`가 코루틴화되어 동기 VFX 생성 안 함). `PlayerController` 미변경, 이번 변경과 무관. 별도 수정 필요.
- 4주차 Part 2: 스탯 슬롯 무제한 스택 증폭 + 버리고-채우기 스택 리셋, XP 곡선·적별 XP 튜닝("웨이브 N 진입 기대 레벨" 표), 소프트캡 여부는 플레이 후 결정.
- `GameScene.unity`에 남은 `enableWaveBonusSelection: 1` YAML 키 — 필드 삭제됨, 다음 씬 저장 시 자연 소거(무해).

### 2026-08-31 (월) — 코드 리뷰 R3·R4 + 출시계획서 2~3주차(W1 경고 정리 / S1·S2·S6 / 온보딩)

Unity 에디터 MCP 실연결. 별도 세션에서 진행.

- **R3** (`BossAI` 무가드 `animator` 호출 5곳): 트리거는 기존 `SetTriggerIfExists`, Bool은 신규 `SetBoolIfPresent`(파라미터 타입 검증) 헬퍼로 전부 교체. Animator 없으면 no-op. 컴파일 클린 + 씬 Boss 파라미터(`Walk:Bool`, `Attack1/2·TakeHit·Death:Trigger`) 라이브 대조로 동작 동일 확인.
- **R4** (`BringerOfDeathBossAI.ChooseSkill` 폴백이 쿨다운 무시): 반환형 `SkillKind?`로 변경, 가용 스킬 없으면 `null` → 그 틱은 추격/대기. 밀착+전쿨 시 `meleeCooldown` 무시 근접 난타 제거. 전 분기 정적 트레이스로 폴백 외 동작 불변 확인.
- **W1** (CS0618 사용중단 API): Unity 6000.4.9f1 대체 API로 일괄 교체 — `FindObjectsByType`(SortMode 제거), `FindFirstObjectByType`→`FindAnyObjectByType`, `FindObjectOfType`→`FindAnyObjectByType`, `enableWordWrapping`→`textWrappingMode`, `OverlapCircle/BoxNonAlloc`→신규 `OverlapQuery2D` 헬퍼(ContactFilter2D), `GetInstanceID` dedup→`HashSet<Object>`. 18개 파일 + 신규 `OverlapQuery2D.cs`. 경고 0. Play에서 `PerformAttack` 리플렉션 호출 → 근접 데미지 적용 확인.
- **S1** `Payer` 오타: 현행 `GameScene`엔 없음(`_Recovery` 백업 씬에만). **S2** `GameOverManager.cs` mojibake 주석 UTF-8 재작성. **S6** `WaveBonusManager.autoPickSeconds` 10→6(Play 확인).
- **온보딩**: `GameHudRoot` 최초 실행 시 조작키 패널(F3) 자동 표시(`PlayerPrefs` 키 없을 때 1로 세팅). 이후엔 플레이어 설정 따름.
- **S5** `runInBackground`: **OFF 유지로 결정**(`ProjectSettings.asset` 이미 `0` → 변경 없음).
- 상세: `docs/BLADEMASTER_출시계획서_v2_2026-08-30.md` §7, `BUG_LIST.md`.

### 2026-08-30 (일) — 출시 준비 착수: Unity 에디터 연결 + 전체 플레이 테스트 + 블로커 2건 수정

Unity 에디터 MCP 실연결 상태에서 진행. `GameScene`을 Play 모드로 돌려 웨이브 1~2, 전투,
3택 보너스, 보스 웨이브, 게임오버 경로를 실검증(에디터 포커스 아웃 시 `EditorApplication.Step()`
루프로 프레임 진행). **컴파일 에러 0, 런타임 예외 0.**

- **B1 (블로커) 수정**: 마지막 보스 웨이브에서 보스가 안 뜸 → `CanClearCurrentWave`가 `activeWaveSpawner==null`이면
  true라 소프트락/가짜 승리. 원인은 `StageManager.CacheSceneBoss()`의 `GameObject.Find("Boss")` — 씬의 `Boss`가
  비활성 저장이라 못 찾음. `Resources.FindObjectsOfTypeAll<BossAI>()` 폴백(같은 씬·hideFlags None) 추가.
  검증: 보스 웨이브에서 `BossAI(Boss) activeInHierarchy=True` 확인, "Boss not found" 경고 사라짐.
- **B2 (블로커) 수정**: 플레이어 사망 시 아무 반응 없음. 씬에 `GameOverManager`가 없고 `PlayerController.gameOverManager`도
  null이라 `Die()`의 게임오버 호출이 스킵됨. `Assets/Scripts/GameOverScreen.cs` 신규(런타임 오버레이 Canvas,
  "GAME OVER" + 아무 키/클릭 → TitleScene, `Time.timeScale=0`), `PlayerController.Die()`에서 참조가 비면 폴백 호출.
  검증: 사망 → `GameOverScreen (Runtime)` 생성 + 텍스트 표시 + timeScale 0 확인.
- **M2 수정**: `PlayerSettings` productName `1vsALL`→`BLADEMASTER`, companyName `DefaultCompany`→`Seo Donggeon`,
  bundleVersion `1.0`→`0.9.0`.
- **M3 부분**: HUD의 `F9 보스(테스트)` 안내에 실제 핸들러가 없었음 → `StageManager.Update()`에 F9 → `JumpToBossWave()`
  추가(마지막 웨이브로 점프, 선택 중이면 `ForceAbortSelection`). 실기기 키 입력 확인만 남음.
- **미해결로 남긴 것**: M1(오프스크린 스켈레톤이 스폰 템플릿으로 재사용 중 — 삭제하면 스폰 깨짐, 비활성 저장/카운트 제외로 처리 예정),
  M4(3택 패널 IMGUI → 정식 UI), S1~S6, W1(CS0618 경고 다수). BUG_LIST.md 3·4번은 이번에 미처리.
- **문서**: `docs/BLADEMASTER_출시계획서_v2_2026-08-30.md` 신규 — 기존 .docx(3D/2026-01)를 2D 로그라이트·목표 2026-11
  11주 로드맵으로 재산정. Steam 30일 규칙·페이지 2주 규칙 명시.
- **변경 파일**: `Assets/Scripts/StageManager.cs`, `Assets/Scripts/GameOverScreen.cs`(신규),
  `Assets/Scripts/PlayerController.cs`, `ProjectSettings/ProjectSettings.asset`, `docs/BLADEMASTER_출시계획서_v2_2026-08-30.md`.

### 2026-08-14 (금) — 3차 세션, 히트스탑/카메라 셰이크 + 버그 목록 정리 (Cowork 원격, Unity 에디터 미연결)

계획서 1주차 "히트스탑 및 카메라 셰이크 미세 조정" + "전체 버그 목록 정리" 항목 처리.

- **히트스탑/카메라 셰이크 전 공격 수단 공용화**: 기존엔 평타(`PlayerController.PerformAttack`)만 히트스탑·셰이크가 걸리고 Q(`PlayerCrossSlashSkill`)/E(`PlayerSlashDashSkill`)/W(`PlayerBladeBoltSkill`→`BladeBoltProjectile`)/G·H(`PlayerDualSkillsGH`) 스킬은 데미지만 주고 타격 피드백이 전혀 없었음(코드로 직접 확인). `PlayerController`에 `NotifyCombatHit(bool isBoss)` 공개 메서드를 추가해 히트스탑+셰이크 로직을 한 곳으로 모으고, `EnemyDamageBridge.ApplyDamage`에 대상이 보스인지 알려주는 `out bool wasBoss` 오버로드를 추가한 뒤 Q/E/W/G/H 각 타격 지점에서 호출하도록 연결.
  - `CameraFollow`처럼 `PlayerController.Instance` 정적 참조를 추가(투사체 등 플레이어 오브젝트 밖에서도 호출 가능하도록). 이미 `player` 필드를 들고 있는 스킬(Q/E)은 그 필드를 그대로 사용, 필드가 없는 투사체(`BladeBoltProjectile`)·비-플레이어 스크립트(`PlayerDualSkillsGH`)는 `Instance` 사용.
  - **DOT(출혈)는 제외**: `EnemyBleedDot`의 틱 데미지는 기존 2-인자 `ApplyDamage` 오버로드를 그대로 써서 히트스탑을 타지 않도록 함 — 틱마다 화면이 얼면 조작감을 크게 해칠 것이라 판단(만약 새 오버로드를 무심코 여기에도 연결했다면 실제 버그가 됐을 부분).
  - **피격 시 카메라 셰이크 추가**: `PlayerController.TakeDamage`에 약한 카메라 셰이크(`playerHurtShakeIntensity 0.10 / playerHurtShakeDuration 0.08`)를 추가. 단, `Time.timeScale`은 건드리지 않아(히트스탑 없음) 맞을 때마다 조작이 끊기지 않게 함.
- **버그 목록 정리**: `PlayerController`/`CameraFollow`/`EnemyAI`/`MonsterSpawner`/`WaveBonusManager`/`RunInventoryManager`/`RunInventoryState`/`PlayerSkillUnlocks`/`GameSceneRunBootstrap`/`EnemyDamageBridge`/`EnemyBleedDot`/스킬 스크립트 전반을 정적 리뷰. 프로젝트 루트에 `BUG_LIST.md`로 정리 — 요약:
  - `MonsterSpawner.CleanupDead`에서 `flyingEye`/`bringer` 두 사망 체크가 `continue` 없이 이어져, 한 오브젝트가 두 조건을 모두 만족하면 이미 줄어든 리스트에 같은 인덱스로 두 번째 `RemoveAt`을 시도할 잠재 위험 발견 → `continue` 추가로 예방 수정(현재 적 타입 구성상 실제로는 아직 터지지 않는 코드였음).
  - `RunInventoryManager.MakeTex`가 GUI 스케일 바뀔 때마다 이전 텍스처를 `Destroy` 안 하는 경미한 메모리 누수 발견(미수정, 저위험이라 이번엔 기록만).
  - 1차 세션에서 이미 발견한 `WaveBonusManager.BeginSelection` 재진입 시 콜백 드롭 이슈는 여전히 미수정 상태로 재확인(현재 호출 경로상 미재현).
- **수정 파일**: `PlayerController.cs`, `EnemyDamageBridge.cs`, `PlayerCrossSlashSkill.cs`, `PlayerSlashDashSkill.cs`, `BladeBoltProjectile.cs`, `PlayerDualSkillsGH.cs`, `MonsterSpawner.cs`. 이번에도 Unity 에디터 없이 편집만 했고, 컴파일·실제 강도 체감은 다음 에디터 세션에서 확인 필요.

### 2026-08-14 (금) — 2차 세션, 포스트 프로세싱 조정 (Cowork 원격, Unity 에디터 미연결)

원본 계획서 1~7주차(오늘까지 밀린 것으로 간주한 백로그) 중 "포스트 프로세싱 조정" 항목을 구현. 프로젝트에 URP는 설치돼 있었지만 **포스트 프로세싱이 전혀 구성되어 있지 않았음**(`DefaultVolumeProfile.asset`이 `components: []`, Main Camera에 `UniversalAdditionalCameraData`도 없어 카메라의 Post Processing 자체가 꺼져 있었음) — 이번 세션에서 처음부터 구성.

- **`Assets/DefaultVolumeProfile.asset`**: URP Global Settings가 프로젝트 전역 기본 볼륨으로 참조하는 프로필(씬에 별도 Global Volume 오브젝트 불필요)에 3개 오버라이드 추가.
  - **Bloom**: `threshold 0.9 / intensity 0.3 / scatter 0.65` — 스킬 이펙트·라이팅 하이라이트 위주로만 은은하게 빛나도록, 픽셀 스프라이트 전체가 번지지 않게 threshold를 기본값 유지하고 intensity는 낮게 시작.
  - **Color Adjustments**: `contrast +8 / saturation +6` — 전투 타격감이 살짝 더 또렷하게 보이도록 최소한의 대비/채도만 보정 (과하게 만지면 픽셀아트 색감이 깨져서 보수적으로 설정).
  - **Motion Blur**: `mode CameraOnly / quality Low / intensity 0.15 / clamp 0.04` — **의도적으로 오브젝트(스프라이트) 블러는 제외**하고 카메라 자체 움직임(카메라 셰이크·급격한 팔로우)에만 약하게 걸리도록 설정. 스프라이트에 블러가 걸리면 타격 판정 가독성이 떨어져 전투 피드백 원칙(AI_PERSONA `Gameplay Quality Bar`)에 위배될 수 있어 CameraAndObjects 대신 CameraOnly로 선택.
- **`Assets/Scenes/GameScene.unity`**: Main Camera(`fileID 519420028`)에 `UniversalAdditionalCameraData` 컴포넌트(`fileID 519420035`) 신규 추가, `m_RenderPostProcessing: 1`로 활성화 — 이게 없으면 위 볼륨 프로필을 채워도 화면에 아무 효과도 렌더링되지 않음.
- **검증 방법**: Unity 에디터가 연결되지 않아 실제 컴파일/렌더링 확인은 못 했음. 대신 프로젝트에 실제 설치된 URP 패키지(`Library/PackageCache/com.unity.render-pipelines.universal@...`)의 소스 코드에서 `UniversalAdditionalCameraData`/`Bloom`/`ColorAdjustments`/`MotionBlur`의 정확한 스크립트 GUID와 직렬화 필드명을 직접 확인해 YAML을 작성함(임의 추정 아님). **다음 에디터 세션에서 꼭: (1) 콘솔에 missing script/deserialize 에러 없는지, (2) Game 뷰에서 블룸·모션블러가 의도한 강도로 보이는지 확인 필요.**

### 2026-08-14 (금) — 1차 세션, Claude(Cowork) 원격 세션, Unity 에디터 미연결

원본 출시계획서 갱신 요청을 받아 출시 계획서 로드맵을 재산정(장르 표기 3D→2D 로그라이크로 정정)하는 김에, 위 백로그 3건 중 코드/에셋 편집으로 가능한 부분을 실제로 처리함. **Unity 에디터가 연결되지 않은 세션이라 컴파일·플레이 테스트는 못 했음 — 다음 에디터 세션에서 꼭 확인 필요.**

- **`StageManager` 고급 튜닝 구현**: 하드코딩되어 있던 웨이브별 스폰 딜레이/간격을 `WaveTimingPreset` 구조체(`earlyWaveTiming`/`midWaveTiming`/`lateWaveTiming`, 인스펙터 노출)로 리팩터링. 기본값은 기존 하드코딩 값과 동일해 동작 변화 없음. `forceSingleMonsterInEarlyWaves` 토글 신규 추가 — 켜면 1~2웨이브 동시 등장 몬스터를 1마리로 강제.
- **`PlayerController` 버그 수정**: 정적 코드 리뷰 중 발견 — `OnDisable()`이 `bladeStormPresentationLock`/`hitstopRoutine`은 정리하면서 `isAttacking`은 리셋하지 않아, 공격 코루틴 도중 오브젝트가 비활성화되면 `isAttacking`이 `true`로 고착되어 이후 공격·이동이 영구 차단될 수 있는 버그. `OnDisable()`에서 `attackRoutine` 정지 + `isAttacking = false` 추가로 수정.
- **정적 코드 리뷰(백로그 #1 일부)**: HUD/웨이브/3택 보상/인벤토리/Bringer 보스 통합 경로를 코드 상에서 추적. 보상 선택 콜백 체인, 보스 웨이브 클리어 조건(`CanClearCurrentWave`), HUD 텍스트 갱신 로직은 이상 없음 확인. `WaveBonusManager.BeginSelection`이 재진입 시 콜백을 드롭하는 잠재 이슈 발견(현재 호출 경로상 실제로는 발생 안 함, 향후 코드 추가 시 주의).
- **스테이지 선택 미리보기 이미지 교체**: `stage1_dark_forest.png`(기존: 나무 몸통 PNG 원본을 그대로 통짜로 사용해 세로줄무늬로 보였음)를 프로젝트 루트의 `SceneViewCapture.png`(에디터에서 캡처된 실제 다크포레스트 씬)에서 크롭해 교체. `stage2_forest.png`(기존: 하늘/구름 레이어 한 장만 사용)를 `FREE Parallax Forest Background HQ` 팩의 하늘+숲 레이어 5장을 합성한 새 이미지로 교체. `stage0_ruins.png`는 대응하는 소스 스크린샷/에셋을 못 찾아 이번엔 보류.
- **BLADEMASTER_출시계획서.docx 재작성**: 시작일을 오늘로 재산정(목표 출시일 2026-01→2027-02), 장르 3D 액션RPG→2D 로그라이크로 정정, 실제 공백 기간(2026-06-04~08-14, 약 10주) 리스크 반영.

### 2026-06-04 (목)

- **웨이브 몬스터 과소 스폰 수정**: `CampaignWaveComposition` 원래 테이블 복구(1웨이브 10마리·동시4·간격1.05s), `CampaignSpawnTemplates.FindOrCreateGoblin`(씬에 Goblin 없을 때 런타임 생성). `StageManager.UpdateUI` — `처치 n/m · 필드 k · 목표까지 r · 출현대기 s`, `CanClearCurrentWave`(필드 0·스폰 예산 소진 후 클리어), `activeWaveSpawner`·매 프레임 갱신.
- **복구 마무리·컴파일**: `ParallaxLayer.SetParallaxFactor`, `BringerOfDeathBossUtil` 애니 헬퍼, `BringerOfDeathBossFactory` 물리/콜라이더, `RunInventoryState.Changed`, `StageManager.NotifyMonsterUntracked`, `StageSelectController` `Object` 모호성 수정 — Unity 컴파일 성공.
- **`WaveBonusManager` 복구**: `f63170ef` 트랜스크립트 StrReplace 19건 + `6fb66bb7` Write(507줄) 기반 재구성 — Q/W/E/R·`BuildWaveTwoOffers`·OnGUI·인벤 `Pick`/`RevokeOffer`. `RunInventoryState`/`RunInventoryManager`·`PlayerSkillUnlocks.UnlockOrUpgrade*` 동기화.
- **1웨이브 몬스터 과다·평타 Z 회귀**: `GameSceneRunBootstrap`(전 스포너 OFF), `StageManager` 웨이브별 스폰 상한·필드 정리, `GameScene` Spawner1~6 기본 비활성·`attackKey` A·`jumpKey` Space, `GameHudRoot` F2 패널 기본 숨김.
- **1웨이브 보스·HUD 회귀 수정**: `GameScene` `Boss` 비활성(보스 웨이브만 등장), `StageManager` 8+보스·자동 웨이브 전환·`RunSessionState` 캠페인명 HUD. (구 `WaveBonusManager`/고정 몹 테이블은 미복구.)
- **스테이지 선택 가독성**: `StageSelectController` — 상단 제목 전폭·safe 패딩, 글자 크기 확대(제목 56·행 32·상세 44/30·푸터 28), 스테이지명을 `DetailTitle`로 분리해 우상단 잘림 방지, `RectMask2D`·overflow 정리.
- **콘솔 에러 수정**: `CampaignStageCatalog`→`StageSelectController` 통합, `PlayerSkillUnlocks`·보스/인벤 최소 스크립트, `StageManager.RefreshWaveHudTexts`.
- **스테이지 선택 썸네일**: `UiSpriteCover`(cover 맞춤), 전체 텍스처 로드, `stage1` Mist 조각→나무 PNG, `RectMask2D`.
- **스테이지 선택 UI 수정**: `LoadAll<Sprite>`·에디터 폴백, 프리뷰 Rect Y 오프셋 수정, 행 썸네일 프레임.
- **스테이지 선택 미리보기 이미지**: `StageSelectScene`·`StageSelectController` — 행 왼쪽 썸네일 + 오른쪽 큰 미리보기. `Resources/BM/StageSelectPreviews/` 3종. `TitleSceneLoader` → 스테이지 선택 경유.
