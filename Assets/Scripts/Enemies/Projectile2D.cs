using UnityEngine;

public sealed class Projectile2D : MonoBehaviour
{
    public enum ProjectileKind { MushroomSpore, GoblinBomb, EyeBeam, BossSword }

    private static readonly int HashExplode = Animator.StringToHash("explode");
    private static readonly Collider2D[] OverlapBuf = new Collider2D[8];

    [SerializeField] private ProjectileKind kind = ProjectileKind.MushroomSpore;
    [SerializeField] private int damage = 15;
    [SerializeField] private float lifeSeconds = 4f;
    [SerializeField] private float bombFuseSeconds = 1.35f;
    [SerializeField] private float bombRadius = 2.0f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip fuseSfx;
    [SerializeField] private AudioClip explodeSfx;
    [SerializeField] private ParticleSystem impactVfx;

    private Animator animator;
    private ContactFilter2D playerFilter;
    private Vector2 moveVec;
    private float moveSpeed;
    private bool exploded;
    private float timer;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        playerFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = LayerMask.GetMask("Player"),
            useTriggers = false
        };
    }

    private void Start()
    {
        Destroy(gameObject, lifeSeconds);
        if (kind == ProjectileKind.GoblinBomb && audioSource != null && fuseSfx != null)
            audioSource.PlayOneShot(fuseSfx);
    }

    public void Initialize(Vector2 directionOrVelocity, float speed)
    {
        if (kind == ProjectileKind.GoblinBomb)
        {
            if (TryGetComponent<Rigidbody2D>(out var rb))
                rb.linearVelocity = directionOrVelocity;
            return;
        }

        moveVec = directionOrVelocity.sqrMagnitude > 0.001f ? directionOrVelocity.normalized : Vector2.right;
        moveSpeed = speed;
        if (Mathf.Abs(moveVec.x) > 0.05f)
        {
            var s = transform.localScale;
            transform.localScale = new Vector3(Mathf.Abs(s.x) * (moveVec.x >= 0f ? 1f : -1f), s.y, s.z);
        }
    }

    private void Update()
    {
        if (GameSession.Instance != null && GameSession.Instance.IsPaused) return;

        if (kind == ProjectileKind.GoblinBomb)
        {
            if (exploded) return;
            timer += Time.deltaTime;
            if (timer >= bombFuseSeconds)
                ExplodeBomb();
            return;
        }

        transform.Translate(moveVec * (moveSpeed * Time.deltaTime), Space.World);
    }

    private void ExplodeBomb()
    {
        exploded = true;
        if (TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
        }
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
        if (animator != null) animator.SetTrigger(HashExplode);
        if (impactVfx != null) impactVfx.Play();
        if (audioSource != null && explodeSfx != null) audioSource.PlayOneShot(explodeSfx);

        int count = Physics2D.OverlapCircle(transform.position, bombRadius, playerFilter, OverlapBuf);
        for (int i = 0; i < count; i++)
        {
            if (OverlapBuf[i] != null && OverlapBuf[i].TryGetComponent<FireKnightController>(out var player))
                player.TakeDamage(damage, transform.position);
        }

        Destroy(gameObject, 0.48f);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (exploded || kind != ProjectileKind.GoblinBomb) return;
        if (collision.collider.CompareTag("Player"))
        {
            if (collision.collider.TryGetComponent<FireKnightController>(out var player) && !player.IsInvulnerable)
                ExplodeBomb();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (exploded || kind == ProjectileKind.GoblinBomb) return;
        if (other.CompareTag("Player") && other.TryGetComponent<FireKnightController>(out var player))
        {
            exploded = true;
            moveSpeed = 0f;
            player.TakeDamage(damage, transform.position);
            TriggerImpactAndDestroy();
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Ground") && kind != ProjectileKind.BossSword)
        {
            exploded = true;
            moveSpeed = 0f;
            TriggerImpactAndDestroy();
        }
    }

    private void TriggerImpactAndDestroy()
    {
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
        if (TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
        if (impactVfx != null)
        {
            impactVfx.Play();
            Destroy(gameObject, 0.25f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnBecameInvisible()
    {
        if (kind != ProjectileKind.GoblinBomb)
            Destroy(gameObject);
    }
}
