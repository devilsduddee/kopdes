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
    /// Wizard untuk membuat Prefab ZombiePetani (tinggi 1.82m, Egrek terpasang di RightHand,
    /// Rigidbody + CapsuleCollider, Tag Zombie) serta aset ScriptableObject ZombieDataSO & Wave 1-10.
    /// </summary>
    public static class ZombiePrefabWizard
    {
        public const string ZombiePrefabPath = "Assets/Prefabs/Zombies/ZombiePetani.prefab";
        public const string ZombieDataPath = "Assets/Data/Zombies/Zombie_Petani.asset";
        public const string WavesFolder = "Assets/Data/Waves";

        private const float TargetZombieHeight = 1.82f;

        [MenuItem("+62 Apocalypse/Zombie Sandbox/3. Buat Prefab ZombiePetani + Egrek & Wave Data", false, 93)]
        public static void Step3_CreateZombiePrefabAndData()
        {
            EnsureFolder("Assets/Prefabs/Zombies");
            EnsureFolder("Assets/Data/Zombies");
            EnsureFolder(WavesFolder);

            GameObject zombiePrefab = CreateOrUpdateZombiePrefab();
            ZombieDataSO petaniData = CreateOrUpdateZombieDataAsset(zombiePrefab);
            LinkDataToPrefab(zombiePrefab, petaniData);
            CreateWaveDataAssets(petaniData);

            Scene scene = File.Exists(ZombieRigWizard.TestZombieScenePath)
                ? EditorSceneManager.OpenScene(ZombieRigWizard.TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ClearZombiePreviews();

            GameObject runPreview = SpawnSampledPose(zombiePrefab, "Preview_Petani_Run", new Vector3(-1.5f, 0f, 0f), ZombieRigWizard.RunFbxPath, 0.35f);
            SpawnSampledPose(zombiePrefab, "Preview_Petani_AttackEgrek", new Vector3(0f, 0f, 0f), ZombieRigWizard.AttackFbxPath, 0.55f);
            SpawnSampledPose(zombiePrefab, "Preview_Petani_Death", new Vector3(1.6f, 0f, 0f), ZombieRigWizard.DeathFbxPath, 1.3f);

            Selection.activeGameObject = runPreview;
            FocusSceneView(new Vector3(0.05f, 0.9f, 0f), Quaternion.Euler(14f, 175f, 0f), 3.6f);
            EditorSceneManager.SaveScene(scene, ZombieRigWizard.TestZombieScenePath);
            Debug.Log("[+62 Apocalypse] Zombie Langkah 3 selesai: ZombiePetani.prefab (+Egrek +Run +Death) & Wave_01..10 dibuat.");
        }

        private static GameObject SpawnSampledPose(GameObject prefab, string objName, Vector3 pos, string clipFbxPath, float sampleRatioOrSec)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = objName;
            instance.transform.position = pos;
            instance.transform.rotation = Quaternion.Euler(0f, 165f, 0f);

            AnimationClip clip = LoadClipFromFbx(clipFbxPath);
            Animator anim = instance.GetComponentInChildren<Animator>();
            if (clip != null && anim != null)
            {
                float t = Mathf.Clamp(sampleRatioOrSec, 0.05f, Mathf.Max(0.05f, clip.length * 0.85f));
                clip.SampleAnimation(anim.gameObject, t);
            }
            return instance;
        }

        private static GameObject CreateOrUpdateZombiePrefab()
        {
            GameObject root = new GameObject("ZombiePetani");
            root.tag = "Zombie";

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.drag = 0f;
            rb.angularDrag = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, TargetZombieHeight * 0.5f, 0f);
            col.radius = 0.36f;
            col.height = TargetZombieHeight;

            GameObject idleFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieRigWizard.IdleFbxPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(idleFbx, root.transform);
            model.name = "Model_ZombiePetani";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            foreach (Camera c in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (AudioListener a in model.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);

            NormalizeModelHeightAndGround(model, TargetZombieHeight);

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieRigWizard.ControllerPath);
            anim.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(ZombieRigWizard.IdleFbxPath);
            anim.applyRootMotion = false;

            Transform rightHand = FindDeepChild(model.transform, "RightHand");
            AttachEgrekToRightHand(root.transform, rightHand != null ? rightHand : model.transform);

            ZombieController controller = root.AddComponent<ZombieController>();
            SerializedObject soCtrl = new SerializedObject(controller);
            soCtrl.FindProperty("animator").objectReferenceValue = anim;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void NormalizeModelHeightAndGround(GameObject model, float targetHeight)
        {
            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;

            Bounds b = CalculateBounds(rends);
            if (b.size.y > 0.1f)
            {
                float factor = targetHeight / b.size.y;
                model.transform.localScale = Vector3.one * factor;
            }

            Bounds scaled = CalculateBounds(rends);
            model.transform.localPosition += new Vector3(0f, -scaled.min.y, 0f);
        }

        private static Bounds CalculateBounds(Renderer[] rends)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static void AttachEgrekToRightHand(Transform zombieRoot, Transform rightHand)
        {
            GameObject egrekFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieRigWizard.EgrekFbxPath);
            if (egrekFbx == null) return;

            GameObject egrek = (GameObject)PrefabUtility.InstantiatePrefab(egrekFbx, rightHand);
            egrek.name = "Weapon_Egrek";

            foreach (Camera c in egrek.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in egrek.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (Collider col in egrek.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

            // Posisikan egrek dalam world space relatif badan zombie, lalu konversi ke local space RightHand
            Vector3 desiredPoleUp = new Vector3(0.08f, 0.72f, 0.69f).normalized;
            Vector3 bladeRight = zombieRoot.TransformDirection(Vector3.right);
            Vector3 weaponForward = Vector3.Cross(bladeRight, desiredPoleUp).normalized;
            if (weaponForward.sqrMagnitude < 0.001f) weaponForward = zombieRoot.forward;

            Quaternion desiredWorldRot = Quaternion.LookRotation(weaponForward, desiredPoleUp);
            egrek.transform.localRotation = Quaternion.Inverse(rightHand.rotation) * desiredWorldRot;
            egrek.transform.localScale = Vector3.one * 0.92f;

            // Geser sedikit ke belakang sepanjang gagang egrek agar genggaman pas di telapak tangan kanan
            Vector3 gripOffsetWorld = -desiredPoleUp * 0.18f;
            egrek.transform.position = rightHand.position + gripOffsetWorld;
        }

        private static ZombieDataSO CreateOrUpdateZombieDataAsset(GameObject zombiePrefab)
        {
            ZombieDataSO data = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(ZombieDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ZombieDataSO>();
                AssetDatabase.CreateAsset(data, ZombieDataPath);
            }

            data.Configure(
                "petani",
                "Zombie Petani",
                125,
                3.2f,
                10,
                1.85f,
                1.75f,
                0.55f,
                100,
                false,
                zombiePrefab);

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void LinkDataToPrefab(GameObject zombiePrefab, ZombieDataSO petaniData)
        {
            if (zombiePrefab == null || petaniData == null) return;

            GameObject instance = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);
            ZombieController ctrl = instance.GetComponent<ZombieController>();
            if (ctrl != null)
            {
                SerializedObject so = new SerializedObject(ctrl);
                so.FindProperty("zombieData").objectReferenceValue = petaniData;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(instance, ZombiePrefabPath);
            PrefabUtility.UnloadPrefabContents(instance);
        }

        private static void CreateWaveDataAssets(ZombieDataSO petaniData)
        {
            for (int w = 1; w <= 10; w++)
            {
                string path = $"{WavesFolder}/Wave_{w:D2}.asset";
                WaveDataSO wave = AssetDatabase.LoadAssetAtPath<WaveDataSO>(path);
                if (wave == null)
                {
                    wave = ScriptableObject.CreateInstance<WaveDataSO>();
                    AssetDatabase.CreateAsset(wave, path);
                }

                int count = 3 + w * 2; // Wave 1 = 5, Wave 2 = 7 ... Wave 10 = 23
                float interval = Mathf.Max(0.70f, 1.55f - w * 0.08f);
                bool easterEgg = (w == 5 || w == 8);

                List<WaveEntry> entries = new List<WaveEntry>
                {
                    new WaveEntry { zombieData = petaniData, count = count }
                };

                wave.Configure(w, interval, entries, easterEgg);
                EditorUtility.SetDirty(wave);
            }

            AssetDatabase.SaveAssets();
        }

        private static void ClearZombiePreviews()
        {
            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name == "ZombiePetani")
                {
                    Object.DestroyImmediate(go);
                }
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

        private static void EnsureFolder(string folder)
        {
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
            }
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
