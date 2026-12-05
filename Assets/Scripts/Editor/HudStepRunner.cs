using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pembuatan Crosshair & HUD Canvas (HP, Wave, Score, Amunisi Unlimited)
    /// secara bertahap dan meng-capture 3 screenshot full Unity window ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class HudStepRunner
    {
        private const string FinalShotPath = "DevLog/37-hud-step3-ammo-unlimited-final.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static HudStepRunner()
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
                    HudSetupWizard.Step1_CreateCrosshair();
                    RepaintGameView();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/35-hud-step1-crosshair.png", true, false);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    HudSetupWizard.Step2_CreateHpWaveScorePanels();
                    RepaintGameView();
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/36-hud-step2-hp-wave-score.png", true, false);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    HudSetupWizard.Step3_CreateUnlimitedAmmoAndWire();
                    RepaintGameView();
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 5:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh langkah Crosshair + HUD Canvas & 3 screenshot DevLog/ selesai.");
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
