# BLADEMASTER 출시 계획서 v2

> **작성 갱신: 2026-08-30** · 기존 `BLADEMASTER_출시계획서.docx`(2025-07 작성, 3D 액션RPG, 목표 2026-01)를
> 현재 프로젝트 상태와 실플레이 테스트 결과에 맞춰 재산정한 버전.

---

## 0. 기본 정보 (정정)

| 항목 | 기존 문서 | 실제 / 갱신 |
|---|---|---|
| 장르 | 3D 액션 RPG | **2D 횡스크롤 액션 / 로그라이트** (웨이브형) |
| 플랫폼 | PC (Steam) | PC (Steam) — 유지 |
| 엔진 | — | Unity 6000.4.9f1 (URP 2D) |
| 목표 출시일 | 2026년 1월 | **2026년 11월 중순** |
| 남은 기간 | — | 약 11주 (2026-08-30 기준) |
| 빌드 타깃 | — | StandaloneWindows64 |

**제품 식별자 (2026-08-30 수정 완료):**
- productName: `1vsALL` → **`BLADEMASTER`**
- companyName: `DefaultCompany` → **`Seo Donggeon`** *(팀명/닉으로 교체 가능 — 스토어·실행파일 노출)*
- bundleVersion: `1.0` → **`0.9.0`**

---

## 1. 2026-08-30 플레이 테스트 결과 요약

에디터 Play 모드에서 웨이브 1~2 진행, 전투, 3택 보너스, 보스 웨이브, 게임오버까지 실검증.
**컴파일 에러 0, 런타임 예외 0.** 단, 완주를 막는 블로커 2건이 있었고 **당일 수정 완료**.

### 수정 완료 ✅ (2026-08-30)

| ID | 증상 | 조치 |
|---|---|---|
| B1 | 마지막 보스 웨이브에 보스가 안 나옴 → 소프트락/가짜 승리 | `StageManager.CacheSceneBoss()`가 비활성 `Boss`도 찾도록 `Resources.FindObjectsOfTypeAll<BossAI>` 폴백 추가. 검증: 보스 웨이브에서 `BossAI(Boss) active=True` 확인 |
| B2 | 플레이어 사망 시 아무 일도 안 일어남 (게임오버·재시작 없음) | `GameOverScreen.cs`(런타임 오버레이) 신규 + `PlayerController.Die()`에 폴백 연결. 검증: 사망 시 "GAME OVER" + 타이틀 복귀 안내, `timeScale=0` 확인 |
| M2 | PlayerSettings 전부 placeholder | 위 0번 항목대로 수정 |

### 미해결 — Phase 1에서 처리

| ID | 우선 | 내용 | 상태 |
|---|---|---|---|
| M1 | 높음 | `GameScene`의 오프스크린(y≈37) 스켈레톤이 **스폰 템플릿**으로 재사용됨(삭제 불가). Wave 1 처치 카운터 오버슈트(`처치 12/10`) | ✅ **완료(2026-08-31)** — `StageManager.Awake()` `QuarantineOffscreenTemplates()`, Play 검증 `10/10` |
| M3 | 중 | HUD의 `F9 보스(테스트)` 안내 → F9 핸들러 | ✅ 구현 완료(2026-08-30, `StageManager.JumpToBossWave`). 실기기 키 입력 테스트만 남음 |
| M4 | 중 | 웨이브 3택 보너스 패널이 `OnGUI()`(IMGUI) → 정식 캔버스 UI | ✅ **완료(2026-08-31)** — M4/M4b 런타임 uGUI 전면 교체, Play 검증 |
| S1 | 낮 | 플레이어 오브젝트 이름 오타 `Payer` | ✅ 확인(2026-08-31) — 현행 `GameScene`엔 없음, `Assets/_Recovery/*.unity` 백업에만 잔존(무해) |
| S2 | 낮 | `GameOverManager.cs` 주석 mojibake | ✅ **완료(2026-08-31)** — 한국어 주석 UTF-8 재작성 |
| S3 | 낮 | 화면 가로지르는 대각 광선 줄기 과함 — 아트 리뷰 | ⬜ 아트 리소스 필요(4~5주차 아트 패스) |
| S4 | 낮 | 어두운 배경에서 캐릭터 실루엣 가독성 | ⬜ 아트 리소스 필요(4~5주차 아트 패스) |
| S5 | 결정 | `runInBackground` 꺼짐 — 빌드 정책 | ✅ **결정(2026-08-31): OFF 유지**. `ProjectSettings.asset` `runInBackground: 0` 이미 그대로 → 변경 없음. alt-tab 시 일시정지·CPU 절약(장르 표준) |
| S6 | 낮 | 웨이브 3택 자동선택 대기 10초 → 단축 | ✅ **완료(2026-08-31)** — `WaveBonusManager.autoPickSeconds` 10 → 6, Play 검증(기본값 6 확인) |
| W1 | 낮 | `CS0618` 사용중단 API 경고 다수 | ✅ **완료(2026-08-31)** — 아래 참고 |

---

## 2. 11주 로드맵 (목표 2026-11-14 전후 출시)

| 주차 | 기간 | 핵심 목표 | 산출물 |
|---|---|---|---|
| **1** | 08/30 ~ 09/06 | ✅B1·B2 수정 완료 / M1 처리 / **처음→보스→클리어·게임오버 완주 1회 검증** / **Steam Direct $100 결제 + 앱 생성(30일 대기 시작)** | 완주 가능 빌드 v0.9 |
| **2~3** | 09/07 ~ 09/20 | BUG_LIST 잔여 + M4(보너스 패널 정식 UI) / 튜토리얼·온보딩 마무리 / 밸런스 1패스(연속 3판 기준) / W1 경고 정리 | 내부 빌드 v0.92 |
| **4~5** | 09/21 ~ 10/04 | 아트·연출 패스(S3·S4, 포스트프로세싱 최종) / 사운드 점검 / 옵션 메뉴(해상도·볼륨·조작 안내) / 세이브 안정화 | 빌드 v0.95 |
| **6~7** | 10/05 ~ 10/18 | **Steam 스토어 페이지**: 캡슐 아트, 스크린샷 5+, 60~90초 트레일러, 설명, 태그, 시스템 요구사항 → 심사 제출 → Coming Soon + 위시리스트 오픈 / 외부 플레이테스트 | 스토어 페이지 라이브 |
| **8~9** | 10/19 ~ 11/01 | 로컬라이제이션(한/영) / Steam 도전과제·클라우드 저장(선택) / **RC 빌드 업로드 → 빌드 심사 요청** / 트레일러 공개·스트리머 키 배포 | 빌드 v1.0 RC |
| **10~11** | 11/02 ~ 11/14 | 출시일 확정 / **정식 출시** / Day-1 패치 대기 / 48시간 모니터링 / 리뷰·커뮤니티 대응 | Steam v1.0 |

### Steam 관련 하드 제약 (놓치면 일정 붕괴)

- **첫 앱 30일 규칙**: Steam Direct 수수료($100) 결제 후 30일이 지나야 출시 가능 → **9월 안에 결제 필수**.
- **스토어 페이지 2주 규칙**: 페이지가 출시 최소 2주 전에는 공개돼 있어야 함 → 늦어도 10월 말 공개.
- **빌드 심사**: Valve 빌드 리뷰 수 영업일 소요 → RC를 11월 첫째 주까지.

---

## 3. KPI (기존 유지, 시점만 갱신)

| 지표 | 목표 | 측정 시점 |
|---|---|---|
| Steam 위시리스트 | 2,000+ | 출시 당일 |
| 첫 주 판매량 | 500장+ | 출시 후 7일 |
| Steam 리뷰 평점 | 긍정 80%+ | 출시 후 30일 |
| 평균 플레이 시간 | 3시간+ | 출시 후 30일 |
| 리뷰 수 | 50+ | 출시 후 30일 |

## 4. 예산 (기존 유지)

| 항목 | 예상 | 비고 |
|---|---|---|
| Steam 등록비 | $100 | 1회, 앱당 |
| 트레일러 | 자체/외주 | 영상 편집 포함 |
| 사운드/음악 | 라이선스 | 효과음 + BGM (일부 확보됨) |
| 마케팅 | 별도 책정 | SNS 광고 등 |
| QA | 무료 | 베타 테스터 모집 |

## 5. 리스크

| 리스크 | 가능성 | 영향 | 대응 |
|---|---|---|---|
| 11주 일정 압박 | 높음 | 높음 | Phase별 버퍼 반영, 로컬라이제이션·도전과제는 출시 후로 이월 가능 |
| Steam 30일 대기 초과 | 중 | 높음 | **9월 1주 내 결제**를 최우선 태스크로 고정 |
| 보스/엔드게임 콘텐츠 얕음 | 중 | 중 | 보스 1종으로 출시, 패턴·2페이즈는 Day-1~2 패치 |
| 아트 리소스 추가분 필요 | 중 | 중 | 무료/구매 에셋 우선, 신규 제작 최소화 |

---

## 6. 이번 세션 변경 파일 (2026-08-30)

- `Assets/Scripts/StageManager.cs` — `CacheSceneBoss()` 비활성 Boss 폴백, `Update()`에 F9 → `JumpToBossWave()` 추가
- `Assets/Scripts/GameOverScreen.cs` — **신규**, 런타임 게임오버 오버레이
- `Assets/Scripts/PlayerController.cs` — `Die()`에서 `gameOverManager` 없을 때 `GameOverScreen.Show()` 폴백
- `ProjectSettings/ProjectSettings.asset` — productName/companyName/bundleVersion

*컴파일 성공, 런타임 예외 없음, 보스·게임오버 동작 재검증 완료.*

---

## 7. 2026-08-31 세션 — 2~3주차 항목 (W1 경고 정리 / S1·S2·S6 / 온보딩)

### W1 — CS0618 사용중단 API 경고 전부 제거

Unity 6000.4.9f1 기준 대체 API로 일괄 교체. 전부 동작 동등(구 API와 시맨틱 동일).

| 사용중단 | 대체 | 적용 파일 |
|---|---|---|
| `FindObjectsByType<T>(FindObjectsSortMode.None)` / `(FindObjectsInactive.X, FindObjectsSortMode.None)` | `FindObjectsByType<T>()` / `(FindObjectsInactive.X)` | StageManager, CampaignSpawnTemplates, MonsterSpawner, GameHudRoot |
| `FindFirstObjectByType<T>()` / `(FindObjectsInactive.X)` | `FindAnyObjectByType<T>()` / `(FindObjectsInactive.X)` | GameHudRoot, WaveKillHudBootstrap, WaveBonusManager, RunInventoryManager, StageSelectController, HudCanvasRuntimeBootstrap, GameSceneRunBootstrap, AudioManager |
| `Object.FindObjectOfType<T>()` | `FindAnyObjectByType<T>()` | Editor/SkillTestEntrySceneWizard |
| `TMP_Text.enableWordWrapping = b` | `textWrappingMode = b ? Normal : NoWrap` | GameHudRoot, WaveKillHudBootstrap, WaveBonusManager, RunInventoryManager, StageSelectController |
| `Physics2D.OverlapCircleNonAlloc / OverlapBoxNonAlloc(…, Collider2D[], layerMask)` | 신규 `OverlapQuery2D.Circle / .Box` 헬퍼 → `Physics2D.OverlapCircle/OverlapBox(ContactFilter2D, Collider2D[])` | PlayerController, BladeBoltProjectile, PlayerCrossSlashSkill, PlayerDualSkillsGH, PlayerSlashDashSkill |
| `Object.GetInstanceID()` (히트 중복 제거 키) | `HashSet<Object>` 참조 dedup | PlayerDualSkillsGH ×6 |

- **신규 파일**: `Assets/Scripts/OverlapQuery2D.cs` — ContactFilter2D 구성 상용구를 한 곳에. `useTriggers = Physics2D.queriesHitTriggers`로 구 NonAlloc의 트리거 동작 보존.
- **검증**: `scriptCompilationFailed=False`, 경고 0. Play 모드에서 `PlayerController.PerformAttack` 리플렉션 호출 → 근접 스켈레톤에 데미지 적용 확인(오버랩 쿼리 정상).

### S1·S2·S6

- **S1** `Payer` 오타: 현행 `GameScene`엔 없음. `Assets/_Recovery/*.unity` 백업 씬에만 잔존(빌드 무관, 무해).
- **S2** `GameOverManager.cs` mojibake: 깨진 한국어 주석 3줄 UTF-8로 재작성. (이 컴포넌트는 씬 미배치 — B2에서 `GameOverScreen.cs`로 대체됨. 잔여 파일 정리 차원.)
- **S6** 3택 자동선택: `WaveBonusManager.autoPickSeconds` `10f` → `6f` (런타임 생성 컴포넌트라 코드 기본값이 유효, Play에서 `= 6` 확인).

### 온보딩 (튜토리얼·온보딩 마무리 — 1차)

- `GameHudRoot`: **최초 실행 시 조작키 패널(F3) 자동 표시**. `PlayerPrefs`에 `BM_UI_GameHudControls` 키가 없으면 `1`로 세팅·저장 후 표시 → 이후엔 플레이어가 F3로 조정한 값을 따름. (기존엔 기본 숨김이라 신규 플레이어가 조작을 모른 채 시작)
- 별도 전용 튜토리얼(연습용 더미·단계별 안내)은 미구현 — 필요 시 후속.

### S5 (결정 완료)

`runInBackground` **OFF 유지로 결정**(2026-08-31). `ProjectSettings.asset`이 이미 `runInBackground: 0` → 변경 없음. alt-tab 시 일시정지·CPU 절약(싱글플레이 액션 로그라이트 표준).

### 변경 파일

`StageManager.cs`, `CampaignSpawnTemplates.cs`, `MonsterSpawner.cs`, `GameHudRoot.cs`, `WaveKillHudBootstrap.cs`,
`WaveBonusManager.cs`, `RunInventoryManager.cs`, `StageSelectController.cs`, `HudCanvasRuntimeBootstrap.cs`,
`GameSceneRunBootstrap.cs`, `AudioManager.cs`, `PlayerController.cs`, `BladeBoltProjectile.cs`,
`PlayerCrossSlashSkill.cs`, `PlayerDualSkillsGH.cs`, `PlayerSlashDashSkill.cs`, `GameOverManager.cs`,
`Editor/SkillTestEntrySceneWizard.cs`, **신규** `OverlapQuery2D.cs`.

*컴파일 성공, 경고 0, 근접 공격 오버랩 Play 검증 완료.*
