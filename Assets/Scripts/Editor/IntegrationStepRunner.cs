using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan integrasi 3 scene (MainMenu -> StoryIntro -> Game) secara bertahap
    /// dan meng-capture 3 screenshot bukti ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class IntegrationStepRunner
    {
        private const string FinalShotPath = "DevLog/46-integ-step3-game-world-integrated.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static IntegrationStepRunner()
        {
            if (File.Exists(FinalShotPath)) return;

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 0.6;
            _running = true;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!_running)
            {
                EditorApplication.update -= Tick;
                return;
            }

            // Tunggu sampai Unity benar-benar di Edit Mode (tidak sedang Play Mode)
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _nextTime = EditorApplication.timeSinceStartup + 0.8;
                return;
            }

            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_stage)
            {
                case 0:
                    SceneIntegrationWizard.Step1_VerifyMainMenuFlow();
                    RepaintGameView();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/44-integ-step1-mainmenu-flow.png", true, false);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    SceneIntegrationWizard.Step2_VerifyStoryIntroFlow();
                    RepaintGameView();
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/45-integ-step2-storyintro-flow.png", true, false);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    SceneIntegrationWizard.Step3_IntegrateWorldIntoGameScene();
                    RepaintGameView();
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 5:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    SceneIntegrationWizard.OpenMainMenuForPlaytest();
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Integrasi MainMenu -> StoryIntro -> Game selesai & siap Playtest!");
                    break;
            }
        }

        private static void RepaintGameView()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            System.Type gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType != null)
            {
                EditorWindow gv = EditorWindow.GetWindow(gameViewType, false, null, false);
                if (gv != null) gv.Repaint();
            }
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
        }
    }
}
