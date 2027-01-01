using System.Collections;
using Apocalypse62.Core;
using Apocalypse62.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse62.UI
{
    /// <summary>
    /// Mengendalikan seluruh tampilan HUD in-game: HP Bar, Wave aktif, Score,
    /// status Amunisi Unlimited, animasi pulse Crosshair, end screens, serta Pause Menu (Esc).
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

        [Header("Pause Menu (Esc)")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private TextMeshProUGUI pauseStatsText;
        [SerializeField] private GameObject pauseHintObject;
        [SerializeField] private SceneFlowManager sceneFlowManager;
        [SerializeField] private bool allowPauseInput = true;

        [Header("Audio UI & BGM")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioSource gameplayBgmSource;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip waveClearClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip pauseToggleClip;
        [SerializeField, Range(0f, 1f)] private float uiSfxVolume = 0.85f;

        private Coroutine _bannerRoutine;
        private Coroutine _damageFlashRoutine;
        private int _lastKnownHp = -1;
        private int _currentWave = 1;
        private int _maxWave = 10;
        private int _currentScore;
        private bool _isPaused;
        private bool _gameEnded;

        public bool IsPaused => _isPaused;

        private void Awake()
        {
            if (sceneFlowManager == null) sceneFlowManager = FindObjectOfType<SceneFlowManager>();
            EnsureUiAudioSource();
        }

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

        private void OnDestroy()
        {
            if (_isPaused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        private void Start()
        {
            _isPaused = false;
            _gameEnded = false;
            AudioListener.pause = false;
            if (waveBannerText != null) waveBannerText.gameObject.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (pauseHintObject != null) pauseHintObject.SetActive(true);
            if (damageFlashOverlay != null) damageFlashOverlay.color = new Color(0.937f, 0.267f, 0.267f, 0f);
            if (ammoText != null) ammoText.text = "AMMO: UNLIMITED";
            UpdateWave(1, 10);
            UpdateScore(0);
        }

        private void Update()
        {
            if (allowPauseInput && !_gameEnded && pausePanel != null && Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }

            if (_isPaused) return;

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
            _currentWave = wave;
            _maxWave = maxWave;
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
            _currentScore = score;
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
            PlayUiSfx(waveClearClip);
            if (waveBannerText == null) return;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(ShowBannerRoutine());
        }

        public void PlayUiClick()
        {
            PlayUiSfx(uiClickClip);
        }

        /// <summary>
        /// Mengubah status pause game via tombol Esc.
        /// </summary>
        public void TogglePause()
        {
            if (_gameEnded || pausePanel == null) return;
            SetPaused(!_isPaused);
        }

        /// <summary>
        /// Mengaktifkan atau menutup Pause Menu sambil menjaga Time.timeScale dan kursor.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (paused && _gameEnded) return;
            bool stateChanged = _isPaused != paused;
            _isPaused = paused;

            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            if (stateChanged) PlayUiSfx(pauseToggleClip);

            if (pausePanel != null)
            {
                if (paused && pauseStatsText != null)
                {
                    pauseStatsText.text = $"WAVE {_currentWave} / {_maxWave}   |   SCORE: {_currentScore:D4}";
                }
                pausePanel.SetActive(paused);
            }

            if (crosshairRoot != null) crosshairRoot.gameObject.SetActive(!paused && !_gameEnded);
            if (pauseHintObject != null) pauseHintObject.SetActive(!paused && !_gameEnded);

            if (paused)
            {
                SceneFlowManager.UnlockCursor();
            }
            else if (!_gameEnded)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void ResumeGame()
        {
            PlayUiClick();
            SetPaused(false);
        }

        public void RestartFromPause()
        {
            PlayUiClick();
            _isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (sceneFlowManager != null) sceneFlowManager.LoadGameScene();
        }

        public void ReturnToMainMenuFromPause()
        {
            PlayUiClick();
            _isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (sceneFlowManager != null) sceneFlowManager.LoadMainMenu();
            else SceneFlowManager.UnlockCursor();
        }

        /// <summary>
        /// Menampilkan layar Game Over (permadeath) saat HP Player habis.
        /// </summary>
        public void ShowGameOver(int finalScore, int waveReached)
        {
            PrepareForEndScreen();
            PlayUiSfx(gameOverClip);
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
            PrepareForEndScreen();
            PlayUiSfx(victoryClip);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryStatsText != null)
            {
                victoryStatsText.text = $"WAVE 10 SELESAI! KEBUN SAWIT AMAN\nTOTAL SCORE: {finalScore:D4}";
            }
            if (victoryPanel != null) victoryPanel.SetActive(true);
        }

        private void PrepareForEndScreen()
        {
            _gameEnded = true;
            _isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (gameplayBgmSource != null) gameplayBgmSource.Stop();
            if (pausePanel != null) pausePanel.SetActive(false);
            if (pauseHintObject != null) pauseHintObject.SetActive(false);
            if (crosshairRoot != null) crosshairRoot.gameObject.SetActive(false);
        }

        private void EnsureUiAudioSource()
        {
            if (uiAudioSource == null) uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null) uiAudioSource = gameObject.AddComponent<AudioSource>();
            uiAudioSource.playOnAwake = false;
            uiAudioSource.loop = false;
            uiAudioSource.spatialBlend = 0f;
            uiAudioSource.ignoreListenerPause = true;
        }

        private void PlayUiSfx(AudioClip clip)
        {
            if (clip == null) return;
            EnsureUiAudioSource();
            uiAudioSource.PlayOneShot(clip, uiSfxVolume);
        }

        private IEnumerator ShowBannerRoutine()
        {
            waveBannerText.text = "WAVE SELESAI! HP PULIH";
            waveBannerText.gameObject.SetActive(true);
            yield return new WaitForSeconds(bannerDuration);
            waveBannerText.gameObject.SetActive(false);
            _bannerRoutine = null;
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
