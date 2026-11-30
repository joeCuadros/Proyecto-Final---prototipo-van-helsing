using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Shared visual rig for vampires and werewolves, and the rescue civilians of Nivel 1.
public sealed class Nivel1Actor : MonoBehaviour
{
    private static readonly Dictionary<string, Sprite[]> strips = new();
    private AIBase ai;
    private Civilian civil;
    private SpriteRenderer body;
    private Rigidbody2D physicsBody;
    private AudioClip hurtVoice;
    public AudioClip HelpVoice { get; private set; }
    private Vector2 facing = Vector2.down;
    private string folder, strip;
    private Sprite[] frames;
    private Color normal;
    private float elapsed, hurtAt, recoverAt;
    private bool staggered, helped, playedFall, inSalt;
    private CivilRescueMember member;
    private SpriteRenderer pose;
    private bool windingUp;
    private bool interruptsAttack;
    private float attackStarted;
    public static void ReleaseSheets() => strips.Clear();
    private float attackTail;
    private float lastCivilHit = float.NegativeInfinity;
    public bool ShowingCivilHit => Time.time - lastCivilHit < .35f;

    private void Awake()
    {
        ai = GetComponent<AIBase>();
        civil = ai as Civilian;
        physicsBody = GetComponent<Rigidbody2D>();
        body = GetComponent<SpriteRenderer>();
        var oldAnimator = GetComponent<Animator>();
        if (oldAnimator) oldAnimator.enabled = false;
        if (ai is EnemyVampire)
        {
            var child = transform.Find("Cuerpo");
            var childRenderer = child ? child.GetComponent<SpriteRenderer>() : null;
            if (childRenderer)
            {
                if (body) body.enabled = false;
                body = childRenderer;
            }
        }
        normal = body.color;
        folder = civil ? "civil" : ai is EnemyVampire ? "vampiro_comun" : "werewolf";
        if (civil)
        {
            member = GetComponent<CivilRescueMember>();
            hurtVoice = civil.hurtClip;
            HelpVoice = civil.helpClip ? civil.helpClip : hurtVoice;
            civil.hurtClip = null;
            civil.helpClip = null;
            var bar = transform.Find("HealthCanvas/FearBarBackground") as RectTransform;
            if (bar)
            {
                bar.localScale = new Vector3(1.8f, 2.15f, 1);
                var label = bar.GetComponentInChildren<TextMeshProUGUI>();
                if (label) { label.fontSize = 16; label.fontStyle |= FontStyles.Bold; }
            }
        }
        else
        {
            // A separate visual pivots during a hit. The actor, collider and health UI stay put.
            var go = new GameObject("Pose de combate");
            go.transform.SetParent(body.transform, false);
            pose = go.AddComponent<SpriteRenderer>();
            pose.sharedMaterial = body.sharedMaterial;
            pose.sortingLayerID = body.sortingLayerID;
            pose.sortingOrder = body.sortingOrder;
            pose.enabled = false;
        }
        Play("WalkDown", 0);
    }

    private void OnEnable() => ai.Damaged += OnHit;
    private void OnDisable()
    {
        ai.Damaged -= OnHit;
        if (civil && Nivel1Audio.Active)
        {
            Nivel1Audio.Active.Quiet(civil);
            if (member && member.IsRescued) Nivel1Audio.Active.Extra("Refugio");
        }
    }

    private void OnHit(int amount)
    {
        if (civil)
        {
            lastCivilHit = Time.time;
            if (Nivel1Audio.Active && ai.CurrentHealth > 0)
                Nivel1Audio.Active.Cry(civil, hurtVoice);
            return;
        }

        hurtAt = Time.time;
        recoverAt = hurtAt + .48f;
        staggered = true;
        windingUp = false;
        attackTail = 0;
        interruptsAttack = Nivel1Audio.Active;
        if (interruptsAttack)
        {
            ai.currentState = AIBase.EnemyState.Stun;
            ai.enabled = false;
            physicsBody.linearVelocity = Vector2.zero;
        }
        pose.sprite = body.sprite;
        pose.flipX = body.flipX;
        pose.enabled = true;
        body.forceRenderingOff = true;
        if (Nivel1Audio.Active) Nivel1Audio.Active.Extra(ai is EnemyVampire ? "VampiroImpacto" : "LoboImpacto");
    }

    private void LateUpdate()
    {
        if (staggered)
        {
            float t = Mathf.Clamp01((Time.time - hurtAt) / .48f);
            float bend = Mathf.Sin(Mathf.PI * Mathf.Pow(t, .65f));
            float side = facing.x >= 0 ? -1 : 1;
            pose.transform.localPosition = new Vector3(side * bend * .13f, .045f * bend, 0);
            pose.transform.localRotation = Quaternion.Euler(0, 0, side * bend * 14);
            pose.color = Color.Lerp(normal, new Color(1f,.51f,.48f,1f), 1 - t);
            if (ai.CurrentHealth <= 0 || t < 1 || Time.time < recoverAt) return;
            staggered = false;
            pose.enabled = false;
            body.forceRenderingOff = false;
            strip = null;
            if (interruptsAttack)
            {
                ai.currentState = AIBase.EnemyState.Seek;
                ai.enabled = true;
            }
        }

        if (ai.currentState == AIBase.EnemyState.Die) return;
        if (civil)
        {
            if (civil.HasReceivedHelp && !helped)
            {
                helped = true;
                if (Nivel1Audio.Active)
                {
                    Nivel1Audio.Active.Quiet(civil);
                    Nivel1Audio.Active.Extra("CivilEntendido");
                }
            }
            if (civil.isUnconscious)
            {
                if (!playedFall && Play("Faint", 22, false)) playedFall = true;
                if (playedFall) Play("Downed", 0);
                return;
            }
            if (civil.IsSaltProtected && !inSalt && Nivel1Audio.Active) Nivel1Audio.Active.Extra("CirculoSal");
            inSalt = civil.IsSaltProtected;
            if (inSalt) { body.flipX = false; Play("Fear", 13); return; }
        }

        bool attacking = !civil && (ai.currentState == AIBase.EnemyState.Arrive || ai.currentState == AIBase.EnemyState.Attack);
        if (attacking && !windingUp) attackStarted = Time.time;
        windingUp = attacking;
        if (attacking) attackTail = Time.time + .14f;
        if (attacking || Time.time < attackTail)
        {
            if (ai.CurrentTarget)
            {
                Vector2 toward = ai.CurrentTarget.transform.position - transform.position;
                if (toward.sqrMagnitude > .0001f) facing = toward.normalized;
            }
            body.flipX = false;
            float duration = Mathf.Max(.2f, ai.preAttackDuration);
            if (Mathf.Abs(facing.y) > Mathf.Abs(facing.x))
            {
                // Front/back artwork holds the correct silhouette. Only the visual lunges.
                Play(facing.y > 0 ? "WalkUp" : "WalkDown", 7, false);
                float phase = (Time.time - attackStarted) / duration;
                float reach = phase < .8f ? -.09f * Mathf.Clamp01(phase / .8f)
                    : Mathf.Lerp(-.09f, .24f, Mathf.SmoothStep(0, 1, (phase - .8f) / .2f));
                if (!attacking) reach *= Mathf.Clamp01((attackTail - Time.time) / .14f);
                pose.sprite = body.sprite;
                pose.color = normal;
                pose.flipX = false;
                pose.transform.localPosition = (Vector3)(facing * reach);
                pose.transform.localRotation = Quaternion.Euler(0, 0, reach * 18);
                pose.enabled = true;
                body.forceRenderingOff = true;
            }
            else
            {
                pose.enabled = false;
                body.forceRenderingOff = false;
                Play(facing.x < 0 ? "AttackLeft" : "AttackRight", 25f / duration, false);
            }
            return;
        }

        if (pose && pose.enabled)
        {
            pose.enabled = false;
            body.forceRenderingOff = false;
        }
        Vector2 v = physicsBody.linearVelocity;
        bool moving = v.sqrMagnitude > .008f;
        if (moving) facing = v.normalized;
        if (civil && !moving && civil.fearLevel >= 35) { body.flipX = false; Play("Fear", 10); return; }
        bool run = civil && moving && (ai.currentState == AIBase.EnemyState.Flee ||
            (civil.EscapeMode == Civilian.CivilEscapeMode.FollowingPlayer && v.magnitude > 1.4f));
        bool sideView = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
        string name;
        if (sideView && civil && !run && facing.x < 0) name = "WalkLeft";
        else if (sideView) name = run ? "RunSide" : "WalkSide";
        else if (facing.y > 0) name = run ? "RunUp" : "WalkUp";
        else name = run ? "RunDown" : "WalkDown";
        body.flipX = sideView && facing.x < 0 && name != "WalkLeft";
        Play(name, moving ? (run ? 19 : 11) : 0);
    }

    private bool Play(string name, float fps, bool loop = true)
    {
        if (strip != name)
        {
            strip = name;
            elapsed = 0;
            string path = "N1/" + folder + "/" + name;
            if (!strips.TryGetValue(path, out frames))
            {
                frames = Resources.LoadAll<Sprite>(path);
                Array.Sort(frames, (a,b) => string.CompareOrdinal(a.name,b.name));
                strips[path] = frames;
            }
        }
        if (frames.Length == 0) return false;
        int frame = Mathf.FloorToInt(elapsed * fps);
        body.sprite = frames[loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1)];
        elapsed = fps == 0 ? 0 : elapsed + Time.deltaTime;
        return !loop && frame >= frames.Length - 1;
    }
}
