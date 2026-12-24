using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan polish PlayerAnimator.controller (6 klip) dan pemasangan Pause Menu (Esc)
    /// secara otomatis sekali saat Unity Editor dibuka, lalu mengambil screenshot bukti ke DevLog/.
    /// Menunggu PagarBoundaryStepRunner selesai dulu agar tidak terjadi race condition pada Game.unity.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayerPolishAndPauseStepRunner
    {
        private const string PagarDoneShot = "DevLog/103-pagar-unity-corner.png";
        private const string AnimatorShot = "DevLog/104-player-animator-polished.png";
        private const string FinalShot = "DevLog/105-pause-menu-gameview.png";

        private static int _stage;
        private static double _nextTime;
        private static double _startTime;
        private static bool _running;

        static PlayerPolishAndPauseStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(FinalShot)) return;

            _stage = 0;
            _startTime = EditorApplication.timeSinceStartup;
            _nextTime = _startTime + 1.2;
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
                    // Tunggu runner pagar selesai (atau timeout 25 detik jika dijalankan terpisah)
                    if (!File.Exists(PagarDoneShot) && EditorApplication.timeSinceStartup - _startTime < 25.0)
                    {
                        _nextTime = EditorApplication.timeSinceStartup + 1.0;
                        return;
                    }
                    PlayerPolishAndPauseWizard.PolishPlayerAnimator();
                    EditorApplication.ExecuteMenuItem("Window/Animation/Animator");
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.9;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(AnimatorShot, false, false);
                    PlayerPolishAndPauseWizard.SetupPauseMenuInGameScene();
                    PlayerPolishAndPauseWizard.SetPausePanelPreview(true);
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.9;
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep(FinalShot, true, false);
                    PlayerPolishAndPauseWizard.SetPausePanelPreview(false);
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Polish PlayerAnimator & Pause Menu selesai + 2 screenshot DevLog tersimpan.");
                    break;
            }
        }
    }
}
