using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class StagePortal : MonoBehaviour
{
    public static StagePortal Instance { get; private set; }

    [SerializeField] private int currentStageIndex = 1;
    [SerializeField] private int requiredRunes = 3;
    [SerializeField] private string nextSceneName = "02_Stage2_AbyssalCavern";
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField] private AudioClip portalOpenSfx;
    [SerializeField] private Transform bossWarpPoint;

    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;

    public int CollectedRunes { get; private set; }
    public bool IsPortalOpen => CollectedRunes >= requiredRunes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        if (spriteRenderer != null)
        {
            if (string.IsNullOrEmpty(nextSceneName))
                spriteRenderer.enabled = false;
            else if (lockedSprite != null)
                spriteRenderer.sprite = lockedSprite;
        }
    }

    private void Start()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateRunes(CollectedRunes, requiredRunes);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.leftShiftKey.isPressed) return;

        if (kb.f1Key.wasPressedThisFrame)
            JumpToStage(1, "01_Stage1_RebirthForest");
        else if (kb.f2Key.wasPressedThisFrame)
            JumpToStage(2, "02_Stage2_AbyssalCavern");
        else if (kb.f3Key.wasPressedThisFrame)
        {
            if (currentStageIndex == 3 && bossWarpPoint != null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    if (GameSession.Instance != null) GameSession.Instance.ResetForStageJump(3);
                    player.transform.position = bossWarpPoint.position;
                    return;
                }
            }
            JumpToStage(3, "03_Stage3_BoneCitadel");
        }
    }

    public void CollectRune()
    {
        if (CollectedRunes >= requiredRunes) return;
        CollectedRunes++;
        if (GameSession.Instance != null)
            GameSession.Instance.AddScore(100);
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateRunes(CollectedRunes, requiredRunes);

        if (IsPortalOpen)
        {
            if (spriteRenderer != null && unlockedSprite != null)
                spriteRenderer.sprite = unlockedSprite;
            if (audioSource != null && portalOpenSfx != null)
                audioSource.PlayOneShot(portalOpenSfx);
            if (UIManager.Instance != null && !string.IsNullOrEmpty(nextSceneName))
                UIManager.Instance.ShowHint("ĐÃ ĐỦ 3/3 ẤN KÝ — CỔNG KHÔNG GIAN ĐÃ MỞ!", 2.5f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || string.IsNullOrEmpty(nextSceneName)) return;
        if (!IsPortalOpen)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowHint($"CẦN ĐỦ {requiredRunes} ẤN KÝ ĐỂ MỞ CỔNG ({CollectedRunes}/{requiredRunes})", 2.0f);
            return;
        }

        Time.timeScale = 1f;
        if (GameSession.Instance != null)
        {
            GameSession.Instance.AddScore(250);
            GameSession.Instance.UnlockStage(currentStageIndex + 1);
        }
        SceneManager.LoadScene(nextSceneName);
    }

    private static void JumpToStage(int stageIndex, string sceneName)
    {
        Time.timeScale = 1f;
        if (GameSession.Instance != null)
            GameSession.Instance.ResetForStageJump(stageIndex);
        SceneManager.LoadScene(sceneName);
    }
}
