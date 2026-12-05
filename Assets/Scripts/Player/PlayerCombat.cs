using System;
using UnityEngine;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Mengatur tembakan senjata api awal Player (tanpa reload/batas amunisi) dengan fire rate cooldown.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public event Action OnWeaponFired;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Animator animator;
        [SerializeField] private float fireRate = 0.22f;
        [SerializeField] private float maxAimDistance = 100f;

        private float _nextFireTime;
        private bool _canShoot = true;

        private static readonly int AttackHash = Animator.StringToHash("Attack");

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (aimCamera == null) aimCamera = Camera.main;
        }

        private void Update()
        {
            if (!_canShoot || Cursor.lockState != CursorLockMode.Locked) return;

            if (Input.GetMouseButton(0) && Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + fireRate;
                FireWeapon();
            }
        }

        public void SetCombatEnabled(bool enabledState)
        {
            _canShoot = enabledState;
        }

        private void FireWeapon()
        {
            if (animator != null) animator.SetTrigger(AttackHash);
            OnWeaponFired?.Invoke();
            if (bulletPrefab == null || muzzlePoint == null) return;

            Vector3 targetPoint = GetAimTargetPoint();
            Vector3 shootDir = (targetPoint - muzzlePoint.position).normalized;
            if (shootDir.sqrMagnitude < 0.001f) shootDir = transform.forward;

            Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(shootDir));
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
