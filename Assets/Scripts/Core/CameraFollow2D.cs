using System.Collections;
using UnityEngine;

public sealed class CameraFollow2D : MonoBehaviour
{
    public static CameraFollow2D Instance { get; private set; }

    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.3f);
    [SerializeField] private float lookAheadX = 1.4f;
    [SerializeField] private float lookAheadSmooth = 5.5f;
    [SerializeField] private float smoothTime = 0.14f;
    [SerializeField] private bool useBounds = true;
    [SerializeField] private Vector2 minBounds = new Vector2(-10f, -6f);
    [SerializeField] private Vector2 maxBounds = new Vector2(80f, 18f);

    private Vector3 smoothVelocity;
    private Vector3 logicalPosition;
    private Vector3 startCamPos;
    private float[] parallaxStartX;
    private float currentLookAheadX;
    private float shakeTimer;
    private float shakeMagnitude;
    private Vector2 arenaLockCenter;
    private float bossIntroTimer;
    private Coroutine timeFxCoroutine;

    [Header("Parallax (Optional)")]
    [SerializeField] private Transform[] parallaxLayers;
    [SerializeField] private float[] parallaxFactors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        logicalPosition = transform.position;
        startCamPos = transform.position;
    }

    private void Start()
    {
        if (target == null)
        {
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null) target = playerGo.transform;
        }
        if (target != null)
        {
            logicalPosition = ClampDesired(target.position);
            transform.position = logicalPosition;
            startCamPos = logicalPosition;
        }
        CacheParallaxOrigins();
    }

    public void ConfigureParallax(Transform[] layers, float[] factors)
    {
        parallaxLayers = layers;
        parallaxFactors = factors;
        CacheParallaxOrigins();
    }

    private void CacheParallaxOrigins()
    {
        if (parallaxLayers == null) return;
        parallaxStartX = new float[parallaxLayers.Length];
        for (int i = 0; i < parallaxLayers.Length; i++)
            parallaxStartX[i] = parallaxLayers[i] != null ? parallaxLayers[i].position.x : 0f;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void LockToBossArena(Vector2 center)
    {
        arenaLockCenter = center;
        bossIntroTimer = 1.25f;
    }

    public void UnlockBossArena()
    {
        bossIntroTimer = 0f;
    }

    public void TriggerShake(float duration = 0.16f, float magnitude = 0.22f)
    {
        shakeTimer = Mathf.Max(shakeTimer, duration);
        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
    }

    public void TriggerHitstop(float realDuration = 0.05f)
    {
        TriggerSlowMotion(0.05f, realDuration);
    }

    public void TriggerSlowMotion(float scale, float realDuration)
    {
        if (GameSession.Instance != null && GameSession.Instance.IsPaused) return;
        if (timeFxCoroutine != null)
            StopCoroutine(timeFxCoroutine);
        timeFxCoroutine = StartCoroutine(TimeScaleRoutine(scale, realDuration));
    }

    private IEnumerator TimeScaleRoutine(float scale, float realDuration)
    {
        Time.timeScale = scale;
        yield return new WaitForSecondsRealtime(realDuration);
        if (GameSession.Instance == null || !GameSession.Instance.IsPaused)
            Time.timeScale = 1f;
        timeFxCoroutine = null;
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (target != null)
        {
            float targetLook = Mathf.Sign(target.localScale.x) * lookAheadX;
            currentLookAheadX = Mathf.Lerp(currentLookAheadX, targetLook, dt * lookAheadSmooth);
        }

        Vector3 desired;
        if (bossIntroTimer > 0f)
        {
            if (GameSession.Instance == null || !GameSession.Instance.IsPaused)
                bossIntroTimer -= dt;
            desired = new Vector3(arenaLockCenter.x, arenaLockCenter.y, -10f);
        }
        else if (target != null)
        {
            desired = ClampDesired(target.position);
        }
        else
        {
            return;
        }

        logicalPosition = Vector3.SmoothDamp(logicalPosition, desired, ref smoothVelocity, smoothTime, Mathf.Infinity, dt);

        if (shakeTimer > 0f)
        {
            shakeTimer -= dt;
            float rx = Random.Range(-1f, 1f) * shakeMagnitude;
            float ry = Random.Range(-1f, 1f) * shakeMagnitude;
            transform.position = logicalPosition + new Vector3(rx, ry, 0f);
        }
        else
        {
            transform.position = logicalPosition;
        }

        if (parallaxLayers != null && parallaxFactors != null)
        {
            if (parallaxStartX == null || parallaxStartX.Length != parallaxLayers.Length)
                CacheParallaxOrigins();
            float dx = transform.position.x - startCamPos.x;
            int n = Mathf.Min(parallaxLayers.Length, parallaxFactors.Length);
            for (int i = 0; i < n; i++)
            {
                if (parallaxLayers[i] == null) continue;
                var p = parallaxLayers[i].position;
                parallaxLayers[i].position = new Vector3(parallaxStartX[i] + dx * parallaxFactors[i], p.y, p.z);
            }
        }
    }

    private Vector3 ClampDesired(Vector3 focus)
    {
        float x = focus.x + offset.x + currentLookAheadX;
        float y = focus.y + offset.y;
        if (useBounds)
        {
            x = Mathf.Clamp(x, minBounds.x, maxBounds.x);
            y = Mathf.Clamp(y, minBounds.y, maxBounds.y);
        }
        return new Vector3(x, y, -10f);
    }
}
