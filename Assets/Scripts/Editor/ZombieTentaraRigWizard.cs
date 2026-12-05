using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menyiapkan 5 tekstur ZombieTentara (Armor, Camo, Backplate TNI AD, Skin, Shield),
    /// Rig Humanoid Mixamo, dan ZombieTentaraAnimator.controller (isMoving, Attack, isDead, Death).
    /// </summary>
    public static class ZombieTentaraRigWizard
    {
        public const string TentaraArtFolder = "Assets/Art/Characters/ZombieTentara";
        public const string AnimFolder = "Assets/Art/Animations";
        public const string RunFbxPath = TentaraArtFolder + "/ZombieTentara_Run.fbx";
        public const string AttackFbxPath = TentaraArtFolder + "/ZombieTentara_Attack.fbx";
        public const string DeathFbxPath = TentaraArtFolder + "/ZombieTentara_Death.fbx";
        public const string BatonFbxPath = TentaraArtFolder + "/ZombieTentara_Baton.fbx";
        public const string ShieldFbxPath = TentaraArtFolder + "/ZombieTentara_RiotShield.fbx";
        public const string ControllerPath = AnimFolder + "/ZombieTentaraAnimator.controller";
        public const string TestZombieScenePath = "Assets/Scenes/Sandbox/TestZombie.unity";

        private struct MaterialMap
        {
            public string SlotName;
            public string TexFile;
            public string MatFile;

            public MaterialMap(string slotName, string texFile, string matFile)
            {
                SlotName = slotName;
                TexFile = texFile;
                MatFile = matFile;
            }
        }

        private static readonly MaterialMap[] CharacterMaps =
        {
            new MaterialMap("Mat_ZombieSkin", "ZombieTentara_skin.png", "Mat_TentaraSkin.mat"),
            new MaterialMap("Mat_RiotArmor", "ZombieTentara_Armor.png", "Mat_TentaraArmor.mat"),
            new MaterialMap("Mat_Camo", "ZombieTentara_camo.png", "Mat_TentaraCamo.mat"),
            new MaterialMap("Mat_BackplateTNI", "ZombieTentara_backplate_tniad.png", "Mat_TentaraBackplate.mat")
        };

        [MenuItem("+62 Apocalypse/Zombie Tentara/1. Pasang Tekstur, Rig Humanoid & Animator", false, 111)]
        public static void Step1_SetupTexturesRigAndAnimator()
        {
            Material[] charMats = new Material[CharacterMaps.Length];
            for (int i = 0; i < CharacterMaps.Length; i++)
            {
                charMats[i] = EnsurePixelMaterial(
                    TentaraArtFolder + "/" + CharacterMaps[i].TexFile,
                    TentaraArtFolder + "/" + CharacterMaps[i].MatFile);
            }

            ConfigureCharacterFbx(RunFbxPath, "ZombieTentara_Run", true, null, charMats);
            Avatar masterAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(RunFbxPath);

            ConfigureCharacterFbx(AttackFbxPath, "ZombieTentara_Attack", false, masterAvatar, charMats);
            ConfigureCharacterFbx(DeathFbxPath, "ZombieTentara_Death", false, masterAvatar, charMats);
            ConfigureEquipmentFbx();

            AnimatorController controller = BuildAnimatorController();

            Scene scene = File.Exists(TestZombieScenePath)
                ? EditorSceneManager.OpenScene(TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name == "ZombieTentara") Object.DestroyImmediate(go);
            }

            GameObject runFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RunFbxPath);
            if (runFbx != null)
            {
                GameObject frontPrev = (GameObject)PrefabUtility.InstantiatePrefab(runFbx);
                frontPrev.name = "Preview_Tentara_Front";
                frontPrev.transform.position = new Vector3(-0.6f, 0f, 0f);
                frontPrev.transform.rotation = Quaternion.Euler(0f, 165f, 0f);

                GameObject backPrev = (GameObject)PrefabUtility.InstantiatePrefab(runFbx);
                backPrev.name = "Preview_Tentara_Back";
                backPrev.transform.position = new Vector3(0.6f, 0f, 0f);
                backPrev.transform.rotation = Quaternion.Euler(0f, -15f, 0f);
            }

            Selection.activeObject = controller;
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0f, 1.0f, 0f);
                sv.rotation = Quaternion.Euler(14f, 180f, 0f);
                sv.size = 2.6f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestZombieScenePath);
            Debug.Log("[+62 Apocalypse] ZombieTentara Langkah 1 selesai: 5 tekstur, Humanoid rig & ZombieTentaraAnimator.controller siap.");
        }

        private static AnimatorController BuildAnimatorController()
        {
            if (!Directory.Exists(AnimFolder)) Directory.CreateDirectory(AnimFolder);

            AnimationClip runClip = LoadClipFromFbx(RunFbxPath);
            AnimationClip attackClip = LoadClipFromFbx(AttackFbxPath);
            AnimationClip deathClip = LoadClipFromFbx(DeathFbxPath);

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("isDead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle", new Vector3(260f, 40f, 0f));
            idleState.motion = runClip;
            idleState.speed = 0.20f;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run", new Vector3(260f, 180f, 0f));
            runState.motion = runClip;
            runState.speed = 0.90f;

            AnimatorState attackState = sm.AddState("Attack", new Vector3(540f, 40f, 0f));
            attackState.motion = attackClip;
            attackState.speed = 1.05f;

            AnimatorState deathState = sm.AddState("Death", new Vector3(540f, 180f, 0f));
            deathState.motion = deathClip;

            AddTransition(idleState, runState, false, 0f, 0.10f, true, false);
            AddTransition(runState, idleState, false, 0f, 0.12f, false, false);

            AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.06f;
            anyToAttack.canTransitionToSelf = false;
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToAttack.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");

            AnimatorStateTransition anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.08f;
            anyToDeath.canTransitionToSelf = false;
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");

            AddTransition(attackState, runState, true, 0.88f, 0.10f, true, false);
            AddTransition(attackState, idleState, true, 0.88f, 0.10f, false, false);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, bool exitTime, float exitAt, float dur, bool movingVal, bool deadVal)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = exitTime;
            if (exitTime) t.exitTime = exitAt;
            t.duration = dur;
            t.AddCondition(movingVal ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "isMoving");
            t.AddCondition(deadVal ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "isDead");
        }

        private static Material EnsurePixelMaterial(string texPath, string matPath, float gloss = 0.12f)
        {
            TextureImporter texImp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (texImp != null)
            {
                texImp.filterMode = FilterMode.Point;
                texImp.wrapMode = TextureWrapMode.Repeat;
                texImp.textureCompression = TextureImporterCompression.Uncompressed;
                texImp.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.color = Color.white;
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", gloss);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void ConfigureCharacterFbx(string fbxPath, string clipName, bool loop, Avatar copyFrom, Material[] mats)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = copyFrom == null ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.CopyFromOther;
            if (copyFrom != null) importer.sourceAvatar = copyFrom;

            for (int i = 0; i < CharacterMaps.Length && i < mats.Length; i++)
            {
                if (mats[i] != null)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), CharacterMaps[i].SlotName), mats[i]);
                }
            }

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].name = i == 0 ? clipName : clipName + "_" + i;
                    clips[i].loopTime = loop;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = true;
                }
                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();
        }

        private static void ConfigureEquipmentFbx()
        {
            ModelImporter batonImp = AssetImporter.GetAtPath(BatonFbxPath) as ModelImporter;
            if (batonImp != null)
            {
                batonImp.importCameras = false;
                batonImp.importLights = false;
                batonImp.importAnimation = false;
                batonImp.SaveAndReimport();
            }

            Material shieldMat = EnsurePixelMaterial(
                TentaraArtFolder + "/ZombieTentara_Shield.png",
                TentaraArtFolder + "/Mat_TentaraShield.mat",
                0.35f);

            ModelImporter shieldImp = AssetImporter.GetAtPath(ShieldFbxPath) as ModelImporter;
            if (shieldImp != null)
            {
                shieldImp.importCameras = false;
                shieldImp.importLights = false;
                shieldImp.importAnimation = false;
                if (shieldMat != null)
                {
                    shieldImp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_ShieldBody"), shieldMat);
                }
                shieldImp.SaveAndReimport();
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
    }
}
