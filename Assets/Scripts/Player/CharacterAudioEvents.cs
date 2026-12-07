using UnityEngine;

public sealed class CharacterAudioEvents : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private WeaponHitbox weaponHitbox;
    [SerializeField] private AudioClip attackSfx;
    [SerializeField] private AudioClip heavyAttackSfx;
    [SerializeField] private AudioClip specialAttackSfx;
    [SerializeField] private AudioClip stepSfx;
    [SerializeField] private AudioClip rollSfx;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<WeaponHitbox>();
    }

    public void OnAnimAttackSFX()
    {
        if (audioSource != null && attackSfx != null) audioSource.PlayOneShot(attackSfx);
    }

    public void OnAnimHeavyAttackSFX()
    {
        if (audioSource != null && heavyAttackSfx != null) audioSource.PlayOneShot(heavyAttackSfx);
    }

    public void OnAnimSpecialSFX()
    {
        if (audioSource != null && specialAttackSfx != null) audioSource.PlayOneShot(specialAttackSfx);
    }

    public void OnAnimStepSFX()
    {
        if (audioSource != null && stepSfx != null) audioSource.PlayOneShot(stepSfx, 0.55f);
    }

    public void OnAnimRollSFX()
    {
        if (audioSource != null && rollSfx != null) audioSource.PlayOneShot(rollSfx);
    }

    public void OnAnimWeaponEnable()
    {
        if (weaponHitbox != null) weaponHitbox.EnableHitbox();
    }

    public void OnAnimWeaponDisable()
    {
        if (weaponHitbox != null) weaponHitbox.DisableHitbox();
    }
}
