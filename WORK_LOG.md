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

### 2026-09-30 (수) — 전투 코어 루프 차별화: Q/W/E/R 낙인(태그) 콤보 반응 시스템

Unity 에디터 MCP 실연결(GameScene Play). 사용자 요청: 4주차 밸런싱 전에, 전투 메커니즘 축에서 다른 뱀서라이크류와 차별화되는 코어 루프를 먼저 추가하고 싶다는 방향 제시 → "스킬 조합/연계 콤보" 선택.

**설계**: Q(교차베기)/W(원거리 검기)/E(슬래시 대시)/R(검기난무)가 각각 적에게 다른 낙인(열상/관통/충격/파쇄)을 남기고, **다른 계열** 스킬로 낙인 있는 적을 다시 맞히면 조합별 반응(추가 피해)이 터지는 시스템. 같은 스킬 연타는 낙인 지속시간만 갱신(반응 없음) — 스킬을 번갈아 써야 이득이 되도록 설계. 평타(A)는 무쿨 연타 수단이라 낙인 시스템에서 의도적으로 제외.

- **신규 `ComboTagTable.cs`** — `ComboTag`(Rend/Pierce/Shock/Shatter) enum, `ComboArchetype`(Execute/Burst/Chain) enum, 6개 조합 반응표(배율·반경·체인타겟수). 조합은 정렬 키로 순서 무관 처리.
- **신규 `EnemyComboTagState.cs`** — `EnemyBleedDot.cs`와 동일한 "적 루트에 동적 AddComponent" 패턴. 정적 `OnSkillHit(root, tag, dmg, wasBoss)`가 낙인 저장/반응 판정을 위임. 반응 발동 시 아키타입별로 `EnemyDamageBridge.ApplyDamage`(단일/스플래시/체인) + `PlayerController.NotifyCombatHit` 재사용.
- **`EnemyDamageBridge.cs`** — `ApplyDamage(root, amount, ComboTag tag, out wasBoss)` 오버로드 추가. 기존 2·3인자 오버로드(DOT 등)는 그대로라 영향 없음.
- **호출부 배선**: Q(`PlayerCrossSlashSkill.CollectBoxDamages`)·E(`PlayerSlashDashSkill.DealSlashDamageToRoot`)·W(`BladeBoltProjectile.ApplyHits`)는 기존 브릿지 호출에 태그 인자만 추가(한 줄 수정). R(`PlayerDualSkillsGH.ApplyDamageAt`)은 적 타입별 6분기 직접 호출을 브릿지 단일 호출로 리팩터(중복 제거 겸 태그 배선).

**검증 (에디터 Play, `script-execute`로 상태 프로빙)**:
- 컴파일 에러 0, 콘솔 예외 0.
- 같은 낙인 재적중(Q→Q) → 반응 없음, 지속시간만 갱신 확인.
- 3개 아키타입 전부 실제 트리거 확인: 열상+관통→"파열"(Burst, +8), 충격+파쇄→"완전붕괴"(Execute, +27), 관통+파쇄→"검기연쇄"(Chain, 반경 내 2체에 각 +10, 반경 밖 1체는 0 — 배율·반경 계산 모두 기대값과 일치).
- 기존 `EnemyBleedDot`(2인자 오버로드) 등 낙인 없는 호출부는 무영향 확인.
- `tests-run`(EditMode): 기존에도 실패하던 `PlayerAttackVfxTests.Attack_InstantiatesEffectPrefabAtSwingStart` 1건만 실패(이번 변경과 무관, Initial commit부터 존재하던 코드-테스트 불일치) — 신규 회귀 없음.

**이어서 같은 세션에서: 콤보 시각 피드백 + 첫 플레이어 온보딩 다듬기**

콤보 반응 시각 피드백 추가:
- **`ComboTagTable.cs`** — `TagColor(ComboTag)` 추가(열상=붉은주황, 관통=시안, 충격=보라, 파쇄=금색).
- **`EnemyComboTagState.cs`** — 낙인 지속 중 적 스프라이트에 태그색 펄스 블렌드 틴트(`Update()`에서 매 프레임 재적용, 사인파로 은은하게 숨쉬듯). 반응 발동 시 짧은 흰색 플래시 후 정리. 콜라이더 꺼짐(사망) 감지 시 틴트 갱신 중단해 기존 사망 연출(`sr.color = Color.white` 리셋)과 안 부딪히게 처리.
- **신규 `ComboReactionPopup.cs`** — 반응 발동 시 적 머리 위로 반응명("파열", "완전붕괴" 등)이 떠올랐다 사라지는 월드 스페이스 TMP 텍스트. 프리팹 없이 런타임 생성.
- 검증(에디터 Play): 낙인 적중 시 스프라이트 색이 정확히 태그색으로 블렌드되는 것 확인(`RGBA(1,0.3,0.3)` 등 기대값과 일치). ※ 중간에 스크립트 재컴파일로 Play 모드가 조용히 꺼진 걸 못 알아채 첫 시도에 흰색만 나온 해프닝 있었음 — `Application.isPlaying` 재확인 후 재검증으로 해결(코드 버그 아님).

처음 보는 플레이어를 위한 온보딩 감사(Explore 서브에이전트) + 수정. 감사에서 나온 항목과 조치:
1. **(치명적) 최종 스테이지 클리어 시 타이틀로 못 돌아가는 데드엔드** — `StageManager.StageClear()`가 `isFinalStage`일 때 `finalClearText`만 켜고 씬 전환 코드(`AdvanceToNextWaveOrFinish`)를 안 타고 `return`해버려서, 게임을 이긴 플레이어가 "Clear!!" 화면에서 멈춰버림(프리즈로 오인 가능). `CoFinalClearReturnToTitle()` 코루틴 추가 — 0.6초 유예 후 아무 키/클릭 시 타이틀로. 텍스트에도 안내 문구 추가.
2. **(높음) 일반 플레이어 HUD에 디버그 전용 F9 핫키가 노출됨** — `GameHudRoot`의 상시 힌트 문구에 "F9 보스(테스트)"가 정상 플레이에서도 보여서, 호기심에 눌러보면 런이 그대로 보스로 스킵됨. HUD 문구에서 제거 + `StageManager`의 F9 핸들러 자체를 `SkillTestSession.FreezeWaveProgression`(스킬 테스트 샌드박스) 전용으로 게이트.
3. **(높음) F3 조작키 패널에 Q/W/E/R 스킬 안내가 아예 없음** — `BuildControlsText()`에 "스킬 Q/W/E/R (레벨업으로 하나씩 해금 · F2에서 확인)" 줄과 인벤토리(I) 안내 추가.
4. **(중간) 스킬 해금이 3택 패널 밖에서는 무음** — 신규 `SkillUnlockToast.cs`(런타임 생성 화면 상단 배너)로 새로 습득한 스킬만(강화 제외) "◯◯ 사용 가능!" 토스트 표시. 또한 런의 첫 선택(레벨 2, 첫 Q 습득 화면)만 자동 선택 유예를 6초→12초로 늘림(이후 선택은 기존 S6 6초 유지) — 처음 보는 UI를 읽을 시간 확보.
5. **(낮음) 타이틀 화면에 아무 안내 없음** — `TitleSceneLoader`에 은은하게 깜빡이는 "클릭하여 시작" 텍스트 런타임 생성 추가.
- 감사에서 함께 발견됐지만 이번엔 손 안 댄 것: `ControlsHintToggle.cs`(죽은 코드로 보임)·`ControlHintsHudToggle.cs`(빈 파일) — 저위험 정리 후보로만 기록.

검증: `assets-refresh` 컴파일 에러 0, `tests-run`(EditMode) 기존과 동일하게 무관한 1건만 실패(신규 회귀 없음).

**사용자 1차 테스트플레이 중 발견·즉시 수정: FlyingEye 웨이브 소프트락**

사용자가 직접 플레이 테스트 중 3웨이브에서 "처치 6~7/11에서 몬스터가 더 안 나온다"고 보고. 라이브 세션에 `script-execute`로 직접 접속해 `StageManager`/`MonsterSpawner` 상태를 리플렉션으로 덤프해 원인 특정:
- 스켈레톤 6/6 스폰·전멸 정상. `FlyingEye`(눈알) 엔트리는 maxCount 5 중 2만 스폰된 채 `aliveCount=2`로 정체 — `maxAliveCount(2)` 한도 때문에 스포너는 정상적으로 대기 중이었음(스포너 로직 자체는 버그 아님).
- 남은 눈알 2마리의 실제 좌표를 찍어보니 플레이어와 **38유닛 이상** 떨어진 채 정지. `EnemyFlyingEyeAI.FixedUpdate()`의 이동 조건이 `absDx > preferredRange+0.6 && absDx <= detectRange(10)`라서, 스폰 지점이 감지 범위(10유닛) 밖이면 **영원히 플레이어에게 접근하지 않고 제자리 부유** — 지상 스켈레톤(`EnemyAI`)은 거리 제한 없이 항상 추적하는 것과 대조적. 이 스포너의 `minX/maxX`가 감지 범위보다 넓게 설정돼 있어 원거리 스폰 시 100% 재현.
- **수정**: `EnemyFlyingEyeAI.cs` 이동 조건에서 `absDx <= detectRange` 상한 제거 — 지상 적처럼 거리 무관 항상 접근하도록 변경. `detectRange` 필드는 더 이상 이동 게이팅에 안 쓰임(공격 사거리 등 다른 용도로는 유지).
- 오늘 세션에서 건드린 파일과 무관 — 순수 사전 존재 버그가 이번 플레이 테스트에서 처음 실제로 재현·확인됨.
- 컴파일 에러 0, `tests-run` 기존과 동일 1건만 실패(회귀 없음). 스크립트 재컴파일로 Play 모드가 꺼져 있던 진행 중이던 런은 소실 — 사용자가 재시작해서 재검증 예정.

**연쇄 발견: FlyingEye가 다가오니 이번엔 "투명한 적"이 드러남**

위 이동 버그를 고치고 나서 사용자가 재시도하자 새 증상 보고: "몬스터가 안 나오는 게 아니라 안 보이는 것 같다 — 가만히 있으면 공격당하고 허공에 공격하면 처치가 늘어난다." 라이브 상태를 다시 덤프해서 확인:
- `FlyingEye(Clone)` 인스턴스의 `SpriteRenderer.sprite = NULL` — 콜라이더·AI·공격은 전부 정상 동작하지만 그릴 스프라이트가 없어 완전히 투명.
- 원인: `CampaignSpawnTemplates.FindOrCreateFlyingEye()`가 씬에서 기존 템플릿을 찾는 `FindTemplate()`이 **`EnemyAI` 컴포넌트만 검색**하는데 FlyingEye는 `EnemyFlyingEyeAI`를 쓰므로 항상 못 찾고, 매번 "새로 생성" 폴백을 탐 — 그런데 그 폴백이 `SpriteRenderer`만 붙이고 **`Animator`를 아예 안 붙여서** 스프라이트를 채울 방법이 없었음(`Goblin` 폴백은 `Animator` + `Resources.Load("BM/BM_Goblin")`을 제대로 하는 것과 대조적). 라이브로 `FindObjectsByType<EnemyFlyingEyeAI>(Include inactive)` 조회 결과 씬에 진짜 템플릿이 전혀 없음을 확인(0개) — 즉 이 폴백 경로가 사실상 유일한 경로였고, 처음부터 있었지만 방금 고친 원거리 버그 때문에 FlyingEye가 항상 화면 밖에 처박혀 있어서 아무도 실제로 눈으로 확인한 적이 없었던 것으로 보임(버그가 버그를 가리고 있었음).
- **수정**: `CampaignSpawnTemplates.cs`의 `FindOrCreateFlyingEye()` 폴백에 `Animator` 컴포넌트 추가 + `Resources.Load<RuntimeAnimatorController>("BM/BM_FlyingEye")` 연결(리소스 존재 확인됨, `EnemyFlyingEyeAI.TrySwapMegaclipAnimator`가 참조하는 것과 동일 에셋).
- **손 안 댄 인접 이슈**: `FindTemplate()`가 `EnemyAI` 타입만 검색하는 건 여전함 — 나중에 씬에 손으로 배치한 진짜 FlyingEye 템플릿을 추가해도 이 함수가 못 찾고 계속 폴백을 탈 것. 지금 당장은 폴백이 정상 동작하므로 급하지 않지만, 다음에 FlyingEye 관련 이상이 또 보이면 이 부분부터 의심할 것.
- 컴파일 에러 0, `tests-run` 기존과 동일 1건만 실패.

**3차 라운드: 플레이 중 발견한 4가지 UX/버그 피드백 처리**

레벨 6까지 플레이하며 추가로 4건 보고 → 순서대로 조사·수정:

1. **레벨업/인벤 교체 선택 중 일시정지가 몰래 풀림** — 원인은 히트스탑. 레벨업을 트리거한 바로 그 타격이 히트스탑도 같이 거는데, 히트스탑이 끝나는 시점(`WaitForSecondsRealtime`라 실시간 기준, ~0.07~0.1초 후)에 `PlayerController.HitstopRoutine`이 무조건 `Time.timeScale=1f`로 복원해서 `WaveBonusManager`/`RunInventoryManager`가 걸어둔 일시정지를 풀어버렸음. `RunInventoryManager`에 `IsSwapModeActive` 프로퍼티를 추가하고, `HitstopRoutine`에서 `WaveBonusManager.IsSelecting`이나 그 프로퍼티가 true면 timeScale 복원을 건너뛰도록 수정.
2. **스킬 등장 확률 곡선**: 레벨2 스탯만 / 레벨3 첫 스킬(Q) 확정 / 레벨4+ 확률(`WaveBonusManager.skillSlotChanceWave4Plus`, `FormerlySerializedAs`로 구 필드명 보존)로 재설계(`BuildOffers`). 처음엔 10%로 시작했다가 플레이해보고 **30%로 재조정**.
3. **인벤 슬롯에 원형 쿨타임 오버레이 추가**: F2 없이도 슬롯 아이콘 위에서 바로 확인 가능. 처음엔 원형 채움만 있었는데 "직관성이 부족하다"는 피드백 → 슬롯 중앙에 남은 초를 숫자로도 표시(`0.0`~`9.9`는 소수점, 10 이상은 정수)하도록 보강. 오버레이 불투명도도 0.62→0.78로 올려 대비 강화.

**연쇄로 발견된 별개 버그 2건**(위 작업과 무관, 라이브 플레이로 우연히 드러남):
- **W(원거리 검기) 비주얼이 하나도 안 보임**: `BladeBoltProjectile.ResolveTravelSlashSprite`가 `Resources.Load<Sprite>("BM_Vfx/BoltTravelSlash")`로 폴백하는데, 실제 원본 파일은 `Assets/Art/Vfx/BoltTravelSlash.png`에 있고 **Resources 폴더 밖**이라 항상 null이었음(완전 무음 실패, 경고 로그도 없음). `Assets/Resources/BM_Vfx/BoltTravelSlash.png`로 복사하고, 복사본의 Sprite Import Mode가 기본값 Multiple로 들어가 있어 `Resources.Load<Sprite>`가 여전히 못 찾는 것까지 확인 후 Single로 재설정 — `Resources.Load` 성공 확인.
- **카메라 흔들림이 세다는 피드백** → `CameraFollow.defaultShakeIntensity` 0.18→0.12로 하향(모든 평타/스킬 타격 시 공용으로 쓰이는 기본값).

**"죽은 고블린이 때린다" 실제 원인 확정 + 수정 (라이브 재현 상태 조회로 확인)**

사용자가 플레이 도중 다시 재현 → 그 순간 바로 라이브 리플렉션 조회로 확정:
- 근처 `Goblin_EliteRuntime(Clone)` 2체 모두 스크립트 필드 `isDead=False`(그래서 AI가 스스로 "살아있다"고 믿고 계속 걷고 공격함)인데, **`Collider2D.enabled=False` · `Rigidbody2D.bodyType=Static` · `Animator.enabled=False`** — 이 셋은 전부 `EnemyDashAI.Die()`가 설정하는 "죽음" 부산물임. 즉 스크립트 로직상으론 살아있는데 물리·비주얼만 죽은 상태로 "탄생"한 개체.
- 원인: `MonsterSpawner.SpawnMonster()`가 `Instantiate(info.monsterPrefab, ...)`로 복제할 때, **소스(monsterPrefab) 자체가 죽은 상태로 오염돼 있으면 그 물리·애니메이터 상태까지 그대로 복제**됨(Unity Instantiate는 컴포넌트 값을 통째로 복사 — `EnemyDashAI.isDead`는 `[SerializeField]`가 없는 private 필드라 복제 안 되지만, `Collider2D.enabled`/`Rigidbody2D.bodyType`/`Animator.enabled`는 일반 직렬화 필드라 그대로 복제됨). 정작 "접촉 데미지" 판정(`TryHitPlayer`)은 몬스터 자신의 콜라이더가 아니라 플레이어 쪽 콜라이더만 검사하므로, 자기 콜라이더가 꺼져 있어도 공격은 정상적으로 들어감 — "죽은 것처럼 보이는데 때리는" 정확한 메커니즘.
- (템플릿이 정확히 어느 시점에 죽은 상태로 오염됐는지 — `CampaignSpawnTemplates.EliteGoblin`이 `??=` 캐싱 없이 스테이지 시작마다 매번 새로 `CreateEliteVariant(Goblin, ...)`를 호출하는 구조라 원본 "Goblin" 템플릿 자체는 이번에 확인해보니 멀쩡했음 — 오염은 그 사이 어느 한 번의 EliteGoblin 파생 인스턴스에서만 발생한 것으로 보이나 정확한 트리거는 특정 못함.)
- **수정**: 원인 경로를 정확히 추적하는 대신, `MonsterSpawner.SpawnMonster()`에서 `Instantiate` 직후 매번 **콜라이더·Rigidbody(Dynamic)·Animator를 강제로 정상 상태로 리셋**하도록 방어 코드 추가 — 템플릿이 어떤 상태로 오염되어 있든 새로 스폰되는 개체는 항상 정상 상태로 태어나게 함. 근본 원인이 뭐든 이 증상 자체는 완전히 막힘.
- 컴파일 에러 0 확인.

**"죽은 몬스터가 때린다" 재발 → 진짜 근본 원인 확정 + 전 적 타입 방어 코드**

위 스폰-시점 리셋 수정 이후에도 사용자가 또 같은 증상을 재현·보고. 라이브 포스 스폰 테스트로 비교해보니 같은 웨이브에서 만든 고블린 3마리 중 1마리만 죽은 상태로 "탄생" — 스폰 시점 리셋만으로는 불충분하다는 게 확인됨. 템플릿 자체(`Goblin_EliteRuntime`) 상태를 조회해보니 정상이라 "템플릿 오염" 가설은 기각.

**진짜 원인**: 이번 세션 내내 코드를 고치고 `assets-refresh`할 때마다 플레이 도중 스크립트 재컴파일(도메인 리로드)이 여러 번 발생했음. 도메인 리로드는 콜라이더 `enabled`·Rigidbody `bodyType`·Animator `enabled` 같은 **엔진에 직렬화된 값은 그대로 보존**하지만, `EnemyDashAI.isDead`처럼 `[SerializeField]` 없는 **private 필드는 기본값(false)으로 리셋**함. 즉 재컴파일 순간 마침 죽어있던 몬스터는: 물리·비주얼은 죽은 채 그대로 남고, 스크립트만 "다시 살아나서" 걷고 공격을 재개함 — "죽은 것처럼 보이는데 공격은 정상 작동"의 정확한 메커니즘. 접촉 데미지 판정이 자기 콜라이더가 아니라 플레이어 콜라이더만 검사하는 것도 한몫(콜라이더가 꺼져 있어도 공격은 그대로 들어감).

이건 사실상 "라이브로 코드를 고치며 플레이 중인" 이번 세션 특유의 상황(빌드된 게임이나 일반적인 정지 후 재생에서는 도메인 리로드가 이 타이밍에 발생하지 않음)이지만, 재발 방지를 위해 **자가 복구 가드**를 도입: `EnemyAI`/`EnemyDashAI`/`EnemyRangedAI`/`EnemyFlyingEyeAI` 4종 전부의 `FixedUpdate()` 맨 앞에서 `Collider2D.enabled`·`Rigidbody2D.bodyType`(직렬화돼 살아남는 "진짜" 신호)을 역으로 검사해, 죽은 물리 상태인데 `isDead=false`로 디싱크됐으면 그 자리에서 즉시 `isDead=true`로 자가 재정합. 리플렉션으로 직접 `FixedUpdate()` 호출해 디싱크 상태 재현 → 자가 복구 확인 완료(`before=False, after=True`). 컴파일 에러 0, `tests-run` 기존과 동일 1건만 실패.

**미해결 / 다음**:
- 반응 배율은 하드코딩 — 실플레이 밸런싱 후 필요하면 `PlayerSkillBalanceSheet`에 노출할지 결정.
- 4주차 Part 2(스탯 슬롯 무제한 스택 증폭 + 버리고-채우기 리셋, XP 곡선·적별 XP 튜닝, 소프트캡 여부)는 아직 미착수 — 다음 세션 후보.
- 무관한 발견: Play 검증 중 콘솔에 "Payer died." 로그 확인 — 실제 씬의 Player 오브젝트 이름 오타(08-31 로그의 S1 항목, "현행 GameScene엔 없음"으로 기록됐었는데 재확인 필요). 이번 세션 범위 밖이라 미수정.
- `CampaignSpawnTemplates.FindTemplate()`이 `EnemyAI` 타입만 검색 — FlyingEye류(`EnemyFlyingEyeAI`) 템플릿은 항상 못 찾고 폴백 생성만 탐. 지금은 폴백이 고쳐져서 급하지 않지만 타입 일반화 리팩터링 후보로 기록.
- FlyingEye 외 다른 스포너의 minX/maxX가 각 적 타입의 detectRange보다 넓게 잡혀있는 곳이 더 있는지 전수 점검은 아직 안 함(이번엔 재현된 wave 3만 수정).
- `CampaignSpawnTemplates.EliteGoblin`(및 다른 `CreateEliteVariant` 호출)이 캐싱 없이 스테이지 시작마다 새 클론을 만들어 이전 클론이 고아로 남음(메모리 누수 성격) — 근본원인은 아니었지만 낭비이니 다음에 `??=` 캐싱 고려.
- BossAI/BringerOfDeathBossAI는 이번 자가복구 가드 대상에서 제외(보스는 1마리뿐이라 재현 우선순위 낮음) — 필요하면 같은 패턴 추가.

**4차 라운드: 인벤 중복 슬롯·콤보 텍스트 깨짐·런 진행도 리셋 규칙**

1. **인벤토리 슬롯 중복** — 같은 스킬(예: Q 교차 베기)을 레벨업 3택에서 또 고르면 인벤 5칸 중 서로 다른 칸에 따로 쌓였음. `RunInventoryState`에 `TryFindSkillSlot(kind)`/`UpdateSkillTierAt(index, tier)` 추가, `WaveBonusManager.Pick()`에서 스킬을 고를 때 인벤에 같은 종류가 이미 있으면 새 칸 대신 그 칸의 등급만 갱신하도록 분기(가득 찬 인벤이어도 스왑 없이 바로 병합됨 — 부수 개선). 강화 표시는 중복 칸 대신 레벨 숫자로: `WaveBonusManager.FormatInventorySlotLabel()` 신규(플레이어의 `PlayerSkillUnlocks.xxxSkillLevel`을 직접 읽어 "· Lv.N" 접미) → `RunInventoryManager.SlotBody()`에서 사용.
2. **콤보 반응 텍스트가 □□□로 깨짐** — `ComboReactionPopup`이 TMP 폰트를 지정 안 해서 기본 TMP 폰트(한글 글리프 없음)로 렌더링됐던 것. `HudFontResolver.GetFont()`(기존 GameHudRoot가 쓰는 것과 동일한 한글 대응 TMP 폰트)로 지정. 점검 중 같은 버그가 레거시 `UnityEngine.UI.Text` 기반 런타임 UI 3곳(`SkillUnlockToast`, `TitleSceneLoader`의 "클릭하여 시작" 힌트, `GameOverScreen`)에도 잠재해 있는 걸 발견(전부 `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")` 사용 — 한글 글리프 없음, 아직 신고는 없었지만 재현 조건 동일). `HudFontResolver`에 `GetLegacyFont()` 신규(OS 한글 폰트 Malgun Gothic 등을 동적 로드, 실패 시 LegacyRuntime.ttf로 폴백 — 기존 TMP용 `GetFont()`의 OS 폰트 탐색 로직과 동일 패턴) 추가해 3곳 모두 교체.
3. **런 진행도(레벨·인벤) 리셋 규칙**: 죽고 재시작 = 초기화, 클리어 후 계속 = 유지로 요청받음. 기존엔 `GameSceneRunBootstrap.OnSceneLoaded()`가 GameScene 로드마다 무조건 `RunInventoryState.Clear()`+`RunLevelState.Clear()`를 호출했고, `TitleSceneLoader`/`SkillTestSession`/`StageSelectController` 세 곳도 각자 또 `RunInventoryState.Clear()`를 호출하고 있어서 애초에 "유지" 경로 자체가 없었음(사망 경로가 초기화 안 되던 원인은 별개로 재확인 필요하지만, 최소한 클리어 후에도 항상 초기화되던 것은 확정 확인).
   - `RunSessionState`에 `PendingProgressReset` 플래그 신규(기본값 true=초기화) + `MarkDied()`(→true)/`MarkCleared()`(→false)/`ConsumePendingProgressReset()`(읽고 다음 런 기본값 true로 복귀).
   - `PlayerController.Die()`에서 `MarkDied()`, `StageManager.StageClear()`의 최종 스테이지 분기에서 `MarkCleared()` 호출.
   - `GameSceneRunBootstrap`이 이 플래그를 **단 한 곳에서** 소비해 초기화 여부 결정하도록 정리, 나머지 세 곳(`TitleSceneLoader`/`SkillTestSession`/`StageSelectController`)의 중복 `RunInventoryState.Clear()` 호출은 전부 제거(조기·중복 초기화 방지).
   - 스크립트 재컴파일 없이 순수 C# 정적 로직만으로 `script-execute`로 직접 단위 테스트: 기본값 True 확인 → `MarkCleared()`→Consume=False·이후 기본값 True로 복귀 확인 → `MarkDied()`→Consume=True 확인 → 인벤 병합(같은 스킬 재선택 시 슬롯 안 늘고 등급만 Rare로 갱신, occupied count 그대로 1) 확인 — 전부 기대값과 일치.
- 컴파일 에러 0, `tests-run` 기존과 동일 1건만 실패.

**미해결 / 다음(4차 라운드분)**:
- 위 진행도 리셋 로직은 유닛 레벨(정적 클래스 직접 호출)로는 검증했지만, 실제 죽음→타이틀→재시작 풀 플로우로는 아직 라이브 플레이 확인 못 함 — 다음 플레이에서 확인 필요.

**5차: 평타 카메라 셰이크 제거 + 세션 마무리(사용자가 직접 빌드·커밋 예정)**

- `PlayerController.NotifyCombatHit`에 `shake` 매개변수 오버로드 추가, `PerformAttack()`(평타)만 `shake:false`로 호출 — 히트스탑(타격 정지감)은 유지하고 카메라 흔들림만 제거. Q/E/W/R 스킬 히트는 기존대로 셰이크 유지.
- 컴파일 에러 0, `tests-run` 기존과 동일 1건만 실패.
- 사용자가 직접 빌드·커밋 예정 — 커밋 전 체크리스트는 대화 내역 참고.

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
