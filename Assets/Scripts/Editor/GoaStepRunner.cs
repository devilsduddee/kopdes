using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pembuatan Prefab GoaSpawn & pemasangan 4 pintu gua spawn di TestWorld.unity
    /// secara bertahap dan meng-capture 3 screenshot full Unity window ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class GoaStepRunner
    {
        private const string FinalShotPath = "DevLog/40-goa-step3-closeup.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static GoaStepRunner()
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
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(GoaSetupWizard.FbxPath) == null)
                    {
                        AssetDatabase.Refresh();
                        _nextTime = EditorApplication.timeSinceStartup + 0.6;
                        return;
                    }
                    GoaSetupWizard.Step1_CreateGoaPrefab();
                    RepaintSceneView();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/38-goa-step1-prefab-arch-colliders.png", false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    GoaSetupWizard.Step2_PlaceFourGoaGates();
                    RepaintSceneView();
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/39-goa-step2-4gates-sceneview.png", false, true);
                    GoaSetupWizard.FocusNorthGateCloseup();
                    RepaintSceneView();
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 4:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, false, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh langkah Goa Spawn & 3 screenshot DevLog/ selesai.");
                    break;
            }
        }

        private static void RepaintSceneView()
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
