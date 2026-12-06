using System.IO;
using Apocalypse62.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pemasangan audio Player_Hit, Player_Lompat, & AnomaliPantjoro_Lari,
    /// lalu menguji ketiganya di Play Mode Game.unity beserta capture DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ExtraAudioStepRunner
    {
        private const string PlayerAudioShotPath = "DevLog/96-audio-fixed-player.png";
        private const string AnomaliAudioShotPath = "DevLog/97-audio-fixed-anomali.png";
        private const string PlaytestShotPath = "DevLog/98-audio-fixed-playtest.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;
        private static GameObject _anomaliTestObj;

        static ExtraAudioStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(AnomaliAudioShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.4;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(PlayerAudioShotPath) ? 0 : (!File.Exists(AnomaliAudioShotPath) ? 2 : 4);
            _nextTime = EditorApplication.timeSinceStartup + 0.6;
            _running = true;
            EditorApplication.update += TickEditor;
        }

        private static void TickEditor()
        {
            if (!_running || Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.update -= TickEditor;
                return;
            }
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_stage)
            {
                case 0:
                    if (AssetDatabase.LoadAssetAtPath<AudioClip>(ExtraAudioWizard.HitAudioPath) == null
                        || AssetDatabase.LoadAssetAtPath<AudioClip>(ExtraAudioWizard.JumpAudioPath) == null
                        || AssetDatabase.LoadAssetAtPath<AudioClip>(ExtraAudioWizard.AnomaliRunAudioPath) == null)
                    {
                        AssetDatabase.Refresh();
                        _nextTime = EditorApplication.timeSinceStartup + 0.6;
                        return;
                    }
                    ExtraAudioWizard.Step1_WirePlayerHitAndJumpAudio();
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(PlayerAudioShotPath, false, true);
                    ExtraAudioWizard.Step2_WireAnomaliRunAudio();
                    RepaintAll(false);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep(AnomaliAudioShotPath, false, true);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    _running = false;
                    EditorApplication.update -= TickEditor;
                    EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    EditorApplication.isPlaying = true;
                    break;
            }
        }

        private static void TickPlayMode()
        {
            if (!_running)
            {
                EditorApplication.update -= TickPlayMode;
                return;
            }
            if (!Application.isPlaying) return;
            if (Time.timeSinceLevelLoad < 2.2f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            PlayerMovementTPS move = Object.FindObjectOfType<PlayerMovementTPS>();
            PlayerHealth health = Object.FindObjectOfType<PlayerHealth>();
            if (move == null || health == null) return;

            if (_playStage == 0)
            {
                move.TriggerJump();
                health.TakeDamage(10);

                GameObject anomaliPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AnomaliSetupWizard.PrefabPath);
                if (anomaliPrefab != null)
                {
                    Vector3 spawnPos = move.transform.position + move.transform.forward * 7.0f;
                    spawnPos.y = 0f;
                    _anomaliTestObj = Object.Instantiate(anomaliPrefab, spawnPos, Quaternion.identity);
                }

                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.22;
                return;
            }

            AudioSource bodySrc = move.transform.Find("Audio_BodySFX")?.GetComponent<AudioSource>();
            AudioSource anomaliSrc = _anomaliTestObj != null ? _anomaliTestObj.GetComponent<AudioSource>() : null;
            string anomaliClipName = anomaliSrc != null && anomaliSrc.clip != null ? anomaliSrc.clip.name : "NULL";
            Debug.Log($"[+62 Apocalypse] Playtest Audio Extra -> BodySFXPlaying={bodySrc != null && bodySrc.isPlaying}, AnomaliLariPlaying={anomaliSrc != null && anomaliSrc.isPlaying}, AnomaliClip={anomaliClipName}, PlayerHP={health.CurrentHP}/100");

            DevLogCaptureHelper.CaptureStep(PlaytestShotPath, true, false);
            _running = false;
            EditorApplication.update -= TickPlayMode;
            EditorApplication.isPlaying = false;
        }

        private static void RepaintAll(bool gameView)
        {
            EditorApplication.ExecuteMenuItem(gameView ? "Window/General/Game" : "Window/General/Scene");
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Repaint();
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
        }
    }
}
