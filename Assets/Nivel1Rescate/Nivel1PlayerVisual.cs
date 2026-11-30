using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// This scene uses the full Van Helsing controller. Its state named Idle contains the eight front walk frames.
public sealed class Nivel1PlayerVisual : MonoBehaviour
{
    private Animator animator;
    private SpriteRenderer body;
    private PlayerCombat combat;
    private PlayerStats stats;
    private PlayerMovement movement;
    private InputAction move;
    private Vector2 facing = Vector2.down;
    private readonly Dictionary<string, float> lengths = new();
    private string walkState;
    private float actionEnds;
    private bool shield;

    public void Initialize(RuntimeAnimatorController controller)
    {
        if (!controller) return;
        animator = GetComponent<Animator>();
        body = GetComponent<SpriteRenderer>();
        combat = GetComponent<PlayerCombat>();
        stats = GetComponent<PlayerStats>();
        movement = GetComponent<PlayerMovement>();
        move = GetComponent<PlayerInput>().actions.FindAction("Player/Move", true);
        GetComponent<PlayerAnimation>().ExternalVisuals = true;
        animator.runtimeAnimatorController = controller;
        foreach (var clip in controller.animationClips) lengths[clip.name] = clip.length;
        combat.OnAttackFired += Attack;
        stats.Damaged += Hurt;
        shield = stats.hasShield;
        AnimateWalk(Vector2.zero);
    }

    private void Update()
    {
        if (!animator || Time.timeScale <= 0f) return;
        Vector2 input = move.ReadValue<Vector2>();
        if (input != Vector2.zero) facing = input;
        if (stats.hasShield && !shield) OneShot("Praying", .7f, false);
        shield = stats.hasShield;
        if (Time.time >= actionEnds) AnimateWalk(input);
    }

    private void AnimateWalk(Vector2 input)
    {
        bool side = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
        string state = side ? "Walkside" : facing.y > 0f ? "Walkup" : "Idle";
        body.flipX = side && facing.x < 0f;
        bool moving = input.sqrMagnitude > .001f;
        if (walkState != state || (!moving && animator.speed > 0f))
            animator.Play(state, 0, 0f);
        animator.speed = moving ? movement.IsActuallySprinting ? 1.6f : 1f : 0f;
        walkState = state;
    }

    private void Attack(WeaponType weapon)
    {
        Vector2 input = move.ReadValue<Vector2>();
        if (input != Vector2.zero) facing = input;
        bool left = facing.x < 0f;
        switch (weapon)
        {
            case WeaponType.Dagger: OneShot("Dagger", .38f, left); break;
            case WeaponType.SilverBullet: OneShot("Shoot", .38f, left); break;
            case WeaponType.HolyWater: OneShot("AguaBendita", .55f, left); break;
            case WeaponType.WoodenStake:
                bool side = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
                string aim = side ? left ? "BallestaIzquierda" : "BallestaDerecha" :
                    facing.y > 0f ? "BallestaArriba" : "BallestaAbajo";
                OneShot(aim, .52f, false);
                break;
        }
    }

    private void Hurt(int amount) => OneShot("Dañado", .38f, facing.x < 0f);

    private void OneShot(string state, float duration, bool flip)
    {
        body.flipX = flip;
        walkState = null;
        actionEnds = Time.time + duration;
        animator.speed = lengths[state] / duration;
        animator.Play(state, 0, 0f);
    }

    private void OnDestroy()
    {
        if (combat) combat.OnAttackFired -= Attack;
        if (stats) stats.Damaged -= Hurt;
    }
}
