using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pemasangan Overhead HP Bar pada seluruh Prefab Zombie, lalu menguji
    /// pengurangan HP saat ditembak BulletProjectile hingga mati di Play Mode Game.unity + SS DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieHealthBarStepRunner
    {
        private const string PrefabShotPath = "DevLog/73-hpbar-step1-prefabs-inspector.png";
        private const string HitShotPath = "DevLog/74-hpbar-step2-playtest-hit.png";
        private const string KillShotPath = "DevLog/75-hpbar-step3-playtest-kill.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        private static ZombieController _petani;
        private static ZombieController _warga;
        private static ZombieController _tentara;
        private static Transform _playerTf;

        static ZombieHealthBarStepRunner()
        {
            if (File.Exists(KillShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(PrefabShotPath) && !File.Exists(KillShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(PrefabShotPath) ? 0 : 2;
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
                    ZombieHealthBarWizard.Step1_AttachHealthBarsToAllZombies();
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(PrefabShotPath, false, true);
                    EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.6;
                    break;
                case 2:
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
            if (Time.timeSinceLevelLoad < 2.2f) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_playStage)
            {
                case 0:
                    SetupPlaytestTrioAndFireFirstShots();
                    _playStage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.30;
                    break;
                case 1:
                    int pHp = _petani != null ? _petani.CurrentHP : -1;
                    int tHp = _tentara != null ? _tentara.CurrentHP : -1;
                    int wHp = _warga != null ? _warga.CurrentHP : -1;
                    Debug.Log($"[+62 Apocalypse] Playtest HP Drop -> Warga={wHp}/25 (Green), Petani={pHp}/50 (Yellow), Tentara={tHp}/125 (Red)");
                    DevLogCaptureHelper.CaptureStep(HitShotPath, true, false);

                    FireBulletAt(_petani);
                    FireBulletAt(_warga);
                    _playStage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.55;
                    break;
                case 2:
                    WaveManager wm = Object.FindObjectOfType<WaveManager>();
                    Debug.Log($"[+62 Apocalypse] Playtest Kill -> Score={wm?.CurrentScore ?? 0}, AliveRemaining={wm?.AliveZombies ?? -1}");
                    DevLogCaptureHelper.CaptureStep(KillShotPath, true, false);
                    _running = false;
                    EditorApplication.update -= TickPlayMode;
                    EditorApplication.isPlaying = false;
                    break;
            }
        }

        private static void SetupPlaytestTrioAndFireFirstShots()
        {
            WaveManager wm = Object.FindObjectOfType<WaveManager>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            _playerTf = player != null ? player.transform : null;
            if (_playerTf == null) return;

            // Bersihkan zombie spawn acak sementara agar 3 zombie uji tampil rapi di depan kamera Player
            foreach (ZombieController existing in Object.FindObjectsOfType<ZombieController>())
            {
                Object.Destroy(existing.gameObject);
            }

            _warga = SpawnTestZombie("Assets/Prefabs/Zombies/ZombieWarga.prefab", wm, -1.9f, 5.8f);
            _petani = SpawnTestZombie("Assets/Prefabs/Zombies/ZombiePetani.prefab", wm, 0.0f, 5.8f);
            _tentara = SpawnTestZombie("Assets/Prefabs/Zombies/ZombieTentara.prefab", wm, 1.9f, 5.8f);
            Physics.SyncTransforms();

            // Tembak Petani 1 peluru asli (50 -> 25 HP kuning) & Tentara 4x25 dmg (125 -> 25 HP merah)
            FireBulletAt(_petani);
            if (_tentara != null)
            {
                for (int i = 0; i < 4; i++) _tentara.TakeDamage(25);
            }
        }

        private static ZombieController SpawnTestZombie(string prefabPath, WaveManager wm, float sideOffset, float forwardDist)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null || _playerTf == null) return null;

            Vector3 pos = _playerTf.position + _playerTf.forward * forwardDist + _playerTf.right * sideOffset;
            pos.y = 0f;
            Vector3 lookDir = new Vector3(_playerTf.position.x - pos.x, 0f, _playerTf.position.z - pos.z);
            Quaternion rot = lookDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(lookDir) : Quaternion.identity;

            GameObject go = Object.Instantiate(prefab, pos, rot);
            ZombieController zc = go.GetComponent<ZombieController>();
            if (zc != null) zc.Initialize(wm);
            return zc;
        }

        private static void FireBulletAt(ZombieController target)
        {
            if (target == null || _playerTf == null) return;
            GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bullet.prefab");
            if (bulletPrefab == null) return;

            Vector3 targetChest = target.transform.position + Vector3.up * 1.0f;
            Vector3 dirToZombie = (targetChest - (_playerTf.position + Vector3.up * 1.0f)).normalized;
            Vector3 spawnPos = targetChest - dirToZombie * 1.15f;

            Object.Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(dirToZombie));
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
