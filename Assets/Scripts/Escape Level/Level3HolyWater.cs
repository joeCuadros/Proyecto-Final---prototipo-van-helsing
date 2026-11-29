
using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerCombat))]
public class Level3HolyWater : MonoBehaviour
{
    [Header("Defensa contra Dracula")]
    [SerializeField] private DraculaController dracula;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Alcance")]
    [SerializeField] private float effectRadius = 3f;

    private PlayerCombat combat;

    public int RemainingFlasks =>
        combat != null ? combat.holyWaterFlasks : 0;

    public int MaximumFlasks => 2;

    private void Awake()
    {
        combat = GetComponent<PlayerCombat>();

        // Equipamiento exclusivo del Nivel 3.
        combat.hasDagger = false;
        combat.woodenStakes = 0;
        combat.silverBullets = 0;

        combat.holyWaterFlasks = 2;
        combat.currentWeapon = WeaponType.HolyWater;

        // Efecto defensivo directo, sin proyectil.
        combat.holyWaterPrefab = null;
        combat.holyWaterDamage = 0;
    }

    private void OnEnable()
    {
        if (combat == null)
            combat = GetComponent<PlayerCombat>();

        combat.OnAttackFired += HandleAttack;
    }

    private void OnDisable()
    {
        if (combat != null)
            combat.OnAttackFired -= HandleAttack;
    }

    private void Start()
    {
        if (dracula == null)
        {
            dracula =
                FindFirstObjectByType<DraculaController>();
        }
    }

    private void HandleAttack(WeaponType weapon)
    {
        if (weapon != WeaponType.HolyWater)
            return;

        if (dracula == null)
            return;

        Vector2 origin = transform.position;
        Vector2 target = dracula.transform.position;

        float distance = Vector2.Distance(
            origin,
            target
        );

        if (distance > effectRadius)
        {
            Debug.Log(
                "Agua bendita usada, pero Dracula " +
                "estaba demasiado lejos."
            );
            return;
        }

        // El agua bendita no atraviesa paredes.
        RaycastHit2D wall = Physics2D.Linecast(
            origin,
            target,
            obstacleLayer
        );

        if (wall.collider != null)
        {
            Debug.Log(
                "La pared bloqueo el agua bendita."
            );
            return;
        }

        dracula.RepelWithHolyWater();

        Debug.Log(
            "Agua bendita restante: " +
            RemainingFlasks + "/2"
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            transform.position,
            effectRadius
        );
    }
}
