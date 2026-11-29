#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Aplica el cambio SOLO al mapa de la escena de grimorio abierta.</summary>
public static class VHARMapPresentationSetup
{
    private const string RequiredScene = "Assets/AR/Scenes/Nivel3_GrimorioAR.unity";

    [MenuItem("Van Helsing AR/12.5 - Mapa grande y frontal (proyeccion)")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != RequiredScene)
        {
            EditorUtility.DisplayDialog("Escena incorrecta",
                "Abre primero la escena:\n" + RequiredScene, "Entendido");
            return;
        }

        GameObject target = GameObject.Find("ImageTarget_Grimorio");
        Transform map = target ? target.transform.Find("MapaCastilloAR") : null;
        GameObject ar = GameObject.Find("ARCamera");
        if (!target || !map || !ar)
        {
            EditorUtility.DisplayDialog("Faltan objetos",
                "Se necesitan ARCamera y ImageTarget_Grimorio > MapaCastilloAR.\n" +
                "No ejecutes el configurador original de nuevo si ya tienes el tutorial.", "OK");
            return;
        }

        Camera camera = ar.GetComponent<Camera>();
        if (!camera)
        {
            EditorUtility.DisplayDialog("Falta Camera", "ARCamera no tiene componente Camera.", "OK");
            return;
        }

        VHARMapPresentation presentation = map.GetComponent<VHARMapPresentation>();
        if (!presentation)
            presentation = Undo.AddComponent<VHARMapPresentation>(map.gameObject);

        // SerializedObject conserva los valores y permite re-aplicar sin duplicar.
        var so = new SerializedObject(presentation);
        so.FindProperty("arCamera").objectReferenceValue = camera;
        so.FindProperty("mapWidth").floatValue = 0.46f;
        so.FindProperty("elevation").floatValue = 0.15f;
        so.FindProperty("faceCamera").boolValue = true;
        so.ApplyModifiedProperties();

        Undo.RecordObject(map, "Mapa AR grande y frontal");
        map.localPosition = new Vector3(0, .15f, 0);
        map.localRotation = Quaternion.identity;
        // El script aplica la escala correcta y orientacion real durante Play.
        EditorUtility.SetDirty(presentation);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Proyeccion AR configurada",
            "Mapa ampliado a 46 cm (antes 29 cm), elevado 15 cm y con orientacion" +
            " de frente a la ARCamera durante Play.\n\n" +
            "Prueba con el telefono horizontal y luego inclinando la camara.\n" +
            "La imagen permanece anclada al marcador y recta en pantalla.", "OK");
    }
}
#endif
