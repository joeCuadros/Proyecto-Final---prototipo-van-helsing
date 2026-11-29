#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public static class VHGrimorioSetup
{
    private const string ScenePath = "Assets/AR/Scenes/Nivel3_GrimorioAR.unity";
    private const string MapPath = "Assets/AR/Maps/Mapa del Castillo Cripta Gótica.png";
    private const string MaterialPath = "Assets/AR/Materials/MAT_MapaCastillo_AR.mat";
    private static readonly string[] Pages = {
        "01_Mapa_del_castillo.png", "02_Cuidado_Dracula.png",
        "03_Atento_murcielagos.png", "04_Perdiste_tus_armas.png",
        "05_Cuatro_palancas.png", "06_Escapa_del_castillo.png"
    };

    [MenuItem("Van Helsing AR/Preparar grimorio + tutorial (escena actual)")]
    public static void Setup()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Escena incorrecta", "Abre primero " + ScenePath + " y ejecuta otra vez el menu.", "OK");
            return;
        }
        var target = GameObject.Find("ImageTarget_Grimorio");
        var camera = GameObject.Find("ARCamera");
        if (!target || !camera)
        {
            EditorUtility.DisplayDialog("Falta Vuforia", "La escena necesita ARCamera e ImageTarget_Grimorio. Crea ambos desde GameObject > Vuforia Engine.", "OK");
            return;
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
        if (!texture || texture.width < 100)
        {
            EditorUtility.DisplayDialog("Falta mapa", "Comprueba que el PNG real esta en " + MapPath + ". Si descargaste un puntero LFS, usa git lfs pull.", "OK");
            return;
        }
        if (GameObject.Find("VH_AR_TutorialCanvas") || target.transform.Find("MapaCastilloAR"))
        {
            EditorUtility.DisplayDialog("Ya preparado", "Ya existe el mapa AR o Canvas. No dupliqué nada. Elimínalos manualmente si necesitas reconstruir.", "OK");
            return;
        }
        var sprites = new Sprite[6];
        for (int i = 0; i < Pages.Length; i++)
        {
            string p = "Assets/AR/Tutorial/" + Pages[i];
            var importer = AssetImporter.GetAtPath(p) as TextureImporter;
            if (importer == null) { EditorUtility.DisplayDialog("Imagen ausente", p, "OK"); return; }
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (sprites[i] == null) { EditorUtility.DisplayDialog("Sprite no valido", p, "OK"); return; }
        }

        // Plano XY vertical sobre el marcador, que se encuentra en XZ.
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "MapaCastilloAR";
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(target.transform, false);
        quad.transform.localPosition = new Vector3(0, .095f, 0);
        quad.transform.localRotation = Quaternion.identity;
        const float mapWidth = .29f;
        quad.transform.localScale = new Vector3(mapWidth, mapWidth * texture.height / texture.width, 1f);
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Texture");
        if (!shader) throw new Exception("No se encontro shader Unlit compatible.");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        mat.shader = shader;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
        else mat.mainTexture = texture;
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // doble cara
        EditorUtility.SetDirty(mat);
        quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

        var canvasObject = new GameObject("VH_AR_TutorialCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        var controller = canvasObject.AddComponent<VHARTutorialController>();

        var tutorialPanel = NewUI("TutorialPanel", canvasObject.transform);
        Stretch(tutorialPanel.GetComponent<RectTransform>());
        var image = NewUI("PantallaActual", tutorialPanel.transform).AddComponent<Image>();
        Stretch(image.rectTransform);
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.sprite = sprites[0];

        // Franja de controles sobre la imagen sin reescribir su diseño.
        var footer = NewUI("Controles", tutorialPanel.transform);
        var footerRect = footer.GetComponent<RectTransform>();
        footerRect.anchorMin = new Vector2(.5f, 0); footerRect.anchorMax = new Vector2(.5f, 0);
        footerRect.pivot = new Vector2(.5f, 0); footerRect.anchoredPosition = new Vector2(0, 12);
        footerRect.sizeDelta = new Vector2(730, 102);
        footer.AddComponent<Image>().color = new Color(.04f, .015f, .045f, .88f);
        var previous = Button("Anterior", footer.transform, new Vector2(-255, 0), new Vector2(188, 74));
        var next = Button("Siguiente", footer.transform, new Vector2(-62, 0), new Vector2(188, 74));
        var openMap = Button("VER MAPA AR", footer.transform, new Vector2(192, 0), new Vector2(274, 74));
        previous.onClick.AddListener(controller.Previous);
        next.onClick.AddListener(controller.Next);
        openMap.onClick.AddListener(controller.ShowARMap);
        var count = Label("Pagina", footer.transform, "1 / 6", 22, new Vector2(65, 70), new Vector2(150, 26));

        var mapPanel = NewUI("ModoMapaAR", canvasObject.transform);
        Stretch(mapPanel.GetComponent<RectTransform>());
        var top = NewUI("BannerAR", mapPanel.transform);
        var topRect = top.GetComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0, 1); topRect.anchorMax = new Vector2(1, 1);
        topRect.pivot = new Vector2(.5f, 1); topRect.anchoredPosition = Vector2.zero;
        topRect.sizeDelta = new Vector2(0, 125);
        top.AddComponent<Image>().color = new Color(.035f, .014f, .04f, .8f);
        Label("Instrucciones", top.transform, "APUNTA AL GRIMORIO PARA REVELAR EL CASTILLO", 35,
            new Vector2(0, -50), new Vector2(1550, 65));
        var back = Button("VOLVER AL TUTORIAL", mapPanel.transform, new Vector2(0, -465), new Vector2(410, 78));
        back.onClick.AddListener(controller.ShowTutorial);
        mapPanel.SetActive(false);

        // Asociar referencias sin depender de reflection ni Vuforia SDK.
        var so = new SerializedObject(controller);
        so.FindProperty("tutorialPanel").objectReferenceValue = tutorialPanel;
        so.FindProperty("mapModePanel").objectReferenceValue = mapPanel;
        so.FindProperty("tutorialImage").objectReferenceValue = image;
        so.FindProperty("pageCounter").objectReferenceValue = count;
        so.FindProperty("previousButton").objectReferenceValue = previous;
        so.FindProperty("nextButton").objectReferenceValue = next;
        var arr = so.FindProperty("tutorialPages"); arr.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!UnityEngine.Object.FindFirstObjectByType<EventSystem>())
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (UnityEngine.InputSystem.InputSystem.settings != null)
            {
                // StandaloneInputModule sirve para la configuración clásica.
                // Si el proyecto usa solo New Input System, sustituir por InputSystemUIInputModule.
                UnityEngine.Object.DestroyImmediate(es.GetComponent<StandaloneInputModule>());
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Grimorio preparado", "Mapa 2D vertical + 6 pantallas conectadas. FALTA en el Inspector de ImageTarget: elegir From Image y asignar la imagen Grimorio_Marcador.png. Configura también la licencia de Vuforia.", "OK");
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }
    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }
    private static TMP_Text Label(string name, Transform parent, string text, int size, Vector2 pos, Vector2 dims)
    {
        var go = NewUI(name, parent);
        var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
        r.anchoredPosition = pos; r.sizeDelta = dims;
        var t = go.AddComponent<TextMeshProUGUI>(); t.text = text;
        t.fontSize = size; t.color = new Color(1f, .86f, .66f); t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
    private static Button Button(string text, Transform parent, Vector2 pos, Vector2 dims)
    {
        var go = NewUI("Btn_" + text.Replace(' ', '_'), parent);
        var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
        r.anchoredPosition = pos; r.sizeDelta = dims;
        var img = go.AddComponent<Image>(); img.color = new Color(.29f, .085f, .11f, .94f);
        var b = go.AddComponent<Button>(); b.targetGraphic = img;
        Label("Titulo", go.transform, text, 27, Vector2.zero, dims);
        return b;
    }
}
#endif
