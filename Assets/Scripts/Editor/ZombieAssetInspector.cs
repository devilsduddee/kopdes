using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menginspeksi seluruh file FBX ZombiePetani (rig, clip animasi, bounds, material, tulang tangan)
    /// di scene Sandbox/TestZombie.unity dan mengambil screenshot inspeksi ke DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class ZombieAssetInspector
    {
        private const string ZombieFolder = "Assets/Art/Characters/ZombiePetani";
        private const string TestZombieScenePath = "Assets/Scenes/Sandbox/TestZombie.unity";
        private const string InspectShotPath = "DevLog/47-zombie-asset-inspect.png";

        private static int _stage;
        private static double _nextTime;
        private static bool _running;

        static ZombieAssetInspector()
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
                    InspectAndPreviewZombieAssets();
                    RepaintSceneAndProject();
                    _stage = 1;
                    _nextTime = EditorApplication.timeSinceStartup + 0.8;
                    break;
                case 1:
                    DevLogCaptureHelper.CaptureStep(InspectShotPath, false, true);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Inspeksi aset ZombiePetani selesai & di-capture ke " + InspectShotPath);
                    break;
            }
        }

        [MenuItem("+62 Apocalypse/Zombie Sandbox/0. Inspeksi Aset FBX ZombiePetani", false, 90)]
        public static void InspectAndPreviewZombieAssets()
        {
            if (!Directory.Exists(ZombieFolder))
            {
                Debug.LogError("[+62 Apocalypse] Folder ZombiePetani tidak ditemukan: " + ZombieFolder);
                return;
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine("=== ZOMBIE PETANI FBX INSPECTION ===");

            string[] fbxFiles = Directory.GetFiles(ZombieFolder, "*.fbx", SearchOption.TopDirectoryOnly);
            foreach (string fbxPathRaw in fbxFiles)
            {
                string fbxPath = fbxPathRaw.Replace('\\', '/');
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                report.AppendLine($"[FBX] {Path.GetFileName(fbxPath)} | animType={(importer != null ? importer.animationType.ToString() : "n/a")} | importLights={(importer != null && importer.importLights)} | importCam={(importer != null && importer.importCameras)}");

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

            GameObject idleFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieFolder + "/ZombiePetani_Idle.fbx");
            GameObject egrekFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieFolder + "/ZombiePetani_Egrek.fbx");

            if (idleFbx != null)
            {
                GameObject zombiePrev = (GameObject)PrefabUtility.InstantiatePrefab(idleFbx);
                zombiePrev.name = "Preview_ZombiePetani_Idle";
                zombiePrev.transform.position = Vector3.zero;
                AppendGeometryInfo(report, zombiePrev, "ZombiePetani_Idle");
            }

            if (egrekFbx != null)
            {
                GameObject egrekPrev = (GameObject)PrefabUtility.InstantiatePrefab(egrekFbx);
                egrekPrev.name = "Preview_ZombiePetani_Egrek";
                egrekPrev.transform.position = new Vector3(1.2f, 0.5f, 0f);
                AppendGeometryInfo(report, egrekPrev, "ZombiePetani_Egrek");
            }

            Debug.Log(report.ToString());

            Selection.activeObject = idleFbx;
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0.4f, 1.0f, 0f);
                sv.rotation = Quaternion.Euler(14f, 165f, 0f);
                sv.size = 3.2f;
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
                sb.AppendLine($"[GEOM] {label} | boundsSize={b.size} | minY={b.min.y:F3} | boundsCenter={b.center} | renderers={renderers.Length}");
                foreach (Renderer r in renderers)
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m != null) sb.AppendLine($"   Mat: {m.name} | color={m.color} | tex={(m.mainTexture != null ? m.mainTexture.name : "none")}");
                    }
                }
            }

            Transform[] transforms = go.GetComponentsInChildren<Transform>(true);
            sb.AppendLine($"   Transforms ({transforms.Length}):");
            foreach (Transform t in transforms)
            {
                if (t.name.Contains("Hand") || t.name.Contains("Arm") || t.name.Contains("Head") || t.name.Contains("Spine") || transforms.Length <= 35)
                {
                    sb.AppendLine($"     - {t.name}");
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
