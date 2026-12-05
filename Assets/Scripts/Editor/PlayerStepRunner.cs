using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan 4 langkah setup Player (Camo/Humanoid, Animator, Prefab, Spawn dekat Gubuk + TPS Camera)
    /// dan meng-capture 5 screenshot full Unity window secara bertahap ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayerStepRunner
    {
        private const string FinalShotPath = "DevLog/26-player-step5-tps-camera-gameview.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static PlayerStepRunner()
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
                    PlayerRigWizard.Step1_SetupCamoAndHumanoidRig();
                    RepaintTab("Window/General/Scene");
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/22-player-step1-camo-humanoid.png", false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    PlayerRigWizard.Step2_CreateAnimatorController();
                    RepaintTab("Window/Animation/Animator");
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/23-player-step2-animator.png", false, false);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    PlayerPrefabWizard.Step3_CreatePrefabs();
                    RepaintTab("Window/General/Scene");
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 5:
                    DevLogCaptureHelper.CaptureStep("DevLog/24-player-step3-prefab-scripts.png", false, true);
                    _stage = 6;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 6:
                    PlayerPrefabWizard.Step4_SpawnPlayerNearGubukAndCamera();
                    RepaintTab("Window/General/Scene");
                    _stage = 7;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 7:
                    DevLogCaptureHelper.CaptureStep("DevLog/25-player-step4-spawn-gubuk-scene.png", false, true);
                    RepaintTab("Window/General/Game");
                    _stage = 8;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 8:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh langkah Player + Kamera TPS + 5 screenshot DevLog/ selesai.");
                    break;
            }
        }

        private static void RepaintTab(string menuPath)
        {
            EditorApplication.ExecuteMenuItem(menuPath);
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Repaint();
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
