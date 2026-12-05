using System.IO;
using Apocalypse62.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk membuat Bullet.prefab & Player.prefab (tinggi logis 1.82m, WeaponPoseAligner,
    /// Rigidbody, CapsuleCollider), menguji pose senjata, dan memasang Player di dekat Gubuk pada TestWorld.unity.
    /// </summary>
    public static class PlayerPrefabWizard
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string BulletPrefabPath = "Assets/Prefabs/Bullet.prefab";
        private const string BulletMatPath = "Assets/Art/Weapons/Mat_BulletTracer.mat";
        private const string TestPlayerScenePath = "Assets/Scenes/Sandbox/TestPlayer.unity";
        private const string TestWorldScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";

        private const float TargetPlayerHeight = 1.82f;
        private static readonly Vector3 SpawnPosNearGubuk = new Vector3(4.5f, 0f, -8.2f);
        private const float SpawnYaw = -26f;

        [MenuItem("+62 Apocalypse/Player Sandbox/3. Buat Prefab Bullet & Player (Skala 1.82m + WeaponPoseAligner)", false, 63)]
        public static void Step3_CreatePrefabs()
        {
            GameObject bulletPrefab = CreateOrUpdateBulletPrefab();
            GameObject playerPrefab = CreateOrUpdatePlayerPrefab(bulletPrefab);

            Scene scene = File.Exists(TestPlayerScenePath)
                ? EditorSceneManager.OpenScene(TestPlayerScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ClearSandboxPreviews();

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            instance.transform.position = Vector3.zero;
            WeaponPoseAligner aligner = instance.GetComponent<WeaponPoseAligner>();
            if (aligner != null) aligner.AlignNow();
            Selection.activeGameObject = instance;

            FocusSceneView(new Vector3(0f, 0.95f, 0f), Quaternion.Euler(14f, 145f, 0f), 2.3f);
            EditorSceneManager.SaveScene(scene, TestPlayerScenePath);
            Debug.Log("[+62 Apocalypse] Player Langkah 3 selesai: Bullet.prefab & Player.prefab (1.82m) dibuat.");
        }

        [MenuItem("+62 Apocalypse/Player Sandbox/3b. Preview Arah Senjata di Semua Animasi", false, 64)]
        public static void Step3b_PreviewWeaponPoses()
        {
            Scene scene = File.Exists(TestPlayerScenePath)
                ? EditorSceneManager.OpenScene(TestPlayerScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ClearSandboxPreviews();
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null) return;

            string[] poseFiles = { "Player_Idle.fbx", "Player_RunAim.fbx", "Player_IdleFiring.fbx", "Player_JumpAim.fbx" };
            float[] xOffsets = { -2.1f, -0.7f, 0.7f, 2.1f };

            for (int i = 0; i < poseFiles.Length; i++)
            {
                GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                p.name = "PosePreview_" + Path.GetFileNameWithoutExtension(poseFiles[i]);
                p.transform.position = new Vector3(xOffsets[i], 0f, 0f);
                p.transform.rotation = Quaternion.Euler(0f, 160f, 0f);

                AnimationClip clip = LoadClip(PlayerRigWizard.PlayerArtFolder + "/" + poseFiles[i]);
                Animator anim = p.GetComponentInChildren<Animator>();
                if (clip != null && anim != null)
                {
                    clip.SampleAnimation(anim.gameObject, Mathf.Min(0.25f, clip.length * 0.5f));
                }

                WeaponPoseAligner aligner = p.GetComponent<WeaponPoseAligner>();
                if (aligner != null) aligner.AlignNow();

                Transform rh = FindDeepChild(p.transform, "RightHand");
                Transform lh = FindDeepChild(p.transform, "LeftHand");
                if (rh != null && lh != null)
                {
                    Debug.Log($"[+62 Apocalypse] Pose '{poseFiles[i]}': dist(RH,LH)={Vector3.Distance(rh.position, lh.position):F3}m");
                }
            }

            FocusSceneView(new Vector3(0f, 1.0f, 0f), Quaternion.Euler(12f, 180f, 0f), 3.4f);
            EditorSceneManager.SaveScene(scene, TestPlayerScenePath);
        }

        [MenuItem("+62 Apocalypse/Player Sandbox/4. Pasang Player di Dekat Gubuk & Setup Kamera TPS", false, 65)]
        public static void Step4_SpawnPlayerNearGubukAndCamera()
        {
            if (!File.Exists(TestWorldScenePath))
            {
                Debug.LogError("[+62 Apocalypse] TestWorld.unity tidak ditemukan.");
                return;
            }

            EditorSceneManager.OpenScene(TestWorldScenePath, OpenSceneMode.Single);

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Player.prefab belum ada, jalankan Langkah 3 dulu.");
                return;
            }

            DestroyRootIfExists("Player");
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "Player";
            player.transform.position = SpawnPosNearGubuk;
            player.transform.rotation = Quaternion.Euler(0f, SpawnYaw, 0f);

            WeaponPoseAligner aligner = player.GetComponent<WeaponPoseAligner>();
            if (aligner != null) aligner.AlignNow();

            GameObject markers = GameObject.Find("World_Markers");
            if (markers != null)
            {
                Transform anchor = markers.transform.Find("PosJaga_StartAnchor");
                if (anchor != null) anchor.position = SpawnPosNearGubuk;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.nearClipPlane = 0.2f;
                Quaternion camRot = Quaternion.Euler(10f, SpawnYaw, 0f);
                Vector3 shoulderOrigin = SpawnPosNearGubuk
                    + Vector3.up * 1.75f
                    + (Quaternion.Euler(0f, SpawnYaw, 0f) * Vector3.right) * 0.7f;
                mainCam.transform.position = shoulderOrigin + (camRot * Vector3.back) * 3.6f;
                mainCam.transform.rotation = camRot;

                PlayerMovementTPS move = player.GetComponent<PlayerMovementTPS>();
                if (move != null)
                {
                    SerializedObject soMove = new SerializedObject(move);
                    soMove.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
                    soMove.ApplyModifiedPropertiesWithoutUndo();
                }

                PlayerCombat combat = player.GetComponent<PlayerCombat>();
                if (combat != null)
                {
                    SerializedObject soCombat = new SerializedObject(combat);
                    soCombat.FindProperty("aimCamera").objectReferenceValue = mainCam;
                    soCombat.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Selection.activeGameObject = player;
            FocusSceneView(SpawnPosNearGubuk + new Vector3(1.0f, 1.2f, 2.0f), Quaternion.Euler(20f, -38f, 0f), 9.5f);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[+62 Apocalypse] Player terpasang di dekat PosRonda_Gubuk & Kamera TPS siap di TestWorld.unity.");
        }

        private static GameObject CreateOrUpdateBulletPrefab()
        {
            if (!Directory.Exists("Assets/Art/Weapons")) Directory.CreateDirectory("Assets/Art/Weapons");
            Material bulletMat = AssetDatabase.LoadAssetAtPath<Material>(BulletMatPath);
            if (bulletMat == null)
            {
                bulletMat = new Material(Shader.Find("Standard"));
                bulletMat.color = new Color(1f, 0.85f, 0.2f);
                bulletMat.EnableKeyword("_EMISSION");
                bulletMat.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.1f) * 2f);
                AssetDatabase.CreateAsset(bulletMat, BulletMatPath);
                AssetDatabase.SaveAssets();
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Bullet";
            go.tag = "Bullet";
            go.transform.localScale = new Vector3(0.11f, 0.11f, 0.28f);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = bulletMat;

            SphereCollider col = go.GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.65f;

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            go.AddComponent<BulletProjectile>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, BulletPrefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateOrUpdatePlayerPrefab(GameObject bulletPrefab)
        {
            GameObject root = new GameObject("Player");
            root.tag = "Player";

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, TargetPlayerHeight * 0.5f, 0f);
            col.radius = 0.34f;
            col.height = TargetPlayerHeight;

            GameObject idleFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerRigWizard.IdleFbxPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(idleFbx, root.transform);
            model.name = "Model_Player";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // Normalisasi tinggi karakter ke 1.82m supaya logis terhadap bangunan
            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                if (b.size.y > 0.1f)
                {
                    float factor = TargetPlayerHeight / b.size.y;
                    model.transform.localScale = Vector3.one * factor;
                }
            }

            foreach (Camera c in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerRigWizard.ControllerPath);
            anim.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(PlayerRigWizard.IdleFbxPath);
            anim.applyRootMotion = false;

            Transform rightHand = FindDeepChild(model.transform, "RightHand");
            Transform leftHand = FindDeepChild(model.transform, "LeftHand");
            Transform weaponTf = AttachRifleToRightHand(rightHand != null ? rightHand : model.transform, out Transform muzzle);

            PlayerMovementTPS move = root.AddComponent<PlayerMovementTPS>();
            SerializedObject soMove = new SerializedObject(move);
            soMove.FindProperty("animator").objectReferenceValue = anim;
            soMove.ApplyModifiedPropertiesWithoutUndo();

            PlayerCombat combat = root.AddComponent<PlayerCombat>();
            SerializedObject soCombat = new SerializedObject(combat);
            soCombat.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            soCombat.FindProperty("muzzlePoint").objectReferenceValue = muzzle;
            soCombat.FindProperty("animator").objectReferenceValue = anim;
            soCombat.ApplyModifiedPropertiesWithoutUndo();

            WeaponPoseAligner aligner = root.AddComponent<WeaponPoseAligner>();
            SerializedObject soAlign = new SerializedObject(aligner);
            soAlign.FindProperty("weaponTransform").objectReferenceValue = weaponTf;
            soAlign.FindProperty("rightHand").objectReferenceValue = rightHand;
            soAlign.FindProperty("leftHand").objectReferenceValue = leftHand;
            soAlign.FindProperty("animator").objectReferenceValue = anim;
            soAlign.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<PlayerHealth>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform AttachRifleToRightHand(Transform rightHand, out Transform muzzle)
        {
            GameObject rifleFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerRigWizard.PlayerArtFolder + "/Player_Rifle.fbx");
            if (rifleFbx == null)
            {
                muzzle = rightHand;
                return rightHand;
            }

            GameObject rifle = (GameObject)PrefabUtility.InstantiatePrefab(rifleFbx, rightHand);
            rifle.name = "Weapon_Rifle";
            rifle.transform.localPosition = new Vector3(0.02f, 0.12f, 0.04f);
            rifle.transform.localRotation = Quaternion.identity;

            foreach (Camera c in rifle.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c);
            foreach (Light l in rifle.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);

            GameObject muzzleGo = new GameObject("MuzzlePoint");
            muzzleGo.transform.SetParent(rifle.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, 0.08f, 0.44f);
            muzzle = muzzleGo.transform;
            return rifle.transform;
        }

        private static void ClearSandboxPreviews()
        {
            foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Preview_") || go.name.StartsWith("PosePreview_") || go.name == "Player")
                {
                    Object.DestroyImmediate(go);
                }
            }
        }

        private static AnimationClip LoadClip(string fbxPath)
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

        private static void DestroyRootIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
