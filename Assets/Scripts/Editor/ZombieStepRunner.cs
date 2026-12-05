using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan konfigurasi ulang animasi Run & Death, rebuild ZombiePetani.prefab,
    /// integrasi Game.unity, dan uji coba Play Mode nyata secara bertahap dengan screenshot DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieStepRunner
    {
        private const string RigDeathShotPath = "DevLog/51-zombie-run-death-rig-animator.png";
        private const string PrefabPosesShotPath = "DevLog/52-zombie-run-attack-death-prefab.png";
        private const string PlaytestShotPath = "DevLog/53-zombie-playtest-combat.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static ZombieStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(PrefabPosesShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(RigDeathShotPath) ? 0 : (!File.Exists(PrefabPosesShotPath) ? 2 : 4);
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
                    ZombieRigWizard.Step1_SetupTexturesAndHumanoidRig();
                    ZombieRigWizard.Step2_CreateAnimatorController();
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(RigDeathShotPath, false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    ZombiePrefabWizard.Step3_CreateZombiePrefabAndData();
                    RepaintAll(false);
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep(PrefabPosesShotPath, false, true);
                    WaveIntegrationWizard.Step4_WireWaveManagerAndEndScreens();
                    RepaintAll(false);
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
            if (Time.timeSinceLevelLoad < 3.6f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            if (_playStage == 0)
            {
                WaveManager wm = Object.FindObjectOfType<WaveManager>();
                ZombieController[] zombies = Object.FindObjectsOfType<ZombieController>();
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                string distInfo = (zombies.Length > 0 && player != null)
                    ? $"{Vector3.Distance(zombies[0].transform.position, player.transform.position):F2}m"
                    : "n/a";

                Debug.Log($"[+62 Apocalypse] Playtest Wave={wm?.CurrentWave ?? 0}, ZombieSpawned={zombies.Length}, Alive={wm?.AliveZombies ?? 0}, DistToPlayer={distInfo}");

                if (zombies.Length > 0 && player != null)
                {
                    Vector3 inFront = player.transform.position + player.transform.forward * 6.8f;
                    Vector3 groundPos = new Vector3(inFront.x, 0f, inFront.z);
                    Rigidbody zrb = zombies[0].GetComponent<Rigidbody>();
                    if (zrb != null) zrb.position = groundPos;
                    zombies[0].transform.position = groundPos;
                    zombies[0].transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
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
