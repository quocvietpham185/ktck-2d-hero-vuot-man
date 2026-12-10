using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CutscenePlayer : MonoBehaviour
{
    [Serializable]
    public struct CutsceneSlide
    {
        public Sprite artwork;
        public string chapterTag;
        public string title;
        [TextArea(2, 4)] public string narration;
        public AudioClip sfx;
        public Color flashColor;
        public float zoomStart;
        public float zoomEnd;
        public Vector2 panStart;
        public Vector2 panEnd;
        public float autoHoldSeconds;
    }

    [Header("Opening Slides (00_Home)")]
    [SerializeField] private CutsceneSlide[] openingSlides;

    [Header("Ending Slides (03_Stage3)")]
    [SerializeField] private CutsceneSlide endingIntroSlide;
    [SerializeField] private CutsceneSlide endingReturnSlide;
    [SerializeField] private CutsceneSlide endingStaySlide;

    [Header("UI Style & Audio")]
    [SerializeField] private Sprite buttonNormalSprite;
    [SerializeField] private Sprite buttonHoverSprite;
    [SerializeField] private Sprite buttonPressedSprite;
    [SerializeField] private Sprite boardFrameSprite;
    [SerializeField] private AudioClip endingBgm;
    [SerializeField] private AudioClip clickSfx;
    [SerializeField] private AudioClip choiceRevealSfx;
    [SerializeField] private float charsPerSecond = 48f;

    public bool IsPlaying { get; private set; }

    private Font uiFont;
    private AudioSource sfxSource;

    private GameObject rootObj;
    private CanvasGroup rootGroup;
    private Image cgBackImage;
    private Image cgFrontImage;
    private RectTransform cgFrontRect;
    private Image flashOverlay;
    private Image fadeOverlay;
    private GameObject dialogueBox;
    private Text chapterLabel;
    private Text titleLabel;
    private Text bodyLabel;
    private Text promptLabel;
    private GameObject skipBtnObj;
    private GameObject choicePanel;
    private GameObject creditsPanel;
    private RectTransform creditsScrollRect;
    private Text rankBadgeText;
    private Text endingSubtitleText;
    private Text statsSummaryText;

    private Coroutine activeRoutine;
    private bool skipRequested;
    private int selectedEndingChoice;
    private Action replayCallback;
    private Action homeCallback;

    private void Awake()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }
    }

    public void PlayOpening(Action onComplete)
    {
        if (openingSlides == null || openingSlides.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }
        EnsureOverlayBuilt();
        StopActiveRoutine();
        activeRoutine = StartCoroutine(OpeningRoutine(onComplete));
    }

    public void PlayEnding(Action onReplay, Action onReturnHome)
    {
        replayCallback = onReplay;
        homeCallback = onReturnHome;
        EnsureOverlayBuilt();
        StopActiveRoutine();
        activeRoutine = StartCoroutine(EndingRoutine());
    }

    private void StopActiveRoutine()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        skipRequested = false;
        selectedEndingChoice = 0;
    }

    private IEnumerator OpeningRoutine(Action onComplete)
    {
        IsPlaying = true;
        Time.timeScale = 1f;
        rootObj.SetActive(true);
        rootObj.transform.SetAsLastSibling();
        choicePanel.SetActive(false);
        creditsPanel.SetActive(false);
        dialogueBox.SetActive(true);
        skipBtnObj.SetActive(true);
        SetAlpha(fadeOverlay, 1f);
        SetAlpha(flashOverlay, 0f);
        cgFrontImage.sprite = openingSlides[0].artwork;
        cgFrontImage.color = Color.white;
        rootGroup.alpha = 1f;

        yield return FadeImage(fadeOverlay, 1f, 0f, 0.35f);

        for (int i = 0; i < openingSlides.Length; i++)
        {
            if (skipRequested) break;
            yield return RunSlideRoutine(openingSlides[i], allowAutoAdvance: false);
        }

        skipBtnObj.SetActive(false);
        dialogueBox.SetActive(false);
        yield return FadeImage(fadeOverlay, 0f, 1f, 0.45f);

        IsPlaying = false;
        activeRoutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator EndingRoutine()
    {
        IsPlaying = true;
        Time.timeScale = 1f;
        SwitchToEndingBgm();

        rootObj.SetActive(true);
        rootObj.transform.SetAsLastSibling();
        choicePanel.SetActive(false);
        creditsPanel.SetActive(false);
        dialogueBox.SetActive(true);
        skipBtnObj.SetActive(true);
        SetAlpha(fadeOverlay, 1f);
        SetAlpha(flashOverlay, 0f);
        cgFrontImage.sprite = endingIntroSlide.artwork;
        cgFrontImage.color = Color.white;
        rootGroup.alpha = 1f;

        yield return FadeImage(fadeOverlay, 1f, 0f, 0.45f);

        if (!skipRequested)
            yield return RunSlideRoutine(endingIntroSlide, allowAutoAdvance: false);

        string chosenEndingLabel = "TRUE ENDING — GIẤC MƠ ĐIỂM A";
        if (!skipRequested)
        {
            selectedEndingChoice = 0;
            dialogueBox.SetActive(false);
            choicePanel.SetActive(true);
            PlayOneShotSafe(choiceRevealSfx);

            // Keep gentle Ken Burns motion on the glowing portal while player chooses
            float idleTime = 0f;
            while (selectedEndingChoice == 0 && !skipRequested)
            {
                idleTime += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float breathe = 1.08f + Mathf.Sin(idleTime * 0.9f) * 0.02f;
                cgFrontRect.localScale = new Vector3(breathe, breathe, 1f);
                yield return null;
            }

            choicePanel.SetActive(false);
            if (!skipRequested)
            {
                bool choseStay = selectedEndingChoice == 2;
                chosenEndingLabel = choseStay
                    ? "SECRET ENDING — TÂN VƯƠNG VIÊM ĐẾ"
                    : "TRUE ENDING — GIẤC MƠ ĐIỂM A";
                dialogueBox.SetActive(true);
                yield return RunSlideRoutine(choseStay ? endingStaySlide : endingReturnSlide, allowAutoAdvance: false);
            }
        }

        skipBtnObj.SetActive(false);
        dialogueBox.SetActive(false);
        choicePanel.SetActive(false);
        ShowCreditsAndRank(chosenEndingLabel);

        // Smooth rolling credits
        float scrollY = -260f;
        const float scrollTargetY = 230f;
        creditsScrollRect.anchoredPosition = new Vector2(0f, scrollY);
        while (creditsPanel.activeSelf && scrollY < scrollTargetY)
        {
            scrollY += 34f * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            creditsScrollRect.anchoredPosition = new Vector2(0f, Mathf.Min(scrollY, scrollTargetY));
            yield return null;
        }
        activeRoutine = null;
    }

    private IEnumerator RunSlideRoutine(CutsceneSlide slide, bool allowAutoAdvance)
    {
        if (cgFrontImage.sprite != null)
        {
            cgBackImage.sprite = cgFrontImage.sprite;
            cgBackImage.color = Color.white;
        }
        else
        {
            cgBackImage.color = Color.black;
        }

        cgFrontImage.sprite = slide.artwork;
        cgFrontImage.color = new Color(1f, 1f, 1f, 0f);

        float zStart = slide.zoomStart > 0.1f ? slide.zoomStart : 1.03f;
        float zEnd = slide.zoomEnd > 0.1f ? slide.zoomEnd : 1.12f;
        float panDuration = Mathf.Max(slide.autoHoldSeconds > 0.5f ? slide.autoHoldSeconds : 7.5f, 4.5f);

        cgFrontRect.localScale = new Vector3(zStart, zStart, 1f);
        cgFrontRect.anchoredPosition = slide.panStart;

        chapterLabel.text = string.IsNullOrEmpty(slide.chapterTag) ? "" : slide.chapterTag;
        titleLabel.text = string.IsNullOrEmpty(slide.title) ? "" : slide.title;
        bodyLabel.text = "";
        promptLabel.text = "[SPACE / CLICK: HIỆN NHANH]";

        if (slide.sfx != null) PlayOneShotSafe(slide.sfx);

        bool hasFlash = slide.flashColor.a > 0.01f;
        if (hasFlash)
            flashOverlay.color = slide.flashColor;

        string fullText = slide.narration ?? string.Empty;
        float elapsed = 0f;
        float fadeT = 0f;
        float flashT = hasFlash ? 0.55f : 0f;
        int shownChars = 0;
        bool textDone = fullText.Length == 0;
        bool advancePressed = false;
        float inputLock = 0.18f;

        while (!skipRequested && !advancePressed)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            elapsed += dt;
            if (inputLock > 0f) inputLock -= dt;

            // Crossfade new artwork in
            if (fadeT < 1f)
            {
                fadeT = Mathf.Clamp01(fadeT + dt * 2.4f);
                cgFrontImage.color = new Color(1f, 1f, 1f, fadeT);
            }

            // Flash fade out
            if (flashT > 0f)
            {
                flashT = Mathf.Max(0f, flashT - dt);
                float a = (flashT / 0.55f) * slide.flashColor.a;
                flashOverlay.color = new Color(slide.flashColor.r, slide.flashColor.g, slide.flashColor.b, a);
            }

            // Ken Burns smooth zoom & pan
            float k = Mathf.Clamp01(elapsed / panDuration);
            float smoothK = k * k * (3f - 2f * k);
            float scale = Mathf.Lerp(zStart, zEnd, smoothK);
            cgFrontRect.localScale = new Vector3(scale, scale, 1f);
            cgFrontRect.anchoredPosition = Vector2.Lerp(slide.panStart, slide.panEnd, smoothK);

            // Typewriter reveal
            if (!textDone)
            {
                int targetChars = Mathf.Min(fullText.Length, Mathf.FloorToInt(elapsed * charsPerSecond));
                if (targetChars != shownChars)
                {
                    shownChars = targetChars;
                    bodyLabel.text = fullText.Substring(0, shownChars);
                }
                if (shownChars >= fullText.Length)
                {
                    textDone = true;
                    promptLabel.text = "[SPACE / CLICK: TIẾP TỤC >>]";
                }
            }
            else
            {
                float blink = 0.55f + 0.45f * Mathf.Sin(elapsed * 5f);
                promptLabel.color = new Color(1f, 0.85f, 0.4f, blink);
                if (allowAutoAdvance && elapsed >= panDuration)
                    advancePressed = true;
            }

            if (inputLock <= 0f && WasAdvanceInputPressed())
            {
                PlayOneShotSafe(clickSfx);
                if (!textDone)
                {
                    shownChars = fullText.Length;
                    bodyLabel.text = fullText;
                    textDone = true;
                    promptLabel.text = "[SPACE / CLICK: TIẾP TỤC >>]";
                    inputLock = 0.16f;
                }
                else
                {
                    advancePressed = true;
                }
            }

            yield return null;
        }

        SetAlpha(flashOverlay, 0f);
    }

    private bool WasAdvanceInputPressed()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                skipRequested = true;
                return false;
            }
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)
                return true;
        }
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            // Ignore clicks directly on Skip button area (top-right corner)
            Vector2 mp = mouse.position.ReadValue();
            if (mp.x > Screen.width * 0.80f && mp.y > Screen.height * 0.86f)
                return false;
            return true;
        }
        return false;
    }

    private void ShowCreditsAndRank(string endingTitle)
    {
        creditsPanel.SetActive(true);
        int score = GameSession.Instance != null ? GameSession.Instance.CurrentScore : 0;
        int best = GameSession.Instance != null ? GameSession.Instance.HighScore : score;
        int hp = GameSession.Instance != null ? GameSession.Instance.PlayerHealth : 100;

        string rank;
        Color rankColor;
        if (score >= 1200)
        {
            rank = "RANK S";
            rankColor = new Color(1f, 0.85f, 0.22f, 1f);
        }
        else if (score >= 800)
        {
            rank = "RANK A";
            rankColor = new Color(1f, 0.55f, 0.2f, 1f);
        }
        else
        {
            rank = "RANK B";
            rankColor = new Color(0.75f, 0.86f, 1f, 1f);
        }

        rankBadgeText.text = rank;
        rankBadgeText.color = rankColor;
        endingSubtitleText.text = endingTitle;
        statsSummaryText.text = $"ĐIỂM SỐ: {score}   |   KỶ LỤC: {best}   |   HP CÒN LẠI: {hp}/{GameSession.MaxHealth}";
    }

    private void SwitchToEndingBgm()
    {
        if (endingBgm == null) return;
        var cam = Camera.main;
        if (cam != null && cam.TryGetComponent<AudioSource>(out var bgmSource))
        {
            if (bgmSource.clip != endingBgm)
            {
                bgmSource.clip = endingBgm;
                bgmSource.loop = true;
                bgmSource.Play();
            }
        }
    }

    private IEnumerator FadeImage(Image img, float from, float to, float duration)
    {
        float t = 0f;
        SetAlpha(img, from);
        while (t < duration)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            SetAlpha(img, Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
            yield return null;
        }
        SetAlpha(img, to);
    }

    private static void SetAlpha(Image img, float a)
    {
        if (img == null) return;
        Color c = img.color;
        img.color = new Color(c.r, c.g, c.b, a);
    }

    private void PlayOneShotSafe(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    private void EnsureOverlayBuilt()
    {
        if (rootObj != null) return;

        Transform canvasParent = transform;
        Canvas c = GetComponentInParent<Canvas>();
        if (c != null) canvasParent = c.transform;

        rootObj = new GameObject("CutsceneOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        rootObj.transform.SetParent(canvasParent, false);
        StretchFull(rootObj.GetComponent<RectTransform>());
        rootGroup = rootObj.GetComponent<CanvasGroup>();
        var bg = rootObj.GetComponent<Image>();
        bg.color = Color.black;
        bg.raycastTarget = true;

        // CG Viewport (clipped inside letterbox area)
        var viewport = new GameObject("CGViewport", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(rootObj.transform, false);
        var vpRect = viewport.GetComponent<RectTransform>();
        vpRect.anchorMin = Vector2.zero;
        vpRect.anchorMax = Vector2.one;
        vpRect.offsetMin = Vector2.zero;
        vpRect.offsetMax = Vector2.zero;

        cgBackImage = CreateStretchImage("CG_Back", viewport.transform, Color.black, preserveAspect: false);
        cgFrontImage = CreateStretchImage("CG_Front", viewport.transform, Color.white, preserveAspect: false);
        cgFrontRect = cgFrontImage.GetComponent<RectTransform>();

        // Cinema Letterbox Bars (top & bottom)
        var topBar = CreateImage("LetterboxTop", rootObj.transform, new Color(0.03f, 0.02f, 0.05f, 0.96f));
        var topRt = topBar.rectTransform;
        topRt.anchorMin = new Vector2(0f, 1f);
        topRt.anchorMax = new Vector2(1f, 1f);
        topRt.pivot = new Vector2(0.5f, 1f);
        topRt.sizeDelta = new Vector2(0f, 92f);

        var botBar = CreateImage("LetterboxBottom", rootObj.transform, new Color(0.03f, 0.02f, 0.05f, 0.96f));
        var botRt = botBar.rectTransform;
        botRt.anchorMin = new Vector2(0f, 0f);
        botRt.anchorMax = new Vector2(1f, 0f);
        botRt.pivot = new Vector2(0.5f, 0f);
        botRt.sizeDelta = new Vector2(0f, 230f);

        // Flash overlay (lightning / flame)
        flashOverlay = CreateStretchImage("FlashOverlay", rootObj.transform, new Color(1f, 1f, 1f, 0f), false);
        flashOverlay.raycastTarget = false;

        // Dialogue Box
        dialogueBox = new GameObject("DialogueBox", typeof(RectTransform), typeof(Image));
        dialogueBox.transform.SetParent(rootObj.transform, false);
        var dlgRt = dialogueBox.GetComponent<RectTransform>();
        dlgRt.anchorMin = new Vector2(0.07f, 0.02f);
        dlgRt.anchorMax = new Vector2(0.93f, 0.22f);
        dlgRt.offsetMin = Vector2.zero;
        dlgRt.offsetMax = Vector2.zero;
        var dlgImg = dialogueBox.GetComponent<Image>();
        dlgImg.color = new Color(0.06f, 0.05f, 0.09f, 0.88f);
        if (boardFrameSprite != null)
        {
            dlgImg.sprite = boardFrameSprite;
            dlgImg.type = Image.Type.Sliced;
            dlgImg.color = new Color(0.92f, 0.88f, 0.82f, 0.94f);
        }

        // Accent gold line on top of dialogue box
        var accentLine = CreateImage("AccentLine", dialogueBox.transform, new Color(1f, 0.62f, 0.18f, 0.95f));
        var accRt = accentLine.rectTransform;
        accRt.anchorMin = new Vector2(0.02f, 1f);
        accRt.anchorMax = new Vector2(0.98f, 1f);
        accRt.pivot = new Vector2(0.5f, 1f);
        accRt.sizeDelta = new Vector2(0f, 4f);

        chapterLabel = CreateText("ChapterTag", dialogueBox.transform, 19, TextAnchor.UpperLeft, new Color(1f, 0.72f, 0.30f, 1f), FontStyle.Bold);
        SetAnchors(chapterLabel.rectTransform, new Vector2(0.03f, 0.76f), new Vector2(0.75f, 0.96f));

        titleLabel = CreateText("SpeakerTitle", dialogueBox.transform, 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
        SetAnchors(titleLabel.rectTransform, new Vector2(0.03f, 0.52f), new Vector2(0.85f, 0.78f));

        bodyLabel = CreateText("NarrationBody", dialogueBox.transform, 25, TextAnchor.UpperLeft, new Color(0.95f, 0.94f, 0.92f, 1f), FontStyle.Normal);
        SetAnchors(bodyLabel.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.52f));

        promptLabel = CreateText("ContinuePrompt", dialogueBox.transform, 18, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.4f, 1f), FontStyle.Bold);
        SetAnchors(promptLabel.rectTransform, new Vector2(0.65f, 0.76f), new Vector2(0.97f, 0.96f));

        // Top-right SKIP Button
        var skipBtn = CreateStyledButton("BtnSkip", rootObj.transform, "BỎ QUA >>", 22, () =>
        {
            PlayOneShotSafe(clickSfx);
            skipRequested = true;
        });
        skipBtnObj = skipBtn.gameObject;
        var skipRt = skipBtn.GetComponent<RectTransform>();
        skipRt.anchorMin = new Vector2(1f, 1f);
        skipRt.anchorMax = new Vector2(1f, 1f);
        skipRt.pivot = new Vector2(1f, 1f);
        skipRt.anchoredPosition = new Vector2(-36f, -20f);
        skipRt.sizeDelta = new Vector2(210f, 54f);

        // Ending 2-Choice Panel
        BuildChoicePanel();

        // Final Rank & Rolling Credits Panel
        BuildCreditsPanel();

        // Top-most black fade overlay
        fadeOverlay = CreateStretchImage("FadeOverlay", rootObj.transform, new Color(0f, 0f, 0f, 0f), false);
        fadeOverlay.raycastTarget = false;

        rootObj.SetActive(false);
    }

    private void BuildChoicePanel()
    {
        choicePanel = new GameObject("EndingChoicePanel", typeof(RectTransform), typeof(Image));
        choicePanel.transform.SetParent(rootObj.transform, false);
        var rt = choicePanel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.20f, 0.24f);
        rt.anchorMax = new Vector2(0.80f, 0.76f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = choicePanel.GetComponent<Image>();
        img.color = new Color(0.05f, 0.04f, 0.09f, 0.88f);
        if (boardFrameSprite != null)
        {
            img.sprite = boardFrameSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.95f, 0.92f, 0.86f, 0.95f);
        }

        var header = CreateText("ChoiceTitle", choicePanel.transform, 38, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.34f, 1f), FontStyle.Bold);
        header.text = "NGÃ RẼ ĐỊNH MỆNH";
        SetAnchors(header.rectTransform, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.93f));

        var desc = CreateText("ChoiceDesc", choicePanel.transform, 24, TextAnchor.MiddleCenter, new Color(0.93f, 0.93f, 0.96f, 1f), FontStyle.Normal);
        desc.text = "Cổng Không Gian trở về thế giới thực đã rộng mở.\nKael — cậu sẽ chọn con đường nào?";
        SetAnchors(desc.rectTransform, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.75f));

        var btnReturn = CreateStyledButton("BtnEndReturn", choicePanel.transform, "BƯỚC QUA CỔNG TRỞ VỀ (TRUE ENDING)", 26, () =>
        {
            PlayOneShotSafe(clickSfx);
            selectedEndingChoice = 1;
        });
        SetAnchors(btnReturn.GetComponent<RectTransform>(), new Vector2(0.14f, 0.32f), new Vector2(0.86f, 0.50f));

        var btnStay = CreateStyledButton("BtnEndStay", choicePanel.transform, "Ở LẠI BẢO HỘ IGNISVAR (SECRET ENDING)", 26, () =>
        {
            PlayOneShotSafe(clickSfx);
            selectedEndingChoice = 2;
        });
        SetAnchors(btnStay.GetComponent<RectTransform>(), new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.28f));

        choicePanel.SetActive(false);
    }

    private void BuildCreditsPanel()
    {
        creditsPanel = new GameObject("CreditsAndRankPanel", typeof(RectTransform), typeof(Image));
        creditsPanel.transform.SetParent(rootObj.transform, false);
        StretchFull(creditsPanel.GetComponent<RectTransform>());
        creditsPanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.07f, 0.86f);

        // Top Victory + Rank Banner
        var victoryTitle = CreateText("VictoryHeader", creditsPanel.transform, 46, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.35f, 1f), FontStyle.Bold);
        victoryTitle.text = "CHIẾN THẮNG — HOÀN THÀNH CHUYẾN PHIÊU LƯU";
        SetAnchors(victoryTitle.rectTransform, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.95f));

        endingSubtitleText = CreateText("EndingSubtitle", creditsPanel.transform, 25, TextAnchor.MiddleCenter, new Color(1f, 0.65f, 0.25f, 1f), FontStyle.Bold);
        SetAnchors(endingSubtitleText.rectTransform, new Vector2(0.10f, 0.77f), new Vector2(0.90f, 0.84f));

        rankBadgeText = CreateText("RankBadge", creditsPanel.transform, 64, TextAnchor.MiddleCenter, Color.yellow, FontStyle.Bold);
        SetAnchors(rankBadgeText.rectTransform, new Vector2(0.30f, 0.64f), new Vector2(0.70f, 0.77f));

        statsSummaryText = CreateText("StatsSummary", creditsPanel.transform, 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        SetAnchors(statsSummaryText.rectTransform, new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.64f));

        // Masked Rolling Credits Window
        var scrollMask = new GameObject("CreditsMask", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        scrollMask.transform.SetParent(creditsPanel.transform, false);
        SetAnchors(scrollMask.GetComponent<RectTransform>(), new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.54f));
        scrollMask.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.42f);

        var scrollText = CreateText("RollingCreditsText", scrollMask.transform, 24, TextAnchor.MiddleCenter, new Color(0.94f, 0.92f, 0.88f, 1f), FontStyle.Normal);
        scrollText.text =
            "THIẾT KẾ GAME 2D HERO VƯỢT MÀN\n" +
            "VIÊM ĐẾ CHUYỂN SINH — FLAME KNIGHT CHRONICLES\n\n" +
            "— ĐỘI NGŨ PHÁT TRIỂN —\n" +
            "Nhóm trưởng: Nguyễn Thanh Triều\n" +
            "Học phần: Lập Trình Game (Unity 6 — C#)\n" +
            "Giảng viên hướng dẫn: ThS. Đặng Đại Việt\n\n" +
            "— CẢM ƠN ĐÃ TRẢI NGHIỆM —\n" +
            "Ngọn lửa Viêm Đế sẽ mãi bùng cháy!";
        creditsScrollRect = scrollText.rectTransform;
        creditsScrollRect.anchorMin = new Vector2(0.5f, 0.5f);
        creditsScrollRect.anchorMax = new Vector2(0.5f, 0.5f);
        creditsScrollRect.sizeDelta = new Vector2(1050f, 440f);
        creditsScrollRect.anchoredPosition = new Vector2(0f, -260f);

        // Bottom Replay & Home buttons
        var btnReplay = CreateStyledButton("BtnCreditsReplay", creditsPanel.transform, "CHƠI LẠI MÀN 3", 25, () =>
        {
            PlayOneShotSafe(clickSfx);
            IsPlaying = false;
            replayCallback?.Invoke();
        });
        SetAnchors(btnReplay.GetComponent<RectTransform>(), new Vector2(0.24f, 0.05f), new Vector2(0.48f, 0.14f));

        var btnHome = CreateStyledButton("BtnCreditsHome", creditsPanel.transform, "VỀ MENU CHÍNH", 25, () =>
        {
            PlayOneShotSafe(clickSfx);
            IsPlaying = false;
            homeCallback?.Invoke();
        });
        SetAnchors(btnHome.GetComponent<RectTransform>(), new Vector2(0.52f, 0.05f), new Vector2(0.76f, 0.14f));

        creditsPanel.SetActive(false);
    }

    private Button CreateStyledButton(string name, Transform parent, string label, int fontSize, Action onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        var btn = go.GetComponent<Button>();

        if (buttonNormalSprite != null)
        {
            img.sprite = buttonNormalSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            if (buttonHoverSprite != null || buttonPressedSprite != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = buttonHoverSprite != null ? buttonHoverSprite : buttonNormalSprite,
                    pressedSprite = buttonPressedSprite != null ? buttonPressedSprite : buttonNormalSprite,
                    selectedSprite = buttonHoverSprite != null ? buttonHoverSprite : buttonNormalSprite
                };
            }
        }
        else
        {
            img.color = new Color(0.58f, 0.20f, 0.12f, 0.95f);
        }

        var txt = CreateText("Label", go.transform, fontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        txt.text = label;
        StretchFull(txt.rectTransform);

        btn.onClick.AddListener(() => onClick?.Invoke());
        return btn;
    }

    private Image CreateStretchImage(string name, Transform parent, Color color, bool preserveAspect)
    {
        var img = CreateImage(name, parent, color);
        StretchFull(img.rectTransform);
        img.preserveAspect = preserveAspect;
        return img;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private Text CreateText(string name, Transform parent, int fontSize, TextAnchor align, Color color, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        var txt = go.GetComponent<Text>();
        txt.font = uiFont;
        txt.fontSize = fontSize;
        txt.alignment = align;
        txt.color = color;
        txt.fontStyle = style;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
        var shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return txt;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
