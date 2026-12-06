using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan pemasangan backsound MainMenu & StoryIntro serta menguji pemutarannya
    /// di Play Mode secara bertahap dengan capture screenshot ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class BgmAudioStepRunner
    {
        private const string MainMenuShotPath = "DevLog/88-bgm-step1-mainmenu.png";
        private const string StoryIntroShotPath = "DevLog/89-bgm-step2-storyintro.png";
        private const string PlaytestShotPath = "DevLog/90-bgm-step3-playtest-flow.png";

        private static int _stage;
        private static int _playStage;
        private static double _nextTime;
        private static bool _running;

        static BgmAudioStepRunner()
        {
            if (File.Exists(PlaytestShotPath)) return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
            {
                if (File.Exists(StoryIntroShotPath) && !File.Exists(PlaytestShotPath))
                {
                    _playStage = 0;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    _running = true;
                    EditorApplication.update += TickPlayMode;
                }
                return;
            }

            _stage = !File.Exists(MainMenuShotPath) ? 0 : (!File.Exists(StoryIntroShotPath) ? 2 : 4);
            _nextTime = EditorApplication.timeSinceStartup + 0.6;
            _running = true;
            EditorApplication.update += TickEditor;
        }

        private static void TickEditor()
        {
            if (!_running || Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.update -= TickEditor;
                return;
            }
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_stage)
            {
                case 0:
                    BgmAudioWizard.Step1_SetupMainMenuBgm();
                    RepaintAll(true);
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(MainMenuShotPath, true, false);
                    _stage = 2;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 2:
                    BgmAudioWizard.Step2_SetupStoryIntroBgm();
                    RepaintAll(true);
                    _stage = 3;
                    _nextTime = EditorApplication.timeSinceStartup + 0.7;
                    break;
                case 3:
                    DevLogCaptureHelper.CaptureStep(StoryIntroShotPath, true, false);
                    _stage = 4;
                    _nextTime = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case 4:
                    _running = false;
                    EditorApplication.update -= TickEditor;
                    EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    EditorApplication.isPlaying = true;
                    break;
            }
        }

        private static void TickPlayMode()
        {
            if (!_running)
            {
                EditorApplication.update -= TickPlayMode;
                return;
            }
            if (!Application.isPlaying) return;
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            if (_playStage == 0)
            {
                if (Time.timeSinceLevelLoad < 1.0f) return;
                AudioSource menuSrc = GameObject.Find("_BGM_MainMenu")?.GetComponent<AudioSource>();
                Debug.Log($"[+62 Apocalypse] Playtest MainMenu BGM -> playing={menuSrc != null && menuSrc.isPlaying}, clip={menuSrc?.clip?.name}");
                SceneManager.LoadScene("StoryIntro");
                _playStage = 1;
                _nextTime = EditorApplication.timeSinceStartup + 1.2;
                return;
            }

            if (_playStage == 1)
            {
                if (SceneManager.GetActiveScene().name != "StoryIntro" || Time.timeSinceLevelLoad < 0.8f) return;
                AudioSource storySrc = GameObject.Find("_BGM_StoryIntro")?.GetComponent<AudioSource>();
                Debug.Log($"[+62 Apocalypse] Playtest StoryIntro BGM -> playing={storySrc != null && storySrc.isPlaying}, clip={storySrc?.clip?.name}");

                DevLogCaptureHelper.CaptureStep(PlaytestShotPath, true, false);
                _running = false;
                EditorApplication.update -= TickPlayMode;
                EditorApplication.isPlaying = false;
            }
        }

        private static void RepaintAll(bool gameView)
        {
            EditorApplication.ExecuteMenuItem(gameView ? "Window/General/Game" : "Window/General/Scene");
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Repaint();
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
        }
    }
}
