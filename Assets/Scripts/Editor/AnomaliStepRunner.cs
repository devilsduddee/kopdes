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
    /// Menjalankan build Prefab AnomaliPantjoro (+ TabungGas 3kg berlabel), integrasi WaveManager (Wave 5 & 8),
    /// serta uji Play Mode kejar cepat & ledakan Tabung Gas dengan capture DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class AnomaliStepRunner
    {
        private const string PrefabShotPath = "DevLog/86-anomali-gas-cradled-final.png";
        private const string WireShotPath = "DevLog/82-anomali-step2-game-wave5-wired.png";
        private const string PlaytestShotPath = "DevLog/87-anomali-dmg1-playtest.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;
        private static bool _explodeCaptured;

        private static ZombieController _anomali;
        private static PlayerHealth _playerHealth;

        static AnomaliStepRunner()
        {
            if (File.Exists(PrefabShotPath) && File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(WireShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _explodeCaptured = false;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(PrefabShotPath) ? 0 : (!File.Exists(WireShotPath) ? 2 : 4);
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
                    RepaintAll(false);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(PrefabShotPath, false, true);
                    AnomaliSetupWizard.Step2_WireWaveManagerEasterEgg();
                    RepaintAll(false);
                    if (File.Exists(PlaytestShotPath))
                    {
                        _running = false;
                        EditorApplication.update -= TickEditor;
                    }
                    else
                    {
                        _stage = 2;
                        _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    }
                    break;
                case 2:
                    DevLogCaptureHelper.CaptureStep(WireShotPath, false, true);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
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
                    Vector3 spawnPos = _playerHealth.transform.position + _playerHealth.transform.forward * 5.2f;
                    spawnPos.y = 0f;
                    GameObject go = Object.Instantiate(prefab, spawnPos, Quaternion.identity);
                    _anomali = go.GetComponent<ZombieController>();
                    if (_anomali != null) _anomali.Initialize(wm);
                    Physics.SyncTransforms();
                }

                _playStage = 1;
                return;
            }

            // Tangkap momen tepat setelah ledakan VFX muncul & HP Player turun dari 100 -> 95
            if (!_explodeCaptured && _playerHealth != null && _playerHealth.CurrentHP < 100)
            {
                _explodeCaptured = true;
                _nextTime = EditorApplication.timeSinceStartup + 0.12;
                return;
            }

            if ((_explodeCaptured && EditorApplication.timeSinceStartup >= _nextTime) || Time.timeSinceLevelLoad > 12f)
            {
                Debug.Log($"[+62 Apocalypse] Playtest AnomaliPantjoro Meledak! PlayerHP={_playerHealth?.CurrentHP ?? -1}/100");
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
