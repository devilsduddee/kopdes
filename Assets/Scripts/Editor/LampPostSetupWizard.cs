using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membuat Prefab TiangLampu (Collider + Spot/Point Light lembut),
    /// menatanya di area Rumah Kopdes, Pos Ronda, dan jalur kebun sawit,
    /// serta menyeimbangkan pencahayaan senja agar realistis dan tidak silau.
    /// </summary>
    public static class LampPostSetupWizard
    {
        public const string FbxPath = "Assets/Art/Environment/Tiang_Lampu.fbx";
        private const string TestWorldScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string PrefabFolder = "Assets/Prefabs/Environment";
        private const string PrefabPath = PrefabFolder + "/TiangLampu.prefab";

        private const float TargetLampHeight = 4.6f;

        private struct LampPlacement
        {
            public string Name;
            public Vector3 Position;
            public float Yaw;

            public LampPlacement(string name, Vector3 pos, float yaw)
            {
                Name = name;
                Position = pos;
                Yaw = yaw;
            }
        }

        private static readonly LampPlacement[] Placements =
        {
            new LampPlacement("TiangLampu_01_HalamanKopdes", new Vector3(-2.5f, 0f, -1.5f), -135f),
            new LampPlacement("TiangLampu_02_PosRonda", new Vector3(11.8f, 0f, -6.5f), -45f),
            new LampPlacement("TiangLampu_03_JalurSelatan", new Vector3(-4.5f, 0f, -20f), 90f),
            new LampPlacement("TiangLampu_04_JalurUtara", new Vector3(4.5f, 0f, 22f), -90f),
            new LampPlacement("TiangLampu_05_JalurBarat", new Vector3(-24f, 0f, -6f), 0f),
            new LampPlacement("TiangLampu_06_JalurTimur", new Vector3(24f, 0f, 8f), 180f)
        };

        [MenuItem("+62 Apocalypse/World Sandbox/9. Buat Prefab TiangLampu (Collider + Cahaya)", false, 40)]
        public static void Step1_CreateLampPostPrefab()
        {
            EnsureCleanFbxImportSettings();
            if (!OpenTestWorldScene()) return;

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX Tiang Lampu tidak ditemukan: " + FbxPath);
                return;
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            GameObject root = new GameObject("TiangLampu");
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model_TiangLampu";
            model.transform.SetParent(root.transform, false);
            StripExtraCamerasAndLights(model);

            Bounds rawBounds = CalculateAccurateWorldBounds(model);
            float rawHeight = Mathf.Max(0.0001f, rawBounds.size.y);
            float scaleFactor = TargetLampHeight / rawHeight;
            model.transform.localScale = model.transform.localScale * scaleFactor;

            Bounds scaledBounds = CalculateAccurateWorldBounds(model);
            model.transform.localPosition += new Vector3(
                -scaledBounds.center.x,
                -scaledBounds.min.y,
                -scaledBounds.center.z);

            ApplyTagAndStaticRecursive(root.transform, "Environment", true);

            Bounds finalBounds = CalculateAccurateWorldBounds(root);
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, finalBounds.size.y * 0.5f, 0f);
            col.height = finalBounds.size.y;
            col.radius = 0.28f;

            AddRealisticLampLights(root.transform, finalBounds.size.y);

            Debug.Log($"[+62 Apocalypse] TiangLampu rawSize={rawBounds.size}, finalSize={finalBounds.size}, scale={scaleFactor:F2}x");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "TiangLampu_Layout");
            DestroyChildIfExists(envRoot.transform, "Preview_TiangLampu");

            GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            preview.name = "Preview_TiangLampu";
            preview.transform.position = new Vector3(0f, 0f, -6f);
            Selection.activeGameObject = preview;

            FocusSceneView(new Vector3(0f, finalBounds.size.y * 0.5f, -6f), Quaternion.Euler(18f, -35f, 0f), finalBounds.size.y * 1.4f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("+62 Apocalypse/World Sandbox/10. Sebar TiangLampu & Atur Pencahayaan Realistis", false, 41)]
        public static void Step2_PlaceLampsAndTuneLighting()
        {
            if (!OpenTestWorldScene()) return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Prefab TiangLampu belum ada, jalankan Langkah 9 dulu.");
                return;
            }

            ApplyBalancedTwilightAtmosphere();

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Preview_TiangLampu");
            DestroyChildIfExists(envRoot.transform, "TiangLampu_Layout");
            // Ganti lampu melayang sementara dengan lampu asli dari TiangLampu
            DestroyChildIfExists(envRoot.transform, "Rumah_PointLight");
            DestroyChildIfExists(envRoot.transform, "PosJaga_PointLight");

            GameObject lampRoot = new GameObject("TiangLampu_Layout");
            lampRoot.transform.SetParent(envRoot.transform, false);

            Transform treeRoot = envRoot.transform.Find("PohonSawit_Layout");

            foreach (LampPlacement p in Placements)
            {
                Vector3 safePos = AvoidPalmTreeOverlap(p.Position, treeRoot);
                GameObject lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, lampRoot.transform);
                lamp.name = p.Name;
                lamp.transform.position = safePos;
                lamp.transform.rotation = Quaternion.Euler(0f, p.Yaw, 0f);
            }

            Selection.activeGameObject = lampRoot;
            FocusSceneView(new Vector3(0f, 1f, 0f), Quaternion.Euler(40f, -20f, 0f), 46f);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(3f, 9.5f, -26f);
                mainCam.transform.LookAt(new Vector3(-1f, 1.8f, 2f));
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] 6 TiangLampu terpasang & pencahayaan senja realistis disesuaikan.");
        }

        private static void AddRealisticLampLights(Transform parent, float lampHeight)
        {
            // 1 Point Light lembut di kepala lampu: menerangi kepala tiang, tanah, & pohon terdekat secara natural
            GameObject lightGo = new GameObject("Lamp_PointLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = new Vector3(0f, lampHeight * 0.86f, 0f);

            Light lampLight = lightGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.color = ParseHex("#FFCC7A", Color.yellow);
            lampLight.range = 13.5f;
            lampLight.intensity = 1.55f;
            lampLight.shadows = LightShadows.None;
            lampLight.renderMode = LightRenderMode.ForcePixel;
        }

        private static void ApplyBalancedTwilightAtmosphere()
        {
            if (QualitySettings.pixelLightCount < 8) QualitySettings.pixelLightCount = 8;

            foreach (Light light in Object.FindObjectsOfType<Light>())
            {
                if (light.type == LightType.Directional)
                {
                    light.name = "Directional Light (Senja)";
                    light.transform.rotation = Quaternion.Euler(22f, -42f, 0f);
                    light.color = ParseHex("#D9A77A", Color.white);
                    light.intensity = 0.42f;
                    light.shadows = LightShadows.Soft;
                    RenderSettings.sun = light;
                }
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0125f;
            RenderSettings.fogColor = ParseHex("#1E2620", Color.black);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#222B27", Color.gray);
            RenderSettings.ambientEquatorColor = ParseHex("#161C18", Color.gray);
            RenderSettings.ambientGroundColor = ParseHex("#0D100E", Color.black);
        }

        private static Vector3 AvoidPalmTreeOverlap(Vector3 desired, Transform treeRoot)
        {
            if (treeRoot == null) return desired;

            Vector3 candidate = desired;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                bool tooClose = false;
                foreach (Transform tree in treeRoot)
                {
                    if (Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(tree.position.x, tree.position.z)) < 3.6f)
                    {
                        tooClose = true;
                        Vector2 push = new Vector2(candidate.x - tree.position.x, candidate.z - tree.position.z);
                        if (push.sqrMagnitude < 0.01f) push = Vector2.right;
                        push.Normalize();
                        candidate += new Vector3(push.x * 2.5f, 0f, push.y * 2.5f);
                        break;
                    }
                }
                if (!tooClose) break;
            }
            return candidate;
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

        private static Color ParseHex(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }
    }
}
