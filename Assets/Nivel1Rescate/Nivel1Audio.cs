using System.Collections.Generic;
using UnityEngine;

// The scene owns these sources. A transition destroys even long one-shots.
public sealed class Nivel1Audio : MonoBehaviour
{
    public static Nivel1Audio Active { get; private set; }
    private readonly AudioSource[] effects = new AudioSource[3];
    private readonly Dictionary<AudioClip, float> lastPlayed = new();
    private readonly Dictionary<string, AudioClip> extras = new();
    private AudioSource music, steps, voice;
    private Civilian speaker;
    private (Civilian Civil, AudioClip Clip)[] callers = System.Array.Empty<(Civilian, AudioClip)>();
    private Transform player;
    private float nextCry;
    private int nextCaller;
    private const float HelpRadius = 12f;

    private void Awake()
    {
        Active = this;
        music = Source(true);
        steps = Source(true);
        voice = Source(false);
        for (int i = 0; i < effects.Length; i++) effects[i] = Source(false);
        foreach (var clip in Resources.LoadAll<AudioClip>("N1/ElevenLabs"))
            extras[clip.name] = clip;
    }

    private AudioSource Source(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0;
        return source;
    }

    private void Start()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
            AudioManager.Instance.StopLoopSFX();
        }
        PlayMusic(Resources.Load<AudioClip>("Cinematics/Audio/Music_Dracula"));
    }

    public void SetCivilians(Civilian[] civilians, Transform listener)
    {
        player = listener;
        callers = new (Civilian, AudioClip)[civilians.Length];
        for (int i = 0; i < civilians.Length; i++)
        {
            var visual = civilians[i].GetComponent<Nivel1Actor>();
            callers[i] = (civilians[i], visual ? visual.HelpVoice : null);
        }
    }

    public void PlayMusic(AudioClip clip) => Loop(music, clip, Gain(clip));
    public void PlaySteps(AudioClip clip) => Loop(steps, clip, Gain(clip));
    public void StopMusic() => music.Stop();
    public void StopSteps() => steps.Stop();

    private static void Loop(AudioSource source, AudioClip clip, float gain)
    {
        if (!clip || (source.isPlaying && source.clip == clip)) return;
        source.clip = clip;
        source.volume = gain;
        source.Play();
    }

    public void Effect(AudioClip clip)
    {
        if (!clip) return;
        // Reserve a slot for the end screen even during simultaneous attacks.
        if (clip.name == "sonido_muerte_pantalla_gameover")
        {
            foreach (var source in effects) source.Stop();
            voice.Stop();
        }
        if (lastPlayed.TryGetValue(clip, out float last) && Time.unscaledTime - last < .28f) return;
        foreach (var source in effects)
        {
            if (source.isPlaying) continue;
            source.clip = clip;
            source.volume = Gain(clip);
            source.Play();
            lastPlayed[clip] = Time.unscaledTime;
            return;
        }
    }

    private static bool NeedsHelp(Civilian civil) =>
        civil && civil.isActiveAndEnabled && civil.CurrentHealth > 0 && !civil.isUnconscious &&
        !civil.HasMetVanHelsing && !civil.HasReceivedHelp && civil.EscapeMode != Civilian.CivilEscapeMode.Rescued;

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || !NeedsHelp(speaker))
        {
            if (voice.isPlaying) voice.Stop();
            speaker = null;
        }
        if (Time.timeScale <= 0f || !player || voice.isPlaying || Time.time < nextCry) return;

        for (int i = 0; i < callers.Length; i++)
        {
            int index = (nextCaller + i) % callers.Length;
            var caller = callers[index];
            if (!TryCry(caller.Civil, caller.Clip)) continue;
            nextCaller = (index + 1) % callers.Length;
            return;
        }
        nextCry = Time.time + .25f;
    }

    public void Cry(Civilian civil, AudioClip clip) => TryCry(civil, clip);

    private bool TryCry(Civilian civil, AudioClip clip)
    {
        if (!clip || !player || !NeedsHelp(civil) || Time.timeScale <= 0f ||
            Time.time < nextCry || voice.isPlaying) return false;
        Vector2 offset = civil.transform.position - player.position;
        float distance = offset.magnitude;
        if (distance > HelpRadius) return false;

        speaker = civil;
        voice.clip = clip;
        voice.panStereo = Mathf.Clamp(offset.x / HelpRadius, -.65f, .65f);
        voice.volume = Gain(clip) * Mathf.Lerp(1f, .48f, distance / HelpRadius);
        voice.Play();
        nextCry = Time.time + 3.5f;
        return true;
    }

    public void Quiet(Civilian civil)
    {
        if (speaker != civil) return;
        voice.Stop();
        speaker = null;
    }

    public void Extra(string cue)
    {
        if (extras.TryGetValue(cue, out var clip)) Effect(clip);
    }

    // Gains calculated from EBU R128 integrated loudness and true peaks of the base assets.
    private static float Gain(AudioClip clip)
    {
        if (!clip) return 0;
        return clip.name switch
        {
            "explosion" => 0.19999f,
            "ballesta_estaca" => 0.07630f,
            "disparo_pistola" => 0.28119f,
            "correr" => 0.22568f,
            "escudo_por_rezar" => 0.20965f,
            "agua_bendita" => 0.23147f,
            "daga_plata" => 0.14093f,
            "civil_hombre_gritando_mordidaDeVampiro" => 0.04477f,
            "convertir_humano_a_vampiro" => 0.13709f,
            "civil_pideAyudaParaUnirseAlProtagonista_siendoMordido" => 0.26485f,
            "sonido_muerte_pantalla_gameover" => 0.29819f,
            "musica_fondo" => 0.89331f,
            "muerte_vampiro_hombrelobo" => 0.09173f,
            "hombre_lobo" => 0.08072f,
            "demonio_sonido_para_asustar_y_morir" => 0.23796f,
            "vampiro_comun" => 0.16088f,
            "aullido_hombre_lobo_de_fondo" => 0.19253f,
            "Music_Dracula" => 0.28000f,
            "CirculoSal" => 1.00000f,
            "CivilEntendido" => 1.00000f,
            "LoboImpacto" => 0.32734f,
            "Refugio" => 0.20654f,
            "VampiroImpacto" => 0.38459f,
            "SFX_Twinkle" => 0.60f,
            _ => .10f
        };
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }
}
