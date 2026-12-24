using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Mengatur tembakan senjata api awal Player (tanpa reload/batas amunisi),
    /// fire rate cooldown, efek suara tembakan, serta parameter animasi bidik/tembak.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public event Action OnWeaponFired;

        [Header("Referensi Tembakan")]
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Animator animator;
        [SerializeField] private float fireRate = 0.22f;
        [SerializeField] private float maxAimDistance = 100f;

        [Header("Timing Pose Animasi")]
        [SerializeField] private float firingHoldDuration = 0.28f;
        [SerializeField] private float aimHoldDuration = 2.2f;

        [Header("Audio Tembakan")]
        [SerializeField] private AudioSource shootAudioSource;
        [SerializeField] private AudioClip shootSfxClip;
        [SerializeField, Range(0f, 1f)] private float shootSfxVolume = 0.85f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);

        private float _nextFireTime;
        private float _firingHoldTimer;
        private float _aimHoldTimer;
        private bool _canShoot = true;

        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int IsFiringHash = Animator.StringToHash("isFiring");
        private static readonly int IsAimingHash = Animator.StringToHash("isAiming");

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (aimCamera == null) aimCamera = Camera.main;
            if (shootAudioSource == null) shootAudioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (_firingHoldTimer > 0f) _firingHoldTimer -= Time.deltaTime;
            if (_aimHoldTimer > 0f) _aimHoldTimer -= Time.deltaTime;

            bool holdingFire = false;
            bool holdingAim = false;

            if (_canShoot && Cursor.lockState == CursorLockMode.Locked)
            {
                holdingFire = Input.GetMouseButton(0);
                holdingAim = Input.GetMouseButton(1);

                if (holdingFire)
                {
                    TryFireShot();
                }
            }

            UpdateAnimatorCombatState(holdingFire, holdingAim);
        }

        /// <summary>
        /// Menembakkan 1 peluru dan memutar suara tembakan bila cooldown siap.
        /// </summary>
        public bool TryFireShot()
        {
            if (!_canShoot || Time.timeScale <= 0f || Time.time < _nextFireTime) return false;
            _nextFireTime = Time.time + fireRate;
            _firingHoldTimer = firingHoldDuration;
            _aimHoldTimer = aimHoldDuration;
            FireWeapon();
            return true;
        }

        public void SetCombatEnabled(bool enabledState)
        {
            _canShoot = enabledState;
            if (!enabledState)
            {
                _firingHoldTimer = 0f;
                _aimHoldTimer = 0f;
                UpdateAnimatorCombatState(false, false);
            }
        }

        private void UpdateAnimatorCombatState(bool holdingFire, bool holdingAim)
        {
            if (animator == null) return;
            bool isFiring = holdingFire || _firingHoldTimer > 0f;
            bool isAiming = isFiring || holdingAim || _aimHoldTimer > 0f;
            animator.SetBool(IsFiringHash, isFiring);
            animator.SetBool(IsAimingHash, isAiming);
        }

        private void FireWeapon()
        {
            if (animator != null)
            {
                animator.SetBool(IsFiringHash, true);
                animator.SetBool(IsAimingHash, true);
                animator.SetTrigger(AttackHash);
            }

            PlayShootSfx();
            OnWeaponFired?.Invoke();
            if (bulletPrefab == null || muzzlePoint == null) return;

            Vector3 targetPoint = GetAimTargetPoint();
            Vector3 shootDir = (targetPoint - muzzlePoint.position).normalized;
            if (shootDir.sqrMagnitude < 0.001f) shootDir = transform.forward;

            Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(shootDir));
        }

        private void PlayShootSfx()
        {
            if (shootAudioSource == null || shootSfxClip == null) return;
            shootAudioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
            shootAudioSource.PlayOneShot(shootSfxClip, shootSfxVolume);
        }

        private Vector3 GetAimTargetPoint()
        {
            if (aimCamera == null) return muzzlePoint.position + transform.forward * maxAimDistance;

            Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, maxAimDistance, ~0, QueryTriggerInteraction.Ignore);

            float closestDist = maxAimDistance;
            Vector3 closestPoint = ray.GetPoint(maxAimDistance);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform == transform) continue;
                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    closestPoint = hit.point;
                }
            }

            return closestPoint;
        }
    }
}
