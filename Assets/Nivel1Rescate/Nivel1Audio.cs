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
    private Transform player;
    private float nextCry;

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
        player = FindFirstObjectByType<PlayerCombat>()?.transform;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
            AudioManager.Instance.StopLoopSFX();
        }
        PlayMusic(Resources.Load<AudioClip>("Cinematics/Audio/Music_Dracula"));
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

    private bool WithPlayer(Civilian civil) =>
        player && ((Vector2)(civil.transform.position - player.position)).sqrMagnitude <= 2.5f * 2.5f;

    private void LateUpdate()
    {
        if (speaker && (speaker.HasReceivedHelp || WithPlayer(speaker) || !speaker.isActiveAndEnabled))
            Quiet(speaker);
    }

    public void Cry(Civilian civil, AudioClip clip)
    {
        if (!clip || civil.HasReceivedHelp || civil.isUnconscious || WithPlayer(civil) ||
            Time.time < nextCry || voice.isPlaying) return;
        speaker = civil;
        voice.clip = clip;
        voice.volume = Gain(clip);
        voice.Play();
        nextCry = Time.time + 3.5f;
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
            _ => .10f
        };
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }
}
