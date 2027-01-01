using Apocalypse62.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse62.UI
{
    /// <summary>
    /// Mengatur interaksi tombol pada scene MainMenu dan memastikan kursor bebas.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private SceneFlowManager sceneFlowManager;
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private bool openStoryBeforeGame = true;

        [Header("Audio UI")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField, Range(0f, 1f)] private float uiSfxVolume = 0.85f;

        private void Awake()
        {
            Time.timeScale = 1f;
            SceneFlowManager.UnlockCursor();
        }

        private void OnEnable()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(HandleStartClicked);
                startButton.onClick.AddListener(HandleStartClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(HandleQuitClicked);
                quitButton.onClick.AddListener(HandleQuitClicked);
            }
        }

        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(HandleStartClicked);
            if (quitButton != null) quitButton.onClick.RemoveListener(HandleQuitClicked);
        }

        private void HandleStartClicked()
        {
            PlayClickSfx();
            if (sceneFlowManager == null) return;
            if (openStoryBeforeGame) sceneFlowManager.LoadStoryScene();
            else sceneFlowManager.LoadGameScene();
        }

        private void HandleQuitClicked()
        {
            PlayClickSfx();
            if (sceneFlowManager != null) sceneFlowManager.QuitGame();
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
    }
}
