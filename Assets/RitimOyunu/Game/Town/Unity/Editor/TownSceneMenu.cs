using RitimOyunu.Game.Town.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RitimOyunu.Game.Town.EditorTools
{
    /// <summary>Kasaba sahnesini koddan kurar.</summary>
    public static class TownSceneMenu
    {
        private const string Folder = "Assets/RitimOyunu/Scenes";
        private const string ScenePath = Folder + "/Kasaba.unity";
        private const string MaterialPath = Folder + "/HareketTemel.mat"; // Adı eskiden kaldı; sahne ona bağlı

        [MenuItem("Ritim Oyunu/Kasaba sahnesini oluştur")]
        private static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Kasaba", "Sahne zaten var. Üzerine yazılsın mı?", "Üzerine yaz", "Vazgeç"))
                return;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/RitimOyunu", "Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera camera = Camera.main; // Varsayılan sahnenin kamerası MainCamera etiketlidir
            Material material = BaseMaterial();

            var root = new GameObject("Kasaba");
            var mouse = root.AddComponent<MouseInput>();
            var town = root.AddComponent<TownDriver>();
            town.SetReferences(mouse, camera);
            root.AddComponent<TownGroundView>().SetReferences(town, camera, material);
            root.AddComponent<TownWorldView>().SetReferences(town, material);
            root.AddComponent<TownPanel>().SetReferences(town);
            root.AddComponent<TownFeedback>().SetReferences(town);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>Sahnenin gösterdiği bu malzeme, gölgelendiricinin derlenmiş oyuna girmesini sağlar.</summary>
        private static Material BaseMaterial()
        {
            Shader shader = TownGroundView.FindShader();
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
