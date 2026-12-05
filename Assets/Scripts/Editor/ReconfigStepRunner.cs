using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan ulang konfigurasi karakter + animasi baru, penyelarasan skala logis bangunan vs manusia,
    /// preview arah senjata di tiap animasi, dan capture full Unity window ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ReconfigStepRunner
    {
        private const string FinalShotPath = "DevLog/30-reconfig-step4-final-tps.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static ReconfigStepRunner()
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
                    PlayerRigWizard.Step2_CreateAnimatorController();
                    RepaintTab("Window/Animation/Animator");
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/27-reconfig-step1-humanoid-animator.png", false, false);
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
                    DevLogCaptureHelper.CaptureStep("DevLog/28-reconfig-step2-weapon-poses.png", false, true);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    HouseSetupWizard.Step1_CreateHousePrefab();
                    HouseSetupWizard.Step2_PlaceHouseAndPolishLayout();
                    PosRondaSetupWizard.Step1_CreatePosRondaPrefab();
                    PosRondaSetupWizard.Step2_PlacePosRondaAndCleanPad();
                    // Pastikan TiangLampu_01 & Lamp_PointLight disesuaikan sesudah HouseSetupWizard.Step2 (yang sempat buat Rumah_PointLight)
                    LampPostSetupWizard.Step2_PlaceLampsAndTuneLighting();
                    PlayerPrefabWizard.Step4_SpawnPlayerNearGubukAndCamera();
                    RepaintTab("Window/General/Scene");
                    _stage = 5;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 5:
                    DevLogCaptureHelper.CaptureStep("DevLog/29-reconfig-step3-logical-scale-scene.png", false, true);
                    RepaintTab("Window/General/Game");
                    _stage = 6;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 6:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Rekonfigurasi karakter, skala logis bangunan, & arah senjata selesai.");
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
