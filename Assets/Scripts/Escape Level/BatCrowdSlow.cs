
using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class BatCrowdSlow : MonoBehaviour
{
    [Header("Deteccion de murcielagos")]
    [SerializeField] private LayerMask batLayer;
    [SerializeField] private float detectionRadius = 0.75f;

    [Header("Resistencia al movimiento")]
    [SerializeField] private int maximumBats = 4;

    [Range(0.3f, 1f)]
    [SerializeField] private float minimumWalkMultiplier = 0.55f;

    [Range(0.3f, 1f)]
    [SerializeField] private float minimumSprintMultiplier = 0.78f;

    [Header("Depuracion")]
    [SerializeField] private bool showDebug = false;

    private PlayerMovement movement;

    private float originalWalkSpeed;
    private float originalSprintSpeed;

    private float nextDebugTime;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();

        originalWalkSpeed = movement.walkSpeed;
        originalSprintSpeed = movement.sprintSpeed;
    }

    private void LateUpdate()
    {
        if (movement == null)
            return;

        Collider2D[] nearby = Physics2D.OverlapCircleAll(
            transform.position,
            detectionRadius,
            batLayer
        );

        int batCount = 0;

        foreach (Collider2D collider in nearby)
        {
            if (collider.GetComponentInParent<BatFlockUnit>()
                != null)
            {
                batCount++;
            }
        }

        float crowdFactor = Mathf.Clamp01(
            (float)batCount / Mathf.Max(1, maximumBats)
        );

        // Cuantos mas murcielagos haya cerca,
        // mayor sera la resistencia.
        float walkMultiplier = Mathf.Lerp(
            1f,
            minimumWalkMultiplier,
            crowdFactor
        );

        float sprintMultiplier = Mathf.Lerp(
            1f,
            minimumSprintMultiplier,
            crowdFactor
        );

        movement.walkSpeed =
            originalWalkSpeed * walkMultiplier;

        movement.sprintSpeed =
            originalSprintSpeed * sprintMultiplier;

        if (showDebug && Time.time >= nextDebugTime)
        {
            nextDebugTime = Time.time + 0.5f;

            Debug.Log(
                "Murcielagos cercanos: " + batCount +
                " | Velocidad caminar: " +
                movement.walkSpeed.ToString("F2") +
                " | Velocidad correr: " +
                movement.sprintSpeed.ToString("F2")
            );
        }
    }

    private void OnDisable()
    {
        if (movement == null)
            return;

        movement.walkSpeed = originalWalkSpeed;
        movement.sprintSpeed = originalSprintSpeed;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );
    }
}
