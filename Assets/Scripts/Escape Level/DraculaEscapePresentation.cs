using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-10)]
public sealed class DraculaEscapePresentation : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private BatFlockManager[] flocks;

    private CameraFollow cameraFollow;
    private Image dangerOverlay;
    private AudioSource music;
    private AudioSource batSound;
    private AudioClip[] variants;
    private int nextVariant;
    private bool suspended;
    private float danger;
    private const float BatHearingRadius = 7f;
    private const float EscapeMusicVolume = .33f;

    private void Start()
    {
        if (Camera.main) cameraFollow = Camera.main.GetComponent<CameraFollow>();
        if (AudioManager.Instance) AudioManager.Instance.StopBGM();
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Cinematics/Audio/Music_EscapeLoop");
        music.loop = true;
        music.volume = EscapeMusicVolume;
        if (music.clip) music.Play();

        batSound = gameObject.AddComponent<AudioSource>();
        variants = new[]
        {
            Resources.Load<AudioClip>("Cinematics/Audio/SFX_EscapeBats1"),
            Resources.Load<AudioClip>("Cinematics/Audio/SFX_EscapeBats2")
        };

        var overlay = new GameObject("Cercanía de Drácula", typeof(Canvas));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;

        var frame = new GameObject("Filtro rojo", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(overlay.transform, false);
        dangerOverlay = frame.GetComponent<Image>();
        dangerOverlay.raycastTarget = false;
        dangerOverlay.color = Color.clear;
        RectTransform rect = dangerOverlay.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        if (!player || !dangerOverlay) return;
        bool paused = Time.timeScale <= 0f;
        if (paused != suspended)
        {
            suspended = paused;
            if (paused)
            {
                music.Pause();
                batSound.Pause();
            }
            else
            {
                music.UnPause();
                batSound.UnPause();
            }
        }

        float distance = Vector2.Distance(player.position, transform.position);
        float near = paused ? 0f : 1f - Mathf.InverseLerp(1.35f, 4.6f, distance);
        danger = Mathf.MoveTowards(danger, near, Time.unscaledDeltaTime * 2.8f);
        dangerOverlay.color = new Color(.47f, .018f, .038f, danger * .43f);
        if (cameraFollow)
        {
            float t = Time.unscaledTime * 17f;
            cameraFollow.ShakeOffset = paused ? Vector3.zero :
                new Vector3(Mathf.PerlinNoise(t, 1f) - .5f, Mathf.PerlinNoise(4f, t) - .5f, 0f) * (.30f * danger);
        }

        if (!paused) UpdateBatAudio();
    }

    private void UpdateBatAudio()
    {
        Vector2 nearest = Vector2.zero;
        float best = BatHearingRadius * BatHearingRadius;
        foreach (var flock in flocks)
        {
            if (!flock) continue;
            foreach (var bat in flock.Bats)
            {
                if (!bat || !bat.isActiveAndEnabled) continue;
                Vector2 delta = bat.transform.position - player.position;
                if (delta.sqrMagnitude >= best) continue;
                best = delta.sqrMagnitude;
                nearest = delta;
            }
        }
        float proximity = 1f - Mathf.InverseLerp(1.1f, BatHearingRadius, Mathf.Sqrt(best));
        batSound.volume = Mathf.Sqrt(proximity);
        batSound.panStereo = Mathf.Clamp(nearest.x / BatHearingRadius, -.55f, .55f);
        music.volume = Mathf.Lerp(EscapeMusicVolume, .23f, proximity);
        if (proximity <= 0f)
        {
            if (batSound.isPlaying) batSound.Stop();
            return;
        }
        if (batSound.isPlaying) return;
        batSound.clip = variants[nextVariant];
        nextVariant = (nextVariant + 1) % variants.Length;
        if (batSound.clip) batSound.Play();
    }

    private void OnDisable()
    {
        if (cameraFollow) cameraFollow.ShakeOffset = Vector3.zero;
    }
}
