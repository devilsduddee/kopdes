using UnityEngine;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Proyektil peluru Player dengan deteksi tabrakan Continuous dan auto-destroy 3 detik.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class BulletProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 42f;
        [SerializeField] private int damage = 25;
        [SerializeField] private float lifeTime = 3f;

        private Rigidbody _rb;
        private bool _hasHit;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        private void Start()
        {
            _rb.velocity = transform.forward * speed;
            Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleHit(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleHit(collision.collider);
        }

        private void HandleHit(Collider other)
        {
            if (_hasHit || other == null) return;
            if (other.CompareTag("Player") || other.CompareTag("Bullet")) return;

            if (other.CompareTag("Zombie"))
            {
                _hasHit = true;
                other.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag("Environment"))
            {
                _hasHit = true;
                Destroy(gameObject);
            }
        }
    }
}
