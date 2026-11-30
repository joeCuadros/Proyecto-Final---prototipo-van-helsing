
#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem.UI;
using VHCinematics;

public static class VHCinematicsBuilder
{
    private const string AutoPrefKey = "VH_Cinematics_AutoBuild_OnLoad";

    [InitializeOnLoadMethod]
    private static void AutoBuildOnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool force = File.Exists("Library/VH_Cinematics_Rebuild.flag");
            bool missingScenes = !File.Exists("Assets/Cinematics/Scenes/CUT_00_IntroRescate.unity");
            bool hasPackage = Directory.Exists("Assets/Cinematics/Resources/Cinematics");
            if (!(hasPackage && (force || missingScenes || EditorPrefs.GetBool(AutoPrefKey, false)))) return;
            EditorPrefs.SetBool(AutoPrefKey, false);
            BuildAllScenes();
            if (force) File.Delete("Library/VH_Cinematics_Rebuild.flag");
            AssetDatabase.Refresh();
            Debug.Log("[VH Cinematics] Auto-build finished.");
        };
    }

    [MenuItem("Van Helsing/Cinematics/Rebuild Narrative Scenes")]
    public static void BuildAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolders();
        ConfigureTextures();
        CreateScene("Assets/Cinematics/Scenes/CUT_00_IntroRescate.unity", VHCutsceneId.IntroRescate, "Nivel 1", "Nivel 1");
        CreateScene("Assets/Cinematics/Scenes/CUT_01_EntreRescateYTorre.unity", VHCutsceneId.EntreRescateYTorre, "Nivel 2", "Nivel 2");
        CreateScene("Assets/Cinematics/Scenes/CUT_02_PapelMagicoEscape.unity", VHCutsceneId.PapelMagicoEscape, "Nivel3_GrimorioAR", "Nivel3_GrimorioAR");
        CreateScene("Assets/Cinematics/Scenes/CUT_03_FinalEscape.unity", VHCutsceneId.FinalEscape, "MainMenu", "MainMenu");
        EditorSceneManager.OpenScene("Assets/Cinematics/Scenes/CUT_00_IntroRescate.unity");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[VH Cinematics] Narrative scenes created in Assets/Cinematics/Scenes.");
    }

    [MenuItem("Van Helsing/Cinematics/Add Cutscenes To Build Settings")]
    public static void AddScenesToBuildSettings()
    {
        string[] add =
        {
            "Assets/Cinematics/Scenes/CUT_00_IntroRescate.unity",
            "Assets/Cinematics/Scenes/CUT_01_EntreRescateYTorre.unity",
            "Assets/Cinematics/Scenes/CUT_02_PapelMagicoEscape.unity",
            "Assets/Cinematics/Scenes/CUT_03_FinalEscape.unity"
        };

        var current = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (string path in add)
        {
            if (!File.Exists(path)) continue;
            bool exists = current.Exists(s => s.path == path);
            if (!exists) current.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = current.ToArray();
        Debug.Log("[VH Cinematics] Cutscenes added to Build Settings.");
    }

    [MenuItem("Van Helsing/Cinematics/Enable Auto Build On Next Reload")]
    public static void EnableAutoBuildFlag()
    {
        EditorPrefs.SetBool(AutoPrefKey, true);
        Debug.Log("[VH Cinematics] Auto-build enabled for next Unity script reload.");
    }

    private static void ConfigureTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets/Cinematics/Resources/Cinematics"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = path.Contains("/UI/") ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = path.EndsWith(".png");
            importer.SaveAndReimport();
        }
    }

    private static void Skin(Image image, string name)
    {
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Cinematics/Resources/Cinematics/UI/" + name + ".png");
        image.color = Color.white;
    }

    private static void EnsureFolders()
    {
        Directory.CreateDirectory("Assets/Cinematics");
        Directory.CreateDirectory("Assets/Cinematics/Scenes");
    }

    private static void CreateScene(string path, VHCutsceneId id, string nextScene, string skipScene)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = Path.GetFileNameWithoutExtension(path);

        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = 0.5f;

        CreateEventSystem();
        CreateCamera();

        var background = CreateImage("Background", canvasGO.transform, Color.white, true);
        Stretch(background.rectTransform);

        var leftRoot = CreateGroup("LeftCharacter", canvasGO.transform, new Vector2(790, 790), new Vector2(0.28f, 0.59f));
        var rightRoot = CreateGroup("RightCharacter", canvasGO.transform, new Vector2(790, 790), new Vector2(0.72f, 0.59f));
        var leftImg = leftRoot.gameObject.AddComponent<Image>(); leftImg.preserveAspect = true; leftImg.raycastTarget = false;
        var rightImg = rightRoot.gameObject.AddComponent<Image>(); rightImg.preserveAspect = true; rightImg.raycastTarget = false;
        var leftAnim = leftRoot.gameObject.AddComponent<VHAnimatedSpritePlayer>(); leftAnim.playOnAwake = false; leftAnim.fps = 6.858f;
        var rightAnim = rightRoot.gameObject.AddComponent<VHAnimatedSpritePlayer>(); rightAnim.playOnAwake = false; rightAnim.fps = 6.858f;
        var leftCg = leftRoot.gameObject.AddComponent<CanvasGroup>(); leftCg.alpha = 0f;
        var rightCg = rightRoot.gameObject.AddComponent<CanvasGroup>(); rightCg.alpha = 0f;

        var paper = CreateImage("PaperOverlay", canvasGO.transform, Color.white, false);
        paper.rectTransform.sizeDelta = new Vector2(1100, 700);
        paper.rectTransform.anchorMin = paper.rectTransform.anchorMax = new Vector2(0.5f, 0.60f);
        paper.rectTransform.anchoredPosition = Vector2.zero;
        var paperCg = paper.gameObject.AddComponent<CanvasGroup>(); paperCg.alpha = 0f;

        var topPanel = CreatePanel("TopPanel", canvasGO.transform, new Vector2(1050, 76), new Vector2(0.5f, 0.95f), new Color(0.10f,0.03f,0.05f,0.75f));
        Skin(topPanel, "TitleFrame");
        var title = CreateTMP("Title", topPanel.transform, "TÍTULO", 34, FontStyles.Bold | FontStyles.Italic);
        title.alignment = TextAlignmentOptions.Center;
        Stretch(title.rectTransform, 30, 10, 30, 10);

        var dialoguePanel = CreatePanel("DialoguePanel", canvasGO.transform, new Vector2(1740, 206), new Vector2(0.5f, 0.86f), new Color(0.18f,0.02f,0.06f,0.88f));
        dialoguePanel.rectTransform.anchorMin = new Vector2(0.5f,0f);
        dialoguePanel.rectTransform.anchorMax = new Vector2(0.5f,0f);
        dialoguePanel.rectTransform.pivot = new Vector2(0.5f,0f);
        dialoguePanel.rectTransform.anchoredPosition = new Vector2(0, 92);
        Skin(dialoguePanel, "DialogueFrame");

        var speaker = CreateTMP("Speaker", dialoguePanel.transform, "Narrador", 32, FontStyles.Bold);
        speaker.color = new Color(1f,0.9f,0.72f,1f);
        speaker.alignment = TextAlignmentOptions.TopLeft;
        speaker.rectTransform.anchorMin = new Vector2(0f,1f);
        speaker.rectTransform.anchorMax = new Vector2(1f,1f);
        speaker.rectTransform.pivot = new Vector2(0.5f,1f);
        speaker.rectTransform.offsetMin = new Vector2(50,-56);
        speaker.rectTransform.offsetMax = new Vector2(-220,-10);

        var dialogue = CreateTMP("Dialogue", dialoguePanel.transform, "", 36, FontStyles.Normal);
        dialogue.color = new Color(1f, 0.97f, 0.92f, 1f);
        dialogue.alignment = TextAlignmentOptions.TopLeft;
        dialogue.textWrappingMode = TextWrappingModes.Normal;
        dialogue.rectTransform.anchorMin = new Vector2(0f,0f);
        dialogue.rectTransform.anchorMax = new Vector2(1f,1f);
        dialogue.rectTransform.offsetMin = new Vector2(55,22);
        dialogue.rectTransform.offsetMax = new Vector2(-55,-62);
        var typewriter = dialogue.gameObject.AddComponent<VHTypewriterText>();

        var hint = CreateTMP("Hint", canvasGO.transform, "", 22, FontStyles.Normal);
        hint.alignment = TextAlignmentOptions.Center;
        hint.color = new Color(1f,0.92f,0.75f,0.86f);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0.17f);
        hint.rectTransform.sizeDelta = new Vector2(1200, 40);
        hint.rectTransform.anchoredPosition = Vector2.zero;
        hint.gameObject.SetActive(false);

        var continueBtn = CreateButton("BtnContinue", canvasGO.transform, new Vector2(360, 70), new Vector2(0.86f,0.045f), "CONTINUAR >");
        var skipBtn = CreateButton("BtnSkip", canvasGO.transform, new Vector2(240, 64), new Vector2(0.13f,0.045f), "OMITIR");
        Skin(continueBtn.GetComponent<Image>(), "ButtonFrame");
        Skin(skipBtn.GetComponent<Image>(), "ButtonFrame");

        var fade = CreateImage("FadeOverlay", canvasGO.transform, Color.black, false);
        Stretch(fade.rectTransform);
        var fadeCg = fade.gameObject.AddComponent<CanvasGroup>(); fadeCg.alpha = 1f; fadeCg.blocksRaycasts = false; fade.raycastTarget = false;

        var audioRoot = new GameObject("Audio");
        var music = audioRoot.AddComponent<AudioSource>();
        music.playOnAwake = false; music.loop = true; music.volume = 0.28f;
        var ambience = audioRoot.AddComponent<AudioSource>();
        ambience.playOnAwake = false; ambience.loop = true; ambience.volume = 0.20f;
        var sfx = audioRoot.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.loop = false; sfx.volume = 0.95f;
        var ui = audioRoot.AddComponent<AudioSource>(); ui.playOnAwake = false; ui.loop = false; ui.volume = 0.65f;

        typewriter.audioSource = ui;
        typewriter.tickClip = Resources.Load<AudioClip>("Cinematics/Audio/SFX_Text");
        typewriter.soundEveryNCharacters = 7;

        var directorGO = new GameObject("VHCutsceneDirector");
        var director = directorGO.AddComponent<VHCutsceneDirector>();
        director.cutsceneId = id;
        director.continueSceneName = nextScene;
        director.skipSceneName = skipScene;
        director.backgroundImage = background;
        director.paperOverlayImage = paper;
        director.paperOverlayGroup = paperCg;
        director.leftCharacterGroup = leftCg;
        director.rightCharacterGroup = rightCg;
        director.leftCharacterRoot = leftRoot;
        director.rightCharacterRoot = rightRoot;
        director.leftCharacterAnim = leftAnim;
        director.rightCharacterAnim = rightAnim;
        director.titleText = title;
        director.speakerText = speaker;
        director.dialogueText = typewriter;
        director.continueButton = continueBtn.GetComponent<Button>();
        director.skipButton = skipBtn.GetComponent<Button>();
        director.continueButtonText = continueBtn.GetComponentInChildren<TMP_Text>();
        director.musicSource = music;
        director.ambienceSource = ambience;
        director.sfxSource = sfx;
        director.uiSource = ui;
        director.fadeOverlay = fadeCg;
        director.hintText = hint;

        // select the scene asset save
        EditorSceneManager.SaveScene(scene, path);
    }

    private static void CreateCamera()
    {
        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGO.tag = "MainCamera";
        var cam = camGO.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
    }

    private static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
        var module = go.GetComponent<InputSystemUIInputModule>();
        if (module.actionsAsset == null) module.AssignDefaultActions();
    }

    private static RectTransform CreateGroup(string name, Transform parent, Vector2 size, Vector2 anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        return rt;
    }

    private static Image CreateImage(string name, Transform parent, Color color, bool preserveAspect)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.preserveAspect = preserveAspect;
        img.raycastTarget = false;
        return img;
    }

    private static Image CreatePanel(string name, Transform parent, Vector2 size, Vector2 anchor, Color color)
    {
        var img = CreateImage(name, parent, color, false);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
        img.rectTransform.sizeDelta = size;
        img.rectTransform.anchoredPosition = Vector2.zero;
        return img;
    }

    private static TMP_Text CreateTMP(string name, Transform parent, string text, float size, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = new Color(1f,0.92f,0.76f,1f);
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreateButton(string name, Transform parent, Vector2 size, Vector2 anchor, string label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        
        var labelTMP = CreateTMP("Text", go.transform, label, 30, FontStyles.Bold);
        labelTMP.alignment = TextAlignmentOptions.Center;
        Stretch(labelTMP.rectTransform, 10, 8, 10, 8);
        labelTMP.color = new Color(1f,0.95f,0.82f,1f);
        var colors = go.GetComponent<Button>().colors;
        colors.normalColor = new Color(1f,1f,1f,1f);
        colors.highlightedColor = new Color(1f,1f,1f,1f);
        colors.pressedColor = new Color(0.8f,0.8f,0.8f,1f);
        go.GetComponent<Button>().colors = colors;
        return go;
    }

    private static void Stretch(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }
}
#endif
