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
    /// Wizard untuk membuat Prefab ZombieTentara (1.90m, Armor, Baton di RightHand, RiotShield di LeftLowerArm),
    /// aset Zombie_Tentara.asset (HP 125, Speed 2.3, Damage 20, Score 250 sesuai PRD),
    /// serta menyeimbangkan rasio Wave 1-10 (Tentara muncul mulai Wave 3+).
    /// </summary>
    public static class ZombieTentaraSetupWizard
    {
        public const string TentaraPrefabPath = "Assets/Prefabs/Zombies/ZombieTentara.prefab";
        public const string TentaraDataPath = "Assets/Data/Zombies/Zombie_Tentara.asset";
        private const float TargetTentaraHeight = 1.90f;

        [MenuItem("+62 Apocalypse/Zombie Tentara/2. Buat Prefab ZombieTentara + Baton + Shield & Seimbangkan Wave", false, 112)]
        public static void Step2_CreatePrefabAndBalanceWaves()
        {
            if (!Directory.Exists("Assets/Prefabs/Zombies")) Directory.CreateDirectory("Assets/Prefabs/Zombies");
            if (!Directory.Exists("Assets/Data/Zombies")) Directory.CreateDirectory("Assets/Data/Zombies");

            GameObject tentaraPrefab = CreateOrUpdateTentaraPrefab();
            ZombieDataSO tentaraData = CreateOrUpdateTentaraDataAsset(tentaraPrefab);
            LinkDataToPrefab(tentaraData);
            RebalanceWave1To10PerPrd(tentaraData);

            Scene scene = File.Exists(ZombieTentaraRigWizard.TestZombieScenePath)
                ? EditorSceneManager.OpenScene(ZombieTentaraRigWizard.TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ClearPreviews();
            GameObject runPrev = SpawnSampledPose(tentaraPrefab, "Preview_Tentara_Run", new Vector3(-0.85f, 0f, 0f), ZombieTentaraRigWizard.RunFbxPath, 0.25f, 165f);
            SpawnSampledPose(tentaraPrefab, "Preview_Tentara_Attack", new Vector3(0.85f, 0f, 0f), ZombieTentaraRigWizard.AttackFbxPath, 0.55f, 165f);

            WaveDataSO wave3 = AssetDatabase.LoadAssetAtPath<WaveDataSO>(ZombiePrefabWizard.WavesFolder + "/Wave_03.asset");
            Selection.activeObject = wave3 != null ? (Object)wave3 : runPrev;
            FocusSceneView(new Vector3(0f, 1.0f, 0f), Quaternion.Euler(14f, 175f, 0f), 2.5f);
            EditorSceneManager.SaveScene(scene, ZombieTentaraRigWizard.TestZombieScenePath);
            Debug.Log("[+62 Apocalypse] ZombieTentara Langkah 2 selesai: Prefab + Baton + RiotShield & Wave 1-10 seimbang.");
        }

        private static GameObject CreateOrUpdateTentaraPrefab()
        {
            GameObject root = new GameObject("ZombieTentara");
            root.tag = "Zombie";

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 95f;
            rb.drag = 0f;
            rb.angularDrag = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, TargetTentaraHeight * 0.5f, 0f);
            col.radius = 0.40f;
            col.height = TargetTentaraHeight;

            GameObject baseFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieTentaraRigWizard.RunFbxPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(baseFbx, root.transform);
            model.name = "Model_ZombieTentara";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            StripExtraComponents(model);
            NormalizeModelHeightAndGround(model, TargetTentaraHeight);

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieTentaraRigWizard.ControllerPath);
            anim.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(ZombieTentaraRigWizard.RunFbxPath);
            anim.applyRootMotion = false;

            Transform rightHand = FindDeepChild(model.transform, "RightHand");
            Transform leftForearm = FindDeepChild(model.transform, "LeftLowerArm") ?? FindDeepChild(model.transform, "LeftHand");

            AttachBatonToRightHand(root.transform, rightHand != null ? rightHand : model.transform);
            AttachRiotShieldToLeftArm(root.transform, leftForearm != null ? leftForearm : model.transform);

            ZombieController controller = root.AddComponent<ZombieController>();
            SerializedObject soCtrl = new SerializedObject(controller);
            soCtrl.FindProperty("animator").objectReferenceValue = anim;
            soCtrl.FindProperty("deathDestroyDelay").floatValue = 3.2f;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TentaraPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AttachBatonToRightHand(Transform zombieRoot, Transform rightHand)
        {
            GameObject batonFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieTentaraRigWizard.BatonFbxPath);
            if (batonFbx == null) return;

            GameObject baton = (GameObject)PrefabUtility.InstantiatePrefab(batonFbx, rightHand);
            baton.name = "Weapon_Baton";
            StripExtraComponents(baton);

            // Grip berada di -Y bawah, ujung baton memanjang ke +Y atas
            Vector3 desiredBatonUp = new Vector3(0.05f, 0.65f, 0.76f).normalized;
            Vector3 handRight = zombieRoot.TransformDirection(Vector3.right);
            Vector3 batonFwd = Vector3.Cross(handRight, desiredBatonUp).normalized;
            if (batonFwd.sqrMagnitude < 0.001f) batonFwd = zombieRoot.forward;

            Quaternion desiredWorldRot = Quaternion.LookRotation(batonFwd, desiredBatonUp);
            baton.transform.localRotation = Quaternion.Inverse(rightHand.rotation) * desiredWorldRot;
            baton.transform.localScale = Vector3.one * 0.95f;
            baton.transform.position = rightHand.position + desiredBatonUp * 0.05f;
        }

        private static void AttachRiotShieldToLeftArm(Transform zombieRoot, Transform leftArm)
        {
            GameObject shieldFbx = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieTentaraRigWizard.ShieldFbxPath);
            if (shieldFbx == null) return;

            GameObject shield = (GameObject)PrefabUtility.InstantiatePrefab(shieldFbx, leftArm);
            shield.name = "Equipment_RiotShield";
            StripExtraComponents(shield);

            // Pasang tegak menghadap depan-kiri melindungi lengan kiri & torso
            Vector3 shieldFacing = new Vector3(-0.30f, 0.05f, 0.95f).normalized;
            Quaternion desiredWorldRot = Quaternion.LookRotation(shieldFacing, Vector3.up);
            shield.transform.localRotation = Quaternion.Inverse(leftArm.rotation) * desiredWorldRot;
            shield.transform.localScale = Vector3.one * 0.95f;
            shield.transform.position = leftArm.position + shieldFacing * 0.20f + Vector3.down * 0.10f;
        }

        private static ZombieDataSO CreateOrUpdateTentaraDataAsset(GameObject prefab)
        {
            ZombieDataSO data = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(TentaraDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ZombieDataSO>();
                AssetDatabase.CreateAsset(data, TentaraDataPath);
            }

            // Sesuai FR-05 PRD (kalibrasi playtest §8): HP paling tebal (250 = 10 hit), Speed 2.3 (lambat), Damage 20 (besar), Score 250
            data.Configure("tentara", "Zombie Tentara", 250, 2.3f, 20, 1.95f, 1.60f, 0.48f, 250, false, prefab);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void LinkDataToPrefab(ZombieDataSO tentaraData)
        {
            if (tentaraData == null) return;
            GameObject instance = PrefabUtility.LoadPrefabContents(TentaraPrefabPath);
            ZombieController ctrl = instance.GetComponent<ZombieController>();
            if (ctrl != null)
            {
                SerializedObject so = new SerializedObject(ctrl);
                so.FindProperty("zombieData").objectReferenceValue = tentaraData;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(instance, TentaraPrefabPath);
            PrefabUtility.UnloadPrefabContents(instance);
        }

        private static void RebalanceWave1To10PerPrd(ZombieDataSO tentaraData)
        {
            ZombieDataSO petaniData = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(ZombiePrefabWizard.ZombieDataPath);
            ZombieDataSO wargaData = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(ZombieWargaSetupWizard.WargaDataPath);

            // PRD §9.B: W1-2 didominasi Petani & Warga (5-6), Tentara Berarmor mulai Wave 3+, W10 ~20-25 total
            int[] petaniCounts  = { 3, 3, 3, 4, 5, 5, 6, 7, 8, 9 };
            int[] wargaCounts   = { 2, 3, 4, 4, 5, 6, 7, 7, 8, 9 };
            int[] tentaraCounts = { 0, 0, 1, 2, 2, 3, 3, 4, 5, 6 };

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
                if (petaniData != null && petaniCounts[i] > 0) entries.Add(new WaveEntry { zombieData = petaniData, count = petaniCounts[i] });
                if (wargaData != null && wargaCounts[i] > 0) entries.Add(new WaveEntry { zombieData = wargaData, count = wargaCounts[i] });
                if (tentaraData != null && tentaraCounts[i] > 0) entries.Add(new WaveEntry { zombieData = tentaraData, count = tentaraCounts[i] });

                float interval = Mathf.Max(0.70f, 1.55f - w * 0.08f);
                wave.Configure(w, interval, entries, w == 5 || w == 8);
                EditorUtility.SetDirty(wave);
            }

            AssetDatabase.SaveAssets();
        }

        private static void StripExtraComponents(GameObject root)
        {
            foreach (Camera c in root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (AudioListener a in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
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

        private static GameObject SpawnSampledPose(GameObject prefab, string objName, Vector3 pos, string clipFbxPath, float sampleTime, float yaw)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = objName;
            instance.transform.position = pos;
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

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
                if (go.name.StartsWith("Preview_") || go.name == "ZombieTentara") Object.DestroyImmediate(go);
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
