using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Mengatur tembakan senjata api awal Player (tanpa reload/batas amunisi)
    /// dengan fire rate cooldown dan efek suara tembakan beruntun.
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

        [Header("Audio Tembakan")]
        [SerializeField] private AudioSource shootAudioSource;
        [SerializeField] private AudioClip shootSfxClip;
        [SerializeField, Range(0f, 1f)] private float shootSfxVolume = 0.85f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);

        private float _nextFireTime;
        private bool _canShoot = true;

        private static readonly int AttackHash = Animator.StringToHash("Attack");

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (aimCamera == null) aimCamera = Camera.main;
            if (shootAudioSource == null) shootAudioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (!_canShoot || Cursor.lockState != CursorLockMode.Locked) return;

            if (Input.GetMouseButton(0))
            {
                TryFireShot();
            }
        }

        /// <summary>
        /// Menembakkan 1 peluru dan memutar suara tembakan bila cooldown siap.
        /// </summary>
        public bool TryFireShot()
        {
            if (!_canShoot || Time.time < _nextFireTime) return false;
            _nextFireTime = Time.time + fireRate;
            FireWeapon();
            return true;
        }

        public void SetCombatEnabled(bool enabledState)
        {
            _canShoot = enabledState;
        }

        private void FireWeapon()
        {
            if (animator != null) animator.SetTrigger(AttackHash);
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
