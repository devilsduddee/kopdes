using System;
using System.Collections;
using Apocalypse62.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse62.UI
{
    /// <summary>
    /// Mengendalikan tampilan 3 slide cerita singkat Zat Zombix (dengan efek ketik & tombol Skip)
    /// sebelum memuat scene Game.
    /// </summary>
    public class StoryIntroUI : MonoBehaviour
    {
        [Serializable]
        private struct StorySlide
        {
            public string Heading;
            [TextArea(2, 4)] public string Body;

            public StorySlide(string heading, string body)
            {
                Heading = heading;
                Body = body;
            }
        }

        [Header("References")]
        [SerializeField] private SceneFlowManager sceneFlowManager;
        [SerializeField] private TextMeshProUGUI stepLabelText;
        [SerializeField] private TextMeshProUGUI headingText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI nextButtonLabel;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button skipButton;

        [Header("Audio UI")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField, Range(0f, 1f)] private float uiSfxVolume = 0.85f;

        [Header("Slides & Pacing")]
        [SerializeField] private float charsPerSecond = 55f;
        [SerializeField] private StorySlide[] slides =
        {
            new StorySlide(
                "PUPUK SUBSIDI BERMASALAH",
                "Demi menekan biaya produksi, pasokan pupuk subsidi dikirim ke kebun sawit perbatasan — tanpa disadari telah terkontaminasi Zat Zombix."
            ),
            new StorySlide(
                "MUTASI & WABAH +62",
                "Pohon sawit bermutasi, melukai para petani, dan mengubah warga serta pasukan penjaga menjadi zombie yang mengepung area Koperasi Desa."
            ),
            new StorySlide(
                "BERTAHAN HINGGA WAVE 10",
                "Sebagai tentara penjaga terakhir di Pos Perbatasan, amankan area Kopdes dan bertahan hidup dari Wave 1 hingga Wave 10!"
            )
        };

        private int _currentIndex;
        private bool _isTyping;
        private Coroutine _typingRoutine;

        private void Awake()
        {
            Time.timeScale = 1f;
            SceneFlowManager.UnlockCursor();
        }

        private void OnEnable()
        {
            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(HandleNextClicked);
                nextButton.onClick.AddListener(HandleNextClicked);
            }
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(HandleSkipClicked);
                skipButton.onClick.AddListener(HandleSkipClicked);
            }
        }

        private void OnDisable()
        {
            if (nextButton != null) nextButton.onClick.RemoveListener(HandleNextClicked);
            if (skipButton != null) skipButton.onClick.RemoveListener(HandleSkipClicked);
        }

        private void Start()
        {
            ShowSlide(0);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                HandleNextClicked();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleSkipClicked();
            }
        }

        private void HandleNextClicked()
        {
            PlayClickSfx();
            if (_isTyping)
            {
                FinishTypingImmediately();
                return;
            }

            if (_currentIndex + 1 < slides.Length)
            {
                ShowSlide(_currentIndex + 1);
            }
            else
            {
                EnterGame();
            }
        }

        private void PlayClickSfx()
        {
            if (uiClickClip == null) return;
            if (uiAudioSource == null) uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null) uiAudioSource = gameObject.AddComponent<AudioSource>();
            uiAudioSource.playOnAwake = false;
            uiAudioSource.spatialBlend = 0f;
            uiAudioSource.PlayOneShot(uiClickClip, uiSfxVolume);
        }

        private void HandleSkipClicked()
        {
            PlayClickSfx();
            EnterGame();
        }

        private void ShowSlide(int index)
        {
            if (slides == null || slides.Length == 0)
            {
                EnterGame();
                return;
            }

            _currentIndex = Mathf.Clamp(index, 0, slides.Length - 1);
            StorySlide slide = slides[_currentIndex];

            if (stepLabelText != null)
            {
                stepLabelText.text = $"ARSIP INTEL PERBATASAN  //  0{_currentIndex + 1} / 0{slides.Length}";
            }
            if (headingText != null) headingText.text = slide.Heading;
            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = _currentIndex == slides.Length - 1 ? "TERJUN KE ARENA" : "LANJUT";
            }

            if (_typingRoutine != null) StopCoroutine(_typingRoutine);
            _typingRoutine = StartCoroutine(TypeTextRoutine(slide.Body));
        }

        private IEnumerator TypeTextRoutine(string fullText)
        {
            _isTyping = true;
            if (bodyText != null) bodyText.text = string.Empty;

            float delay = 1f / Mathf.Max(10f, charsPerSecond);
            for (int i = 1; i <= fullText.Length; i++)
            {
                if (bodyText != null) bodyText.text = fullText.Substring(0, i);
                yield return new WaitForSeconds(delay);
            }

            _isTyping = false;
            _typingRoutine = null;
        }

        private void FinishTypingImmediately()
        {
            if (_typingRoutine != null)
            {
                StopCoroutine(_typingRoutine);
                _typingRoutine = null;
            }
            _isTyping = false;
            if (bodyText != null && slides != null && _currentIndex < slides.Length)
            {
                bodyText.text = slides[_currentIndex].Body;
            }
        }

        private void EnterGame()
        {
            if (sceneFlowManager != null) sceneFlowManager.LoadGameScene();
        }
    }
}
