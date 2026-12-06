using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using Apocalypse62.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan update Pure Anomali Pantjoro (kebal tembakan, lari 10.0 m/s, damage 1,
    /// muncul di setiap Wave 1-10) dan menguji kekebalan peluru + ledakan di Play Mode + SS DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class PureAnomaliStepRunner
    {
        private const string ConfigShotPath = "DevLog/91-anomali-pure-wave1-10.png";
        private const string PlaytestShotPath = "DevLog/92-anomali-pure-playtest.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        private static ZombieController _anomali;
        private static PlayerHealth _playerHealth;
        private static int _hpBeforeShot;

        static PureAnomaliStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(ConfigShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.4;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(ConfigShotPath) ? 0 : 2;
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
                    AnomaliSetupWizard.Step1_BuildAnomaliRigPrefabAndData();
                    AnomaliSetupWizard.Step2_WireWaveManagerEasterEgg();
                    ZombieDataSO easter = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(AnomaliSetupWizard.DataPath);
                    if (easter != null) Selection.activeObject = easter;
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(ConfigShotPath, false, true);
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

            if (_playStage == 0)
            {
                if (EditorApplication.timeSinceStartup < _nextTime) return;

                WaveManager wm = Object.FindObjectOfType<WaveManager>();
                _playerHealth = Object.FindObjectOfType<PlayerHealth>();
                if (_playerHealth == null) return;

                foreach (ZombieController existing in Object.FindObjectsOfType<ZombieController>())
                {
                    Object.Destroy(existing.gameObject);
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AnomaliSetupWizard.PrefabPath);
                if (prefab != null)
                {
                    Vector3 spawnPos = _playerHealth.transform.position + _playerHealth.transform.forward * 7.2f;
                    spawnPos.y = 0f;
                    GameObject go = Object.Instantiate(prefab, spawnPos, Quaternion.identity);
                    _anomali = go.GetComponent<ZombieController>();
                    if (_anomali != null) _anomali.Initialize(wm);
                    Physics.SyncTransforms();

                    // Uji kekebalan: tembak & beri damage 999, HP anomali harus tetap utuh
                    _hpBeforeShot = _anomali != null ? _anomali.CurrentHP : 0;
                    _anomali?.TakeDamage(999);
                }

                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 0.25;
                return;
            }

            if (_playStage == 1 && EditorApplication.timeSinceStartup >= _nextTime)
            {
                int hpAfterShot = _anomali != null ? _anomali.CurrentHP : -1;
                bool barHidden = _anomali != null && !_anomali.GetComponentInChildren<ZombieHealthBar>(true).gameObject.activeSelf;
                Debug.Log($"[+62 Apocalypse] Playtest Pure Anomali -> HPBefore={_hpBeforeShot}, HPAfter999Dmg={hpAfterShot}, BarHidden={barHidden}");
                DevLogCaptureHelper.CaptureStep(PlaytestShotPath, true, false);

                _running = false;
                EditorApplication.update -= TickPlayMode;
                EditorApplication.isPlaying = false;
            }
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
