using Image = UnityEngine.UI.Image;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Vuforia;

// Crea seis ImageTarget independientes a partir del ImageTarget existente.
// NO reemplaza el gameplay ni modifica otras escenas.
public static class VHSeisSimbolosSetup
{
    const string ScenePath = "Assets/AR/Scenes/Nivel3_GrimorioAR.unity";
    const string MarkerRoot = "Assets/AR/Markers/SeisSimbolos/";
    const string PagesRoot = "Assets/AR/Tutorial/";
    static readonly string[] Markers = {
        "Marcador_01_CASTILLO.png", "Marcador_02_DRACULA.png", "Marcador_03_MURCIELAGOS.png",
        "Marcador_04_ARMAS.png", "Marcador_05_PALANCAS.png", "Marcador_06_ESCAPA.png"
    };
    static readonly string[] Pages = {
        "01_Mapa_del_castillo.png", "02_Cuidado_Dracula.png", "03_Atento_murcielagos.png",
        "04_Perdiste_tus_armas.png", "05_Cuatro_palancas.png", "06_Escapa_del_castillo.png"
    };

    [MenuItem("Van Helsing AR/13 - Crear SEIS simbolos detectables")]
    public static void Setup()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Escena incorrecta", "Abre primero " + ScenePath, "OK"); return;
        }
        if (GameObject.Find("VH_SeisSimbolosCanvas"))
        {
            EditorUtility.DisplayDialog("Ya configurado", "Ya existe VH_SeisSimbolosCanvas. No se duplicaron los marcadores.", "OK"); return;
        }
        var source = GameObject.Find("ImageTarget_Grimorio");
        if (!source) source = GameObject.Find("ImageTarget_Grimorio_Original");
        var camera = GameObject.Find("ARCamera");
        if (!source || !source.GetComponent<ImageTargetBehaviour>() || !camera)
        {
            EditorUtility.DisplayDialog("Falta Vuforia", "Necesitas ARCamera e ImageTarget_Grimorio en la escena.", "OK"); return;
        }
        var markerTextures = new Texture2D[6];
        var sprites = new Sprite[6];
        for (int i = 0; i < 6; i++)
        {
            markerTextures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerRoot + Markers[i]);
            if (!markerTextures[i] || markerTextures[i].width < 400)
            {
                EditorUtility.DisplayDialog("Falta marcador", MarkerRoot + Markers[i], "OK"); return;
            }
            var path = PagesRoot + Pages[i];
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { EditorUtility.DisplayDialog("Falta tutorial", path, "OK"); return; }
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprites[i] || sprites[i].texture.width < 400)
            {
                EditorUtility.DisplayDialog("Tutorial incorrecto", "Archivo incompleto: " + path + ". Ejecuta git lfs pull si es un puntero de 132 bytes.", "OK"); return;
            }
        }
        var targets = new ImageTargetBehaviour[6];
        var group = new GameObject("VH_SeisImageTargets");
        Undo.RegisterCreatedObjectUndo(group, "Crear seis simbolos AR");
        for (int i = 0; i < 6; i++)
        {
            // Duplicar el ImageTarget ya instalado por Vuforia conserva sus componentes nativos.
            var obj = Object.Instantiate(source);
            obj.name = "Sigilo_" + (i + 1).ToString("00") + "_" + Markers[i].Replace("Marcador_", "").Replace(".png", "");
            obj.SetActive(true);
            obj.transform.SetParent(group.transform, false);
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;
            for (int j = obj.transform.childCount - 1; j >= 0; j--)
                Object.DestroyImmediate(obj.transform.GetChild(j).gameObject);
            var imageTarget = obj.GetComponent<ImageTargetBehaviour>();
            if (!imageTarget) throw new System.Exception("No se pudo duplicar ImageTargetBehaviour.");
            // Vuforia 11.4.4: 3 corresponde a From Image en la escena original.
            var serialized = new SerializedObject(imageTarget);
            var typ = serialized.FindProperty("mImageTargetType");
            var img = serialized.FindProperty("mRuntimeTexture");
            var width = serialized.FindProperty("mWidth");
            var name = serialized.FindProperty("mTrackableName");
            if (typ == null || img == null || width == null)
                throw new System.Exception("La version actual de Vuforia no expone los campos esperados del ImageTarget.");
            typ.intValue = 3;
            img.objectReferenceValue = markerTextures[i];
            width.floatValue = 0.0795f; // aprox. 7.95 cm al imprimir la hoja A4 al 100%.
            if (name != null) name.stringValue = "SigiloVH" + (i + 1).ToString("00");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(imageTarget);
            targets[i] = imageTarget;
        }
        // El marcador anterior solo servia para el mapa. Se conserva, pero se desactiva.
        source.name = "ImageTarget_Grimorio_Original";
        source.SetActive(false);
        var old = GameObject.Find("VH_AR_TutorialCanvas");
        if (old) old.SetActive(false);

        var canvasObj = new GameObject("VH_SeisSimbolosCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 350;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        var controller = canvasObj.AddComponent<VHSeisSimbolosController>();
        var prompt = NewUI("Escanea_un_simbolo", canvasObj.transform);
        var promptRect = prompt.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(.5f,1); promptRect.anchorMax = new Vector2(.5f,1);
        promptRect.pivot = new Vector2(.5f,1); promptRect.anchoredPosition = new Vector2(0,-14);
        promptRect.sizeDelta = new Vector2(1450,84);
        prompt.AddComponent<Image>().color = new Color(.11f,.035f,.05f,.88f);
        Label("Instrucciones",prompt.transform,"ENFOCA UN SIMBOLO DEL PAPEL PARA DESCUBRIR SU SECRETO",28,Vector2.zero,new Vector2(1410,76));

        var overlay = NewUI("PantallaDetectada", canvasObj.transform);
        Stretch(overlay.GetComponent<RectTransform>());
        var bg = overlay.AddComponent<Image>(); bg.color = new Color(.018f,.008f,.028f,.96f);
        var imgObj = NewUI("ImagenOriginalDelTutorial", overlay.transform);
        var imgRect = imgObj.GetComponent<RectTransform>();
        imgRect.anchorMin = new Vector2(.05f,.12f); imgRect.anchorMax = new Vector2(.95f,.91f);
        imgRect.offsetMin = imgRect.offsetMax = Vector2.zero;
        var image = imgObj.AddComponent<Image>();
        image.sprite = sprites[0]; image.preserveAspect = true; image.raycastTarget = false;
        var header = Label("TituloDelSimbolo", overlay.transform,"1/6 - EL CASTILLO",25,new Vector2(0,-30),new Vector2(1380,58));
        var headerRect=header.GetComponent<RectTransform>();
        headerRect.anchorMin = headerRect.anchorMax = new Vector2(.5f,1);
        headerRect.anchoredPosition = new Vector2(0,-35);
        var close = Button("CERRAR Y ESCANEAR OTRO",overlay.transform,new Vector2(0,45),new Vector2(520,72));
        var closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin=closeRect.anchorMax=new Vector2(.5f,0);
        closeRect.anchoredPosition=new Vector2(0,45);
        overlay.SetActive(false);
        var data = new SerializedObject(controller);
        var tg=data.FindProperty("targets");tg.arraySize=6;
        var pg=data.FindProperty("pages");pg.arraySize=6;
        for(int i=0;i<6;i++) { tg.GetArrayElementAtIndex(i).objectReferenceValue=targets[i];pg.GetArrayElementAtIndex(i).objectReferenceValue=sprites[i]; }
        data.FindProperty("instructionOverlay").objectReferenceValue=overlay;
        data.FindProperty("pageImage").objectReferenceValue=image;
        data.FindProperty("titleText").objectReferenceValue=header;
        data.FindProperty("closeButton").objectReferenceValue=close;
        data.FindProperty("arCamera").objectReferenceValue=camera.GetComponent<Camera>();
        data.ApplyModifiedPropertiesWithoutUndo();
        if (!Object.FindFirstObjectByType<EventSystem>())
        {
            var ev = new GameObject("EventSystem",typeof(EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Â¡Seis simbolos AR preparados!","Imprime HOJA_6_SIMBOLOS_IMPRIMIR_A4.png en A4 horizontal al 100%. En Play apunta a cada simbolo. En el Editor tambien puedes probar las imagenes con teclas 1-6. Si una imagen no se detecta, verifica que el ImageTarget correspondiente tenga su PNG en From Image.","OK");
    }
    static GameObject NewUI(string name,Transform parent)
    {
        var obj=new GameObject(name,typeof(RectTransform));obj.transform.SetParent(parent,false);return obj;
    }
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;
    }
    static TMP_Text Label(string name,Transform parent,string txt,int sz,Vector2 pos,Vector2 size)
    {
        var obj=NewUI(name,parent);var rt=obj.GetComponent<RectTransform>();
        rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=pos;rt.sizeDelta=size;
        var text=obj.AddComponent<TextMeshProUGUI>();text.text=txt;text.fontSize=sz;
        text.color=new Color(1f,.86f,.66f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;
    }
    static Button Button(string caption,Transform parent,Vector2 pos,Vector2 size)
    {
        var obj=NewUI("Btn_Cerrar",parent);var rt=obj.GetComponent<RectTransform>();
        rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=pos;rt.sizeDelta=size;
        var bg=obj.AddComponent<Image>();bg.color=new Color(.34f,.075f,.11f,.97f);
        var b=obj.AddComponent<Button>();b.targetGraphic=bg;
        Label("Texto",obj.transform,caption,28,Vector2.zero,size);return b;
    }
}
#endif
