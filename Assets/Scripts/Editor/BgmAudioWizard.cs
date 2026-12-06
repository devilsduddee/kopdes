using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk mengonfigurasi BGM MP3 (MainMenu_Backsound & StoryIntro_Backsound)
    /// dan memasang AudioSource looping di scene MainMenu.unity & StoryIntro.unity.
    /// </summary>
    public static class BgmAudioWizard
    {
        public const string MainMenuAudioPath = "Assets/Audio/MainMenu_Backsound.mp3";
        public const string StoryIntroAudioPath = "Assets/Audio/StoryIntro_Backsound.mp3";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string StoryIntroScenePath = "Assets/Scenes/StoryIntro.unity";

        [MenuItem("+62 Apocalypse/Audio/2. Pasang Backsound MainMenu", false, 131)]
        public static void Step1_SetupMainMenuBgm()
        {
            AudioClip clip = ConfigureBgmImport(MainMenuAudioPath);
            if (clip == null) return;
            SetupSceneBgm(MainMenuScenePath, "_BGM_MainMenu", clip, 0.65f);
        }

        [MenuItem("+62 Apocalypse/Audio/3. Pasang Backsound StoryIntro", false, 132)]
        public static void Step2_SetupStoryIntroBgm()
        {
            AudioClip clip = ConfigureBgmImport(StoryIntroAudioPath);
            if (clip == null) return;
            SetupSceneBgm(StoryIntroScenePath, "_BGM_StoryIntro", clip, 0.65f);
        }

        private static AudioClip ConfigureBgmImport(string audioPath)
        {
            AudioImporter importer = AssetImporter.GetAtPath(audioPath) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.70f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
            if (clip != null)
            {
                Debug.Log($"[+62 Apocalypse] BGM siap: {Path.GetFileName(audioPath)} (length={clip.length:F1}s, CompressedInMemory)");
            }
            else
            {
                Debug.LogError("[+62 Apocalypse] BGM tidak ditemukan: " + audioPath);
            }
            return clip;
        }

        private static void SetupSceneBgm(string scenePath, string bgmObjectName, AudioClip clip, float volume)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogError("[+62 Apocalypse] Scene tidak ditemukan: " + scenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<AudioListener>() == null)
            {
                mainCam.gameObject.AddComponent<AudioListener>();
            }

            GameObject bgmGo = GameObject.Find(bgmObjectName);
            if (bgmGo == null) bgmGo = new GameObject(bgmObjectName);

            AudioSource src = bgmGo.GetComponent<AudioSource>();
            if (src == null) src = bgmGo.AddComponent<AudioSource>();

            src.clip = clip;
            src.playOnAwake = true;
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 0f;

            Selection.activeGameObject = bgmGo;
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[+62 Apocalypse] Backsound '{clip.name}' terpasang di {scenePath} ({bgmObjectName}).");
        }
    }
}
