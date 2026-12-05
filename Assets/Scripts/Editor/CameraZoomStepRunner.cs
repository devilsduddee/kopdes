using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Meng-capture Inspector & Game View setelah penambahan fitur Zoom ScrollWheel pada PlayerMovementTPS.
    /// </summary>
    [InitializeOnLoad]
    public static class CameraZoomStepRunner
    {
        private const string ShotPath = "DevLog/34-camera-zoom-inspector.png";
        private const string TestWorldPath = "Assets/Scenes/Sandbox/TestWorld.unity";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static CameraZoomStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ShotPath)) return;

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

            if (_stage == 0)
            {
                if (SceneManager.GetActiveScene().path != TestWorldPath && File.Exists(TestWorldPath))
                {
                    EditorSceneManager.OpenScene(TestWorldPath, OpenSceneMode.Single);
                }
                GameObject player = GameObject.Find("Player");
                if (player != null) Selection.activeGameObject = player;

                EditorApplication.ExecuteMenuItem("Window/General/Game");
                EditorApplication.QueuePlayerLoopUpdate();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                _stage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.7;
            }
            else
            {
                DevLogCaptureHelper.CaptureStep(ShotPath, true, false);
                _running = false;
                EditorApplication.update -= Tick;
                Debug.Log("[+62 Apocalypse] Camera Zoom ScrollWheel siap & di-capture ke " + ShotPath);
            }
        }
    }
}
