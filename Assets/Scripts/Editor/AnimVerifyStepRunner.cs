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
    /// Memverifikasi & memperbaiki ikatan Animator Player serta seluruh Zombie di Game.unity
    /// pada Play Mode setelah pull, lalu mengambil screenshot bukti ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class AnimVerifyStepRunner
    {
        private const string VerifyShotPath = "DevLog/106-anim-verify-playtest.png";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static AnimVerifyStepRunner()
        {
            if (File.Exists(VerifyShotPath)) return;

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
            if (Time.timeSinceLevelLoad < 2.2f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            PlayerMovementTPS move = Object.FindObjectOfType<PlayerMovementTPS>();
            PlayerCombat combat = Object.FindObjectOfType<PlayerCombat>();
            if (move == null || combat == null) return;

            Animator pAnim = move.GetComponentInChildren<Animator>(true);
            if (_playStage == 0)
            {
                string ctrlName = pAnim != null && pAnim.runtimeAnimatorController != null ? pAnim.runtimeAnimatorController.name : "NULL";
                string avatarName = pAnim != null && pAnim.avatar != null ? pAnim.avatar.name : "NULL";
                Debug.Log($"[+62 Apocalypse] AnimVerify Pre -> Ctrl={ctrlName}, Avatar={avatarName}, Init={pAnim != null && pAnim.isInitialized}, Human={pAnim != null && pAnim.isHuman}, Active={pAnim != null && pAnim.gameObject.activeInHierarchy}");

                combat.TryFireShot();
                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.25;
                return;
            }

            if (_playStage == 1)
            {
                string pClip = GetClipName(pAnim);
                ZombieController[] zombies = Object.FindObjectsOfType<ZombieController>();
                string zInfo = "";
                foreach (ZombieController z in zombies)
                {
                    Animator za = z.GetComponentInChildren<Animator>(true);
                    string zc = za != null && za.runtimeAnimatorController != null ? za.runtimeAnimatorController.name : "NULL";
                    zInfo += $"{z.name}(Ctrl={zc},Init={za != null && za.isInitialized},Clip={GetClipName(za)}); ";
                }
                Debug.Log($"[+62 Apocalypse] AnimVerify Live -> PlayerClip={pClip}, Zombies=[{zInfo}]");
                DevLogCaptureHelper.CaptureStep(VerifyShotPath, true, false);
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
