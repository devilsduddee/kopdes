using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menyiapkan 6 tekstur ZombieWarga (+ DodosMetal), Rig Humanoid Mixamo,
    /// dan ZombieWargaAnimator.controller (isMoving, Attack, isDead, Death).
    /// </summary>
    public static class ZombieWargaRigWizard
    {
        public const string WargaArtFolder = "Assets/Art/Characters/ZombieWarga";
        public const string AnimFolder = "Assets/Art/Animations";
        public const string RunFbxPath = WargaArtFolder + "/ZombieWarga_Run.fbx";
        public const string AttackFbxPath = WargaArtFolder + "/ZombieWarga_Attack.fbx";
        public const string DeathFbxPath = WargaArtFolder + "/ZombieWarga_Death.fbx";
        public const string DodosFbxPath = WargaArtFolder + "/ZombieWarga_Dodos.fbx";
        public const string ControllerPath = AnimFolder + "/ZombieWargaAnimator.controller";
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
            new MaterialMap("Mat_WargaSkin", "ZombieWarga_skin.png", "Mat_WargaSkin.mat"),
            new MaterialMap("Mat_WargaHair", "ZombieWarga_hair.png", "Mat_WargaHair.mat"),
            new MaterialMap("Mat_WargaShorts", "ZombieWarga_shorts.png", "Mat_WargaShorts.mat"),
            new MaterialMap("Mat_WargaShirt", "ZombieWarga_shirt.png", "Mat_WargaShirt.mat"),
            new MaterialMap("Mat_WargaSkinBlood", "ZombieWarga_skin_blood.png", "Mat_WargaSkinBlood.mat")
        };

        [MenuItem("+62 Apocalypse/Zombie Warga/1. Pasang Tekstur, Rig Humanoid & Animator", false, 101)]
        public static void Step1_SetupTexturesRigAndAnimator()
        {
            Material[] charMats = new Material[CharacterMaps.Length];
            for (int i = 0; i < CharacterMaps.Length; i++)
            {
                charMats[i] = EnsurePixelMaterial(
                    WargaArtFolder + "/" + CharacterMaps[i].TexFile,
                    WargaArtFolder + "/" + CharacterMaps[i].MatFile);
            }

            ConfigureCharacterFbx(RunFbxPath, "ZombieWarga_Run", true, null, charMats);
            Avatar masterAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(RunFbxPath);

            ConfigureCharacterFbx(AttackFbxPath, "ZombieWarga_Attack", false, masterAvatar, charMats);
            ConfigureCharacterFbx(DeathFbxPath, "ZombieWarga_Death", false, masterAvatar, charMats);
            ConfigureDodosFbx();

            AnimatorController controller = BuildAnimatorController();

            Scene scene = File.Exists(TestZombieScenePath)
                ? EditorSceneManager.OpenScene(TestZombieScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name == "ZombieWarga") Object.DestroyImmediate(go);
            }

            GameObject runFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RunFbxPath);
            if (runFbx != null)
            {
                GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(runFbx);
                preview.name = "Preview_ZombieWarga_Clothed";
                preview.transform.position = Vector3.zero;
                preview.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
            }

            Selection.activeObject = controller;
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0f, 0.92f, 0f);
                sv.rotation = Quaternion.Euler(14f, 180f, 0f);
                sv.size = 2.5f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, TestZombieScenePath);
            Debug.Log("[+62 Apocalypse] ZombieWarga Langkah 1 selesai: 6 tekstur, Humanoid rig & ZombieWargaAnimator.controller siap.");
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
            idleState.speed = 0.25f;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run", new Vector3(260f, 180f, 0f));
            runState.motion = runClip;
            runState.speed = 1.15f;

            AnimatorState attackState = sm.AddState("Attack", new Vector3(540f, 40f, 0f));
            attackState.motion = attackClip;
            attackState.speed = 1.45f;

            AnimatorState deathState = sm.AddState("Death", new Vector3(540f, 180f, 0f));
            deathState.motion = deathClip;

            AddTransition(idleState, runState, false, 0f, 0.08f, true, false);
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

            AddTransition(attackState, runState, true, 0.85f, 0.10f, true, false);
            AddTransition(attackState, idleState, true, 0.85f, 0.10f, false, false);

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

        private static Material EnsurePixelMaterial(string texPath, string matPath, float gloss = 0.08f)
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

        private static void ConfigureDodosFbx()
        {
            Material metalMat = EnsurePixelMaterial(
                WargaArtFolder + "/ZombieWarga_DodosMetal.png",
                WargaArtFolder + "/Mat_WargaDodosMetal.mat",
                0.45f);

            ModelImporter importer = AssetImporter.GetAtPath(DodosFbxPath) as ModelImporter;
            if (importer == null) return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            if (metalMat != null)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_DodosMetal"), metalMat);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_DodosBlade"), metalMat);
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
    }
}
