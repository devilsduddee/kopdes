using System.IO;
using Apocalypse62.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk mengonfigurasi & menghubungkan audio Player_Hit.mp3, Player_Lompat.mp3 ke Player.prefab
    /// serta AnomaliPantjoro_Lari.mp3 (3D spatial looping) ke AnomaliPantjoro.prefab.
    /// </summary>
    public static class ExtraAudioWizard
    {
        public const string HitAudioPath = "Assets/Audio/Player/Player_Hit.mp3";
        public const string JumpAudioPath = "Assets/Audio/Player/Player_Lompat.mp3";
        public const string AnomaliRunAudioPath = "Assets/Audio/AnomaliPantjoro/AnomaliPantjoro_Lari.mp3";

        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string AnomaliPrefabPath = "Assets/Prefabs/Zombies/AnomaliPantjoro.prefab";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("+62 Apocalypse/Audio/4. Pasang Audio Player Hit & Lompat", false, 133)]
        public static void Step1_WirePlayerHitAndJumpAudio()
        {
            AudioClip hitClip = ConfigureImport(HitAudioPath, AudioClipLoadType.DecompressOnLoad, 0.85f);
            AudioClip jumpClip = ConfigureImport(JumpAudioPath, AudioClipLoadType.DecompressOnLoad, 0.85f);
            if (hitClip == null || jumpClip == null)
            {
                Debug.LogError($"[+62 Apocalypse] Gagal load audio player! hitClip={hitClip}, jumpClip={jumpClip}");
                return;
            }

            if (File.Exists(PlayerPrefabPath))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

                Transform bodySfxTf = root.transform.Find("Audio_BodySFX");
                GameObject bodySfxGo = bodySfxTf != null ? bodySfxTf.gameObject : new GameObject("Audio_BodySFX");
                if (bodySfxTf == null) bodySfxGo.transform.SetParent(root.transform, false);

                AudioSource bodySource = bodySfxGo.GetComponent<AudioSource>();
                if (bodySource == null) bodySource = bodySfxGo.AddComponent<AudioSource>();
                bodySource.playOnAwake = false;
                bodySource.loop = false;
                bodySource.spatialBlend = 0f;
                bodySource.volume = 0.9f;

                PlayerMovementTPS move = root.GetComponent<PlayerMovementTPS>();
                if (move != null)
                {
                    SerializedObject soMove = new SerializedObject(move);
                    soMove.FindProperty("jumpAudioSource").objectReferenceValue = bodySource;
                    soMove.FindProperty("jumpSfxClip").objectReferenceValue = jumpClip;
                    soMove.ApplyModifiedPropertiesWithoutUndo();
                }

                PlayerHealth health = root.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    SerializedObject soHealth = new SerializedObject(health);
                    soHealth.FindProperty("hitAudioSource").objectReferenceValue = bodySource;
                    soHealth.FindProperty("hitSfxClip").objectReferenceValue = hitClip;
                    soHealth.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                PrefabUtility.UnloadPrefabContents(root);
            }

            if (File.Exists(GameScenePath))
            {
                Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
                GameObject player = GameObject.Find("Player");
                if (player != null)
                {
                    RevertAudioOverrides(player.GetComponent<PlayerMovementTPS>(), "jumpAudioSource", "jumpSfxClip");
                    RevertAudioOverrides(player.GetComponent<PlayerHealth>(), "hitAudioSource", "hitSfxClip");
                    Selection.activeGameObject = player;
                }
                EditorSceneManager.SaveScene(scene, GameScenePath);
            }

            Debug.Log($"[+62 Apocalypse] Audio Player_Hit ({hitClip.length:F2}s) & Player_Lompat ({jumpClip.length:F2}s) terpasang di Player.prefab dan Game.unity.");
        }

        [MenuItem("+62 Apocalypse/Audio/5. Pasang Audio 3D Lari AnomaliPantjoro", false, 134)]
        public static void Step2_WireAnomaliRunAudio()
        {
            AudioClip runClip = ConfigureImport(AnomaliRunAudioPath, AudioClipLoadType.CompressedInMemory, 0.75f);
            if (runClip == null)
            {
                Debug.LogError($"[+62 Apocalypse] Gagal load audio AnomaliPantjoro_Lari di {AnomaliRunAudioPath}");
                return;
            }
            if (!File.Exists(AnomaliPrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(AnomaliPrefabPath);
            AudioSource src = root.GetComponent<AudioSource>();
            if (src == null) src = root.AddComponent<AudioSource>();

            src.clip = runClip;
            src.playOnAwake = true;
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 4f;
            src.maxDistance = 30f;
            src.volume = 0.9f;

            PrefabUtility.SaveAsPrefabAsset(root, AnomaliPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);

            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AnomaliPrefabPath);
            if (prefabAsset != null) Selection.activeObject = prefabAsset;
            Debug.Log($"[+62 Apocalypse] Audio 3D AnomaliPantjoro_Lari ({runClip.length:F2}s) terpasang di AnomaliPantjoro.prefab.");
        }

        private static void RevertAudioOverrides(Object target, params string[] propNames)
        {
            if (target == null || !PrefabUtility.IsPartOfPrefabInstance(target)) return;
            SerializedObject so = new SerializedObject(target);
            foreach (string propName in propNames)
            {
                SerializedProperty prop = so.FindProperty(propName);
                if (prop != null && prop.prefabOverride)
                    PrefabUtility.RevertPropertyOverride(prop, InteractionMode.AutomatedAction);
            }
        }

        private static AudioClip ConfigureImport(string path, AudioClipLoadType loadType, float quality)
        {
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = loadType;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = quality;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
