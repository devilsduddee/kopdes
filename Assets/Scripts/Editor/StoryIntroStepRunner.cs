using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pembuatan StoryIntro.unity secara bertahap (1x otomatis)
    /// dan meng-capture 3 screenshot full Unity window ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class StoryIntroStepRunner
    {
        private const string FinalShotPath = "DevLog/43-story-step3-wired-buildsettings.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static StoryIntroStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(FinalShotPath)) return;

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 0.5;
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
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_stage)
            {
                case 0:
                    StoryIntroSetupWizard.Step1_CreateStorySceneBase();
                    RepaintGameView();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/41-story-step1-scene-layout.png", true, false);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    StoryIntroSetupWizard.Step2_CreateTextsAndButtons();
                    RepaintGameView();
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/42-story-step2-slide-buttons.png", true, false);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    StoryIntroSetupWizard.Step3_WireAndRegisterScenes();
                    RepaintGameView();
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 5:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh langkah StoryIntro & 3 screenshot DevLog/ selesai.");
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
