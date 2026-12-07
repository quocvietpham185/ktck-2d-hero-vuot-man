using UnityEngine;

public sealed class GameSession : MonoBehaviour
{
    public const int MaxHealth = 100;
    public const int MaxMana = 100;

    private const string KeyHighScore = "KTCK_HighScore";
    private const string KeyUnlockedStage = "KTCK_UnlockedStage";

    public static GameSession Instance { get; private set; }

    public int PlayerHealth { get; private set; } = MaxHealth;
    public int PlayerMana { get; private set; }
    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }
    public int UnlockedStage { get; private set; } = 1;
    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsVictory { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("GameSession");
        go.AddComponent<GameSession>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        HighScore = PlayerPrefs.GetInt(KeyHighScore, 0);
        UnlockedStage = Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlockedStage, 1), 1, 3);

        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0 && enemyLayer >= 0)
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
    }

    public void ResetRun()
    {
        PlayerHealth = MaxHealth;
        PlayerMana = 0;
        CurrentScore = 0;
        IsPaused = false;
        IsGameOver = false;
        IsVictory = false;
        Time.timeScale = 1f;
        SyncUI();
    }

    public void ResetForStageJump(int stageIndex)
    {
        PlayerHealth = MaxHealth;
        IsPaused = false;
        IsGameOver = false;
        IsVictory = false;
        Time.timeScale = 1f;
        UnlockStage(stageIndex);
        SyncUI();
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    public void ApplyDamage(int amount)
    {
        if (amount <= 0 || IsGameOver || IsVictory) return;
        PlayerHealth = Mathf.Clamp(PlayerHealth - amount, 0, MaxHealth);
        SyncUI();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsGameOver) return;
        PlayerHealth = Mathf.Clamp(PlayerHealth + amount, 0, MaxHealth);
        SyncUI();
    }

    public void GainMana(int amount)
    {
        if (amount <= 0) return;
        PlayerMana = Mathf.Clamp(PlayerMana + amount, 0, MaxMana);
        SyncUI();
    }

    public bool TrySpendMana(int amount)
    {
        if (PlayerMana < amount) return false;
        PlayerMana -= amount;
        SyncUI();
        return true;
    }

    public void AddScore(int points)
    {
        if (points <= 0) return;
        CurrentScore += points;
        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;
            PlayerPrefs.SetInt(KeyHighScore, HighScore);
            PlayerPrefs.Save();
        }
        SyncUI();
    }

    public void UnlockStage(int stageIndex)
    {
        int clamped = Mathf.Clamp(stageIndex, 1, 3);
        if (clamped > UnlockedStage)
        {
            UnlockedStage = clamped;
            PlayerPrefs.SetInt(KeyUnlockedStage, UnlockedStage);
            PlayerPrefs.Save();
        }
    }

    public void MarkGameOver()
    {
        IsGameOver = true;
    }

    public void MarkVictory()
    {
        IsVictory = true;
        AddScore(500);
        PlayerPrefs.Save();
    }

    private void SyncUI()
    {
        if (UIManager.Instance == null) return;
        UIManager.Instance.UpdateHealthBar(PlayerHealth, MaxHealth);
        UIManager.Instance.UpdateManaBar(PlayerMana, MaxMana);
        UIManager.Instance.UpdateScore(CurrentScore);
    }
}
