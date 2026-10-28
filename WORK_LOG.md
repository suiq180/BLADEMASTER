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
- [ ] (신규, 2026-10-14) `PlayerStatThresholdEffects`(스탯 임계치 오오라) 비주얼이 직접 플레이해보니 밋밋하다는 피드백 — 색/크기 조정 수준이 아니라 연출 방식 자체를 다시 고민해볼 것(파티클, 테두리 아웃라인, 링 형태 등 다른 접근 포함해서 재검토 예정)
- [ ] (신규, 2026-10-14) "일시정지→설정→엔드 화면→음악" 완성도 체크리스트 중 마지막 "음악 다양성" — 점검해보니 타이틀/인게임이 다른 게 아니라 **BGM 자체가 어느 씬에도 할당돼 있지 않아 지금은 아예 무음**(`AudioManager.mainBgm` 미할당, `Resources/BM_Audio`엔 발소리·일부 스킬 효과음만 있고 배경음악 파일 자체가 없음). 사용자가 음악 파일을 구해올 때까지 보류(스킵) 합의 — 파일만 받으면 타이틀용 1곡 + 인게임용 1곡 연결, 추후 캠페인별 변주까지는 코드 작업만 하면 됨.

## 일별 로그

### 2026-10-28 (수) — 버그수정 2건: 어둠의 삼림 보스가 분노하지 않고, 졸개 하나 잡으면 스테이지가 클리어되던 문제

보스 분노 영상을 녹화하다 발견했다. 10/14에 만든 분노·소환 보스가 실제 전투에서는 제대로 동작하지 않고 있었다(당시 검증은 리플렉션으로 메서드만 직접 호출해서 놓침).

1. **데미지가 꺼진 BossAI로 들어감** — 보스 오브젝트에는 `BossAI`(꺼짐)와 `EnragedSkeletonBossAI`(켜짐)가 함께 붙어 있다. [PlayerController.cs](Assets/Scripts/PlayerController.cs) 평타 판정과 [EnemyDamageBridge.cs](Assets/Scripts/EnemyDamageBridge.cs)(스킬·도트 공용)는 `BossAI`만 찾아서, 꺼진 `BossAI`가 데미지를 받아 대신 죽었다. 그래서 분노 보스의 체력은 그대로였고 분노 페이즈가 한 번도 발동하지 않았다. 두 곳 모두 켜져 있는 `EnragedSkeletonBossAI`를 먼저 찾도록 고쳤다.
2. **졸개 처치로 보스 웨이브 클리어** — 보스 웨이브의 목표 처치가 1이라, 보스가 소환한 해골·고블린을 하나만 잡아도 보스가 살아 있는 채로 "스테이지 클리어"가 떴다. [StageManager.cs](Assets/Scripts/StageManager.cs) `CanClearCurrentWave()`에 보스 웨이브면 `IsAnyBossAlive()`(씬 보스 두 종류와 Bringer)가 false일 때만 클리어하는 조건을 추가했다. [EnragedSkeletonBossAI.cs](Assets/Scripts/EnragedSkeletonBossAI.cs)에는 `IsDead`를 추가했다.

**검증**: 컴파일 에러 0. `EnemyDamageBridge.ApplyDamage(보스, 22)` → 분노 보스 체력 500→478, `BossAI`는 그대로임을 확인했다. Play 모드 녹화(평타 0.6초 간격 자동, 플레이어 체력 증가, 히트스탑 끔)에서 체력 236(50% 미만)일 때 분노가 발동하고, 졸개를 잡아도 스테이지가 끝나지 않고, 보스 처치(약 20초) 후에 클리어되는 것까지 확인했다. 영상: `docs/videos/boss_enrage_dark_forest.mp4`.
**참고**: 녹화 중 졸개 처치 XP로 레벨업 3택 창이 보스전 도중에 뜬다(기존 동작). 스테이지 1 보스 체력은 씬 값 기준 500이다.

### 2026-10-28 (수) — 버그수정: 스테이지 선택 화면의 이름·선택 강조·큰 미리보기·상세 제목이 안 보이던 문제

튜토리얼 검증 중 스크린샷에서 발견했다. [StageSelectController.cs](Assets/Scripts/StageSelectController.cs)에서 스테이지 행(`CreateStageRow`), 큰 미리보기 틀(`PreviewFrame`), 상세 제목(`DetailTitle`)을 만들 때 `offsetMin`/`offsetMax`의 y값(위·아래)이 서로 바뀌어 있었다. 그래서 RectTransform 높이가 음수(-118, -300, -64)가 되어 행 배경, 스테이지 이름, 선택 강조, 큰 미리보기(크기 0), 상세 제목이 전부 그려지지 않았다. 고정 크기인 썸네일과 상세 본문만 보이고 있었다. 이 세 곳의 y값을 바로잡았다. 행에 크기가 생기면서 행 클릭 선택도 이제 실제로 동작한다(전에는 클릭할 영역이 없었다).

**검증**: 컴파일 에러 0. Play 모드 스크린샷에서 행 3개(이름+설명), 선택 강조, 큰 미리보기, 상세 제목이 모두 보인다. `Select(0~2)`로 큰 미리보기 텍스처(stage0_ruins/stage1_dark_forest/stage2_forest)와 제목이 바뀌는 것도 확인했다. 참고로 stage0 미리보기 이미지는 원래 어두운 이미지다(8/14에 교체를 보류한 항목).

### 2026-10-28 (수) — 튜토리얼 개편: 타이틀 → 튜토리얼 → 스테이지 선택, 9단계 + 보스 열화판

사용자 요청: 튜토리얼을 1웨이브에 끼워 넣지 말고 "타이틀 바로 다음 → 끝나면 맵 선택" 흐름으로 바꾸고, 더 길게 해서 마지막에 보스 열화판을 넣기. 단계 추가(점프·Q 스킬·물약·공격하는 적), 보스는 체력·공격력 1/3, 건너뛰기와 다시 하기 둘 다 넣기로 정함.

- **흐름** — [TitleSceneLoader.cs](Assets/Scripts/TitleSceneLoader.cs): 튜토리얼을 아직 안 끝냈으면(`BM_TutorialDone` 없음) 스테이지 선택 대신 튜토리얼 런으로 GameScene에 들어감. 끝내면 스테이지 선택으로 자동 이동. 다음 실행부터는 타이틀 → 스테이지 선택. [RunSessionState.cs](Assets/Scripts/RunSessionState.cs)에 `TutorialRun` 플래그와 `BeginTutorialRun()`/`EndTutorialRun()`을 추가함. 튜토리얼에서 얻은 레벨·보상은 본 게임으로 넘기지 않음(진행 초기화 플래그 사용).
- **단계(9)** — [TutorialWaveController.cs](Assets/Scripts/TutorialWaveController.cs): 이동 → 점프 → 평타(더미 처치) → 대시 → 레벨업 3택 2번(레벨 2는 스탯, 레벨 3은 실제 게임처럼 교차 베기 Q 확정. 스탯을 골라도 Q는 지급) → Q 스킬 사용 → 물약(체력 절반을 깎아 둠) → 진짜 해골 1마리(공격함) → 보스 열화판 → "튜토리얼 완료!" 2.5초 후 스테이지 선택.
- **보스 열화판** — [BossAI.cs](Assets/Scripts/BossAI.cs) `ApplyTutorialScale(1/3)`: 무너진 성벽 해골 보스의 체력·공격력을 1/3로 줄이고 XP는 0(씬 값 기준 체력 167, 공격 5/10). [StageManager.cs](Assets/Scripts/StageManager.cs) `SpawnTutorialBoss()`가 플레이어에서 6유닛 떨어진 곳에 세움. 튜토리얼 런 동안 StageManager는 웨이브 클리어 판정과 처치 XP를 끄고, 상단 HUD에 "튜토리얼 / ESC → 튜토리얼 건너뛰기"를 표시함.
- **건너뛰기/다시 하기** — 일시정지 메뉴에 "튜토리얼 건너뛰기" 추가(튜토리얼 런에서만 보임, 완료 처리 후 스테이지 선택으로 이동, [PauseManager.cs](Assets/Scripts/PauseManager.cs) `SkipTutorial`). 스테이지 선택 하단에 "튜토리얼" 버튼 추가([StageSelectController.cs](Assets/Scripts/StageSelectController.cs)).
- 튜토리얼 중 죽거나 재시작하면 튜토리얼을 처음부터 다시 함(`TutorialRun`이 켜진 채 유지). 같은 날 앞서 만든 "첫 실행 1웨이브 튜토리얼"은 이 구조로 대체됨.

**검증**: 컴파일 에러 0. Play 모드에서 튜토리얼 런을 9단계 끝까지 스크립트로 진행함(위치 이동/점프 속도/더미 `TakeDamage`/`isDashing`/3택 `Pick`/`TryCast`/`TryUsePotion`/적·보스 처치). 단계 전환, 3택 2번째 패널에 교차 베기 노출, 진짜 해골이 실제로 공격함(HP 80→70), 보스 1/3 적용, 완료 후 StageSelectScene 이동과 `BM_TutorialDone=1`을 확인함. 이어서 "시작하기"로 들어간 본 게임은 레벨 1·인벤토리 0·일반 웨이브 1로 초기화됨. 일시정지 → "튜토리얼 건너뛰기"는 버튼 노출과 스테이지 선택 이동을 확인함. 타이틀 클릭 분기는 마우스 입력을 흉내 낼 수 없어 코드 확인만 함. 검증 후 `BM_TutorialDone`은 지워 둠.
**발견(이번 변경과 무관해 보임)**: 스테이지 선택 화면 스크린샷에서 왼쪽 목록의 스테이지 이름과 오른쪽 미리보기 이미지·제목이 보이지 않음(썸네일과 상세 문구만 보임). 캡처 시점 문제인지 실제 표시 문제인지 확인 필요.

### 2026-10-28 (수) — 튜토리얼 첫 웨이브 (GATE S-3, 9주차)

처음 실행하면 1웨이브가 튜토리얼로 바뀐다. 공격하지 않는 더미가 나오고, 안내가 단계별로 진행된다. 각 단계를 해내야 다음으로 넘어간다.

- **신규 [TutorialWaveController.cs](Assets/Scripts/TutorialWaveController.cs)** — 단계 1 이동(←→ 누적 3유닛) → 2 평타(더미 1마리 처치) → 3 대시(`IsDashing`) → 4 레벨업 3택(남은 XP를 채워 실제 `RunLevelController` 3택 패널을 띄우고 선택이 끝날 때까지 대기) → 마무리(남은 더미 2마리 처치 → 웨이브 클리어). 화면 상단 중앙에 안내 박스(`튜토리얼 N / 4` + 문구, 완료 시 "완료!" + 웨이브 클리어 효과음)를 띄우고, 3택 패널이 열려 있는 동안에는 박스를 숨긴다(패널 제목과 겹쳐서). 완료 여부는 `PlayerPrefs` `BM_TutorialDone`에 저장한다. 스킬 테스트 샌드박스에서는 실행하지 않는다.
- **[StageManager.cs](Assets/Scripts/StageManager.cs)** — `StartStage(0)`에서 `TutorialWaveController.ShouldRun`이면 스포너 대신 튜토리얼을 시작한다(웨이브명 "튜토리얼", 목표 처치 3). `StageClear()`에서 `MarkDone()`을 호출하고, 더미 소환 함수 `SpawnTutorialDummy()`를 추가했다(플레이어 앞 3.5유닛, 경기장 안쪽 방향).
- **[EnemyAI.cs](Assets/Scripts/EnemyAI.cs)** — `isTrainingDummy` 플래그를 추가했다. 켜져 있으면 이동·공격을 하지 않고 플레이어 쪽만 바라본다(피격·처치는 그대로). 더미는 XP 0이라 4단계 레벨업 시점이 처치 수에 흔들리지 않는다.

**검증**: 컴파일 에러 0. GameScene Play 모드에서 `script-execute`로 단계를 하나씩 진행시켰다(플레이어 위치 이동 → 더미 `TakeDamage` → `isDashing` 토글 → 3택). 단계 전환, 더미 소환(1마리 → 2마리), 3택 중 안내 박스 숨김, 웨이브 클리어 후 2웨이브 진입, `BM_TutorialDone=1` 저장, 안내 UI 정리까지 전부 확인했다. 게임 화면 스크린샷으로 안내 박스가 상단 HUD·조작키 패널·체력바와 겹치지 않는 것도 확인했다. 검증 후 `BM_TutorialDone` 키는 지워 두었다(다음 실행에 튜토리얼이 나옴). **남은 것**: GATE 완료 기준인 "신규 플레이어 2명이 설명 없이 안내만 보고 1웨이브 통과"는 사람이 직접 해 봐야 한다. 튜토리얼 건너뛰기나 다시 보기 옵션은 아직 없다.

**참고(MCP)**: 이 세션은 `.mcp.json`의 Unity MCP를 도구로 로드하지 못해 `localhost:8080`에 HTTP JSON-RPC를 직접 호출했다. 에디터가 포커스를 잃으면 Play 모드가 멈춘다(frame 2에서 정지). Play 직후 `Application.runInBackground = true`를 런타임에만 켜서 해결했다(프로젝트 설정은 변경 없음).

### 2026-10-28 (수) — 스탯 스택 증폭 (MoSCoW M-3c, 원래 4주차 계획)

GATE 계획서의 "같은 스탯 중복 선택 = 증폭 / 버리면 스택 초기화" 규칙 구현. 이전엔 같은 스탯을 또 고르면 **새 칸을 하나 더 차지**해서 5칸이 금방 같은 스탯으로 채워졌음.

- **[RunInventoryState.cs](Assets/Scripts/RunInventoryState.cs)** — `InventoryEntry.stacks` + `EffectiveStacks`(점유 칸은 최소 1) 추가. `TryFindStatSlot(StatOfferKind)`, `AddStackAt(index)` 신규. `TryAddToFirstEmpty`·`ReplaceAt`이 새 칸을 stacks=1로 세팅, `ReplaceAt`은 `out int previousStacks`로 버린 칸의 스택 수를 돌려줌.
- **[WaveBonusManager.cs](Assets/Scripts/WaveBonusManager.cs)** `Pick()` — 스탯이고 이미 보유 중이면 새 칸 대신 `AddStackAt` + `ApplyOffer` 한 번 더(효과 = 기본효과 × 스택, 기존 Apply가 전부 누적형이라 그대로 맞음). 인벤이 가득 차 있어도 교체 화면 없이 바로 반영. 3택 버튼 라벨에 보유 스탯이면 `[중첩 x2 → x3]` 표시.
- **[RunInventoryManager.cs](Assets/Scripts/RunInventoryManager.cs)** `ConfirmSwap()` — 버린 칸은 `previousStacks`번 `RevokeOffer`(스택 통째로 초기화). 인벤 보기(I)·교체 화면 라벨에 `x{N}`, 교체 화면에서 스택 2 이상 칸은 `← 교체 시 xN 초기화` 경고색.
- **[RunInventoryHud.cs](Assets/Scripts/RunInventoryHud.cs)** — 우상단 슬롯 좌상단에 스택 2 이상일 때만 `xN` 뱃지.
- 상한(소프트캡) 없음 — 계획서대로 실제 플레이를 보고 결정. `×` 대신 `x`를 쓴 건 HUD 폰트(특히 WebGL)에 글리프가 없을 수 있어서.
- 스킬 칸·스킬 테스트 씬(`FreezeWaveProgression`) 동작은 변경 없음.

**검증**: 열려 있는 Unity 에디터의 자동 재컴파일로 `Assembly-CSharp.dll`이 마지막 편집 이후 빌드됨, `Editor.log` 기준 그 이후 `error CS` 0. 중간에 `ReplaceAt` 시그니처만 바뀐 상태로 한 번 컴파일돼 CS7036이 찍혔지만 호출부 수정 후 해소. **이번 세션엔 Unity MCP 도구가 연결되지 않아 Play 검증은 못 함** — 다음 플레이에서 확인할 것: (1) 같은 스탯 2회 선택 시 칸 1개 + 슬롯 `x2` 뱃지, (2) 5칸 가득 + 보유 스탯 선택 시 교체 화면 없이 스택만 증가, (3) 스택 쌓인 칸을 교체로 버렸을 때 스탯이 원래 값으로 정확히 복구(예: 이동속도 x3 → 버림 → moveSpeed 원복), (4) 레벨업 3택 라벨 `[중첩 xN → xN+1]` 표시.

**Play 검증(같은 날, 후속 세션)**: Unity MCP(`localhost:8080`, 플러그인 1.5.0)를 HTTP로 직접 호출해 GameScene Play 모드에서 `script-execute`로 `WaveBonusManager.Pick()`을 리플렉션 호출. 4개 전부 통과 — (1) 이동속도 2회 선택 → 칸 1개 `x2`, HUD 뱃지 `x2`, moveSpeed ×1.05² 정확히 일치. (2) 5칸 가득 + 이동속도 재선택 → `swapMode=False`, x3, moveSpeed ×1.05³. (3) 새 스탯(공격력) 선택 → 교체 화면 진입 → x3 칸 버림 → moveSpeed 원래 값으로 정확히 복구, timeScale 1 복귀. (4) 라벨 `[중첩 x1 → x2]`/`[중첩 x3 → x4]` 정상. 화면(뱃지 위치·색) 육안 확인은 아직 안 함.

### 2026-10-15 (목) — 조작감 개선: 평타 중 전신 고정 제거 + 입력 버퍼링

사용자 피드백 "조작감이 별로다"를 코드로 추적한 결과, [PlayerController.cs](Assets/Scripts/PlayerController.cs) `HandleInput()`이 `isAttacking`(평타 모션 중, 기본 0.38초)일 때 이동·대시·점프·재공격 입력을 통째로 안 읽고 있었고, `FixedUpdate()`도 이동 속도를 강제로 0으로 박아버리고 있었음 — 평타를 누를 때마다 적에게 둘러싸인 채로 완전히 멈춰버리는 게 "둔하다"는 체감의 핵심 원인으로 진단.

- **평타 중 이동 허용** — `FixedUpdate()`가 `isAttacking` 중에도 `horizontalInput * moveSpeed * attackMoveSpeedMultiplier`(신규 필드, 기본 0.55)로 감속 이동을 적용하도록 변경. 완전 고정 대신 "느리게나마 피할 수 있게".
- **입력 버퍼링** — 평타 모션 중 눌린 재공격 입력을 그냥 버리지 않고 0.15초(`AttackBufferWindow`) 동안 기억해뒀다가, 모션이 끝나는 즉시 이어서 발동(`attackBuffered`/`attackBufferExpireTime`). 대시·점프는 기존처럼 평타 중엔 계속 막음(애니메이션/히트박스 타이밍 보호).
- E(슬래시 대시)의 `SkillDrivesRigidbodyMovement` 전신 락, R(검기난무)의 `bladeStormPresentationLock`은 스킬 자체가 궤적을 직접 제어하는 연출이라 의도적으로 그대로 둠 — 이번 변경은 평타(`isAttacking`)에만 적용.

**검증**: `assets-refresh`+`console-get-logs` 에러 0. `script-execute`로 씬의 실제 Player 오브젝트에 리플렉션으로 `isAttacking`/`horizontalInput`을 직접 세팅하고 `FixedUpdate()`를 호출해 확인 — 평타 중 우측 이동 시 `velocity.x=2.75`(moveSpeed 5 × 배율 0.55, 기대값과 정확히 일치), 좌측도 대칭 확인, 평타 아닐 때는 기존처럼 전속력(-5) 그대로. 검증 도중 `PlayerController`의 캐시된 `rb` 참조가 이 세션 동안 누적된 낡은(파괴된) 참조를 가리키고 있던 것도 발견해서 `Awake()` 재호출로 재확인(이번 변경과는 무관한, 테스트 환경 쪽 잔여 문제). `tests-run`(EditMode) 기존 무관한 실패 1건만 유지.

**참고**: 대시/점프까지 평타 중 캔슬 가능하게 할지는 이번 범위 밖으로 남겨둠 — 일단 "이동 가능"만으로 체감이 얼마나 나아지는지 실제 플레이로 확인해보고 필요하면 다음 단계로.


### 2026-10-14 (수) — 타이틀/스테이지 선택 화면 폴리싱

"음악 다양성"은 배경음악 파일 자체가 없어 보류하기로 하고, 대신 "타이틀/스테이지선택 화면 폴리싱" 진행. 사용자가 "음악 다양성은 타이틀/인게임이 이미 다르지 않냐"고 물어봐서 확인해보니 실은 BGM이 아예 무음이었던 것 발견(위 백로그 항목 참고).

**버그 발견(타이틀 화면)**: [TitleScene.unity](Assets/Scenes/TitleScene.unity)의 타이틀 아트("BladeMaster Title.png", 1024×1024 정사각형)가 Orthographic 카메라(size 5, 16:9)에 꽉 차도록 스케일돼 있었는데, 정사각형 이미지라 세로는 꽉 차지만 가로는 화면보다 좁아서(이미지 폭 14.22 유닛 vs 화면 폭 17.78 유닛) 양옆에 ~1.78유닛씩 빈 공간이 생김 — 근데 카메라 `clearFlags`가 `Skybox`(스카이박스 없는 2D 프로젝트의 기본값)라 그 빈 공간에 칙칙한 파란색(RGB 0.19/0.30/0.48)이 타이틀 아트의 어두운 배경색과 전혀 안 맞게 비쳐 보이고 있었음 — "플래시 게임 같다"던 피드백의 실제 원인 중 하나로 보임. `Camera.main.clearFlags`를 `SolidColor`로, `backgroundColor`를 아트의 배경색에 맞춘 어두운 녹색 계열(0.075, 0.09, 0.065)로 바꿔서 양옆 여백이 아트와 자연스럽게 이어지도록 수정. (세로 크롭 자체는 아트에 의도된 여백만큼만 잘리는 비율이라 문제 없음 — 확인 완료.)

**스테이지 선택 화면**: 기존에 이미 좌측 스테이지 목록 + 우측 상세/미리보기 패널로 꽤 잘 짜여 있었지만, **시작하기/타이틀로 돌아가기가 키보드(Enter/Esc)로만 가능하고 마우스로 누를 수 있는 버튼이 하나도 없던 문제** 발견. [StageSelectController.cs](Assets/Scripts/StageSelectController.cs) 하단 푸터 영역을 넓히고(68→110) "타이틀로"/"시작하기" 버튼 2개 추가(`CreateFooterButton` 헬퍼). 기존 키보드 단축키는 그대로 유지, 마우스만으로도 전체 흐름이 가능해짐.

**검증**: `assets-refresh`+`console-get-logs` 에러 0. `tests-run`(EditMode) 기존 실패 1건(무관)만 유지. `script-execute`로 TitleScene/StageSelectScene을 직접 열어(이번 세션에서 `scene-open` MCP 툴 자체가 원인 불명으로 모든 씬에 대해 실패해서 `EditorSceneManager.OpenScene`으로 우회) (1) 카메라 `clearFlags`/`backgroundColor`가 실제로 바뀐 것 확인 후 TitleScene 저장(`scene-save`, `IsDirty` False 확인), (2) `StageSelectController.Awake()`를 리플렉션으로 직접 호출해 UI를 실제로 빌드시킨 뒤 "타이틀로"/"시작하기" 버튼이 `Button` 컴포넌트와 함께 정상 생성되는 것 확인, 테스트용으로 띄운 캔버스는 정리(씬엔 저장 안 함 — `StageSelectController`는 애초에 `Awake()`에서 매번 새로 UI를 빌드하는 구조라 씬 자체에 저장할 상태가 없음). 마지막에 `GameScene`으로 복귀, `IsDirty: False` 확인.

### 2026-10-14 (수) — 완성도 보완 3단계: 게임오버·클리어 화면 꾸미기

"일시정지→설정→엔드 화면→음악" 순서 중 세 번째. 기존엔 게임오버는 빨간 "GAME OVER" 텍스트 한 줄 + 아무 키나 누르면 타이틀로, 클리어는 어두운 배경에 "Clear!!" 텍스트 한 줄뿐이라 사용자가 지적한 "완성도 낮은 플래시 게임" 느낌의 대표적인 화면이었음.

**버그 발견**: 최종 클리어 화면([GameHudRoot.cs](Assets/Scripts/GameHudRoot.cs) `BuildEndScreens()`)이 부모 루트(`FinalClearScreen`)를 `SetActive(false)`로 생성해둔 뒤, [StageManager.cs](Assets/Scripts/StageManager.cs)의 `StageClear()`는 그 안의 자식 텍스트(`finalClearText.gameObject`)만 `SetActive(true)` 하고 있었음 — 부모가 비활성 상태면 자식을 활성화해도 화면에 안 보이므로, 사실상 마지막 스테이지를 클리어해도 클리어 화면 자체가 한 번도 보이지 않았을 가능성이 높은 잠복 버그. 이번에 패널 전체를 감싸는 `finalClearPanelRoot` 참조를 새로 두고 그걸 직접 켜도록 고쳐서 같이 해결.

- **[GameOverScreen.cs](Assets/Scripts/GameOverScreen.cs)** — 패널형 UI로 전면 재작성. 제목 "GAME OVER" + 전적 요약(캠페인명·처치 수·레벨, `StageManager`/`RunLevelState`에서 조회) + "다시하기"(죽은 스테이지 바로 재시작)/"타이틀로" 버튼 2개. 기존 "아무 키나 누르면" 전역 입력 캐치 방식은 제거(죽는 순간의 입력이 그대로 넘어와 버튼이 바로 눌리는 문제를 막기 위해 `CanvasGroup.interactable`을 0.4초 유예 후에만 켜는 방식으로 대체).
- **[StageManager.cs](Assets/Scripts/StageManager.cs)** — `CurrentKillCount`/`CampaignDisplayName` 공개 프로퍼티 추가(게임오버 화면에서 조회용), `finalClearPanelRoot` 필드 추가. `StageClear()`의 최종 스테이지 분기가 "Clear!!" 고정 문구 대신 캠페인명·처치 수·레벨 요약을 `finalClearText`에 쓰고 `finalClearPanelRoot`를 활성화하도록 변경. 타이틀 복귀를 입력 대기 코루틴(`CoFinalClearReturnToTitle`)이 아니라 패널의 실제 버튼이 처리하도록 바꾸면서 해당 코루틴은 제거.
- **[GameHudRoot.cs](Assets/Scripts/GameHudRoot.cs)** `BuildEndScreens()` — 배경 한 장 + 텍스트 한 줄이던 구조를 제목("스테이지 클리어!") + 전적 요약 + "타이틀로" 버튼이 있는 패널로 교체.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건(`PlayerAttackVfxTests`, 무관)만 유지. `script-execute`로 (1) 임시 `GameHudRoot`를 만들어 `BuildHud()`/`WireReferences()`를 직접 호출 → `StageManager.finalClearText`/`finalClearPanelRoot`가 정확히 연결되는 것, 패널·제목·통계 텍스트·버튼이 전부 생성되는 것, 그리고 고쳤던 버그대로 부모를 `SetActive(true)` 하면 자식(제목·버튼)까지 전부 `activeInHierarchy=true`가 되는 것(수정 전이었다면 숨겨진 채로 남았을 상황)까지 확인. (2) `GameOverScreen`도 `Show()`가 아니라 내부 `Build()`을 직접 호출해(Show()의 `DontDestroyOnLoad`는 Edit Mode에서 호출 불가라 테스트 전용으로 우회) 패널·"다시하기"/"타이틀로" 버튼 생성과 `CanvasGroup.interactable`이 처음엔 `false`로 시작하는 안전장치까지 확인. 테스트로 만든 오브젝트 전부 정리, 씬 `IsDirty: False` 유지.

### 2026-10-14 (수) — 완성도 보완 2단계: 설정(볼륨) 메뉴

"일시정지→설정→엔드 화면→음악" 순서 중 두 번째. 지금까지 게임 전체에 볼륨을 조절할 방법이 전혀 없었음.

- **[AudioManager.cs](Assets/Scripts/AudioManager.cs)** — `masterVolume`/`bgmVolume`/`sfxVolume`을 `PlayerPrefs`(`BM_Vol_Master`/`BM_Vol_Bgm`/`BM_Vol_Sfx`)로 영구 저장하도록 확장. `Awake()`에서 `LoadSavedVolumes()` 호출, `SetMasterVolume`/`SetBgmVolume`/`SetSfxVolume` 공개 메서드 추가(마스터/배경음은 즉시 재생 중인 BGM 볼륨에도 반영).
- **신규 [SettingsPanelFactory.cs](Assets/Scripts/SettingsPanelFactory.cs)** — 타이틀·일시정지 메뉴 공용 볼륨 설정 패널 빌더(`Build(parent, font, onClose)`). 딤 배경 + 패널에 마스터/배경음/효과음 3개 슬라이더(라벨에 %값 표시, 드래그 즉시 `AudioManager`에 반영) + 닫기 버튼.
- **[GameHudRoot.cs](Assets/Scripts/GameHudRoot.cs)** — 일시정지 메뉴에 "설정" 버튼 추가(재개/설정/재시작/타이틀로 순). 누르면 같은 캔버스 위에 `SettingsPanelFactory.Build()` 호출.
- **[TitleSceneLoader.cs](Assets/Scripts/TitleSceneLoader.cs)** — 타이틀 화면 우상단에 "설정" 버튼 추가. 기존 클릭 힌트 캔버스에 `GraphicRaycaster`를 달아 재사용. 설정 버튼을 눌러도 "아무 데나 클릭하면 게임 시작"이 같이 발동하지 않도록 `Update()`에 `EventSystem.current.IsPointerOverGameObject()` 가드 추가.

**검증**: `assets-refresh`+`console-get-logs` 에러 0. `script-execute`로 (Edit Mode라 `Awake()`의 `DontDestroyOnLoad` 호출만 건너뛰고) `AudioManager` 인스턴스를 직접 만들어 패널을 실제로 빌드 → 슬라이더 3개 생성 확인 → 슬라이더 값을 바꿔 `AudioManager.masterVolume`에 실제로 반영되는 것 → `PlayerPrefs`에 저장되는 것 → 닫기 버튼으로 패널이 닫히고 콜백이 불리는 것까지 전부 리플렉션으로 직접 확인. `tests-run`(EditMode) 기존 실패 1건(`PlayerAttackVfxTests`, 이번 변경과 무관)만 유지 — 회귀 없음. 테스트로 만든 임시 오브젝트 전부 정리, 씬 변경사항 없음(IsDirty: False).

### 2026-10-14 (수) — 완성도 보완 1단계: 일시정지 메뉴

출시 완성도 점검 목록("일시정지→설정→엔드 화면→음악" 순서로 진행 합의) 중 첫 항목. 지금까지 P 누르면 그냥 화면이 어두워지고 멈추기만 할 뿐 버튼이 하나도 없었음(재개하려면 P를 다시 누르는 수밖에 없었음).

- **[PauseManager.cs](Assets/Scripts/PauseManager.cs)** — `pauseMenuUI` 필드 추가, `Resume()`/`RestartStage()`(현재 런 처음부터 재시작, GameScene 리로드)/`QuitToTitle()`(런 포기, 죽음과 동일하게 다음 런은 레벨·인벤토리 초기화 — 추후 "진행 유지하고 타이틀로" 요청 오면 분리 가능) 3개 메서드 추가.
- **[GameHudRoot.cs](Assets/Scripts/GameHudRoot.cs)** `TryEnsurePauseGrayOverlay()` 확장 — 기존 회색 딤 오버레이에 이어 "일시정지" 타이틀 + 재개/재시작/타이틀로 버튼 3개를 화면 중앙에 런타임 생성, HUD보다 나중에 만들어져 항상 맨 위에 그려짐. 버튼은 표준 `UnityEngine.UI.Button`이라 클릭 반응 있음.

**검증**: `assets-refresh`+`console-get-logs` 에러 0. `tests-run`은 이전 요청이 아직도 멈춰있어서(Unity MCP 쪽 문제로 보임, 재시작 전까진 못 쓸 듯) 이번에도 스킵 — 대신 `script-execute`로 임시 `GameHudRoot` 인스턴스를 만들어 `TryEnsurePauseGrayOverlay()` 호출 → 버튼 3개 전부 생성 확인 → `PauseManager.TogglePause()`/`Resume()` 직접 호출해 timeScale·오버레이·메뉴 활성 상태가 전부 기대대로 토글되는 것까지 실제로 확인.

**후속(같은 날)**: "P 말고 ESC로" 요청 — `PauseManager`/`GameHudRoot` 힌트 텍스트 전부 ESC로 교체하면서 기존에 이미 ESC를 쓰고 있던 `RunInventoryManager`(인벤토리 보기 닫기)와 충돌 가능성 발견: 인벤 열어둔 채 ESC 누르면 인벤 닫힘과 일시정지가 같은 프레임에 같이 터질 뻔했음. `RunInventoryManager.IsViewOpen` 공개 프로퍼티 추가, `PauseManager.Update()`가 인벤이 열려있으면 그 프레임엔 일시정지를 건너뛰도록(인벤 닫기가 먼저) 가드 추가. `StageSelectController.cs`도 ESC를 쓰지만 다른 씬이라 무관 확인. `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지(이전 멈춰있던 테스트 러너도 이번엔 정상 복귀).

### 2026-10-14 (수) — 보스 테스트 중 피드백 3건: W 셰이크, 스탯 패널 잘림, 테스트씬 자동 스폰

사용자가 실제로 보스 테스트하다가 스크린샷과 함께 3건 동시 보고:

1. **"W 쓸 때 여전히 화면이 흔들려"** — 방금 `TakeDamage`(피격) 셰이크만 뺐는데, W(관통) 스킬이 한 번에 여러 적을 뚫고 지나가며 `NotifyCombatHit`을 적마다 따로 호출해 셰이크가 겹쳐 쌓이고 있었음(같은 증상의 다른 원인). [PlayerController.cs](Assets/Scripts/PlayerController.cs) `NotifyCombatHit(bool)` 단축 오버로드의 기본값을 `shake:true`→`shake:false`로 변경 — 9/30에 이미 평타 셰이크는 같은 이유로 꺼져있었는데 이번에 스킬 전체로 확장. 히트스탑(타격감)은 그대로 유지, 화면 흔들림만 전체적으로 제거.
2. **스킬 테스트 스탯 패널에서 "받는피해 감소" 줄 -/+ 버튼이 안 보임** — [SkillTestDebugTools.cs](Assets/Scripts/SkillTestDebugTools.cs) 패널이 고정 높이(640)였는데 스탯이 늘어나면서(스태미나 소모감소 추가 등) 마지막 줄이 영역 밖으로 밀려 잘리고 있었음. `GUILayout.BeginScrollView`로 교체해 앞으로 스탯이 더 늘어도 다시 안 잘리게 함. 겸사겸사 그동안 패널에 빠져있던 "스태미나 소모 감소" 치트 줄도 추가.
3. **"테스트 씬에서는 자동 스폰 없이 소환 버튼으로만"** — [MonsterSpawner.cs](Assets/Scripts/MonsterSpawner.cs) `Update()`가 `SkillTestSession.FreezeWaveProgression` 여부를 전혀 안 봐서, 스킬 테스트 샌드박스에서도 일반 게임처럼 웨이브가 자동으로 계속 스폰되고 있었음. `Update()` 맨 앞에 가드 추가해 샌드박스에서는 자동 스폰 완전히 정지 — F6 패널 버튼으로만 한 마리씩 나오게 됨.

**검증**: `assets-refresh`+`console-get-logs` 에러 0. `tests-run`은 사용자가 마침 Play 모드로 실제 테스트 중이라 두 번 다 타임아웃(에디터가 Play 중이면 EditMode 테스트가 못 돎 — 예상된 동작, 이번 변경과 무관). 코드 변경 자체는 전부 기존에 검증된 패턴(평타 셰이크 끄기와 동일 방식, 스크롤뷰는 표준 GUILayout API, FreezeWaveProgression 가드는 다른 스크립트에서도 이미 쓰는 패턴)이라 컴파일 통과로 충분하다고 판단.

### 2026-10-14 (수) — 피격 카메라 셰이크 제거 (여러 적에게 연속으로 맞을 때 화면 흔들림)

보스 테스트 직전, "틱마다 화면 진동하는 게 여러 틱 들어가니까 어지럽다"는 피드백. [PlayerController.cs](Assets/Scripts/PlayerController.cs) `TakeDamage()`에서 피격 시마다 걸던 카메라 셰이크(`playerHurtShakeIntensity`/`playerHurtShakeDuration`, 8/14에 타격감 목적으로 추가됐던 것) 호출 제거 — 새 보스의 잡몹 소환처럼 여러 적에게 짧은 간격으로 연속으로 맞는 상황에서 화면이 계속 흔들려 어지러움. 히트 플래시(흰색 점멸)는 그대로 남겨둬서 피격 자체의 시각 피드백은 유지.

**검증**: `assets-refresh`+`console-get-logs` 에러 0. **참고**: `tests-run`이 이전 호출이 안 끝난 채 멈춰있어서(Unity MCP 쪽 문제로 보임, 이번 변경과 무관) EditMode 테스트는 이번엔 못 돌렸음 — 변경 자체가 한 줄 제거라 위험 낮다고 판단해 컴파일 확인만으로 진행. 다음 세션에서 Unity 에디터 Test Runner 창 한번 확인해보면 좋음.

### 2026-10-14 (수) — 보스 차별화 1단계: 스테이지 1 전용 분노·소환 보스

출시 완성도 점검에서 나온 항목 중 "보스 차별화"부터 착수. 확인해보니 스테이지 0("무너진 성벽")·1("어둠의 삼림")이 완전히 같은 `BossAI`를 재사용 중이었음(평타 랜덤 2종만 있는 단순 근접 보스, 이름만 "해골 군주"/"스켈레톤 보스"로 다름). 새 아트 없이 코드만으로 체감 차이를 만드는 방향으로 진행.

**신규 [EnragedSkeletonBossAI.cs](Assets/Scripts/EnragedSkeletonBossAI.cs)** — 스테이지 1 전용. 기존 Boss와 같은 스프라이트·애니메이터(Walk/Attack1/Attack2/TakeHit)를 그대로 쓰되:
- **분노 페이즈**: 체력 50% 이하에서 발동 — 이동속도 ×1.4, 공격 쿨타임 ×0.7, 스프라이트에 붉은 펄스 틴트(콤보 낙인·스탯 오오라와 동일 기법 재사용, 새 애니메이션 불필요).
- **잡몹 소환**: 약 13초 간격으로 보라색 플래시 + 코드로 생성한 소환 링(원형 그라디언트, 커지며 페이드아웃) 이펙트 후 스켈레톤/고블린 1~2마리를 좌우에 소환 — `CampaignSpawnTemplates` 그대로 재사용.
- `OnEnable()`에서 매번 체력·타이머를 리셋해 보스 웨이브 재진입 시에도 깨끗하게 시작.

**연결**: [StageManager.cs](Assets/Scripts/StageManager.cs) `CacheSceneBoss()`가 씬의 "Boss" 오브젝트에서 `BossAI`와 `EnragedSkeletonBossAI` 둘 다 캐싱, `ActivateSceneBoss()`가 `RunSessionState.SelectedCampaignStageIndex`로 분기해 스테이지 1만 새 컴포넌트를 활성화(나머지는 기존 `BossAI`) — 같은 GameObject·스프라이트를 공유하는 "두뇌"만 교체하는 구조라 씬에 오브젝트를 새로 안 만들어도 됨.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지. `script-execute`로 (1) 스테이지 0/1 전환 시 `BossAI`/`EnragedSkeletonBossAI` 활성화가 정확히 반대로 토글되는 것, (2) 체력을 50% 이하로 깎으면 `CheckEnrage()`가 실제로 분노 상태로 전환되는 것, (3) `TickSummon()`이 예외 없이 소환 코루틴을 시작하는 것까지 리플렉션으로 직접 확인. 테스트로 만든 컴포넌트 상태·오브젝트 전부 정리 후 저장.

**참고(사용자에게 안내)**: 지금은 기존 스프라이트·애니메이션만으로 메커니즘을 차별화한 상태 — 분노 발동 임팩트(이펙트/사운드)나 소환 비주얼을 더 다듬고 싶으면 이펙트 에셋을 받아와서 교체 가능. 현재는 전부 코드로 생성한 플레이스홀더(원형 그라디언트 틴트·링)라 에셋 없이도 완전히 동작함.

**후속(같은 날)**: "스킬테스트씬에서의 보스도 똑같이 바뀌었나?" 질문에 확인해보니 — 아니었음. `SkillTestSession`이 `RunSessionState.SelectedCampaignStageIndex`를 따로 안 정해서 샌드박스에선 늘 0(스테이지 0, 평범한 보스)으로 남아있어 F9 보스 점프도, 기존 F6 "보스 소환" 버튼(데스 브링어 전용)도 분노 스켈레톤 보스를 테스트할 경로가 없었음. [SkillTestDebugTools.cs](Assets/Scripts/SkillTestDebugTools.cs) F6 패널에 "스켈레톤 보스 (분노·소환)" 버튼 추가 — `StageManager.ActivateSceneBoss()`의 캠페인 인덱스 판단을 건너뛰고 씬의 "Boss" 오브젝트에서 바로 `EnragedSkeletonBossAI`를 활성화. "필드 몬스터 전부 제거" 버튼도 이 보스를 비활성화(Destroy 아님 — 재사용 가능한 씬 싱글턴이라 보존)하도록 확장. `script-execute`로 버튼 호출→활성화→제거 전체 사이클 리플렉션 검증 완료.

### 2026-10-14 (수) — 레거시 프로토타입 Canvas 완전 삭제 (흰 영문 UI 잔재)

사용자가 실제 플레이 스크린샷을 보내며 "Attack = z / Jump = c / Stage / kill / Clear! / Next Stage = SpaceBar" 같은 흰색 영문 UI가 아직도 보인다고 지적. 10/7에 `HudCanvasRuntimeBootstrap`의 one-shot 버그를 고쳐서 런타임에 이 레거시 Canvas를 지우도록 했는데도 재현됨.

**조사**: 씬의 "Canvas"(최초 프로토타입 UI 전체)를 직접 열어보니, 진짜 몇 가지가 섞여 있었음 —
- `Canvas/Text (TMP)` 2개가 완전히 죽은 하드코딩 텍스트(스크립트 연결 전혀 없음): "Attack = z\nJump = c  Heal = v\nMove = ←,→"와 "Pause = P" — 스크린샷에 보인 그 글자 그대로, 영원히 고정.
- `StageText`/`KillText`/`hpSlider`/`PotionUI`/`GrayOverlay`는 전부 이미 `GameHudRoot.WireReferences()`가 새 오브젝트로 덮어쓰거나(stageText/killText) null로 치워버려서(hpSlider 등) 사실상 죽은 참조.
- 그런데 **`Canvas/Clear!!`(`StageManager.finalClearText`)와 `Canvas/Gameover`(`PlayerController.gameOverManager`)는 진짜 아직 쓰이고 있었음** — 최종 클리어 화면과 게임오버 화면이 이 레거시 오브젝트에 의존 중이라, Canvas를 통째로 지우면 그 두 화면이 사라지는 회귀가 생길 뻔함.

**조치**:
- `PlayerController.Die()`를 다시 보니 `gameOverManager == null`이면 이미 자체 런타임 폴백(`GameOverScreen.Show()` — DontDestroyOnLoad, 입력 디바운스, 타이틀 복귀 시 자동 정리까지 전부 기존에 구현돼 있던 완성품)을 타는 구조라 **게임오버는 손댈 필요 없음**.
- 최종 클리어 화면만 [GameHudRoot.cs](Assets/Scripts/GameHudRoot.cs)에 `BuildEndScreens()`로 런타임 생성 이관(전체화면 어두운 패널 + 중앙 텍스트), `WireReferences()`에서 `StageManager.finalClearText`에 연결.
- 씬의 "Canvas"(StageText·KillText·hpSlider·ClearPanal·PotionUI·GrayOverlay·Gameover·Clear!!·죽은 Text(TMP) 2개 전부 포함) 전체 삭제, 저장.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지. `script-execute`로 임시 `GameHudRoot` 인스턴스 생성 후 `BuildHud()`+`WireReferences()` 직접 호출해 `FinalClearScreen` 생성과 `StageManager.finalClearText` 와이어링 확인, 씬 삭제 후 `PlayerController.gameOverManager`/`StageManager.stageText`·`killText`·`clearPanel`·`finalClearText` 전부 null로 깨끗이 떨어지는 것(런타임에 전부 재와이어링됨)까지 확인.

### 2026-10-14 (수) — 7주차: 재사용 가능한 스탯 임계치 이펙트 시스템

6주차 마무리 때 정한 7주차 목표: "이동속도(잔상)·평타데미지(붉은 빛)처럼 다른 스탯도 일정 수치를 넘으면 시각적으로 티가 나게" — 단, 스탯마다 컴포넌트를 따로 만들면 `sprite.color`를 여러 컴포넌트가 동시에 쓰려다 서로 덮어쓰는 문제가 생겨서, 먼저 재사용 구조부터 설계하고 적용.

**구조**: 신규 [PlayerStatThresholdEffects.cs](Assets/Scripts/PlayerStatThresholdEffects.cs) — "마일스톤 목록"(`StatKind`·임계값·색·블렌드 비율)을 들고, 매 프레임 활성화된 마일스톤들의 색을 **한 곳에서** 순차 블렌드해서 `sprite.color`에 한 번만 적용. 기존 `PlayerDamagePowerGlow.cs`(평타 데미지 전용, 컴포넌트 하나가 혼자 `sprite.color`를 쓰던 구조)는 이 시스템으로 흡수·삭제 — 로직 중복 제거.

**이번 주 대상 스탯 3종 + 기존 평타데미지 이관**:
- 평타 데미지 ≥40 → 붉은 빛 (기존 이관)
- 피해흡수 ≥9 → 은청색
- 받는피해감소 ≥25% → 같은 은청색(방어 계열 톤 공유, 피해흡수와 동시에 활성화되면 자연스럽게 겹침)
- 초당 체력회복 ≥4 → 연두색

씬의 "Payer"에서 레거시 `PlayerDamagePowerGlow`(스크립트 삭제로 Missing Script가 된 것)를 `GameObjectUtility.RemoveMonoBehavioursWithMissingScript`로 정리하고 새 컴포넌트로 교체.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지. `script-execute`로 리플렉션 `Update()` 직접 호출해 (1) 평타데미지 단독 임계치 돌파→복귀 시 정확히 베이스 색으로 돌아오는 것, (2) 피해흡수+초당회복 동시 돌파 시 두 색이 충돌 없이 한 번에 블렌드되는 것(`RGBA(0.741, 0.939, 0.850)` — 은청+연두 혼합 확인)까지 직접 확인.

**같은 날 후속**: "캐릭터 색깔이 변한다기보단 캐릭터 주위에 오오라로 표시되면 좋겠다"는 피드백 — 캐릭터 본체 `sprite.color`를 직접 바꾸던 걸, 뒤에 별도로 깔리는 소프트 글로우 스프라이트("StatAura" 자식 오브젝트, 중심이 밝고 가장자리로 갈수록 투명해지는 원형 텍스처를 코드로 1회 생성해 캐싱)로 교체. 같은 마일스톤 블렌딩 로직을 재사용하되, 알파값은 블렌드 비율과 분리(안 그러면 여러 스탯이 옅게 섞일 때 오오라 자체가 흐릿해짐)해서 펄스에 맞춰 또렷하게 숨쉬도록 조정(`auraMaxAlpha` 기본 0.65). 캐릭터는 항상 원래 색 그대로 유지. `GameObjectUtility.RemoveMonoBehavioursWithMissingScript`로 씬의 레거시 컴포넌트 잔재 정리 후 교체 — `script-execute`로 오오라 생성·펄스·복귀 전부 재검증.

### 2026-10-07 (화) — ★WebGL 한글 깨짐 위험 실제로 고침 (itch.io 빌드 전)

8/14~10/7 내내 "WebGL은 StreamingAssets 동기 파일 읽기·OS 폰트 열람이 둘 다 막혀있어서 한글이 □□□로 깨질 수 있다"고 경고만 하고 실제로는 안 고친 상태였음. 사용자가 itch.io 빌드 직전에 "한국어는 고쳤어?" 물어봐서 — 아니요였고, 이번에 실제로 고침.

**근본 원인**: [HudFontResolver.cs](Assets/Scripts/HudFontResolver.cs)의 두 폴백 경로가 전부 WebGL에서 동작 안 함 — `TryCreateFromStreamingNanum()`은 `File.Exists`+동기 파일 읽기(WebGL은 브라우저 샌드박스라 동기 파일 I/O 없음), `TryCreateFromOsKoreanFonts()`는 `Font.CreateDynamicFontFromOSFont`(WebGL엔 "OS 폰트 목록"이라는 개념 자체가 없음). 둘 다 실패하면 `TMP_Settings.defaultFontAsset`(한글 글리프 없음)까지 떨어져서 모든 한글 UI 텍스트가 깨짐.

**수정**: 런타임 파일 I/O·OS 쿼리 자체를 없애고 에디터에서 미리 구운 자산으로 교체.
- 게임 전체 스크립트·씬을 스캔해 실제 쓰이는 한글 글자 584자 추출(`script-execute`로 `TMP_FontAsset.CreateFontAsset` + `TryAddCharacters` 직접 호출 — Font Asset Creator 창을 수동으로 안 열어도 됨).
- 정적(Static) 아틀라스로 구워 `Assets/Resources/Fonts/BM_Korean_SDF.asset`에 저장 — 런타임엔 텍스처 샘플링만 하므로 플랫폼 무관하게 동일 동작, `atlasPopulationMode = Static`으로 잠가서 런타임에 새 글리프를 시도하지도 않음(안전).
- 기존 `Assets/StreamingAssets/Fonts/NanumGothic-Regular.ttf`를 `Assets/Resources/Fonts/`에도 복사해 Unity 에셋 파이프라인이 정식 `Font` 오브젝트로 임포트하게 함 — 레거시 `UnityEngine.UI.Text`용(`GetLegacyFont()`, 게임오버·토스트 등)도 이걸 최우선으로 쓰도록 교체.
- `HudFontResolver.GetFont()`/`GetLegacyFont()` 둘 다 새 에셋을 최우선으로 시도하고, 기존 StreamingAssets/OS 폰트 경로는 혹시 모를 폴백으로 그대로 남겨둠(해 안 됨, 코드 최소 변경).
- **주의(향후 유지보수)**: 새 한글 문자열을 추가했는데 화면에 안 보이면 이 폰트를 재생성해야 함 — 584자 밖의 글자라서 그럼. 재생성 방법은 이번에 쓴 것과 동일(스크립트 전체 한글 문자 스캔 → `TMP_FontAsset.CreateFontAsset` 재실행).

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지. `script-execute`로 `HudFontResolver.GetFont()`/`GetLegacyFont()`가 실제로 새 에셋을 반환하고 `HasCharacter('가')==true`인 것까지 직접 확인. **실제 WebGL 빌드에서 브라우저로 렌더링 확인은 제가 할 수 없어서 — itch.io 올리기 전에 로컬 WebGL 빌드로 한글이 잘 나오는지 꼭 직접 확인 필요.**

### 2026-10-07 (화) — 평타 데미지 증가 스탯 + 임계치 돌파 시 시각 효과

사용자 요청: 평타 데미지 스탯이 아예 없었음을 확인 → 신규 추가, 게다가 일정 수치를 넘으면 뭔가 달라 보였으면 좋겠다는 추가 요청.

- `WaveBonusManager`에 `AttackDamagePlus4`(평타 데미지 +4, 상한 없음) 레벨업 보상 1종 추가. 라벨·아이콘(기존 `DrawSlash` 재사용, 진한 빨강으로 공격속도 스탯과 구분)까지 배선.
- 신규 [PlayerDamagePowerGlow.cs](Assets/Scripts/PlayerDamagePowerGlow.cs) — `player.attackDamage`가 임계값(기본 40, 기본 22에 +4 스탯 5번쯤 쌓으면 넘는 수준)을 넘으면 플레이어 스프라이트가 붉은 기운으로 펄스 블렌드(`EnemyComboTagState`의 틴트 펄스와 동일 테크닉). 임계값 밑으로 내려가면(디버그 치트로 깎는 등) 원래 색으로 복귀. 플레이어 피격 플래시는 `MaterialPropertyBlock`으로 별도 처리돼 있어 이 틴트와 서로 안 부딪힘. 씬의 "Payer" 오브젝트에 직접 추가(이동 잔상과 동일하게 항상 켜진 베이스 컴포넌트로 취급).

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지.

### 2026-10-07 (화) — 스태미나 소모량 감소 스탯 추가

사용자 요청: 대시·스킬(Q/W/E) 모두에 적용되는 스태미나 소모 감소 스탯. [PlayerController.cs](Assets/Scripts/PlayerController.cs)에 `bonusStaminaCostReductionPercent`(최대 누적 50%) + `AddStaminaCostReductionPercent`/`EffectiveStaminaCost(baseCost)`(최소 1 보장) 추가. 대시(`TryDash`/`UpdateDashGaugeUI`)와 Q/W/E 세 스킬의 발동 체크·소모·게이지 표시를 전부 `EffectiveStaminaCost` 경유로 교체 — R은 원래 스태미나를 안 써서 그대로 무관. `WaveBonusManager`에 `StaminaCostDown10Pct`(-10%p, 레벨업 보상 1종) 신규 추가, 라벨/아이콘(기존 `DrawHourglass` 재사용, 스태미나색)까지 배선.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지.

### 2026-10-07 (화) — 스킬 테스트 샌드박스: 스탯 치트 + 몬스터 소환 디버그 UI

사용자 요청: 스킬 테스트 씬에서 스탯을 자유롭게 조절하고 몬스터를 마음대로 소환할 수 있는 UI, 둘 다 껐다 켰다 가능하게. 신규 [SkillTestDebugTools.cs](Assets/Scripts/SkillTestDebugTools.cs) — OnGUI 기반(기존 `PlayerStatsOverlay.cs` 스타일 그대로 재사용), `SkillTestSession.FreezeWaveProgression`(SkillTestEntry 경유 샌드박스)일 때만 생성되고 실제 게임 플레이에는 절대 안 뜸.

- **F5 스탯 치트 패널**: 체력/스태미나 최대치·이동속도·평타 데미지·공격속도%·초당 체력회복·피해흡수·받는피해감소% 전부 +/- 버튼으로 즉시 조절. `WaveBonusManager`가 실제 레벨업 보상에서 쓰는 것과 동일한 `PlayerController.Add*`/`Increase*` 메서드를 그대로 호출해 실제 스탯 중첩 로직과 100% 동일하게 동작. 풀피/풀스태미나 원클릭 버튼도 포함.
- **F6 몬스터 소환 패널**: 스켈레톤/정예 스켈레톤/고블린/정예 고블린/크림슨 고블린/날개눈/정예 날개눈/보스(데스 브링어) 버튼 — 전부 `CampaignSpawnTemplates`/`BringerOfDeathBossFactory`를 재사용해 실제 웨이브 스폰과 동일한 템플릿·안전 리셋(콜라이더/Rigidbody/Animator) 경로를 탐. 플레이어 앞에 스폰. "필드 몬스터 전부 제거" 버튼도 포함(`StageManager.ClearFieldEnemies`와 동일한 오프스크린 템플릿 보호 기준 y≥18 적용).
- `GameHudRoot.cs`의 샌드박스 모드 일시정지 힌트 텍스트에 "F5 스탯치트 · F6 몬스터소환" 추가해 발견 가능하게 함.
- 부트스트랩은 `GameSceneRunBootstrap`/`HudCanvasRuntimeBootstrap`과 동일하게 `SceneManager.sceneLoaded` 구독 방식(오늘 고친 one-shot 버그 패턴을 처음부터 피함) — 씬 로드마다 샌드박스 여부 확인 후 생성/파괴.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지. `script-execute`로 리플렉션 호출해 스탯 치트 전 메서드·몬스터 소환 전 종류·필드 클리어까지 예외 없이 동작 확인(에디트 모드 한계로 `Destroy()`가 즉시 반영 안 되는 테스트 아티팩트만 발생 — Play 모드에선 정상 동작하는 기존에 확인된 Unity 특성, 테스트용 잔여 오브젝트는 수동 정리 완료).

**후속(같은 날)**: 4K 등 고해상도에서 두 패널 글자가 너무 작다는 피드백 — `PlayerStatsOverlay.cs`와 동일한 `GUI.matrix` 확대(기본 2.4배, `uiScale` 인스펙터로 조절 가능) 적용 + 기본 폰트 13→17/16→20, 패널 폭·높이·버튼 폭도 비례해서 키움.

### 2026-10-07 (화) — 이동 속도 잔상(Afterimage) 추가

사용자 요청: "플레이어의 이동속도가 일정속도를 넘어가면 잔상이 떳으면 좋겠어". 신규 [PlayerSpeedAfterimage.cs](Assets/Scripts/PlayerSpeedAfterimage.cs) — `rb.linearVelocity.x`가 임계값(기본 9, 기본 이동속도 6.2보다 빠르고 대시 13.5는 확실히 넘김)을 넘으면 0.045초 간격으로 플레이어 스프라이트를 복제한 반투명 잔상(하늘색, 알파 0.45)을 생성, 0.25초에 걸쳐 페이드 후 자동 파괴. 대시는 항상 발동하고, 평소엔 "이동 속도 +5%" 스탯을 여러 번 중첩해야(약 8회 이상) 넘는 수준이라 일반 이동 중엔 거의 안 보이다가 빠른 순간에만 터지도록 임계값을 잡음. 씬의 "Payer" 오브젝트에 직접 컴포넌트 추가(스킬처럼 런타임에 해금되는 게 아니라 처음부터 항상 켜져 있는 이동 피드백이라 베이스 컴포넌트와 동일하게 처리).

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지.

### 2026-10-07 (화) — ★치명 버그: 타이틀→게임씬 플레이 시 새 HUD가 영영 안 뜨던 문제

사용자가 Unity 에디터 Game 뷰 스크린샷을 보내며 "실제 게임하고 UI가 달라" — 받은 스크린샷이 이번 시즌 내내 작업한 한국어 HUD(레벨/경험치, 인벤토리, 콤보 등)가 전혀 없고 "Attack = z / Jump = c / Heal = v" 같은 아주 옛날 프로토타입 영어 플레이스홀더 UI만 보임.

**원인**: [HudCanvasRuntimeBootstrap.cs](Assets/Scripts/HudCanvasRuntimeBootstrap.cs)가 레거시 씬 Canvas(처음부터 있던 hpSlider·StageText·KillText·ClearPanal·조작 힌트 등 전체 구 UI)를 지우고 새 한국어 HUD(`GameHudRoot`)를 생성하는 역할인데, `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`로만 걸려있었음 — 이 콜백은 **프로세스당 딱 한 번**, 가장 처음 로드되는 씬에서만 호출됨(오늘 오전에 `GameSceneRunBootstrap.cs`에서 고친 것과 완전히 동일한 Unity 함정). 실제 플레이 순서(타이틀→스테이지선택→게임씬)에서는 타이틀 씬 로드 때 한 번 불리고 끝나서, GameScene 진입 시 레거시 Canvas 제거도 새 HUD 생성도 전혀 안 일어났던 것 — `GameHudRoot`가 아예 안 만들어지니 `StageManager.stageText`/`killText`가 옛날 Canvas의 Text 컴포넌트를 계속 가리킨 채로 남아있고(이것 자체는 정상 동작), 플레이어 눈엔 구닥다리 영어 UI만 보임. 파일 자체에 "SkillTestSession 쪽은 같은 한계 때문에 sceneLoaded로 우회해뒀다"는 주석까지 있었는데 정작 본 게임 플로우(Title→StageSelect→GameScene)는 빠져있었음 — 오전 코드 리뷰 때 diff 범위 밖이라 못 잡았던 동일 버그의 2번째 사례.

**수정**: `GameSceneRunBootstrap.cs`에 적용한 것과 동일한 패턴 — `SceneManager.sceneLoaded` 구독으로 교체해 씬이 로드될 때마다(한 번이 아니라) 재실행되도록 함.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지, 컴파일 정상. **Play 모드 자동화 도구가 없어 실제 타이틀→스테이지선택→게임씬 플레이로 새 HUD가 뜨는지는 사용자 직접 확인 필요** — 코드 변경 자체는 오전에 검증된 것과 동일한 패턴이라 신뢰도는 높음.

### 2026-10-07 (화) — 인벤토리 UI 확대 + 씬 몬스터 템플릿 구조 정리

**인벤토리 1.5배 확대**: 쿨타임 숫자가 작아서 안 보인다는 피드백 — [RunInventoryHud.cs](Assets/Scripts/RunInventoryHud.cs) 슬롯 크기(54→81)·간격·여백·쿨타임/인덱스 폰트 크기를 전부 1.5배로 확대.

**씬 몬스터 템플릿 구조 개선**: GameScene을 열 때마다 메인맵 위 오프스크린(y≈36.7)에 "Skeleton"/"Skeleton 2"/"Skeleton 3" 3개 원본 몬스터가 떠 있어서 씬 작업이 불편하다는 피드백. 조사해보니 `CampaignSpawnTemplates.Skeleton`(런타임에 `GameObject.Find`/`FindObjectsByType<EnemyAI>`로 씬을 스캔해 이름이 "Skeleton"인 오브젝트를 찾아 그대로 `Instantiate` 템플릿으로 쓰는 구조)과 `StageManager.CacheSkeletonTemplate()`(동일한 스캔을 중복 구현) 때문에 실제로 씬에 "Skeleton" 오브젝트가 **존재해야만** 몬스터가 스폰되는 구조였음 — Goblin/FlyingEye/Elite류는 이미 전부 코드에서 절차적으로 생성돼 씬 의존이 없었고, "Skeleton"만 유일하게 씬 오브젝트에 묶여 있었음("Skeleton 2"/"3"은 완전 중복이라 코드에서 아예 참조조차 안 됨 — 순수 방치된 클러터였음).
- 씬의 "Skeleton"을 `Assets/Resources/Enemies/Skeleton.prefab`로 Prefab화(AttackPoint 자식·Animator 컨트롤러·EnemyAI 스탯 전부 보존 확인).
- `CampaignSpawnTemplates.Skeleton`을 `Resources.Load<GameObject>("Enemies/Skeleton")`로 교체 — 더 이상 씬 스캔 안 함.
- `StageManager.CacheSkeletonTemplate()`을 `CampaignSpawnTemplates.Skeleton` 재사용으로 단순화(중복 스캔 로직 제거).
- 씬에서 "Skeleton"·"Skeleton 2"·"Skeleton 3" 전부 삭제, 저장.
- **"Boss"는 그대로 둠** — 오프스크린 클러터가 아니라 실제 보스전 아레나 위치(y≈-1.45)에 비활성 상태로 미리 배치된, 스테이지0·1(사신의 숲 제외) 보스로 실제 쓰이는 오브젝트라 "원본 몬스터 클러터"에 해당 안 함.

**검증**: `assets-refresh`+`console-get-logs` 에러 0, `tests-run`(EditMode) 기존 실패 1건만 유지. `script-execute`로 (1) `Resources.Load`/`CampaignSpawnTemplates.Skeleton`/`Goblin` 정상 동작 확인, (2) `CampaignWaveComposition.BuildFixedWaveSpawnLists()`로 실제 8웨이브 전체 구성을 돌려 Skeleton/FlyingEye/Goblin/각 Elite 변형까지 `monsterPrefab` null 0건 확인(스킬 테스트 중 생긴 임시 Goblin 클론은 즉시 정리).

### 2026-10-07 (화) — 레벨업 스탯 보상 밸런스 조정 (몬스터 시체 안 남게 + 스탯 보상 교체)

**몬스터 시체 안 남게**: [EnemyAI.cs](Assets/Scripts/EnemyAI.cs) `Die()`가 사망 후 시체를 화면 밖(y=-3.42)으로 옮겨서 "숨기기"만 하던 것을, 다른 적 타입(`EnemyDashAI`/`EnemyRangedAI`)과 동일하게 공용 유틸 `EnemyDeathAnimUtil.RunDeathThenVanish`로 교체해 사망 애니 재생 후 실제로 제거(Destroy)하도록 수정.

**스탯 보상 재구성** (사용자 요청: 레벨업할수록 "너무 세진다"는 느낌을 의도적으로 유지하면서, 물약 회복량/쿨타임 강화는 삭제하고 새 스탯 2종 추가):
- **삭제**: `PotionCooldownDown12Pct`(물약 쿨타임 -12%)·`PotionHealPlus10`(물약 회복량 +10) 스탯 보상 2종 완전 제거. 물약 쿨타임/회복량은 이제 `PlayerController.potionCooldown`/`healAmount` 고정값만 사용(웨이브 보상으로 더 이상 강화 안 됨) — `EffectivePotionCooldownSeconds`/`EffectivePotionHealAmount`를 단순 고정값 반환으로 축소.
- **추가**: `HpRegenPlus1PerSec`(초당 체력 자연 회복 +1, 상한 없음) — `PlayerController.RegenHealth()`를 신규로 `Update()`에 연결해 매 프레임 소수점 누적(`hpRegenCarry`) 후 정수 단위로 체력 회복.
- **추가**: `DamageAbsorbPlus3`(피해 흡수 +3, 상한 없음) — 기존 "받는 피해 -5%"(퍼센트 감소, 그대로 유지)와 별개로, 피격 시 먼저 고정값만큼 데미지를 깎아내는(0 밑으로는 안 내려감 — 약한 공격은 아예 무효화 가능) 완전히 새로운 경감 경로. `ApplyIncomingDamageMitigation`을 "고정 흡수 → 남은 피해에 % 감소(최소 1 보장)" 순서로 재작성.
- 두 신규 스탯 다 의도적으로 상한을 안 둠(기존 체력/스태미나/공격속도처럼 무한 중첩) — 쿨다운%/피해감소%만 밸런스상 상한(60%/65%)이 걸린 예외.
- `WaveBonusManager`(enum·상점 라벨·`ApplyOffer`/`RevokeOffer`), `InventoryOfferIcons`(신규 아이콘 2종: 체력 서클+화살표, 금색 방패), `GameHudRoot`/`PlayerStatsOverlay`(HUD·F2 디버그 패널의 물약 줄 제거, 초당회복/피해흡수 줄 추가) 전부 동기화.

**검증**: `assets-refresh` 후 `console-get-logs` 에러 0건(직전부터 있던 그래픽스 API 환경 경고는 무관), `tests-run`(EditMode) — 기존부터 실패하던 `PlayerAttackVfxTests` 1건만 실패, 신규 회귀 없음. **Unity 에디터 실제 플레이로 체력 회복 틱/피해 흡수 체감은 아직 미검증.**

### 2026-10-07 (화) — `/code-review` 코드 리뷰 10건 수정 (`feature/levelup-progression` 브랜치)

8각도 파인더 + 1-vote 검증으로 `feature/levelup-progression` 전체 diff를 리뷰(`BUG_LIST.md`가 8/31 이후 정체돼 있었고, 콤보 시스템/레벨업 전환 작업 전체에 걸친 체계적 리뷰가 없었어서 요청). CONFIRMED 10건 중 8건 수정, 2건(altitude 레벨 설계 관찰)은 `no_change_needed`로 종결.

- **`GameSceneRunBootstrap.cs`** — `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`는 프로세스당 단 한 번만 불린다는 걸 놓쳐서, 실제 플레이 순서(타이틀→스테이지선택→게임씬)에서는 타이틀 씬 로드 때 한 번 불리고 끝나 **GameScene 진입 시 전혀 재실행되지 않던** 치명 버그. 이번 세션 테스트가 전부 "에디터에서 GameScene 직접 열고 Play"였어서 가려져 있었음. `HudCanvasRuntimeBootstrap.cs`가 이미 남겨둔 동일 한계 주석/우회 패턴(`SceneManager.sceneLoaded` 구독)을 그대로 적용해 수정.
- **`RunLevelState.cs` / `RunLevelController.cs`** — 보스 처치 등으로 한 번에 여러 레벨을 뛸 때, 큐에 쌓인 보상 패널 전부가 "현재(최종) 레벨"을 읽어가 레벨2/3 전용 화면을 건너뛰던 버그. `PendingLevelUps`를 단순 카운터에서 `Queue<int>`(레벨업마다 도달 레벨을 직접 저장)로 교체.
- **`EnemyAI.cs`** — `Die()`가 `this.enabled = false`로 컴포넌트 자체를 꺼버려 `FixedUpdate` 상단의 자가복구 가드(도메인 리로드 디싱크 감지, 지난주 다른 적 3종엔 이미 적용됨)가 스켈레톤(가장 흔한 적 타입)에서만 죽은 코드였음. 컴포넌트를 끄지 않아도 동작은 동일해 그 줄만 제거.
- **`EnemyComboTagState.cs`** — 콤보 반응 발동 시 `NotifyCombatHit`을 반응 코드에서 또 호출해, 호출부의 동일 호출과 겹쳐 히트스탑/카메라 셰이크가 한 프레임에 두 번 재시작되던 중복 호출 제거.
- **`WaveBonusManager.cs`** — 첫 선택 화면에 더 긴 타이머(12초)를 주는 조건이 `clearedWaveContext<=2`로, 지난 세션에 첫 스킬 보장 레벨이 2→3으로 바뀐 걸 반영 안 해서 정작 늘려줘야 할 레벨3 화면이 기본 6초를 쓰던 버그. `<=3`으로 수정.
- **`StageManager.cs`** — `AddKill`이 `stageCleared`/`isTransitioning` 체크보다 먼저 XP를 적립해, 클리어 직후 지연 처치(DOT 틱 등)가 클리어 화면 위에 레벨업 패널을 띄울 수 있던 버그. 체크를 XP 적립보다 앞으로 재배치.
- **`RunInventoryState.cs`** — `UpdateSkillTierAt`이 등급이 안 오를 때(이미 최고 등급 재선택 등) `Changed` 이벤트를 안 쏴서, 실제 스킬 레벨은 매번 오르는데 인벤토리 HUD의 "· Lv.N" 표시만 갱신 안 되고 멈춰있던 버그. `Changed?.Invoke()`를 조건 밖으로 빼서 매번 발동하도록 수정.
- **`HudFontResolver.cs`** — 한글 OS 폰트 이름 목록이 `KoreanOsFontNames` 필드와 `TryCreateFromOsKoreanFonts()` 로컬 배열에 동일하게 중복 정의돼 있던 것을 하나로 통합(나중에 폰트 하나만 갱신하고 다른 쪽을 깜빡하면 TMP/레거시 UI 간 한글 깨짐이 다시 생길 수 있는 위험 제거).
- **종결(수정 안 함, no_change_needed)**: (1) 위 GameSceneRunBootstrap/EnemyAI 두 버그를 "값 추적 대신 조건에서 직접 유도" 패턴으로 통합하는 더 근본적인 리팩터 제안 — 이미 코드베이스에 확립된 각각의 관용구로 개별 수정했으므로 두 건만 묶는 추상화는 과한 설계로 판단. (2) `EnemyDamageBridge.ApplyDamage`의 `ComboTag` 인자가 오버로드 선택을 통한 옵트인이라 향후 신규 스킬이 기존 2/3인자 호출부를 그대로 복사하면 조용히 콤보 시스템에서 빠질 수 있다는 전방위 설계 관찰 — 현재 diff엔 그런 호출부가 없어 이번엔 보류.

**검증**: `assets-refresh` 후 `console-get-logs` 에러 0건, `tests-run`(EditMode) — 기존부터 실패하던 `PlayerAttackVfxTests.Attack_InstantiatesEffectPrefabAtSwingStart` 1건만 실패(이번 변경과 무관), 신규 회귀 없음.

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
