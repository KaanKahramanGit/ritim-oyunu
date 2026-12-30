using RitimOyunu.Client;
using RitimOyunu.Game.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RitimOyunu.Game.EditorTools
{
    /// <summary>Hareket deneme sahnesini koddan kurar.</summary>
    public static class MoveSceneMenu
    {
        private const string Folder = "Assets/RitimOyunu/Scenes";
        private const string ScenePath = Folder + "/Hareket.unity";
        private const string MaterialPath = Folder + "/HareketTemel.mat";

        [MenuItem("Ritim Oyunu/Hareket sahnesini oluştur")]
        private static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Hareket", "Sahne zaten var. Üzerine yazılsın mı?", "Üzerine yaz", "Vazgeç"))
                return;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/RitimOyunu", "Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera camera = Camera.main; // Varsayılan sahnenin kamerası MainCamera etiketlidir

            var root = new GameObject("Hareket");
            root.AddComponent<AudioSource>();
            var conductor = root.AddComponent<BeatConductor>();
            var input = root.AddComponent<DirectionInput>();
            var driver = root.AddComponent<MoveTestDriver>();
            driver.SetReferences(conductor, input);
            root.AddComponent<MoveTestWorld>().SetReferences(conductor, driver, camera, BaseMaterial());
            root.AddComponent<MoveTestPanel>().SetReferences(conductor, driver);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>Sahnenin gösterdiği bu malzeme, gölgelendiricinin derlenmiş oyuna girmesini sağlar.</summary>
        private static Material BaseMaterial()
        {
            Shader shader = MoveTestWorld.FindShader();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (shader == null) return material;
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssets();
            }
            return material;
        }
    }
}
