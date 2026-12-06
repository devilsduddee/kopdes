using System.IO;
using Apocalypse62.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk mengonfigurasi import MP3 Suara_Tembakan (DecompressOnLoad agar zero-delay),
    /// memasang AudioSource pada Player.prefab, dan menghubungkan clip ke PlayerCombat.
    /// </summary>
    public static class PlayerAudioWizard
    {
        public const string ShootAudioPath = "Assets/Audio/Suara_Tembakan.mp3";
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("+62 Apocalypse/Audio/1. Konfigurasi & Pasang Suara Tembakan ke Player", false, 130)]
        public static void Step1_ConfigureAndWireShootAudio()
        {
            AudioClip clip = ConfigureShootAudioImport();
            if (clip == null) return;

            WirePlayerPrefabAudio(clip);
            VerifyGameSceneAudioSetup();
        }

        private static AudioClip ConfigureShootAudioImport()
        {
            AudioImporter importer = AssetImporter.GetAtPath(ShootAudioPath) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.85f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ShootAudioPath);
            if (clip != null)
            {
                Debug.Log($"[+62 Apocalypse] Suara_Tembakan.mp3 siap (length={clip.length:F2}s, freq={clip.frequency}Hz, loadType=DecompressOnLoad).");
            }
            else
            {
                Debug.LogError("[+62 Apocalypse] AudioClip tidak ditemukan di: " + ShootAudioPath);
            }
            return clip;
        }

        private static void WirePlayerPrefabAudio(AudioClip clip)
        {
            if (!File.Exists(PlayerPrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            AudioSource source = root.GetComponent<AudioSource>();
            if (source == null) source = root.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 0.9f;

            PlayerCombat combat = root.GetComponent<PlayerCombat>();
            if (combat != null)
            {
                SerializedObject so = new SerializedObject(combat);
                so.FindProperty("shootAudioSource").objectReferenceValue = source;
                so.FindProperty("shootSfxClip").objectReferenceValue = clip;
                so.FindProperty("shootSfxVolume").floatValue = 0.85f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void VerifyGameSceneAudioSetup()
        {
            if (!File.Exists(GameScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<AudioListener>() == null)
            {
                mainCam.gameObject.AddComponent<AudioListener>();
            }

            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                Selection.activeGameObject = player;
                SceneView sv = SceneView.lastActiveSceneView;
                if (sv != null)
                {
                    sv.orthographic = false;
                    sv.pivot = player.transform.position + Vector3.up * 1.1f;
                    sv.rotation = Quaternion.Euler(16f, -35f, 0f);
                    sv.size = 4.2f;
                    sv.Repaint();
                }
            }

            EditorSceneManager.SaveScene(scene, GameScenePath);
            Debug.Log("[+62 Apocalypse] AudioSource & Suara_Tembakan terpasang di Player.prefab dan Game.unity.");
        }
    }
}
