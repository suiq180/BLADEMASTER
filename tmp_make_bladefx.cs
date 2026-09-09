using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class MakeBladeArcFx
{
    public static object Main()
    {
        const string root = "Assets/effect";
        const string matPath = "Assets/effect/FX_BladeArcBlue_Mat.mat";
        const string prefabPath = "Assets/effect/FX_BladeArcBlue.prefab";

        if (!AssetDatabase.IsValidFolder(root))
            AssetDatabase.CreateFolder("Assets", "effect");

        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            mat.SetColor("_TintColor", new Color(0.22f, 0.95f, 1f, 1f));
            AssetDatabase.CreateAsset(mat, matPath);
        }

        GameObject rootGo = new GameObject("FX_BladeArcBlue");

        // Main wide slash arc
        var mainGo = new GameObject("MainArc");
        mainGo.transform.SetParent(rootGo.transform, false);
        var mainPs = mainGo.AddComponent<ParticleSystem>();
        var mainR = mainGo.GetComponent<ParticleSystemRenderer>();
        mainR.material = mat;
        mainR.renderMode = ParticleSystemRenderMode.Billboard;
        mainR.sortingOrder = 460;

        var m = mainPs.main;
        m.loop = false;
        m.duration = 0.32f;
        m.startLifetime = 0.26f;
        m.startSpeed = 0.2f;
        m.startSize = 1.9f;
        m.startRotation3D = true;
        m.startRotationX = 0f;
        m.startRotationY = 0f;
        m.startRotationZ = 0f;
        m.maxParticles = 60;
        m.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = mainPs.emission;
        em.enabled = true;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

        var sh = mainPs.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 6f;
        sh.radius = 0.28f;
        sh.arc = 260f;

        var col = mainPs.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] {
                new GradientColorKey(new Color(0.9f,1f,1f),0f),
                new GradientColorKey(new Color(0.18f,0.95f,1f),0.45f),
                new GradientColorKey(new Color(0.0f,0.55f,0.95f),1f)
            },
            new[] {
                new GradientAlphaKey(1f,0f),
                new GradientAlphaKey(0.85f,0.55f),
                new GradientAlphaKey(0f,1f)
            }
        );
        col.color = g;

        var sol = mainPs.sizeOverLifetime;
        sol.enabled = true;
        var sc = new AnimationCurve();
        sc.AddKey(0f, 0.3f);
        sc.AddKey(0.45f, 1.25f);
        sc.AddKey(1f, 0.85f);
        sol.size = new ParticleSystem.MinMaxCurve(1f, sc);

        var rol = mainPs.rotationOverLifetime;
        rol.enabled = true;
        rol.z = new ParticleSystem.MinMaxCurve(210f);

        // Ring sweep
        var ringGo = new GameObject("RingSweep");
        ringGo.transform.SetParent(rootGo.transform, false);
        var ringPs = ringGo.AddComponent<ParticleSystem>();
        var ringR = ringGo.GetComponent<ParticleSystemRenderer>();
        ringR.material = mat;
        ringR.renderMode = ParticleSystemRenderMode.Billboard;
        ringR.sortingOrder = 455;

        var rm = ringPs.main;
        rm.loop = false;
        rm.duration = 0.38f;
        rm.startLifetime = 0.32f;
        rm.startSpeed = 0f;
        rm.startSize = 2.6f;
        rm.maxParticles = 20;
        rm.simulationSpace = ParticleSystemSimulationSpace.World;

        var re = ringPs.emission;
        re.enabled = true;
        re.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

        var rs = ringPs.shape;
        rs.enabled = true;
        rs.shapeType = ParticleSystemShapeType.Circle;
        rs.radius = 0.2f;
        rs.arc = 360f;

        var rcol = ringPs.colorOverLifetime;
        rcol.enabled = true;
        Gradient rg = new Gradient();
        rg.SetKeys(
            new[] {
                new GradientColorKey(new Color(0.35f,1f,1f),0f),
                new GradientColorKey(new Color(0.1f,0.75f,1f),1f)
            },
            new[] {
                new GradientAlphaKey(0.9f,0f),
                new GradientAlphaKey(0f,1f)
            }
        );
        rcol.color = rg;

        // Core flash
        var flashGo = new GameObject("CoreFlash");
        flashGo.transform.SetParent(rootGo.transform, false);
        var flashPs = flashGo.AddComponent<ParticleSystem>();
        var flashR = flashGo.GetComponent<ParticleSystemRenderer>();
        flashR.material = mat;
        flashR.renderMode = ParticleSystemRenderMode.Billboard;
        flashR.sortingOrder = 470;

        var fm = flashPs.main;
        fm.loop = false;
        fm.duration = 0.15f;
        fm.startLifetime = 0.12f;
        fm.startSpeed = 0f;
        fm.startSize = 0.8f;
        fm.maxParticles = 8;

        var fe = flashPs.emission;
        fe.enabled = true;
        fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });

        var fs = flashPs.shape;
        fs.enabled = true;
        fs.shapeType = ParticleSystemShapeType.Circle;
        fs.radius = 0.05f;

        var fcol = flashPs.colorOverLifetime;
        fcol.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(
            new[] {
                new GradientColorKey(Color.white,0f),
                new GradientColorKey(new Color(0.35f,0.95f,1f),1f)
            },
            new[] {
                new GradientAlphaKey(1f,0f),
                new GradientAlphaKey(0f,1f)
            }
        );
        fcol.color = fg;

        // Save prefab
        var prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
        Object.DestroyImmediate(rootGo);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return prefab != null ? "Created FX_BladeArcBlue prefab." : "Failed to create prefab.";
    }
}
