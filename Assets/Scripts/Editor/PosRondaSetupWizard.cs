using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membersihkan import FBX gubuk.fbx, membuat Prefab PosRonda
    /// (BoxCollider + Tag Environment), dan memasangnya di Zona_PosRonda pada Sandbox/TestWorld.unity.
    /// </summary>
    public static class PosRondaSetupWizard
    {
        public const string FbxPath = "Assets/Art/Environment/gubuk.fbx";
        private const string TestWorldScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string PrefabFolder = "Assets/Prefabs/Environment";
        private const string PrefabPath = PrefabFolder + "/PosRonda.prefab";

        private const float TargetHeight = 3.25f;
        private const float MaxFootprint = 6.2f;
        private static readonly Vector3 PosRondaLocation = new Vector3(8f, 0f, -4f);

        [MenuItem("+62 Apocalypse/World Sandbox/11. Buat Prefab PosRonda (Collider + Tag)", false, 50)]
        public static void Step1_CreatePosRondaPrefab()
        {
            EnsureCleanFbxImportSettings();
            if (!OpenTestWorldScene()) return;

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX Gubuk Pos Ronda tidak ditemukan: " + FbxPath);
                return;
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            GameObject root = new GameObject("PosRonda");
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model_PosRonda";
            model.transform.SetParent(root.transform, false);
            StripExtraCamerasAndLights(model);

            Bounds rawBounds = CalculateAccurateWorldBounds(model);
            float rawHeight = Mathf.Max(0.0001f, rawBounds.size.y);
            float scaleFactor = TargetHeight / rawHeight;

            float maxRawHoriz = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
            if (maxRawHoriz * scaleFactor > MaxFootprint)
            {
                scaleFactor = MaxFootprint / Mathf.Max(0.0001f, maxRawHoriz);
            }

            model.transform.localScale = model.transform.localScale * scaleFactor;

            Bounds scaledBounds = CalculateAccurateWorldBounds(model);
            model.transform.localPosition += new Vector3(
                -scaledBounds.center.x,
                -scaledBounds.min.y,
                -scaledBounds.center.z);

            ApplyTagAndStaticRecursive(root.transform, "Environment", true);

            Bounds finalBounds = CalculateAccurateWorldBounds(root);
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, finalBounds.size.y * 0.5f, 0f);
            col.size = new Vector3(finalBounds.size.x * 0.90f, finalBounds.size.y, finalBounds.size.z * 0.90f);

            Debug.Log($"[+62 Apocalypse] PosRonda rawSize={rawBounds.size}, finalSize={finalBounds.size}, scale={scaleFactor:F2}x");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "PosRonda_Gubuk");
            DestroyChildIfExists(envRoot.transform, "Preview_PosRonda");

            GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            preview.name = "Preview_PosRonda";
            preview.transform.position = PosRondaLocation;
            Selection.activeGameObject = preview;

            FocusSceneView(PosRondaLocation + new Vector3(0f, finalBounds.size.y * 0.45f, 0f), Quaternion.Euler(20f, -45f, 0f), Mathf.Max(finalBounds.size.x, finalBounds.size.z) * 1.4f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("+62 Apocalypse/World Sandbox/12. Pasang PosRonda & Bersihkan Penanda Zona", false, 51)]
        public static void Step2_PlacePosRondaAndCleanPad()
        {
            if (!OpenTestWorldScene()) return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Prefab PosRonda belum ada, jalankan Langkah 11 dulu.");
                return;
            }

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Preview_PosRonda");
            DestroyChildIfExists(envRoot.transform, "PosRonda_Gubuk");

            GameObject posRonda = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            posRonda.name = "PosRonda_Gubuk";
            posRonda.transform.position = PosRondaLocation;
            posRonda.transform.rotation = Quaternion.Euler(0f, -135f, 0f);

            // Hapus alas penanda Zona_PosRonda karena gubuk asli sudah dipasang
            GameObject markersRoot = GameObject.Find("World_Markers");
            if (markersRoot != null)
            {
                Transform zonaPos = markersRoot.transform.Find("Zona_PosRonda");
                if (zonaPos != null)
                {
                    DestroyChildIfExists(zonaPos, "Pad_PosRonda_6x6");
                }
            }

            Selection.activeGameObject = posRonda;
            FocusSceneView(new Vector3(0f, 1f, 0f), Quaternion.Euler(34f, -24f, 0f), 32f);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(2.5f, 8.5f, -24f);
                mainCam.transform.LookAt(new Vector3(0.5f, 1.6f, 0.5f));
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] PosRonda_Gubuk terpasang rapi di Zona_PosRonda.");
        }

        private static void EnsureCleanFbxImportSettings()
        {
            ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null) return;

            bool changed = importer.importCameras || importer.importLights || importer.importAnimation;
            if (!changed) return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        private static void StripExtraCamerasAndLights(GameObject root)
        {
            foreach (Camera c in root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (AudioListener a in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);
        }

        private static Bounds CalculateAccurateWorldBounds(GameObject root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds total = default;

            foreach (MeshFilter mf in filters)
            {
                if (mf.sharedMesh == null) continue;
                Bounds lb = mf.sharedMesh.bounds;
                Vector3 min = lb.min;
                Vector3 max = lb.max;
                Matrix4x4 m = mf.transform.localToWorldMatrix;

                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    Vector3 corner = new Vector3(ix == 0 ? min.x : max.x, iy == 0 ? min.y : max.y, iz == 0 ? min.z : max.z);
                    Vector3 worldPt = m.MultiplyPoint3x4(corner);
                    if (!hasBounds)
                    {
                        total = new Bounds(worldPt, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        total.Encapsulate(worldPt);
                    }
                }
            }

            return hasBounds ? total : new Bounds(root.transform.position, Vector3.one);
        }

        private static void ApplyTagAndStaticRecursive(Transform root, string tag, bool isStatic)
        {
            root.gameObject.tag = tag;
            root.gameObject.isStatic = isStatic;
            foreach (Transform child in root) ApplyTagAndStaticRecursive(child, tag, isStatic);
        }

        private static void FocusSceneView(Vector3 pivot, Quaternion rot, float size)
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            sv.orthographic = false;
            sv.pivot = pivot;
            sv.rotation = rot;
            sv.size = size;
            sv.Repaint();
        }

        private static bool OpenTestWorldScene()
        {
            if (!File.Exists(TestWorldScenePath)) return false;
            if (SceneManager.GetActiveScene().path != TestWorldScenePath)
            {
                EditorSceneManager.OpenScene(TestWorldScenePath, OpenSceneMode.Single);
            }
            return true;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }
    }
}
