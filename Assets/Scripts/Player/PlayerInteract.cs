
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : MonoBehaviour
{
    [Header("Interaccion con civiles")]
    [SerializeField] private float interactionRadius = 1.5f;
    [SerializeField] private LayerMask civilianLayer;
    [SerializeField] private LayerMask obstacleLayer;

    private PlayerCarryCivilian carry;

    private void Awake()
    {
        carry = GetComponent<PlayerCarryCivilian>();
    }


    private void OnPause(InputValue value)
    {
        if (value.isPressed && SystemManager.Instance)
            SystemManager.Instance.TogglePause();
    }

    private void OnInteract(InputValue value)
    {
        if (!value.isPressed)
            return;

        // Prioridad: activar palancas del castillo.
        if (TryActivateLever())
            return;

        // Conservar el rescate de civiles.
        TryInteractWithCivilian();
    }


    private void TryInteractWithCivilian()
    {
        if (carry != null && carry.IsCarrying)
        {
            Debug.Log("Van Helsing ya está cargando un civil.");
            return;
        }

        Collider2D[] detected = Physics2D.OverlapCircleAll(
            transform.position,
            interactionRadius,
            civilianLayer
        );

        Civilian closestCivilian = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider2D hit in detected)
        {
            Civilian civilian =
                hit.GetComponentInParent<Civilian>();

            if (civilian == null ||
                civilian.currentState == AIBase.EnemyState.Die)
                continue;

            CivilRescueMember member =
                civilian.GetComponent<CivilRescueMember>();

            if (member != null && member.IsRescued)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                civilian.transform.position
            );

            if (distance >= closestDistance)
                continue;

            RaycastHit2D wall = Physics2D.Linecast(
                transform.position,
                civilian.transform.position,
                obstacleLayer
            );

            if (wall.collider != null)
                continue;

            closestCivilian = civilian;
            closestDistance = distance;
        }

        if (closestCivilian == null)
        {
            Debug.Log("No hay civiles al alcance.");
            return;
        }

        // Civil desmayado: recoger.
        if (closestCivilian.isUnconscious)
        {
            if (carry != null &&
                carry.TryPickup(closestCivilian))
            {
                Debug.Log("Civil inconsciente recogido.");
            }

            return;
        }

        // Civil consciente: ayuda normal.
        closestCivilian.HelpByVanHelsing();

        Debug.Log(
            "Van Helsing ayudó a " +
            closestCivilian.name
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionRadius
        );
    }


    private bool TryActivateLever()
    {
        CastleLever closest = FindAvailableLever(FindObjectsByType<CastleLever>(FindObjectsSortMode.None));
        return closest && closest.Activate();
    }

    public CastleLever FindAvailableLever(CastleLever[] levers)
    {
        CastleLever closest = null;
        float closestDistance = interactionRadius * interactionRadius;
        foreach (CastleLever lever in levers)
        {
            if (!lever || !lever.isActiveAndEnabled || lever.IsActivated) continue;
            float distance = ((Vector2)(lever.transform.position - transform.position)).sqrMagnitude;
            if (distance > closestDistance) continue;
            closest = lever;
            closestDistance = distance;
        }
        return closest;
    }
}
