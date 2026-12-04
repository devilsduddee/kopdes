using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan setup Prefab & penyebaran layout PohonSawit + zona Rumah/Pos Ronda secara bertahap
    /// dan meng-capture screenshot full Unity window tiap langkah ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class PalmTreeStepRunner
    {
        private const string FinalShotPath = "DevLog/11-tree-step3-gameview-dusk.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static PalmTreeStepRunner()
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
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(PalmTreeSetupWizard.FbxPath) == null)
                    {
                        AssetDatabase.Refresh();
                        _nextTime = EditorApplication.timeSinceStartup + 0.6;
                        return;
                    }
                    PalmTreeSetupWizard.Step1_CreatePalmTreePrefab();
                    RepaintViews(true);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/09-tree-step1-prefab-collider.png", false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    PalmTreeSetupWizard.Step2_ScatterPalmTreesWithBuildingZones();
                    RepaintViews(true);
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep("DevLog/10-tree-step2-layout-sceneview.png", false, true);
                    RepaintViews(false);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 4:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh langkah PohonSawit + Zona Rumah/Pos Ronda & 3 screenshot DevLog/ selesai.");
                    break;
            }
        }

        private static void RepaintViews(bool sceneTab)
        {
            EditorApplication.ExecuteMenuItem(sceneTab ? "Window/General/Scene" : "Window/General/Game");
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
