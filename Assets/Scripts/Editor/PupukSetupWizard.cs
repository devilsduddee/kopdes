using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membuat Prefab PupukTerkontaminasi dan meletakkannya secara wajar (datar di tanah,
    /// tepat di tepi luar dinding Rumah Kopdes, sisi Pos Ronda, dan tepi gundukan akar Pohon Sawit tanpa tenggelam).
    /// </summary>
    public static class PupukSetupWizard
    {
        public const string FbxPath = "Assets/Art/Environment/pupuk_terkontaminasi.fbx";
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string PrefabFolder = "Assets/Prefabs/Environment";
        private const string PrefabPath = PrefabFolder + "/PupukTerkontaminasi.prefab";
        private const string PalmPrefabPath = PrefabFolder + "/PohonSawit.prefab";

        private const float TargetHeight = 1.05f;
        private const float MaxFootprint = 2.2f;

        [MenuItem("+62 Apocalypse/World Sandbox/15. Buat Prefab Pupuk Terkontaminasi (Collider + Tag)", false, 57)]
        public static void Step1_CreatePupukPrefab()
        {
            EnsureCleanFbxImportSettings();
            if (!OpenGameScene()) return;

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX Pupuk tidak ditemukan: " + FbxPath);
                return;
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            GameObject root = new GameObject("PupukTerkontaminasi");
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model_PupukTerkontaminasi";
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
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, finalBounds.size.y * 0.5f, 0f);
            col.size = new Vector3(finalBounds.size.x * 0.92f, finalBounds.size.y, finalBounds.size.z * 0.92f);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("+62 Apocalypse/World Sandbox/16. Tata Pupuk Wajar di Bangunan & Tepi Pohon Sawit", false, 58)]
        public static void Step2_PlacePupukLeaningAgainstProps()
        {
            if (!OpenGameScene()) return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Step1_CreatePupukPrefab();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            if (prefab == null) return;

            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Preview_PupukTerkontaminasi");
            DestroyChildIfExists(envRoot.transform, "PupukTerkontaminasi_Layout");

            GameObject layoutRoot = new GameObject("PupukTerkontaminasi_Layout");
            layoutRoot.transform.SetParent(envRoot.transform, false);

            int totalPlaced = 0;

            // 1. Dinding luar Rumah_Kopdes (berdiri rapi di tepi tembok/teras tanpa menembus atap atau dinding)
            GameObject rumah = GameObject.Find("Rumah_Kopdes");
            BoxCollider rumahCol = rumah != null ? rumah.GetComponent<BoxCollider>() : null;
            if (rumahCol != null)
            {
                Bounds rb = rumahCol.bounds;
                PlaceAgainstWall(prefab, layoutRoot.transform, "Pupuk_Kopdes_DepanKiri", rumahCol,
                    new Vector3(rb.center.x - 2.6f, 0.5f, rb.min.z - 2f), Vector3.back, 0.62f, 1.05f, true);
                PlaceAgainstWall(prefab, layoutRoot.transform, "Pupuk_Kopdes_DepanKanan", rumahCol,
                    new Vector3(rb.center.x + 3.1f, 0.5f, rb.min.z - 2f), Vector3.back, 0.62f, 0.98f, false);
                PlaceAgainstWall(prefab, layoutRoot.transform, "Pupuk_Kopdes_SampingTimur", rumahCol,
                    new Vector3(rb.max.x + 2f, 0.5f, rb.center.z - 0.6f), Vector3.right, 0.68f, 1.04f, true);
                PlaceAgainstWall(prefab, layoutRoot.transform, "Pupuk_Kopdes_SampingBarat", rumahCol,
                    new Vector3(rb.min.x - 2f, 0.5f, rb.center.z + 0.8f), Vector3.left, 0.68f, 0.96f, false);
                totalPlaced += 4;
            }

            // 2. Sisi luar PosRonda_Gubuk
            GameObject gubuk = GameObject.Find("PosRonda_Gubuk");
            BoxCollider gubukCol = gubuk != null ? gubuk.GetComponent<BoxCollider>() : null;
            if (gubukCol != null)
            {
                Bounds gb = gubukCol.bounds;
                PlaceAgainstWall(prefab, layoutRoot.transform, "Pupuk_PosRonda_SampingTimur", gubukCol,
                    new Vector3(gb.max.x + 2f, 0.5f, gb.center.z + 0.2f), Vector3.right, 0.56f, 0.95f, true);
                PlaceAgainstWall(prefab, layoutRoot.transform, "Pupuk_PosRonda_Belakang", gubukCol,
                    new Vector3(gb.center.x - 0.3f, 0.5f, gb.max.z + 2f), Vector3.forward, 0.56f, 0.92f, false);
                totalPlaced += 2;
            }

            // 3. Tepi luar gundukan akar PohonSawit terpilih (diukur langsung dari mesh PohonSawit agar 0% mendelep)
            totalPlaced += PlaceBesideSelectedPalmTrees(prefab, layoutRoot.transform, envRoot.transform);

            Selection.activeGameObject = layoutRoot;
            FocusKopdesCloseup();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log($"[+62 Apocalypse] {totalPlaced} tumpukan Pupuk Terkontaminasi ditata datar & bebas mendelep.");
        }

        public static void FocusKopdesCloseup()
        {
            GameObject target = GameObject.Find("Pupuk_Kopdes_SampingTimur") ?? GameObject.Find("Pupuk_Kopdes_DepanKanan");
            Vector3 pos = target != null ? target.transform.position : new Vector3(-4f, 0f, 4f);
            if (target != null) Selection.activeGameObject = target;
            FocusSceneView(pos + new Vector3(0f, 0.65f, 0f), Quaternion.Euler(18f, -45f, 0f), 5.2f);
        }

        public static void FocusPalmTreeCloseup()
        {
            GameObject target = GameObject.Find("Pupuk_Sawit_01") ?? GameObject.Find("Pupuk_PosRonda_SampingTimur");
            Vector3 pos = target != null ? target.transform.position : new Vector3(12f, 0f, -4f);
            if (target != null) Selection.activeGameObject = target;
            FocusSceneView(pos + new Vector3(0f, 0.7f, 0f), Quaternion.Euler(18f, -135f, 0f), 4.6f);
        }

        public static void FocusArenaOverview()
        {
            GameObject root = GameObject.Find("PupukTerkontaminasi_Layout");
            if (root != null) Selection.activeGameObject = root;
            FocusSceneView(Vector3.zero, Quaternion.Euler(46f, 0f, 0f), 64f);
        }

        private static int PlaceBesideSelectedPalmTrees(GameObject prefab, Transform layoutRoot, Transform envRoot)
        {
            Transform treeLayout = envRoot.Find("PohonSawit_Layout");
            if (treeLayout == null || treeLayout.childCount == 0) return 0;

            float baseMoundRadius = MeasurePalmBaseRadius();

            Vector3[] sectorAnchors =
            {
                new Vector3(14f, 0f, 14f),
                new Vector3(-16f, 0f, 18f),
                new Vector3(18f, 0f, -15f),
                new Vector3(-16f, 0f, -16f),
                new Vector3(28f, 0f, 24f),
                new Vector3(-28f, 0f, 24f),
                new Vector3(28f, 0f, -26f),
                new Vector3(-28f, 0f, -26f)
            };

            HashSet<Transform> usedTrees = new HashSet<Transform>();
            int placed = 0;

            for (int i = 0; i < sectorAnchors.Length; i++)
            {
                Transform tree = FindNearestUnusedTree(treeLayout, sectorAnchors[i], usedTrees);
                if (tree == null) continue;
                usedTrees.Add(tree);

                Vector3 toCenter = (Vector3.zero - tree.position);
                toCenter.y = 0f;
                Vector3 outwardDir = toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector3.forward;

                float treeScaleXZ = Mathf.Max(tree.localScale.x, tree.localScale.z);
                float safeOffset = baseMoundRadius * treeScaleXZ + 0.48f;
                Vector3 pos = new Vector3(tree.position.x, 0f, tree.position.z) + outwardDir * safeOffset;

                SpawnFlatInstance(
                    prefab,
                    layoutRoot,
                    $"Pupuk_Sawit_{(placed + 1):D2}",
                    pos,
                    outwardDir,
                    1.0f + (placed % 3) * 0.05f,
                    placed % 3 == 0);

                placed++;
            }

            Debug.Log($"[+62 Apocalypse] PohonSawit baseMoundRadius={baseMoundRadius:F2}m -> pupuk diletakkan di offset ~{baseMoundRadius + 0.48f:F2}m.");
            return placed;
        }

        private static float MeasurePalmBaseRadius()
        {
            GameObject palmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PalmPrefabPath);
            if (palmPrefab == null) return 1.35f;

            float maxR = 0.8f;
            foreach (MeshFilter mf in palmPrefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Vector3[] verts = mf.sharedMesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 p = mf.transform.TransformPoint(verts[i]);
                    if (p.y <= 0.75f)
                    {
                        float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
                        if (r > maxR) maxR = r;
                    }
                }
            }
            return Mathf.Clamp(maxR, 1.0f, 2.2f);
        }

        private static Transform FindNearestUnusedTree(Transform treeLayout, Vector3 anchor, HashSet<Transform> used)
        {
            Transform best = null;
            float bestDistSq = float.MaxValue;

            foreach (Transform tree in treeLayout)
            {
                if (used.Contains(tree)) continue;
                if (tree.position.magnitude > 39f) continue;

                float dSq = (tree.position - anchor).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = tree;
                }
            }

            return best;
        }

        private static void PlaceAgainstWall(
            GameObject prefab,
            Transform parent,
            string objName,
            Collider surfaceCol,
            Vector3 probePoint,
            Vector3 outwardNormal,
            float pushOutDist,
            float scale,
            bool glowAccent)
        {
            Vector3 closest = surfaceCol.ClosestPoint(probePoint);
            Vector3 flatNormal = new Vector3(outwardNormal.x, 0f, outwardNormal.z).normalized;
            Vector3 pos = new Vector3(closest.x, 0f, closest.z) + flatNormal * pushOutDist;
            SpawnFlatInstance(prefab, parent, objName, pos, flatNormal, scale, glowAccent);
        }

        private static void SpawnFlatInstance(
            GameObject prefab,
            Transform parent,
            string objName,
            Vector3 position,
            Vector3 outwardNormal,
            float scale,
            bool glowAccent)
        {
            GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            prop.name = objName;
            prop.transform.position = position;
            prop.transform.rotation = Quaternion.LookRotation(outwardNormal, Vector3.up);
            prop.transform.localScale = Vector3.one * scale;

            if (glowAccent)
            {
                AddToxicAccentLight(prop.transform);
            }
        }

        private static void AddToxicAccentLight(Transform parent)
        {
            GameObject lightGo = new GameObject("Zombix_Glow");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);

            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = ColorUtility.TryParseHtmlString("#4ADE80", out Color c) ? c : Color.green;
            l.range = 5.0f;
            l.intensity = 1.0f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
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
                Vector3 c = lb.center;
                Vector3 e = lb.extents;

                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 corner = mf.transform.TransformPoint(c + new Vector3(e.x * ix, e.y * iy, e.z * iz));
                    if (!hasBounds)
                    {
                        total = new Bounds(corner, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        total.Encapsulate(corner);
                    }
                }
            }

            return total;
        }

        private static void ApplyTagAndStaticRecursive(Transform t, string tag, bool isStatic)
        {
            t.gameObject.tag = tag;
            t.gameObject.isStatic = isStatic;
            foreach (Transform child in t)
            {
                ApplyTagAndStaticRecursive(child, tag, isStatic);
            }
        }

        private static bool OpenGameScene()
        {
            if (SceneManager.GetActiveScene().path == GameScenePath) return true;
            if (!File.Exists(GameScenePath))
            {
                Debug.LogError("[+62 Apocalypse] Game.unity tidak ditemukan.");
                return false;
            }
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            return true;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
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
    }
}
