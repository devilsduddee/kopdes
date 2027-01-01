using System.Collections;
using Apocalypse62.Core;
using Apocalypse62.Player;
using UnityEngine;

namespace Apocalypse62.Enemy
{
    /// <summary>
    /// AI Zombie berbasis Rigidbody: selalu melacak posisi Player secara real-time,
    /// menghindari halangan statis (pohon/gubuk) dengan raycast ringan, dan menyerang
    /// menggunakan animasi ayunan senjata (egrek) serta melapor kematian 1x ke WaveManager.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class ZombieController : MonoBehaviour
    {
        [Header("Data & Referensi")]
        [SerializeField] private ZombieDataSO zombieData;
        [SerializeField] private Animator animator;
        [SerializeField] private ZombieHealthBar healthBar;

        [Header("Fallback Tuning (jika ZombieDataSO kosong)")]
        [SerializeField] private int fallbackMaxHP = 50;
        [SerializeField] private float fallbackMoveSpeed = 3.2f;
        [SerializeField] private int fallbackAttackDamage = 10;
        [SerializeField] private float fallbackAttackRange = 1.85f;
        [SerializeField] private float fallbackAttackCooldown = 1.25f;
        [SerializeField] private float fallbackAttackHitDelay = 0.42f;
        [SerializeField] private int fallbackScoreValue = 100;

        [Header("Tracking & Avoidance")]
        [SerializeField] private float turnSpeed = 10f;
        [SerializeField] private float obstacleCheckDistance = 1.75f;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private float deathDestroyDelay = 2.4f;

        [Header("Audio SFX")]
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
        [SerializeField] private Vector2 growlIntervalRange = new Vector2(4.5f, 9.5f);

        private static readonly int IsMovingHash = Animator.StringToHash("isMoving");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int DeathHash = Animator.StringToHash("Death");
        private static readonly int IsDeadHash = Animator.StringToHash("isDead");
        private static readonly int BaseColorId = Shader.PropertyToID("_Color");

        private Rigidbody _rb;
        private CapsuleCollider _collider;
        private WaveManager _waveManager;
        private Transform _playerTransform;
        private PlayerHealth _playerHealth;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _flashBlock;

        private int _currentHP;
        private float _nextAttackTime;
        private float _nextTargetSearchTime;
        private float _nextGrowlTime;
        private bool _isAttacking;
        private bool _isDead;
        private bool _isMovingState;

        public int CurrentHP => _currentHP;
        public int MaxHP => zombieData != null ? zombieData.MaxHP : fallbackMaxHP;
        private float MoveSpeed => zombieData != null ? zombieData.MoveSpeed : fallbackMoveSpeed;
        private int AttackDamage => zombieData != null ? zombieData.AttackDamage : fallbackAttackDamage;
        private float AttackRange => zombieData != null ? zombieData.AttackRange : fallbackAttackRange;
        private float AttackCooldown => zombieData != null ? zombieData.AttackCooldown : fallbackAttackCooldown;
        private float AttackHitDelay => zombieData != null ? zombieData.AttackHitDelay : fallbackAttackHitDelay;
        private int ScoreValue => zombieData != null ? zombieData.ScoreValue : fallbackScoreValue;
        private bool IsExploder => zombieData != null && zombieData.IsExploder;
        private bool IsInvulnerable => zombieData != null && zombieData.IsInvulnerable;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _collider = GetComponent<CapsuleCollider>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (healthBar == null) healthBar = GetComponentInChildren<ZombieHealthBar>(true);
            if (sfxAudioSource == null && !IsExploder) sfxAudioSource = GetComponent<AudioSource>();
            _nextGrowlTime = Time.time + Random.Range(1.5f, growlIntervalRange.y);

            _renderers = GetComponentsInChildren<Renderer>(true);
            _flashBlock = new MaterialPropertyBlock();

            if (!CompareTag("Zombie"))
            {
                gameObject.tag = "Zombie";
            }

            _currentHP = MaxHP;
            RefreshHealthBarVisibility();
        }

        private void Start()
        {
            FindPlayerTarget();
        }

        /// <summary>
        /// Menghubungkan instance zombie dengan WaveManager aktif saat spawn.
        /// </summary>
        public void Initialize(WaveManager manager)
        {
            _waveManager = manager;
            _currentHP = MaxHP;
            RefreshHealthBarVisibility();
            FindPlayerTarget();
        }

        /// <summary>
        /// Overload inisialisasi dengan override ZombieDataSO dari WaveManager.
        /// </summary>
        public void Initialize(WaveManager manager, ZombieDataSO data)
        {
            if (data != null) zombieData = data;
            Initialize(manager);
        }

        private void FixedUpdate()
        {
            if (_isDead) return;

            if (_playerTransform == null && Time.time >= _nextTargetSearchTime)
            {
                _nextTargetSearchTime = Time.time + 0.5f;
                FindPlayerTarget();
            }

            if (_playerTransform == null || (_playerHealth != null && _playerHealth.CurrentHP <= 0))
            {
                StopHorizontalMovement();
                SetMovingAnim(false);
                return;
            }

            Vector3 toPlayer = _playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            if (distance > 0.05f)
            {
                Vector3 lookDir = toPlayer / distance;
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, turnSpeed * Time.fixedDeltaTime));
            }

            if (IsExploder && distance <= AttackRange)
            {
                ExplodeOnPlayer();
                return;
            }

            if (distance > AttackRange * 0.9f && !_isAttacking)
            {
                Vector3 desiredDir = distance > 0.05f ? toPlayer / distance : transform.forward;
                Vector3 steerDir = ComputeSteerDirection(desiredDir);
                _rb.velocity = new Vector3(steerDir.x * MoveSpeed, _rb.velocity.y, steerDir.z * MoveSpeed);
                _rb.angularVelocity = Vector3.zero;
                SetMovingAnim(true);
                TryPlayGrowlSfx();
            }
            else
            {
                StopHorizontalMovement();
                SetMovingAnim(false);

                if (!_isAttacking && Time.time >= _nextAttackTime && distance <= AttackRange + 0.15f)
                {
                    StartCoroutine(PerformMeleeAttackRoutine());
                }
            }
        }

        /// <summary>
        /// Menerima damage dari peluru Player; mencegah kematian ganda lewat guard _isDead.
        /// </summary>
        public void TakeDamage(int amount)
        {
            if (_isDead || amount <= 0 || IsInvulnerable) return;

            _currentHP = Mathf.Max(0, _currentHP - amount);
            if (healthBar != null) healthBar.SetHealth(_currentHP, MaxHP);
            StartCoroutine(HitFlashRoutine());

            if (_currentHP <= 0)
            {
                Die();
            }
            else if (zombieData != null)
            {
                PlayZombieSfx(zombieData.HitSfxClip, sfxVolume * 0.85f);
            }
        }

        private IEnumerator PerformMeleeAttackRoutine()
        {
            _isAttacking = true;
            _nextAttackTime = Time.time + AttackCooldown;

            if (animator != null)
            {
                animator.SetTrigger(AttackHash);
            }
            if (zombieData != null) PlayZombieSfx(zombieData.AttackSfxClip, sfxVolume);

            yield return new WaitForSeconds(AttackHitDelay);

            if (!_isDead && _playerTransform != null && _playerHealth != null && _playerHealth.CurrentHP > 0)
            {
                Vector3 delta = _playerTransform.position - transform.position;
                delta.y = 0f;
                if (delta.magnitude <= AttackRange + 0.7f)
                {
                    _playerHealth.TakeDamage(AttackDamage);
                }
            }

            float remainingCooldown = Mathf.Max(0.15f, AttackCooldown - AttackHitDelay);
            yield return new WaitForSeconds(remainingCooldown * 0.55f);
            _isAttacking = false;
        }

        private void ExplodeOnPlayer()
        {
            if (_isDead) return;
            _isDead = true;

            if (healthBar != null) healthBar.Hide();
            AudioClip explodeClip = zombieData != null ? zombieData.ExplodeSfxClip : null;
            ExplosionEffectUtility.Spawn(transform.position + Vector3.up * 1.0f, explodeClip, 1f);

            if (_playerHealth != null && _playerHealth.CurrentHP > 0)
            {
                _playerHealth.TakeDamage(AttackDamage);
            }

            if (_waveManager != null)
            {
                _waveManager.HandleZombieDied(IsInvulnerable ? 0 : ScoreValue);
            }

            Destroy(gameObject);
        }

        private void RefreshHealthBarVisibility()
        {
            if (healthBar == null) return;
            if (IsInvulnerable) healthBar.Hide();
            else healthBar.SetHealth(_currentHP, MaxHP);
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;

            StopAllCoroutines();
            ApplyFlashColor(Color.white);
            StopHorizontalMovement();
            SetMovingAnim(false);
            if (healthBar != null) healthBar.Hide();

            if (animator != null)
            {
                animator.SetBool(IsDeadHash, true);
                animator.SetTrigger(DeathHash);
            }

            if (_collider != null) _collider.enabled = false;
            if (_rb != null)
            {
                _rb.isKinematic = true;
            }
            if (zombieData != null) PlayZombieSfx(zombieData.DeathSfxClip, sfxVolume);

            if (_waveManager != null)
            {
                _waveManager.HandleZombieDied(ScoreValue);
            }

            Destroy(gameObject, deathDestroyDelay);
        }

        private Vector3 ComputeSteerDirection(Vector3 desiredDir)
        {
            Vector3 origin = transform.position + Vector3.up * 0.85f;
            if (!IsObstacleAhead(origin, desiredDir, obstacleCheckDistance))
            {
                return desiredDir;
            }

            float[] testAngles = { 35f, -35f, 65f, -65f, 95f, -95f };
            foreach (float angle in testAngles)
            {
                Vector3 candidate = Quaternion.Euler(0f, angle, 0f) * desiredDir;
                if (!IsObstacleAhead(origin, candidate, obstacleCheckDistance))
                {
                    return candidate.normalized;
                }
            }

            return desiredDir;
        }

        private bool IsObstacleAhead(Vector3 origin, Vector3 dir, float maxDist)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, maxDist, obstacleMask, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                Transform t = hit.collider.transform;
                if (t == transform || t.IsChildOf(transform)) continue;
                if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Zombie") || hit.collider.CompareTag("Bullet")) continue;
                return true;
            }
            return false;
        }

        private void FindPlayerTarget()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) return;

            _playerTransform = playerObj.transform;
            _playerHealth = playerObj.GetComponent<PlayerHealth>();
        }

        private void StopHorizontalMovement()
        {
            if (_rb == null || _rb.isKinematic) return;
            _rb.velocity = new Vector3(0f, _rb.velocity.y, 0f);
            _rb.angularVelocity = Vector3.zero;
        }

        private void SetMovingAnim(bool moving)
        {
            if (animator == null || _isMovingState == moving) return;
            _isMovingState = moving;
            animator.SetBool(IsMovingHash, moving);
        }

        private void TryPlayGrowlSfx()
        {
            if (IsExploder || zombieData == null || zombieData.GrowlSfxClip == null) return;
            if (Time.time < _nextGrowlTime) return;
            _nextGrowlTime = Time.time + Random.Range(growlIntervalRange.x, growlIntervalRange.y);
            PlayZombieSfx(zombieData.GrowlSfxClip, sfxVolume * 0.55f);
        }

        private void PlayZombieSfx(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (sfxAudioSource == null)
            {
                sfxAudioSource = gameObject.AddComponent<AudioSource>();
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.spatialBlend = 1f;
                sfxAudioSource.rolloffMode = AudioRolloffMode.Linear;
                sfxAudioSource.minDistance = 4f;
                sfxAudioSource.maxDistance = 32f;
            }
            float basePitch = zombieData != null ? zombieData.VoicePitch : 1f;
            sfxAudioSource.pitch = basePitch * Random.Range(0.92f, 1.08f);
            sfxAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private IEnumerator HitFlashRoutine()
        {
            ApplyFlashColor(new Color(1f, 0.45f, 0.45f, 1f));
            yield return new WaitForSeconds(0.08f);
            ApplyFlashColor(Color.white);
        }

        private void ApplyFlashColor(Color tint)
        {
            if (_renderers == null) return;
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_flashBlock);
                _flashBlock.SetColor(BaseColorId, tint);
                r.SetPropertyBlock(_flashBlock);
            }
        }
    }
}
