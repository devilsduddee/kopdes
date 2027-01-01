using System.IO;
using Apocalypse62.Core;
using Apocalypse62.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk menyempurnakan PlayerAnimator.controller (menghubungkan seluruh 6 klip
    /// Player_Idle, Player_IdleFiring, Player_JumpAim, Player_RunAim, Player_RunBasic,
    /// Player_RunNoAim) serta membuat dan menghubungkan Pause Menu (Esc) di Game.unity.
    /// </summary>
    public static class PlayerPolishAndPauseWizard
    {
        private const string AnimDir = "Assets/Art/Characters/Player";
        private const string ControllerPath = "Assets/Art/Animations/PlayerAnimator.controller";
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string CanvasName = "Game_HUD_Canvas";
        private const string RussoSdfPath = "Assets/Fonts/RussoOne-Regular SDF.asset";
        private const string ChakraBoldSdfPath = "Assets/Fonts/ChakraPetch-Bold SDF.asset";
        private const string ChakraSemiSdfPath = "Assets/Fonts/ChakraPetch-SemiBold SDF.asset";

        private const string IdleFbx = AnimDir + "/Player_Idle.fbx";
        private const string IdleFiringFbx = AnimDir + "/Player_IdleFiring.fbx";
        private const string JumpAimFbx = AnimDir + "/Player_JumpAim.fbx";
        private const string RunAimFbx = AnimDir + "/Player_RunAim.fbx";
        private const string RunBasicFbx = AnimDir + "/Player_RunBasic.fbx";
        private const string RunNoAimFbx = AnimDir + "/Player_RunNoAim.fbx";

        [MenuItem("+62 Apocalypse/Player Sandbox/16. Polish PlayerAnimator (6 Klip)", false, 75)]
        public static void PolishPlayerAnimator()
        {
            Avatar idleAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(IdleFbx);
            SetClipLoop(IdleFbx, true, null);
            SetClipLoop(IdleFiringFbx, true, idleAvatar);
            SetClipLoop(RunAimFbx, true, idleAvatar);
            SetClipLoop(RunBasicFbx, true, idleAvatar);
            SetClipLoop(RunNoAimFbx, true, idleAvatar);
            SetClipLoop(JumpAimFbx, false, idleAvatar);

            AnimationClip idleClip = LoadFirstClip(IdleFbx);
            AnimationClip idleFireClip = LoadFirstClip(IdleFiringFbx);
            AnimationClip jumpClip = LoadFirstClip(JumpAimFbx);
            AnimationClip runAimClip = LoadFirstClip(RunAimFbx);
            AnimationClip runBasicClip = LoadFirstClip(RunBasicFbx);
            AnimationClip runNoAimClip = LoadFirstClip(RunNoAimFbx);

            if (idleClip == null || idleFireClip == null || jumpClip == null ||
                runAimClip == null || runBasicClip == null || runNoAimClip == null)
            {
                Debug.LogError("[+62 Apocalypse] Salah satu klip animasi Player tidak ditemukan!");
                return;
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            // Contract parameters (tetap dipertahankan) + polish parameters
            ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            AddBoolParameter(ctrl, "isGrounded", true);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            AddBoolParameter(ctrl, "isFiring", false);
            AddBoolParameter(ctrl, "isAiming", false);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            sm.anyStatePosition = new Vector3(40f, 340f, 0f);
            sm.entryPosition = new Vector3(40f, 80f, 0f);

            AnimatorState stIdle = sm.AddState("Idle", new Vector3(280f, 80f, 0f));
            stIdle.motion = idleClip;
            sm.defaultState = stIdle;

            AnimatorState stShootIdle = sm.AddState("Shoot_Idle", new Vector3(580f, 80f, 0f));
            stShootIdle.motion = idleFireClip;

            AnimatorState stRunNoAim = sm.AddState("Run_NoAim", new Vector3(280f, 220f, 0f));
            stRunNoAim.motion = runBasicClip;

            AnimatorState stRunBasic = sm.AddState("Run", new Vector3(580f, 220f, 0f));
            stRunBasic.motion = runBasicClip;

            AnimatorState stShootRun = sm.AddState("Shoot_Run", new Vector3(430f, 340f, 0f));
            stShootRun.motion = runAimClip;

            AnimatorState stJump = sm.AddState("Jump", new Vector3(430f, 470f, 0f));
            stJump.motion = jumpClip;

            // --- Idle transitions ---
            AddTrans(stIdle, stShootIdle, 0.05f, (AnimatorConditionMode.If, "isFiring"), (AnimatorConditionMode.IfNot, "isMoving"));
            AddTrans(stIdle, stShootRun, 0.06f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.If, "isFiring"));
            AddTrans(stIdle, stRunBasic, 0.08f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.If, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));
            AddTrans(stIdle, stRunNoAim, 0.08f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.IfNot, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));

            // --- Shoot_Idle transitions ---
            AddTrans(stShootIdle, stIdle, 0.1f, (AnimatorConditionMode.IfNot, "isFiring"), (AnimatorConditionMode.IfNot, "isMoving"));
            AddTrans(stShootIdle, stShootRun, 0.06f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.If, "isFiring"));
            AddTrans(stShootIdle, stRunBasic, 0.08f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.If, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));
            AddTrans(stShootIdle, stRunNoAim, 0.08f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.IfNot, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));

            // --- Run_NoAim transitions ---
            AddTrans(stRunNoAim, stIdle, 0.1f, (AnimatorConditionMode.IfNot, "isMoving"));
            AddTrans(stRunNoAim, stShootRun, 0.06f, (AnimatorConditionMode.If, "isFiring"));
            AddTrans(stRunNoAim, stRunBasic, 0.1f, (AnimatorConditionMode.If, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));

            // --- Run (Player_RunBasic) transitions ---
            AddTrans(stRunBasic, stIdle, 0.1f, (AnimatorConditionMode.IfNot, "isMoving"));
            AddTrans(stRunBasic, stShootRun, 0.06f, (AnimatorConditionMode.If, "isFiring"));
            AddTrans(stRunBasic, stRunNoAim, 0.12f, (AnimatorConditionMode.IfNot, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));

            // --- Shoot_Run (Player_RunAim) transitions ---
            AddTrans(stShootRun, stIdle, 0.1f, (AnimatorConditionMode.IfNot, "isMoving"), (AnimatorConditionMode.IfNot, "isFiring"));
            AddTrans(stShootRun, stShootIdle, 0.06f, (AnimatorConditionMode.IfNot, "isMoving"), (AnimatorConditionMode.If, "isFiring"));
            AddTrans(stShootRun, stRunBasic, 0.1f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.IfNot, "isFiring"), (AnimatorConditionMode.If, "isAiming"));
            AddTrans(stShootRun, stRunNoAim, 0.1f, (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.IfNot, "isFiring"), (AnimatorConditionMode.IfNot, "isAiming"));

            // --- Jump (Player_JumpAim) transitions ---
            AnimatorStateTransition anyToJump = sm.AddAnyStateTransition(stJump);
            anyToJump.hasExitTime = false;
            anyToJump.duration = 0.06f;
            anyToJump.canTransitionToSelf = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            AddTrans(stJump, stIdle, 0.1f, (AnimatorConditionMode.If, "isGrounded"), (AnimatorConditionMode.IfNot, "isMoving"));
            AddTrans(stJump, stShootRun, 0.08f, (AnimatorConditionMode.If, "isGrounded"), (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.If, "isFiring"));
            AddTrans(stJump, stRunBasic, 0.1f, (AnimatorConditionMode.If, "isGrounded"), (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.If, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));
            AddTrans(stJump, stRunNoAim, 0.1f, (AnimatorConditionMode.If, "isGrounded"), (AnimatorConditionMode.If, "isMoving"), (AnimatorConditionMode.IfNot, "isAiming"), (AnimatorConditionMode.IfNot, "isFiring"));

            // Keep Attack trigger responsive even if triggered directly in tests
            AnimatorStateTransition anyToShootIdle = sm.AddAnyStateTransition(stShootIdle);
            anyToShootIdle.hasExitTime = false;
            anyToShootIdle.duration = 0.04f;
            anyToShootIdle.canTransitionToSelf = false;
            anyToShootIdle.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToShootIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isMoving");
            anyToShootIdle.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");

            AnimatorStateTransition anyToShootRun = sm.AddAnyStateTransition(stShootRun);
            anyToShootRun.hasExitTime = false;
            anyToShootRun.duration = 0.04f;
            anyToShootRun.canTransitionToSelf = false;
            anyToShootRun.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToShootRun.AddCondition(AnimatorConditionMode.If, 0f, "isMoving");
            anyToShootRun.AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceSynchronousImport);

            RuntimeAnimatorController boundCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            Avatar masterAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(IdleFbx);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
            Animator prefabAnim = prefabRoot != null ? prefabRoot.GetComponentInChildren<Animator>(true) : null;
            if (prefabAnim != null && boundCtrl != null)
            {
                prefabAnim.enabled = true;
                prefabAnim.runtimeAnimatorController = boundCtrl;
                if (masterAvatar != null) prefabAnim.avatar = masterAvatar;
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, "Assets/Prefabs/Player.prefab");
            }
            if (prefabRoot != null) PrefabUtility.UnloadPrefabContents(prefabRoot);

            Selection.activeObject = boundCtrl != null ? boundCtrl : (Object)ctrl;
            Debug.Log("[+62 Apocalypse] PlayerAnimator.controller diperbarui & di-bind ulang ke Player.prefab.");
        }

        [MenuItem("+62 Apocalypse/Player Sandbox/17. Pasang Pause Menu (Esc) di Game.unity", false, 76)]
        public static void SetupPauseMenuInGameScene()
        {
            if (!File.Exists(GameScenePath))
            {
                Debug.LogError("[+62 Apocalypse] Game.unity tidak ditemukan.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene().path == GameScenePath
                ? SceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            GameObject canvasGo = GameObject.Find(CanvasName);
            if (canvasGo == null)
            {
                Debug.LogError("[+62 Apocalypse] Game_HUD_Canvas tidak ditemukan di Game.unity.");
                return;
            }

            HUDController hud = canvasGo.GetComponent<HUDController>();
            SceneFlowManager flow = Object.FindObjectOfType<SceneFlowManager>();
            if (hud == null)
            {
                Debug.LogError("[+62 Apocalypse] HUDController tidak ditemukan pada Game_HUD_Canvas.");
                return;
            }

            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraBoldSdfPath);
            TMP_FontAsset chakraSemi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraSemiSdfPath);

            DestroyChildIfExists(canvasGo.transform, "HUD_PauseHint");
            DestroyChildIfExists(canvasGo.transform, "Panel_Pause");

            // Subtle [ESC] PAUSE hint at bottom-left
            GameObject hintGo = MenuUiHelper.CreatePanel(
                canvasGo.transform, "HUD_PauseHint",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 28f), new Vector2(180f, 40f),
                MenuUiHelper.ParseHex("#0F1412", Color.black, 0.72f));
            CreateCenteredTmp(hintGo.transform, "Txt_PauseHint", "[ESC] PAUSE", chakraSemi, 18f,
                MenuUiHelper.ParseHex("#E2E8F0", Color.white), new Vector2(160f, 32f));

            // Full-screen dim overlay
            GameObject pausePanel = MenuUiHelper.CreatePanel(
                canvasGo.transform, "Panel_Pause",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                MenuUiHelper.ParseHex("#0F1412", Color.black, 0.80f));

            // Centered card
            GameObject card = MenuUiHelper.CreatePanel(
                pausePanel.transform, "Pause_Card",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(460f, 410f),
                MenuUiHelper.ParseHex("#1A221E", Color.black, 0.96f));

            // Quarantine yellow top bar
            MenuUiHelper.CreatePanel(
                card.transform, "Pause_TopAccent",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 6f),
                MenuUiHelper.ParseHex("#EAB308", Color.yellow));

            CreateAnchoredTmp(card.transform, "Txt_PauseTitle", "PAUSED", russo, 48f,
                MenuUiHelper.ParseHex("#EAB308", Color.yellow), TextAlignmentOptions.Center,
                new Vector2(0f, -52f), new Vector2(380f, 60f));

            TextMeshProUGUI statsTmp = CreateAnchoredTmp(card.transform, "Txt_PauseStats",
                "WAVE 1 / 10   |   SCORE: 0000", chakraBold, 21f,
                MenuUiHelper.ParseHex("#E2E8F0", Color.white), TextAlignmentOptions.Center,
                new Vector2(0f, -104f), new Vector2(390f, 36f));

            Button btnResume = CreatePauseButton(card.transform, "Btn_Resume", "LANJUT", chakraBold, -172f,
                MenuUiHelper.ParseHex("#EAB308", Color.yellow), MenuUiHelper.ParseHex("#0F1412", Color.black));

            Button btnRestart = CreatePauseButton(card.transform, "Btn_PauseRestart", "ULANG DARI WAVE 1", chakraBold, -244f,
                MenuUiHelper.ParseHex("#4D7C0F", Color.green), MenuUiHelper.ParseHex("#F8FAFC", Color.white));

            Button btnMenu = CreatePauseButton(card.transform, "Btn_PauseMainMenu", "MENU UTAMA", chakraBold, -316f,
                MenuUiHelper.ParseHex("#EF4444", Color.red), MenuUiHelper.ParseHex("#F8FAFC", Color.white));

            UnityEventTools.AddPersistentListener(btnResume.onClick, hud.ResumeGame);
            UnityEventTools.AddPersistentListener(btnRestart.onClick, hud.RestartFromPause);
            UnityEventTools.AddPersistentListener(btnMenu.onClick, hud.ReturnToMainMenuFromPause);

            SerializedObject soHud = new SerializedObject(hud);
            soHud.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            soHud.FindProperty("pauseStatsText").objectReferenceValue = statsTmp;
            soHud.FindProperty("pauseHintObject").objectReferenceValue = hintGo;
            if (flow != null) soHud.FindProperty("sceneFlowManager").objectReferenceValue = flow;
            soHud.FindProperty("allowPauseInput").boolValue = true;
            soHud.ApplyModifiedPropertiesWithoutUndo();

            pausePanel.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[+62 Apocalypse] Pause Menu (Esc) berhasil dipasang di Game_HUD_Canvas dan dihubungkan ke HUDController.");
        }

        public static void SetPausePanelPreview(bool visible)
        {
            GameObject canvasGo = GameObject.Find(CanvasName);
            if (canvasGo == null) return;
            Transform panel = canvasGo.transform.Find("Panel_Pause");
            if (panel != null) panel.gameObject.SetActive(visible);
            Transform hint = canvasGo.transform.Find("HUD_PauseHint");
            if (hint != null) hint.gameObject.SetActive(!visible);
            Transform ch = canvasGo.transform.Find("HUD_Crosshair");
            if (ch != null) ch.gameObject.SetActive(!visible);
            Canvas.ForceUpdateCanvases();
        }

        private static void AddBoolParameter(AnimatorController ctrl, string name, bool defaultVal)
        {
            ctrl.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Bool,
                defaultBool = defaultVal
            });
        }

        private static void AddTrans(AnimatorState from, AnimatorState to, float duration,
            params (AnimatorConditionMode mode, string param)[] conditions)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.hasFixedDuration = true;
            foreach (var c in conditions) t.AddCondition(c.mode, 0f, c.param);
        }

        private static void SetClipLoop(string fbxPath, bool loop, Avatar sourceAvatar)
        {
            ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;
            bool changed = false;
            if (imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; changed = true; }
            if (sourceAvatar != null && (imp.avatarSetup != ModelImporterAvatarSetup.CopyFromOther || imp.sourceAvatar != sourceAvatar))
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = sourceAvatar;
                changed = true;
            }
            ModelImporterClipAnimation[] clips = imp.clipAnimations;
            if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;
            bool wantLockXZ = fbxPath != RunBasicFbx;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].loopTime != loop || clips[i].lockRootPositionXZ != wantLockXZ)
                {
                    if (clips[i].name == "mixamo.com") clips[i].name = Path.GetFileNameWithoutExtension(fbxPath);
                    clips[i].loopTime = loop;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = wantLockXZ;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = wantLockXZ;
                    changed = true;
                }
            }
            if (changed) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        private static Button CreatePauseButton(Transform parent, string name, string label,
            TMP_FontAsset font, float topY, Color bgColor, Color textColor)
        {
            GameObject btnGo = MenuUiHelper.CreatePanel(
                parent, name,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, topY), new Vector2(360f, 56f), bgColor);
            Button btn = btnGo.AddComponent<Button>();
            CreateCenteredTmp(btnGo.transform, "Txt_Label", label, font, 22f, textColor, new Vector2(340f, 48f));
            return btn;
        }

        private static TextMeshProUGUI CreateAnchoredTmp(Transform parent, string name, string text,
            TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 rectSize, float anchorY = 1f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, anchorY);
            rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.ForceMeshUpdate(true);
            return tmp;
        }

        private static void CreateCenteredTmp(Transform parent, string name, string text,
            TMP_FontAsset font, float size, Color color, Vector2 rectSize)
        {
            CreateAnchoredTmp(parent, name, text, font, size, color, TextAlignmentOptions.Center, Vector2.zero, rectSize, 0.5f);
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }
    }
}
