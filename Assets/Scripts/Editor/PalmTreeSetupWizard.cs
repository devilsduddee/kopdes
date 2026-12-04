using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membersihkan import FBX PohonSawit, membuat Prefab (Collider + Tag Environment),
    /// menyetel pencahayaan senja anti-silau, dan menyebar layout Kebun Sawit dengan area tengah
    /// khusus Rumah & Pos Ronda/Satpam di Sandbox/TestWorld.unity.
    /// </summary>
    public static class PalmTreeSetupWizard
    {
        public const string FbxPath = "Assets/Art/Environment/Pohon_Sawit_PostApoc.fbx";
        private const string TestWorldScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string PrefabFolder = "Assets/Prefabs/Environment";
        private const string PrefabPath = PrefabFolder + "/PohonSawit.prefab";
        private const string PadMatPath = "Assets/Art/Environment/Mat_ZonaCadangan.mat";

        private const float TargetTreeHeight = 7.5f;
        private const float ArenaHalfExtent = 44f;
        private const float CentralZoneHalfX = 16f;
        private const float CentralZoneHalfZ = 14f;
        private const float SpawnClearingRadius = 7.5f;

        private static readonly Vector3 RumahPos = new Vector3(-9f, 0f, 6f);
        private static readonly Vector3 PosRondaPos = new Vector3(8f, 0f, -4f);
        private static readonly Vector3 PlayerStartPos = new Vector3(0f, 0f, -8f);

        private static readonly Vector3[] SpawnPoints =
        {
            new Vector3(0f, 0f, 44f),
            new Vector3(0f, 0f, -44f),
            new Vector3(44f, 0f, 0f),
            new Vector3(-44f, 0f, 0f)
        };

        [MenuItem("+62 Apocalypse/World Sandbox/0. Hapus Semua Sawit di TestWorld", false, 19)]
        public static void ClearAllPalmTreesFromTestWorld()
        {
            if (!OpenTestWorldScene()) return;

            GameObject envRoot = GameObject.Find("World_Environment");
            if (envRoot != null)
            {
                DestroyChildIfExists(envRoot.transform, "Preview_PohonSawit");
                DestroyChildIfExists(envRoot.transform, "PohonSawit_Layout");
            }

            ApplyNonGlareDuskLighting();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] Semua objek PohonSawit di TestWorld dibersihkan.");
        }

        [MenuItem("+62 Apocalypse/World Sandbox/5. Buat Prefab PohonSawit (Collider + Tag)", false, 20)]
        public static void Step1_CreatePalmTreePrefab()
        {
            EnsureCleanFbxImportSettings();
            if (!OpenTestWorldScene()) return;

            ApplyNonGlareDuskLighting();

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX tidak ditemukan: " + FbxPath);
                return;
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            GameObject root = new GameObject("PohonSawit");
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model_PohonSawit";
            model.transform.SetParent(root.transform, false);
            StripExtraCamerasAndLights(model);

            Bounds rawBounds = CalculateAccurateWorldBounds(model);
            float rawHeight = Mathf.Max(0.0001f, rawBounds.size.y);
            float scaleFactor = TargetTreeHeight / rawHeight;
            model.transform.localScale = model.transform.localScale * scaleFactor;

            Bounds scaledBounds = CalculateAccurateWorldBounds(model);
            model.transform.localPosition += new Vector3(
                -scaledBounds.center.x,
                -scaledBounds.min.y,
                -scaledBounds.center.z);

            ApplyTagAndStaticRecursive(root.transform, "Environment", true);

            Bounds finalBounds = CalculateAccurateWorldBounds(root);
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, finalBounds.size.y * 0.45f, 0f);
            col.height = finalBounds.size.y * 0.9f;
            col.radius = Mathf.Clamp(Mathf.Min(finalBounds.size.x, finalBounds.size.z) * 0.11f, 0.45f, 0.75f);

            Debug.Log($"[+62 Apocalypse] PohonSawit rawHeight={rawHeight:F4}m -> scaledHeight={finalBounds.size.y:F2}m (factor={scaleFactor:F2}x)");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "PohonSawit_Layout");
            DestroyChildIfExists(envRoot.transform, "Preview_PohonSawit");

            GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            preview.name = "Preview_PohonSawit";
            preview.transform.position = Vector3.zero;
            Selection.activeGameObject = preview;

            FocusSceneView(new Vector3(0f, finalBounds.size.y * 0.45f, 0f), Quaternion.Euler(18f, -35f, 0f), finalBounds.size.y * 1.15f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] Prefab PohonSawit dibuat & preview dipasang di TestWorld.");
        }

        [MenuItem("+62 Apocalypse/World Sandbox/6. Sebar Sawit & Siapkan Zona Rumah + Pos Ronda", false, 21)]
        public static void Step2_ScatterPalmTreesWithBuildingZones()
        {
            if (!OpenTestWorldScene()) return;
            ApplyNonGlareDuskLighting();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Prefab PohonSawit belum ada, jalankan Langkah 5 dulu.");
                return;
            }

            SetupReservedBuildingMarkers();

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Preview_PohonSawit");
            DestroyChildIfExists(envRoot.transform, "PohonSawit_Layout");

            GameObject layoutRoot = new GameObject("PohonSawit_Layout");
            layoutRoot.transform.SetParent(envRoot.transform, false);

            System.Random rng = new System.Random(622026);
            int placed = 0;
            const float spacing = 13.5f;

            for (float z = -ArenaHalfExtent + 3f; z <= ArenaHalfExtent - 3f; z += spacing)
            {
                int rowIndex = Mathf.RoundToInt((z + ArenaHalfExtent) / spacing);
                float rowShift = (rowIndex % 2 == 1) ? spacing * 0.35f : 0f;

                for (float x = -ArenaHalfExtent + 3f; x <= ArenaHalfExtent - 3f; x += spacing)
                {
                    float px = x + rowShift + Range(rng, -2.2f, 2.2f);
                    float pz = z + Range(rng, -2.2f, 2.2f);
                    Vector3 pos = new Vector3(px, 0f, pz);

                    if (!IsValidTreePosition(pos)) continue;

                    GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, layoutRoot.transform);
                    tree.name = "PohonSawit_" + (++placed).ToString("D2");
                    tree.transform.position = pos;
                    tree.transform.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
                    float scaleVar = Range(rng, 0.88f, 1.18f);
                    tree.transform.localScale = Vector3.one * scaleVar;
                }
            }

            Selection.activeGameObject = GameObject.Find("World_Markers");
            FocusSceneView(new Vector3(0f, 0f, -2f), Quaternion.Euler(46f, 0f, 0f), 68f);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(0f, 13f, -30f);
                mainCam.transform.LookAt(new Vector3(0f, 1f, 3f));
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = RenderSettings.fogColor;
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] Layout Kebun Sawit (" + placed + " pohon) & zona cadangan Rumah + Pos Ronda siap.");
        }

        private static void SetupReservedBuildingMarkers()
        {
            GameObject markersRoot = GameObject.Find("World_Markers") ?? new GameObject("World_Markers");
            CreateOrMoveMarker(markersRoot.transform, "PosJaga_StartAnchor", PlayerStartPos);
            CreateOrMoveMarker(markersRoot.transform, "Zona_Rumah", RumahPos);
            CreateOrMoveMarker(markersRoot.transform, "Zona_PosRonda", PosRondaPos);

            Material padMat = GetOrCreatePadMaterial();
            CreateZonePad(markersRoot.transform.Find("Zona_Rumah"), "Pad_Rumah_12x12", new Vector3(12f, 0.04f, 12f), padMat);
            CreateZonePad(markersRoot.transform.Find("Zona_PosRonda"), "Pad_PosRonda_6x6", new Vector3(6f, 0.04f, 6f), padMat);
        }

        private static void CreateOrMoveMarker(Transform parent, string name, Vector3 pos)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            t.position = pos;
        }

        private static void CreateZonePad(Transform parent, string padName, Vector3 scale, Material mat)
        {
            if (parent == null) return;
            DestroyChildIfExists(parent, padName);

            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = padName;
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            pad.transform.localScale = scale;

            Collider col = pad.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer r = pad.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static Material GetOrCreatePadMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PadMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, PadMatPath);
            }
            mat.color = ParseHex("#856F3C", Color.yellow);
            mat.SetFloat("_Glossiness", 0.05f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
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

        private static void ApplyNonGlareDuskLighting()
        {
            foreach (Light light in Object.FindObjectsOfType<Light>())
            {
                if (light.type == LightType.Directional)
                {
                    light.name = "Directional Light (Senja)";
                    light.transform.rotation = Quaternion.Euler(26f, -40f, 0f);
                    light.color = ParseHex("#E8B88A", Color.white);
                    light.intensity = 0.65f;
                    light.shadows = LightShadows.Soft;
                    RenderSettings.sun = light;
                }
                else if (light.name == "PosJaga_PointLight")
                {
                    light.transform.position = PosRondaPos + new Vector3(0f, 4f, 0f);
                    light.color = ParseHex("#FDE68A", Color.yellow);
                    light.range = 18f;
                    light.intensity = 1.8f;
                }
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = ParseHex("#1E2620", Color.black);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#2E3833", Color.gray);
            RenderSettings.ambientEquatorColor = ParseHex("#1D241F", Color.gray);
            RenderSettings.ambientGroundColor = ParseHex("#111512", Color.black);
        }

        private static void StripExtraCamerasAndLights(GameObject root)
        {
            foreach (Camera c in root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (AudioListener a in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);
        }

        private static bool IsValidTreePosition(Vector3 pos)
        {
            if (Mathf.Abs(pos.x) > ArenaHalfExtent - 2f || Mathf.Abs(pos.z) > ArenaHalfExtent - 2f) return false;
            if (Mathf.Abs(pos.x) < CentralZoneHalfX && Mathf.Abs(pos.z) < CentralZoneHalfZ) return false;

            foreach (Vector3 sp in SpawnPoints)
            {
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(sp.x, sp.z)) < SpawnClearingRadius)
                    return false;
            }
            return true;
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

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }
    }
}
