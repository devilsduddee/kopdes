using System;
using System.Collections.Generic;
using Apocalypse62.Enemy;
using UnityEngine;

namespace Apocalypse62.Core
{
    /// <summary>
    /// Entri jumlah spawn per jenis zombie di dalam satu wave.
    /// </summary>
    [Serializable]
    public struct WaveEntry
    {
        public ZombieDataSO zombieData;
        public int count;
    }

    /// <summary>
    /// Konfigurasi ScriptableObject untuk satu Wave (Wave 1-10): daftar zombie, jeda spawn, dan status Easter Egg.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveData", menuName = "+62 Apocalypse/Data/Wave Data")]
    public class WaveDataSO : ScriptableObject
    {
        [SerializeField] private int waveNumber = 1;
        [SerializeField] private float spawnInterval = 1.4f;
        [SerializeField] private List<WaveEntry> entries = new List<WaveEntry>();
        [SerializeField] private bool spawnEasterEgg;

        public int WaveNumber => waveNumber;
        public float SpawnInterval => spawnInterval;
        public IReadOnlyList<WaveEntry> Entries => entries;
        public bool SpawnEasterEgg => spawnEasterEgg;

        public int GetTotalSpawnCount()
        {
            int total = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].count > 0) total += entries[i].count;
            }
            return total;
        }

        /// <summary>
        /// Mengisi konfigurasi wave secara terprogram dari Editor wizard.
        /// </summary>
        public void Configure(int waveNum, float interval, List<WaveEntry> waveEntries, bool includeEasterEgg)
        {
            waveNumber = waveNum;
            spawnInterval = interval;
            entries = waveEntries ?? new List<WaveEntry>();
            spawnEasterEgg = includeEasterEgg;
        }
    }
}
