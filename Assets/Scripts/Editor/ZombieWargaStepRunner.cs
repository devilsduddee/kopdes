using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan konfigurasi tekstur, rig, Animator, Prefab ZombieWarga (+Dodos),
    /// penyeimbangan rasio Wave 1-10, serta uji Play Mode campuran Petani + Warga dengan SS DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieWargaStepRunner
    {
        private const string RigShotPath = "DevLog/64-zombiewarga-step2-clothing-rig-animator.png";
        private const string PrefabShotPath = "DevLog/67-zombiewarga-dodos-fixed.png";
        private const string PlaytestShotPath = "DevLog/68-zombiewarga-playtest-fixed.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static ZombieWargaStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(PrefabShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(RigShotPath) ? 0 : (!File.Exists(PrefabShotPath) ? 2 : 4);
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
                    ZombieWargaRigWizard.Step1_SetupTexturesRigAndAnimator();
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(RigShotPath, false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    ZombieWargaSetupWizard.Step2_CreatePrefabAndBalanceWaves();
                    RepaintAll(false);
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep(PrefabShotPath, false, true);
                    EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.6;
                    break;
                case 4:
                    _running = false;
                    EditorApplication.update -= TickEditor;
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
            if (Time.timeSinceLevelLoad < 5.0f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            if (_playStage == 0)
            {
                WaveManager wm = Object.FindObjectOfType<WaveManager>();
                ZombieController[] zombies = Object.FindObjectsOfType<ZombieController>();
                GameObject player = GameObject.FindGameObjectWithTag("Player");

                Debug.Log($"[+62 Apocalypse] Mixed Wave Playtest Wave={wm?.CurrentWave ?? 0}, Spawned={zombies.Length}, Alive={wm?.AliveZombies ?? 0}");

                if (player != null)
                {
                    int idx = 0;
                    foreach (ZombieController z in zombies)
                    {
                        float xOff = (idx % 2 == 0) ? -1.4f : 1.4f;
                        Vector3 targetPos = player.transform.position + player.transform.forward * (6.5f + idx * 0.6f) + player.transform.right * xOff;
                        Vector3 groundPos = new Vector3(targetPos.x, 0f, targetPos.z);
                        Rigidbody zrb = z.GetComponent<Rigidbody>();
                        if (zrb != null) zrb.position = groundPos;
                        z.transform.position = groundPos;
                        z.transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
                        idx++;
                        if (idx >= 3) break;
                    }
                    Physics.SyncTransforms();
                }

                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.35;
                return;
            }

            _running = false;
            EditorApplication.update -= TickPlayMode;

            DevLogCaptureHelper.CaptureStep(PlaytestShotPath, true, false);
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
