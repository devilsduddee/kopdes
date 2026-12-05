using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menginspeksi seluruh file FBX & tekstur ZombieWarga (rig, clip animasi, slot material, bounds Dodos)
    /// di Sandbox/TestZombie.unity dan meng-capture SS Langkah 1 ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieWargaAssetInspector
    {
        private const string WargaFolder = "Assets/Art/Characters/ZombieWarga";
        private const string TestZombieScenePath = "Assets/Scenes/Sandbox/TestZombie.unity";
        private const string InspectShotPath = "DevLog/63-zombiewarga-asset-inspect.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static ZombieWargaAssetInspector()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(InspectShotPath)) return;

            _stage = 0;
            _nextTime = EditorApplication.timeSinceStartup + 0.5;
            _running = true;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!_running)
            {
                EditorApplication.update -= Tick;
                return;
            }
            if (EditorApplication.timeSinceStartup < _nextTime) return;

            switch (_stage)
            {
                case 0:
                    InspectAndPreviewWargaAssets();
                    RepaintSceneAndProject();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(InspectShotPath, false, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Inspeksi aset ZombieWarga selesai -> " + InspectShotPath);
                    break;
            }
        }

        [MenuItem("+62 Apocalypse/Zombie Warga/0. Inspeksi Aset FBX ZombieWarga", false, 100)]
        public static void InspectAndPreviewWargaAssets()
        {
            if (!Directory.Exists(WargaFolder))
            {
                Debug.LogError("[+62 Apocalypse] Folder ZombieWarga tidak ditemukan: " + WargaFolder);
                return;
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine("=== ZOMBIE WARGA FBX INSPECTION ===");

            string[] fbxFiles = Directory.GetFiles(WargaFolder, "*.fbx", SearchOption.TopDirectoryOnly);
            foreach (string fbxPathRaw in fbxFiles)
            {
                string fbxPath = fbxPathRaw.Replace('\\', '/');
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                report.AppendLine($"[FBX] {Path.GetFileName(fbxPath)} | animType={(importer != null ? importer.animationType.ToString() : "n/a")}");

                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
                foreach (Object obj in subAssets)
                {
                    if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        report.AppendLine($"   Clip: '{clip.name}' | length={clip.length:F2}s | loop={clip.isLooping}");
                    }
                    else if (obj is Avatar av)
                    {
                        report.AppendLine($"   Avatar: '{av.name}' | isHuman={av.isHuman} | isValid={av.isValid}");
                    }
                }
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Sandbox_Floor";
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(20f, 0.5f, 20f);

            GameObject runFbx = AssetDatabase.LoadAssetAtPath<GameObject>(WargaFolder + "/ZombieWarga_Run.fbx");
            GameObject dodosFbx = AssetDatabase.LoadAssetAtPath<GameObject>(WargaFolder + "/ZombieWarga_Dodos.fbx");

            if (runFbx != null)
            {
                GameObject prev = (GameObject)PrefabUtility.InstantiatePrefab(runFbx);
                prev.name = "Preview_ZombieWarga_Run";
                prev.transform.position = Vector3.zero;
                AppendGeometryInfo(report, prev, "ZombieWarga_Run");
            }

            if (dodosFbx != null)
            {
                GameObject dodosPrev = (GameObject)PrefabUtility.InstantiatePrefab(dodosFbx);
                dodosPrev.name = "Preview_ZombieWarga_Dodos";
                dodosPrev.transform.position = new Vector3(1.1f, 0.5f, 0f);
                AppendGeometryInfo(report, dodosPrev, "ZombieWarga_Dodos");
            }

            Debug.Log(report.ToString());

            Selection.activeObject = runFbx;
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0.4f, 0.95f, 0f);
                sv.rotation = Quaternion.Euler(14f, 165f, 0f);
                sv.size = 3.0f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestZombieScenePath);
        }

        private static void AppendGeometryInfo(StringBuilder sb, GameObject go, string label)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                sb.AppendLine($"[GEOM] {label} | boundsSize={b.size} | minY={b.min.y:F3}");
                foreach (Renderer r in renderers)
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m != null) sb.AppendLine($"   Mat: {m.name} | color={m.color}");
                    }
                }
            }

            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("Hand") || t.name.Contains("Mesh"))
                {
                    sb.AppendLine($"   Bone/Child: {t.name}");
                }
            }
        }

        private static void RepaintSceneAndProject()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Scene");
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Repaint();
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
        }
    }
}
