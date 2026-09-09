using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AddIsSkillTriggerTool
{
    public static void Run()
    {
        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogWarning("[DualSkillFix] Player object not found.");
            return;
        }

        var animator = player.GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogWarning("[DualSkillFix] Animator not found on Player.");
            return;
        }

        var controller = animator.runtimeAnimatorController as AnimatorController;
        if (controller == null)
        {
            Debug.LogWarning("[DualSkillFix] Runtime controller is not an AnimatorController asset.");
            return;
        }

        foreach (var p in controller.parameters)
        {
            if (p.name == "isSkill" && p.type == AnimatorControllerParameterType.Trigger)
            {
                Debug.Log("[DualSkillFix] isSkill trigger already exists.");
                return;
            }
        }

        controller.AddParameter("isSkill", AnimatorControllerParameterType.Trigger);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[DualSkillFix] Added isSkill trigger to animator controller.");
    }
}
