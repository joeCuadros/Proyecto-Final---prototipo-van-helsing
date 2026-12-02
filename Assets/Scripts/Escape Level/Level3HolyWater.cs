using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerCombat))]
public class Level3HolyWater : MonoBehaviour
{
    [Header("Defensa contra Dracula")]
    [SerializeField] private DraculaController dracula;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float effectRadius = 3f;
    [SerializeField] private float splashRadius = .85f;

    private const float FlightDuration = .32f;
    private readonly RaycastHit2D[] wallHit = new RaycastHit2D[1];
    private ContactFilter2D wallFilter;
    private PlayerCombat combat;
    private HolyWaterThrowVisual visual;
    private Vector2 aimLanding;
    private Vector2 launchOrigin;
    private Vector2 landing;
    private float launchedAt;
    private bool inFlight;
    private bool aimedThrow;

    public int RemainingFlasks => combat != null ? combat.holyWaterFlasks : 0;
    public int MaximumFlasks => 2;

    private void Awake()
    {
        combat = GetComponent<PlayerCombat>();
        combat.hasDagger = false;
        combat.woodenStakes = 0;
        combat.silverBullets = 0;
        combat.holyWaterFlasks = MaximumFlasks;
        combat.currentWeapon = WeaponType.HolyWater;

        wallFilter = new ContactFilter2D { useTriggers = false };
        wallFilter.SetLayerMask(obstacleLayer);
    }

    private void Start()
    {
        if (!dracula) dracula = FindFirstObjectByType<DraculaController>();
        var prefab = combat.holyWaterPrefab;
        SpriteRenderer bottle = prefab ? prefab.GetComponentInChildren<SpriteRenderer>() : null;
        visual = gameObject.AddComponent<HolyWaterThrowVisual>();
        visual.Initialize(bottle);
    }

    internal void AimAt(Vector2 target)
    {
        Vector2 origin = transform.position;
        aimLanding = LimitLanding(origin, target);
        if (visual) visual.ShowAim(origin, aimLanding, splashRadius);
    }

    internal void HideAim()
    {
        if (visual) visual.HideAim();
    }

    internal void Throw(bool aimed)
    {
        launchOrigin = transform.position;
        aimedThrow = aimed;
        if (aimed)
        {
            landing = aimLanding;
        }
        else
        {
            Vector2 quickTarget = launchOrigin + combat.AttackDirection * effectRadius;
            if (dracula && IsInReach(launchOrigin, dracula.transform.position, effectRadius))
            {
                quickTarget = dracula.transform.position;
                dracula.RepelWithHolyWater();
            }
            landing = LimitLanding(launchOrigin, quickTarget);
        }
        launchedAt = Time.time;
        inFlight = true;
        if (visual) visual.ShowBottle(launchOrigin, landing, 0f);
    }

    private void Update()
    {
        if (!inFlight || Time.timeScale <= 0f) return;
        float phase = Mathf.Clamp01((Time.time - launchedAt) / FlightDuration);
        if (phase < 1f)
        {
            if (visual) visual.ShowBottle(launchOrigin, landing, phase);
            return;
        }

        inFlight = false;
        if (visual) visual.Splash(landing, aimedThrow ? splashRadius : .56f);
        if (!aimedThrow || !dracula || WallBetween(launchOrigin, landing, out _)) return;
        if (IsInReach(landing, dracula.transform.position, splashRadius))
            dracula.RepelWithHolyWater();
    }

    private bool IsInReach(Vector2 origin, Vector2 target, float radius)
    {
        return (target - origin).sqrMagnitude <= radius * radius && !WallBetween(origin, target, out _);
    }

    private Vector2 LimitLanding(Vector2 origin, Vector2 target)
    {
        Vector2 delta = Vector2.ClampMagnitude(target - origin, effectRadius);
        Vector2 end = origin + delta;
        if (!WallBetween(origin, end, out float distance)) return end;
        return origin + delta.normalized * Mathf.Max(0f, distance - .09f);
    }

    private bool WallBetween(Vector2 origin, Vector2 target, out float hitDistance)
    {
        Vector2 delta = target - origin;
        float distance = delta.magnitude;
        bool hit = distance > .001f &&
            Physics2D.Raycast(origin, delta / distance, wallFilter, wallHit, distance) > 0;
        hitDistance = hit ? wallHit[0].distance : distance;
        return hit;
    }

    private void OnDisable()
    {
        inFlight = false;
        if (visual) visual.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, effectRadius);
    }
}
