using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class WeaponHitbox : MonoBehaviour
{
    [SerializeField] private ParticleSystem hitSparkVfx;

    private readonly int[] hitInstanceIds = new int[16];
    private BoxCollider2D boxCollider;
    private int hitCount;
    private int currentDamage = 20;
    private bool isHeavySpecial;
    private float currentKnockback = 5f;

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;
        boxCollider.enabled = false;

        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;
    }

    public void ConfigureSwing(int damage, bool heavyBreaker, float knockbackForce)
    {
        currentDamage = damage;
        isHeavySpecial = heavyBreaker;
        currentKnockback = knockbackForce;
        hitCount = 0;
    }

    public void EnableHitbox()
    {
        hitCount = 0;
        if (boxCollider != null) boxCollider.enabled = true;
    }

    public void DisableHitbox()
    {
        if (boxCollider != null) boxCollider.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHit(other);
    }

    private void TryHit(Collider2D other)
    {
        if (boxCollider == null || !boxCollider.enabled) return;
        if (!other.CompareTag("Enemy")) return;

        int id = other.GetInstanceID();
        for (int i = 0; i < hitCount; i++)
        {
            if (hitInstanceIds[i] == id) return;
        }
        if (hitCount < hitInstanceIds.Length)
            hitInstanceIds[hitCount++] = id;

        if (other.TryGetComponent<MonsterAI>(out var monster))
        {
            bool dealt = monster.TakeDamage(currentDamage, isHeavySpecial, transform.root.position, currentKnockback);
            if (dealt)
            {
                if (hitSparkVfx != null)
                {
                    hitSparkVfx.transform.position = other.bounds.center;
                    hitSparkVfx.Play();
                }
                if (!isHeavySpecial && GameSession.Instance != null)
                    GameSession.Instance.GainMana(15);
                if (CameraFollow2D.Instance != null)
                {
                    if (isHeavySpecial || currentDamage >= 40)
                        CameraFollow2D.Instance.TriggerHitstop(isHeavySpecial ? 0.065f : 0.035f);
                    if (isHeavySpecial)
                        CameraFollow2D.Instance.TriggerShake(0.20f, 0.25f);
                    else
                        CameraFollow2D.Instance.TriggerShake(0.08f, 0.09f);
                }
            }
        }
    }
}
