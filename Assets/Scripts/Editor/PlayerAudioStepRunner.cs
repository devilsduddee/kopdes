using System.IO;
using Apocalypse62.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan setup Audio tembakan Player & menguji tembakan beruntun di Play Mode Game.unity
    /// dengan capture screenshot bertahap ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayerAudioStepRunner
    {
        private const string SetupShotPath = "DevLog/78-audio-step1-importer-player-prefab.png";
        private const string PlaytestShotPath = "DevLog/79-audio-step2-playtest-fire-sfx.png";

        private static int _stage;
        private static int _playStage;
        private static int _shotsFired;
        private static double _nextTime;
        private static bool _running;

        static PlayerAudioStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(SetupShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _shotsFired = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(SetupShotPath) ? 0 : 2;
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
                    if (AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerAudioWizard.ShootAudioPath) == null)
                    {
                        AssetDatabase.Refresh();
                        _nextTime = EditorApplication.timeSinceStartup + 0.6;
                        return;
                    }
                    PlayerAudioWizard.Step1_ConfigureAndWireShootAudio();
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(SetupShotPath, false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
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

            PlayerCombat combat = Object.FindObjectOfType<PlayerCombat>();
            if (combat == null) return;

            if (_playStage < 3)
            {
                if (combat.TryFireShot()) _shotsFired++;
                _playStage++;
                _nextTime = EditorApplication.timeSinceStartup + 0.24;
                return;
            }

            AudioSource src = combat.GetComponent<AudioSource>();
            int bulletCount = Object.FindObjectsOfType<BulletProjectile>().Length;
            Debug.Log($"[+62 Apocalypse] Playtest Shoot SFX -> ShotsFired={_shotsFired}, AudioPlaying={src != null && src.isPlaying}, ActiveBullets={bulletCount}");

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
