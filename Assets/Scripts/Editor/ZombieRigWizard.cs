using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menyiapkan material tekstur baju/topi/celana/kulit ZombiePetani, Rig Humanoid Mixamo,
    /// serta ZombiePetaniAnimator.controller (isMoving & Attack).
    /// </summary>
    public static class ZombieRigWizard
    {
        public const string ZombieArtFolder = "Assets/Art/Characters/ZombiePetani";
        public const string AnimFolder = "Assets/Art/Animations";
        public const string IdleFbxPath = ZombieArtFolder + "/ZombiePetani_Idle.fbx";
        public const string RunFbxPath = ZombieArtFolder + "/ZombiePetani_Run.fbx";
        public const string AttackFbxPath = ZombieArtFolder + "/ZombiePetani_Attack.fbx";
        public const string DeathFbxPath = ZombieArtFolder + "/ZombiePetani_Death.fbx";
        public const string EgrekFbxPath = ZombieArtFolder + "/ZombiePetani_Egrek.fbx";
        public const string ControllerPath = AnimFolder + "/ZombiePetaniAnimator.controller";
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

        private static readonly MaterialMap[] TextureMaps =
        {
            new MaterialMap("Mat_ZombieSkin", "ZombiePetani_skin.png", "Mat_ZombieSkin.mat"),
            new MaterialMap("Mat_Shirt", "ZombiePetani_shirt.png", "Mat_ZombieShirt.mat"),
            new MaterialMap("Mat_Pants", "ZombiePetani_pants.png", "Mat_ZombiePants.mat"),
            new MaterialMap("Mat_Hat", "ZombiePetani_hat.png", "Mat_ZombieHat.mat")
        };

        [MenuItem("+62 Apocalypse/Zombie Sandbox/1. Pasang Tekstur Baju & Rig Humanoid ZombiePetani", false, 91)]
        public static void Step1_SetupTexturesAndHumanoidRig()
        {
            Material[] mappedMats = new Material[TextureMaps.Length];
            for (int i = 0; i < TextureMaps.Length; i++)
            {
                mappedMats[i] = EnsurePixelMaterial(
                    ZombieArtFolder + "/" + TextureMaps[i].TexFile,
                    ZombieArtFolder + "/" + TextureMaps[i].MatFile);
            }

            ConfigureCharacterFbx(IdleFbxPath, "ZombiePetani_Idle", true, null, mappedMats);
            Avatar masterAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(IdleFbxPath);

            ConfigureCharacterFbx(RunFbxPath, "ZombiePetani_Run", true, masterAvatar, mappedMats);
            ConfigureCharacterFbx(AttackFbxPath, "ZombiePetani_Attack", false, masterAvatar, mappedMats);
            ConfigureCharacterFbx(DeathFbxPath, "ZombiePetani_Death", false, masterAvatar, mappedMats);
            CleanStaticWeaponFbx(EgrekFbxPath);

            Scene scene = File.Exists(TestZombieScenePath)
                ? EditorSceneManager.OpenScene(TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject oldPrev = GameObject.Find("Preview_ZombiePetani_Idle");
            if (oldPrev != null) Object.DestroyImmediate(oldPrev);

            GameObject idleFbx = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbxPath);
            if (idleFbx != null)
            {
                GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(idleFbx);
                preview.name = "Preview_ZombiePetani_Idle";
                preview.transform.position = Vector3.zero;
                LogRigAndRightHandInfo(preview);
                Selection.activeGameObject = preview;
            }

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0.3f, 0.95f, 0f);
                sv.rotation = Quaternion.Euler(14f, 155f, 0f);
                sv.size = 2.4f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestZombieScenePath);
            Debug.Log("[+62 Apocalypse] Zombie Langkah 1 selesai: Tekstur baju/topi/celana/kulit terpasang & FBX diset Humanoid.");
        }

        [MenuItem("+62 Apocalypse/Zombie Sandbox/2. Buat ZombiePetaniAnimator Controller", false, 92)]
        public static void Step2_CreateAnimatorController()
        {
            if (!Directory.Exists(AnimFolder)) Directory.CreateDirectory(AnimFolder);

            AnimationClip idleClip = LoadClipFromFbx(IdleFbxPath);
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
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run", new Vector3(260f, 180f, 0f));
            runState.motion = runClip;

            AnimatorState attackState = sm.AddState("Attack", new Vector3(540f, 40f, 0f));
            attackState.motion = attackClip;

            AnimatorState deathState = sm.AddState("Death", new Vector3(540f, 180f, 0f));
            deathState.motion = deathClip;

            AnimatorStateTransition idleToRun = idleState.AddTransition(runState);
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0.10f;
            idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "isMoving");
            idleToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");

            AnimatorStateTransition runToIdle = runState.AddTransition(idleState);
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0.12f;
            runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isMoving");
            runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");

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

            AnimatorStateTransition attackToRun = attackState.AddTransition(runState);
            attackToRun.hasExitTime = true;
            attackToRun.exitTime = 0.88f;
            attackToRun.duration = 0.10f;
            attackToRun.AddCondition(AnimatorConditionMode.If, 0f, "isMoving");
            attackToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");

            AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 0.88f;
            attackToIdle.duration = 0.10f;
            attackToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isMoving");
            attackToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Selection.activeObject = controller;
            Debug.Log("[+62 Apocalypse] Zombie Langkah 2 selesai: ZombiePetaniAnimator.controller dibuat (isMoving, Attack, isDead, Death).");
        }

        private static Material EnsurePixelMaterial(string texPath, string matPath)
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
            mat.SetFloat("_Glossiness", 0.08f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void ConfigureCharacterFbx(string fbxPath, string clipName, bool loop, Avatar copyFrom, Material[] mappedMats)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Human;

            if (copyFrom == null)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = copyFrom;
            }

            for (int i = 0; i < TextureMaps.Length && i < mappedMats.Length; i++)
            {
                if (mappedMats[i] != null)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), TextureMaps[i].SlotName), mappedMats[i]);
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

        private static void CleanStaticWeaponFbx(string fbxPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;
            if (!importer.importCameras && !importer.importLights && !importer.importAnimation) return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        private static void LogRigAndRightHandInfo(GameObject preview)
        {
            Transform rh = FindDeepChild(preview.transform, "RightHand");
            if (rh != null)
            {
                Debug.Log($"[+62 Apocalypse] Zombie RightHand pos={rh.position}, rot={rh.eulerAngles}, fwd={rh.forward}, up={rh.up}");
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
    }
}
