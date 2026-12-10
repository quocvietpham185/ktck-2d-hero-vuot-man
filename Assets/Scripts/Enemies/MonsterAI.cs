using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Animator), typeof(Rigidbody2D))]
public sealed class MonsterAI : MonoBehaviour
{
    public enum EnemyKind { Mushroom, Goblin, FlyingEye, MalakorBoss }

    private static readonly int HashIsMoving = Animator.StringToHash("isMoving");
    private static readonly int HashAtkTrigger = Animator.StringToHash("atkTrigger");
    private static readonly int HashAtkIndex = Animator.StringToHash("atkIndex");
    private static readonly int HashIsShield = Animator.StringToHash("isShield");
    private static readonly int HashHitTrigger = Animator.StringToHash("hitTrigger");
    private static readonly int HashDieTrigger = Animator.StringToHash("dieTrigger");

    [Header("Identity & Stats")]
    [SerializeField] private EnemyKind kind = EnemyKind.Mushroom;
    [SerializeField] private int maxHealth = 60;
    [SerializeField] private int contactDamage = 15;
    [SerializeField] private float moveSpeed = 2.6f;
    [SerializeField] private float wakeRange = 14f;
    [SerializeField] private float attackRange = 6.5f;
    [SerializeField] private float attackCooldown = 2.0f;
    [SerializeField] private int scoreReward = 50;

    [Header("Projectiles & Boss Setup")]
    [SerializeField] private Projectile2D projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private MonsterAI flyingEyeSummonPrefab;
    [SerializeField] private Transform worldHpBarCanvas;
    [SerializeField] private UnityEngine.UI.Image worldHpFill;
    [SerializeField] private GameObject[] arenaGates;
    [SerializeField] private Vector2 bossArenaCenter;

    [Header("Audio & VFX")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip attackSfx;
    [SerializeField] private AudioClip shieldClangSfx;
    [SerializeField] private AudioClip bossRoarSfx;
    [SerializeField] private ParticleSystem deathBurstVfx;

    private readonly Collider2D[] meleeHitBuf = new Collider2D[2];
    private readonly RaycastHit2D[] rayBuf = new RaycastHit2D[1];
    private ContactFilter2D playerFilter;
    private ContactFilter2D groundFilter;

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private Transform playerTransform;
    private FireKnightController playerController;

    private int currentHealth;
    private float baseScaleX = 1f;
    private float baseScaleY = 1f;
    private float facingSign = 1f;

    private bool isVisible;
    private bool isAwake;
    private bool isDead;
    private float actionTimer;
    private float attackPauseTimer;
    private float pendingRangedShotTimer;
    private Vector2 pendingShotDirOrVel;
    private float pendingShotSpeed;
    private float hitStunTimer;
    private float flashTimer;

    // Malakor Boss state
    private bool bossFightStarted;
    private bool hasLeftGateBound;
    private float leftGateClearX;
    private bool isPhaseTwo;
    private bool isShielding;
    private float shieldTimer;
    private float stunTimer;
    private int bossSwingCounter;
    private float pendingBossHitTimer;
    private bool pendingShieldAfterHit;
    private bool shownShieldHint;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        currentHealth = maxHealth;
        baseScaleX = Mathf.Abs(transform.localScale.x);
        baseScaleY = Mathf.Abs(transform.localScale.y);
        if (baseScaleX < 0.01f) baseScaleX = 1f;
        if (baseScaleY < 0.01f) baseScaleY = 1f;

        if (kind == EnemyKind.FlyingEye)
        {
            rb.gravityScale = 0f;
        }
        else
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        playerFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = LayerMask.GetMask("Player"),
            useTriggers = false
        };
        groundFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = LayerMask.GetMask("Ground", "Default"),
            useTriggers = false
        };

        if (arenaGates != null)
        {
            for (int i = 0; i < arenaGates.Length; i++)
            {
                var gate = arenaGates[i];
                if (gate == null) continue;
                if (kind == EnemyKind.MalakorBoss && gate.transform.position.x < transform.position.x)
                {
                    var gateCol = gate.GetComponent<Collider2D>();
                    float clearX = (gateCol != null && gateCol.bounds.size.x > 0.01f)
                        ? gateCol.bounds.max.x + 0.65f
                        : gate.transform.position.x + 1.25f;
                    leftGateClearX = hasLeftGateBound ? Mathf.Max(leftGateClearX, clearX) : clearX;
                    hasLeftGateBound = true;
                }
                gate.SetActive(false);
            }
        }
        if (worldHpBarCanvas != null && kind != EnemyKind.MalakorBoss)
            worldHpBarCanvas.gameObject.SetActive(false);
        UpdateBossBars();
    }

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
            playerController = p.GetComponent<FireKnightController>();
        }
    }

    private void OnBecameVisible() => isVisible = true;
    private void OnBecameInvisible() => isVisible = false;

    private void Update()
    {
        if (isDead || playerTransform == null) return;
        if (GameSession.Instance != null && GameSession.Instance.IsPaused) return;

        float dt = Time.deltaTime;
        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f)
                spriteRenderer.color = isPhaseTwo ? new Color(1f, 0.6f, 0.65f, 1f) : Color.white;
        }
        if (hitStunTimer > 0f) { hitStunTimer -= dt; return; }
        if (stunTimer > 0f)
        {
            stunTimer -= dt;
            if (kind == EnemyKind.MalakorBoss) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        Vector2 toPlayer = playerTransform.position - transform.position;
        float sqrDist = toPlayer.sqrMagnitude;
        if (!isAwake)
        {
            bool insideBossArena = kind != EnemyKind.MalakorBoss || !hasLeftGateBound || playerTransform.position.x >= leftGateClearX;
            if ((isVisible || kind == EnemyKind.MalakorBoss) && insideBossArena && sqrDist <= wakeRange * wakeRange)
                WakeUp();
            else
                return;
        }

        if (actionTimer > 0f) actionTimer -= dt;
        if (attackPauseTimer > 0f) attackPauseTimer -= dt;
        if (pendingRangedShotTimer > 0f)
        {
            pendingRangedShotTimer -= dt;
            if (pendingRangedShotTimer <= 0f)
                SpawnProjectile(pendingShotDirOrVel, pendingShotSpeed);
        }

        switch (kind)
        {
            case EnemyKind.Mushroom: TickMushroom(toPlayer, sqrDist); break;
            case EnemyKind.Goblin: TickGoblin(toPlayer, sqrDist); break;
            case EnemyKind.FlyingEye: TickFlyingEye(toPlayer, sqrDist, dt); break;
            case EnemyKind.MalakorBoss: TickMalakor(toPlayer, sqrDist, dt); break;
        }
        CheckBodyContactDamage();
    }

    private void CheckBodyContactDamage()
    {
        if (bodyCollider == null || !bodyCollider.enabled || stunTimer > 0f) return;
        var bounds = bodyCollider.bounds;
        if (Physics2D.OverlapBox(bounds.center, bounds.size * 0.9f, 0f, playerFilter, meleeHitBuf) > 0)
        {
            if (playerController != null) playerController.TakeDamage(contactDamage, transform.position);
        }
    }

    private void WakeUp()
    {
        isAwake = true;
        if (kind == EnemyKind.MalakorBoss && !bossFightStarted)
        {
            bossFightStarted = true;
            attackPauseTimer = 1.1f;
            actionTimer = 1.35f;
            if (arenaGates != null)
                for (int i = 0; i < arenaGates.Length; i++)
                    if (arenaGates[i] != null) arenaGates[i].SetActive(true);
            if (CameraFollow2D.Instance != null)
                CameraFollow2D.Instance.LockToBossArena(bossArenaCenter);
            if (audioSource != null && bossRoarSfx != null)
                audioSource.PlayOneShot(bossRoarSfx);
            UpdateBossBars();
        }
    }

    private void FacePlayer(float dx)
    {
        if (Mathf.Abs(dx) < 0.08f) return;
        facingSign = dx >= 0f ? 1f : -1f;
        transform.localScale = new Vector3(facingSign * baseScaleX, baseScaleY, 1f);

        if (worldHpBarCanvas != null)
        {
            var s = worldHpBarCanvas.localScale;
            worldHpBarCanvas.localScale = new Vector3(Mathf.Abs(s.x) * facingSign, s.y, s.z);
        }
    }

    private bool HasGroundAhead()
    {
        bool grounded = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.25f, Vector2.down, groundFilter, rayBuf, 0.55f) > 0;
        if (!grounded) return true;
        Vector2 aheadOrigin = (Vector2)transform.position + new Vector2(facingSign * 0.72f, 0.35f);
        return Physics2D.Raycast(aheadOrigin, Vector2.down, groundFilter, rayBuf, 1.3f) > 0;
    }

    private void TickMushroom(Vector2 toPlayer, float sqrDist)
    {
        if (attackPauseTimer > 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            return;
        }
        FacePlayer(toPlayer.x);
        if (sqrDist <= attackRange * attackRange && actionTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            animator.SetTrigger(HashAtkTrigger);
            pendingShotDirOrVel = new Vector2(facingSign, 0f);
            pendingShotSpeed = 7f;
            pendingRangedShotTimer = 0.22f;
            attackPauseTimer = 0.42f;
            actionTimer = attackCooldown;
        }
        else if (sqrDist > 2.2f * 2.2f && HasGroundAhead())
        {
            rb.linearVelocity = new Vector2(facingSign * moveSpeed, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, true);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
        }
    }

    private void TickGoblin(Vector2 toPlayer, float sqrDist)
    {
        if (attackPauseTimer > 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            return;
        }
        FacePlayer(toPlayer.x);
        if (sqrDist <= attackRange * attackRange && actionTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            animator.SetTrigger(HashAtkTrigger);
            Vector2 delta = (Vector2)(playerTransform.position - SpawnOrigin());
            float flightT = Mathf.Clamp(Mathf.Abs(delta.x) / 8.0f, 0.48f, 1.0f);
            float g = Mathf.Abs(Physics2D.gravity.y) * 1.9f;
            float vx = Mathf.Clamp(delta.x / flightT, -8.5f, 8.5f);
            float vy = Mathf.Clamp((delta.y + 0.5f * g * flightT * flightT) / flightT, 4.2f, 10.5f);
            pendingShotDirOrVel = new Vector2(vx, vy);
            pendingShotSpeed = 1f;
            pendingRangedShotTimer = 0.22f;
            attackPauseTimer = 0.45f;
            actionTimer = attackCooldown;
        }
        else if (sqrDist > 3.5f * 3.5f && HasGroundAhead())
        {
            rb.linearVelocity = new Vector2(facingSign * moveSpeed, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, true);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
        }
    }

    private void TickFlyingEye(Vector2 toPlayer, float sqrDist, float dt)
    {
        if (attackPauseTimer > 0f) return;
        FacePlayer(toPlayer.x);
        Vector2 desiredOffset = new Vector2(toPlayer.x, toPlayer.y + 1.4f);
        if (desiredOffset.sqrMagnitude > 4.2f * 4.2f)
            transform.Translate(desiredOffset.normalized * (moveSpeed * dt), Space.World);

        if (sqrDist <= attackRange * attackRange && actionTimer <= 0f)
        {
            animator.SetTrigger(HashAtkTrigger);
            pendingShotDirOrVel = (playerTransform.position + Vector3.up * 0.65f - SpawnOrigin()).normalized;
            pendingShotSpeed = 8.5f;
            pendingRangedShotTimer = 0.20f;
            attackPauseTimer = 0.38f;
            actionTimer = attackCooldown;
        }
    }

    private void TickMalakor(Vector2 toPlayer, float sqrDist, float dt)
    {
        if (attackPauseTimer > 0f)
        {
            FacePlayer(toPlayer.x);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            return;
        }

        if (pendingBossHitTimer > 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            pendingBossHitTimer -= dt;
            if (pendingBossHitTimer <= 0f)
            {
                PerformBossMeleeHit();
                if (pendingShieldAfterHit)
                {
                    pendingShieldAfterHit = false;
                    isShielding = true;
                    shieldTimer = 2.6f;
                    animator.SetBool(HashIsShield, true);
                    if (!shownShieldHint && UIManager.Instance != null)
                    {
                        shownShieldHint = true;
                        UIManager.Instance.ShowHint("BOSS DỰNG KHIÊN! LĂN RA SAU LƯNG (K/Shift) HOẶC PHÁ KHIÊN (U/RMB)!", 2.8f);
                    }
                }
            }
            return;
        }

        if (isShielding)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
            shieldTimer -= dt;
            if (shieldTimer <= 0f)
            {
                isShielding = false;
                animator.SetBool(HashIsShield, false);
                actionTimer = 0.6f;
            }
            return;
        }

        FacePlayer(toPlayer.x);
        float mult = isPhaseTwo ? 1.35f : 1f;

        if (sqrDist > 2.4f * 2.4f)
        {
            rb.linearVelocity = new Vector2(facingSign * moveSpeed * mult, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, true);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetBool(HashIsMoving, false);
        }

        if (actionTimer > 0f) return;

        if (isPhaseTwo && bossSwingCounter % 3 == 2)
        {
            animator.SetInteger(HashAtkIndex, 3);
            animator.SetTrigger(HashAtkTrigger);
            SpawnProjectile(new Vector2(facingSign, 0f), 9.5f);
            if (audioSource != null && attackSfx != null) audioSource.PlayOneShot(attackSfx);
            bossSwingCounter++;
            actionTimer = 1.4f;
            return;
        }

        if (sqrDist <= 2.9f * 2.9f)
        {
            int swingType = (bossSwingCounter % 2) + 1;
            animator.SetInteger(HashAtkIndex, swingType);
            animator.SetTrigger(HashAtkTrigger);
            if (audioSource != null && attackSfx != null) audioSource.PlayOneShot(attackSfx);
            bossSwingCounter++;
            pendingBossHitTimer = 0.22f;
            pendingShieldAfterHit = !isPhaseTwo && bossSwingCounter % 2 == 0;
            actionTimer = isPhaseTwo ? 1.05f : 1.55f;
        }
    }

    private void PerformBossMeleeHit()
    {
        Vector2 boxCenter = (Vector2)transform.position + new Vector2(facingSign * 1.45f, 1.1f);
        if (Physics2D.OverlapBox(boxCenter, new Vector2(2.3f, 2.0f), 0f, playerFilter, meleeHitBuf) > 0)
        {
            if (playerController != null) playerController.TakeDamage(25, transform.position);
        }
    }

    private Vector3 SpawnOrigin() => firePoint != null ? firePoint.position : transform.position + Vector3.up * 0.7f;

    private void SpawnProjectile(Vector2 dirOrVel, float speed)
    {
        if (projectilePrefab == null) return;
        var proj = Instantiate(projectilePrefab, SpawnOrigin(), Quaternion.identity);
        proj.Initialize(dirOrVel, speed);
    }

    public bool TakeDamage(int damage, bool isHeavySpecial, Vector2 attackerPos, float knockback)
    {
        if (isDead) return false;

        if (kind == EnemyKind.MalakorBoss && isShielding)
        {
            Vector2 facing = new Vector2(facingSign, 0f);
            Vector2 toAttacker = (attackerPos - (Vector2)transform.position).normalized;
            bool hitFromFront = Vector2.Dot(facing, toAttacker) > 0.1f;

            if (isHeavySpecial)
            {
                isShielding = false;
                pendingShieldAfterHit = false;
                pendingBossHitTimer = 0f;
                animator.SetBool(HashIsShield, false);
                stunTimer = 2.0f;
                if (audioSource != null && shieldClangSfx != null) audioSource.PlayOneShot(shieldClangSfx);
                if (UIManager.Instance != null) UIManager.Instance.ShowHint("VỠ KHIÊN! MA VƯƠNG BỊ CHOÁNG 2 GIÂY!", 1.8f);
            }
            else if (hitFromFront)
            {
                if (audioSource != null && shieldClangSfx != null) audioSource.PlayOneShot(shieldClangSfx);
                return false;
            }
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        flashTimer = 0.12f;
        spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);
        UpdateBossBars();

        if (kind == EnemyKind.MalakorBoss)
        {
            if (!isPhaseTwo && currentHealth > 0 && currentHealth <= maxHealth / 2)
                EnterPhaseTwo();
        }

        if (currentHealth <= 0)
        {
            Die();
            return true;
        }

        if (kind != EnemyKind.FlyingEye && kind != EnemyKind.MalakorBoss)
        {
            hitStunTimer = 0.18f;
            float pushDir = transform.position.x >= attackerPos.x ? 1f : -1f;
            rb.linearVelocity = new Vector2(pushDir * knockback, 2.5f);
        }
        animator.SetTrigger(HashHitTrigger);
        return true;
    }

    private void EnterPhaseTwo()
    {
        isPhaseTwo = true;
        isShielding = false;
        pendingShieldAfterHit = false;
        pendingBossHitTimer = 0f;
        animator.SetBool(HashIsShield, false);
        spriteRenderer.color = new Color(1f, 0.6f, 0.65f, 1f);
        if (audioSource != null && bossRoarSfx != null) audioSource.PlayOneShot(bossRoarSfx);
        if (UIManager.Instance != null) UIManager.Instance.ShowHint("MA VƯƠNG NỔI GIẬN — GIAI ĐOẠN 2: VẠN KIẾM QUY TÔNG!", 2.5f);

        if (flyingEyeSummonPrefab != null)
        {
            Instantiate(flyingEyeSummonPrefab, transform.position + new Vector3(-4f, 3.2f, 0f), Quaternion.identity);
            Instantiate(flyingEyeSummonPrefab, transform.position + new Vector3(4f, 3.2f, 0f), Quaternion.identity);
        }
    }

    private void Die()
    {
        isDead = true;
        pendingBossHitTimer = 0f;
        pendingRangedShotTimer = 0f;
        pendingShieldAfterHit = false;
        if (deathBurstVfx != null) deathBurstVfx.Play();
        rb.linearVelocity = Vector2.zero;
        if (kind == EnemyKind.FlyingEye) rb.gravityScale = 1f;
        if (bodyCollider != null) bodyCollider.enabled = false;
        animator.ResetTrigger(HashAtkTrigger);
        animator.ResetTrigger(HashHitTrigger);
        animator.SetBool(HashIsMoving, false);
        animator.SetBool(HashIsShield, false);
        animator.SetTrigger(HashDieTrigger);

        if (GameSession.Instance != null) GameSession.Instance.AddScore(scoreReward);

        if (kind == EnemyKind.MalakorBoss)
        {
            UpdateBossBars();
            if (arenaGates != null)
                for (int i = 0; i < arenaGates.Length; i++)
                    if (arenaGates[i] != null) arenaGates[i].SetActive(false);
            if (CameraFollow2D.Instance != null)
            {
                CameraFollow2D.Instance.UnlockBossArena();
                CameraFollow2D.Instance.TriggerSlowMotion(0.25f, 0.8f);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideBossBar();
                UIManager.Instance.ShowVictoryDelayed(0.8f);
            }
        }
        else
        {
            if (worldHpBarCanvas != null) worldHpBarCanvas.gameObject.SetActive(false);
            Destroy(gameObject, 0.65f);
        }
    }

    private void UpdateBossBars()
    {
        float ratio = maxHealth > 0 ? Mathf.Clamp01((float)currentHealth / maxHealth) : 0f;
        if (worldHpFill != null) worldHpFill.fillAmount = ratio;
        if (kind != EnemyKind.MalakorBoss)
        {
            if (worldHpBarCanvas != null)
                worldHpBarCanvas.gameObject.SetActive(!isDead && currentHealth < maxHealth);
            return;
        }
        if (bossFightStarted && UIManager.Instance != null)
            UIManager.Instance.ShowBossBar("MALAKOR — BONE SOVEREIGN", currentHealth, maxHealth);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead || stunTimer > 0f || !collision.collider.CompareTag("Player")) return;
        if (playerController != null) playerController.TakeDamage(contactDamage, transform.position);
    }
}
