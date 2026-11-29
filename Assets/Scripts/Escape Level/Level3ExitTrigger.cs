
using UnityEngine;

public class Level3ExitTrigger : MonoBehaviour
{
    [SerializeField]
    private CastleLeverManager leverManager;

    private bool completed;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (completed)
            return;

        if (leverManager == null ||
            !leverManager.IsGateOpen)
        {
            return;
        }

        // Solo Van Helsing puede completar el nivel.
        PlayerStats player =
            other.GetComponentInParent<PlayerStats>();

        if (player == null)
            return;

        completed = true;

        Debug.Log(
            "¡Van Helsing escapo del castillo!"
        );

        if (SystemManager.Instance != null)
        {
            SystemManager.Instance.Victory();
        }
        else
        {
            Debug.LogWarning(
                "Falta SystemManager en la escena."
            );
        }
    }
}
