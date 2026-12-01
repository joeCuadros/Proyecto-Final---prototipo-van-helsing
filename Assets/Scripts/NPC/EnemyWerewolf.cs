using UnityEngine;

public class EnemyWerewolf : AIBase
{
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    public override void TakeDamage(int amount, WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.SilverBullet:
                base.TakeDamage(amount * 100); //insta
                break;

            case WeaponType.HolyWater:
                return; // Inmune

            default:
                base.TakeDamage(amount);
                break;
        }
    }

    protected override void Start()
    {
        enemyType = "Werewolf";
        base.Start();
        if (VHTowerInvestigationGrid.IsTower(this))
        {
            var fall = Resources.Load<AudioClip>("Cinematics/Audio/SFX_WerewolfFall");
            if (fall) deathClip = fall;
        }
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (animator != null && animator.isActiveAndEnabled) UpdateMoveAnimation(velocity);
    }

    public override void AttackTarget(EntityBase target)
    {
        base.AttackTarget(target);
        if (animator != null && animator.isActiveAndEnabled) animator.Play("AttackDer");
   
    }

    private void UpdateMoveAnimation(Vector2 dir)
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0); // animacion actual

        if (!(state.IsName("Beside") || state.IsName("Up") || state.IsName("Down")))
            return; // Solo cambiar estados de movimiento

        // Izquierda o derecha
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            if (!state.IsName("Beside")) animator.Play("Beside");

            if (spriteRenderer != null)
                spriteRenderer.flipX = dir.x < 0;
            return;
        }

        // Segun direccion
        if (dir.y > 0)
        {
            if (!state.IsName("Down")) animator.Play("Down");
        }
        else
        {
            if (!state.IsName("Up")) animator.Play("Up");
        }
    }
}
