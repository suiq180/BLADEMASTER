using System.IO;
using System.Text;
using UnityEngine;

/// 판 기록(전투밸런스 기획서 §9): 플레이 중 자동으로 웨이브마다 한 줄씩 CSV에 쌓는다.
/// 파일: Application.persistentDataPath/balance_log.csv. 스킬 테스트(샌드박스)·튜토리얼은 기록하지 않음.
/// 열: 기록 시각, 런ID, 스테이지, 웨이브, 보스 여부, 결과(clear/death), 걸린 시간, 시작/끝 레벨,
///     받은 피해, 처치 수, 남은 HP%, 사망 위치 x,y. 보스 웨이브의 걸린 시간이 곧 보스 처치 시간.
public class BalanceRunLog : MonoBehaviour
{
    const string FileName = "balance_log.csv";
    const string Header = "logged_at,run_id,stage,wave,boss,result,seconds,level_start,level_end,damage_taken,kills,hp_end_pct,death_x,death_y";

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    string runId;
    bool waveOpen;
    int waveIndex, levelAtStart, damageTaken;
    bool waveIsBoss;
    float waveStartTime;

    void OnEnable()
    {
        runId = System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
        StageManager.WaveStarted += OnWaveStarted;
        StageManager.WaveCleared += OnWaveCleared;
        PlayerController.DamageTaken += OnDamageTaken;
        PlayerController.Died += OnDied;
    }

    void OnDisable()
    {
        StageManager.WaveStarted -= OnWaveStarted;
        StageManager.WaveCleared -= OnWaveCleared;
        PlayerController.DamageTaken -= OnDamageTaken;
        PlayerController.Died -= OnDied;
    }

    static bool Sandbox => SkillTestSession.FreezeWaveProgression || AttractMode.Active;   // 어트랙트 데모도 기록 안 함

    void OnWaveStarted(int index, bool boss)
    {
        if (Sandbox) { waveOpen = false; return; }
        // 스테이지 1 첫 웨이브에서 레벨 1이면 새 런으로 봄
        if (index == 0 && RunLevelState.Level <= 1) runId = System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
        waveOpen = true;
        waveIndex = index;
        waveIsBoss = boss;
        waveStartTime = Time.time;
        levelAtStart = RunLevelState.Level;
        damageTaken = 0;
    }

    void OnDamageTaken(int amount)
    {
        if (waveOpen) damageTaken += amount;
    }

    void OnWaveCleared(int index, bool boss, int kills)
    {
        if (!waveOpen || Sandbox) return;
        Write("clear", kills, null);
        waveOpen = false;
    }

    void OnDied(Vector3 pos)
    {
        if (!waveOpen || Sandbox) return;
        Write("death", -1, pos);
        waveOpen = false;
    }

    void Write(string result, int kills, Vector3? deathPos)
    {
        PlayerController pc = PlayerController.Instance;
        float hpPct = pc != null && pc.maxHealth > 0 ? 100f * Mathf.Max(0, pc.CurrentHealth) / pc.maxHealth : 0f;
        var sb = new StringBuilder();
        sb.Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(',')
          .Append(runId).Append(',')
          .Append(RunSessionState.SelectedCampaignStageIndex + 1).Append(',')
          .Append(waveIndex + 1).Append(',')
          .Append(waveIsBoss ? 1 : 0).Append(',')
          .Append(result).Append(',')
          .Append((Time.time - waveStartTime).ToString("0.0")).Append(',')
          .Append(levelAtStart).Append(',')
          .Append(RunLevelState.Level).Append(',')
          .Append(damageTaken).Append(',')
          .Append(kills >= 0 ? kills.ToString() : "").Append(',')
          .Append(hpPct.ToString("0")).Append(',')
          .Append(deathPos.HasValue ? deathPos.Value.x.ToString("0.0") : "").Append(',')
          .Append(deathPos.HasValue ? deathPos.Value.y.ToString("0.0") : "");

        try
        {
            bool fresh = !File.Exists(FilePath);
            using (var w = new StreamWriter(FilePath, true, new UTF8Encoding(false)))
            {
                if (fresh) w.WriteLine(Header);
                w.WriteLine(sb.ToString());
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[BalanceRunLog] 기록 실패: " + e.Message);
        }
    }
}
