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

        [Header("End Screens & Hit Vignette")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TextMeshProUGUI gameOverStatsText;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TextMeshProUGUI victoryStatsText;
        [SerializeField] private Image damageFlashOverlay;

        private Coroutine _bannerRoutine;
        private Coroutine _damageFlashRoutine;
        private int _lastKnownHp = -1;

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
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (damageFlashOverlay != null) damageFlashOverlay.color = new Color(0.937f, 0.267f, 0.267f, 0f);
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

            if (_lastKnownHp >= 0 && clampedCur < _lastKnownHp && damageFlashOverlay != null && gameObject.activeInHierarchy)
            {
                if (_damageFlashRoutine != null) StopCoroutine(_damageFlashRoutine);
                _damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
            }
            _lastKnownHp = clampedCur;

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

        /// <summary>
        /// Menampilkan layar Game Over (permadeath) saat HP Player habis.
        /// </summary>
        public void ShowGameOver(int finalScore, int waveReached)
        {
            if (crosshairRoot != null) crosshairRoot.gameObject.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (gameOverStatsText != null)
            {
                gameOverStatsText.text = $"BERTAHAN HINGGA WAVE {waveReached} / 10\nSCORE AKHIR: {finalScore:D4}";
            }
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        /// <summary>
        /// Menampilkan layar Victory / Tamat saat Wave 10 selesai.
        /// </summary>
        public void ShowVictory(int finalScore)
        {
            if (crosshairRoot != null) crosshairRoot.gameObject.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryStatsText != null)
            {
                victoryStatsText.text = $"WAVE 10 SELESAI! KEBUN SAWIT AMAN\nTOTAL SCORE: {finalScore:D4}";
            }
            if (victoryPanel != null) victoryPanel.SetActive(true);
        }

        private IEnumerator DamageFlashRoutine()
        {
            damageFlashOverlay.color = new Color(0.937f, 0.267f, 0.267f, 0.28f);
            float elapsed = 0f;
            const float duration = 0.28f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(0.28f, 0f, elapsed / duration);
                damageFlashOverlay.color = new Color(0.937f, 0.267f, 0.267f, a);
                yield return null;
            }
            damageFlashOverlay.color = new Color(0.937f, 0.267f, 0.267f, 0f);
            _damageFlashRoutine = null;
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
