using RitimOyunu.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RitimOyunu.EditorTools
{
    /// <summary>Deneme sahnesini koddan kurar; elle yazılmış sahne dosyası gerekmez.</summary>
    public static class BeatClockSceneMenu
    {
        private const string Folder = "Assets/RitimOyunu/Scenes";
        private const string ScenePath = Folder + "/VurusSaati.unity";

        [MenuItem("Ritim Oyunu/Vuruş saati sahnesini oluştur")]
        private static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Vuruş saati", "Sahne zaten var. Üzerine yazılsın mı?", "Üzerine yaz", "Vazgeç"))
                return;

            // Varsayılan kurulum kamera (AudioListener ile) ve ışık içerir.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var root = new GameObject("VurusSaati");
            root.AddComponent<AudioSource>();
            var conductor = root.AddComponent<BeatConductor>();
            var tapInput = root.AddComponent<TapInput>();
            var driftTest = root.AddComponent<DriftTest>();
            driftTest.SetConductor(conductor);
            root.AddComponent<BeatClockPanel>().SetReferences(conductor, tapInput, driftTest);

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "VurusKupu";
            cube.transform.SetPositionAndRotation(new Vector3(2.5f, 1f, 0f), Quaternion.Euler(0f, 30f, 0f));
            cube.AddComponent<BeatCube>().SetConductor(conductor);

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/RitimOyunu", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
