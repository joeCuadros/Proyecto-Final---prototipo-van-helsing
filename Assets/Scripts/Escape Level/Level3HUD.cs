
using UnityEngine;
using TMPro;

public class Level3HUD : MonoBehaviour
{
    [Header("Sistema de palancas")]
    [SerializeField]
    private CastleLeverManager leverManager;

    [Header("Textos del HUD")]
    [SerializeField]
    private TextMeshProUGUI leversText;

    [SerializeField]
    private TextMeshProUGUI countdownText;

    [Header("Colores del temporizador")]
    [SerializeField]
    private Color normalColor = Color.white;

    [SerializeField]
    private Color warningColor = Color.yellow;

    [SerializeField]
    private Color dangerColor = Color.red;

    [SerializeField]
    private Color openColor = Color.green;

    internal void StyleObjectives(Transform root) =>
        VHGothicHUD.StyleObjectives(root, leversText, countdownText);

    private void Update()
    {
        if (leverManager == null)
            return;

        UpdateLevers();
        UpdateCountdown();
    }

    private void UpdateLevers()
    {
        if (leversText == null)
            return;

        leversText.text =
            "Palancas del castillo  " +
            leverManager.ActivatedCount +
            "/" +
            leverManager.TotalLevers;
    }

    private void UpdateCountdown()
    {
        if (countdownText == null)
            return;

        // La puerta ya esta abierta.
        if (leverManager.IsGateOpen)
        {
            countdownText.text = "El umbral está abierto";
            countdownText.color = openColor;
            return;
        }

        // Todavia faltan palancas.
        if (!leverManager.IsCountdownRunning)
        {
            countdownText.text =
                "Halla las cuatro palancas";

            countdownText.color = normalColor;
            return;
        }

        // Cuenta regresiva.
        int totalSeconds = Mathf.CeilToInt(
            leverManager.RemainingSeconds
        );

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        countdownText.text = string.Format(
            "El umbral se abre en {0:00}:{1:00}",
            minutes,
            seconds
        );

        // Cambiar de color segun el tiempo restante.
        if (totalSeconds <= 20)
        {
            countdownText.color = dangerColor;
        }
        else if (totalSeconds <= 45)
        {
            countdownText.color = warningColor;
        }
        else
        {
            countdownText.color = normalColor;
        }
    }
}
