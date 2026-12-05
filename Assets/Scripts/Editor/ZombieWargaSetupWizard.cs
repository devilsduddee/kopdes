using System.Collections.Generic;
using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membuat Prefab ZombieWarga (+ senjata Dodos menghadap depan),
    /// aset Zombie_Warga.asset, dan menyeimbangkan rasio spawn Wave 1-10 (Petani + Warga).
    /// </summary>
    public static class ZombieWargaSetupWizard
    {
        public const string WargaPrefabPath = "Assets/Prefabs/Zombies/ZombieWarga.prefab";
        public const string WargaDataPath = "Assets/Data/Zombies/Zombie_Warga.asset";
        private const float TargetWargaHeight = 1.78f;

        [MenuItem("+62 Apocalypse/Zombie Warga/2. Buat Prefab ZombieWarga + Dodos & Seimbangkan Wave", false, 102)]
        public static void Step2_CreatePrefabAndBalanceWaves()
        {
            if (!Directory.Exists("Assets/Prefabs/Zombies")) Directory.CreateDirectory("Assets/Prefabs/Zombies");
            if (!Directory.Exists("Assets/Data/Zombies")) Directory.CreateDirectory("Assets/Data/Zombies");

            GameObject wargaPrefab = CreateOrUpdateWargaPrefab();
            ZombieDataSO wargaData = CreateOrUpdateWargaDataAsset(wargaPrefab);
            LinkDataToPrefab(wargaData);
            RebalanceWave1To10WithWarga(wargaData);

            Scene scene = File.Exists(ZombieWargaRigWizard.TestZombieScenePath)
                ? EditorSceneManager.OpenScene(ZombieWargaRigWizard.TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ClearPreviews();
            GameObject runPrev = SpawnSampledPose(wargaPrefab, "Preview_Warga_Run", new Vector3(-0.75f, 0f, 0f), ZombieWargaRigWizard.RunFbxPath, 0.35f);
            SpawnSampledPose(wargaPrefab, "Preview_Warga_AttackDodos", new Vector3(0.75f, 0f, 0f), ZombieWargaRigWizard.AttackFbxPath, 0.9f);

            Selection.activeGameObject = runPrev;
            FocusSceneView(new Vector3(0f, 1.05f, 0f), Quaternion.Euler(14f, 170f, 0f), 2.3f);
            EditorSceneManager.SaveScene(scene, ZombieWargaRigWizard.TestZombieScenePath);
            Debug.Log("[+62 Apocalypse] ZombieWarga Langkah 2 selesai: Prefab + Dodos menghadap benar & rasio Wave 1-10 seimbang.");
        }

        private static GameObject CreateOrUpdateWargaPrefab()
        {
            GameObject root = new GameObject("ZombieWarga");
            root.tag = "Zombie";

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 60f;
            rb.drag = 0f;
            rb.angularDrag = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, TargetWargaHeight * 0.5f, 0f);
            col.radius = 0.34f;
            col.height = TargetWargaHeight;

            GameObject baseFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieWargaRigWizard.RunFbxPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(baseFbx, root.transform);
            model.name = "Model_ZombieWarga";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            foreach (Camera c in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (AudioListener a in model.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);

            NormalizeModelHeightAndGround(model, TargetWargaHeight);

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieWargaRigWizard.ControllerPath);
            anim.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(ZombieWargaRigWizard.RunFbxPath);
            anim.applyRootMotion = false;

            Transform rightHand = FindDeepChild(model.transform, "RightHand");
            AttachDodosToRightHand(root.transform, rightHand != null ? rightHand : model.transform);

            ZombieController controller = root.AddComponent<ZombieController>();
            SerializedObject soCtrl = new SerializedObject(controller);
            soCtrl.FindProperty("animator").objectReferenceValue = anim;
            soCtrl.FindProperty("deathDestroyDelay").floatValue = 2.6f;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WargaPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AttachDodosToRightHand(Transform zombieRoot, Transform rightHand)
        {
            GameObject dodosFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieWargaRigWizard.DodosFbxPath);
            if (dodosFbx == null) return;

            GameObject dodos = (GameObject)PrefabUtility.InstantiatePrefab(dodosFbx, rightHand);
            dodos.name = "Weapon_Dodos";

            foreach (Camera c in dodos.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in dodos.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (Collider col in dodos.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

            // Mata dodos berada di local -Y FBX, jadi local +Y harus dibalik berlawanan arah tuding (-desiredBladeDir)
            Vector3 desiredBladeDir = new Vector3(0.06f, 0.70f, 0.71f).normalized;
            Vector3 desiredPoleUp = -desiredBladeDir;
            Vector3 bladeRight = zombieRoot.TransformDirection(Vector3.right);
            Vector3 weaponFwd = Vector3.Cross(bladeRight, desiredPoleUp).normalized;
            if (weaponFwd.sqrMagnitude < 0.001f) weaponFwd = zombieRoot.forward;

            Quaternion desiredWorldRot = Quaternion.LookRotation(weaponFwd, desiredPoleUp);
            dodos.transform.localRotation = Quaternion.Inverse(rightHand.rotation) * desiredWorldRot;
            dodos.transform.localScale = Vector3.one * 0.90f;
            dodos.transform.position = rightHand.position + desiredBladeDir * 0.65f;
        }

        private static ZombieDataSO CreateOrUpdateWargaDataAsset(GameObject prefab)
        {
            ZombieDataSO data = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(WargaDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ZombieDataSO>();
                AssetDatabase.CreateAsset(data, WargaDataPath);
            }

            data.Configure("warga", "Zombie Warga", 25, 4.5f, 8, 1.80f, 1.40f, 0.48f, 100, false, prefab);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void LinkDataToPrefab(ZombieDataSO wargaData)
        {
            if (wargaData == null) return;
            GameObject instance = PrefabUtility.LoadPrefabContents(WargaPrefabPath);
            ZombieController ctrl = instance.GetComponent<ZombieController>();
            if (ctrl != null)
            {
                SerializedObject so = new SerializedObject(ctrl);
                so.FindProperty("zombieData").objectReferenceValue = wargaData;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(instance, WargaPrefabPath);
            PrefabUtility.UnloadPrefabContents(instance);
        }

        private static void RebalanceWave1To10WithWarga(ZombieDataSO wargaData)
        {
            ZombieDataSO petaniData = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(ZombiePrefabWizard.ZombieDataPath);
            int[] petaniCounts = { 3, 3, 4, 5, 6, 6, 7, 8, 9, 10 };
            int[] wargaCounts =  { 2, 3, 4, 4, 5, 6, 7, 8, 9, 10 };

            for (int i = 0; i < 10; i++)
            {
                int w = i + 1;
                string path = $"{ZombiePrefabWizard.WavesFolder}/Wave_{w:D2}.asset";
                WaveDataSO wave = AssetDatabase.LoadAssetAtPath<WaveDataSO>(path);
                if (wave == null)
                {
                    wave = ScriptableObject.CreateInstance<WaveDataSO>();
                    AssetDatabase.CreateAsset(wave, path);
                }

                List<WaveEntry> entries = new List<WaveEntry>();
                if (petaniData != null) entries.Add(new WaveEntry { zombieData = petaniData, count = petaniCounts[i] });
                if (wargaData != null) entries.Add(new WaveEntry { zombieData = wargaData, count = wargaCounts[i] });

                float interval = Mathf.Max(0.70f, 1.55f - w * 0.08f);
                wave.Configure(w, interval, entries, w == 5 || w == 8);
                EditorUtility.SetDirty(wave);
            }

            AssetDatabase.SaveAssets();
        }

        private static void NormalizeModelHeightAndGround(GameObject model, float targetHeight)
        {
            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            if (b.size.y > 0.1f) model.transform.localScale = Vector3.one * (targetHeight / b.size.y);

            Bounds scaled = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) scaled.Encapsulate(rends[i].bounds);
            model.transform.localPosition += new Vector3(0f, -scaled.min.y, 0f);
        }

        private static GameObject SpawnSampledPose(GameObject prefab, string objName, Vector3 pos, string clipFbxPath, float sampleTime)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = objName;
            instance.transform.position = pos;
            instance.transform.rotation = Quaternion.Euler(0f, 165f, 0f);

            AnimationClip clip = LoadClipFromFbx(clipFbxPath);
            Animator anim = instance.GetComponentInChildren<Animator>();
            if (clip != null && anim != null)
            {
                clip.SampleAnimation(anim.gameObject, Mathf.Clamp(sampleTime, 0.05f, Mathf.Max(0.05f, clip.length * 0.85f)));
            }
            return instance;
        }

        private static void ClearPreviews()
        {
            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name == "ZombieWarga") Object.DestroyImmediate(go);
            }
        }

        private static AnimationClip LoadClipFromFbx(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            }
            return null;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            foreach (Transform child in parent)
            {
                Transform found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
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
