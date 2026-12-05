using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pemasangan tekstur/skin, rig, Animator, Prefab ZombieTentara (+ Baton + RiotShield),
    /// penyeimbangan rasio Wave 1-10 sesuai PRD, dan uji Play Mode campuran 3 tipe zombie dengan SS DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieTentaraStepRunner
    {
        private const string RigShotPath = "DevLog/70-zombietentara-clothing-rig-animator.png";
        private const string PrefabShotPath = "DevLog/71-zombietentara-prefab-poses-waves.png";
        private const string PlaytestShotPath = "DevLog/72-zombietentara-playtest-wave3.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static ZombieTentaraStepRunner()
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
                    ZombieTentaraRigWizard.Step1_SetupTexturesRigAndAnimator();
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
                    ZombieTentaraSetupWizard.Step2_CreatePrefabAndBalanceWaves();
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
            if (Time.timeSinceLevelLoad < 4.5f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            if (_playStage == 0)
            {
                WaveManager wm = Object.FindObjectOfType<WaveManager>();
                ZombieController[] existing = Object.FindObjectsOfType<ZombieController>();
                GameObject player = GameObject.FindGameObjectWithTag("Player");

                // Munculkan 1 ZombieTentara di depan tengah, ditambah Petani & Warga di kiri-kanan agar ke-3 jenis terlihat jelas
                GameObject tentaraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieTentaraSetupWizard.TentaraPrefabPath);
                ZombieController tentaraCtrl = null;
                if (tentaraPrefab != null && player != null)
                {
                    Vector3 frontCenter = player.transform.position + player.transform.forward * 6.4f;
                    frontCenter.y = 0f;
                    GameObject tObj = Object.Instantiate(tentaraPrefab, frontCenter, Quaternion.identity);
                    tentaraCtrl = tObj.GetComponent<ZombieController>();
                    if (tentaraCtrl != null) tentaraCtrl.Initialize(wm);
                    Rigidbody trb = tObj.GetComponent<Rigidbody>();
                    if (trb != null) trb.position = frontCenter;
                    tObj.transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
                }

                if (player != null)
                {
                    float[] sideOffsets = { -2.0f, 2.0f };
                    int idx = 0;
                    foreach (ZombieController z in existing)
                    {
                        if (z == tentaraCtrl) continue;
                        float xOff = sideOffsets[idx % sideOffsets.Length];
                        Vector3 targetPos = player.transform.position + player.transform.forward * 6.8f + player.transform.right * xOff;
                        Vector3 groundPos = new Vector3(targetPos.x, 0f, targetPos.z);
                        Rigidbody zrb = z.GetComponent<Rigidbody>();
                        if (zrb != null) zrb.position = groundPos;
                        z.transform.position = groundPos;
                        z.transform.LookAt(new Vector3(player.transform.position.x, 0f, player.transform.position.z));
                        idx++;
                        if (idx >= 2) break;
                    }
                    Physics.SyncTransforms();
                }

                int totalInScene = Object.FindObjectsOfType<ZombieController>().Length;
                Debug.Log($"[+62 Apocalypse] Playtest 3 Zombie (Petani+Warga+Tentara) aktif | Wave={wm?.CurrentWave ?? 0}, TotalZombiesInScene={totalInScene}");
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
