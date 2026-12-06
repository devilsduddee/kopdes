using System.Collections;
using System.Collections.Generic;
using Apocalypse62.Enemy;
using Apocalypse62.Player;
using Apocalypse62.UI;
using UnityEngine;

namespace Apocalypse62.Core
{
    /// <summary>
    /// Mengelola progresi Wave 1-10 dari 4 gerbang gua spawn, pencatatan Score,
    /// pemulihan penuh HP Player antar-wave, serta kondisi Game Over & Victory.
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        [Header("Konfigurasi Wave 1-10")]
        [SerializeField] private List<WaveDataSO> waves = new List<WaveDataSO>();
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private float waveStartDelay = 1.6f;
        [SerializeField] private int maxWave = 10;

        [Header("Fallback & Easter Egg")]
        [SerializeField] private GameObject fallbackZombiePrefab;
        [SerializeField] private ZombieDataSO fallbackZombieData;
        [SerializeField] private ZombieDataSO easterEggData;

        [Header("Referensi Scene")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerMovementTPS playerMovement;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private HUDController hudController;

        private int _currentWave = 1;
        private int _currentScore;
        private int _aliveZombies;
        private int _nextSpawnIndex;
        private bool _gameEnded;
        private Coroutine _spawnCoroutine;

        public int CurrentWave => _currentWave;
        public int CurrentScore => _currentScore;
        public int AliveZombies => _aliveZombies;

        private void Awake()
        {
            if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
            if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovementTPS>();
            if (playerCombat == null) playerCombat = FindObjectOfType<PlayerCombat>();
            if (hudController == null) hudController = FindObjectOfType<HUDController>();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            _currentWave = 1;
            _currentScore = 0;
            _gameEnded = false;

            if (hudController != null)
            {
                hudController.UpdateWave(_currentWave, maxWave);
                hudController.UpdateScore(_currentScore);
            }

            StartWave(_currentWave);
        }

        /// <summary>
        /// Dipanggil sekali oleh ZombieController saat zombie mati atau Easter Egg meledak.
        /// </summary>
        public void HandleZombieDied(int score)
        {
            if (_gameEnded) return;

            _currentScore += Mathf.Max(0, score);
            _aliveZombies = Mathf.Max(0, _aliveZombies - 1);

            if (hudController != null)
            {
                hudController.UpdateScore(_currentScore);
            }

            if (_aliveZombies > 0) return;

            if (_currentWave >= maxWave)
            {
                TriggerVictory();
                return;
            }

            _currentWave++;
            if (playerHealth != null) playerHealth.ResetFullHP();
            if (hudController != null)
            {
                hudController.UpdateWave(_currentWave, maxWave);
                hudController.ShowWaveResetBanner();
            }

            StartWave(_currentWave);
        }

        /// <summary>
        /// Memicu status Game Over (permadeath), menghentikan spawn & membuka kursor.
        /// </summary>
        public void TriggerGameOver()
        {
            if (_gameEnded) return;
            _gameEnded = true;

            if (_spawnCoroutine != null)
            {
                StopCoroutine(_spawnCoroutine);
                _spawnCoroutine = null;
            }

            DisablePlayerControl();
            SceneFlowManager.UnlockCursor();

            if (hudController != null)
            {
                hudController.ShowGameOver(_currentScore, _currentWave);
            }
        }

        private void TriggerVictory()
        {
            if (_gameEnded) return;
            _gameEnded = true;

            if (_spawnCoroutine != null)
            {
                StopCoroutine(_spawnCoroutine);
                _spawnCoroutine = null;
            }

            DisablePlayerControl();
            SceneFlowManager.UnlockCursor();

            if (hudController != null)
            {
                hudController.ShowVictory(_currentScore);
            }
        }

        private void StartWave(int waveNumber)
        {
            if (_gameEnded) return;
            if (_spawnCoroutine != null) StopCoroutine(_spawnCoroutine);
            _spawnCoroutine = StartCoroutine(SpawnWaveRoutine(waveNumber));
        }

        private IEnumerator SpawnWaveRoutine(int waveNumber)
        {
            WaveDataSO data = GetWaveData(waveNumber);
            List<ZombieDataSO> queue = BuildSpawnQueue(data, waveNumber);

            _aliveZombies = queue.Count;
            if (_aliveZombies <= 0)
            {
                HandleZombieDied(0);
                yield break;
            }

            yield return new WaitForSeconds(waveStartDelay);

            float interval = data != null ? Mathf.Max(0.3f, data.SpawnInterval) : Mathf.Max(0.45f, 1.5f - waveNumber * 0.08f);

            for (int i = 0; i < queue.Count; i++)
            {
                if (_gameEnded) yield break;
                SpawnSingleZombie(queue[i]);
                if (i < queue.Count - 1)
                {
                    yield return new WaitForSeconds(interval);
                }
            }

            _spawnCoroutine = null;
        }

        private List<ZombieDataSO> BuildSpawnQueue(WaveDataSO data, int waveNumber)
        {
            List<ZombieDataSO> list = new List<ZombieDataSO>();

            if (data != null && data.Entries != null)
            {
                for (int i = 0; i < data.Entries.Count; i++)
                {
                    WaveEntry entry = data.Entries[i];
                    ZombieDataSO resolvedData = entry.zombieData != null ? entry.zombieData : fallbackZombieData;
                    for (int c = 0; c < entry.count; c++)
                    {
                        list.Add(resolvedData);
                    }
                }
            }

            if (data != null && data.SpawnEasterEgg && easterEggData != null)
            {
                list.Add(easterEggData);
            }

            if (list.Count == 0 && fallbackZombiePrefab != null)
            {
                int fallbackCount = 3 + waveNumber * 2;
                for (int i = 0; i < fallbackCount; i++)
                {
                    list.Add(fallbackZombieData);
                }
            }

            // Acak urutan spawn agar variasi jenis zombie (Petani, Warga, dll) keluar berbaur alami
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                ZombieDataSO tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }

            return list;
        }

        private void SpawnSingleZombie(ZombieDataSO data)
        {
            GameObject prefabToSpawn = data != null && data.Prefab != null ? data.Prefab : fallbackZombiePrefab;
            if (prefabToSpawn == null) return;

            Vector3 spawnPos = GetNextSpawnPosition();
            Vector3 lookTarget = playerHealth != null ? playerHealth.transform.position : Vector3.zero;
            Vector3 flatLook = new Vector3(lookTarget.x - spawnPos.x, 0f, lookTarget.z - spawnPos.z);
            Quaternion spawnRot = flatLook.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flatLook.normalized) : Quaternion.identity;

            GameObject zombieObj = Instantiate(prefabToSpawn, spawnPos, spawnRot);
            ZombieController controller = zombieObj.GetComponent<ZombieController>();
            if (controller != null)
            {
                controller.Initialize(this, data);
            }
        }

        private Vector3 GetNextSpawnPosition()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                return new Vector3(0f, 0f, 38f);
            }

            Transform sp = spawnPoints[_nextSpawnIndex % spawnPoints.Length];
            _nextSpawnIndex++;

            if (sp == null) return new Vector3(0f, 0f, 38f);

            Vector2 jitter = Random.insideUnitCircle * 1.1f;
            return new Vector3(sp.position.x + jitter.x, sp.position.y, sp.position.z + jitter.y);
        }

        private WaveDataSO GetWaveData(int waveNumber)
        {
            if (waves == null) return null;
            for (int i = 0; i < waves.Count; i++)
            {
                if (waves[i] != null && waves[i].WaveNumber == waveNumber) return waves[i];
            }
            int idx = waveNumber - 1;
            return idx >= 0 && idx < waves.Count ? waves[idx] : null;
        }

        private void DisablePlayerControl()
        {
            if (playerMovement != null) playerMovement.SetControlEnabled(false);
            if (playerCombat != null) playerCombat.SetCombatEnabled(false);
        }
    }
}
