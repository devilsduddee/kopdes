using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard bertahap untuk menyiapkan World Blockout awal (Tanah, Batas Arena, Marker, Pencahayaan & Fog)
    /// di scene Sandbox sebelum aset Blender dari tim Design masuk.
    /// </summary>
    public static class WorldSetupWizard
    {
        private const string SandboxScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string EnvArtFolder = "Assets/Art/Environment";
        private const string GroundTexPath = EnvArtFolder + "/Tex_TanahSawit.png";
        private const string GroundMatPath = EnvArtFolder + "/Mat_TanahSawit.mat";
        private const string BoundaryMatPath = EnvArtFolder + "/Mat_BatasSementara.mat";

        private const float ArenaSize = 100f;
        private const float SpawnOffset = 44f;
        private const float WallHeight = 3.5f;
        private const float WallThickness = 0.6f;

        private static readonly string[] RequiredTags = { "Player", "Zombie", "Bullet", "Environment" };

        [MenuItem("+62 Apocalypse/World Sandbox/1. Setup Tags & Scene TestWorld", false, 1)]
        public static void Step1_SetupTagsAndScene()
        {
            EnsureTagsExist();
            EnsureFolderExists("Assets/Scenes/Sandbox");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[+62 Apocalypse] Langkah 1 selesai: Tags wajib & scene Sandbox/TestWorld.unity bersih siap.");
        }

        [MenuItem("+62 Apocalypse/World Sandbox/2. Buat Tanah Kebun Sawit (100x100m)", false, 2)]
        public static void Step2_CreateGround()
        {
            if (!EnsureSandboxSceneActive()) return;

            EnsureFolderExists(EnvArtFolder);
            Texture2D soilTex = GetOrCreateSoilTexture(GroundTexPath);
            Material groundMat = GetOrCreateStandardMaterial(GroundMatPath, "#FFFFFF", 0.12f, soilTex, new Vector2(20f, 20f));

            GameObject envRoot = GetOrCreateRoot("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Ground_KebunSawit");

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_KebunSawit";
            ground.tag = "Environment";
            ground.isStatic = true;
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = new Vector3(0f, -0.25f, 0f);
            ground.transform.localScale = new Vector3(ArenaSize, 0.5f, ArenaSize);

            Renderer renderer = ground.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = groundMat;

            PositionOverviewCamera(false);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Selection.activeGameObject = ground;
            Debug.Log("[+62 Apocalypse] Langkah 2 selesai: Tanah 100x100m (Tag: Environment) dibuat.");
        }

        [MenuItem("+62 Apocalypse/World Sandbox/3. Buat Pagar Batas & Marker Spawn", false, 3)]
        public static void Step3_CreateBoundariesAndMarkers()
        {
            if (!EnsureSandboxSceneActive()) return;

            EnsureFolderExists(EnvArtFolder);
            Material wallMat = GetOrCreateStandardMaterial(BoundaryMatPath, "#4E5B49", 0.1f);

            GameObject envRoot = GetOrCreateRoot("World_Environment");
            DestroyChildIfExists(envRoot.transform, "Boundary_Sementara");
            Transform boundaries = new GameObject("Boundary_Sementara").transform;
            boundaries.SetParent(envRoot.transform);
            boundaries.localPosition = Vector3.zero;

            float half = ArenaSize * 0.5f + WallThickness * 0.5f;
            float yCenter = WallHeight * 0.5f;

            CreateWall(boundaries, "Boundary_North", new Vector3(0f, yCenter, half), new Vector3(ArenaSize + WallThickness * 2f, WallHeight, WallThickness), wallMat);
            CreateWall(boundaries, "Boundary_South", new Vector3(0f, yCenter, -half), new Vector3(ArenaSize + WallThickness * 2f, WallHeight, WallThickness), wallMat);
            CreateWall(boundaries, "Boundary_East", new Vector3(half, yCenter, 0f), new Vector3(WallThickness, WallHeight, ArenaSize), wallMat);
            CreateWall(boundaries, "Boundary_West", new Vector3(-half, yCenter, 0f), new Vector3(WallThickness, WallHeight, ArenaSize), wallMat);

            GameObject markersRoot = GetOrCreateRoot("World_Markers");
            CreateMarker(markersRoot.transform, "PosJaga_StartAnchor", Vector3.zero);
            CreateMarker(markersRoot.transform, "Spawn_North", new Vector3(0f, 0f, SpawnOffset));
            CreateMarker(markersRoot.transform, "Spawn_South", new Vector3(0f, 0f, -SpawnOffset));
            CreateMarker(markersRoot.transform, "Spawn_East", new Vector3(SpawnOffset, 0f, 0f));
            CreateMarker(markersRoot.transform, "Spawn_West", new Vector3(-SpawnOffset, 0f, 0f));

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Selection.activeGameObject = boundaries.gameObject;
            Debug.Log("[+62 Apocalypse] Langkah 3 selesai: 4 Pagar batas Collider & 5 Marker zona dibuat.");
        }

        [MenuItem("+62 Apocalypse/World Sandbox/4. Setup Pencahayaan Senja & Fog", false, 4)]
        public static void Step4_SetupDuskLightingAndFog()
        {
            if (!EnsureSandboxSceneActive()) return;

            Light dirLight = FindDirectionalLight();
            if (dirLight == null)
            {
                GameObject lightGo = new GameObject("Directional Light");
                dirLight = lightGo.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            dirLight.name = "Directional Light (Senja)";
            dirLight.transform.rotation = Quaternion.Euler(25f, -40f, 0f);
            dirLight.color = ParseHex("#FFD2A6", new Color(1f, 0.82f, 0.65f));
            dirLight.intensity = 1.0f;
            dirLight.shadows = LightShadows.Soft;

            RenderSettings.sun = dirLight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.fogColor = ParseHex("#1E2620", new Color(0.12f, 0.15f, 0.13f));

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseHex("#3A4742", Color.gray);
            RenderSettings.ambientEquatorColor = ParseHex("#242B26", Color.gray);
            RenderSettings.ambientGroundColor = ParseHex("#141714", Color.black);

            GameObject envRoot = GetOrCreateRoot("World_Environment");
            DestroyChildIfExists(envRoot.transform, "PosJaga_PointLight");
            GameObject pointGo = new GameObject("PosJaga_PointLight");
            pointGo.transform.SetParent(envRoot.transform);
            pointGo.transform.position = new Vector3(0f, 4f, 0f);

            Light pointLight = pointGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = ParseHex("#FDE68A", Color.yellow);
            pointLight.range = 20f;
            pointLight.intensity = 3.0f;

            PositionOverviewCamera(true);

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Selection.activeGameObject = pointGo;
            Debug.Log("[+62 Apocalypse] Langkah 4 selesai: Pencahayaan senja, Fog #1E2620, & Point Light Pos Jaga aktif.");
        }

        private static void PositionOverviewCamera(bool useFogBackground)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null) return;

            mainCam.transform.position = new Vector3(0f, 44f, -72f);
            mainCam.transform.LookAt(new Vector3(0f, 0f, -4f));
            if (useFogBackground)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = RenderSettings.fogColor;
            }
        }

        private static bool EnsureSandboxSceneActive()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path == SandboxScenePath) return true;

            if (File.Exists(SandboxScenePath))
            {
                EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
                return true;
            }

            EditorUtility.DisplayDialog(
                "Scene Sandbox Belum Ada",
                "Jalankan menu '1. Setup Tags & Scene TestWorld' terlebih dahulu.",
                "OK"
            );
            return false;
        }

        private static void EnsureTagsExist()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            foreach (string tag in RequiredTags)
            {
                if (HasTag(tagsProp, tag)) continue;
                int index = tagsProp.arraySize;
                tagsProp.InsertArrayElementAtIndex(index);
                tagsProp.GetArrayElementAtIndex(index).stringValue = tag;
            }

            tagManager.ApplyModifiedProperties();
        }

        private static bool HasTag(SerializedProperty tagsProp, string tag)
        {
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return true;
            }
            return false;
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (Directory.Exists(folderPath)) return;
            Directory.CreateDirectory(folderPath);
            AssetDatabase.Refresh();
        }

        private static Texture2D GetOrCreateSoilTexture(string path)
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color mudDark = ParseHex("#26211A", Color.gray);
            Color mudLight = ParseHex("#362F24", Color.gray);
            Color moss = ParseHex("#222C1D", Color.gray);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Sin((float)x / size * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float ny = Mathf.Cos((float)y / size * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float n = Mathf.PerlinNoise(nx * 4.5f + 1.3f, ny * 4.5f + 2.7f);
                    float m = Mathf.PerlinNoise(nx * 8f + 9.1f, ny * 8f + 4.4f);

                    Color c = Color.Lerp(mudDark, mudLight, n);
                    if (m > 0.58f) c = Color.Lerp(c, moss, (m - 0.58f) * 1.6f);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (imported != null)
            {
                imported.wrapMode = TextureWrapMode.Repeat;
                EditorUtility.SetDirty(imported);
                AssetDatabase.SaveAssets();
            }
            return imported;
        }

        private static Material GetOrCreateStandardMaterial(
            string path,
            string hexColor,
            float smoothness,
            Texture2D mainTex = null,
            Vector2? tiling = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader standard = Shader.Find("Standard");
                mat = new Material(standard);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = ParseHex(hexColor, Color.gray);
            mat.SetFloat("_Glossiness", smoothness);
            mat.mainTexture = mainTex;
            if (tiling.HasValue) mat.mainTextureScale = tiling.Value;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static GameObject GetOrCreateRoot(string rootName)
        {
            GameObject existing = GameObject.Find(rootName);
            return existing != null ? existing : new GameObject(rootName);
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }

        private static void CreateWall(Transform parent, string wallName, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = wallName;
            wall.tag = "Environment";
            wall.isStatic = true;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = scale;

            Renderer renderer = wall.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = mat;
        }

        private static void CreateMarker(Transform parent, string markerName, Vector3 pos)
        {
            Transform existing = parent.Find(markerName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject marker = new GameObject(markerName);
            marker.transform.SetParent(parent);
            marker.transform.position = pos;
        }

        private static Light FindDirectionalLight()
        {
            foreach (Light light in Object.FindObjectsOfType<Light>())
            {
                if (light.type == LightType.Directional) return light;
            }
            return null;
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : fallback;
        }
    }
}
