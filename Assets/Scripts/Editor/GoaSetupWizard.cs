using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membuat Prefab GoaSpawn (Collider pilar kiri-kanan + atas agar lubang gua terbuka)
    /// dan menempatkan 4 pintu gua spawn di tembok pembatas Utara, Selatan, Timur, Barat pada TestWorld.unity.
    /// </summary>
    public static class GoaSetupWizard
    {
        public const string FbxPath = "Assets/Art/Environment/goa_zombie.fbx";
        private const string TestWorldPath = "Assets/Scenes/Game.unity";
        private const string PrefabFolder = "Assets/Prefabs/Environment";
        private const string PrefabPath = PrefabFolder + "/GoaSpawn.prefab";

        private const float TargetHeight = 4.6f;
        private const float MaxFootprint = 7.6f;
        private const float WallEdgeOffset = 48.2f;
        private const float SpawnFrontOffset = 44.0f;

        private struct GatePlacement
        {
            public string Name;
            public string MarkerName;
            public Vector3 GatePos;
            public Vector3 SpawnPos;
            public float Yaw;

            public GatePlacement(string name, string markerName, Vector3 gatePos, Vector3 spawnPos, float yaw)
            {
                Name = name;
                MarkerName = markerName;
                GatePos = gatePos;
                SpawnPos = spawnPos;
                Yaw = yaw;
            }
        }

        private static readonly GatePlacement[] Gates =
        {
            new GatePlacement("Goa_North", "Spawn_North", new Vector3(0f, 0f, WallEdgeOffset), new Vector3(0f, 0f, SpawnFrontOffset), 180f),
            new GatePlacement("Goa_South", "Spawn_South", new Vector3(0f, 0f, -WallEdgeOffset), new Vector3(0f, 0f, -SpawnFrontOffset), 0f),
            new GatePlacement("Goa_East", "Spawn_East", new Vector3(WallEdgeOffset, 0f, 0f), new Vector3(SpawnFrontOffset, 0f, 0f), -90f),
            new GatePlacement("Goa_West", "Spawn_West", new Vector3(-WallEdgeOffset, 0f, 0f), new Vector3(-SpawnFrontOffset, 0f, 0f), 90f)
        };

        [MenuItem("+62 Apocalypse/World Sandbox/13. Buat Prefab GoaSpawn (Collider Terbuka)", false, 55)]
        public static void Step1_CreateGoaPrefab()
        {
            EnsureCleanFbxImportSettings();
            if (!OpenTestWorldScene()) return;

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX Goa tidak ditemukan: " + FbxPath);
                return;
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            GameObject root = new GameObject("GoaSpawn");
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model_GoaSpawn";
            model.transform.SetParent(root.transform, false);
            StripExtraCamerasAndLights(model);

            Bounds rawBounds = CalculateAccurateWorldBounds(model);
            float rawHeight = Mathf.Max(0.0001f, rawBounds.size.y);
            float scaleFactor = TargetHeight / rawHeight;
            float maxHoriz = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
            if (maxHoriz * scaleFactor > MaxFootprint)
            {
                scaleFactor = MaxFootprint / Mathf.Max(0.0001f, maxHoriz);
            }

            model.transform.localScale = model.transform.localScale * scaleFactor;

            Bounds scaledBounds = CalculateAccurateWorldBounds(model);
            model.transform.localPosition += new Vector3(
                -scaledBounds.center.x,
                -scaledBounds.min.y,
                -scaledBounds.center.z);

            ApplyTagAndStaticRecursive(root.transform, "Environment", true);

            Bounds finalBounds = CalculateAccurateWorldBounds(root);
            AddNonBlockingArchColliders(root.transform, finalBounds.size);
            AddMouthGlowLight(root.transform, finalBounds.size.y);

            Debug.Log($"[+62 Apocalypse] GoaSpawn rawSize={rawBounds.size}, finalSize={finalBounds.size}, scale={scaleFactor:F2}x");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "GoaSpawn_Layout");
            DestroyChildIfExists(envRoot.transform, "Preview_GoaSpawn");

            GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, envRoot.transform);
            preview.name = "Preview_GoaSpawn";
            preview.transform.position = Gates[0].GatePos;
            preview.transform.rotation = Quaternion.Euler(0f, Gates[0].Yaw, 0f);
            Selection.activeGameObject = preview;

            FocusSceneView(Gates[0].GatePos + new Vector3(0f, finalBounds.size.y * 0.45f, -3.5f), Quaternion.Euler(14f, 22f, 0f), finalBounds.size.x * 1.4f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("+62 Apocalypse/World Sandbox/14. Pasang 4 Goa Spawn di Tembok Pembatas", false, 56)]
        public static void Step2_PlaceFourGoaGates()
        {
            if (!OpenTestWorldScene()) return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Prefab GoaSpawn belum ada, jalankan Langkah 13 dulu.");
                return;
            }

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Preview_GoaSpawn");
            DestroyChildIfExists(envRoot.transform, "GoaSpawn_Layout");

            GameObject goaRoot = new GameObject("GoaSpawn_Layout");
            goaRoot.transform.SetParent(envRoot.transform, false);

            GameObject markersRoot = GameObject.Find("World_Markers");
            Transform treeLayout = envRoot.transform.Find("PohonSawit_Layout");

            foreach (GatePlacement g in Gates)
            {
                GameObject gate = (GameObject)PrefabUtility.InstantiatePrefab(prefab, goaRoot.transform);
                gate.name = g.Name;
                gate.transform.position = g.GatePos;
                gate.transform.rotation = Quaternion.Euler(0f, g.Yaw, 0f);

                if (markersRoot != null)
                {
                    Transform sp = markersRoot.transform.Find(g.MarkerName);
                    if (sp != null) sp.position = g.SpawnPos;
                }

                ClearNearbyTrees(treeLayout, g.SpawnPos, 5.5f);
            }

            Selection.activeGameObject = goaRoot;
            FocusSceneView(new Vector3(0f, 0f, 0f), Quaternion.Euler(46f, 0f, 0f), 74f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] 4 Pintu Goa Spawn terpasang di tembok Utara/Selatan/Timur/Barat.");
        }

        public static void FocusNorthGateCloseup()
        {
            GameObject north = GameObject.Find("Goa_North");
            if (north != null) Selection.activeGameObject = north;
            FocusSceneView(new Vector3(0f, 2.2f, 44.5f), Quaternion.Euler(10f, 12f, 0f), 8.5f);
        }

        private static void AddNonBlockingArchColliders(Transform parent, Vector3 size)
        {
            CreateChildCollider(parent, "Collider_LeftPillar",
                new Vector3(-size.x * 0.36f, size.y * 0.45f, 0f),
                new Vector3(size.x * 0.24f, size.y * 0.90f, size.z * 0.85f));

            CreateChildCollider(parent, "Collider_RightPillar",
                new Vector3(size.x * 0.36f, size.y * 0.45f, 0f),
                new Vector3(size.x * 0.24f, size.y * 0.90f, size.z * 0.85f));

            CreateChildCollider(parent, "Collider_TopArch",
                new Vector3(0f, size.y * 0.84f, 0f),
                new Vector3(size.x * 0.90f, size.y * 0.28f, size.z * 0.85f));
        }

        private static void CreateChildCollider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.tag = "Environment";
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
        }

        private static void AddMouthGlowLight(Transform parent, float height)
        {
            GameObject lightGo = new GameObject("Goa_GlowLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = new Vector3(0f, height * 0.45f, 0f);

            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = ColorUtility.TryParseHtmlString("#4ADE80", out Color c) ? c : Color.green;
            l.range = 9.5f;
            l.intensity = 1.15f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
        }

        private static void ClearNearbyTrees(Transform treeLayout, Vector3 point, float minDist)
        {
            if (treeLayout == null) return;
            foreach (Transform tree in treeLayout)
            {
                Vector2 delta = new Vector2(tree.position.x - point.x, tree.position.z - point.z);
                if (delta.magnitude < minDist)
                {
                    Vector2 push = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.right;
                    Vector2 moved = new Vector2(point.x, point.z) + push * (minDist + 1f);
                    tree.position = new Vector3(Mathf.Clamp(moved.x, -45f, 45f), 0f, Mathf.Clamp(moved.y, -45f, 45f));
                }
            }
        }

        private static void EnsureCleanFbxImportSettings()
        {
            ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null) return;

            if (!importer.importCameras && !importer.importLights && !importer.importAnimation) return;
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
            if (SceneManager.GetActiveScene().path == TestWorldPath) return true;
            if (!File.Exists(TestWorldPath)) return false;
            EditorSceneManager.OpenScene(TestWorldPath, OpenSceneMode.Single);
            return true;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }
    }
}
