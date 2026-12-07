using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public sealed class FireKnightController : MonoBehaviour
{
    private static readonly int HashIsRunning = Animator.StringToHash("isRunning");
    private static readonly int HashIsGrounded = Animator.StringToHash("isGrounded");
    private static readonly int HashYVelocity = Animator.StringToHash("yVelocity");
    private static readonly int HashComboStep = Animator.StringToHash("comboStep");
    private static readonly int HashAtkTrigger = Animator.StringToHash("atkTrigger");
    private static readonly int HashSpAtkTrigger = Animator.StringToHash("spAtkTrigger");
    private static readonly int HashRollTrigger = Animator.StringToHash("rollTrigger");
    private static readonly int HashHitTrigger = Animator.StringToHash("hitTrigger");
    private static readonly int HashDieTrigger = Animator.StringToHash("dieTrigger");

    private enum BufferedAction { None, Attack, Special, Roll }

    [Header("Movement & Jump")]
    [SerializeField] private float moveSpeed = 7.2f;
    [SerializeField] private float jumpVelocity = 15.2f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float fallGravityMultiplier = 1.45f;
    [SerializeField] private float maxFallSpeed = -22f;
    [SerializeField] private float launchPadVelocityY = 20.5f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.04f);
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.56f, 0.14f);

    [Header("Roll & Combat")]
    [SerializeField] private float rollSpeed = 24f;
    [SerializeField] private float rollDuration = 0.25f;
    [SerializeField] private float rollCooldown = 0.45f;
    [SerializeField] private float comboResetWindow = 0.65f;
    [SerializeField] private float actionBufferTime = 0.15f;
    [SerializeField] private int specialManaCost = 50;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private WeaponHitbox weaponHitbox;
    [SerializeField] private ParticleSystem dashDustVfx;
    [SerializeField] private ParticleSystem landingDustVfx;
    [SerializeField] private TrailRenderer swordTrail;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip jumpSfx;
    [SerializeField] private AudioClip hitSfx;
    [SerializeField] private AudioClip pickupSfx;

    private readonly Collider2D[] groundHits = new Collider2D[1];
    private ContactFilter2D groundFilter;
    private Rigidbody2D rb;
    private Collider2D bodyCollider;

    private float baseScaleX = 1f;
    private float baseScaleY = 1f;
    private float facingSign = 1f;
    private float moveInput;

    private bool isGrounded;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private int airJumpsLeft = 1;
    private Vector3 lastSafeGroundedPos;
    private float baseGravityScale = 3.5f;

    private bool isRolling;
    private float rollTimer;
    private float rollCooldownTimer;

    private bool isAttacking;
    private float attackTimer;
    private int comboStep;
    private float comboResetTimer;
    private BufferedAction bufferedAction;
    private float actionBufferTimer;

    private float hitInvulnTimer;
    private float hitStunTimer;
    private float flashTimer;
    private bool isDead;

    public bool IsInvulnerable => isRolling || hitInvulnTimer > 0f || isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        baseGravityScale = rb.gravityScale > 0.1f ? rb.gravityScale : 3.5f;
        bodyCollider = GetComponent<Collider2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<WeaponHitbox>();

        baseScaleX = Mathf.Abs(transform.localScale.x);
        baseScaleY = Mathf.Abs(transform.localScale.y);
        if (baseScaleX < 0.01f) baseScaleX = 1f;
        if (baseScaleY < 0.01f) baseScaleY = 1f;

        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground", "Default");

        groundFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = groundLayer,
            useTriggers = false
        };
        lastSafeGroundedPos = transform.position;
    }

    private void StartRoll()
    {
        if (Mathf.Abs(moveInput) > 0.01f)
        {
            facingSign = moveInput > 0f ? 1f : -1f;
            transform.localScale = new Vector3(facingSign * baseScaleX, baseScaleY, 1f);
        }
        isRolling = true;
        isAttacking = false;
        bufferedAction = BufferedAction.None;
        rollTimer = rollDuration;
        rollCooldownTimer = rollCooldown;
        if (dashDustVfx != null) dashDustVfx.Play();
        if (swordTrail != null) swordTrail.emitting = false;
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        if (animator != null)
        {
            animator.ResetTrigger(HashAtkTrigger);
            animator.ResetTrigger(HashSpAtkTrigger);
            animator.SetTrigger(HashRollTrigger);
        }
    }

    private void EndRoll()
    {
        isRolling = false;
    }

    private void Update()
    {
        if (isDead) return;
        if (GameSession.Instance != null && GameSession.Instance.IsPaused) return;

        UpdateTimers();
        CheckGround();
        ReadInput();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (isDead) return;
        if (GameSession.Instance != null && GameSession.Instance.IsPaused) return;

        if (isRolling)
        {
            rb.linearVelocity = new Vector2(facingSign * rollSpeed, 0f);
            return;
        }

        if (hitStunTimer > 0f) return;

        float targetVelX = moveInput * moveSpeed;
        if (isAttacking && isGrounded) targetVelX *= 0.25f;
        rb.gravityScale = (!isGrounded && rb.linearVelocity.y < -0.1f) ? baseGravityScale * fallGravityMultiplier : baseGravityScale;
        float vy = Mathf.Max(rb.linearVelocity.y, maxFallSpeed);
        rb.linearVelocity = new Vector2(targetVelX, vy);
    }

    private void UpdateTimers()
    {
        float dt = Time.deltaTime;
        if (rollCooldownTimer > 0f) rollCooldownTimer -= dt;
        if (hitInvulnTimer > 0f) hitInvulnTimer -= dt;
        if (hitStunTimer > 0f) hitStunTimer -= dt;
        if (jumpBufferTimer > 0f) jumpBufferTimer -= dt;
        if (actionBufferTimer > 0f)
        {
            actionBufferTimer -= dt;
            if (actionBufferTimer <= 0f) bufferedAction = BufferedAction.None;
        }

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f && spriteRenderer != null)
                spriteRenderer.color = Color.white;
        }
        else if (hitInvulnTimer > 0f && spriteRenderer != null)
        {
            float a = Mathf.PingPong(Time.time * 16f, 1f) > 0.45f ? 1f : 0.45f;
            spriteRenderer.color = new Color(1f, 1f, 1f, a);
        }
        else if (spriteRenderer != null && spriteRenderer.color.a < 0.99f)
        {
            spriteRenderer.color = Color.white;
        }

        if (isRolling)
        {
            rollTimer -= dt;
            if (rollTimer <= 0f) EndRoll();
        }

        if (isAttacking)
        {
            attackTimer -= dt;
            if (attackTimer <= 0f)
            {
                isAttacking = false;
                if (swordTrail != null) swordTrail.emitting = false;
                if (weaponHitbox != null) weaponHitbox.DisableHitbox();
            }
            else if (isGrounded && comboStep == 4)
            {
                isAttacking = false;
                attackTimer = 0f;
                if (swordTrail != null) swordTrail.emitting = false;
                if (weaponHitbox != null) weaponHitbox.DisableHitbox();
            }
        }

        if (comboResetTimer > 0f)
        {
            comboResetTimer -= dt;
            if (comboResetTimer <= 0f) comboStep = 0;
        }
    }

    private void CheckGround()
    {
        Vector2 center = (Vector2)transform.position + groundCheckOffset;
        bool nowGrounded = Physics2D.OverlapBox(center, groundCheckSize, 0f, groundFilter, groundHits) > 0;
        if (nowGrounded)
        {
            if (!isGrounded && rb.linearVelocity.y < -4f && landingDustVfx != null)
                landingDustVfx.Play();
            coyoteTimer = coyoteTime;
            airJumpsLeft = 1;
            lastSafeGroundedPos = transform.position;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }
        isGrounded = nowGrounded;
    }

    private void ReadInput()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null) return;

        float rawX = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) rawX -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) rawX += 1f;
        moveInput = rawX;

        if (!isRolling && !isAttacking && hitStunTimer <= 0f && Mathf.Abs(moveInput) > 0.01f)
        {
            facingSign = moveInput > 0f ? 1f : -1f;
            transform.localScale = new Vector3(facingSign * baseScaleX, baseScaleY, 1f);
        }

        bool jumpPressed = kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
        if (jumpPressed) jumpBufferTimer = jumpBufferTime;

        bool jumpReleased = kb.wKey.wasReleasedThisFrame || kb.spaceKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame;
        if (jumpReleased && rb.linearVelocity.y > 0f && !isRolling)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.55f);

        if (jumpBufferTimer > 0f && !isRolling && hitStunTimer <= 0f)
        {
            if (coyoteTimer > 0f)
            {
                ExecuteJump();
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
            }
            else if (airJumpsLeft > 0)
            {
                airJumpsLeft--;
                ExecuteJump();
                jumpBufferTimer = 0f;
            }
        }

        bool rollPressed = kb.kKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
        bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool atkPressed = kb.jKey.wasPressedThisFrame || (!pointerOverUi && mouse != null && mouse.leftButton.wasPressedThisFrame);
        bool spPressed = kb.uKey.wasPressedThisFrame || (!pointerOverUi && mouse != null && mouse.rightButton.wasPressedThisFrame);

        if (rollPressed) { bufferedAction = BufferedAction.Roll; actionBufferTimer = actionBufferTime; }
        else if (spPressed) { bufferedAction = BufferedAction.Special; actionBufferTimer = actionBufferTime; }
        else if (atkPressed) { bufferedAction = BufferedAction.Attack; actionBufferTimer = actionBufferTime; }

        if (!isRolling && hitStunTimer <= 0f)
        {
            if (bufferedAction == BufferedAction.Roll && rollCooldownTimer <= 0f)
            {
                StartRoll();
                return;
            }
            if (!isAttacking)
            {
                if (bufferedAction == BufferedAction.Special)
                {
                    bufferedAction = BufferedAction.None;
                    TrySpecialAttack();
                }
                else if (bufferedAction == BufferedAction.Attack)
                {
                    bufferedAction = BufferedAction.None;
                    StartNormalAttack();
                }
            }
        }
    }

    private void ExecuteJump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
        if (sfxSource != null && jumpSfx != null) sfxSource.PlayOneShot(jumpSfx);
    }

    private void StartNormalAttack()
    {
        if (Mathf.Abs(moveInput) > 0.01f)
        {
            facingSign = moveInput > 0f ? 1f : -1f;
            transform.localScale = new Vector3(facingSign * baseScaleX, baseScaleY, 1f);
        }
        isAttacking = true;
        if (swordTrail != null) swordTrail.emitting = true;
        if (!isGrounded)
        {
            comboStep = 4;
            attackTimer = 0.28f;
            if (weaponHitbox != null) weaponHitbox.ConfigureSwing(25, false, 5.5f);
        }
        else
        {
            comboStep = (comboStep >= 1 && comboStep < 3 && comboResetTimer > 0f) ? comboStep + 1 : 1;
            int dmg = comboStep == 1 ? 20 : (comboStep == 2 ? 25 : 40);
            float kb = comboStep == 3 ? 8.5f : 4.5f;
            attackTimer = comboStep == 3 ? 0.36f : 0.26f;
            comboResetTimer = comboResetWindow;
            if (weaponHitbox != null) weaponHitbox.ConfigureSwing(dmg, false, kb);
        }

        if (animator != null)
        {
            animator.SetInteger(HashComboStep, comboStep);
            animator.SetTrigger(HashAtkTrigger);
        }
    }

    private void TrySpecialAttack()
    {
        if (GameSession.Instance == null || !GameSession.Instance.TrySpendMana(specialManaCost)) return;

        isAttacking = true;
        attackTimer = 0.46f;
        comboStep = 0;
        if (swordTrail != null) swordTrail.emitting = true;
        if (weaponHitbox != null) weaponHitbox.ConfigureSwing(75, true, 11f);
        if (CameraFollow2D.Instance != null) CameraFollow2D.Instance.TriggerShake(0.22f, 0.28f);

        if (animator != null)
            animator.SetTrigger(HashSpAtkTrigger);
    }

    public void TakeDamage(int damage, Vector2 sourcePos)
    {
        if (IsInvulnerable || damage <= 0) return;

        if (GameSession.Instance != null)
            GameSession.Instance.ApplyDamage(damage);

        int currentHp = GameSession.Instance != null ? GameSession.Instance.PlayerHealth : 0;
        if (sfxSource != null && hitSfx != null) sfxSource.PlayOneShot(hitSfx);

        if (currentHp <= 0)
        {
            PlayerDead();
            return;
        }

        isAttacking = false;
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();

        hitInvulnTimer = 0.7f;
        hitStunTimer = 0.2f;
        flashTimer = 0.14f;
        if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);

        float pushDir = transform.position.x >= sourcePos.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(pushDir * 6.5f, 5f);

        if (animator != null)
        {
            animator.ResetTrigger(HashAtkTrigger);
            animator.ResetTrigger(HashSpAtkTrigger);
            animator.SetTrigger(HashHitTrigger);
        }
    }

    private void PlayerDead()
    {
        isDead = true;
        isRolling = false;
        isAttacking = false;
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;

        if (weaponHitbox != null)
        {
            weaponHitbox.DisableHitbox();
            weaponHitbox.enabled = false;
        }
        if (swordTrail != null) swordTrail.emitting = false;
        if (bodyCollider != null) bodyCollider.enabled = false;

        if (animator != null)
        {
            animator.ResetTrigger(HashAtkTrigger);
            animator.ResetTrigger(HashSpAtkTrigger);
            animator.ResetTrigger(HashRollTrigger);
            animator.ResetTrigger(HashHitTrigger);
            animator.SetBool(HashIsRunning, false);
            animator.SetTrigger(HashDieTrigger);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthBar(0, GameSession.MaxHealth);
            UIManager.Instance.ShowGameOverDelayed(1.0f);
        }
        enabled = false;
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SetBool(HashIsRunning, Mathf.Abs(moveInput) > 0.05f && !isRolling);
        animator.SetBool(HashIsGrounded, isGrounded);
        animator.SetFloat(HashYVelocity, rb.linearVelocity.y);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        if (other.CompareTag("Rune"))
        {
            Destroy(other.gameObject);
            if (sfxSource != null && pickupSfx != null) sfxSource.PlayOneShot(pickupSfx);
            if (StagePortal.Instance != null) StagePortal.Instance.CollectRune();
        }
        else if (other.CompareTag("Potion"))
        {
            Destroy(other.gameObject);
            if (sfxSource != null && pickupSfx != null) sfxSource.PlayOneShot(pickupSfx);
            if (GameSession.Instance != null) GameSession.Instance.Heal(25);
        }
        else if (other.CompareTag("LaunchPad"))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, launchPadVelocityY);
            airJumpsLeft = 1;
            if (sfxSource != null && jumpSfx != null) sfxSource.PlayOneShot(jumpSfx);
        }
        else if (other.CompareTag("Hazard"))
        {
            hitInvulnTimer = 0f;
            TakeDamage(25, transform.position);
            if (!isDead)
            {
                rb.linearVelocity = Vector2.zero;
                transform.position = lastSafeGroundedPos + Vector3.up * 0.4f;
            }
        }
    }
}
