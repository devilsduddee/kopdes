using System.Collections;
using Apocalypse62.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse62.UI
{
    /// <summary>
    /// Mengendalikan seluruh tampilan HUD in-game: HP Bar, Wave aktif, Score,
    /// status Amunisi Unlimited (tanpa reload), dan animasi pulse Crosshair.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("HP UI")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private Image hpFillImage;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private Color fullHpColor = new Color(0.133f, 0.773f, 0.369f, 1f);
        [SerializeField] private Color lowHpColor = new Color(0.937f, 0.267f, 0.267f, 1f);

        [Header("Wave & Score UI")]
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI waveBannerText;
        [SerializeField] private float bannerDuration = 2.0f;

        [Header("Ammo & Crosshair")]
        [SerializeField] private TextMeshProUGUI ammoText;
        [SerializeField] private RectTransform crosshairRoot;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private float crosshairPulseScale = 1.35f;
        [SerializeField] private float crosshairReturnSpeed = 12f;

        private Coroutine _bannerRoutine;

        private void OnEnable()
        {
            if (playerCombat != null)
            {
                playerCombat.OnWeaponFired -= HandleWeaponFired;
                playerCombat.OnWeaponFired += HandleWeaponFired;
            }
        }

        private void OnDisable()
        {
            if (playerCombat != null) playerCombat.OnWeaponFired -= HandleWeaponFired;
        }

        private void Start()
        {
            if (waveBannerText != null) waveBannerText.gameObject.SetActive(false);
            if (ammoText != null) ammoText.text = "AMMO: UNLIMITED";
            UpdateWave(1, 10);
            UpdateScore(0);
        }

        private void Update()
        {
            if (crosshairRoot != null && crosshairRoot.localScale != Vector3.one)
            {
                crosshairRoot.localScale = Vector3.Lerp(crosshairRoot.localScale, Vector3.one, crosshairReturnSpeed * Time.deltaTime);
            }
        }

        /// <summary>
        /// Memperbarui tampilan HP Bar dan angka HP di HUD kiri atas.
        /// </summary>
        public void UpdateHP(int cur, int max)
        {
            int safeMax = Mathf.Max(1, max);
            int clampedCur = Mathf.Clamp(cur, 0, safeMax);
            float ratio = (float)clampedCur / safeMax;

            if (hpSlider != null)
            {
                hpSlider.maxValue = safeMax;
                hpSlider.value = clampedCur;
            }

            if (hpFillImage != null)
            {
                hpFillImage.color = ratio > 0.35f ? fullHpColor : lowHpColor;
            }

            if (hpText != null)
            {
                hpText.text = $"HP: {clampedCur} / {safeMax}";
            }
        }

        /// <summary>
        /// Memperbarui teks Wave aktif (misal WAVE 1 / 10).
        /// </summary>
        public void UpdateWave(int wave, int maxWave)
        {
            if (waveText != null)
            {
                waveText.text = $"WAVE {wave} / {maxWave}";
            }
        }

        /// <summary>
        /// Memperbarui angka Score pemain di HUD kanan atas.
        /// </summary>
        public void UpdateScore(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"SCORE: {score:D4}";
            }
        }

        /// <summary>
        /// Menampilkan notifikasi singkat saat naik wave dan HP pulih penuh.
        /// </summary>
        public void ShowWaveResetBanner()
        {
            if (waveBannerText == null) return;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(ShowBannerRoutine());
        }

        private IEnumerator ShowBannerRoutine()
        {
            waveBannerText.text = "WAVE SELESAI! HP PULIH";
            waveBannerText.gameObject.SetActive(true);
            yield return new WaitForSeconds(bannerDuration);
            waveBannerText.gameObject.SetActive(false);
            _bannerRoutine = null;
        }

        private void HandleWeaponFired()
        {
            if (crosshairRoot != null)
            {
                crosshairRoot.localScale = Vector3.one * crosshairPulseScale;
            }
        }
    }
}
