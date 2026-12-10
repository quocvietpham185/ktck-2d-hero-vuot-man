using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Mode")]
    [SerializeField] private bool isHomeScene;
    [SerializeField] private string stageDisplayName = "STAGE 1: REBIRTH FOREST";

    [Header("Home Menu")]
    [SerializeField] private Text highScoreText;
    [SerializeField] private GameObject prologuePanel;
    [SerializeField] private Button continueButton;

    [Header("Gameplay HUD")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Image manaFill;
    [SerializeField] private Text hpText;
    [SerializeField] private Text manaText;
    [SerializeField] private Text runeText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text stageBannerText;
    [SerializeField] private Text hintText;

    [Header("Boss World / Overlay HUD")]
    [SerializeField] private GameObject bossHudRoot;
    [SerializeField] private Image bossHealthFill;
    [SerializeField] private Text bossNameText;

    [Header("Boards & Audio")]
    [SerializeField] private GameObject pauseBoard;
    [SerializeField] private GameObject gameOverBoard;
    [SerializeField] private GameObject victoryBoard;
    [SerializeField] private Text finalScoreText;
    [SerializeField] private Text victoryScoreText;
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip uiClickSfx;
    [SerializeField] private CutscenePlayer cutscenePlayer;

    private Coroutine delayedBoardCoroutine;
    private Coroutine hintCoroutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        if (isHomeScene)
        {
            if (highScoreText != null && GameSession.Instance != null)
                highScoreText.text = $"HIGH SCORE: {GameSession.Instance.HighScore}";
            if (continueButton != null && GameSession.Instance != null)
                continueButton.interactable = GameSession.Instance.UnlockedStage > 1;
            if (prologuePanel != null)
                prologuePanel.SetActive(false);
            return;
        }

        if (pauseBoard != null) pauseBoard.SetActive(false);
        if (gameOverBoard != null) gameOverBoard.SetActive(false);
        if (victoryBoard != null) victoryBoard.SetActive(false);
        if (bossHudRoot != null) bossHudRoot.SetActive(false);
        if (stageBannerText != null) stageBannerText.text = stageDisplayName;
        if (hintText != null) hintText.gameObject.SetActive(false);
        if (stageDisplayName != null && stageDisplayName.Contains("STAGE 1"))
            ShowHint("A/D: Di chuyển | W/Space: Nhảy đôi | J/LMB: Tam Liên Kiếm | K/Shift: Lướt | U/RMB: Tuyệt kỹ", 5.5f);

        if (GameSession.Instance != null)
        {
            UpdateHealthBar(GameSession.Instance.PlayerHealth, GameSession.MaxHealth);
            UpdateManaBar(GameSession.Instance.PlayerMana, GameSession.MaxMana);
            UpdateScore(GameSession.Instance.CurrentScore);
        }
    }

    private void Update()
    {
        if (isHomeScene) return;
        if (cutscenePlayer != null && cutscenePlayer.IsPlaying) return;
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (GameSession.Instance != null && (GameSession.Instance.IsGameOver || GameSession.Instance.IsVictory))
            return;
        TogglePause();
    }

    public void UpdateHealthBar(int hp, int maxHp)
    {
        float ratio = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
        if (healthFill != null) healthFill.fillAmount = ratio;
        if (hpText != null) hpText.text = $"HP {hp}/{maxHp}";
    }

    public void UpdateManaBar(int mana, int maxMana)
    {
        float ratio = maxMana > 0 ? Mathf.Clamp01((float)mana / maxMana) : 0f;
        bool ready = mana >= 50;
        if (manaFill != null)
        {
            manaFill.fillAmount = ratio;
            manaFill.color = ready ? new Color(1f, 0.92f, 0.3f, 1f) : new Color(0.95f, 0.52f, 0.16f, 1f);
        }
        if (manaText != null)
            manaText.text = ready ? $"FIRE {mana}/{maxMana} [U/RMB!]" : $"FIRE {mana}/{maxMana}";
    }

    public void ShowHint(string message, float duration = 2.2f)
    {
        if (hintText == null) return;
        if (hintCoroutine != null) StopCoroutine(hintCoroutine);
        hintCoroutine = StartCoroutine(HintRoutine(message, duration));
    }

    private IEnumerator HintRoutine(string message, float duration)
    {
        hintText.text = message;
        hintText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(duration);
        hintText.gameObject.SetActive(false);
        hintCoroutine = null;
    }

    public void UpdateRunes(int collected, int required)
    {
        if (runeText != null) runeText.text = $"RUNES: {collected}/{required}";
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null) scoreText.text = $"SCORE: {score}";
    }

    public void ShowBossBar(string bossName, int hp, int maxHp)
    {
        if (bossHudRoot != null) bossHudRoot.SetActive(true);
        if (bossNameText != null) bossNameText.text = bossName;
        if (bossHealthFill != null)
            bossHealthFill.fillAmount = maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f;
    }

    public void HideBossBar()
    {
        if (bossHudRoot != null) bossHudRoot.SetActive(false);
    }

    public void ShowGameOverDelayed(float delay)
    {
        if (GameSession.Instance != null) GameSession.Instance.MarkGameOver();
        if (delayedBoardCoroutine != null) StopCoroutine(delayedBoardCoroutine);
        delayedBoardCoroutine = StartCoroutine(ShowBoardAfterRealtime(gameOverBoard, finalScoreText, delay));
    }

    public void ShowVictoryDelayed(float delay)
    {
        if (GameSession.Instance != null) GameSession.Instance.MarkVictory();
        if (delayedBoardCoroutine != null) StopCoroutine(delayedBoardCoroutine);
        if (cutscenePlayer != null)
            delayedBoardCoroutine = StartCoroutine(ShowEndingCutsceneAfterRealtime(delay));
        else
            delayedBoardCoroutine = StartCoroutine(ShowBoardAfterRealtime(victoryBoard, victoryScoreText, delay));
    }

    private IEnumerator ShowEndingCutsceneAfterRealtime(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        cutscenePlayer.PlayEnding(OnPlayAgain, OnReturnHome);
    }

    private IEnumerator ShowBoardAfterRealtime(GameObject board, Text scoreLabel, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (scoreLabel != null && GameSession.Instance != null)
            scoreLabel.text = $"SCORE: {GameSession.Instance.CurrentScore}  |  BEST: {GameSession.Instance.HighScore}";
        if (board != null) board.SetActive(true);
    }

    public void TogglePause()
    {
        if (GameSession.Instance == null) return;
        PlayClick();
        bool nextPaused = !GameSession.Instance.IsPaused;
        GameSession.Instance.SetPaused(nextPaused);
        if (pauseBoard != null) pauseBoard.SetActive(nextPaused);
    }

    public void OnStartNewGame()
    {
        Time.timeScale = 1f;
        PlayClick();
        if (GameSession.Instance != null) GameSession.Instance.ResetRun();
        if (cutscenePlayer != null)
            cutscenePlayer.PlayOpening(() => SceneManager.LoadScene("01_Stage1_RebirthForest"));
        else
            SceneManager.LoadScene("01_Stage1_RebirthForest");
    }

    public void OnContinueGame()
    {
        Time.timeScale = 1f;
        PlayClick();
        int stage = GameSession.Instance != null ? GameSession.Instance.UnlockedStage : 1;
        if (GameSession.Instance != null) GameSession.Instance.ResetForStageJump(stage);
        string scene = stage switch
        {
            2 => "02_Stage2_AbyssalCavern",
            3 => "03_Stage3_BoneCitadel",
            _ => "01_Stage1_RebirthForest"
        };
        SceneManager.LoadScene(scene);
    }

    public void OnTogglePrologue()
    {
        PlayClick();
        if (prologuePanel != null) prologuePanel.SetActive(!prologuePanel.activeSelf);
    }

    public void OnResumeGame()
    {
        Time.timeScale = 1f;
        PlayClick();
        if (GameSession.Instance != null) GameSession.Instance.SetPaused(false);
        if (pauseBoard != null) pauseBoard.SetActive(false);
    }

    public void OnPlayAgain()
    {
        Time.timeScale = 1f;
        PlayClick();
        if (GameSession.Instance != null) GameSession.Instance.ResetRun();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OnReturnHome()
    {
        Time.timeScale = 1f;
        PlayClick();
        if (GameSession.Instance != null) GameSession.Instance.ResetRun();
        SceneManager.LoadScene("00_Home");
    }

    public void OnQuitGame()
    {
        PlayClick();
        Application.Quit();
    }

    private void PlayClick()
    {
        if (uiAudioSource != null && uiClickSfx != null)
            uiAudioSource.PlayOneShot(uiClickSfx);
    }
}
