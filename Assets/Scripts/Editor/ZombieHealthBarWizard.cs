using System.IO;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk memasang World-Space Overhead HP Bar (Canvas + Slider) di atas kepala
    /// seluruh Prefab Zombie (Petani, Warga, Tentara) dan menghubungkannya ke ZombieController.
    /// </summary>
    public static class ZombieHealthBarWizard
    {
        private const string CanvasName = "Overhead_HP_Canvas";
        private const string TestZombieScenePath = "Assets/Scenes/Sandbox/TestZombie.unity";

        private struct PrefabBarSpec
        {
            public string Path;
            public float HeightY;

            public PrefabBarSpec(string path, float heightY)
            {
                Path = path;
                HeightY = heightY;
            }
        }

        private static readonly PrefabBarSpec[] Specs =
        {
            new PrefabBarSpec("Assets/Prefabs/Zombies/ZombiePetani.prefab", 2.28f),
            new PrefabBarSpec("Assets/Prefabs/Zombies/ZombieWarga.prefab", 2.12f),
            new PrefabBarSpec("Assets/Prefabs/Zombies/ZombieTentara.prefab", 2.28f)
        };

        [MenuItem("+62 Apocalypse/Zombie All/Pasang HP Bar Di Atas Kepala Zombie", false, 120)]
        public static void Step1_AttachHealthBarsToAllZombies()
        {
            foreach (PrefabBarSpec spec in Specs)
            {
                if (!File.Exists(spec.Path)) continue;
                AttachBarToPrefab(spec.Path, spec.HeightY);
            }

            PreviewAllThreeZombiesWithBars();
            Debug.Log("[+62 Apocalypse] Overhead HP Bar berhasil dipasang di atas kepala semua Prefab Zombie.");
        }

        private static void AttachBarToPrefab(string prefabPath, float localY)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            Transform existing = root.transform.Find(CanvasName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject canvasGo = new GameObject(CanvasName);
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, localY, 0f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;

            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(124f, 18f);

            // Backdrop gelap kontras tinggi (#0F1412)
            GameObject bgGo = CreateStretchUi(canvasGo.transform, "Background", new Color(0.059f, 0.078f, 0.071f, 0.92f));
            Outline border = bgGo.AddComponent<Outline>();
            border.effectColor = new Color(0.29f, 0.36f, 0.31f, 0.9f);
            border.effectDistance = new Vector2(1.5f, -1.5f);

            // Slider non-interaktif (dalam area padding 3px)
            GameObject sliderGo = new GameObject("Slider_HP");
            sliderGo.transform.SetParent(canvasGo.transform, false);
            RectTransform sliderRt = sliderGo.AddComponent<RectTransform>();
            sliderRt.anchorMin = Vector2.zero;
            sliderRt.anchorMax = Vector2.one;
            sliderRt.offsetMin = new Vector2(3f, 3f);
            sliderRt.offsetMax = new Vector2(-3f, -3f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform areaRt = fillArea.AddComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = Vector2.zero;
            areaRt.offsetMax = Vector2.zero;

            GameObject fillGo = CreateStretchUi(fillArea.transform, "Fill", new Color(0.133f, 0.773f, 0.369f, 1f));

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.value = 100f;

            ZombieHealthBar bar = canvasGo.AddComponent<ZombieHealthBar>();
            SerializedObject soBar = new SerializedObject(bar);
            soBar.FindProperty("hpSlider").objectReferenceValue = slider;
            soBar.FindProperty("fillImage").objectReferenceValue = fillGo.GetComponent<Image>();
            soBar.ApplyModifiedPropertiesWithoutUndo();

            ZombieController controller = root.GetComponent<ZombieController>();
            if (controller != null)
            {
                SerializedObject soCtrl = new SerializedObject(controller);
                soCtrl.FindProperty("healthBar").objectReferenceValue = bar;
                soCtrl.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static GameObject CreateStretchUi(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static void PreviewAllThreeZombiesWithBars()
        {
            Scene scene = File.Exists(TestZombieScenePath)
                ? EditorSceneManager.OpenScene(TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name.StartsWith("Zombie")) Object.DestroyImmediate(go);
            }

            float[] xPos = { -1.6f, 0f, 1.6f };
            GameObject selectedBar = null;

            for (int i = 0; i < Specs.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Specs[i].Path);
                if (prefab == null) continue;

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = "Preview_" + prefab.name;
                inst.transform.position = new Vector3(xPos[i], 0f, 0f);
                inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                if (i == 0)
                {
                    Transform barTf = inst.transform.Find(CanvasName);
                    if (barTf != null) selectedBar = barTf.gameObject;
                }
            }

            if (selectedBar != null) Selection.activeGameObject = selectedBar;

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0f, 1.3f, 0f);
                sv.rotation = Quaternion.Euler(10f, 180f, 0f);
                sv.size = 2.9f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestZombieScenePath);
        }
    }
}
