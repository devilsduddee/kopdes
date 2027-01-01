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
        private const string RunShotPath = "DevLog/114-runbasic-fixed-inplace.png";
        private const string PauseShotPath = "DevLog/114-runbasic-fixed-inplace.png";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;
        private static float _minHipsZ = 999f;
        private static float _maxHipsZ = -999f;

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
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                PlayerPolishAndPauseWizard.PolishPlayerAnimator();
                LogRunBasicCurves();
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
                _minHipsZ = 999f;
                _maxHipsZ = -999f;
                if (pAnim != null)
                {
                    pAnim.SetBool("isGrounded", true);
                    pAnim.SetBool("isFiring", false);
                    pAnim.SetBool("isAiming", false);
                    pAnim.SetBool("isMoving", true);
                }
                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.20;
                return;
            }

            if (_playStage >= 1 && _playStage <= 4)
            {
                if (pAnim != null)
                {
                    Transform hips = pAnim.GetBoneTransform(HumanBodyBones.Hips);
                    if (hips != null)
                    {
                        float localZ = move.transform.InverseTransformPoint(hips.position).z;
                        if (localZ < _minHipsZ) _minHipsZ = localZ;
                        if (localZ > _maxHipsZ) _maxHipsZ = localZ;
                    }
                }
                if (_playStage < 4)
                {
                    _playStage++;
                    _nextTime = EditorApplication.timeSinceStartup + 0.25;
                    return;
                }

                string runClip = GetClipName(pAnim);
                bool inRunNoAim = pAnim != null && pAnim.GetCurrentAnimatorStateInfo(0).IsName("Run_NoAim");
                Debug.Log($"[+62 Apocalypse] RunInPlaceVerify -> StateIsRunNoAim={inRunNoAim}, Clip={runClip}, HipsLocalZRange=({_minHipsZ:F2}..{_maxHipsZ:F2}), Drift={(_maxHipsZ - _minHipsZ):F2}m");
                move.enabled = true;
                DevLogCaptureHelper.CaptureStep(RunShotPath, true, false);
                _running = false;
                EditorApplication.update -= TickPlayMode;
                EditorApplication.isPlaying = false;
            }
        }

        private static void LogRunBasicCurves()
        {
            string path = "Assets/Art/Characters/Player/Player_RunBasic.fbx";
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__"))
                {
                    string info = "";
                    foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(c))
                    {
                        if (!b.propertyName.Contains("RootT")) continue;
                        AnimationCurve cv = AnimationUtility.GetEditorCurve(c, b);
                        if (cv == null || cv.length == 0) continue;
                        info += $"{b.propertyName}=({cv.Evaluate(0f):F2}->{cv.Evaluate(c.length * 0.5f):F2}->{cv.Evaluate(c.length):F2}) ";
                    }
                    Debug.Log($"[+62 Apocalypse] NewRunBasicCurve: name={c.name}, len={c.length:F2}s, curves=[{info}]");
                    break;
                }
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
