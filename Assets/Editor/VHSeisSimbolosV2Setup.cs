#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Vuforia;

// Repara los targets creados por el menu 13, sin duplicar la escena ni borrar datos.
public static class VHSeisSimbolosV2Setup
{
    const string ScenePath = "Assets/AR/Scenes/Nivel3_GrimorioAR.unity";
    const string MarkerRoot = "Assets/AR/Markers/SeisSimbolos/";
    const string ClipPath = "Assets/AR/Audio/Grimorio_Activacion_Corta.wav";
    static readonly string[] Names={"CASTILLO","DRACULA","MURCIELAGOS","ARMAS","PALANCAS","ESCAPA"};

    [MenuItem("Van Helsing AR/14 - Actualizar papel original y sonido por simbolo")]
    public static void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path!=ScenePath) {
            EditorUtility.DisplayDialog("Escena incorrecta","Abre " + ScenePath,"OK"); return;
        }
        var controller=Object.FindFirstObjectByType<VHSeisSimbolosController>(FindObjectsInactive.Include);
        if (!controller) {
            // Si no se alcanzo a ejecutar el menu 13, crear primero el sistema.
            VHSeisSimbolosSetup.Setup();
            controller=Object.FindFirstObjectByType<VHSeisSimbolosController>(FindObjectsInactive.Include);
        }
        if (!controller) {
            EditorUtility.DisplayDialog("Falta configuracion","Revisa los errores de Console. Ejecuta primero el menu 13.","OK");return;
        }
        var so=new SerializedObject(controller);
        var a=so.FindProperty("targets");
        if (a == null || a.arraySize!=6) {
            EditorUtility.DisplayDialog("Targets incompletos","No hay seis ImageTargets conectados.","OK");return;
        }
        for(int i=0;i<6;i++) {
            string path=MarkerRoot+"Marcador_"+(i+1).ToString("00")+"_"+Names[i]+".png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            Texture2D texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture || texture.width<600) {
                EditorUtility.DisplayDialog("Marcador incorrecto",path,"OK");return;
            }
            var target=a.GetArrayElementAtIndex(i).objectReferenceValue as ImageTargetBehaviour;
            if (!target) { EditorUtility.DisplayDialog("Target perdido","Indice "+i,"OK");return; }
            var ts=new SerializedObject(target);
            var img=ts.FindProperty("mRuntimeTexture");
            var typ=ts.FindProperty("mImageTargetType");
            var width=ts.FindProperty("mWidth");
            if (img==null || typ==null || width==null) {
                EditorUtility.DisplayDialog("Vuforia incompatible","Vuforia no expone los campos de ImageTarget esperados.","OK");return;
            }
            typ.intValue=3; // From Image, esquema ya usado por Vuforia 11.4.4 en este proyecto
            img.objectReferenceValue=texture;
            width.floatValue=.091f; // Cada simbolo ocupa ~9.1 cm de la hoja A4
            ts.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
        AudioClip clip=AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);
        if(!clip) { EditorUtility.DisplayDialog("Falta audio","No encuentro "+ClipPath,"OK");return; }
        AudioSource sound=controller.GetComponent<AudioSource>();
        if(!sound) sound=controller.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        sound.loop=false;
        sound.spatialBlend=0f; // UI 2D, no se atenua con la distancia a la hoja
        so.Update();
        so.FindProperty("audioSource").objectReferenceValue=sound;
        so.FindProperty("symbolChangeClip").objectReferenceValue=clip;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Grimorio listo", "Los seis nuevos simbolos se enlazaron a las seis pantallas originales. Sonido listo: primer simbolo y cada cambio. Imprime la hoja A4 horizontal al 100%.","OK");
    }
}
#endif
