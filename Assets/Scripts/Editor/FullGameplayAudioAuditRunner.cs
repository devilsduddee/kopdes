using System.IO;
using Apocalypse62.Core;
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
    /// Audit Play Mode menyeluruh setelah FullAudioStepRunner selesai:
    /// memastikan Player Animator, gerakan, tembak, lompat, Pause Esc, BGM,
    /// dan seluruh 4 jenis Zombie/Anomali + audio baru berjalan normal tanpa error.
    /// Berhenti permanen setelah DevLog/111-full-gameplay-audio-audit.png dibuat.
    /// </summary>
    [InitializeOnLoad]
    public static class FullGameplayAudioAuditRunner
    {
        private const string PrereqShot = "DevLog/110-audio-full-game-wired.png";
        private const string AuditShot = "DevLog/111-full-gameplay-audio-audit.png";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static FullGameplayAudioAuditRunner()
        {
            if (File.Exists(AuditShot)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(PrereqShot))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _nextTime = EditorApplication.timeSinceStartup + 1.5;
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

            if (!File.Exists(PrereqShot) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                _nextTime = EditorApplication.timeSinceStartup + 1.0;
                return;
            }

            if (SceneManager.GetActiveScene().path != GameScenePath)
            {
                EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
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
            if (Time.timeSinceLevelLoad < 2.2f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            PlayerMovementTPS move = Object.FindObjectOfType<PlayerMovementTPS>();
            PlayerCombat combat = Object.FindObjectOfType<PlayerCombat>();
            PlayerHealth health = Object.FindObjectOfType<PlayerHealth>();
            HUDController hud = Object.FindObjectOfType<HUDController>();
            WaveManager wm = Object.FindObjectOfType<WaveManager>();
            if (move == null || combat == null || health == null || hud == null || wm == null) return;

            Animator pAnim = move.GetComponentInChildren<Animator>(true);

            if (_playStage == 0)
            {
                GameObject bgmObj = GameObject.Find("_BGM_Game");
                AudioSource bgmSrc = bgmObj != null ? bgmObj.GetComponent<AudioSource>() : null;
                bool bgmOk = bgmSrc != null && bgmSrc.clip != null && bgmSrc.isPlaying;

                string pCtrl = pAnim != null && pAnim.runtimeAnimatorController != null ? pAnim.runtimeAnimatorController.name : "NULL";
                bool animOk = pAnim != null && pAnim.isInitialized && pAnim.isHuman && pCtrl == "PlayerAnimator";

                move.TriggerJump();
                combat.TryFireShot();
                health.TakeDamage(5);

                string zAudit = AuditZombiePrefabs();
                Debug.Log($"[+62 Apocalypse] FullAudit Step1 -> AnimOk={animOk}(Ctrl={pCtrl}), BGMPlaying={bgmOk}, HP={health.CurrentHP}/{health.MaxHP}, Wave={wm.CurrentWave}, {zAudit}");

                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.35;
                return;
            }

            if (_playStage == 1)
            {
                string clipNow = GetClipName(pAnim);
                hud.TogglePause();
                bool pauseOk = Time.timeScale == 0f && Cursor.visible && Cursor.lockState == CursorLockMode.None;
                hud.ResumeGame();
                bool resumeOk = Time.timeScale == 1f && Cursor.lockState == CursorLockMode.Locked;
                health.ResetFullHP();

                Debug.Log($"[+62 Apocalypse] FullAudit Step2 -> PlayerClip={clipNow}, PauseOk={pauseOk}, ResumeOk={resumeOk}, ResetHP={health.CurrentHP}/{health.MaxHP}");
                DevLogCaptureHelper.CaptureStep(AuditShot, true, false);

                _running = false;
                EditorApplication.update -= TickPlayMode;
                EditorApplication.isPlaying = false;
            }
        }

        private static string AuditZombiePrefabs()
        {
            string[] paths =
            {
                "Assets/Prefabs/Zombies/ZombieWarga.prefab",
                "Assets/Prefabs/Zombies/ZombiePetani.prefab",
                "Assets/Prefabs/Zombies/ZombieTentara.prefab",
                "Assets/Prefabs/Zombies/AnomaliPantjoro.prefab"
            };
            string res = "Zombies=[";
            foreach (string p in paths)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (pf == null) { res += p + ":MISSING; "; continue; }
                Animator a = pf.GetComponentInChildren<Animator>(true);
                AudioSource s = pf.GetComponent<AudioSource>();
                bool hasCtrl = a != null && a.runtimeAnimatorController != null;
                res += $"{pf.name}(Ctrl={hasCtrl},Src={s != null}); ";
            }
            return res + "]";
        }

        private static string GetClipName(Animator anim)
        {
            if (anim == null || !anim.isInitialized) return "UNINIT";
            AnimatorClipInfo[] infos = anim.GetCurrentAnimatorClipInfo(0);
            return infos != null && infos.Length > 0 && infos[0].clip != null ? infos[0].clip.name : "NONE";
        }
    }
}
