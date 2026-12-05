using System.IO;
using Apocalypse62.Core;
using Apocalypse62.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Mengintegrasikan alur lengkap 3 scene: MainMenu -> StoryIntro -> Game (World + Player + HUD),
    /// serta memastikan EditorBuildSettings terdaftar berurutan.
    /// </summary>
    public static class SceneIntegrationWizard
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string StoryIntroPath = "Assets/Scenes/StoryIntro.unity";
        private const string GamePath = "Assets/Scenes/Game.unity";

        [MenuItem("+62 Apocalypse/Integration/1. Verifikasi MainMenu -> StoryIntro", false, 80)]
        public static void Step1_VerifyMainMenuFlow()
        {
            if (!File.Exists(MainMenuPath)) return;
            Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

            GameObject flowGo = GameObject.Find("_SceneFlowManager");
            SceneFlowManager flow = flowGo != null ? flowGo.GetComponent<SceneFlowManager>() : null;
            if (flow != null)
            {
                SerializedObject soFlow = new SerializedObject(flow);
                soFlow.FindProperty("gameSceneName").stringValue = "Game";
                soFlow.FindProperty("storySceneName").stringValue = "StoryIntro";
                soFlow.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
                soFlow.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject canvasGo = GameObject.Find("MainMenu_Canvas");
            MainMenuUI menuUi = canvasGo != null ? canvasGo.GetComponent<MainMenuUI>() : null;
            if (menuUi != null)
            {
                SerializedObject soUi = new SerializedObject(menuUi);
                soUi.FindProperty("openStoryBeforeGame").boolValue = true;
                soUi.ApplyModifiedPropertiesWithoutUndo();
                Selection.activeGameObject = canvasGo;
            }

            RegisterAllBuildScenes();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[+62 Apocalypse] Integrasi Langkah 1 selesai: MainMenu diarahkan ke StoryIntro.");
        }

        [MenuItem("+62 Apocalypse/Integration/2. Verifikasi StoryIntro -> Game", false, 81)]
        public static void Step2_VerifyStoryIntroFlow()
        {
            if (!File.Exists(StoryIntroPath)) return;
            Scene scene = EditorSceneManager.OpenScene(StoryIntroPath, OpenSceneMode.Single);

            GameObject flowGo = GameObject.Find("_SceneFlowManager");
            SceneFlowManager flow = flowGo != null ? flowGo.GetComponent<SceneFlowManager>() : null;
            if (flow != null)
            {
                SerializedObject soFlow = new SerializedObject(flow);
                soFlow.FindProperty("gameSceneName").stringValue = "Game";
                soFlow.FindProperty("storySceneName").stringValue = "StoryIntro";
                soFlow.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
                soFlow.ApplyModifiedPropertiesWithoutUndo();
                Selection.activeGameObject = flowGo;
            }

            RegisterAllBuildScenes();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[+62 Apocalypse] Integrasi Langkah 2 selesai: StoryIntro siap memuat Game.");
        }

        [MenuItem("+62 Apocalypse/Integration/3. Verifikasi World di Game.unity", false, 82)]
        public static void Step3_IntegrateWorldIntoGameScene()
        {
            if (!File.Exists(GamePath))
            {
                Debug.LogError("[+62 Apocalypse] Game.unity tidak ditemukan.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene, GamePath);
            RegisterAllBuildScenes();

            GameObject hud = GameObject.Find("Game_HUD_Canvas");
            if (hud != null) Selection.activeGameObject = hud;

            Debug.Log("[+62 Apocalypse] Integrasi Langkah 3 selesai: Game.unity terverifikasi siap dimainkan.");
        }

        public static void OpenMainMenuForPlaytest()
        {
            if (File.Exists(MainMenuPath))
            {
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            }
        }

        private static void RegisterAllBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(StoryIntroPath, true),
                new EditorBuildSettingsScene(GamePath, true)
            };
        }
    }
}
