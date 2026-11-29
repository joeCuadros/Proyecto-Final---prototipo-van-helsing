
using UnityEngine;

public class CastleExitGate : MonoBehaviour
{
    [Header("Bloqueo de salida")]
    [SerializeField] private Collider2D blockingCollider;

    public bool IsUnlocked { get; private set; }

    private void Start()
    {
        // Al iniciar el nivel, la puerta está cerrada.
        IsUnlocked = false;

        if (blockingCollider != null)
            blockingCollider.enabled = true;
    }

    public void Unlock()
    {
        if (IsUnlocked)
            return;

        IsUnlocked = true;

        // Dejar libre el paso.
        if (blockingCollider != null)
            blockingCollider.enabled = false;

        Debug.Log("¡Puerta final desbloqueada!");
    }
}
