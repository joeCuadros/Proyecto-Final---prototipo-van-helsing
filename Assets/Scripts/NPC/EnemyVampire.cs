using UnityEngine;

public class EnemyVampire : AIBase
{
    public override void TakeDamage(int amount, WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.WoodenStake:
                base.TakeDamage(amount * 100);
                break;

            default:
                base.TakeDamage(amount);
                break;
        }
    }

    protected override void Start()
    {
        enemyType = "Vampire";
        base.Start();
    }
}