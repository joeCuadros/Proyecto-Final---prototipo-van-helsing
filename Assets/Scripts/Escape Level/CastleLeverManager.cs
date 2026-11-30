
using UnityEngine;

public class CastleLeverManager : MonoBehaviour
{
    [Header("Las cuatro palancas")]
    [SerializeField] private CastleLever[] levers;

    [Header("Puerta de salida")]
    [SerializeField] private CastleExitGate exitGate;

    [Header("Supervivencia")]
    [SerializeField] private float countdownSeconds = 90f;

    [Header("Fase final")]
    [SerializeField] private BatFlockManager batSwarm;
    [SerializeField] private DraculaController dracula;

    private float remainingSeconds;
    private bool countdownRunning;
    private bool gateOpen;

    public int ActivatedCount
    {
        get
        {
            int count = 0;

            if (levers == null)
                return 0;

            foreach (CastleLever lever in levers)
            {
                if (lever != null && lever.IsActivated)
                    count++;
            }

            return count;
        }
    }

    public int TotalLevers =>
        levers != null ? levers.Length : 0;

    public float RemainingSeconds => remainingSeconds;

    public bool IsCountdownRunning => countdownRunning;

    public bool IsGateOpen => gateOpen;

    public Transform OpenExit => gateOpen && exitGate ? exitGate.transform : null;

    private void Start()
    {
        remainingSeconds = countdownSeconds;
        countdownRunning = false;
        gateOpen = false;

        Debug.Log(
            "Palancas: " +
            ActivatedCount + "/" + TotalLevers
        );
    }

    private void Update()
    {
        if (!countdownRunning)
            return;

        // Time.deltaTime se detiene durante la pausa.
        remainingSeconds -= Time.deltaTime;
        remainingSeconds = Mathf.Max(
            0f,
            remainingSeconds
        );

        if (remainingSeconds <= 0f)
            FinishCountdown();
    }

    public void RegisterActivation()
    {
        int activated = ActivatedCount;

        Debug.Log(
            "Palancas activadas: " +
            activated + "/" + TotalLevers
        );

        if (TotalLevers == 0)
            return;

        if (activated == TotalLevers &&
            !countdownRunning &&
            !gateOpen)
        {
            StartCountdown();
        }
    }

    private void StartCountdown()
    {
        remainingSeconds = countdownSeconds;
        countdownRunning = true;

        // Los murcielagos pasan a vigilancia final.
        if (batSwarm != null)
            batSwarm.SetFinalPhase(true);

        // Dracula comienza la caceria final.
        if (dracula != null)
            dracula.SetFinalHunt(true);

        Debug.Log(
            "¡CUATRO PALANCAS ACTIVADAS! " +
            "Sobrevive durante " +
            countdownSeconds + " segundos."
        );
    }

    private void FinishCountdown()
    {
        countdownRunning = false;
        remainingSeconds = 0f;
        gateOpen = true;

        if (exitGate != null)
            exitGate.Unlock();

        Debug.Log(
            "¡LA SALIDA ESTA ABIERTA! " +
            "Llega a la puerta para escapar."
        );
    }
}
