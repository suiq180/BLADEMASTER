using UnityEngine;

/// <summary>
/// 검기 투사체에 얹는 "에너지 궤적": 월드 공간 파티클(Additive) + 짧은 TrailRenderer.
/// 인스펙터 숫자로 밀도·색을 같이 튜닝하면 됩니다.
/// </summary>
[DisallowMultipleComponent]
public class BladeBoltEnergyVfx : MonoBehaviour
{
    [Header("Particle trail")]
    [Tooltip("파티클 시뮬레이션을 끄면 스프라이트 검기만 남습니다.")]
    public bool enableParticles = true;
    [Min(0f)] public float emissionPerSecond = 44f;
    [Min(0.02f)] public float particleLife = 0.16f;
    [Min(0.01f)] public float particleSize = 0.2f;
    [Tooltip("전진 방향 반대로 밀 속도 크기(로컬 X-). 숫자가 클수록 꼬리가 길어집니다.")]
    [Min(0.1f)] public float driftBackSpeed = 3.2f;
    [Tooltip("발사 직후 한 번에 터지는 알갱이 수.")]
    public int startBurstCount = 14;

    [Header("Ribbon trail")]
    public bool enableRibbon = true;
    [Min(0.02f)] public float ribbonTime = 0.12f;
    [Min(0.005f)] public float ribbonStartWidth = 0.24f;
    [Min(0f)] public float ribbonEndWidth = 0.04f;
    public Gradient ribbonGradient;

    [Header("Colors (particles)")]
    public Color particleColorBright = new Color(0.75f, 1f, 1f, 1f);
    public Color particleColorDeep = new Color(0.2f, 0.72f, 1f, 0.92f);

    static Material CachedAdditiveMat;
    static Texture2D SoftDotTexture;

    ParticleSystem particleSystemInst;
    Material ribbonMaterial;
    TrailRenderer trail;
    bool configured;
    float configuredLife;

    void Reset()
    {
        if (ribbonGradient == null || ribbonGradient.alphaKeys.Length < 2)
        {
            ribbonGradient = DefaultRibbonGradient();
        }
    }

    public void Configure(int sortingOrderBase, float scaleReference, Vector2 flightDirectionNormalized)
    {
        if (!enableParticles && !enableRibbon)
            return;

        if (!configured)
            configuredLife = particleLife;

        if (ribbonGradient == null || ribbonGradient.alphaKeys.Length < 2)
            ribbonGradient = DefaultRibbonGradient();

        float scale = Mathf.Max(0.45f, scaleReference);

        if (enableRibbon)
            ConfigureRibbon(sortingOrderBase - 8, scale);

        if (enableParticles)
            ConfigureParticles(sortingOrderBase + 18, scale, flightDirectionNormalized);

        configured = true;
    }

    void OnDestroy()
    {
        DestroyRibbonResources();

        if (particleSystemInst == null)
            return;

        particleSystemInst.transform.SetParent(null, true);
        var em = particleSystemInst.emission;
        em.enabled = false;

        Destroy(particleSystemInst.gameObject, configuredLife + 0.35f);
        particleSystemInst = null;
    }

    void ConfigureRibbon(int sortingOrder, float scaleMul)
    {
        if (!enableRibbon)
            return;

        if (trail != null)
        {
            trail.time = ribbonTime;
            trail.startWidth = ribbonStartWidth * scaleMul * 0.22f;
            trail.endWidth = ribbonEndWidth * scaleMul * 0.12f;
            trail.colorGradient = ribbonGradient != null ? ribbonGradient : DefaultRibbonGradient();
            return;
        }

        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = ribbonTime;
        trail.minVertexDistance = 0.035f * Mathf.Clamp(scaleMul * 0.28f, 0.08f, 0.85f);
        trail.numCornerVertices = 4;
        trail.numCapVertices = 3;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.autodestruct = false;
        trail.generateLightingData = false;

        float w0 = ribbonStartWidth * scaleMul * 0.22f;
        float w1 = ribbonEndWidth * scaleMul * 0.12f;
        trail.startWidth = w0;
        trail.endWidth = w1;
        trail.colorGradient = ribbonGradient;

        var sh = Shader.Find("Sprites/Default");
        if (sh == null)
            sh = Shader.Find("Unlit/Transparent");
        ribbonMaterial = sh != null ? new Material(sh) : new Material(Shader.Find("Sprites/Default"));
        ribbonMaterial.name = "BladeBoltTrail_Runtime";
        trail.material = ribbonMaterial;

        trail.sortingOrder = sortingOrder;
    }

    void ConfigureParticles(int sortingOrder, float scaleMul, Vector2 flightDir)
    {
        if (!enableParticles)
            return;

        if (particleSystemInst != null)
        {
            ApplyEmissionScale(scaleMul);
            return;
        }

        GameObject go = new GameObject("BladeBoltEnergyParticles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 0.06f;

        particleSystemInst = go.AddComponent<ParticleSystem>();
        var main = particleSystemInst.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = particleLife;
        main.startSpeed = 0f;
        main.startSize = particleSize * Mathf.Clamp(scaleMul * 0.32f, 0.12f, 0.55f);
        main.maxParticles = 180;
        main.gravityModifier = 0f;
        main.duration = 2f;

        main.startColor = new ParticleSystem.MinMaxGradient(particleColorBright, particleColorDeep);

        var emission = particleSystemInst.emission;
        emission.rateOverTime = emissionPerSecond * Mathf.Clamp(scaleMul * 0.28f, 0.35f, 1.15f);
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Clamp(startBurstCount, 0, 80))
        });

        var shape = particleSystemInst.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.07f * Mathf.Clamp(scaleMul * 0.28f, 0.2f, 1f);

        var vel = particleSystemInst.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-Mathf.Abs(driftBackSpeed));

        var sizeOverLife = particleSystemInst.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sz = new AnimationCurve(
            new Keyframe(0f, 0.75f),
            new Keyframe(0.45f, 1f),
            new Keyframe(1f, 0.08f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sz);

        var colOverLife = particleSystemInst.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.88f, 1f, 1f), 0f),
                new GradientColorKey(new Color(0.35f, 0.78f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.55f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            });
        colOverLife.color = g;

        var renderer = particleSystemInst.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = sortingOrder;
        Material mat = BuiltParticleMaterial();
        if (mat != null)
            renderer.sharedMaterial = mat;

        particleSystemInst.Play();
    }

    void ApplyEmissionScale(float scaleMul)
    {
        if (particleSystemInst == null)
            return;
        var emission = particleSystemInst.emission;
        emission.rateOverTime = emissionPerSecond * Mathf.Clamp(scaleMul * 0.28f, 0.35f, 1.15f);
    }

    void DestroyRibbonResources()
    {
        if (trail != null)
        {
            Destroy(trail);
            trail = null;
        }
        if (ribbonMaterial != null)
        {
            Destroy(ribbonMaterial);
            ribbonMaterial = null;
        }
    }

    static Gradient DefaultRibbonGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.45f, 0.98f, 1f), 0f),
                new GradientColorKey(new Color(0.2f, 0.55f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.75f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        return g;
    }

    static Material BuiltParticleMaterial()
    {
        if (CachedAdditiveMat != null)
            return CachedAdditiveMat;

        // 셰이더는 Resources/BM_Shaders에 있어 빌드에 항상 포함됨 → 빌드에서도 Shader.Find로 찾힘
        Shader sh = Shader.Find("BladeMaster/ParticlesAdditive2D");
        if (sh == null)
            sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null)
            sh = Shader.Find("Sprites/Default");

        CachedAdditiveMat = new Material(sh);
        CachedAdditiveMat.name = "BladeBoltParticle_Runtime";
        if (SoftDotTexture == null)
            SoftDotTexture = BuildSoftDot(48);
        CachedAdditiveMat.SetTexture("_MainTex", SoftDotTexture);
        return CachedAdditiveMat;
    }

    static Texture2D BuildSoftDot(int size)
    {
        int s = Mathf.Clamp(size, 8, 128);
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float r = (s - 1) * 0.5f;
        Vector2 c = new Vector2(r, r);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), c) / r;
            float a = Mathf.Clamp01(1f - d);
            a = Mathf.Pow(a, 2.35f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, false);
        return tex;
    }
}
