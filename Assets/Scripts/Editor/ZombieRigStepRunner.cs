using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pemasangan tekstur baju ZombiePetani, Humanoid Rig Mixamo, dan AnimatorController
    /// secara bertahap serta mengambil screenshot full window Unity ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieRigStepRunner
    {
        private const string RigShotPath = "DevLog/48-zombie-step2-clothing-rig-animator.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static ZombieRigStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(RigShotPath)) return;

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
                    ZombieRigWizard.Step1_SetupTexturesAndHumanoidRig();
                    ZombieRigWizard.Step2_CreateAnimatorController();
                    RepaintViews();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(RigShotPath, false, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Zombie Langkah 2 selesai -> " + RigShotPath);
                    break;
            }
        }

        private static void RepaintViews()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Scene");
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Repaint();
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
        }
    }
}
