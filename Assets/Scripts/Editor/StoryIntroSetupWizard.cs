using System.IO;
using Apocalypse62.Core;
using Apocalypse62.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard bertahap untuk membuat scene StoryIntro.unity (narasi Zat Zombix sebelum masuk Game)
    /// serta memperbarui Build Settings (0: MainMenu, 1: StoryIntro, 2: Game).
    /// </summary>
    public static class StoryIntroSetupWizard
    {
        public const string StoryScenePath = "Assets/Scenes/StoryIntro.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

        private const string RussoSdfPath = "Assets/Fonts/RussoOne-Regular SDF.asset";
        private const string ChakraMedSdfPath = "Assets/Fonts/ChakraPetch-Medium SDF.asset";
        private const string ChakraBoldSdfPath = "Assets/Fonts/ChakraPetch-Bold SDF.asset";

        [MenuItem("+62 Apocalypse/MainMenu/5. Buat Scene StoryIntro (Panel Dasar)", false, 15)]
        public static void Step1_CreateStorySceneBase()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = MenuUiHelper.ParseHex("#0F1412", Color.black);
            }

            MenuUiHelper.EnsureEventSystem();
            Canvas canvas = CreateStoryCanvas();

            // Backdrop dossier gelap di tengah layar
            GameObject card = MenuUiHelper.CreatePanel(
                canvas.transform, "Story_DossierPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1140f, 520f),
                MenuUiHelper.ParseHex("#1A221E", Color.black, 0.94f));

            MenuUiHelper.CreatePanel(
                card.transform, "TopAccentLine",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 6f),
                MenuUiHelper.ParseHex("#EAB308", Color.yellow));

            MenuUiHelper.CreatePanel(
                card.transform, "LeftAccentBar",
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(6f, 0f),
                MenuUiHelper.ParseHex("#4D7C0F", Color.green));

            EditorSceneManager.SaveScene(scene, StoryScenePath);
            Selection.activeGameObject = card;
            Debug.Log("[+62 Apocalypse] StoryIntro Langkah 1 selesai: Scene & panel dasar dibuat.");
        }

        [MenuItem("+62 Apocalypse/MainMenu/6. Tambah Teks Cerita & Tombol Skip/Lanjut", false, 16)]
        public static void Step2_CreateTextsAndButtons()
        {
            if (!EnsureStorySceneActive()) return;

            GameObject canvasGo = GameObject.Find("StoryIntro_Canvas");
            GameObject card = GameObject.Find("Story_DossierPanel");
            if (canvasGo == null || card == null) return;

            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraMed = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraMedSdfPath);
            TMP_FontAsset chakraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraBoldSdfPath);

            DestroyChildIfExists(card.transform, "Txt_StepLabel");
            DestroyChildIfExists(card.transform, "Txt_Heading");
            DestroyChildIfExists(card.transform, "Txt_Body");
            DestroyChildIfExists(card.transform, "Btn_Lanjut");
            DestroyChildIfExists(canvasGo.transform, "Btn_Skip");

            MenuUiHelper.CreateTmpText(
                card.transform, "Txt_StepLabel",
                "ARSIP INTEL PERBATASAN  //  01 / 03",
                chakraBold, 20f, MenuUiHelper.ParseHex("#EAB308", Color.yellow), TextAlignmentOptions.Left,
                64f, -48f, 980f, 34f);

            MenuUiHelper.CreateTmpText(
                card.transform, "Txt_Heading",
                "PUPUK SUBSIDI BERMASALAH",
                russo, 52f, MenuUiHelper.ParseHex("#F8FAFC", Color.white), TextAlignmentOptions.Left,
                64f, -98f, 1000f, 70f);

            string sampleBody = "Demi menekan biaya produksi, pasokan pupuk subsidi dikirim ke kebun sawit perbatasan — tanpa disadari telah terkontaminasi Zat Zombix.";
            MenuUiHelper.CreateTmpText(
                card.transform, "Txt_Body",
                sampleBody,
                chakraMed, 28f, MenuUiHelper.ParseHex("#E2E8F0", Color.white), TextAlignmentOptions.TopLeft,
                64f, -196f, 1000f, 180f);

            MenuUiHelper.CreateMenuButton(
                card.transform, "Btn_Lanjut", "LANJUT",
                russo, 26f, 64f, -408f, 320f, 64f,
                MenuUiHelper.ParseHex("#EAB308", Color.yellow),
                MenuUiHelper.ParseHex("#FACC15", Color.yellow),
                MenuUiHelper.ParseHex("#CA8A04", Color.yellow),
                MenuUiHelper.ParseHex("#0F1412", Color.black),
                Color.clear);

            // Tombol SKIP di pojok kanan atas
            GameObject skipBtn = MenuUiHelper.CreatePanel(
                canvasGo.transform, "Btn_Skip",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-42f, -36f), new Vector2(180f, 50f),
                MenuUiHelper.ParseHex("#1A221E", Color.gray));
            skipBtn.AddComponent<Button>();
            TextMeshProUGUI skipLabel = MenuUiHelper.CreateTmpText(skipBtn.transform, "Txt_Skip", "SKIP  >>", chakraBold, 20f, MenuUiHelper.ParseHex("#94A3B8", Color.gray), TextAlignmentOptions.Center, 0f, 0f, 180f, 50f);
            skipLabel.rectTransform.anchorMin = Vector2.zero;
            skipLabel.rectTransform.anchorMax = Vector2.one;
            skipLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            skipLabel.rectTransform.anchoredPosition = Vector2.zero;
            skipLabel.rectTransform.sizeDelta = Vector2.zero;

            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] StoryIntro Langkah 2 selesai: Teks cerita & tombol LANJUT/SKIP dibuat.");
        }

        [MenuItem("+62 Apocalypse/MainMenu/7. Hubungkan Script StoryIntro & Update Build Settings", false, 17)]
        public static void Step3_WireAndRegisterScenes()
        {
            if (!EnsureStorySceneActive()) return;

            GameObject canvasGo = GameObject.Find("StoryIntro_Canvas");
            GameObject card = GameObject.Find("Story_DossierPanel");
            if (canvasGo == null || card == null) return;

            GameObject flowGo = GameObject.Find("_SceneFlowManager") ?? new GameObject("_SceneFlowManager");
            SceneFlowManager flow = flowGo.GetComponent<SceneFlowManager>() ?? flowGo.AddComponent<SceneFlowManager>();

            StoryIntroUI storyUi = canvasGo.GetComponent<StoryIntroUI>() ?? canvasGo.AddComponent<StoryIntroUI>();

            SerializedObject so = new SerializedObject(storyUi);
            so.FindProperty("sceneFlowManager").objectReferenceValue = flow;
            so.FindProperty("stepLabelText").objectReferenceValue = card.transform.Find("Txt_StepLabel")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("headingText").objectReferenceValue = card.transform.Find("Txt_Heading")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("bodyText").objectReferenceValue = card.transform.Find("Txt_Body")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("nextButtonLabel").objectReferenceValue = card.transform.Find("Btn_Lanjut/Txt_Label")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("nextButton").objectReferenceValue = card.transform.Find("Btn_Lanjut")?.GetComponent<Button>();
            so.FindProperty("skipButton").objectReferenceValue = canvasGo.transform.Find("Btn_Skip")?.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(StoryScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };

            Selection.activeGameObject = canvasGo;
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] StoryIntro Langkah 3 selesai: Script & Build Settings (3 scene) terhubung.");
        }

        private static Canvas CreateStoryCanvas()
        {
            GameObject existing = GameObject.Find("StoryIntro_Canvas");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject go = new GameObject("StoryIntro_Canvas");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 2f;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static bool EnsureStorySceneActive()
        {
            if (SceneManager.GetActiveScene().path == StoryScenePath) return true;
            if (!File.Exists(StoryScenePath)) return false;
            EditorSceneManager.OpenScene(StoryScenePath, OpenSceneMode.Single);
            return true;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
    }
}
