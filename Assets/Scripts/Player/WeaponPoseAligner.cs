using UnityEngine;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Menyelaraskan arah senjata di tangan kanan Player di setiap animasi (Idle, RunAim, IdleFiring, RunNoAim)
    /// sehingga laras senjata selalu mengikuti pegangan dua tangan atau arah bawa alami saat lari.
    /// </summary>
    public class WeaponPoseAligner : MonoBehaviour
    {
        [SerializeField] private Transform weaponTransform;
        [SerializeField] private Transform rightHand;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Animator animator;

        [Header("Alignment Tuning")]
        [SerializeField] private float twoHandMaxDistance = 0.62f;
        [SerializeField] private float twoHandMinDistance = 0.14f;
        [SerializeField] private Vector3 modelOffsetEuler = Vector3.zero;
        [SerializeField] private Vector3 twoHandLocalOffset = new Vector3(0f, 0.02f, 0.14f);
        [SerializeField] private Vector3 oneHandLocalPosition = new Vector3(0.02f, 0.08f, 0.04f);
        [SerializeField] private Vector3 oneHandCarryEuler = new Vector3(68f, 0f, -90f);

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void LateUpdate()
        {
            AlignNow();
        }

        /// <summary>
        /// Menyesuaikan rotasi & posisi senjata berdasarkan pose tulang tangan saat ini.
        /// </summary>
        public void AlignNow()
        {
            if (weaponTransform == null || rightHand == null) return;

            if (leftHand != null)
            {
                Vector3 handDelta = leftHand.position - rightHand.position;
                float dist = handDelta.magnitude;

                if (dist >= twoHandMinDistance && dist <= twoHandMaxDistance)
                {
                    Vector3 aimDir = handDelta / dist;
                    Vector3 upHint = transform.up;
                    if (Mathf.Abs(Vector3.Dot(aimDir, upHint)) > 0.95f) upHint = transform.forward;

                    Quaternion baseWorldRot = Quaternion.LookRotation(aimDir, upHint);
                    weaponTransform.rotation = baseWorldRot * Quaternion.Euler(modelOffsetEuler);
                    weaponTransform.position = rightHand.position + weaponTransform.TransformVector(twoHandLocalOffset);
                    return;
                }
            }

            // Fallback mode 1 tangan (misal RunNoAim / RunBasic saat tangan kiri mengayun)
            weaponTransform.localPosition = oneHandLocalPosition;
            weaponTransform.localRotation = Quaternion.Euler(oneHandCarryEuler);
        }
    }
}
