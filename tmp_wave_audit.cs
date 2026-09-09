using System;
using System.Reflection;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WaveAuditTool
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity");
        var sm = UnityEngine.Object.FindFirstObjectByType<StageManager>();
        if (sm == null) return "StageManager not found";

        var m = typeof(StageManager).GetMethod("ApplyRequestedWavePreset", BindingFlags.Instance | BindingFlags.NonPublic);
        if (m != null) m.Invoke(sm, null);

        var stages = sm.stages;
        if (stages == null) return "stages null";

        for (int i = 0; i < stages.Length; i++)
        {
            var st = stages[i];
            int sum = 0;
            var spObj = st.spawner;
            if (spObj != null)
            {
                var sp = spObj.GetComponent<MonsterSpawner>();
                if (sp != null && sp.spawnList != null)
                {
                    for (int j = 0; j < sp.spawnList.Count; j++)
                        sum += Mathf.Max(0, sp.spawnList[j].maxCount);
                }
            }

            sb.AppendLine($"Wave {i+1}: requiredKills={st.requiredKills}, spawnTotal={sum}, match={(st.requiredKills==sum)}");
        }

        Debug.Log("[WaveAudit]\n" + sb.ToString());
        return sb.ToString();
    }
}
