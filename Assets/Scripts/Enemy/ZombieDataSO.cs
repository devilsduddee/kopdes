using UnityEngine;

namespace Apocalypse62.Enemy
{
    /// <summary>
    /// Konfigurasi ScriptableObject untuk setiap tipe zombie (HP, kecepatan, damage, dan score).
    /// Memudahkan kalibrasi balancing di Inspector tanpa mengubah script.
    /// </summary>
    [CreateAssetMenu(fileName = "ZombieData", menuName = "+62 Apocalypse/Data/Zombie Data")]
    public class ZombieDataSO : ScriptableObject
    {
        [Header("Identitas")]
        [SerializeField] private string zombieId = "petani";
        [SerializeField] private string displayName = "Zombie Petani";

        [Header("Statistik Combat")]
        [SerializeField] private int maxHP = 50;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float attackRange = 1.85f;
        [SerializeField] private float attackCooldown = 1.25f;
        [SerializeField] private float attackHitDelay = 0.42f;

        [Header("Reward & Tipe Khusus")]
        [SerializeField] private int scoreValue = 100;
        [SerializeField] private bool isExploder;
        [SerializeField] private bool isInvulnerable;
        [SerializeField] private GameObject prefab;

        [Header("Audio SFX")]
        [SerializeField] private AudioClip growlSfxClip;
        [SerializeField] private AudioClip attackSfxClip;
        [SerializeField] private AudioClip hitSfxClip;
        [SerializeField] private AudioClip deathSfxClip;
        [SerializeField] private AudioClip explodeSfxClip;
        [SerializeField, Range(0.5f, 1.6f)] private float voicePitch = 1f;

        public string ZombieId => zombieId;
        public string DisplayName => displayName;
        public int MaxHP => maxHP;
        public float MoveSpeed => moveSpeed;
        public int AttackDamage => attackDamage;
        public float AttackRange => attackRange;
        public float AttackCooldown => attackCooldown;
        public float AttackHitDelay => attackHitDelay;
        public int ScoreValue => scoreValue;
        public bool IsExploder => isExploder;
        public bool IsInvulnerable => isInvulnerable;
        public GameObject Prefab => prefab;
        public AudioClip GrowlSfxClip => growlSfxClip;
        public AudioClip AttackSfxClip => attackSfxClip;
        public AudioClip HitSfxClip => hitSfxClip;
        public AudioClip DeathSfxClip => deathSfxClip;
        public AudioClip ExplodeSfxClip => explodeSfxClip;
        public float VoicePitch => voicePitch;

        /// <summary>
        /// Mengatur klip SFX zombie dari Editor wizard.
        /// </summary>
        public void ConfigureAudio(
            AudioClip growl,
            AudioClip attack,
            AudioClip hit,
            AudioClip death,
            AudioClip explode,
            float pitch = 1f)
        {
            growlSfxClip = growl;
            attackSfxClip = attack;
            hitSfxClip = hit;
            deathSfxClip = death;
            explodeSfxClip = explode;
            voicePitch = pitch;
        }

        /// <summary>
        /// Mengisi nilai konfigurasi secara terprogram dari Editor wizard.
        /// </summary>
        public void Configure(
            string id,
            string label,
            int hp,
            float speed,
            int damage,
            float range,
            float cooldown,
            float hitDelay,
            int score,
            bool exploder,
            GameObject zombiePrefab,
            bool invulnerable = false)
        {
            zombieId = id;
            displayName = label;
            maxHP = hp;
            moveSpeed = speed;
            attackDamage = damage;
            attackRange = range;
            attackCooldown = cooldown;
            attackHitDelay = hitDelay;
            scoreValue = score;
            isExploder = exploder;
            isInvulnerable = invulnerable;
            prefab = zombiePrefab;
        }
    }
}
