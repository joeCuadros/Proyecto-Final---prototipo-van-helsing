
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BatFlockUnit : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private float turnSpeed = 5f;
    [SerializeField] private float neighborRadius = 2f;
    [SerializeField] private float separationRadius = 0.65f;

    [Header("Pesos Boids")]
    [SerializeField] private float cohesionWeight = 1.2f;
    [SerializeField] private float alignmentWeight = 1f;
    [SerializeField] private float separationWeight = 2f;

    [Header("Jugador")]
    [SerializeField] private float pushRadius = 1f;
    [SerializeField] private float pushWeight = 5f;
    [SerializeField] private float detectionRadius = 2.5f;

    private BatFlockManager manager;
    private Rigidbody2D rb;
    private Vector2 direction;


    [Header("Comportamiento de busqueda")]
    [SerializeField] private float wanderWeight = 0.7f;
    [SerializeField] private float chaseWeight = 3.5f;

    [Header("Cerco")]
    [SerializeField] private float surroundRadius = 0.8f;
    [SerializeField] private float surroundWeight = 2.5f;

    private Vector2 wanderDirection;
    private float nextWanderChange;
    private int flockIndex;


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        direction = Random.insideUnitCircle.normalized;

        if (direction == Vector2.zero)
            direction = Vector2.up;
    }


    public void Initialize(BatFlockManager flock, int index)
    {
        manager = flock;
        flockIndex = index;

        wanderDirection = Random.insideUnitCircle.normalized;
        nextWanderChange = Time.time +
            Random.Range(0.5f, 2f);
    }


    private void FixedUpdate()
    {
        if (manager == null)
            return;

        Vector2 cohesion = Vector2.zero;
        Vector2 alignment = Vector2.zero;
        Vector2 separation = Vector2.zero;

        int neighbors = 0;

        foreach (BatFlockUnit other in manager.Bats)
        {
            if (other == null || other == this)
                continue;

            Vector2 difference =
                (Vector2)other.transform.position - rb.position;

            float distance = difference.magnitude;

            if (distance < neighborRadius)
            {
                cohesion += (Vector2)other.transform.position;
                alignment += other.direction;
                neighbors++;
            }

            if (distance > 0.001f &&
                distance < separationRadius)
            {
                separation -=
                    difference / (distance * distance);
            }
        }

        Vector2 steering = direction;

        if (neighbors > 0)
        {
            cohesion = cohesion / neighbors - rb.position;
            alignment /= neighbors;

            steering += cohesion.normalized * cohesionWeight;
            steering += alignment.normalized * alignmentWeight;
        }

        steering += separation.normalized * separationWeight;


        // BUSQUEDA: variar ligeramente la direccion.
        if (Time.time >= nextWanderChange)
        {
            wanderDirection =
                Random.insideUnitCircle.normalized;

            nextWanderChange =
                Time.time + Random.Range(1f, 2.5f);
        }

        if (!manager.IsPursuing)
        {
            // Patrullaje libre, no una ruta fija.
            steering += wanderDirection * wanderWeight;
        }
        else
        {
            // Buscar la ultima posicion conocida.
            Vector2 target = manager.LastKnownPosition;

            Vector2 toTarget = target - rb.position;

            if (toTarget.sqrMagnitude > 0.01f)
                steering += toTarget.normalized * chaseWeight;

            // Distribuir la bandada alrededor del objetivo.
            int count = Mathf.Max(1, manager.Bats.Count);

            float angle = flockIndex *
                Mathf.PI * 2f / count;

            Vector2 offset = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) * surroundRadius;

            Vector2 surroundPoint = target + offset;

            // No elegir un punto dentro de una pared.
            bool pointBlocked = Physics2D.OverlapCircle(
                surroundPoint,
                0.12f,
                manager.ObstacleLayer
            ) != null;

            if (!pointBlocked)
            {
                Vector2 toSurround =
                    surroundPoint - rb.position;

                steering += toSurround.normalized *
                            surroundWeight;
            }
        }


        // Durante la fase final, la bandada se desplaza
        // gradualmente hacia el sector de la salida.
        Vector2 territoryCenter =
            manager.FinalPhase &&
            manager.HasExitWatchPoint
                ? manager.ExitWatchPosition
                : manager.Center;

        Vector2 toCenter = territoryCenter - rb.position;

        if (toCenter.magnitude > manager.PatrolRadius)
        {
            steering += toCenter.normalized *
                (manager.FinalPhase ? 5f : 4f);
        }


        // Van Helsing puede apartar a los murciélagos.
        Transform player = manager.Player;

        if (player != null)
        {
            Vector2 away =
                rb.position - (Vector2)player.position;

            float distance = away.magnitude;


            if (distance < pushRadius)
            {
                Vector2 pushDirection = distance > 0.001f
                    ? away.normalized
                    : -direction;

                // Van Helsing puede apartar a los murcielagos,
                // pero estos no abandonan inmediatamente el cerco.
                float currentPushWeight = manager.IsPursuing
                    ? pushWeight * 0.65f
                    : pushWeight;

                steering += pushDirection * currentPushWeight;
            }


            // Solo alertar si hay visión directa.
            if (distance <= detectionRadius)
            {
                RaycastHit2D wall = Physics2D.Linecast(
                    rb.position,
                    player.position,
                    manager.ObstacleLayer
                );

                if (wall.collider == null)
                    manager.ReportDetection(player.position);
            }
        }

        // Evitar muros mediante una comprobación frontal.
        Vector2 forward = direction.normalized;

        RaycastHit2D obstacle = Physics2D.CircleCast(
            rb.position,
            0.12f,
            forward,
            0.8f,
            manager.ObstacleLayer
        );

        if (obstacle.collider != null)
        {
            Vector2 left = new Vector2(
                -forward.y, forward.x);

            Vector2 right = -left;

            bool leftBlocked = Physics2D.CircleCast(
                rb.position, 0.12f, left, 0.8f,
                manager.ObstacleLayer
            ).collider != null;

            bool rightBlocked = Physics2D.CircleCast(
                rb.position, 0.12f, right, 0.8f,
                manager.ObstacleLayer
            ).collider != null;

            Vector2 escapeDirection =
                !leftBlocked ? left :
                !rightBlocked ? right : -forward;

            steering += escapeDirection * 8f;
        }

        if (steering.sqrMagnitude > 0.001f)
        {
            direction = Vector2.Lerp(
                direction,
                steering.normalized,
                turnSpeed * Time.fixedDeltaTime
            ).normalized;
        }

        Vector2 nextPosition =
            rb.position + direction * speed *
            Time.fixedDeltaTime;

        // No permitir atravesar una pared.
        Vector2 movement = nextPosition - rb.position;

        if (Physics2D.CircleCast(
            rb.position,
            0.12f,
            movement.normalized,
            movement.magnitude,
            manager.ObstacleLayer
        ).collider == null)
        {
            rb.MovePosition(nextPosition);
        }
        else
        {
            direction = -direction;
        }
    }
}
