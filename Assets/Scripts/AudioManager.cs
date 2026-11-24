using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    /// <summary>씬에 프리팹이 없어도 SFX가 동작하도록 인스턴스를 보장합니다.</summary>
    public static void EnsureExists()
    {
        if (Instance != null) return;
        if (Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include) != null)
            return;
        var go = new GameObject("AudioManager (Auto)");
        go.AddComponent<AudioManager>();
    }

    /// <summary>씬에 <see cref="AudioManager"/> 프리팹이 없어도 SFX가 동작하도록 첫 로드 후 보장합니다(SkillTestEntry→GameScene 등).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureBootstrapInstance() => EnsureExists();

    [Header("Global Volume")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 0.75f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    const string PrefMasterVolume = "BM_Vol_Master";
    const string PrefBgmVolume = "BM_Vol_Bgm";
    const string PrefSfxVolume = "BM_Vol_Sfx";

    [Header("BGM")]
    public AudioClip mainBgm;
    public bool playBgmOnStart = true;

    [Header("Player SFX")]
    public AudioClip playerAttack;
    public AudioClip playerJump;
    public AudioClip playerDash;
    public AudioClip playerHurt;
    public AudioClip playerPotion;
    public AudioClip skillX;
    public AudioClip skillG;
    public AudioClip skillH;
    [Tooltip("미지정 시 skillX 클립으로 대체")]
    public AudioClip skillSlashDash;
    [Tooltip("미지정 시 skillX 클립으로 대체")]
    public AudioClip skillBladeBolt;
    [Tooltip("검기 소멸 시 짧은 휘파람. 비어 있으면 skillBladeBolt를 낮은 볼륨으로 재생.")]
    public AudioClip skillBladeBoltFade;
    [Tooltip("흙·자연 지면 발걸음. 비어 있으면 Resources/BM_Audio/FootstepDirt")]
    public AudioClip footstepDirt;
    [Tooltip("여러 클립이 있으면 무작위(인스펙터 우선).")]
    public AudioClip[] footstepDirtVariants;
    [Tooltip("Q 전·후 교차 베기. 비어 있으면 Resources/BM_Audio/SkillCrossSlash → skillBladeBolt → skillX")]
    public AudioClip skillCrossSlash;
    [Tooltip("R 링 노바. 비어 있으면 skillBladeBolt")]
    public AudioClip skillRingNova;
    [Tooltip("Y 돌파 충격. 비어 있으면 skillBladeBolt")]
    public AudioClip skillShockLane;
    [Tooltip("H 낙하 충격. 비어 있으면 skillBladeBolt")]
    public AudioClip skillSkyDrop;
    [Tooltip("F 부채 검풍. 비어 있으면 skillBladeBolt")]
    public AudioClip skillGaleFan;
    [Tooltip("T 회전베기. 비어 있으면 skillH")]
    public AudioClip skillDualRotSlash;
    [Tooltip("G 검기난무. 비어 있으면 skillG")]
    public AudioClip skillDualBladeStorm;

    [Header("G 검기난무 — SWORD_26 구간 반복")]
    [Tooltip("검기난무: 앞쪽 반복은 WindowStart~WindowEnd, 마지막 반복만 WindowStart~클립 끝. 비어 있으면 BM_Audio에서 SWORD_26 또는 Resources/BM_Audio/SWORD_26")]
    public AudioClip bladeStormSword28;
    [Min(0f)] public float bladeStormSword28WindowStart = 0.4f;
    [Min(0.02f)] public float bladeStormSword28WindowEnd = 0.6f;
    [Range(1, 12)] public int bladeStormSword28Repeats = 5;
    [Range(0f, 1f)] public float bladeStormSword28Volume = 0.88f;

    [Header("Enemy SFX")]
    public AudioClip enemyHit;
    [Tooltip("치명타 소리. 비우면 Resources/BM_Audio/SWORD_28을 피치 1.2로 재생(전투밸런스 기획서 §8.4)")]
    public AudioClip critHit;
    public AudioClip enemyDeath;
    public AudioClip bossDeath;

    [Header("Wave SFX")]
    public AudioClip waveStart;
    public AudioClip waveClear;

    [Header("Playback Tuning")]
    [Range(1, 24)] public int sfxChannels = 10;
    [Range(0f, 0.3f)] public float defaultPitchJitter = 0.06f;

    AudioSource bgmSource;
    AudioSource[] sfxSources;
    int nextSfxIndex = 0;
    readonly Dictionary<string, float> lastPlayedAt = new Dictionary<string, float>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadSavedVolumes();
        BuildSources();
    }

    /// <summary>2026-10-14: 설정 메뉴에서 조정한 볼륨을 PlayerPrefs로 저장해 다음 실행에도 유지.</summary>
    void LoadSavedVolumes()
    {
        masterVolume = PlayerPrefs.GetFloat(PrefMasterVolume, masterVolume);
        bgmVolume = PlayerPrefs.GetFloat(PrefBgmVolume, bgmVolume);
        sfxVolume = PlayerPrefs.GetFloat(PrefSfxVolume, sfxVolume);
    }

    public void SetMasterVolume(float v)
    {
        masterVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PrefMasterVolume, masterVolume);
        ApplyLiveBgmVolume();
    }

    public void SetBgmVolume(float v)
    {
        bgmVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PrefBgmVolume, bgmVolume);
        ApplyLiveBgmVolume();
    }

    public void SetSfxVolume(float v)
    {
        sfxVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PrefSfxVolume, sfxVolume);
    }

    void ApplyLiveBgmVolume()
    {
        if (bgmSource != null)
            bgmSource.volume = masterVolume * bgmVolume;
        ApplySceneMusicVolumes(rescan: false);
    }

    // ───────── 씬에 놓인 BGM 소스(2026-11-24 버그수정) ─────────
    // 타이틀·게임 씬의 BGM은 AudioManager가 아니라 카메라에 붙은 AudioSource(볼륨 0.5, 반복)가 튼다.
    // 그래서 설정의 마스터·배경음 슬라이더를 움직여도 음악 크기가 그대로였다.
    // 씬이 열릴 때와 슬라이더를 움직일 때 그 소스들도 "원래 볼륨 × 마스터 × 배경음 / 기본 배경음(0.75)"로 맞춘다
    // (기본 설정에서는 지금 크기 그대로 들리게).
    const float DefaultBgmVolume = 0.75f;
    readonly Dictionary<AudioSource, float> sceneMusicBase = new Dictionary<AudioSource, float>();

    void OnEnable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoadedApplyMusic;
    void OnDisable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedApplyMusic;

    void OnSceneLoadedApplyMusic(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        => ApplySceneMusicVolumes(rescan: true);

    void ApplySceneMusicVolumes(bool rescan)
    {
        if (rescan)
        {
            var dead = new List<AudioSource>();
            foreach (var k in sceneMusicBase.Keys) if (k == null) dead.Add(k);
            foreach (var k in dead) sceneMusicBase.Remove(k);
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (a == null || a.gameObject == gameObject || !a.loop) continue;   // 내 소스 제외, 반복(음악)만
                if (!sceneMusicBase.ContainsKey(a)) sceneMusicBase[a] = a.volume;
            }
        }
        float k2 = Mathf.Clamp(masterVolume * bgmVolume / DefaultBgmVolume, 0f, 2f);
        foreach (var kv in sceneMusicBase)
            if (kv.Key != null) kv.Key.volume = Mathf.Clamp01(kv.Value * k2);
    }

    void Start()
    {
        ApplySceneMusicVolumes(rescan: true);   // 첫 씬은 이 오브젝트가 생기기 전에 열렸을 수 있음
        TryResolveOptionalResourceClips();
        if (playBgmOnStart && mainBgm != null)
            PlayBgm(mainBgm);
    }

    void TryResolveOptionalResourceClips()
    {
        AudioClip[] pack = Resources.LoadAll<AudioClip>("BM_Audio");
        if (pack != null && pack.Length > 1)
            System.Array.Sort(pack, (a, b) => string.CompareOrdinal(a != null ? a.name : "", b != null ? b.name : ""));

        if (footstepDirt == null || footstepDirtVariants == null || footstepDirtVariants.Length == 0)
        {
            var dirt = new List<AudioClip>();
            if (pack != null)
            {
                foreach (AudioClip c in pack)
                {
                    if (c != null && c.name.StartsWith("FootstepDirt", System.StringComparison.Ordinal))
                        dirt.Add(c);
                }
            }
            if (dirt.Count > 0 && footstepDirt == null)
                footstepDirt = dirt[0];
            if (dirt.Count > 1 && (footstepDirtVariants == null || footstepDirtVariants.Length == 0))
            {
                dirt.RemoveAt(0);
                footstepDirtVariants = dirt.ToArray();
            }
            else if (dirt.Count == 1 && footstepDirt == null)
                footstepDirt = dirt[0];
        }

        if (skillCrossSlash == null && pack != null)
        {
            foreach (AudioClip c in pack)
            {
                if (c != null && c.name == "SkillCrossSlash")
                {
                    skillCrossSlash = c;
                    break;
                }
            }
        }

        if (skillBladeBolt == null && pack != null)
        {
            foreach (AudioClip c in pack)
            {
                if (c == null) continue;
                if (c.name == "SkillBladeBolt")
                {
                    skillBladeBolt = c;
                    break;
                }
            }
        }

        if (skillBladeBoltFade == null && pack != null)
        {
            foreach (AudioClip c in pack)
            {
                if (c == null) continue;
                if (c.name == "SkillBladeBoltFade")
                {
                    skillBladeBoltFade = c;
                    break;
                }
            }
        }

        if (footstepDirt == null)
            footstepDirt = Resources.Load<AudioClip>("BM_Audio/FootstepDirt");
        if (skillCrossSlash == null)
            skillCrossSlash = Resources.Load<AudioClip>("BM_Audio/SkillCrossSlash");

        if (skillBladeBolt == null)
            skillBladeBolt = Resources.Load<AudioClip>("BM_Audio/SkillBladeBolt");
        TryAssignByName(ref skillRingNova, pack, "SkillRingNova");
        TryAssignByName(ref skillShockLane, pack, "SkillShockLane");
        TryAssignByName(ref skillSkyDrop, pack, "SkillSkyDrop");
        TryAssignByName(ref skillGaleFan, pack, "SkillGaleFan");
        TryAssignByName(ref skillDualRotSlash, pack, "SkillDualRotSlash");
        TryAssignByName(ref skillDualBladeStorm, pack, "SkillDualBladeStorm");

        if (skillRingNova == null)
            skillRingNova = Resources.Load<AudioClip>("BM_Audio/SkillRingNova");
        if (skillShockLane == null)
            skillShockLane = Resources.Load<AudioClip>("BM_Audio/SkillShockLane");
        if (skillSkyDrop == null)
            skillSkyDrop = Resources.Load<AudioClip>("BM_Audio/SkillSkyDrop");
        if (skillGaleFan == null)
            skillGaleFan = Resources.Load<AudioClip>("BM_Audio/SkillGaleFan");
        if (skillDualRotSlash == null)
            skillDualRotSlash = Resources.Load<AudioClip>("BM_Audio/SkillDualRotSlash");
        if (skillDualBladeStorm == null)
            skillDualBladeStorm = Resources.Load<AudioClip>("BM_Audio/SkillDualBladeStorm");
        if (skillBladeBoltFade == null)
            skillBladeBoltFade = Resources.Load<AudioClip>("BM_Audio/SkillBladeBoltFade");

        TryAssignByName(ref bladeStormSword28, pack, "SWORD_26");
        if (bladeStormSword28 == null)
            bladeStormSword28 = Resources.Load<AudioClip>("BM_Audio/SWORD_26");
        TryAssignByName(ref critHit, pack, "SWORD_28");
        if (critHit == null)
            critHit = Resources.Load<AudioClip>("BM_Audio/SWORD_28");
    }

    static void TryAssignByName(ref AudioClip slot, AudioClip[] pack, string exactName)
    {
        if (slot != null || pack == null) return;
        foreach (AudioClip c in pack)
        {
            if (c != null && c.name == exactName)
            {
                slot = c;
                return;
            }
        }
    }

    AudioClip PickFootstepDirtClip()
    {
        int vn = footstepDirtVariants != null ? footstepDirtVariants.Length : 0;
        bool hasMain = footstepDirt != null;
        int total = (hasMain ? 1 : 0) + vn;
        if (total <= 0) return null;
        int idx = Random.Range(0, total);
        if (hasMain && idx == 0)
            return footstepDirt;
        return footstepDirtVariants[idx - 1];
    }

    void BuildSources()
    {
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;

        int channelCount = Mathf.Max(1, sfxChannels);
        sfxSources = new AudioSource[channelCount];
        for (int i = 0; i < channelCount; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.loop = false;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            sfxSources[i] = src;
        }
    }

    public void PlayBgm(AudioClip clip)
    {
        if (clip == null || bgmSource == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.volume = masterVolume * bgmVolume;
        bgmSource.pitch = 1f;
        bgmSource.Play();
    }

    public void PlayPlayerAttack() => PlaySfx(playerAttack, 0.9f);
    public void PlayPlayerJump() => PlaySfx(playerJump, 0.85f);
    public void PlayPlayerDash() => PlaySfx(playerDash, 0.9f);
    public void PlayPlayerHurt() => PlaySfx(playerHurt, 0.95f, 0f);
    public void PlayPlayerPotion() => PlaySfx(playerPotion, 0.8f);
    public void PlaySkillX() => PlaySfx(skillX, 1f, 0.03f);
    public void PlaySkillG() => PlaySfx(skillG, 1f, 0.03f);
    public void PlaySkillH() => PlaySfx(skillH, 1f, 0.03f);
    public void PlaySkillSlashDash() => PlaySfx(skillSlashDash != null ? skillSlashDash : skillX, 1f, 0.045f);
    public void PlaySkillBladeBolt() => PlaySkillBladeBoltLaunch();

    /// <summary>W 검기 발사(착 발음).</summary>
    public void PlaySkillBladeBoltLaunch()
    {
        AudioClip clip = skillBladeBolt != null ? skillBladeBolt : skillX;
        PlaySfx(clip, 0.96f, 0.035f);
    }

    /// <summary>W 검기 소멸·거리 끝 짧은 잔향.</summary>
    public void PlaySkillBladeBoltFade()
    {
        AudioClip clip = skillBladeBoltFade != null ? skillBladeBoltFade : (skillBladeBolt != null ? skillBladeBolt : skillX);
        if (clip == null) return;
        PlaySfx(clip, 0.34f, 0.11f);
    }

    public void PlayPlayerFootstepDirt()
    {
        AudioClip clip = PickFootstepDirtClip();
        PlaySfxThrottled("footDirt", clip, 0.52f, 0.09f, 0.08f);
    }

    public void PlaySkillCrossSlash()
    {
        AudioClip clip = skillCrossSlash != null ? skillCrossSlash :
            (skillBladeBolt != null ? skillBladeBolt : skillX);
        PlaySfx(clip, 0.9f, 0.055f);
    }

    /// 고리 파동·돌파 충격 등 공용. 클립 미지정 시 검기·X 순으로 대체.
    public void PlaySkillWaveBurst() => PlaySfx(skillBladeBolt != null ? skillBladeBolt : skillX, 0.88f, 0.05f);

    public void PlaySkillRingNova() =>
        PlaySfx(skillRingNova != null ? skillRingNova : (skillBladeBolt != null ? skillBladeBolt : skillX), 0.9f, 0.05f);

    public void PlaySkillShockLane() =>
        PlaySfx(skillShockLane != null ? skillShockLane : (skillBladeBolt != null ? skillBladeBolt : skillX), 0.91f, 0.045f);

    public void PlaySkillSkyDrop() =>
        PlaySfx(skillSkyDrop != null ? skillSkyDrop : (skillBladeBolt != null ? skillBladeBolt : skillX), 0.92f, 0.05f);

    public void PlaySkillGaleFan() =>
        PlaySfx(skillGaleFan != null ? skillGaleFan : (skillBladeBolt != null ? skillBladeBolt : skillX), 0.93f, 0.04f);

    public void PlaySkillDualRotSlash() =>
        PlaySfx(skillDualRotSlash != null ? skillDualRotSlash : (skillH != null ? skillH : skillX), 1f, 0.04f);

    public void PlaySkillDualBladeStorm() =>
        PlaySfx(skillDualBladeStorm != null ? skillDualBladeStorm : (skillG != null ? skillG : skillX), 1f, 0.04f);

    /// <summary>슬라이스 클립이 있으면 true. <see cref="PlayBladeStormSlice"/> 동기용.</summary>
    public bool HasBladeStormSliceClip() => bladeStormSword28 != null;

    public bool TryGetBladeStormSliceWindow(int sliceIndex, int totalSlices, out float windowStart, out float windowEnd)
    {
        windowStart = 0f;
        windowEnd = 0f;
        if (bladeStormSword28 == null || totalSlices <= 0) return false;
        if (sliceIndex < 0 || sliceIndex >= totalSlices) return false;

        float len = bladeStormSword28.length;
        float wStart = Mathf.Clamp(bladeStormSword28WindowStart, 0f, Mathf.Max(0f, len - 0.02f));
        float wShortEnd = Mathf.Clamp(bladeStormSword28WindowEnd, wStart + 0.02f, len);
        bool last = sliceIndex == totalSlices - 1;
        windowStart = wStart;
        windowEnd = last ? len : wShortEnd;
        return windowEnd > windowStart + 0.001f;
    }

    public float GetBladeStormSliceDurationSeconds(int sliceIndex, int totalSlices)
    {
        if (!TryGetBladeStormSliceWindow(sliceIndex, totalSlices, out float ws, out float we))
            return 0.2f;
        return Mathf.Max(0.02f, we - ws);
    }

    public float GetBladeStormTotalBurstDurationSeconds(int totalSlices)
    {
        float sum = 0f;
        for (int i = 0; i < totalSlices; i++)
            sum += GetBladeStormSliceDurationSeconds(i, totalSlices);
        return sum;
    }

    /// <summary>검기난무 슬라이스 1회 재생. 타격은 이 호출과 같은 프레임에 맞추면 됩니다.</summary>
    public void PlayBladeStormSlice(int sliceIndex, int totalSlices)
    {
        if (!TryGetBladeStormSliceWindow(sliceIndex, totalSlices, out float ws, out float we)) return;
        PlayClipSegmentOnNextSfxChannel(bladeStormSword28, ws, we, Mathf.Clamp01(bladeStormSword28Volume));
    }

    /// <summary>레거시: 슬라이스만 연속 재생(타격 없음). 동기 타격은 <see cref="PlayBladeStormSlice"/>를 스킬 쪽에서 호출.</summary>
    public void PlaySkillDualBladeStormSword28Slices()
    {
        if (bladeStormSword28 == null)
        {
            PlaySkillDualBladeStorm();
            return;
        }

        StartCoroutine(CoLegacySequentialBladeStormSlices());
    }

    IEnumerator CoLegacySequentialBladeStormSlices()
    {
        int n = Mathf.Clamp(bladeStormSword28Repeats, 1, 12);
        for (int i = 0; i < n; i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(GetBladeStormSliceDurationSeconds(i - 1, n));
            PlayBladeStormSlice(i, n);
        }
    }

    void PlayClipSegmentOnNextSfxChannel(AudioClip clip, float windowStart, float windowEnd, float volumeScale)
    {
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;

        float len = clip.length;
        float ws = Mathf.Clamp(windowStart, 0f, Mathf.Max(0f, len - 0.02f));
        float we = Mathf.Clamp(windowEnd, ws + 0.02f, len);
        float dur = Mathf.Max(0.02f, we - ws);

        AudioSource src = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;

        src.loop = false;
        src.clip = clip;
        src.time = ws;
        src.pitch = 1f + Random.Range(-0.04f, 0.04f);
        src.volume = Mathf.Clamp01(masterVolume * sfxVolume * volumeScale);
        src.Play();
        StartCoroutine(CoStopSfxSourceAfter(src, dur));
    }

    static IEnumerator CoStopSfxSourceAfter(AudioSource src, float dur)
    {
        yield return new WaitForSeconds(dur);
        if (src == null) yield break;
        if (src.isPlaying)
            src.Stop();
    }

    public void PlayEnemyHit() => PlaySfxThrottled("enemyHit", enemyHit, 0.55f, 0.03f, 0.04f);

    /// 치명타: 짧고 높은 소리 1개. 여러 대상 동시 치명이어도 한 번만(0.05초 간격 제한).
    public void PlayCritHit()
    {
        if (critHit == null || sfxSources == null || sfxSources.Length == 0) return;
        float now = Time.time;
        if (lastPlayedAt.TryGetValue("critHit", out float last) && now - last < 0.05f) return;
        lastPlayedAt["critHit"] = now;
        AudioSource src = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;
        src.pitch = 1.2f;
        src.volume = Mathf.Clamp01(masterVolume * sfxVolume * 0.8f);
        src.PlayOneShot(critHit);
    }
    /// 저스트 회피 성공: 짧고 높은 "챙"(치명 소리를 더 높게). 기획서는 Kenney RPG Audio를 권했지만 이 PC에 없어 임시로 재사용.
    public void PlayJustDodge()
    {
        AudioClip clip = critHit != null ? critHit : playerAttack;
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;
        AudioSource src = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;
        src.pitch = 1.55f;
        src.volume = Mathf.Clamp01(masterVolume * sfxVolume * 0.9f);
        src.PlayOneShot(clip);
    }
    /// 콤보 반응 소리(유형별): 단일 = 묵직한 베기, 폭발 = 짧은 폭발, 전파 = 찌릿한 전기.
    /// 기획서는 Kenney RPG Audio / lentikula Spell Impacts를 권했지만 이 PC에 없어 기존 소리를 피치만 바꿔 임시로 씀.
    public void PlayComboReaction(ComboArchetype type)
    {
        AudioClip clip; float pitch, vol;
        switch (type)
        {
            case ComboArchetype.Execute: clip = skillCrossSlash != null ? skillCrossSlash : playerAttack; pitch = 0.75f; vol = 0.9f; break;
            case ComboArchetype.Burst: clip = enemyDeath != null ? enemyDeath : enemyHit; pitch = 0.8f; vol = 0.85f; break;
            default: clip = critHit != null ? critHit : enemyHit; pitch = 1.8f; vol = 0.7f; break;
        }
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;
        float now = Time.time;
        if (lastPlayedAt.TryGetValue("combo", out float last) && now - last < 0.05f) return;   // 한꺼번에 여러 개 터져도 한 번
        lastPlayedAt["combo"] = now;
        AudioSource src = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;
        src.pitch = pitch;
        src.volume = Mathf.Clamp01(masterVolume * sfxVolume * vol);
        src.PlayOneShot(clip);
    }
    public void PlayEnemyDeath() => PlaySfxThrottled("enemyDeath", enemyDeath, 0.85f, 0.02f, 0.05f);
    public void PlayBossDeath() => PlaySfx(bossDeath, 1f, 0f);
    public void PlayWaveStart() => PlaySfx(waveStart, 0.9f, 0f);
    public void PlayWaveClear() => PlaySfx(waveClear, 0.95f, 0f);

    void PlaySfxThrottled(string key, AudioClip clip, float volumeScale, float pitchJitter, float minInterval)
    {
        if (clip == null) return;
        float now = Time.time;
        if (lastPlayedAt.TryGetValue(key, out float last) && now - last < minInterval) return;
        lastPlayedAt[key] = now;
        PlaySfx(clip, volumeScale, pitchJitter);
    }

    void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchJitter = -1f)
    {
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;
        AudioSource src = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;

        float jitter = pitchJitter < 0f ? defaultPitchJitter : pitchJitter;
        src.pitch = 1f + Random.Range(-jitter, jitter);
        src.volume = Mathf.Clamp01(masterVolume * sfxVolume * volumeScale);
        src.PlayOneShot(clip);
    }
}
