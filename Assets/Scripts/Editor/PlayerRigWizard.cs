using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menyiapkan material seragam camo, Rig Humanoid Mixamo + Loop animasi,
    /// dan AnimatorController (isMoving & Attack) untuk Player.
    /// </summary>
    public static class PlayerRigWizard
    {
        public const string PlayerArtFolder = "Assets/Art/Characters/Player";
        public const string AnimFolder = "Assets/Art/Animations";
        public const string CamoTexPath = PlayerArtFolder + "/Player_camo.png";
        public const string CamoMatPath = PlayerArtFolder + "/Mat_PlayerCamo.mat";
        public const string IdleFbxPath = PlayerArtFolder + "/Player_Idle.fbx";
        public const string ControllerPath = AnimFolder + "/PlayerAnimator.controller";
        private const string TestPlayerScenePath = "Assets/Scenes/Sandbox/TestPlayer.unity";

        private struct AnimConfig
        {
            public string FileName;
            public string ClipName;
            public bool Loop;

            public AnimConfig(string file, string clip, bool loop)
            {
                FileName = file;
                ClipName = clip;
                Loop = loop;
            }
        }

        private static readonly AnimConfig[] AnimConfigs =
        {
            new AnimConfig("Player_Idle.fbx", "Player_Idle", true),
            new AnimConfig("Player_RunBasic.fbx", "Player_RunBasic", true),
            new AnimConfig("Player_RunAim.fbx", "Player_RunAim", true),
            new AnimConfig("Player_RunNoAim.fbx", "Player_RunNoAim", true),
            new AnimConfig("Player_IdleFiring.fbx", "Player_IdleFiring", false),
            new AnimConfig("Player_JumpAim.fbx", "Player_JumpAim", false)
        };

        [MenuItem("+62 Apocalypse/Player Sandbox/1. Setup Seragam Camo & Rig Humanoid", false, 61)]
        public static void Step1_SetupCamoAndHumanoidRig()
        {
            Material camoMat = EnsureCamoMaterial();

            // 1. Setup Idle FBX sebagai sumber Avatar Humanoid utama
            ConfigureCharacterFbx(IdleFbxPath, "Player_Idle", true, null, camoMat);
            Avatar masterAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(IdleFbxPath);

            // 2. Setup 5 FBX animasi lain menyalin Avatar Humanoid dari Player_Idle
            for (int i = 1; i < AnimConfigs.Length; i++)
            {
                string path = PlayerArtFolder + "/" + AnimConfigs[i].FileName;
                ConfigureCharacterFbx(path, AnimConfigs[i].ClipName, AnimConfigs[i].Loop, masterAvatar, camoMat);
            }

            // 3. Bersihkan import FBX senjata
            ModelImporter rifleImp = AssetImporter.GetAtPath(PlayerArtFolder + "/Player_Rifle.fbx") as ModelImporter;
            if (rifleImp != null && (rifleImp.importCameras || rifleImp.importLights || rifleImp.importAnimation))
            {
                rifleImp.importCameras = false;
                rifleImp.importLights = false;
                rifleImp.importAnimation = false;
                rifleImp.SaveAndReimport();
            }

            // 4. Tampilkan Preview Player berseragam camo di TestPlayer.unity
            Scene scene = File.Exists(TestPlayerScenePath)
                ? EditorSceneManager.OpenScene(TestPlayerScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject oldPrev = GameObject.Find("Preview_Player_Idle");
            if (oldPrev != null) Object.DestroyImmediate(oldPrev);

            GameObject idleFbx = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbxPath);
            if (idleFbx != null)
            {
                GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(idleFbx);
                preview.name = "Preview_Player_Idle";
                preview.transform.position = Vector3.zero;
                Selection.activeObject = idleFbx;
            }

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0f, 1.0f, 0f);
                sv.rotation = Quaternion.Euler(14f, 165f, 0f);
                sv.size = 2.4f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestPlayerScenePath);
            Debug.Log("[+62 Apocalypse] Player Langkah 1 selesai: Seragam Camo terpasang & semua FBX di-set Humanoid.");
        }

        [MenuItem("+62 Apocalypse/Player Sandbox/2. Buat PlayerAnimator Controller", false, 62)]
        public static void Step2_CreateAnimatorController()
        {
            if (!Directory.Exists(AnimFolder)) Directory.CreateDirectory(AnimFolder);

            AnimationClip idleClip = LoadClipFromFbx(IdleFbxPath);
            AnimationClip runClip = LoadClipFromFbx(PlayerArtFolder + "/Player_RunAim.fbx");
            AnimationClip idleFireClip = LoadClipFromFbx(PlayerArtFolder + "/Player_IdleFiring.fbx");
            AnimationClip runFireClip = LoadClipFromFbx(PlayerArtFolder + "/Player_RunAim.fbx");
            AnimationClip jumpClip = LoadClipFromFbx(PlayerArtFolder + "/Player_JumpAim.fbx");

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            AnimatorControllerParameter groundedParam = new AnimatorControllerParameter
            {
                name = "isGrounded",
                type = AnimatorControllerParameterType.Bool,
                defaultBool = true
            };
            controller.AddParameter(groundedParam);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle", new Vector3(260f, 40f, 0f));
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run", new Vector3(260f, 180f, 0f));
            runState.motion = runClip;

            AnimatorState shootIdleState = sm.AddState("Shoot_Idle", new Vector3(540f, 40f, 0f));
            shootIdleState.motion = idleFireClip;

            AnimatorState shootRunState = sm.AddState("Shoot_Run", new Vector3(540f, 180f, 0f));
            shootRunState.motion = runFireClip;

            AnimatorState jumpState = sm.AddState("Jump", new Vector3(400f, 310f, 0f));
            jumpState.motion = jumpClip;

            AddTransition(idleState, runState, false, 0.08f, AnimatorConditionMode.If, "isMoving");
            AddTransition(runState, idleState, false, 0.10f, AnimatorConditionMode.IfNot, "isMoving");

            AnimatorStateTransition anyShootIdle = sm.AddAnyStateTransition(shootIdleState);
            anyShootIdle.hasExitTime = false;
            anyShootIdle.duration = 0.04f;
            anyShootIdle.canTransitionToSelf = true;
            anyShootIdle.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyShootIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isMoving");
            anyShootIdle.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");

            AnimatorStateTransition anyShootRun = sm.AddAnyStateTransition(shootRunState);
            anyShootRun.hasExitTime = false;
            anyShootRun.duration = 0.04f;
            anyShootRun.canTransitionToSelf = true;
            anyShootRun.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyShootRun.AddCondition(AnimatorConditionMode.If, 0f, "isMoving");
            anyShootRun.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");

            AnimatorStateTransition anyJump = sm.AddAnyStateTransition(jumpState);
            anyJump.hasExitTime = false;
            anyJump.duration = 0.06f;
            anyJump.canTransitionToSelf = false;
            anyJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            AnimatorStateTransition landToIdle = jumpState.AddTransition(idleState);
            landToIdle.hasExitTime = false;
            landToIdle.duration = 0.10f;
            landToIdle.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");
            landToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isMoving");

            AnimatorStateTransition landToRun = jumpState.AddTransition(runState);
            landToRun.hasExitTime = false;
            landToRun.duration = 0.10f;
            landToRun.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");
            landToRun.AddCondition(AnimatorConditionMode.If, 0f, "isMoving");

            AnimatorStateTransition exitShootIdle = shootIdleState.AddTransition(idleState);
            exitShootIdle.hasExitTime = true;
            exitShootIdle.exitTime = 0.85f;
            exitShootIdle.duration = 0.08f;

            AnimatorStateTransition exitShootRun = shootRunState.AddTransition(runState);
            exitShootRun.hasExitTime = true;
            exitShootRun.exitTime = 0.85f;
            exitShootRun.duration = 0.08f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Selection.activeObject = controller;

            Debug.Log("[+62 Apocalypse] Player Langkah 2 selesai: PlayerAnimator.controller dibuat (isMoving, Attack, isGrounded, Jump).");
        }

        private static Material EnsureCamoMaterial()
        {
            TextureImporter texImp = AssetImporter.GetAtPath(CamoTexPath) as TextureImporter;
            if (texImp != null)
            {
                texImp.filterMode = FilterMode.Point;
                texImp.wrapMode = TextureWrapMode.Repeat;
                texImp.textureCompression = TextureImporterCompression.Uncompressed;
                texImp.SaveAndReimport();
            }

            Texture2D camoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CamoTexPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CamoMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, CamoMatPath);
            }

            mat.color = Color.white;
            mat.mainTexture = camoTex;
            mat.SetFloat("_Glossiness", 0.1f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void ConfigureCharacterFbx(string fbxPath, string clipName, bool loop, Avatar copyFrom, Material camoMat)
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

            if (camoMat != null)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_Camo"), camoMat);
            }

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                clips[0].name = clipName;
                clips[0].loopTime = loop;
                clips[0].lockRootRotation = true;
                clips[0].lockRootHeightY = true;
                clips[0].lockRootPositionXZ = true;
                clips[0].keepOriginalOrientation = true;
                clips[0].keepOriginalPositionY = true;
                clips[0].keepOriginalPositionXZ = true;
                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();
        }

        private static AnimationClip LoadClipFromFbx(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            }
            return null;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, bool hasExitTime, float duration, AnimatorConditionMode mode, string param)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = hasExitTime;
            t.duration = duration;
            t.AddCondition(mode, 0f, param);
        }
    }
}
