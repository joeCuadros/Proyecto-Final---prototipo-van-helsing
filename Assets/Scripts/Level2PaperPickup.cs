using UnityEngine;

public sealed class Level2PaperPickup : MonoBehaviour
{
    public bool Collected { get; private set; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerStats>();
        if (Collected || !player || player.CurrentHealth <= 0) return;

        Collected = true;
        if (AudioManager.Instance)
            AudioManager.Instance.PlaySFX(Resources.Load<AudioClip>("Cinematics/Audio/SFX_MagicReveal"));
        gameObject.SetActive(false);
    }
}
