using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan penempatan Pupuk Terkontaminasi bersandar ke dinding Rumah Kopdes,
    /// Pos Ronda, dan batang Pohon Sawit di Game.unity serta mengambil 3 screenshot ulang ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class PupukStepRunner
    {
        private const string Shot1Path = "DevLog/60-pupuk-fixed-kopdes.png";
        private const string Shot2Path = "DevLog/61-pupuk-fixed-sawit.png";
        private const string Shot3Path = "DevLog/62-pupuk-fixed-overview.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static PupukStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(Shot3Path)) return;

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 0.5;
            _running = true;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!_running || Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.update -= Tick;
                return;
            }
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_stage)
            {
                case 0:
                    PupukSetupWizard.Step2_PlacePupukLeaningAgainstProps();
                    RepaintSceneView();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(Shot1Path, false, true);
                    PupukSetupWizard.FocusPalmTreeCloseup();
                    RepaintSceneView();
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep(Shot2Path, false, true);
                    PupukSetupWizard.FocusArenaOverview();
                    RepaintSceneView();
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep(Shot3Path, false, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Penempatan ulang Pupuk bersandar & 3 screenshot DevLog/57-59 selesai.");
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
