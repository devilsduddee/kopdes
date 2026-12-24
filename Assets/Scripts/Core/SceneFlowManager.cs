using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.Core
{
    /// <summary>
    /// Mengelola perpindahan scene antara MainMenu dan Game serta keluar aplikasi.
    /// </summary>
    public class SceneFlowManager : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "Game";
        [SerializeField] private string storySceneName = "StoryIntro";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        /// <summary>
        /// Membuka kembali kursor dan memastikan tampil di menu atau layar akhir.
        /// </summary>
        public static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>
        /// Memuat scene narasi pengantar sebelum masuk ke arena Game.
        /// </summary>
        public void LoadStoryScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            UnlockCursor();
            SceneManager.LoadScene(storySceneName);
        }

        /// <summary>
        /// Memuat scene utama gameplay (Wave 1, Score 0, HP penuh).
        /// </summary>
        public void LoadGameScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(gameSceneName);
        }

        /// <summary>
        /// Kembali ke scene MainMenu dengan kursor terbuka.
        /// </summary>
        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            UnlockCursor();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        /// <summary>
        /// Menutup aplikasi (atau menghentikan Play Mode saat diuji di Editor).
        /// </summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
