using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membersihkan import FBX kopdes_zombie.fbx, membuat Prefab RumahKopdes
    /// (BoxCollider + Tag Environment), dan menatanya ke Zona_Rumah di Sandbox/TestWorld.unity.
    /// </summary>
    public static class HouseSetupWizard
    {
        public const string FbxPath = "Assets/Art/Environment/kopdes_zombie.fbx";
        private const string TestWorldScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string PrefabFolder = "Assets/Prefabs/Environment";
        private const string PrefabPath = PrefabFolder + "/RumahKopdes.prefab";

        private const float TargetHouseHeight = 4.6f;
        private const float MaxFootprint = 23.0f;
        private static readonly Vector3 RumahPosition = new Vector3(-10f, 0f, 7.5f);

        [MenuItem("+62 Apocalypse/World Sandbox/7. Buat Prefab RumahKopdes (Collider + Tag)", false, 30)]
        public static void Step1_CreateHousePrefab()
        {
            EnsureCleanFbxImportSettings();
            if (!OpenTestWorldScene()) return;

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX Rumah tidak ditemukan: " + FbxPath);
                return;
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            GameObject root = new GameObject("RumahKopdes");
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model_RumahKopdes";
            model.transform.SetParent(root.transform, false);
            StripExtraCamerasAndLights(model);

            Bounds rawBounds = CalculateAccurateWorldBounds(model);
            float rawHeight = Mathf.Max(0.0001f, rawBounds.size.y);
            float scaleFactor = TargetHouseHeight / rawHeight;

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
            col.size = new Vector3(finalBounds.size.x * 0.94f, finalBounds.size.y, finalBounds.size.z * 0.94f);

            Debug.Log($"[+62 Apocalypse] RumahKopdes rawSize={rawBounds.size}, finalSize={finalBounds.size}, scale={scaleFactor:F2}x");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Rumah_Kopdes");
            DestroyChildIfExists(envRoot.transform, "Preview_RumahKopdes");

            GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            preview.name = "Preview_RumahKopdes";
            preview.transform.position = RumahPosition;
            Selection.activeGameObject = preview;

            FocusSceneView(RumahPosition + new Vector3(0f, finalBounds.size.y * 0.45f, 0f), Quaternion.Euler(20f, -145f, 0f), Mathf.Max(finalBounds.size.x, finalBounds.size.z) * 1.15f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("+62 Apocalypse/World Sandbox/8. Pasang RumahKopdes & Tata Layout Arena", false, 31)]
        public static void Step2_PlaceHouseAndPolishLayout()
        {
            if (!OpenTestWorldScene()) return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Prefab RumahKopdes belum ada, jalankan Langkah 7 dulu.");
                return;
            }

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Preview_RumahKopdes");
            DestroyChildIfExists(envRoot.transform, "Rumah_Kopdes");
            DestroyChildIfExists(envRoot.transform, "Rumah_PointLight");

            GameObject house = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            house.name = "Rumah_Kopdes";
            house.transform.position = RumahPosition;
            house.transform.rotation = Quaternion.Euler(0f, 155f, 0f);

            // Pastikan tidak ada pohon sawit yang bersinggungan dengan Rumah_Kopdes berukuran realistis
            Transform treeLayout = envRoot.transform.Find("PohonSawit_Layout");
            if (treeLayout != null)
            {
                foreach (Transform tree in treeLayout)
                {
                    Vector2 delta = new Vector2(tree.position.x - RumahPosition.x, tree.position.z - RumahPosition.z);
                    if (delta.magnitude < 13.5f)
                    {
                        Vector2 dir = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.left;
                        Vector2 pushed = new Vector2(RumahPosition.x, RumahPosition.z) + dir * 14.5f;
                        tree.position = new Vector3(
                            Mathf.Clamp(pushed.x, -44f, 44f),
                            0f,
                            Mathf.Clamp(pushed.y, -44f, 44f));
                    }
                }
            }

            // Hapus alas penanda Zona_Rumah karena rumah asli sudah dipasang
            GameObject markersRoot = GameObject.Find("World_Markers");
            if (markersRoot != null)
            {
                Transform zonaRumah = markersRoot.transform.Find("Zona_Rumah");
                if (zonaRumah != null)
                {
                    DestroyChildIfExists(zonaRumah, "Pad_Rumah_12x12");
                }
            }

            // Tambahkan cahaya teras hangat lembut di depan Rumah Kopdes
            GameObject houseLightGo = new GameObject("Rumah_PointLight");
            houseLightGo.transform.SetParent(envRoot.transform, false);
            houseLightGo.transform.position = RumahPosition + new Vector3(2.8f, 3.6f, -5.5f);
            Light houseLight = houseLightGo.AddComponent<Light>();
            houseLight.type = LightType.Point;
            houseLight.color = ColorUtility.TryParseHtmlString("#FCD34D", out Color warm) ? warm : Color.yellow;
            houseLight.range = 14f;
            houseLight.intensity = 1.4f;

            Selection.activeGameObject = house;
            FocusSceneView(new Vector3(-1f, 1f, 0f), Quaternion.Euler(34f, -28f, 0f), 34f);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(2f, 10.5f, -27f);
                mainCam.transform.LookAt(new Vector3(-1.5f, 1.8f, 2f));
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] Rumah_Kopdes dipasang rapi di Zona_Rumah beserta cahaya teras.");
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
