using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pembuatan MainMenu simpel secara bertahap (1x otomatis) dengan jeda real-time
    /// agar Hierarchy, Game View, dan Inspector ter-repaint sempurna sebelum di-capture ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class MainMenuStepRunner
    {
        private const string FinalShotPath = "DevLog/08-menu-step4-final.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static MainMenuStepRunner()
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
                    MainMenuSetupWizard.ImportTmpEssentialsIfNeeded();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    if (TMP_Settings.instance == null || Shader.Find("TextMeshPro/Distance Field") == null)
                    {
                        _nextTime = EditorApplication.timeSinceStartup + 0.5;
                        return;
                    }
                    MainMenuSetupWizard.Step1_SetupFontsAndBackground();
                    RepaintEditorForShot();
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.6;
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep("DevLog/05-menu-step1-bg.png", true);
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.4;
                    break;
                case 3:
                    MainMenuSetupWizard.Step2_CreateSimpleTexts();
                    RepaintEditorForShot();
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.6;
                    break;
                case 4:
                    DevLogCaptureHelper.CaptureStep("DevLog/06-menu-step2-teks.png", true);
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.4;
                    break;
                case 5:
                    MainMenuSetupWizard.Step3_CreateSimpleButtons();
                    RepaintEditorForShot();
                    _stage = 6;
                    _nextTime = EditorApplication.timeSinceStartup + 0.6;
                    break;
                case 6:
                    DevLogCaptureHelper.CaptureStep("DevLog/07-menu-step3-tombol.png", true);
                    _stage = 7;
                    _nextTime = EditorApplication.timeSinceStartup + 0.4;
                    break;
                case 7:
                    MainMenuSetupWizard.Step4_WireScriptsAndBuildSettings();
                    RepaintEditorForShot();
                    _stage = 8;
                    _nextTime = EditorApplication.timeSinceStartup + 0.6;
                    break;
                case 8:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh 4 langkah MainMenu simpel & screenshot full window selesai.");
                    break;
            }
        }

        private static void RepaintEditorForShot()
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
