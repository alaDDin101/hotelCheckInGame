using CheckoutAtDawn.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheckoutAtDawn.Editor
{
    public static class MenuGenerator
    {
        public const string BootPath = "Assets/_Game/Scenes/Boot.unity";
        public const string MenuPath = "Assets/_Game/Scenes/Menu.unity";

        [MenuItem("Checkout at Dawn/Generate Menus")]
        public static void GenerateMenu()
        {
            Generate();
        }

        public static void Generate()
        {
            var boot = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var bootGo = new GameObject("Boot");
            bootGo.AddComponent<BootDirector>();
            EditorSceneManager.SaveScene(boot, BootPath);

            var menu = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var menuGo = new GameObject("Menu");
            menuGo.AddComponent<MenuDirector>();
            EditorSceneManager.SaveScene(menu, MenuPath);

            AssetDatabase.SaveAssets();
            Debug.Log("Generated Boot and Menu scenes.");
        }
    }
}
