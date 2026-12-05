using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan update Animator (Jump + isGrounded), preview closeup 4 pose termasuk JumpAim,
    /// dan update Player di TestWorld.unity lalu meng-capture 3 screenshot ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class JumpStepRunner
    {
        private const string FinalShotPath = "DevLog/33-jump-step3-tps-ready.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static JumpStepRunner()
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
                    PlayerRigWizard.Step2_CreateAnimatorController();
                    RepaintTab("Window/Animation/Animator");
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/31-jump-step1-animator-jump.png", false, false);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    PlayerPrefabWizard.Step3_CreatePrefabs();
                    PlayerPrefabWizard.Step3b_PreviewWeaponPoses();
                    RepaintTab("Window/General/Scene");
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/32-jump-step2-weapon-poses-closeup.png", false, true);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    PlayerPrefabWizard.Step4_SpawnPlayerNearGubukAndCamera();
                    RepaintTab("Window/General/Game");
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 5:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Logic Jump + JumpAim & 3 screenshot DevLog/ selesai.");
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
