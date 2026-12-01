using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimation : MonoBehaviour
{
    private Animator animator;
    private SpriteRenderer body;
    private PlayerCombat combat;
    private PlayerStats stats;
    private PlayerMovement movement;
    private InputAction move;
    public AudioClip sprintClip;

    private Vector2 facing = Vector2.down;
    private readonly Dictionary<string, float> lengths = new();
    private string locomotionState;
    private float actionEnds;
    private bool shield;
    private float flashEnds;
    private Color beforeFlash;
    private bool FacingSide => Mathf.Abs(facing.x) >= Mathf.Abs(facing.y);

    private void Awake()
    {
        animator = GetComponent<Animator>();
        body = GetComponent<SpriteRenderer>();
        combat = GetComponent<PlayerCombat>();
        stats = GetComponent<PlayerStats>();
        movement = GetComponent<PlayerMovement>();
        move = GetComponent<PlayerInput>().actions.FindAction("Player/Move", true);
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            lengths[clip.name] = clip.length;
    }

    private void OnEnable()
    {
        locomotionState = null;
        actionEnds = 0f;
        shield = stats.hasShield;
        combat.OnAttackFired += Attack;
        stats.Damaged += Hurt;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        Vector2 input = move.ReadValue<Vector2>();
        if (combat.IsAiming) facing = combat.AttackDirection;
        else if (input != Vector2.zero) facing = input;
        if (stats.hasShield && !shield) OneShot("Praying", .7f, false);
        shield = stats.hasShield;
        if (Time.time >= actionEnds) AnimateLocomotion(input);
    }

    private void AnimateLocomotion(Vector2 input)
    {
        bool moving = input.sqrMagnitude > .001f;
        bool idle = !moving && !combat.IsAiming;
        bool side = FacingSide;
        body.flipX = !idle && side && facing.x < 0f;
        string direction = side ? "Side" : facing.y > 0f ? "Up" : "Down";
        bool useIdle = idle || (!moving && direction == "Down");
        string state = useIdle ? "Idle" :
            ((moving && movement.IsActuallySprinting) ? "Run" : "Walk") + direction;
        float speed = moving || useIdle ? 1f : 0f;
        if (locomotionState == state && animator.speed == speed) return;

        animator.speed = speed;
        animator.Play(state, 0, 0f);
        if (speed == 0f) animator.Update(0f);
        locomotionState = state;
    }

    private void Attack(WeaponType weapon)
    {
        facing = combat.AttackDirection;
        bool left = facing.x < 0f;
        switch (weapon)
        {
            case WeaponType.Dagger: OneShot("Dagger", .38f, left); break;
            case WeaponType.SilverBullet: OneShot("Shoot", .38f, left); break;
            case WeaponType.HolyWater: OneShot("AguaBendita", .55f, left); break;
            case WeaponType.WoodenStake:
                string aim = FacingSide ? left ? "BallestaIzquierda" : "BallestaDerecha" :
                    facing.y > 0f ? "BallestaArriba" : "BallestaAbajo";
                OneShot(aim, .52f, false);
                break;
        }
    }

    private void Hurt(int amount)
    {
        OneShot("Dañado", .38f, facing.x < 0f);
        if (flashEnds == 0f) beforeFlash = body.color;
        flashEnds = Time.unscaledTime + .30f;
        body.color = new Color(1f, .24f, .29f, beforeFlash.a);
        animator.Update(0f);
    }

    private void OneShot(string state, float duration, bool flip)
    {
        body.flipX = flip;
        locomotionState = null;
        actionEnds = Time.time + duration;
        animator.speed = lengths[state] / duration;
        animator.Play(state, 0, 0f);
    }

    private void LateUpdate()
    {
        if (flashEnds > 0f)
        {
            if (Time.unscaledTime >= flashEnds)
            {
                body.color = beforeFlash;
                flashEnds = 0f;
            }
            else
            {
                float glow = Mathf.Clamp01((flashEnds - Time.unscaledTime) / .30f);
                body.color = Color.Lerp(beforeFlash, new Color(1f, .24f, .29f, beforeFlash.a), glow);
            }
        }
        var audio = AudioManager.Instance;
        if (!audio) return;

        if (movement.IsActuallySprinting && Time.timeScale > 0f && sprintClip)
            audio.PlayLoopSFX(sprintClip);
        else
            audio.StopLoopSFX();
    }

    private void OnDisable()
    {
        if (body && flashEnds > 0f) body.color = beforeFlash;
        flashEnds = 0f;
        if (combat) combat.OnAttackFired -= Attack;
        if (stats) stats.Damaged -= Hurt;
        if (AudioManager.Instance) AudioManager.Instance.StopLoopSFX();
    }
}
