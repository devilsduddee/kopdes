using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Mengkalibrasi HP ZombieDataSO sesuai hasil playtest & karakteristik FR-05 PRD
    /// (Warga 75 / 3 hit, Petani 125 / 5 hit, Tentara 250 / 10 hit) serta menguji di Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieBalanceStepRunner
    {
        private const string AssetShotPath = "DevLog/76-hp-rebalance-assets.png";
        private const string PlaytestShotPath = "DevLog/77-hp-rebalance-playtest.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        private static ZombieController _warga;
        private static ZombieController _petani;
        private static ZombieController _tentara;
        private static Transform _playerTf;

        static ZombieBalanceStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(AssetShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(AssetShotPath) ? 0 : 2;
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
                    ApplyCalibratedHpToAssets();
                    EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
                    ZombieDataSO tentara = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(ZombieTentaraSetupWizard.TentaraDataPath);
                    if (tentara != null) Selection.activeObject = tentara;
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(AssetShotPath, false, true);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    _running = false;
                    EditorApplication.update -= TickEditor;
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    EditorApplication.isPlaying = true;
                    break;
            }
        }

        private static void ApplyCalibratedHpToAssets()
        {
            UpdateZombieHpAsset(ZombieWargaSetupWizard.WargaDataPath, 75);
            UpdateZombieHpAsset(ZombiePrefabWizard.ZombieDataPath, 125);
            UpdateZombieHpAsset(ZombieTentaraSetupWizard.TentaraDataPath, 250);
            AssetDatabase.SaveAssets();
            Debug.Log("[+62 Apocalypse] Kalibrasi HP Zombie sesuai FR-05 PRD: Warga=75 (3 hit), Petani=125 (5 hit), Tentara=250 (10 hit).");
        }

        private static void UpdateZombieHpAsset(string path, int newMaxHp)
        {
            ZombieDataSO data = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(path);
            if (data == null) return;
            SerializedObject so = new SerializedObject(data);
            so.FindProperty("maxHP").intValue = newMaxHp;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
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

            if (_playStage == 0)
            {
                WaveManager wm = Object.FindObjectOfType<WaveManager>();
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                _playerTf = player != null ? player.transform : null;
                if (_playerTf == null) return;

                foreach (ZombieController existing in Object.FindObjectsOfType<ZombieController>())
                {
                    Object.Destroy(existing.gameObject);
                }

                _warga = SpawnTestZombie("Assets/Prefabs/Zombies/ZombieWarga.prefab", wm, -1.9f, 5.8f);
                _petani = SpawnTestZombie("Assets/Prefabs/Zombies/ZombiePetani.prefab", wm, 0.0f, 5.8f);
                _tentara = SpawnTestZombie("Assets/Prefabs/Zombies/ZombieTentara.prefab", wm, 1.9f, 5.8f);
                Physics.SyncTransforms();

                // Uji ketahanan baru: Warga kena 1 hit (75->50 Kuning), Petani kena 2 hit (125->75 Kuning), Tentara kena 7 hit (250->75 Merah)
                if (_warga != null) _warga.TakeDamage(25);
                if (_petani != null) _petani.TakeDamage(50);
                if (_tentara != null) _tentara.TakeDamage(175);

                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.30;
                return;
            }

            Debug.Log($"[+62 Apocalypse] Rebalance Playtest -> Warga={_warga?.CurrentHP}/75, Petani={_petani?.CurrentHP}/125, Tentara={_tentara?.CurrentHP}/250");
            DevLogCaptureHelper.CaptureStep(PlaytestShotPath, true, false);
            _running = false;
            EditorApplication.update -= TickPlayMode;
            EditorApplication.isPlaying = false;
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
