using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum WeaponType { Dagger, WoodenStake, SilverBullet, HolyWater }

[DefaultExecutionOrder(-20)]
public class PlayerCombat : MonoBehaviour
{

    [Header("Selección Actual")]
    public WeaponType currentWeapon = WeaponType.Dagger;

    [Header("Audio")]
    public AudioClip audioDagger;
    public AudioClip audioStakes;
    public AudioClip audioCrossbow;
    public AudioClip audioWater;


    [Header("Tiempos y Cooldowns")]
    public float actionCooldown = 1f;
    private float nextActionTime = 0f;

    [Header("Equipamiento")]
    public bool hasDagger = true;
    public int woodenStakes = 0;
    public int silverBullets = 0;
    public int holyWaterFlasks = 0;

    [Header("Daga")]
    public float daggerRange = 1.5f;
    public float daggerAngle = 90f;
    public int daggerDamage = 1;
    public LayerMask enemyLayer;

    [Header("Bala de plata")]
    public Projectile bulletPrefab;
    public int bulletDamage = 1;

    [Header("Estaca de madera")]
    public Projectile stakePrefab;
    public int stakeDamage = 1;

    [Header("Agua bendita")]
    public Projectile holyWaterPrefab;
    public int holyWaterDamage = 1;

    private PlayerMovement movement;
    private PlayerCarryCivilian carry;
    private Level3HolyWater escapeLoadout;
    private InputAction pointerAttack;
    private PlayerAimGuide aimGuide;
    public bool IsAiming { get; private set; }
    public Vector2 AttackDirection => attackDirection;
    private Vector2 attackDirection = Vector2.down;
    public event Action<WeaponType> OnAttackFired;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        carry = GetComponent<PlayerCarryCivilian>();
        escapeLoadout = GetComponent<Level3HolyWater>();
    }
    void Start()
    {
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput)
            pointerAttack = playerInput.actions.FindAction("Player/PointerAttack", true);
        VHTowerInvestigationGrid.ConfigureSword(this);

        UpdateWeaponsUI();
    }
    void OnEnable()
    {
        if (movement != null)
            movement.OnDirectionChanged += UpdateAttackDirection;
    }

    void OnDisable()
    {
        CancelAim();
        if (movement != null)
            movement.OnDirectionChanged -= UpdateAttackDirection;
    }
    void UpdateAttackDirection(Vector2 direction)
    {
        if (!IsAiming && direction != Vector2.zero)
            attackDirection = direction.normalized;
    }

    // CAMBIOS DIRECTOS (TECLAS 1, 2, 3, 4)
    void OnEquipDagger() => EquipWeapon(WeaponType.Dagger);
    void OnEquipStake() => EquipWeapon(WeaponType.WoodenStake);
    void OnEquipBullet() => EquipWeapon(WeaponType.SilverBullet);
    void OnEquipHolyWater() => EquipWeapon(WeaponType.HolyWater);

    public void EquipWeapon(WeaponType weaponToEquip)
    {
        // TowerLockSwordSlot
        if (VHTowerInvestigationGrid.IsTower(this)) weaponToEquip = WeaponType.Dagger;
        else if (escapeLoadout) weaponToEquip = WeaponType.HolyWater;

        if (currentWeapon != weaponToEquip) CancelAim();
        currentWeapon = weaponToEquip;
        Debug.Log($"Combat: Has equipado -> {currentWeapon}"); // Mandar a UI
        UpdateWeaponsUI();
    }

    // LOGICA DE ATAQUE
    void OnAttack()
    {
        if (IsAiming || !CanAttack()) return;
        if (AimedProjectile()) UpdateMouseDirection();
        Fire();
    }

    private void Update()
    {
        if (pointerAttack == null || !pointerAttack.enabled || !CanAttack() || Mouse.current == null)
        {
            CancelAim();
            return;
        }

        if (escapeLoadout && currentWeapon == WeaponType.HolyWater)
        {
            UpdateHolyWaterAim();
            return;
        }

        if (pointerAttack.WasPressedThisFrame() && !Nivel1SprintButton.ConsumesAttackClick())
        {
            if (currentWeapon != WeaponType.SilverBullet && currentWeapon != WeaponType.WoodenStake)
            {
                Fire();
                return;
            }

            IsAiming = AimedProjectile() && Camera.main;
        }

        if (!IsAiming) return;
        var projectile = AimedProjectile();
        if (!projectile)
        {
            CancelAim();
            return;
        }

        UpdateMouseDirection();
        if (pointerAttack.WasReleasedThisFrame())
        {
            CancelAim();
            Fire();
        }
        else if (pointerAttack.IsPressed())
        {
            if (!aimGuide) aimGuide = gameObject.AddComponent<PlayerAimGuide>();
            Color color = currentWeapon == WeaponType.WoodenStake
                ? new Color(1f, .96f, .12f)
                : new Color(.03f, 1f, .97f);
            aimGuide.Show(attackDirection, projectile.maxDistance, projectile.obstacleLayer, color);
        }
        else
        {
            CancelAim();
        }
    }

    private Projectile AimedProjectile()
    {
        if (currentWeapon == WeaponType.SilverBullet && silverBullets > 0) return bulletPrefab;
        if (currentWeapon == WeaponType.WoodenStake && woodenStakes > 0) return stakePrefab;
        return null;
    }

    private bool CanAttack() => Time.timeScale > 0f && (!carry || !carry.IsCarrying);

    private void UpdateHolyWaterAim()
    {
        if (holyWaterFlasks <= 0 || Time.time < nextActionTime)
        {
            CancelAim();
            return;
        }

        if (pointerAttack.WasPressedThisFrame() && !Nivel1SprintButton.ConsumesAttackClick())
            IsAiming = Camera.main != null;
        if (!IsAiming) return;

        if (!TryGetMouseWorld(out Vector2 target))
        {
            CancelAim();
            return;
        }

        SetAttackDirection(target);
        escapeLoadout.AimAt(target);
        if (pointerAttack.WasReleasedThisFrame())
        {
            CancelAim();
            Fire(true);
        }
        else if (!pointerAttack.IsPressed())
        {
            CancelAim();
        }
    }

    private void UpdateMouseDirection()
    {
        if (TryGetMouseWorld(out Vector2 target)) SetAttackDirection(target);
    }

    private bool TryGetMouseWorld(out Vector2 target)
    {
        target = default;
        var camera = Camera.main;
        if (!camera || Mouse.current == null) return false;
        Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        var plane = new Plane(Vector3.forward, transform.position);
        if (!plane.Raycast(ray, out float distance)) return false;
        target = ray.GetPoint(distance);
        return true;
    }

    private void SetAttackDirection(Vector2 target)
    {
        Vector2 delta = target - (Vector2)transform.position;
        if (delta.sqrMagnitude > .0001f) attackDirection = delta.normalized;
    }

    private void CancelAim()
    {
        IsAiming = false;
        if (aimGuide) aimGuide.Hide();
        if (escapeLoadout) escapeLoadout.HideAim();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelAim();
    }

    private void Fire(bool aimedHolyWater = false)
    {
        if (VHTowerInvestigationGrid.IsTower(this))
        {
            if (Time.timeScale <= 0f || Time.time < nextActionTime) return;
            nextActionTime = Time.time + VHTowerInvestigationGrid.SwordCooldown;
            currentWeapon = WeaponType.Dagger;
            OnAttackFired?.Invoke(WeaponType.Dagger);
            if (AudioManager.Instance != null && audioDagger != null)
                AudioManager.Instance.PlaySFX(audioDagger);
            VHTowerInvestigationGrid.SwordStrike(this, attackDirection);
            return;
        }


        if (Time.time < nextActionTime) return;
        switch (currentWeapon)
        {
            case WeaponType.Dagger:
                if (!hasDagger) return;
                UseDagger();
                break;
            case WeaponType.WoodenStake:
                if (woodenStakes <= 0) return; 
                UseWoodenStake();
                break;
            case WeaponType.SilverBullet:
                if (silverBullets <= 0 || !bulletPrefab) return;
                UseSilverBullet();
                break;
            case WeaponType.HolyWater:
                if (holyWaterFlasks <= 0) return;
                UseHolyWater(aimedHolyWater);
                break;
        }
        OnAttackFired?.Invoke(currentWeapon);
    }

    private void UseDagger()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(
            transform.position,
            daggerRange,
            enemyLayer
        );

        foreach (Collider2D enemyCollider in enemies)
        {
            EntityBase enemy = enemyCollider.GetComponentInParent<EntityBase>();

            if (enemy == null)
                continue;

            Vector2 directionToEnemy =
                (enemy.transform.position - transform.position).normalized;

            float angle = Vector2.Angle(
                attackDirection,
                directionToEnemy
            );

            if (angle <= daggerAngle / 2f)
            {
                enemy.TakeDamage(daggerDamage, WeaponType.Dagger);
            }
        }
        nextActionTime = Time.time + actionCooldown;
        if(AudioManager.Instance != null && audioDagger != null)
        {
            AudioManager.Instance.PlaySFX(audioDagger);
        }
    }

    private void UseWoodenStake()
    {
        woodenStakes--;
        nextActionTime = Time.time + actionCooldown;
        UpdateWeaponsUI();

        if (stakePrefab != null)
        {
            Projectile stake = Instantiate(stakePrefab, transform.position, Quaternion.identity);
            stake.Launch(attackDirection, stakeDamage);
        }

        if (AudioManager.Instance != null && audioCrossbow != null)
        {
            AudioManager.Instance.PlaySFX(audioCrossbow);
        }
    }

    private void UseSilverBullet()
    {
        silverBullets--;
        nextActionTime = Time.time + actionCooldown;
        UpdateWeaponsUI();

        if (bulletPrefab != null)
        {
            Projectile bullet = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
            bullet.Launch(attackDirection, bulletDamage);
        }

        if (AudioManager.Instance != null && audioStakes != null)
        {
            AudioManager.Instance.PlaySFX(audioStakes);
        }
    }

    private void UseHolyWater(bool aimed)
    {
        holyWaterFlasks--;
        nextActionTime = Time.time + actionCooldown;
        UpdateWeaponsUI();

        if (escapeLoadout)
        {
            escapeLoadout.Throw(aimed);
        }
        else if (holyWaterPrefab != null)
        {
            Projectile flask = Instantiate(holyWaterPrefab, transform.position, Quaternion.identity);
            flask.Launch(attackDirection, holyWaterDamage);
        }

        if (AudioManager.Instance != null && audioWater != null)
        {
            AudioManager.Instance.PlaySFX(audioWater);
        }
    }
    public void AddAmmo(WeaponType type, int amount)
    {
        if (amount <= 0) return;
        switch (type)
        {
            case WeaponType.WoodenStake: woodenStakes += amount; break;
            case WeaponType.SilverBullet: silverBullets += amount; break;
            default: return;
        }
        UpdateWeaponsUI();
        if (UIManager.Instance) UIManager.Instance.AnimateAmmoPickup(type, amount);
    }

    private void UpdateWeaponsUI()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.RefreshWeaponsUI(currentWeapon, hasDagger, woodenStakes, silverBullets, holyWaterFlasks);
        }
    }
    // DEBUG
    private void OnDrawGizmosSelected()
    {
        if (currentWeapon != WeaponType.Dagger)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            daggerRange
        );

        Vector2 leftDirection = Quaternion.Euler(
            0f,
            0f,
            daggerAngle / 2f
        ) * attackDirection;

        Vector2 rightDirection = Quaternion.Euler(
            0f,
            0f,
            -daggerAngle / 2f
        ) * attackDirection;

        Gizmos.DrawLine(
            transform.position,
            transform.position + (Vector3)leftDirection * daggerRange
        );

        Gizmos.DrawLine(
            transform.position,
            transform.position + (Vector3)rightDirection * daggerRange
        );

        Gizmos.DrawLine(
            transform.position,
            transform.position + (Vector3)attackDirection * daggerRange
        );
    }
}
