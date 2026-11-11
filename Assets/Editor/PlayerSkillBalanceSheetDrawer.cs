#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(PlayerSkillBalanceSheet))]
public class PlayerSkillBalanceSheetDrawer : PropertyDrawer
{
    static float Line => EditorGUIUtility.singleLineHeight;
    static float Sp => EditorGUIUtility.standardVerticalSpacing;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float h = Line;
        if (!property.isExpanded)
            return h;
        h += Sp;
        h += SectionBlockH(property, "crossSlash", CrossSlashFields);
        h += Sp;
        h += SectionBlockH(property, "bladeBolt", BladeBoltFields);
        h += Sp;
        h += SectionBlockH(property, "slashDash", SlashDashFields);
        h += Sp;
        h += SectionBlockH(property, "bladeStorm", BladeStormFields);
        return h;
    }

    static float SectionBlockH(SerializedProperty root, string rel, (string field, string ko)[] fields)
    {
        var sec = root.FindPropertyRelative(rel);
        if (sec == null)
            return 0f;
        float h = Line;
        if (!sec.isExpanded)
            return h;
        h += Sp;
        foreach (var (field, _) in fields)
        {
            var p = sec.FindPropertyRelative(field);
            if (p == null) continue;
            h += EditorGUI.GetPropertyHeight(p, true) + Sp;
        }
        return h - Sp;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float y = position.y;
        float x = position.x;
        float w = position.width;

        var foldRect = new Rect(x, y, w, Line);
        property.isExpanded = EditorGUI.Foldout(foldRect, property.isExpanded, "스킬 밸런스 시트", true);
        y += Line + Sp;

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            y = DrawSection(property, "crossSlash", "Q — 교차 베기", CrossSlashFields, x, y, w);
            y += Sp;
            y = DrawSection(property, "bladeBolt", "W — 원거리 검기", BladeBoltFields, x, y, w);
            y += Sp;
            y = DrawSection(property, "slashDash", "E — 슬래시 대시", SlashDashFields, x, y, w);
            y += Sp;
            y = DrawSection(property, "bladeStorm", "R — 검기난무", BladeStormFields, x, y, w);
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    static float DrawSection(SerializedProperty root, string rel, string foldTitle, (string field, string ko)[] fields, float x, float y, float w)
    {
        var sec = root.FindPropertyRelative(rel);
        if (sec == null)
            return y;

        var foldH = Line;
        sec.isExpanded = EditorGUI.Foldout(new Rect(x, y, w, foldH), sec.isExpanded, foldTitle, true);
        y += foldH + Sp;

        if (!sec.isExpanded)
            return y;

        EditorGUI.indentLevel++;
        foreach (var (field, ko) in fields)
        {
            var p = sec.FindPropertyRelative(field);
            if (p == null) continue;
            float h = EditorGUI.GetPropertyHeight(p, true);
            EditorGUI.PropertyField(new Rect(x, y, w, h), p, new GUIContent(ko, p.tooltip), true);
            y += h + Sp;
        }
        EditorGUI.indentLevel--;

        return y;
    }

    // 2026-11-04 전투밸런스: 스킬 데미지는 공격력 × 계수(Resources/BM/CombatBalanceConfig)로 계산 — 아래 데미지 칸은 안 씀
    const string DamageNote = "(미사용) 데미지 — 계수는 CombatBalanceConfig";

    static readonly (string field, string ko)[] CrossSlashFields =
    {
        ("baseDamage", DamageNote),
        ("forwardReach", "전방 판정 거리"),
        ("crossHalfWidth", "십자 가로 반폭"),
        ("verticalHalfHeight", "십자 세로 반높이"),
        ("damageAxisCount", "피해 판정 축 개수"),
        ("cooldown", "재사용 대기(초)"),
        ("staminaCost", "스태미나 소모"),
    };

    static readonly (string field, string ko)[] BladeBoltFields =
    {
        ("damage", DamageNote),
        ("boltHitRadius", "명중 반경"),
        ("boltSpeed", "비행 속도"),
        ("boltLifetime", "최대 비행 시간(초)"),
        ("boltMaxRange", "최대 비행 거리"),
        ("cooldown", "재사용 대기(초)"),
        ("staminaCost", "스태미나 소모"),
    };

    static readonly (string field, string ko)[] SlashDashFields =
    {
        ("damage", DamageNote),
        ("sweepRadius", "스윕 반경"),
        ("sweepForwardOffset", "전방 중심 오프셋"),
        ("slideDuration", "슬라이드 지속(초)"),
        ("slideSpeed", "슬라이드 속도"),
        ("sweepDamageEveryNFixedFrames", "피해 판정 주기(N프레임)"),
        ("cooldown", "재사용 대기(초)"),
        ("staminaCost", "스태미나 소모"),
    };

    static readonly (string field, string ko)[] BladeStormFields =
    {
        ("damage", DamageNote),
        ("range", "R 검기난무 반경"),
        ("cooldown", "(미사용) R 쿨 — CombatBalanceConfig.rCooldown"),
        ("stormHitTicks", "타격 횟수"),
    };
}
#endif
