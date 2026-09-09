#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// <c>InspectorName</c>이 일부 중첩 필드에 적용되지 않을 때를 대비해
/// <see cref="PlayerController"/>의 스킬 밸런스·기즈모 행만 한글 라벨로 표시합니다.
/// </summary>
[CustomEditor(typeof(PlayerController))]
public class PlayerControllerEditor : Editor
{
    static readonly GUIContent SkillBalanceLabel = new GUIContent("스킬 밸런스 시트");
    static readonly GUIContent GizmoLabel = new GUIContent("씬 뷰 스킬 범위 기즈모");

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty prop = serializedObject.GetIterator();
        bool enterChildren = true;
        while (prop.NextVisible(enterChildren))
        {
            enterChildren = false;

            if (prop.name == "m_Script")
            {
                EditorGUILayout.PropertyField(prop, true);
                continue;
            }

            if (prop.propertyPath.StartsWith("skillBalance."))
                continue;

            if (prop.propertyPath == "skillBalance")
            {
                EditorGUILayout.PropertyField(prop, SkillBalanceLabel, true);
                continue;
            }

            if (prop.propertyPath == "drawSkillRangeGizmos")
            {
                EditorGUILayout.PropertyField(prop, GizmoLabel);
                continue;
            }

            EditorGUILayout.PropertyField(prop, true);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
#endif
