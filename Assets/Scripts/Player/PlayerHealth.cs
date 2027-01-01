using System;
using System.Reflection;
using UnityEngine;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Mengelola HP Player, reset penuh tiap transisi wave, dan kondisi Game Over (permadeath).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHP = 100;
        [SerializeField] private int currentHP;
        [SerializeField] private MonoBehaviour waveManagerRef;
        [SerializeField] private MonoBehaviour hudControllerRef;

        [Header("Audio Hit & Mati")]
        [SerializeField] private AudioSource hitAudioSource;
        [SerializeField] private AudioClip hitSfxClip;
        [SerializeField, Range(0f, 1f)] private float hitSfxVolume = 0.90f;
        [SerializeField] private AudioClip deathSfxClip;
        [SerializeField, Range(0f, 1f)] private float deathSfxVolume = 1.0f;

        public event Action<int, int> OnHealthChanged;

        private PlayerMovementTPS _movement;
        private PlayerCombat _combat;
        private bool _isDead;

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovementTPS>();
            _combat = GetComponent<PlayerCombat>();
            currentHP = maxHP;
        }

        private void Start()
        {
            NotifyHud();
        }

        /// <summary>
        /// Mengurangi HP Player saat terkena serangan zombie atau ledakan Easter Egg.
        /// </summary>
        public void TakeDamage(int amount)
        {
            if (_isDead || amount <= 0) return;

            currentHP = Mathf.Max(0, currentHP - amount);
            NotifyHud();

            if (currentHP <= 0)
            {
                HandleDeath();
            }
            else if (hitAudioSource != null && hitSfxClip != null)
            {
                hitAudioSource.pitch = 1f;
                hitAudioSource.PlayOneShot(hitSfxClip, hitSfxVolume);
            }
        }

        /// <summary>
        /// Memulihkan HP Player ke 100% penuh saat transisi wave N -> N+1.
        /// </summary>
        public void ResetFullHP()
        {
            if (_isDead) return;
            currentHP = maxHP;
            NotifyHud();
        }

        private void HandleDeath()
        {
            _isDead = true;
            if (hitAudioSource != null)
            {
                AudioClip clip = deathSfxClip != null ? deathSfxClip : hitSfxClip;
                if (clip != null)
                {
                    hitAudioSource.pitch = 1f;
                    hitAudioSource.PlayOneShot(clip, deathSfxVolume);
                }
            }
            if (_movement != null) _movement.SetControlEnabled(false);
            if (_combat != null) _combat.SetCombatEnabled(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (waveManagerRef != null)
            {
                waveManagerRef.SendMessage("TriggerGameOver", SendMessageOptions.DontRequireReceiver);
            }
        }

        private void NotifyHud()
        {
            OnHealthChanged?.Invoke(currentHP, maxHP);
            if (hudControllerRef == null) return;

            MethodInfo updateMethod = hudControllerRef.GetType().GetMethod("UpdateHP");
            if (updateMethod != null)
            {
                updateMethod.Invoke(hudControllerRef, new object[] { currentHP, maxHP });
            }
        }
    }
}
