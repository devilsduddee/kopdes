using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan konfigurasi & penyambungan 13 file audio baru secara otomatis sekali saat
    /// Unity Editor dibuka, lalu mengambil 2 screenshot bukti ke DevLog/.
    /// Berhenti permanen setelah DevLog/110-audio-full-game-wired.png tersedia.
    /// </summary>
    [InitializeOnLoad]
    public static class FullAudioStepRunner
    {
        private const string Shot1Path = "DevLog/109-audio-full-assets-so.png";
        private const string FinalShotPath = "DevLog/110-audio-full-game-wired.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static FullAudioStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(FinalShotPath)) return;

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 1.0;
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
                    if (AssetDatabase.LoadAssetAtPath<AudioClip>(FullAudioSetupWizard.GameBgmPath) == null ||
                        AssetDatabase.LoadAssetAtPath<AudioClip>(FullAudioSetupWizard.AnomaliExplodePath) == null)
                    {
                        AssetDatabase.Refresh();
                        _nextTime = EditorApplication.timeSinceStartup + 0.8;
                        return;
                    }
                    FullAudioSetupWizard.Step1_WireZombieAndAnomaliAudio();
                    FullAudioSetupWizard.Step2_WirePlayerExtraAudio();
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(Shot1Path, false, false);
                    FullAudioSetupWizard.Step3_WireBgmAndUiAudioInScenes();
                    AssetDatabase.SaveAssets();
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.9;
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep(FinalShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Integrasi 13 audio lengkap & 2 screenshot DevLog (109-110) selesai.");
                    break;
            }
        }
    }
}
