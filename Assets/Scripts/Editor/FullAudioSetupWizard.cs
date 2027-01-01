using System.IO;
using Apocalypse62.Enemy;
using Apocalypse62.Player;
using Apocalypse62.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk mengonfigurasi dan menyambungkan seluruh 13 file audio baru:
    /// BGM Gameplay, Ledakan Anomali, SFX Zombie (Geram/Serang/Hit/Mati),
    /// SFX Player (Langkah/Mati), dan SFX UI (Click/WaveClear/Victory/GameOver/Pause).
    /// </summary>
    public static class FullAudioSetupWizard
    {
        public const string GameBgmPath = "Assets/Audio/Game_Backsound.mp3";
        public const string AnomaliExplodePath = "Assets/Audio/AnomaliPantjoro/AnomaliPantjoro_Meledak.mp3";
        public const string ZombieGrowlPath = "Assets/Audio/Zombie/Zombie_Geram.wav";
        public const string ZombieAttackPath = "Assets/Audio/Zombie/Zombie_Serang.wav";
        public const string ZombieHitPath = "Assets/Audio/Zombie/Zombie_Hit.mp3";
        public const string ZombieDeathPath = "Assets/Audio/Zombie/Zombie_Mati.mp3";
        public const string UiClickPath = "Assets/Audio/UI/UI_Click.mp3";
        public const string WaveClearPath = "Assets/Audio/UI/Wave_Clear.mp3";
        public const string VictoryPath = "Assets/Audio/UI/Victory.ogg";
        public const string GameOverPath = "Assets/Audio/UI/GameOver.ogg";
        public const string PauseTogglePath = "Assets/Audio/UI/Pause_Toggle.mp3";
        public const string PlayerStepPath = "Assets/Audio/Player/Player_Langkah.ogg";
        public const string PlayerDeathPath = "Assets/Audio/Player/Player_Mati.mp3";

        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string StoryIntroScenePath = "Assets/Scenes/StoryIntro.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private static readonly (string soPath, string prefabPath, float pitch)[] RegularZombies =
        {
            ("Assets/Data/Zombies/Zombie_Warga.asset", "Assets/Prefabs/Zombies/ZombieWarga.prefab", 1.12f),
            ("Assets/Data/Zombies/Zombie_Petani.asset", "Assets/Prefabs/Zombies/ZombiePetani.prefab", 1.00f),
            ("Assets/Data/Zombies/Zombie_Tentara.asset", "Assets/Prefabs/Zombies/ZombieTentara.prefab", 0.82f)
        };

        [MenuItem("+62 Apocalypse/Audio/6. Pasang Semua Audio Lengkap (BGM, Zombie, Anomali, UI)", false, 135)]
        public static void WireAllMissingAudio()
        {
            Step1_WireZombieAndAnomaliAudio();
            Step2_WirePlayerExtraAudio();
            Step3_WireBgmAndUiAudioInScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[+62 Apocalypse] Seluruh 13 audio baru berhasil dikonfigurasi & dihubungkan ke DataSO, Prefab, dan Scene.");
        }

        public static void Step1_WireZombieAndAnomaliAudio()
        {
            AudioClip growl = ConfigureImport(ZombieGrowlPath, AudioClipLoadType.DecompressOnLoad, 0.80f, true);
            AudioClip attack = ConfigureImport(ZombieAttackPath, AudioClipLoadType.DecompressOnLoad, 0.85f, true);
            AudioClip hit = ConfigureImport(ZombieHitPath, AudioClipLoadType.DecompressOnLoad, 0.85f, true);
            AudioClip death = ConfigureImport(ZombieDeathPath, AudioClipLoadType.DecompressOnLoad, 0.85f, true);
            AudioClip explode = ConfigureImport(AnomaliExplodePath, AudioClipLoadType.DecompressOnLoad, 0.90f, true);

            foreach (var entry in RegularZombies)
            {
                ZombieDataSO data = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(entry.soPath);
                if (data != null)
                {
                    data.ConfigureAudio(growl, attack, hit, death, null, entry.pitch);
                    EditorUtility.SetDirty(data);
                }

                if (File.Exists(entry.prefabPath))
                {
                    GameObject root = PrefabUtility.LoadPrefabContents(entry.prefabPath);
                    AudioSource src = root.GetComponent<AudioSource>();
                    if (src == null) src = root.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.loop = false;
                    src.spatialBlend = 1f;
                    src.rolloffMode = AudioRolloffMode.Linear;
                    src.minDistance = 4f;
                    src.maxDistance = 32f;
                    src.volume = 0.9f;

                    ZombieController zc = root.GetComponent<ZombieController>();
                    if (zc != null)
                    {
                        SerializedObject so = new SerializedObject(zc);
                        so.FindProperty("sfxAudioSource").objectReferenceValue = src;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, entry.prefabPath);
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            ZombieDataSO easterEgg = AssetDatabase.LoadAssetAtPath<ZombieDataSO>("Assets/Data/Zombies/Zombie_EasterEgg.asset");
            if (easterEgg != null)
            {
                easterEgg.ConfigureAudio(null, null, null, null, explode, 1f);
                EditorUtility.SetDirty(easterEgg);
                Selection.activeObject = easterEgg;
            }
        }

        public static void Step2_WirePlayerExtraAudio()
        {
            AudioClip stepClip = ConfigureImport(PlayerStepPath, AudioClipLoadType.DecompressOnLoad, 0.85f, false);
            AudioClip deathClip = ConfigureImport(PlayerDeathPath, AudioClipLoadType.DecompressOnLoad, 0.85f, false);
            if (!File.Exists(PlayerPrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

            PlayerMovementTPS move = root.GetComponent<PlayerMovementTPS>();
            if (move != null && stepClip != null)
            {
                SerializedObject soMove = new SerializedObject(move);
                soMove.FindProperty("footstepSfxClip").objectReferenceValue = stepClip;
                soMove.ApplyModifiedPropertiesWithoutUndo();
            }

            PlayerHealth health = root.GetComponent<PlayerHealth>();
            if (health != null && deathClip != null)
            {
                SerializedObject soHealth = new SerializedObject(health);
                soHealth.FindProperty("deathSfxClip").objectReferenceValue = deathClip;
                soHealth.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        public static void Step3_WireBgmAndUiAudioInScenes()
        {
            AudioClip gameBgm = ConfigureImport(GameBgmPath, AudioClipLoadType.CompressedInMemory, 0.70f, false);
            AudioClip uiClick = ConfigureImport(UiClickPath, AudioClipLoadType.DecompressOnLoad, 0.85f, false);
            AudioClip waveClear = ConfigureImport(WaveClearPath, AudioClipLoadType.DecompressOnLoad, 0.85f, false);
            AudioClip victory = ConfigureImport(VictoryPath, AudioClipLoadType.CompressedInMemory, 0.80f, false);
            AudioClip gameOver = ConfigureImport(GameOverPath, AudioClipLoadType.CompressedInMemory, 0.80f, false);
            AudioClip pauseToggle = ConfigureImport(PauseTogglePath, AudioClipLoadType.DecompressOnLoad, 0.85f, false);

            WireMenuClickInScene<MainMenuUI>(MainMenuScenePath, uiClick);
            WireMenuClickInScene<StoryIntroUI>(StoryIntroScenePath, uiClick);

            if (!File.Exists(GameScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            GameObject bgmGo = GameObject.Find("_BGM_Game");
            if (bgmGo == null) bgmGo = new GameObject("_BGM_Game");
            AudioSource bgmSrc = bgmGo.GetComponent<AudioSource>();
            if (bgmSrc == null) bgmSrc = bgmGo.AddComponent<AudioSource>();
            bgmSrc.clip = gameBgm;
            bgmSrc.playOnAwake = true;
            bgmSrc.loop = true;
            bgmSrc.volume = 0.34f;
            bgmSrc.spatialBlend = 0f;

            HUDController hud = Object.FindObjectOfType<HUDController>();
            if (hud != null)
            {
                AudioSource uiSrc = hud.GetComponent<AudioSource>();
                if (uiSrc == null) uiSrc = hud.gameObject.AddComponent<AudioSource>();
                uiSrc.playOnAwake = false;
                uiSrc.loop = false;
                uiSrc.spatialBlend = 0f;
                uiSrc.ignoreListenerPause = true;

                SerializedObject soHud = new SerializedObject(hud);
                soHud.FindProperty("uiAudioSource").objectReferenceValue = uiSrc;
                soHud.FindProperty("gameplayBgmSource").objectReferenceValue = bgmSrc;
                soHud.FindProperty("uiClickClip").objectReferenceValue = uiClick;
                soHud.FindProperty("waveClearClip").objectReferenceValue = waveClear;
                soHud.FindProperty("victoryClip").objectReferenceValue = victory;
                soHud.FindProperty("gameOverClip").objectReferenceValue = gameOver;
                soHud.FindProperty("pauseToggleClip").objectReferenceValue = pauseToggle;
                soHud.ApplyModifiedPropertiesWithoutUndo();

                WireEndScreenButtonClicks(hud);
                Selection.activeGameObject = hud.gameObject;
            }

            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                RevertOverride(player.GetComponent<PlayerMovementTPS>(), "footstepSfxClip");
                RevertOverride(player.GetComponent<PlayerHealth>(), "deathSfxClip");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        private static void WireMenuClickInScene<T>(string scenePath, AudioClip uiClick) where T : MonoBehaviour
        {
            if (!File.Exists(scenePath) || uiClick == null) return;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            T ui = Object.FindObjectOfType<T>();
            if (ui != null)
            {
                AudioSource src = ui.GetComponent<AudioSource>();
                if (src == null) src = ui.gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;

                SerializedObject so = new SerializedObject(ui);
                so.FindProperty("uiAudioSource").objectReferenceValue = src;
                so.FindProperty("uiClickClip").objectReferenceValue = uiClick;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
            }
        }

        private static void WireEndScreenButtonClicks(HUDController hud)
        {
            string[] panelNames = { "Panel_GameOver", "Panel_Victory" };
            foreach (string panelName in panelNames)
            {
                Transform panel = hud.transform.Find(panelName);
                if (panel == null) continue;
                foreach (Button btn in panel.GetComponentsInChildren<Button>(true))
                {
                    bool alreadyWired = false;
                    int count = btn.onClick.GetPersistentEventCount();
                    for (int i = 0; i < count; i++)
                    {
                        if (btn.onClick.GetPersistentTarget(i) == hud &&
                            btn.onClick.GetPersistentMethodName(i) == nameof(HUDController.PlayUiClick))
                        {
                            alreadyWired = true;
                            break;
                        }
                    }
                    if (!alreadyWired)
                    {
                        UnityEventTools.AddPersistentListener(btn.onClick, hud.PlayUiClick);
                    }
                }
            }
        }

        private static void RevertOverride(Object target, string propName)
        {
            if (target == null || !PrefabUtility.IsPartOfPrefabInstance(target)) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.prefabOverride)
            {
                PrefabUtility.RevertPropertyOverride(prop, InteractionMode.AutomatedAction);
            }
        }

        private static AudioClip ConfigureImport(string path, AudioClipLoadType loadType, float quality, bool forceMono)
        {
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                importer.forceToMono = forceMono;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = loadType;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = quality;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogError("[+62 Apocalypse] Audio gagal dimuat: " + path);
            return clip;
        }
    }
}
