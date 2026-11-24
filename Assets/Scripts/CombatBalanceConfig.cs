using UnityEngine;

/// 전투 밸런스 상수 한 곳(전투밸런스 기획서 §2~7, §9). 에셋: Resources/BM/CombatBalanceConfig.
/// 튜닝은 코드 수정 없이 이 파일만 고친다. 기본값은 기획서의 "시작값".
/// 2026-11-04 단계 3: 파일만 만들고, 지금 코드가 읽는 값은 공식(방어 상수·편차)뿐이다.
/// 나머지(플레이어·스킬·스탯·몹·보스·XP)는 단계 4에서 하나씩 이 값을 쓰도록 바꾼다.
[CreateAssetMenu(fileName = "CombatBalanceConfig", menuName = "BladeMaster/Combat Balance Config")]
public class CombatBalanceConfig : ScriptableObject
{
    const string ResourcePath = "BM/CombatBalanceConfig";
    static CombatBalanceConfig cached;

    /// 설정 에셋. 없으면 기본값 인스턴스(기획서 시작값)를 쓴다.
    public static CombatBalanceConfig Active
    {
        get
        {
            if (cached != null) return cached;
            cached = Resources.Load<CombatBalanceConfig>(ResourcePath);
            if (cached == null) cached = CreateInstance<CombatBalanceConfig>();
            return cached;
        }
    }

    [System.Serializable]
    public class Formula
    {
        [Tooltip("방어감소율 = DEF / (DEF + 이 값). 100이면 DEF 10 → 9%, 50 → 33%, 100 → 50%")]
        public float defenseConstant = 100f;
        [Tooltip("피해 편차 ±(0.05 = ±5%). 데미지 숫자가 단조롭지 않게")]
        public float variance = 0.05f;
        [Tooltip("편차 사용. 밸런스 측정(F6 DPS 측정기) 때는 측정기 버튼으로 끈다(에셋은 그대로)")]
        public bool varianceEnabled = true;
    }

    [System.Serializable]
    public class PlayerBase
    {
        public int maxHealth = 140;
        public int maxHealthPerLevel = 5;
        public int attack = 20;
        public int attackPerLevel = 1;
        [Range(0f, 1f)] public float critChance = 0.05f;
        [Tooltip("치명 피해 배율(1.5 = 150%)")]
        public float critDamage = 1.5f;
        [Range(0f, 1f)] public float defensePenetration = 0f;
        [Tooltip("물약 회복 = 최대 체력 × 이 값")]
        [Range(0f, 1f)] public float potionHealPercent = 0.30f;
        public float potionCooldown = 10f;
        [Tooltip("웨이브 클리어 회복 = 최대 체력 × 이 값(기존 풀피)")]
        [Range(0f, 1f)] public float waveClearHealPercent = 0.25f;   // §7.2: 35% → 25%
    }

    [System.Serializable]
    public class Skills
    {
        [Tooltip("등급배율 일반·고급·에픽·전설(모든 스킬 공통)")]
        public float[] tierMultiplier = { 1.00f, 1.15f, 1.35f, 1.60f };
        [Tooltip("레벨배율 = 1 + 이 값 × (Lv − 1)")]
        public float levelBonusPerLevel = 0.08f;
        [Tooltip("계수 = ATK 대비 배율(1 = 100%)")]
        public float basicCoef = 1.0f;
        [Tooltip("Q 축당 계수(2축)")]
        public float qCoef = 2.4f;
        public float wCoef = 2.5f;   // 2026-11-25 플레이 피드백 "Lv12쯤부터 W 한 방에 몹이 다 죽음": 3.0 → 2.5
        [Tooltip("E 1타당 계수. 에픽부터 중간 추가 베기로 대상당 2회")]
        public float eCoef = 3.2f;
        [Tooltip("R 틱당 계수(5틱)")]
        public float rCoef = 0.9f;
        public float rCooldown = 5f;
    }

    [System.Serializable]
    public class Stats
    {
        [Header("치명 확률")] public float critChancePerStack = 0.05f; public float critChanceCap = 0.80f; public int critChanceUnlockLevel = 3;
        [Header("치명 피해")] public float critDamagePerStack = 0.20f; public int critDamageUnlockLevel = 3;
        [Header("방어 관통")] public float penetrationPerStack = 0.08f; public float penetrationCap = 0.64f; public int penetrationUnlockLevel = 4;
        [Header("공격력")] public int attackPerStack = 3;
        [Header("받는 피해 감소(곱연산 0.95^n)")] public float damageTakenMultPerStack = 0.95f;
        [Header("피해 흡수")] public int absorbPerStack = 3; [Range(0f, 1f)] public float absorbMinDamagePercent = 0.25f;
        [Header("공격 속도")] public float attackSpeedPerStack = 5f; public float attackSpeedCap = 60f;
        [Header("이동 속도")] public float moveSpeedPerStack = 5f; public float moveSpeedCap = 40f;
        [Header("스태미나 소모(곱연산 0.9^n)")] public float staminaCostMultPerStack = 0.9f;
        [Header("인벤토리 칸 +1(칸을 차지하지 않음, 런 단위)")]
        [Tooltip("최대 칸 수(기본 5칸 포함). 코드 최대치 RunInventoryState.MaxSlotCount(8)를 넘으면 8로 잘림")]
        public int inventorySlotCap = 7; public int inventorySlotUnlockLevel = 4;
        [Header("3택 가중치")] public int weightAttack = 3; public int weightSurvival = 2; public int weightUtility = 1;
    }

    [System.Serializable]
    public class MonsterStat
    {
        public string id;
        public int health, attack, defense, xp;
        public MonsterStat(string id, int health, int attack, int defense, int xp)
        { this.id = id; this.health = health; this.attack = attack; this.defense = defense; this.xp = xp; }
    }

    [System.Serializable]
    public class EliteRule
    {
        public float healthMult, attackMult, scaleMult;
        public int defenseAdd;
        [Tooltip("XP 배율. fixedXp가 0보다 크면 그 값을 고정으로 씀")]
        public float xpMult;
        public int fixedXp;
        public EliteRule(float hp, float atk, int def, float xp, int fixedXp, float scale)
        { healthMult = hp; attackMult = atk; defenseAdd = def; xpMult = xp; this.fixedXp = fixedXp; scaleMult = scale; }
    }

    [System.Serializable]
    public class Scaling
    {
        [Tooltip("웨이브배율 HP = 1 + 이 값 × (w − 1)")] public float healthPerWave = 0.06f;
        [Tooltip("웨이브배율 공격 = 1 + 이 값 × (w − 1)")] public float attackPerWave = 0.08f;   // 2026-11-23: 0.06 → 0.08 (웨이브 끝 HP 평균 79%, 너무 쉬움)
        [Tooltip("웨이브배율 XP = 1 + 이 값 × (w − 1) (§7.2)")] public float xpPerWave = 0.08f;
        [Tooltip("스테이지 1·2·3")] public float[] stageHealth = { 1.0f, 1.55f, 2.15f };   // 2026-11-25: 1.4/1.9 → 1.55/2.15(같은 피드백)
        public float[] stageAttack = { 1.0f, 1.25f, 1.5f };
        public int[] stageDefense = { 0, 10, 20 };
        public float[] stageXp = { 1.0f, 1.5f, 1.8f };   // 2026-11-23: 1.6/2.3 → 1.5/1.8 (개구리 실제 XP 반영, 맵당 레벨업 10번)
    }

    [System.Serializable]
    public class BossStat
    {
        public string name;
        public int health, attackA, attackB, defense, xp;
        public Vector2 targetKillSeconds;
        public BossStat(string name, int hp, int a, int b, int def, int xp, Vector2 target)
        { this.name = name; health = hp; attackA = a; attackB = b; defense = def; this.xp = xp; targetKillSeconds = target; }
    }

    [System.Serializable]
    public class XpCurve
    {
        [Tooltip("필요 XP = base × L^exponent. 몹 수를 바꾸면 base도 같은 비율로(§7.2)")] public int baseXp = 36;
        public float exponent = 0.8f;
    }

    [System.Serializable]
    public class Spawning
    {
        [Tooltip("웨이브 표 마릿수 × 이 값(반올림). §7.2: 맵당 5분 → 6~8분")] public float countMultiplier = 1.3f;
        [Tooltip("이 웨이브부터 동시 최대 마릿수 +concurrentBonus(웨이브당 한 번, 가장 많은 항목에)")] public int concurrentBonusFromWave = 4;
        public int concurrentBonus = 1;
        [Tooltip("항목당 동시 최대 마릿수 상한")] public int concurrentCap = 6;
    }

    /// 보완목록 FX-1: 플레이어 타격으로 적이 밀리는 거리(유닛). 출혈·콤보 반응은 밀지 않음.
    [System.Serializable]
    public class Knockback
    {
        public float basic = 0.3f;
        [Tooltip("Q·W·E 스킬")] public float skill = 0.6f;
        [Tooltip("R은 5틱이라 틱당 작게")] public float rPerTick = 0.12f;
        [Tooltip("밀리는 데 걸리는 시간(초)")] public float duration = 0.1f;
        [Header("저항 배율")]
        public float elite = 0.5f;
        [Tooltip("공중 적(플라잉아이)")] public float flying = 0.5f;
        [Tooltip("버섯 괴물(보완목록 §4.1 넉백 저항 50%)")] public float mushroom = 0.5f;
        // 보스는 항상 0(밀리지 않음)
    }

    /// 저스트 회피(저스트회피 기획서 2026-11-24 §6). 대시 직후 이 시간 안에 타격·투사체가 닿으면 성공.
    [System.Serializable]
    public class JustDodge
    {
        [Tooltip("저스트 구간(초, 보통). 대시를 누른 순간부터")] public float windowSeconds = 0.12f;   // 2026-11-24 플레이 피드백 "너무 어려움": 0.10 → 0.12
        [Tooltip("저스트 구간(초, 넉넉). 설정 메뉴 '넉넉' 또는 부스 모드")] public float windowSecondsEasy = 0.15f;
        [Tooltip("성공 시 스태미나 환급(대시 비용 22보다 크게)")] public float staminaRefund = 30f;
        [Tooltip("성공 시 대시 쿨타임 초기화(연타 대응)")] public bool resetDashCooldown = true;
        [Tooltip("성공 후 무적(초). 피격 무적 0.35보다 짧게")] public float postInvulnSeconds = 0.30f;
        [Tooltip("슬로모션 시간 속도")] public float slowScale = 0.3f;
        [Tooltip("슬로모션 길이(실시간 초)")] public float slowSeconds = 0.12f;
        [Tooltip("성공한 대시는 성공 후 무적 동안 적 몸을 통과")] public bool passThroughEnemies = true;
    }

    public JustDodge justDodge = new JustDodge();
    public Formula formula = new Formula();
    public PlayerBase player = new PlayerBase();
    public Skills skills = new Skills();
    public Stats stats = new Stats();
    [Tooltip("스테이지 1·웨이브 1 기본값(배율 적용 전)")]
    public MonsterStat[] monsters =
    {
        new MonsterStat("Skeleton", 50, 10, 10, 8),
        new MonsterStat("FlyingEye", 35, 9, 0, 9),
        new MonsterStat("Goblin", 60, 14, 20, 11),
        new MonsterStat("Ranged", 45, 8, 5, 11),
        new MonsterStat("Mushroom", 80, 14, 35, 14),   // 버섯 괴물(돌진 18은 보완목록 §4.1 구현 때 버섯 전용으로)
        // 개구리 부족(맵별 몬스터·보스 기획서 §5)
        new MonsterStat("FrogGrunt", 70, 12, 30, 12),     // 방패병: 정면 막기 −70%
        new MonsterStat("FrogGuardian", 60, 15, 15, 12),  // 창병: 사거리 2.0
        new MonsterStat("FrogPotion", 40, 10, 5, 12),     // 투척병: 물약 + 독 장판(초당 공격 × 0.4)
    };
    public EliteRule elite = new EliteRule(1.6f, 1.2f, 15, 2f, 0, 1.12f);
    public EliteRule crimson = new EliteRule(2.2f, 1.35f, 30, 1f, 30, 1.2f);
    public Scaling scaling = new Scaling();
    public Spawning spawning = new Spawning();
    [Tooltip("스테이지 배율이 이미 들어간 최종값(다시 곱하지 않음)")]
    // 2026-11-23: 맵 2·3 보스 HP 4500/6500 → 5200/7500(추정 처치 시간이 목표보다 짧음), XP 280/380 → 480/550(보스 웨이브 레벨업 0번 방지)
    public BossStat[] bosses =
    {
        new BossStat("강령술사", 2800, 16, 32, 50, 200, new Vector2(60, 80)),
        new BossStat("그림자 마법사", 5200, 22, 40, 60, 480, new Vector2(70, 90)),
        new BossStat("대악마", 7500, 36, 30, 80, 550, new Vector2(80, 110)),
    };
    public XpCurve xp = new XpCurve();
    public Knockback knockback = new Knockback();
}
