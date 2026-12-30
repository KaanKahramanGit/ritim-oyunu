using RitimOyunu.Client;
using RitimOyunu.Game.Client;
using RitimOyunu.Game.EditorTools;
using RitimOyunu.Game.Town.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RitimOyunu.Game.Town.EditorTools
{
    /// <summary>Kasaba sahnesini koddan kurar. Hareket ve panel, hareket sahnesindekilerin aynısıdır.</summary>
    public static class TownSceneMenu
    {
        private const string Folder = "Assets/RitimOyunu/Scenes";
        private const string ScenePath = Folder + "/Kasaba.unity";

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
            Material material = MoveSceneMenu.BaseMaterial();

            var root = new GameObject("Kasaba");
            root.AddComponent<AudioSource>();
            var conductor = root.AddComponent<BeatConductor>();
            var keys = root.AddComponent<DirectionInput>();
            var mouse = root.AddComponent<MouseInput>();
            var driver = root.AddComponent<MoveTestDriver>();
            var town = root.AddComponent<TownDriver>();
            driver.SetReferences(conductor, keys, town);
            town.SetReferences(conductor, driver, mouse, camera);
            root.AddComponent<MoveTestWorld>().SetReferences(conductor, driver, camera, material);
            root.AddComponent<TownWorldView>().SetReferences(conductor, driver, town, material);
            root.AddComponent<MoveTestPanel>().SetReferences(conductor, driver);
            root.AddComponent<TownPanel>().SetReferences(driver, town);
            root.AddComponent<TownFeedback>().SetReferences(conductor, driver, town);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
