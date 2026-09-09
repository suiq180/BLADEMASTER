# BLADEMASTER 버그 목록 (2026-08-14 정리)

계획서 1주차 "전체 버그 목록 정리" 항목. Unity 에디터 없이 정적 코드 리뷰로 작성했습니다 —
"재현 확인" 항목은 실제 플레이로 검증 전까지는 코드 분석 기반 추정입니다.

## 2026-08-30 세션에 수정 완료 (에디터 실플레이 검증)

| # | 위치 | 증상 | 원인 | 수정 |
|---|---|---|---|---|
| B1 | `StageManager.CacheSceneBoss()` | 마지막 보스 웨이브에 보스가 안 나옴 → 소프트락 또는 가짜 승리(`CanClearCurrentWave`가 `activeWaveSpawner==null`이면 true) | 씬의 `Boss`가 비활성 저장인데 `GameObject.Find("Boss")`는 비활성 오브젝트를 못 찾아 `sceneBossRoot`가 계속 null | `Resources.FindObjectsOfTypeAll<BossAI>()`로 같은 씬·`hideFlags==None` 후보를 폴백 탐색. Play 검증: 보스 웨이브에서 `BossAI(Boss) activeInHierarchy=True` |
| B2 | `PlayerController.Die()` + `GameScene` | 플레이어 사망 시 게임오버·재시작·타이틀 복귀가 전혀 없음(HP 음수로 방치) | 씬에 `GameOverManager` 없음 + `PlayerController.gameOverManager` 참조 null → `Die()`의 게임오버 호출 스킵 | `GameOverScreen.cs`(런타임 오버레이, 아무 키/클릭 → TitleScene, `timeScale=0`) 신규 + `Die()`에서 참조 없을 때 폴백 호출. Play 검증 완료 |
| M3 | `StageManager.Update()` | HUD의 `F9 보스(테스트)` 안내에 대응 핸들러 없음 | 미구현 | `Input.GetKeyDown(KeyCode.F9)` → `JumpToBossWave()` 추가(마지막 웨이브 점프, 선택 중이면 `ForceAbortSelection`) |

## 2026-08-31 세션에 수정 완료 (에디터 실플레이 검증)

| # | 위치 | 증상 | 원인 | 수정 |
|---|---|---|---|---|
| M1 | `GameScene` 오프스크린 스켈레톤 + `StageManager` | Wave 1 처치 카운터 `처치 12/10` 오버슈트 | 씬에 박힌 `Skeleton`/`Skeleton 2`/`Skeleton 3`(y≈37)가 **활성 저장 + gravityScale=1**. 재생 시 스켈레톤이 아레나로 낙하 → 플레이어가 처치 → 각 처치가 웨이브 카운터를 잘못 증가. (스폰 프리팹 템플릿으로도 쓰여 단순 삭제 불가) | `StageManager.Awake()`에 `QuarantineOffscreenTemplates()` 추가 — `y >= SpawnTemplatePreserveMinY(18)`인 모든 `EnemyAI`를 첫 프레임 전에 `SetActive(false)`. `SpawnMonster`가 클론을 다시 활성화하고 `CampaignSpawnTemplates.FindTemplate`은 비활성 포함 검색이라 스폰 경로 무손상. Play 검증: Wave 1이 정확히 `10/10`에서 `cleared=True`, 스트레이 스켈레톤 3기 전 구간 `activeInHierarchy=False` 유지 |
| 3 | `WaveBonusManager.BeginSelection` | 이미 선택 중일 때 재호출되면 `onCompleted` 콜백을 조용히 버려, 이를 기다리는 웨이브 진행(`StageManager.isTransitioning`)이 영구 정지 가능 | `if (selecting) return;`이 콜백 무시 | 재진입 시 `Debug.LogWarning` 후 `onCompleted?.Invoke()` 즉시 호출 — 무한 정지 대신 눈에 보이는 복구 가능 이벤트로 전환. (현재 호출 경로엔 재진입 없음 — 방어적) 컴파일 검증 완료 |
| 4 | `RunInventoryManager.EnsureGuiStyles` | 스케일 변경 시 새 `Texture2D` 배경을 만들고 이전 것을 `Destroy` 안 해 누수 | `panelStyle`/`slotStyle`의 `MakeTex` 결과를 필드에 안 잡음 | `panelBgTex`/`slotBgTex` 필드 추가, 재생성 직전 `Destroy`, `OnDestroy()`에서도 정리. 컴파일 검증 완료 |
| M4 | `WaveBonusManager` 3택 보상 패널이 `OnGUI`(IMGUI) | 저해상도·비스케일 텍스트, 클릭 히트박스 불안정, HUD와 톤 불일치, `MakeTex` 텍스처 누수 | IMGUI로 구현돼 있었음 | 런타임 uGUI 패널로 전면 교체 — 전용 `Canvas`(ScreenSpaceOverlay, sortingOrder 100, CanvasScaler 1920×1080), 딤 오버레이, 상단 시안 액센트, TMP 헤더/서브, 등급색 좌측 띠가 있는 `Button` 3개. `OnGUI`/`EnsureGuiStyles`/`MakeTex`/`DrawOptionButton`/`RefreshUi`/`SetPanel` 및 미사용 `panelRoot`·`optionNText`·`uiScale` 필드 제거. 1/2/3 키·마우스 클릭·자동선택·`timeScale` 일시정지·완료 콜백 모두 Play 검증. `EnsureEventSystem` 폴백 포함 |
| M4b | `RunInventoryManager` 인벤 보기(I) + 슬롯 교체 패널이 `OnGUI`(IMGUI) | M4와 동일 이유 + `EnsureGuiStyles`/`MakeTex` 텍스처(부분적으로 #4에서 처리) | IMGUI로 구현돼 있었음 | 런타임 uGUI로 전면 교체 — 전용 `Canvas`(sortingOrder 101), `BuildPanel` 공용 빌더로 보기 패널(정적 라벨, 딤 0.55 non-block, 게임 계속) + 교체 패널(슬롯 `Button` 5개, 딤 0.72 block, `timeScale=0`) 구성. `OnGUI`/`Draw*`/`EnsureGuiStyles`/`MakeTex`/`GetGuiScale`/`uiScale` 필드 제거, `#4` 텍스처 누수도 자연 해소. 공개 API(`Ensure`/`Instance`/`BeginSwapAfterWavePick`) 유지. 1~5 키·클릭 교체(이전 보상 revoke + 신규 apply)·콜백·`I`/`Esc` 토글 모두 Play 검증. HUD 인벤 바 라이브 갱신 확인 |

## 이전 세션에 수정 완료

| # | 위치 | 증상 | 원인 | 수정 |
|---|---|---|---|---|
| 1 | `PlayerController.OnDisable` (2026-08-14 1차 세션) | 공격 코루틴 도중 오브젝트가 비활성화되면 이후 공격·이동이 영구 차단됨 | `bladeStormPresentationLock`/`hitstopRoutine`은 정리하면서 `isAttacking`은 리셋 안 함 | `OnDisable()`에서 `attackRoutine` 정지 + `isAttacking = false` 추가 |
| 2 | `MonsterSpawner.CleanupDead` | (잠재적) 특정 조건에서 `List.RemoveAt` 범위 밖 인덱스 예외 위험 | 같은 루프 반복에서 `flyingEye`/`bringer` 두 체크가 `continue` 없이 이어져, 만약 한 오브젝트가 두 조건을 모두 만족하면 이미 줄어든 리스트에 같은 인덱스로 두 번째 `RemoveAt` 시도 | `flyingEye` 분기에 `continue` 추가. **현재 적 타입 구성상 한 오브젝트가 두 컴포넌트를 동시에 갖는 경우가 없어 지금까지는 실제로 터지지 않았음** — 향후 적 타입 추가 시 대비한 예방적 수정 |

## 알려진 위험 (미수정, 재확인 필요)

| # | 위치 | 증상 | 비고 |
|---|---|---|---|
| ~~3~~ | `WaveBonusManager.BeginSelection` | **2026-08-31 세션에 수정 완료** (위 표 참고) | |
| ~~4~~ | `RunInventoryManager.EnsureGuiStyles` | **2026-08-31 세션에 수정 완료** (위 표 참고) | |
| ~~5 (M1)~~ | — | **2026-08-31 세션에 수정 완료** (위 표 참고) | |

## 2026-08-31 세션 — 코드 리뷰 패스 (StageManager / BossAI / BringerOfDeathBossAI)

애니메이터·오디오 파라미터 이름: **오타 없음** (에디터에서 실제 컨트롤러와 대조). 씬 Boss 컨트롤러 = `Walk`(Bool)·`Attack1`/`Attack2`/`TakeHit`/`Death`(Trigger), 코드와 일치. `BossAI`의 `SetTriggerIfExists("isHurt")`는 없는 파라미터지만 가드라 무해(죽은 코드). Bringer는 파라미터 0개·순수 `Animator.Play(state)`, 상태명 전부 일치. `AudioManager.Play*` 호출 전부 존재.
`StageManager` 전체 로직: 이상 없음. (공유 스포너에 `UntrackMonster` 다중 호출 = 멱등·무해 / `AdvanceToNextWaveOrFinish`의 `LoadScene` 경로는 캠페인 흐름에서 사실상 도달 불가 = 죽은 코드 수준)

### 수정 완료

| # | 위치 | 증상 | 수정 | 검증 |
|---|---|---|---|---|
| R1 | `BossAI.TakeDamage` + `BringerOfDeathBossAI.TakeDamage` | **경직 저항 없음** → `hurtStunDuration`(0.2/0.25s)보다 빠른 평타로 보스 영구 스턴락 (Bringer는 스킬 코루틴까지 매 히트 중단) | `hurtStunLockout` 필드 추가(기본 1.0/1.1s) + `lastStunTime`. 최근 경직 후 lockout 동안은 HP만 깎이고 경직·스킬중단·이동잠금 스킵. 사망 체크를 앞으로 옮겨 사망 프레임에 hurt 애니 안 나오게 정리 | ✅ **실플레이 검증** — 한 프레임에 10회 타격 → BossAI 경직 1회(stunLeft 0.20s 고정), Bringer 경직 1회(stunLeft 0.25s 고정). 순차 타격(게임시간 1s+ 간격) 3회는 각각 독립 경직, 누적 없음 |
| R2 | `BossAI.AttackEndAfterAnim` | `SetTrigger` 1프레임 뒤 `GetCurrentAnimatorStateInfo(0).length`를 읽어 전이 전 Idle/Walk 클립 길이를 잘못 잡음, `>0.05`·루프 가드 없음 | 2프레임 대기 + `animator.Update(0f)` + `info.length>0.05 && !info.loop` 가드 + `Mathf.Clamp(0.15,2.5)` + 폴백 0.6s (형제 코드 `EnemyAI.FreezeAfterDeath` 패턴 이식) | 컴파일 검증 (형제 코드 검증된 패턴) |
| R3 | `BossAI` 무가드 `animator.SetBool/SetTrigger` 5곳 (L58/76 Walk, L81/83 Attack1/Attack2, L121 Walk) — 프리팹에 Animator 없으면 NRE | 트리거 2곳은 기존 `SetTriggerIfExists`(파라미터 타입까지 검증)로 교체, Bool 3곳은 동일 패턴 헬퍼 `SetBoolIfPresent` 신규 추가로 교체. R2에서 이미 가드한 L186도 헬퍼로 정규화 | 컴파일 클린(BossAI 경고/에러 0). 라이브 검증: 씬 `Boss` 컨트롤러 파라미터 `Walk:Bool, Attack1/Attack2/TakeHit/Death:Trigger` 확인 → 5개 호출 전부 기존과 동일하게 해석, Animator 없을 때만 no-op로 안전 |
| R4 | `BringerOfDeathBossAI.ChooseSkill` 폴백 `return SkillKind.MeleeAttack`가 쿨다운·사거리 무시 — 플레이어 밀착 + 3스킬 전부 쿨다운이면 `meleeCooldown`(2.2s) 무시하고 `skillChoiceCooldown`(0.35s)마다 근접 난타 | 반환형을 `SkillKind?`로 변경, 가용 스킬 없으면 `null` 반환 → 해당 틱은 스킬 선택 없이 추격/대기. `FixedUpdate` 호출부도 `skill.HasValue` 게이트로 갱신 | 컴파일 클린. 정적 트레이스: 폴백을 제외한 모든 분기가 이전과 동일한 `SkillKind` 반환, 원거리 폴백은 기존에도 `FixedUpdate` 사거리 게이트가 no-op 처리 → 유일한 동작 변화 = 밀착+전쿨 시 난타가 쿨다운 존중 대기로. 라이브 보스 페이싱 미검증(낮은 우선순위) |

### 미수정 (낮은 우선순위)

| # | 위치 | 증상 |
|---|---|---|
| ~~R3~~ | `BossAI` 전반 | **2026-08-31 세션에 수정 완료** (위 표 참고) |
| ~~R4~~ | `BringerOfDeathBossAI.ChooseSkill` | **2026-08-31 세션에 수정 완료** (위 표 참고) |

## 아직 검증 못 한 것 (Unity 에디터 필요)

- 상단 HUD `처치/필드/목표까지/출현대기` 표시, 1웨이브 스폰, A 평타, 3택 보상, I 인벤토리, Bringer 보스 — 정적 리뷰로 로직 이상 없음 확인했으나 실제 플레이 미검증 (WORK_LOG 2026-08-14 1차 세션과 동일)
- 이번 세션에서 추가한 히트스탑/카메라 셰이크 공용화(Q/E/W/G/H 스킬), 피격 시 카메라 셰이크, 포스트 프로세싱 — 컴파일 에러 여부·실제 강도 체감 모두 미확인

## 리뷰 범위

이번에 코드를 읽은 파일: `PlayerController`, `CameraFollow`, `EnemyAI`, `MonsterSpawner`, `WaveBonusManager`,
`RunInventoryManager`, `RunInventoryState`, `PlayerSkillUnlocks`, `GameSceneRunBootstrap`, `EnemyDamageBridge`,
`EnemyBleedDot`, `PlayerCrossSlashSkill`, `PlayerSlashDashSkill`, `PlayerBladeBoltSkill`/`BladeBoltProjectile`,
`PlayerDualSkillsGH`, `BossAI`, `BringerOfDeathBossAI`, `StageManager`(스캔만, 상세 리뷰는 1차 세션에서 완료).

`StageManager` 전체 로직 상세 리뷰, `BossAI`/`BringerOfDeathBossAI`의 페이즈 전환·공격 패턴, 오디오/애니메이터
파라미터 이름 오타 여부는 이번 세션에서 다루지 못했습니다 — 다음 코드 리뷰 세션에서 이어서 볼 항목으로 남겨둡니다.
