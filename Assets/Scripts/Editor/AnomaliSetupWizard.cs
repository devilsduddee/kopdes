using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard lengkap untuk Easter Egg AnomaliPantjoro: memasang tekstur TabungGas_label.png,
    /// menyetel Rig Generic & AnomaliPantjoroAnimator.controller, menormalkan tinggi 1.78m,
    /// memasang TabungGas tepat di pelukan dada, serta mengintegrasikan ke Wave 5 & 8 Game.unity.
    /// </summary>
    public static class AnomaliSetupWizard
    {
        public const string ArtFolder = "Assets/Art/Characters/AnomaliPantjoro";
        public const string RunFbxPath = ArtFolder + "/AnomaliPantjoro_Run.fbx";
        public const string DeathFbxPath = ArtFolder + "/AnomaliPantjoro_Death.fbx";
        public const string GasFbxPath = ArtFolder + "/TabungGas.fbx";
        public const string GasLabelTexPath = ArtFolder + "/TabungGas_label.png";
        public const string GasLabelMatPath = ArtFolder + "/Mat_GasLabel.mat";
        public const string ControllerPath = "Assets/Art/Animations/AnomaliPantjoroAnimator.controller";

        public const string PrefabPath = "Assets/Prefabs/Zombies/AnomaliPantjoro.prefab";
        public const string DataPath = "Assets/Data/Zombies/Zombie_EasterEgg.asset";
        private const string TestZombieScenePath = "Assets/Scenes/Sandbox/TestZombie.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const float TargetHeight = 1.78f;

        [MenuItem("+62 Apocalypse/Easter Egg Anomali/1. Bangun Prefab AnomaliPantjoro + Tabung Gas", false, 141)]
        public static void Step1_BuildAnomaliRigPrefabAndData()
        {
            ConfigureGasMaterialAndFbx();
            ConfigureRigFbx(RunFbxPath, "Anomali_Run", true, null);
            Avatar masterAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(RunFbxPath);
            ConfigureRigFbx(DeathFbxPath, "Anomali_Death", false, masterAvatar);

            AnimatorController controller = BuildAnimatorController();

            if (!Directory.Exists("Assets/Prefabs/Zombies")) Directory.CreateDirectory("Assets/Prefabs/Zombies");
            if (!Directory.Exists("Assets/Data/Zombies")) Directory.CreateDirectory("Assets/Data/Zombies");

            GameObject prefab = CreateOrUpdateAnomaliPrefab(controller, masterAvatar);
            ZombieDataSO data = CreateOrUpdateEasterEggData(prefab);
            LinkDataToPrefab(data);

            PreviewAnomaliInSandbox(prefab);
            Debug.Log("[+62 Apocalypse] AnomaliPantjoro (1.78m + TabungGas + Exploder) siap.");
        }

        [MenuItem("+62 Apocalypse/Easter Egg Anomali/2. Integrasikan ke Wave 1-10 Game.unity", false, 142)]
        public static void Step2_WireWaveManagerEasterEgg()
        {
            for (int w = 1; w <= 10; w++)
            {
                string wavePath = $"Assets/Data/Waves/Wave_{w:D2}.asset";
                WaveDataSO wave = AssetDatabase.LoadAssetAtPath<WaveDataSO>(wavePath);
                if (wave == null) continue;
                SerializedObject soWave = new SerializedObject(wave);
                soWave.FindProperty("spawnEasterEgg").boolValue = true;
                soWave.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(wave);
            }
            AssetDatabase.SaveAssets();

            if (!File.Exists(GameScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            WaveManager wm = Object.FindObjectOfType<WaveManager>();
            ZombieDataSO easterData = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(DataPath);
            if (wm != null && easterData != null)
            {
                SerializedObject so = new SerializedObject(wm);
                so.FindProperty("easterEggData").objectReferenceValue = easterData;
                so.ApplyModifiedPropertiesWithoutUndo();
                Selection.activeGameObject = wm.gameObject;
            }

            EditorSceneManager.SaveScene(scene, GameScenePath);
            Debug.Log("[+62 Apocalypse] Pure AnomaliPantjoro terhubung ke WaveManager untuk seluruh Wave 1-10.");
        }

        private static void ConfigureGasMaterialAndFbx()
        {
            TextureImporter texImp = AssetImporter.GetAtPath(GasLabelTexPath) as TextureImporter;
            if (texImp != null)
            {
                texImp.filterMode = FilterMode.Point;
                texImp.wrapMode = TextureWrapMode.Clamp;
                texImp.textureCompression = TextureImporterCompression.Uncompressed;
                texImp.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GasLabelTexPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(GasLabelMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, GasLabelMatPath);
            }
            mat.color = Color.white;
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", 0.25f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            ModelImporter gasImp = AssetImporter.GetAtPath(GasFbxPath) as ModelImporter;
            if (gasImp != null)
            {
                gasImp.importCameras = false;
                gasImp.importLights = false;
                gasImp.importAnimation = false;
                gasImp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_GasLabel"), mat);
                gasImp.SaveAndReimport();
            }
        }

        private static void ConfigureRigFbx(string fbxPath, string clipName, bool loop, Avatar copyFrom)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = copyFrom == null ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.CopyFromOther;
            if (copyFrom != null) importer.sourceAvatar = copyFrom;

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].name = i == 0 ? clipName : clipName + "_" + i;
                    clips[i].loopTime = loop;
                }
                importer.clipAnimations = clips;
            }
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimatorController()
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);

            AnimationClip runClip = LoadClip(RunFbxPath);
            AnimationClip deathClip = LoadClip(DeathFbxPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("isDead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState runState = sm.AddState("Run", new Vector3(260f, 80f, 0f));
            runState.motion = runClip;
            runState.speed = 1.4f;
            sm.defaultState = runState;

            AnimatorState deathState = sm.AddState("Death", new Vector3(520f, 80f, 0f));
            deathState.motion = deathClip;

            AnimatorStateTransition anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.06f;
            anyToDeath.canTransitionToSelf = false;
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static GameObject CreateOrUpdateAnomaliPrefab(AnimatorController controller, Avatar avatar)
        {
            GameObject root = new GameObject("AnomaliPantjoro");
            root.tag = "Zombie";

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 55f;
            rb.angularDrag = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, TargetHeight * 0.5f, 0f);
            col.radius = 0.36f;
            col.height = TargetHeight;

            GameObject runFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RunFbxPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(runFbx, root.transform);
            model.name = "Model_AnomaliPantjoro";
            StripExtras(model);

            NormalizeModelHeight(model, TargetHeight);

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.avatar = avatar;
            anim.applyRootMotion = false;

            AnimationClip runClip = LoadClip(RunFbxPath);
            if (runClip != null) runClip.SampleAnimation(anim.gameObject, 0.05f);

            AttachTabungGasToChest(root.transform, model.transform);
            ZombieHealthBar bar = AttachOverheadHealthBar(root.transform, 2.08f);

            ZombieController ctrl = root.AddComponent<ZombieController>();
            SerializedObject soCtrl = new SerializedObject(ctrl);
            soCtrl.FindProperty("animator").objectReferenceValue = anim;
            soCtrl.FindProperty("healthBar").objectReferenceValue = bar;
            soCtrl.FindProperty("deathDestroyDelay").floatValue = 1.75f;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AttachTabungGasToChest(Transform zombieRoot, Transform model)
        {
            GameObject gasFbx = AssetDatabase.LoadAssetAtPath<GameObject>(GasFbxPath);
            if (gasFbx == null) return;

            Transform handL = FindDeepChild(model, "Hand.L");
            Transform handR = FindDeepChild(model, "Hand.R");
            Transform chestBone = FindBoneContaining(model, "Chest")
                ?? FindBoneContaining(model, "Spine.002")
                ?? FindBoneContaining(model, "Spine.001")
                ?? FindBoneContaining(model, "Spine")
                ?? FindBoneContaining(model, "Torso")
                ?? ResolveTorsoFromHand(handR, model);

            Vector3 handsMid = (handL != null && handR != null)
                ? 0.5f * (handL.position + handR.position)
                : new Vector3(0f, 1.15f, -0.22f);

            // Angkat tabung gas tepat ke pelukan lengan depan dada (y ~ 1.00m - 1.44m)
            const float gasScale = 1.05f;
            const float handleOffsetY = 0.22f * gasScale;
            Vector3 toChest = chestBone.position - handsMid;
            toChest.y = 0f;
            Vector3 inwardDir = toChest.sqrMagnitude > 0.0001f ? toChest.normalized : zombieRoot.forward;

            GameObject gas = (GameObject)PrefabUtility.InstantiatePrefab(gasFbx);
            gas.name = "Prop_TabungGas3kg";
            StripExtras(gas);
            gas.transform.localScale = Vector3.one * gasScale;
            gas.transform.position = handsMid + Vector3.down * handleOffsetY + inwardDir * 0.06f;
            gas.transform.rotation = Quaternion.LookRotation(-inwardDir, Vector3.up) * Quaternion.Euler(12f, 0f, 0f);
            gas.transform.SetParent(chestBone, true);

            Debug.Log($"[+62 Apocalypse] TabungGas attached to bone='{chestBone.name}', handsMid={handsMid}, chestPos={chestBone.position}, gasPos={gas.transform.position}");
        }

        private static ZombieHealthBar AttachOverheadHealthBar(Transform parent, float localY)
        {
            GameObject canvasGo = new GameObject("Overhead_HP_Canvas");
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = new Vector3(0f, localY, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(124f, 18f);

            GameObject bg = MakeFillImage(canvasGo.transform, "Background", new Color(0.059f, 0.078f, 0.071f, 0.92f));
            Outline ol = bg.AddComponent<Outline>();
            ol.effectColor = new Color(0.92f, 0.70f, 0.03f, 0.95f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject sliderGo = new GameObject("Slider_HP");
            sliderGo.transform.SetParent(canvasGo.transform, false);
            RectTransform srt = sliderGo.AddComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(3f, 3f);
            srt.offsetMax = new Vector2(-3f, -3f);

            GameObject area = new GameObject("Fill Area");
            area.transform.SetParent(sliderGo.transform, false);
            RectTransform art = area.AddComponent<RectTransform>();
            art.anchorMin = Vector2.zero;
            art.anchorMax = Vector2.one;
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;

            GameObject fillGo = MakeFillImage(area.transform, "Fill", new Color(0.133f, 0.773f, 0.369f, 1f));
            Slider slider = sliderGo.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 50f;
            slider.value = 50f;

            ZombieHealthBar bar = canvasGo.AddComponent<ZombieHealthBar>();
            SerializedObject so = new SerializedObject(bar);
            so.FindProperty("hpSlider").objectReferenceValue = slider;
            so.FindProperty("fillImage").objectReferenceValue = fillGo.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return bar;
        }

        private static GameObject MakeFillImage(Transform parent, string name, Color color)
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

        private static ZombieDataSO CreateOrUpdateEasterEggData(GameObject prefab)
        {
            ZombieDataSO data = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ZombieDataSO>();
                AssetDatabase.CreateAsset(data, DataPath);
            }

            // FR-06: Pure Anomali - lari sangat cepat (10.0 m/s), kebal tembakan (isInvulnerable), meledak damage 1 HP
            data.Configure("easter_egg", "Anomali Pantjoro (Pure Anomali)", 50, 10.0f, 1, 2.0f, 1.0f, 0.1f, 0, true, prefab, true);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void LinkDataToPrefab(ZombieDataSO data)
        {
            GameObject inst = PrefabUtility.LoadPrefabContents(PrefabPath);
            ZombieController ctrl = inst.GetComponent<ZombieController>();
            if (ctrl != null)
            {
                SerializedObject so = new SerializedObject(ctrl);
                so.FindProperty("zombieData").objectReferenceValue = data;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
            PrefabUtility.UnloadPrefabContents(inst);
        }

        private static void PreviewAnomaliInSandbox(GameObject prefab)
        {
            Scene scene = File.Exists(TestZombieScenePath)
                ? EditorSceneManager.OpenScene(TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name.StartsWith("Anomali")) Object.DestroyImmediate(go);
            }

            GameObject runPrev = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            runPrev.name = "Preview_Anomali_RunGas";
            runPrev.transform.position = new Vector3(-0.70f, 0f, 0f);
            runPrev.transform.rotation = Quaternion.Euler(0f, 20f, 0f);

            GameObject sidePrev = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            sidePrev.name = "Preview_Anomali_Side";
            sidePrev.transform.position = new Vector3(0.70f, 0f, 0f);
            sidePrev.transform.rotation = Quaternion.Euler(0f, 110f, 0f);

            Selection.activeGameObject = runPrev;
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0f, 0.95f, 0f);
                sv.rotation = Quaternion.Euler(12f, 180f, 0f);
                sv.size = 2.0f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestZombieScenePath);
        }

        private static void NormalizeModelHeight(GameObject model, float targetHeight)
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

        private static void StripExtras(GameObject root)
        {
            foreach (Camera c in root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (AudioListener a in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        }

        private static AnimationClip LoadClip(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            }
            return null;
        }

        private static Transform ResolveTorsoFromHand(Transform hand, Transform modelRoot)
        {
            if (hand == null) return modelRoot;
            Transform cur = hand;
            for (int i = 0; i < 4 && cur.parent != null && cur.parent != modelRoot; i++)
            {
                cur = cur.parent;
            }
            return cur != null ? cur : modelRoot;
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

        private static Transform FindBoneContaining(Transform parent, string token)
        {
            if (parent.name.Contains(token)) return parent;
            foreach (Transform child in parent)
            {
                Transform found = FindBoneContaining(child, token);
                if (found != null) return found;
            }
            return null;
        }
    }
}
