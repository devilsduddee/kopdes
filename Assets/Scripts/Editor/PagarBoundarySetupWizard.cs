using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk mengimpor pagar kayu runcing buatan Blender (Pagar_Kayu_Runcing.fbx &
    /// Pagar_Tiang_Sudut.fbx), membuat Material & Prefab, mengganti Boundary_Sementara
    /// di Game.unity dengan pagar kayu + BoxCollider rapat, serta mengambil screenshot DevLog.
    /// </summary>
    public static class PagarBoundarySetupWizard
    {
        private const string ScenePath = "Assets/Scenes/Game.unity";
        private const string EnvArtDir = "Assets/Art/Environment";
        private const string PrefabDir = "Assets/Prefabs/Environment";

        private const string SegmentFbxPath = EnvArtDir + "/Pagar_Kayu_Runcing.fbx";
        private const string CornerFbxPath = EnvArtDir + "/Pagar_Tiang_Sudut.fbx";
        private const string FenceTexPath = EnvArtDir + "/Tex_PagarKayu.png";
        private const string FenceMatPath = EnvArtDir + "/Mat_PagarKayu.mat";

        private const string SegmentPrefabPath = PrefabDir + "/PagarKayuSegment.prefab";
        private const string CornerPrefabPath = PrefabDir + "/PagarTiangSudut.prefab";

        private const float ArenaSize = 100f;
        private const float WallOffset = 50.3f;
        private const float SegmentWidth = 10f;
        private const int SegmentsPerSide = 10;
        private const float ColliderHeight = 6.0f;
        private const float ColliderThickness = 0.8f;

        [MenuItem("+62 Apocalypse/World Sandbox/15. Bangun Prefab & Pasang Pagar Kayu Runcing", false, 60)]
        public static void BuildAndInstallBoundaryFence()
        {
            ConfigureImports();
            Material fenceMat = CreateOrUpdateFenceMaterial();
            if (fenceMat == null)
            {
                Debug.LogError("[+62 Apocalypse] Gagal membuat Mat_PagarKayu.mat.");
                return;
            }

            GameObject segmentPrefab = BuildPrefab(
                SegmentFbxPath,
                SegmentPrefabPath,
                "PagarKayuSegment",
                fenceMat);

            GameObject cornerPrefab = BuildPrefab(
                CornerFbxPath,
                CornerPrefabPath,
                "PagarTiangSudut",
                fenceMat);

            if (segmentPrefab == null || cornerPrefab == null)
            {
                Debug.LogError("[+62 Apocalypse] Prefab pagar gagal dibuat.");
                return;
            }

            if (!OpenGameScene()) return;

            ReplaceBoundaryInScene(segmentPrefab, cornerPrefab);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[+62 Apocalypse] Boundary_Sementara berhasil diganti dengan Pagar Kayu Runcing (40 segmen + 4 tiang sudut + BoxCollider rapat).");
        }

        public static void RunBatchInstallAndCapture()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildAndInstallBoundaryFence();
            CaptureDevLogScreenshots();
        }

        private static void ConfigureImports()
        {
            ConfigureFbx(SegmentFbxPath);
            ConfigureFbx(CornerFbxPath);

            TextureImporter texImp = AssetImporter.GetAtPath(FenceTexPath) as TextureImporter;
            if (texImp != null)
            {
                texImp.textureType = TextureImporterType.Default;
                texImp.sRGBTexture = true;
                texImp.wrapMode = TextureWrapMode.Clamp;
                texImp.filterMode = FilterMode.Bilinear;
                texImp.maxTextureSize = 1024;
                texImp.SaveAndReimport();
            }
        }

        private static void ConfigureFbx(string path)
        {
            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null)
            {
                Debug.LogError("[+62 Apocalypse] FBX tidak ditemukan: " + path);
                return;
            }

            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = false;
            imp.globalScale = 1f;
            imp.useFileUnits = true;
            imp.useFileScale = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.SaveAndReimport();
        }

        private static Material CreateOrUpdateFenceMaterial()
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FenceTexPath);
            if (tex == null)
            {
                Debug.LogError("[+62 Apocalypse] Tekstur tidak ditemukan: " + FenceTexPath);
                return null;
            }

            Shader shader = Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(FenceMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, FenceMatPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Glossiness", 0.14f);
            mat.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildPrefab(string fbxPath, string prefabPath, string prefabName, Material mat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogError("[+62 Apocalypse] Asset FBX gagal dimuat: " + fbxPath);
                return null;
            }

            if (!Directory.Exists(PrefabDir)) Directory.CreateDirectory(PrefabDir);

            GameObject root = new GameObject(prefabName);
            root.tag = "Environment";
            root.isStatic = true;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model_" + prefabName;
            model.transform.SetParent(root.transform, false);

            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
            }

            Bounds b = CalculateWorldBounds(model);
            // Keep slight stake burial (-0.08m in Blender) anchored cleanly into soil at y = 0
            model.transform.localPosition += new Vector3(-b.center.x, 0f, -b.center.z);

            ApplyTagAndStatic(root.transform, "Environment", true);

            Bounds finalBounds = CalculateWorldBounds(root);
            Debug.Log($"[+62 Apocalypse] Prefab {prefabName} rawSize={b.size}, finalSize={finalBounds.size}");

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void ReplaceBoundaryInScene(GameObject segmentPrefab, GameObject cornerPrefab)
        {
            GameObject envRoot = GameObject.Find("World_Environment") ?? new GameObject("World_Environment");

            DestroyChildIfExists(envRoot.transform, "Boundary_Sementara");
            DestroyChildIfExists(envRoot.transform, "Boundary_PagarKayu");

            GameObject boundaryRoot = new GameObject("Boundary_PagarKayu");
            boundaryRoot.tag = "Environment";
            boundaryRoot.isStatic = true;
            boundaryRoot.transform.SetParent(envRoot.transform, false);
            boundaryRoot.transform.localPosition = Vector3.zero;
            boundaryRoot.transform.localRotation = Quaternion.identity;
            boundaryRoot.transform.localScale = Vector3.one;

            // North (+Z): diagonal bracing faces inward (-Z) with yaw 0
            BuildSide(boundaryRoot.transform, "Boundary_North", segmentPrefab,
                new Vector3(0f, 0f, WallOffset), 0f, true);

            // South (-Z): diagonal bracing faces inward (+Z) with yaw 180
            BuildSide(boundaryRoot.transform, "Boundary_South", segmentPrefab,
                new Vector3(0f, 0f, -WallOffset), 180f, true);

            // East (+X): diagonal bracing faces inward (-X) with yaw 90
            BuildSide(boundaryRoot.transform, "Boundary_East", segmentPrefab,
                new Vector3(WallOffset, 0f, 0f), 90f, false);

            // West (-X): diagonal bracing faces inward (+X) with yaw -90
            BuildSide(boundaryRoot.transform, "Boundary_West", segmentPrefab,
                new Vector3(-WallOffset, 0f, 0f), -90f, false);

            // 4 corner bastion posts sealing corners cleanly
            GameObject cornersRoot = new GameObject("Corner_Posts");
            cornersRoot.tag = "Environment";
            cornersRoot.isStatic = true;
            cornersRoot.transform.SetParent(boundaryRoot.transform, false);

            Vector3[] cornerCoords =
            {
                new Vector3(WallOffset, 0f, WallOffset),
                new Vector3(-WallOffset, 0f, WallOffset),
                new Vector3(WallOffset, 0f, -WallOffset),
                new Vector3(-WallOffset, 0f, -WallOffset),
            };
            string[] cornerNames = { "Corner_NE", "Corner_NW", "Corner_SE", "Corner_SW" };

            for (int i = 0; i < cornerCoords.Length; i++)
            {
                GameObject post = (GameObject)PrefabUtility.InstantiatePrefab(cornerPrefab, cornersRoot.transform);
                post.name = cornerNames[i];
                post.transform.position = cornerCoords[i];
                post.transform.rotation = Quaternion.identity;
            }
        }

        private static void BuildSide(Transform parent, string name, GameObject segmentPrefab,
            Vector3 centerPos, float yaw, bool alongX)
        {
            GameObject side = new GameObject(name);
            side.tag = "Environment";
            side.isStatic = true;
            side.transform.SetParent(parent, false);
            side.transform.position = centerPos;
            side.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Single continuous BoxCollider covering entire side so Player & Zombies never escape
            BoxCollider col = side.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, ColliderHeight * 0.5f, 0f);
            col.size = new Vector3(ArenaSize + ColliderThickness * 2f, ColliderHeight, ColliderThickness);

            float startOffset = -(SegmentsPerSide - 1) * SegmentWidth * 0.5f; // -45m .. +45m
            for (int i = 0; i < SegmentsPerSide; i++)
            {
                float localX = startOffset + i * SegmentWidth;
                GameObject seg = (GameObject)PrefabUtility.InstantiatePrefab(segmentPrefab, side.transform);
                seg.name = $"{name}_Seg_{i + 1:00}";
                seg.transform.localPosition = new Vector3(localX, 0f, 0f);
                seg.transform.localRotation = Quaternion.identity;
            }
        }

        public static void FocusNorthFenceCloseup()
        {
            GameObject north = GameObject.Find("Boundary_North");
            if (north != null) Selection.activeGameObject = north;
            FocusSceneView(new Vector3(0f, 2.2f, 49.5f), Quaternion.Euler(10f, 18f, 0f), 11f);
        }

        public static void FocusArenaOverview()
        {
            GameObject root = GameObject.Find("Boundary_PagarKayu");
            if (root != null) Selection.activeGameObject = root;
            FocusSceneView(new Vector3(0f, 1f, 0f), Quaternion.Euler(34f, -38f, 0f), 78f);
        }

        public static void FocusCornerCloseup()
        {
            GameObject corner = GameObject.Find("Corner_NW");
            if (corner != null) Selection.activeGameObject = corner;
            FocusSceneView(new Vector3(-48.5f, 2.2f, 48.5f), Quaternion.Euler(14f, -45f, 0f), 9.5f);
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

        public static void CaptureDevLogScreenshots()
        {
            Directory.CreateDirectory("DevLog");
            RenderFromCamera(
                new Vector3(12f, 2.8f, 32f),
                new Vector3(0f, 2.1f, 50.0f),
                52f,
                "DevLog/101-pagar-unity-closeup.png");

            RenderFromCamera(
                new Vector3(62f, 34f, -66f),
                new Vector3(0f, 1.5f, 0f),
                48f,
                "DevLog/102-pagar-unity-arena.png");

            RenderFromCamera(
                new Vector3(-30f, 2.3f, 28f),
                new Vector3(-50.0f, 2.1f, 44f),
                55f,
                "DevLog/103-pagar-unity-corner.png");
        }

        private static void RenderFromCamera(Vector3 pos, Vector3 lookAt, float fov, string outputPath)
        {
            int width = 1280;
            int height = 720;

            GameObject camGo = new GameObject("_TempDevLogCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.Skybox;

            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(outputPath, png);

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);

            Debug.Log("[+62 Apocalypse] Screenshot tersimpan -> " + outputPath);
        }

        private static Bounds CalculateWorldBounds(GameObject root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool has = false;
            Bounds total = default;
            foreach (MeshFilter mf in filters)
            {
                if (mf.sharedMesh == null) continue;
                Bounds lb = mf.sharedMesh.bounds;
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    Vector3 pt = m.MultiplyPoint3x4(new Vector3(
                        ix == 0 ? lb.min.x : lb.max.x,
                        iy == 0 ? lb.min.y : lb.max.y,
                        iz == 0 ? lb.min.z : lb.max.z));
                    if (!has) { total = new Bounds(pt, Vector3.zero); has = true; }
                    else total.Encapsulate(pt);
                }
            }
            return has ? total : new Bounds(root.transform.position, Vector3.one);
        }

        private static void ApplyTagAndStatic(Transform t, string tag, bool isStatic)
        {
            t.gameObject.tag = tag;
            t.gameObject.isStatic = isStatic;
            foreach (Transform c in t) ApplyTagAndStatic(c, tag, isStatic);
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }

        private static bool OpenGameScene()
        {
            if (SceneManager.GetActiveScene().path == ScenePath) return true;
            if (!File.Exists(ScenePath)) return false;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }
    }
}
