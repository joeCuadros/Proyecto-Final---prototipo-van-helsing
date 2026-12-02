
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VHCinematics
{
    public enum VHCutsceneId
    {
        IntroRescate,
        EntreRescateYTorre,
        PapelMagicoEscape,
        FinalEscape
    }

    public class VHCutsceneDirector : MonoBehaviour
    {
        [Header("Scene Flow")]
        public VHCutsceneId cutsceneId;
        public string continueSceneName = "MainMenu";
        public string skipSceneName = "MainMenu";

        [Header("UI Refs")]
        public Image backgroundImage;
        public Image paperOverlayImage;
        public CanvasGroup paperOverlayGroup;
        public CanvasGroup leftCharacterGroup;
        public CanvasGroup rightCharacterGroup;
        public RectTransform leftCharacterRoot;
        public RectTransform rightCharacterRoot;
        public VHAnimatedSpritePlayer leftCharacterAnim;
        public VHAnimatedSpritePlayer rightCharacterAnim;
        public TMP_Text titleText;
        public TMP_Text speakerText;
        public VHTypewriterText dialogueText;
        public Button continueButton;
        public Button skipButton;
        public TMP_Text continueButtonText;
        public AudioSource musicSource;
        public AudioSource ambienceSource;
        public AudioSource sfxSource;
        public AudioSource uiSource;
        public CanvasGroup fadeOverlay;
        public TMP_Text hintText;

        private List<CutsceneStep> _steps;
        private int _index;
        private int _requiredPrayerIndex = -1;
        private Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private Dictionary<string, AudioClip> _audioCache = new Dictionary<string, AudioClip>();
        private bool _busy;
        private bool _leaving;
        private Image _leftShadow, _rightShadow;
        private Texture2D _shadowTexture;
        private Sprite _shadowSprite;
        private VHPrayerSequence _prayer;
        private bool _showingMotherMemory;
        private Coroutine _motherMemoryFade;
        private const float MotherMemoryFadeDuration = 2f;
        private const float NativeFps = 6.858f;

        private void ConfigureStaging()
        {
            // The normalized V2 sheets have their feet at approximately y=735/768.
            // Anchor that baseline to the ground, not the middle of the screen.
            PlaceActor(leftCharacterRoot, 0.32f);
            PlaceActor(rightCharacterRoot, 0.68f);
            _shadowTexture = new Texture2D(128, 64, TextureFormat.RGBA32, false);
            _shadowTexture.name = "VH_ContactShadow";
            _shadowTexture.wrapMode = TextureWrapMode.Clamp;
            _shadowTexture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[128 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 63.5f) / 63.5f;
                float dy = (y - 31.5f) / 31.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.5f);
                pixels[y * 128 + x] = new Color(0.025f, 0.018f, 0.024f, a);
            }
            _shadowTexture.SetPixels(pixels);
            _shadowTexture.Apply();
            _shadowSprite = Sprite.Create(_shadowTexture, new Rect(0, 0, 128, 64), new Vector2(0.5f, 0.5f));
            _leftShadow = CreateContactShadow(leftCharacterRoot);
            _rightShadow = CreateContactShadow(rightCharacterRoot);

            // Keep the existing gothic skins, but free up ground space above the dialogue.
            if (speakerText != null && speakerText.transform.parent is RectTransform panel)
            {
                panel.sizeDelta = new Vector2(1740f, 168f);
                panel.anchoredPosition = new Vector2(0f, 82f);
            }
            if (dialogueText != null)
            {
                var text = dialogueText.GetComponent<TMP_Text>();
                if (text != null)
                {
                    text.fontSize = 32f;
                    text.rectTransform.offsetMin = new Vector2(55f, 14f);
                    text.rectTransform.offsetMax = new Vector2(-55f, -53f);
                }
            }
            if (speakerText != null) speakerText.fontSize = 30f;
            if (continueButton != null) SetButtonBottom(continueButton);
            if (skipButton != null) SetButtonBottom(skipButton);
        }

        private static void SetButtonBottom(Button button)
        {
            var rt = button.transform as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(rt.anchorMin.x, 0.035f);
            rt.anchorMax = new Vector2(rt.anchorMax.x, 0.035f);
        }

        private static void PlaceActor(RectTransform root, float x)
        {
            if (root == null) return;
            root.anchorMin = root.anchorMax = new Vector2(x, 0.242f);
            root.pivot = new Vector2(0.5f, 33f / 768f);
            root.sizeDelta = new Vector2(740f, 740f);
            root.anchoredPosition = Vector2.zero;
        }

        private Image CreateContactShadow(RectTransform actor)
        {
            if (actor == null) return null;
            var go = new GameObject(actor.name + "_ContactShadow", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(actor.parent, false);
            go.transform.SetSiblingIndex(actor.GetSiblingIndex());
            var image = go.GetComponent<Image>();
            image.sprite = _shadowSprite;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = actor.anchorMin;
            rt.sizeDelta = new Vector2(190f, 42f);
            rt.anchoredPosition = new Vector2(0f, 1f);
            image.color = new Color(1f, 1f, 1f, 0f);
            return image;
        }

        private void LateUpdate()
        {
            UpdateShadow(_leftShadow, leftCharacterGroup);
            UpdateShadow(_rightShadow, rightCharacterGroup);
        }

        private static void UpdateShadow(Image image, CanvasGroup group)
        {
            if (image == null || group == null) return;
            image.color = new Color(1f, 1f, 1f, group.alpha * 0.8f);
        }

        private void OnDestroy()
        {
            if (_shadowSprite != null) Destroy(_shadowSprite);
            if (_shadowTexture != null) Destroy(_shadowTexture);
        }

        [Serializable]
        private class CutsceneStep
        {
            public string Title;
            public string Speaker;
            public string Dialogue;
            public string Background;
            public string LeftAnim;
            public string RightAnim;
            public bool ShowPaper;
            public bool Pray;
            public bool ShowMotherMemory;
            public string Music;
            public string Ambience;
            public string Sfx;
            public string Hint;
            public float PaperScale = 1f;
        }

        private void Start()
        {
            ConfigureStaging();
            if (continueButton != null) continueButton.onClick.AddListener(OnContinuePressed);
            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(true);
                skipButton.onClick.AddListener(OnSkipPressed);
            }
            _steps = BuildSteps(cutsceneId);
            if (cutsceneId == VHCutsceneId.EntreRescateYTorre)
                _requiredPrayerIndex = _steps.FindIndex(step => step.Pray);

            if (paperOverlayGroup != null) paperOverlayGroup.alpha = 0f;
            if (fadeOverlay != null) fadeOverlay.alpha = 1f;
            StartCoroutine(ShowStep(0, true));
        }

        private void OnContinuePressed()
        {
            if (_busy || _prayer != null) return;
            if (uiSource != null) uiSource.PlayOneShot(LoadAudio("Audio/SFX_Click"), 0.9f);
            if (dialogueText != null && dialogueText.IsPlaying)
            {
                dialogueText.CompleteNow();
                return;
            }
            int next = _index + 1;
            if (next >= _steps.Count)
            {
                StartCoroutine(LoadSceneRoutine(continueSceneName));
            }
            else
            {
                StartCoroutine(ShowStep(next, false));
            }
        }

        private void OnSkipPressed()
        {
            if (_leaving) return;
            if (cutsceneId == VHCutsceneId.EntreRescateYTorre)
            {
                if (_busy || _requiredPrayerIndex < 0 || _index >= _requiredPrayerIndex) return;
                if (uiSource != null) uiSource.PlayOneShot(LoadAudio("Audio/SFX_Click"), 0.8f);
                StartCoroutine(ShowStep(_requiredPrayerIndex, false));
                return;
            }

            StopAllCoroutines();
            _motherMemoryFade = null;
            ClosePrayer();
            if (dialogueText != null) dialogueText.CompleteNow();
            if (uiSource != null) uiSource.PlayOneShot(LoadAudio("Audio/SFX_Click"), 0.8f);
            StartCoroutine(LoadSceneRoutine(string.IsNullOrEmpty(skipSceneName) ? continueSceneName : skipSceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) yield break;
            _busy = _leaving = true;
            yield return FadeCanvas(fadeOverlay, fadeOverlay != null ? fadeOverlay.alpha : 0f, 1f, 0.35f);
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                int key = sceneName == "MainMenu" ? 0 : sceneName == "Nivel 1" ? 1 :
                          sceneName == "Nivel 2" ? 2 : sceneName == "Nivel 3" ? 3 : -1;
                if (key >= 0 && SystemManager.Instance != null)
                    SystemManager.Instance.LoadScene(key);
                else
                    SceneManager.LoadScene(sceneName);
                yield break;
            }
#if UNITY_EDITOR
            string path = sceneName == "Nivel3_GrimorioAR" ? "Assets/AR/Scenes/Nivel3_GrimorioAR.unity" : "Assets/Scenes/" + sceneName + ".unity";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) != null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                yield break;
            }
#endif
            Debug.LogError("[VH Cinematics] Scene not enabled: " + sceneName);
            yield return FadeCanvas(fadeOverlay, 1f, 0f, 0.3f);
            _busy = _leaving = false;
        }

        private IEnumerator ShowStep(int stepIndex, bool initialStep)
        {
            _busy = true;
            bool skippableIntro = stepIndex < _requiredPrayerIndex;
            if (skipButton != null && _requiredPrayerIndex >= 0)
            {
                skipButton.interactable = false;
                skipButton.gameObject.SetActive(skippableIntro);
            }

            if (_showingMotherMemory)
            {
                if (_motherMemoryFade != null)
                {
                    StopCoroutine(_motherMemoryFade);
                    _motherMemoryFade = null;
                }
                yield return FadeCanvas(paperOverlayGroup, paperOverlayGroup.alpha, 0f, MotherMemoryFadeDuration,
                    smooth: true);
                _showingMotherMemory = false;
            }

            _index = Mathf.Clamp(stepIndex, 0, _steps.Count - 1);
            CutsceneStep step = _steps[_index];

            if (continueButton != null) continueButton.gameObject.SetActive(!step.Pray);
            if (titleText != null) titleText.text = step.Title;
            if (speakerText != null) speakerText.text = step.Speaker;
            if (hintText != null) hintText.text = step.Hint;
            if (continueButtonText != null)
            {
                bool finalStep = _index == _steps.Count - 1;
                continueButtonText.text = finalStep ? cutsceneId switch
                {
                    VHCutsceneId.FinalEscape => "VOLVER AL MENÚ",
                    VHCutsceneId.PapelMagicoEscape => "VER PERGAMINO >",
                    _ => "CONTINUAR >"
                } : "CONTINUAR >";
            }

            Sprite bg = LoadSprite("Backgrounds/" + step.Background);
            if (bg != null && backgroundImage != null)
            {
                if (initialStep) backgroundImage.sprite = bg;
                else if (backgroundImage.sprite != bg) yield return CrossfadeImage(backgroundImage, bg, 0.35f);
            }

            float heroScale = step.Background == "DungeonEntrance" ? .8f : 1f;
            ApplyAnimation(leftCharacterAnim, leftCharacterGroup, leftCharacterRoot, step.LeftAnim, heroScale);
            ApplyAnimation(rightCharacterAnim, rightCharacterGroup, rightCharacterRoot, step.RightAnim, -1f);

            if (!string.IsNullOrEmpty(step.Music) && musicSource != null)
            {
                yield return SwapLoopClip(musicSource, LoadAudio("Audio/" + step.Music), 0.45f, step.Pray ? .80f : .28f);
            }
            if (!string.IsNullOrEmpty(step.Ambience) && ambienceSource != null)
            {
                yield return SwapLoopClip(ambienceSource, LoadAudio("Audio/" + step.Ambience), 0.45f, 0.20f);
            }
            if (!string.IsNullOrEmpty(step.Sfx) && sfxSource != null)
            {
                AudioClip clip = LoadAudio("Audio/" + step.Sfx);
                if (clip != null) sfxSource.PlayOneShot(clip, 0.95f);
            }

            if (paperOverlayGroup != null && paperOverlayImage != null)
            {
                if (step.ShowPaper)
                {
                    if (paperOverlayImage.sprite == null)
                    {
                        var paperSprites = Resources.LoadAll<Sprite>("VHGrimorioIntro/PapelSeisSimbolos");
                        paperOverlayImage.sprite = paperSprites.Length > 0 ? paperSprites[0] : LoadSprite("Overlays/MagicPaper");
                    }
                    paperOverlayImage.preserveAspect = true;
                    paperOverlayImage.rectTransform.localScale = Vector3.one * 0.92f;
                    yield return FadeAndScale(paperOverlayGroup, paperOverlayImage.rectTransform, 0f, 1f, 0.92f, step.PaperScale <= 0f ? 1f : step.PaperScale, 0.55f);
                }
                else if (paperOverlayGroup.alpha > 0f)
                {
                    yield return FadeCanvas(paperOverlayGroup, paperOverlayGroup.alpha, 0f, 0.25f);
                }
            }

            if (step.ShowMotherMemory) ShowMotherMemory();
            if (dialogueText != null) dialogueText.Play(step.Dialogue);
            if (step.Pray)
            {
                var root = new GameObject("Secuencia del rezo", typeof(RectTransform));
                root.transform.SetParent(backgroundImage.canvas.transform, false);
                _prayer = root.AddComponent<VHPrayerSequence>();
                _prayer.Begin(titleText != null ? titleText.font : null, OnPrayerComplete, sfxSource);
            }

            if (initialStep) yield return FadeCanvas(fadeOverlay, 1f, 0f, 0.6f);
            if (skipButton != null && skippableIntro) skipButton.interactable = true;
            _busy = false;
        }

        private void ShowMotherMemory()
        {
            if (paperOverlayImage == null || paperOverlayGroup == null) return;
            Sprite portrait = LoadSprite("Overlays/MotherMemory");
            if (portrait == null) return;

            // Keep the portrait inside the upper gap between the two actors.
            RectTransform rect = paperOverlayImage.rectTransform;
            rect.anchorMin = new Vector2(.408f, .64f);
            rect.anchorMax = new Vector2(.592f, .89f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            paperOverlayImage.sprite = portrait;
            paperOverlayImage.overrideSprite = null;
            paperOverlayImage.type = Image.Type.Simple;
            paperOverlayImage.preserveAspect = true;
            paperOverlayImage.color = Color.white;
            paperOverlayImage.raycastTarget = false;
            paperOverlayGroup.blocksRaycasts = false;
            paperOverlayGroup.interactable = false;
            _showingMotherMemory = true;
            _motherMemoryFade = StartCoroutine(FadeCanvas(paperOverlayGroup, 0f, .52f, MotherMemoryFadeDuration,
                smooth: true));
        }

        private void OnPrayerComplete()
        {
            ClosePrayer();
            StartCoroutine(ShowStep(_index + 1, false));
        }

        private void ClosePrayer()
        {
            if (_prayer == null) return;
            Destroy(_prayer.gameObject);
            _prayer = null;
        }

        private void ApplyAnimation(VHAnimatedSpritePlayer player, CanvasGroup group, RectTransform root, string animName, float signedScale)
        {
            if (player == null || group == null || root == null) return;
            if (string.IsNullOrEmpty(animName))
            {
                StartCoroutine(FadeCanvas(group, group.alpha, 0f, 0.2f));
                return;
            }

            string path = ResolveAnimationPath(animName);
            player.loop = !(animName == "VH_Shocked" || animName == "VH_Adjust" ||
                animName == "DR_Magic" || animName == "Angel_Sword");
            player.fps = NativeFps;
            player.SetAnimation(path, animName != "Angel_Sword" || player.resourcePath != path);
            player.resourcePath = path;
            StartCoroutine(FadeCanvas(group, group.alpha, 1f, 0.35f));
            // All Van Helsing sheets face right in the source; mirror on the right.
            // Civil and Dracula use their original right-facing or frontal artwork on the left.
            float size = Mathf.Abs(signedScale);
            Vector3 target = new Vector3(signedScale, size, 1f);
            Vector3 from = new Vector3(signedScale * 0.98f, size * 0.98f, 1f);
            root.localScale = from;
            StartCoroutine(ScaleTransform(root, from, target, 0.25f));
        }

        private string ResolveAnimationPath(string animKey)
        {
            switch (animKey)
            {
                case "Angel_Idle": return "Cinematics/Animations/AngelIdle";
                case "Angel_Sword": return "Cinematics/Animations/AngelSword";
                case "VH_Idle": return "Cinematics/Animations/VanHelsing/Idle";
                case "VH_Talk": return "Cinematics/Animations/VanHelsing/Talk";
                case "VH_Think": return "Cinematics/Animations/VanHelsing/Think";
                case "VH_Adjust": return "Cinematics/Animations/VanHelsing/Adjust";
                case "VH_Shocked": return "Cinematics/Animations/VanHelsing/Shocked";
                case "VH_Prayer": return "Cinematics/Animations/VanHelsing/PrayerKneeling";
                case "CV_Nervous": return "Cinematics/Animations/Civil/Nervous";
                case "CV_Talk": return "Cinematics/Animations/Civil/Talk";
                case "CV_Beg": return "Cinematics/Animations/Civil/Beg";
                case "DR_Talk": return "Cinematics/Animations/Dracula/Talk";
                case "DR_Magic": return "Cinematics/Animations/Dracula/Magic";
                default: return animKey;
            }
        }

        private Sprite LoadSprite(string path)
        {
            if (_spriteCache.TryGetValue(path, out var cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>("Cinematics/" + path);
            if (tex == null)
            {
                Debug.LogWarning("[VH Cinematics] Missing sprite resource: Cinematics/" + path);
                return null;
            }
            Sprite sp = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(0.5f,0.5f), 100f);
            sp.name = tex.name;
            _spriteCache[path] = sp;
            return sp;
        }

        private AudioClip LoadAudio(string key)
        {
            if (_audioCache.TryGetValue(key, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("Cinematics/" + key);
            if (clip != null) _audioCache[key] = clip;
            return clip;
        }

        private IEnumerator CrossfadeImage(Image image, Sprite newSprite, float duration)
        {
            if (image == null) yield break;
            Color color = image.color;
            float t = 0f;
            while (t < duration * 0.5f)
            {
                t += Time.unscaledDeltaTime;
                color.a = Mathf.Lerp(1f, 0.2f, t / (duration * 0.5f));
                image.color = color;
                yield return null;
            }
            image.sprite = newSprite;
            t = 0f;
            while (t < duration * 0.5f)
            {
                t += Time.unscaledDeltaTime;
                color.a = Mathf.Lerp(0.2f, 1f, t / (duration * 0.5f));
                image.color = color;
                yield return null;
            }
            color.a = 1f;
            image.color = color;
        }

        private IEnumerator SwapLoopClip(AudioSource source, AudioClip nextClip, float fadeTime, float targetVolume)
        {
            if (source == null || nextClip == null) yield break;
            if (source.clip == nextClip && source.isPlaying) yield break;
            float start = source.volume;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(start, 0f, t / fadeTime);
                yield return null;
            }
            source.volume = 0f;
            source.clip = nextClip;
            source.loop = true;
            source.Play();
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(0f, targetVolume, t / fadeTime);
                yield return null;
            }
            source.volume = targetVolume;
        }

        private IEnumerator FadeCanvas(CanvasGroup group, float from, float to, float duration, bool smooth = false)
        {
            if (group == null) yield break;
            group.alpha = from;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float progress = t / duration;
                group.alpha = smooth ? Mathf.SmoothStep(from, to, progress) : Mathf.Lerp(from, to, progress);
                yield return null;
            }
            group.alpha = to;
        }

        private IEnumerator ScaleTransform(RectTransform target, Vector3 from, Vector3 to, float duration)
        {
            if (target == null) yield break;
            target.localScale = from;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.Lerp(from, to, t / duration);
                yield return null;
            }
            target.localScale = to;
        }

        private IEnumerator FadeAndScale(CanvasGroup group, RectTransform rt, float alphaFrom, float alphaTo, float scaleFrom, float scaleTo, float duration)
        {
            if (group == null || rt == null) yield break;
            group.alpha = alphaFrom;
            rt.localScale = Vector3.one * scaleFrom;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float p = t / duration;
                group.alpha = Mathf.Lerp(alphaFrom, alphaTo, p);
                rt.localScale = Vector3.one * Mathf.Lerp(scaleFrom, scaleTo, p);
                yield return null;
            }
            group.alpha = alphaTo;
            rt.localScale = Vector3.one * scaleTo;
        }

        private List<CutsceneStep> BuildSteps(VHCutsceneId id)
        {
            switch (id)
            {
                case VHCutsceneId.IntroRescate:
                    return new List<CutsceneStep>
                    {
                        new CutsceneStep{ Title = "PRÓLOGO · EL PUEBLO MALDITO", Speaker = "Narrador", Dialogue = "La noche volvió a caer sobre las afueras del castillo. En el pueblo cercano, los aldeanos desaparecen uno a uno bajo la sombra de Drácula.", Background = "Village", LeftAnim = "", RightAnim = "VH_Idle", Music = "Music_Dracula", Ambience = "Ambience_Wind", Sfx = "SFX_Bell", Hint = "Haz clic en CONTINUAR para avanzar." },
                        new CutsceneStep{ Title = "PRÓLOGO · EL PUEBLO MALDITO", Speaker = "Aldeano", Dialogue = "¡Forastero! Si en verdad eres Van Helsing... ayúdanos. Hay civiles atrapados y las criaturas rondan cada callejón.", Background = "Village", LeftAnim = "CV_Beg", RightAnim = "VH_Shocked", Sfx = "SFX_Footsteps", Hint = "Objetivo del siguiente nivel: rescatar a los aldeanos." },
                        new CutsceneStep{ Title = "PRÓLOGO · EL PUEBLO MALDITO", Speaker = "Van Helsing", Dialogue = "Manténganse con vida y busquen refugio. Entraré al pueblo, rescataré a los sobrevivientes y limpiaré el camino.", Background = "Village", LeftAnim = "CV_Nervous", RightAnim = "VH_Talk", Hint = "Al terminar, entrarás al nivel de rescate." },
                    };
                case VHCutsceneId.EntreRescateYTorre:
                    return new List<CutsceneStep>
                    {
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Aldeano", Dialogue = "Gracias por sacarnos de allí. Mi madre siempre rezaba en el umbral de la mazmorra por los que no volvieron. Si va a bajar, deténgase allí un momento.", Background = "Tower", LeftAnim = "CV_Talk", RightAnim = "VH_Idle", Music = "Music_Dracula", Ambience = "Ambience_Village", Sfx = "SFX_Tower" },
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Van Helsing", Dialogue = "¿Para qué? Dudo que un rezo me abra la puerta.", Background = "Tower", LeftAnim = "CV_Nervous", RightAnim = "VH_Talk" },
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Aldeano", Dialogue = "Ella decía que alguien escucha del otro lado. Y que quien reza por los demás recibe un don para el camino. Nunca me dijo cuál.", Background = "Tower", LeftAnim = "CV_Talk", RightAnim = "VH_Think", ShowMotherMemory = true },
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Van Helsing", Dialogue = "Entonces rezaré por ellos. Gracias por contármelo.", Background = "Tower", LeftAnim = "CV_Nervous", RightAnim = "VH_Talk" },
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Van Helsing", Dialogue = "Por cierto, ¿cómo te llamas?", Background = "Tower", LeftAnim = "CV_Nervous", RightAnim = "VH_Talk" },
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Aldeano", Dialogue = "Elliott. Me llamo Elliott.", Background = "Tower", LeftAnim = "CV_Talk", RightAnim = "VH_Idle" },
                        new CutsceneStep { Title = "INTERLUDIO · RUMBO A LA TORRE", Speaker = "Van Helsing", Dialogue = "Gracias, Elliott. Nos vemos.", Background = "Tower", LeftAnim = "CV_Nervous", RightAnim = "VH_Talk" },
                        new CutsceneStep{ Title = "ENTRADA DE LA MAZMORRA", Speaker = "Narrador", Dialogue = "Van Helsing se arrodilló sobre la piedra fría y juntó las manos.", Background = "DungeonEntrance", LeftAnim = "VH_Prayer", Pray = true, Music = "VH_Rezo_Loop", Ambience = "Ambience_Castle" },
                        new CutsceneStep{ Title = "ENTRADA DE LA MAZMORRA", Speaker = "Narrador", Dialogue = "Al terminar el rezo, una figura alada surgió entre las sombras. En su mano brillaba la espada de plata.", Background = "DungeonEntrance", LeftAnim = "VH_Shocked", RightAnim = "Angel_Idle", Music = "Music_Dracula", Sfx = "SFX_MagicReveal" },
                        new CutsceneStep{ Title = "ENTRADA DE LA MAZMORRA", Speaker = "Ángel", Dialogue = "Toma la espada. La plata abrirá tu camino por la torre. Úsala para que el pueblo pueda ver otro amanecer.", Background = "DungeonEntrance", LeftAnim = "VH_Idle", RightAnim = "Angel_Sword", Sfx = "SFX_Twinkle" },
                        new CutsceneStep{ Title = "ENTRADA DE LA MAZMORRA", Speaker = "Van Helsing", Dialogue = "Gracias. Haré que cada golpe cuente.", Background = "DungeonEntrance", LeftAnim = "VH_Adjust", RightAnim = "Angel_Sword", Hint = "Elimina a los hombres lobo y recoge el pergamino." },
                    };
                case VHCutsceneId.PapelMagicoEscape:
                    return new List<CutsceneStep>
                    {
                        new CutsceneStep{ Title = "INTERLUDIO · LA TRAMPA", Speaker = "Drácula", Dialogue = "Van Helsing... has llegado demasiado lejos. Rompiste mi torre, pero ahora recorrerás mis salas desarmado... como una presa.", Background = "Ritual", LeftAnim = "DR_Talk", RightAnim = "VH_Shocked", Music = "Music_Dracula", Ambience = "Ambience_Castle", Hint = "Drácula cambia el tono narrativo hacia el escape." },
                        new CutsceneStep{ Title = "INTERLUDIO · LA TRAMPA", Speaker = "Narrador", Dialogue = "Un estallido de energía sacude la piedra. Tus armas son arrancadas de tus manos y el castillo se sella con un rugido de hierro.", Background = "Ritual", LeftAnim = "DR_Magic", RightAnim = "VH_Shocked", Sfx = "SFX_Curse", Hint = "" },
                        new CutsceneStep{ Title = "INTERLUDIO · LA TRAMPA", Speaker = "Van Helsing", Dialogue = "Mis armas... han desaparecido. Solo me quedan dos frascos de agua bendita. Tendré que encontrar otra salida.", Background = "Ritual", LeftAnim = "", RightAnim = "VH_Think", Sfx = "SFX_Weapons", Hint = "" },
                    };
                case VHCutsceneId.FinalEscape:
                    return new List<CutsceneStep>
                    {
                        new CutsceneStep{ Title = "EPÍLOGO · UNA NOCHE MÁS", Speaker = "Narrador", Dialogue = "Contra todo pronóstico, Van Helsing cruzó los pasillos malditos y escapó del abrazo final del castillo.", Background = "Dawn", LeftAnim = "", RightAnim = "VH_Idle", Music = "Music_End", Ambience = "Ambience_Dawn", Sfx = "SFX_IronGate", Hint = "Última escena narrativa." },
                        new CutsceneStep{ Title = "EPÍLOGO · UNA NOCHE MÁS", Speaker = "Van Helsing", Dialogue = "Esta victoria no es el final. Drácula sigue respirando entre sombras... y yo volveré cuando el amanecer me lo pida.", Background = "Dawn", LeftAnim = "", RightAnim = "VH_Talk", Hint = "Aquí puedes regresar al menú, créditos o una escena futura." },
                    };
                default:
                    return new List<CutsceneStep>();
            }
        }
    }
}
