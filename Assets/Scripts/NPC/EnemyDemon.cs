using UnityEngine;

public class EnemyDemon: AIBase
{
    public override void TakeDamage(int amount, WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.HolyWater:
                base.TakeDamage(amount * 100);
                break;

            default:
                base.TakeDamage(amount);
                break;
        }
    }

    protected override void Start()
    {
        enemyType = "Demon";
        base.Start();
    }
}
