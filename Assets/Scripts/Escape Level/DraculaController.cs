
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DraculaController : MonoBehaviour
{
    public enum DraculaState
    {
        Guard,
        Investigating,
        Chasing,
        Searching
    }

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private BatFlockManager batSwarm;
    [SerializeField] private BatFlockManager batSwarmSecondary;
    [SerializeField] private DraculaGridNavigator navigator;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float collisionRadius = 0.22f;
    [SerializeField] private float arrivalDistance = 0.3f;

    [Header("Vision")]
    [SerializeField] private float visionDistance = 5f;
    [SerializeField, Range(10f, 360f)]
    private float visionAngle = 110f;
    [SerializeField] private float loseSightDelay = 2f;
    [SerializeField] private float searchDuration = 6f;

    [Header("Busqueda por todo el castillo")]
    [SerializeField] private Transform[] searchPoints;
    [SerializeField] private float roamPause = 0.6f;
    [SerializeField] private float searchSpotRadius = 2.2f;

    [Header("Ataque: unico enemigo que hace dano")]
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackRange = 0.8f;
    [SerializeField] private float attackCooldown = 2f;

    private const int ClawImpactFrame = 9;
    private const float ClawFrameRate = 20f;
    private const float ClawImpactHold = .10f;
    private const float ClawImpactDelay = ClawImpactFrame / ClawFrameRate;
    private const float ClawDuration = 15f / ClawFrameRate + ClawImpactHold;
    private AudioClip clawSound;
    private float attackStartedAt = float.NegativeInfinity;
    private bool resolvedClaw;
    public bool IsAttacking => Time.time - attackStartedAt < ClawDuration;
    public bool ClawFacesLeft { get; private set; }

    public int ClawFrame
    {
        get
        {
            float elapsed = Mathf.Max(0f, Time.time - attackStartedAt);
            if (elapsed < ClawImpactDelay) return Mathf.FloorToInt(elapsed * ClawFrameRate);
            float recovery = elapsed - ClawImpactDelay - ClawImpactHold;
            return recovery <= 0f ? ClawImpactFrame :
                Mathf.Min(15, ClawImpactFrame + 1 + Mathf.FloorToInt(recovery * ClawFrameRate));
        }
    }


    [Header("Caceria final")]
    [SerializeField] private float finalSpeedMultiplier = 1.25f;
    [SerializeField] private float finalVisionMultiplier = 1.4f;

    private bool finalHunt;
    private ContactFilter2D sightFilter;
    private readonly RaycastHit2D[] sightHit = new RaycastHit2D[1];
    private CapsuleCollider2D playerBody;

    internal Vector2 Facing => facing;
    internal float VisionAngle => visionAngle;
    internal float VisionDistance => visionDistance * (finalHunt ? finalVisionMultiplier : 1f);

    public void SetFinalHunt(bool active)
    {
        if (finalHunt == active)
            return;

        finalHunt = active;

        if (active)
        {
            Debug.Log(
                "Dracula entro en CACERIA FINAL."
            );
        }
    }


    [Header("Depuracion")]
    [SerializeField]
    private DraculaState state =
        DraculaState.Guard;

    [SerializeField] private bool showGizmos = true;

    public DraculaState CurrentState => state;

    [Header("Agua bendita - Nivel 3")]
    [SerializeField] private float holyWaterStunDuration = 5f;

    private float stunnedUntil;
    private AudioClip stunSound;
    internal float StunStartedAt { get; private set; }
    internal float StunRemaining => stunnedUntil - Time.time;

    public bool IsStunned => Time.time < stunnedUntil;


    public void RepelWithHolyWater()
    {
        StunStartedAt = Time.time;
        attackStartedAt = float.NegativeInfinity;
        stunnedUntil = Mathf.Max(
            stunnedUntil,
            Time.time + holyWaterStunDuration
        );

        // Alejarse de la posicion actual del jugador.
        Vector2 away = player != null
            ? rb.position - (Vector2)player.position
            : -facing;

        if (away.sqrMagnitude < 0.001f)
            away = -facing;

        repelDirection = away.normalized;
        repelRemaining = repelDistance;

        if (AudioManager.Instance && stunSound)
            AudioManager.Instance.PlaySFX(stunSound, .72f);

        Debug.Log(
            "Dracula repelido y aturdido por agua bendita."
        );
    }



    [Header("Retroceso por agua bendita")]
    [SerializeField] private float repelDistance = 2.5f;
    [SerializeField] private float repelSpeed = 5f;

    private Vector2 repelDirection;
    private float repelRemaining;


    private Rigidbody2D rb;
    private PlayerStats playerStats;

    private Vector2 facing = Vector2.down;
    private Vector2 desiredFacing = Vector2.down;
    private Vector2 clawFacing = Vector2.down;
    private float facingAngle = -90f;
    private float turnVelocity;
    private Vector2 lastKnownPosition;
    private Vector2 destination;

    private bool hasDestination;

    private float lastSeenTime = -999f;
    private float searchUntil;
    private float nextAttackTime;
    private float nextRoamTime;

    private int lastSearchPoint = -1;
    private int searchSpotsVisited;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        clawSound = Resources.Load<AudioClip>("Cinematics/Audio/SFX_DraculaClaw");
        stunSound = Resources.Load<AudioClip>("Level3/DraculaStun");
        sightFilter = new ContactFilter2D { useTriggers = false };
        sightFilter.SetLayerMask(obstacleLayer);

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        if (batSwarm == null)
        {
            batSwarm =
                FindFirstObjectByType<BatFlockManager>();
        }

        if (navigator == null)
        {
            navigator =
                FindFirstObjectByType<DraculaGridNavigator>();
        }

        if (player == null)
        {
            GameObject found =
                GameObject.FindGameObjectWithTag("Player");

            if (found != null)
                player = found.transform;
        }

        if (player != null)
        {
            playerStats = player.GetComponent<PlayerStats>();
            playerBody = player.GetComponent<CapsuleCollider2D>();
        }
    }


    private void UpdateHolyWaterRepel()
    {
        if (repelRemaining <= 0f)
            return;

        float step = Mathf.Min(
            repelRemaining,
            repelSpeed * Time.fixedDeltaTime
        );

        // Detectar una pared antes de desplazarse.
        RaycastHit2D obstacle = Physics2D.CircleCast(
            rb.position,
            collisionRadius,
            repelDirection,
            step + 0.02f,
            obstacleLayer
        );

        if (obstacle.collider != null)
        {
            // Detener el retroceso antes del muro.
            float safeStep = Mathf.Max(
                0f,
                obstacle.distance - 0.03f
            );

            if (safeStep > 0f)
            {
                rb.MovePosition(
                    rb.position + repelDirection * safeStep
                );
            }

            repelRemaining = 0f;
            return;
        }

        rb.MovePosition(
            rb.position + repelDirection * step
        );

        repelRemaining -= step;
    }

    private void OnEnable()
    {
        if (batSwarm != null)
            batSwarm.OnPlayerDetected += ReceiveBatAlert;

        if (batSwarmSecondary != null &&
            batSwarmSecondary != batSwarm)
        {
            batSwarmSecondary.OnPlayerDetected +=
                ReceiveBatAlert;
        }
    }

    private void OnDisable()
    {
        if (batSwarm != null)
            batSwarm.OnPlayerDetected -= ReceiveBatAlert;

        if (batSwarmSecondary != null &&
            batSwarmSecondary != batSwarm)
        {
            batSwarmSecondary.OnPlayerDetected -=
                ReceiveBatAlert;
        }
    }


    private void ReceiveBatAlert(Vector2 position)
    {
        lastKnownPosition = position;

        if (state != DraculaState.Chasing)
        {
            hasDestination = false;
            ChangeState(DraculaState.Investigating);
        }
    }

    private void FixedUpdate()
    {
        if (player == null ||
            navigator == null ||
            !navigator.IsReady)
        {
            return;
        }

        // Dracula queda inmovilizado temporalmente.
        // No recibe dano ni puede morir.

        if (IsStunned)
        {
            UpdateHolyWaterRepel();
            return;
        }

        float desiredAngle = Mathf.Atan2(desiredFacing.y, desiredFacing.x) * Mathf.Rad2Deg;
        facingAngle = Mathf.SmoothDampAngle(facingAngle, desiredAngle, ref turnVelocity, .15f, 420f,
            Time.fixedDeltaTime);
        float radians = facingAngle * Mathf.Deg2Rad;
        facing = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        if (IsAttacking)
        {
            UpdateClaw();
            return;
        }

        bool canSee = CanSeePlayer();

        if (canSee)
        {
            lastKnownPosition = player.position;
            lastSeenTime = Time.time;

            if (state != DraculaState.Chasing)
                ChangeState(DraculaState.Chasing);
        }

        switch (state)
        {
            case DraculaState.Guard:
                Roam();
                break;

            case DraculaState.Investigating:
                MoveTo(lastKnownPosition);

                if (Reached(lastKnownPosition))
                    BeginSearch();

                break;

            case DraculaState.Chasing:
                if (canSee && TryBeginClaw()) break;

                // Seguir la ultima posicion vista,
                // no conocer siempre al jugador.
                MoveTo(lastKnownPosition);

                if (!canSee &&
                    Time.time - lastSeenTime >=
                    loseSightDelay)
                {
                    BeginSearch();
                }

                break;

            case DraculaState.Searching:
                SearchNearby();

                if (Time.time >= searchUntil)
                {
                    hasDestination = false;
                    nextRoamTime = 0f;

                    ChangeState(DraculaState.Guard);
                }

                break;
        }
    }

    private void Roam()
    {
        if (hasDestination && !Reached(destination))
        {
            MoveTo(destination);
            return;
        }

        if (Time.time < nextRoamTime)
            return;

        nextRoamTime = Time.time + roamPause;

        hasDestination =
            PickRoamDestination(out destination);
    }

    private bool PickRoamDestination(out Vector2 point)
    {
        point = rb.position;

        if (searchPoints != null && searchPoints.Length > 0)
        {
            for (int attempt = 0;
                 attempt < searchPoints.Length * 2;
                 attempt++)
            {
                int i = Random.Range(
                    0,
                    searchPoints.Length
                );

                if (i == lastSearchPoint ||
                    searchPoints[i] == null)
                {
                    continue;
                }

                Vector2 candidate =
                    searchPoints[i].position;

                if (navigator.IsReachable(
                    rb.position,
                    candidate
                ))
                {
                    lastSearchPoint = i;
                    point = candidate;
                    return true;
                }
            }
        }

        // Si no hay puntos asignados,
        // buscar una posicion libre aleatoria.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            if (!navigator.TryRandomFreePoint(
                out Vector2 candidate
            ))
            {
                break;
            }

            if (Vector2.Distance(
                rb.position,
                candidate
            ) < 2f)
            {
                continue;
            }

            if (!navigator.IsReachable(
                rb.position,
                candidate
            ))
            {
                continue;
            }

            point = candidate;
            return true;
        }

        return false;
    }

    private void SearchNearby()
    {
        if (!hasDestination || Reached(destination))
        {
            hasDestination = false;

            if (searchSpotsVisited >= 5)
                return;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 candidate =
                    lastKnownPosition +
                    Random.insideUnitCircle *
                    searchSpotRadius;

                if (!navigator.IsReachable(
                    rb.position,
                    candidate
                ))
                {
                    continue;
                }

                destination = candidate;
                hasDestination = true;
                searchSpotsVisited++;

                break;
            }
        }

        if (hasDestination)
            MoveTo(destination);
    }

    private void BeginSearch()
    {
        if (state == DraculaState.Searching)
            return;

        searchUntil = Time.time + searchDuration;
        searchSpotsVisited = 0;
        hasDestination = false;

        ChangeState(DraculaState.Searching);
    }

    private void MoveTo(Vector2 target)
    {
        if (!navigator.TryGetWaypoint(
            rb.position,
            target,
            out Vector2 waypoint
        ))
        {
            return;
        }

        Vector2 delta = waypoint - rb.position;

        if (delta.sqrMagnitude < 0.0001f)
            return;

        Vector2 dir = delta.normalized;

        float step = Mathf.Min(
            moveSpeed * (finalHunt ? finalSpeedMultiplier : 1f) * Time.fixedDeltaTime,
            delta.magnitude
        );

        // No atravesar paredes aunque
        // el camino ya este calculado.
        if (Physics2D.CircleCast(
            rb.position,
            collisionRadius,
            dir,
            step,
            obstacleLayer
        ).collider != null)
        {
            return;
        }

        desiredFacing = dir;

        rb.MovePosition(
            rb.position + dir * step
        );
    }

    private bool Reached(Vector2 point)
    {
        return Vector2.Distance(
            rb.position,
            point
        ) <= arrivalDistance;
    }

    private bool CanSeePlayer()
    {
        if (!playerBody || !playerBody.enabled) return CanSeePoint(player.position);
        Bounds body = playerBody.bounds;
        Vector2 center = body.center;
        Vector2 shoulder = Vector2.right * body.extents.x * .68f;
        return CanSeePoint(center) || CanSeePoint(center - shoulder) || CanSeePoint(center + shoulder);
    }

    private bool CanSeePoint(Vector2 target)
    {
        Vector2 delta = target - rb.position;
        float distance = delta.magnitude;
        if (distance > VisionDistance) return false;
        if (distance < .001f) return true;

        Vector2 direction = delta / distance;
        if (Vector2.Dot(facing, direction) < Mathf.Cos(visionAngle * .5f * Mathf.Deg2Rad))
        {
            return false;
        }

        return !TryVisionWall(rb.position, direction, distance, out _);
    }

    internal bool TryVisionWall(Vector2 origin, Vector2 direction, float distance, out float hitDistance)
    {
        bool hit = Physics2D.Raycast(origin, direction, sightFilter, sightHit, distance) > 0;
        hitDistance = hit ? sightHit[0].distance : distance;
        return hit;
    }

    private bool TryBeginClaw()
    {
        if (!playerStats || playerStats.CurrentHealth <= 0 || Time.time < nextAttackTime) return false;
        Vector2 delta = (Vector2)player.position - rb.position;
        if (delta.sqrMagnitude > attackRange * attackRange) return false;

        ClawFacesLeft = Mathf.Abs(delta.x) > .04f ? delta.x < 0f : facing.x < 0f;
        clawFacing = delta.sqrMagnitude > .0001f ? delta.normalized : facing;
        desiredFacing = clawFacing;
        resolvedClaw = false;
        attackStartedAt = Time.time;
        nextAttackTime = attackStartedAt + attackCooldown;
        return true;
    }

    private void UpdateClaw()
    {
        if (resolvedClaw || Time.time - attackStartedAt < ClawImpactDelay) return;
        resolvedClaw = true;
        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(clawSound, .78f);
        if (!playerStats || playerStats.CurrentHealth <= 0) return;
        Vector2 delta = (Vector2)player.position - rb.position;
        if (delta.sqrMagnitude > attackRange * attackRange ||
            Vector2.Dot(delta, clawFacing) < 0f ||
            Physics2D.Linecast(rb.position, player.position, obstacleLayer).collider) return;
        playerStats.TakeDamage(attackDamage);
    }

    private void ChangeState(DraculaState next)
    {
        if (state == next)
            return;

        state = next;

        Debug.Log(
            "Dracula cambio a: " + state
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos)
            return;

        Gizmos.color = Color.red;

        Vector3 previous = transform.position;
        for (int i = 0; i <= 24; i++)
        {
            float angle = Mathf.Lerp(-visionAngle * .5f, visionAngle * .5f, i / 24f);
            Vector3 end = transform.position + Quaternion.Euler(0f, 0f, angle) * (Vector3)facing * VisionDistance;
            Gizmos.DrawLine(previous, end);
            previous = end;
        }
        Gizmos.DrawLine(previous, transform.position);

        if (!Application.isPlaying)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            lastKnownPosition,
            0.2f
        );

        if (hasDestination)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawLine(
                transform.position,
                destination
            );

            Gizmos.DrawWireSphere(
                destination,
                0.15f
            );
        }
    }
}
