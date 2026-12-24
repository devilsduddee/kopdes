using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pembuatan Prefab pagar kayu runcing & penggantian Boundary_Sementara
    /// di Game.unity secara bertahap dan mengambil 3 screenshot full window Unity ke DevLog/.
    /// Berhenti otomatis permanen setelah DevLog/103-pagar-unity-corner.png tersedia.
    /// </summary>
    [InitializeOnLoad]
    public static class PagarBoundaryStepRunner
    {
        private const string SegmentFbxPath = "Assets/Art/Environment/Pagar_Kayu_Runcing.fbx";
        private const string CornerFbxPath = "Assets/Art/Environment/Pagar_Tiang_Sudut.fbx";
        private const string FinalShotPath = "DevLog/103-pagar-unity-corner.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static PagarBoundaryStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(FinalShotPath)) return;

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 0.8;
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
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(SegmentFbxPath) == null ||
                        AssetDatabase.LoadAssetAtPath<GameObject>(CornerFbxPath) == null)
                    {
                        AssetDatabase.Refresh();
                        _nextTime = EditorApplication.timeSinceStartup + 0.8;
                        return;
                    }
                    PagarBoundarySetupWizard.BuildAndInstallBoundaryFence();
                    PagarBoundarySetupWizard.FocusNorthFenceCloseup();
                    RepaintSceneView();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.9;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep("DevLog/101-pagar-unity-closeup.png", false, true);
                    PagarBoundarySetupWizard.FocusArenaOverview();
                    RepaintSceneView();
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.9;
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep("DevLog/102-pagar-unity-arena.png", false, true);
                    PagarBoundarySetupWizard.FocusCornerCloseup();
                    RepaintSceneView();
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.9;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, false, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Pagar kayu runcing terpasang & 3 screenshot DevLog selesai.");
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
