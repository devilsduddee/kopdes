using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Apocalypse62.Core;
using Apocalypse62.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard sederhana untuk Branding (TMP + Russo One & Chakra Petch) dan Scene MainMenu.unity
    /// dengan tampilan minimalis (hanya teks & tombol).
    /// </summary>
    public static class MainMenuSetupWizard
    {
        public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string TestWorldScenePath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string FontsFolder = "Assets/Fonts";

        private const string RussoPath = FontsFolder + "/RussoOne-Regular.ttf";
        private const string ChakraMedPath = FontsFolder + "/ChakraPetch-Medium.ttf";
        private const string ChakraSemiPath = FontsFolder + "/ChakraPetch-SemiBold.ttf";
        private const string ChakraBoldPath = FontsFolder + "/ChakraPetch-Bold.ttf";

        private const string RussoSdfPath = FontsFolder + "/RussoOne-Regular SDF.asset";
        private const string ChakraMedSdfPath = FontsFolder + "/ChakraPetch-Medium SDF.asset";
        private const string ChakraSemiSdfPath = FontsFolder + "/ChakraPetch-SemiBold SDF.asset";
        private const string ChakraBoldSdfPath = FontsFolder + "/ChakraPetch-Bold SDF.asset";

        public static bool ImportTmpEssentialsIfNeeded()
        {
            if (Directory.Exists("Assets/TextMesh Pro") && TMP_Settings.instance != null) return false;

            string[] pkgMatches = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            if (pkgMatches.Length == 0) return false;

            AssetDatabase.ImportPackage(pkgMatches[0], false);
            AssetDatabase.Refresh();
            return true;
        }

        [MenuItem("+62 Apocalypse/MainMenu/1. Setup Fonts & Scene MainMenu Polos", false, 10)]
        public static void Step1_SetupFontsAndBackground()
        {
            ImportTmpEssentialsIfNeeded();
            EnsureAllTmpFonts();
            EnsureInitialGameSceneAndBuildSettings();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = MenuUiHelper.ParseHex("#0F1412", Color.black);
            }

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Debug.Log("[+62 Apocalypse] MainMenu Langkah 1 selesai: Scene MainMenu & Font SDF siap.");
        }

        [MenuItem("+62 Apocalypse/MainMenu/2. Tambah Teks Judul & Info Singkat", false, 11)]
        public static void Step2_CreateSimpleTexts()
        {
            if (!EnsureMainMenuSceneActive()) return;
            EnsureAllTmpFonts();

            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraMed = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraMedSdfPath);
            TMP_FontAsset chakraSemi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraSemiSdfPath);

            MenuUiHelper.EnsureEventSystem();
            Canvas canvas = CreateOrReplaceMenuCanvas();

            CreateCenteredText(canvas.transform, "Txt_JudulGame", "+62 APOCALYPSE", russo, 84f, MenuUiHelper.ParseHex("#F8FAFC", Color.white), 185f, 1100f, 100f);
            CreateCenteredText(canvas.transform, "Txt_Lore", "Pupuk sawit terkontaminasi Zat Zombix. Bertahanlah hingga Wave 10!", chakraMed, 24f, MenuUiHelper.ParseHex("#94A3B8", Color.gray), 105f, 1000f, 44f);
            CreateCenteredText(canvas.transform, "Txt_Kontrol", "WASD: Gerak   |   Mouse: Bidik   |   Klik Kiri: Tembak", chakraSemi, 21f, MenuUiHelper.ParseHex("#94A3B8", Color.gray), 58f, 900f, 38f);

            Selection.activeGameObject = canvas.gameObject;
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] MainMenu Langkah 2 selesai: Teks judul & info dibuat.");
        }

        [MenuItem("+62 Apocalypse/MainMenu/3. Tambah Tombol Mulai & Keluar", false, 12)]
        public static void Step3_CreateSimpleButtons()
        {
            if (!EnsureMainMenuSceneActive()) return;

            GameObject canvasGo = GameObject.Find("MainMenu_Canvas");
            if (canvasGo == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Jalankan Langkah 2 terlebih dahulu.");
                return;
            }

            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraBoldSdfPath);

            DestroyChildIfExists(canvasGo.transform, "Btn_Mulai");
            DestroyChildIfExists(canvasGo.transform, "Btn_Keluar");

            CreateCenteredButton(
                canvasGo.transform, "Btn_Mulai", "MULAI",
                russo, 28f, -40f, 340f, 64f,
                MenuUiHelper.ParseHex("#EAB308", Color.yellow),
                MenuUiHelper.ParseHex("#FACC15", Color.yellow),
                MenuUiHelper.ParseHex("#CA8A04", Color.yellow),
                MenuUiHelper.ParseHex("#0F1412", Color.black));

            CreateCenteredButton(
                canvasGo.transform, "Btn_Keluar", "KELUAR",
                chakraBold, 23f, -124f, 340f, 56f,
                MenuUiHelper.ParseHex("#1A221E", Color.gray),
                MenuUiHelper.ParseHex("#7F1D1D", Color.red),
                MenuUiHelper.ParseHex("#991B1B", Color.red),
                MenuUiHelper.ParseHex("#F8FAFC", Color.white));

            Selection.activeGameObject = GameObject.Find("Btn_Mulai");
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] MainMenu Langkah 3 selesai: Tombol MULAI & KELUAR dibuat.");
        }

        [MenuItem("+62 Apocalypse/MainMenu/4. Hubungkan Script & Build Settings", false, 13)]
        public static void Step4_WireScriptsAndBuildSettings()
        {
            if (!EnsureMainMenuSceneActive()) return;

            GameObject canvasGo = GameObject.Find("MainMenu_Canvas");
            if (canvasGo == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Jalankan Langkah 2 & 3 terlebih dahulu.");
                return;
            }

            GameObject flowGo = GameObject.Find("_SceneFlowManager");
            if (flowGo == null) flowGo = new GameObject("_SceneFlowManager");
            SceneFlowManager flow = flowGo.GetComponent<SceneFlowManager>();
            if (flow == null) flow = flowGo.AddComponent<SceneFlowManager>();

            MainMenuUI menuUi = canvasGo.GetComponent<MainMenuUI>();
            if (menuUi == null) menuUi = canvasGo.AddComponent<MainMenuUI>();

            Button startBtn = GameObject.Find("Btn_Mulai")?.GetComponent<Button>();
            Button quitBtn = GameObject.Find("Btn_Keluar")?.GetComponent<Button>();

            SerializedObject so = new SerializedObject(menuUi);
            so.FindProperty("sceneFlowManager").objectReferenceValue = flow;
            so.FindProperty("startButton").objectReferenceValue = startBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureInitialGameSceneAndBuildSettings();
            Selection.activeGameObject = canvasGo;
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] MainMenu Langkah 4 selesai: SceneFlowManager, MainMenuUI, & Build Settings terhubung.");
        }

        private static void EnsureAllTmpFonts()
        {
            CreateTmpFontIfMissing(RussoPath, RussoSdfPath);
            CreateTmpFontIfMissing(ChakraMedPath, ChakraMedSdfPath);
            CreateTmpFontIfMissing(ChakraSemiPath, ChakraSemiSdfPath);
            CreateTmpFontIfMissing(ChakraBoldPath, ChakraBoldSdfPath);
        }

        private static void CreateTmpFontIfMissing(string ttfPath, string sdfPath)
        {
            if (File.Exists(sdfPath)) return;
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return;

            Selection.objects = new Object[] { font };
            TMP_FontAsset_CreationMenu.CreateFontAsset();
            AssetDatabase.Refresh();
        }

        private static void EnsureInitialGameSceneAndBuildSettings()
        {
            if (!File.Exists(GameScenePath))
            {
                if (File.Exists(TestWorldScenePath))
                {
                    AssetDatabase.CopyAsset(TestWorldScenePath, GameScenePath);
                }
                else
                {
                    Scene gameScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(gameScene, GameScenePath);
                }
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
        }

        private static Canvas CreateOrReplaceMenuCanvas()
        {
            GameObject existing = GameObject.Find("MainMenu_Canvas");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject go = new GameObject("MainMenu_Canvas");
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

        private static void CreateCenteredText(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, float y, float w, float h)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(w, h);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = true;
            tmp.ForceMeshUpdate(true);
        }

        private static void CreateCenteredButton(Transform parent, string name, string label, TMP_FontAsset font, float fontSize, float y, float w, float h, Color normalColor, Color hoverColor, Color pressedColor, Color textColor)
        {
            GameObject btnGo = MenuUiHelper.CreatePanel(
                parent, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(w, h), normalColor);

            Button btn = btnGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(
                hoverColor.r / Mathf.Max(normalColor.r, 0.01f),
                hoverColor.g / Mathf.Max(normalColor.g, 0.01f),
                hoverColor.b / Mathf.Max(normalColor.b, 0.01f),
                1f);
            cb.pressedColor = pressedColor;
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            CreateCenteredText(btnGo.transform, "Txt_Label", label, font, fontSize, textColor, 0f, w, h);
        }

        private static bool EnsureMainMenuSceneActive()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path == MainMenuScenePath) return true;
            if (File.Exists(MainMenuScenePath))
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
                return true;
            }
            return false;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }
    }
}
