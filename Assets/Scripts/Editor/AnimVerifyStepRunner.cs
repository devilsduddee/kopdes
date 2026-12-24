using System.IO;
using Apocalypse62.Enemy;
using Apocalypse62.Player;
using Apocalypse62.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Memverifikasi penggantian klip Run_NoAim ke Player_RunBasic dan fungsi Pause Menu (Esc)
    /// di Play Mode Game.unity beserta capture screenshot DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class AnimVerifyStepRunner
    {
        private const string RunShotPath = "DevLog/107-run-basic-playtest.png";
        private const string PauseShotPath = "DevLog/108-pause-menu-playtest.png";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static AnimVerifyStepRunner()
        {
            if (File.Exists(PauseShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                _playStage = 0;
                _nextTime = EditorApplication.timeSinceStartup + 0.5;
                _running = true;
                EditorApplication.update += TickPlayMode;
                return;
            }

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 0.8;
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

            if (_stage == 0)
            {
                PlayerPolishAndPauseWizard.PolishPlayerAnimator();
                Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
                GameObject player = GameObject.Find("Player");
                if (player != null)
                {
                    Animator anim = player.GetComponentInChildren<Animator>(true);
                    if (anim != null)
                    {
                        anim.enabled = true;
                        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                            "Assets/Art/Animations/PlayerAnimator.controller");
                        anim.avatar = AssetDatabase.LoadAssetAtPath<Avatar>("Assets/Art/Characters/Player/Player_Idle.fbx");
                    }
                    EditorSceneManager.SaveScene(scene, GameScenePath);
                }
                _stage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.6;
                return;
            }

            _running = false;
            EditorApplication.update -= TickEditor;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
        }

        private static void TickPlayMode()
        {
            if (!_running)
            {
                EditorApplication.update -= TickPlayMode;
                return;
            }
            if (!Application.isPlaying) return;
            if (Time.timeSinceLevelLoad < 2.0f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            PlayerMovementTPS move = Object.FindObjectOfType<PlayerMovementTPS>();
            HUDController hud = Object.FindObjectOfType<HUDController>();
            if (move == null || hud == null) return;

            Animator pAnim = move.GetComponentInChildren<Animator>(true);
            if (_playStage == 0)
            {
                move.enabled = false;
                if (pAnim != null)
                {
                    pAnim.SetBool("isGrounded", true);
                    pAnim.SetBool("isFiring", false);
                    pAnim.SetBool("isAiming", false);
                    pAnim.SetBool("isMoving", true);
                }
                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.35;
                return;
            }

            if (_playStage == 1)
            {
                string runClip = GetClipName(pAnim);
                bool inRunNoAim = pAnim != null && pAnim.GetCurrentAnimatorStateInfo(0).IsName("Run_NoAim");
                Debug.Log($"[+62 Apocalypse] RunVerify -> StateIsRunNoAim={inRunNoAim}, Clip={runClip}");
                DevLogCaptureHelper.CaptureStep(RunShotPath, true, false);

                hud.TogglePause();
                _playStage = 2;
                _nextTime = EditorApplication.timeSinceStartup + 0.25;
                return;
            }

            if (_playStage == 2)
            {
                GameObject pausePanel = GameObject.Find("Panel_Pause");
                bool pausedOk = Time.timeScale == 0f && Cursor.visible && Cursor.lockState == CursorLockMode.None && pausePanel != null;
                Debug.Log($"[+62 Apocalypse] PauseVerify -> PausedOk={pausedOk}, TimeScale={Time.timeScale}, CursorVisible={Cursor.visible}, Lock={Cursor.lockState}");
                DevLogCaptureHelper.CaptureStep(PauseShotPath, true, false);

                hud.ResumeGame();
                move.enabled = true;
                Debug.Log($"[+62 Apocalypse] ResumeVerify -> TimeScale={Time.timeScale}, Lock={Cursor.lockState}");
                _running = false;
                EditorApplication.update -= TickPlayMode;
                EditorApplication.isPlaying = false;
            }
        }

        private static string GetClipName(Animator anim)
        {
            if (anim == null || !anim.isInitialized) return "UNINIT";
            AnimatorClipInfo[] infos = anim.GetCurrentAnimatorClipInfo(0);
            return infos != null && infos.Length > 0 && infos[0].clip != null ? infos[0].clip.name : "NONE";
        }
    }
}
