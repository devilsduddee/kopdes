using System.IO;
using Apocalypse62.Player;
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
    /// Wizard bertahap untuk membuat Crosshair tengah layar dan Canvas HUD in-game
    /// (HP Bar, Wave, Score, dan Amunisi Unlimited tanpa reload) di Sandbox/TestWorld.unity.
    /// </summary>
    public static class HudSetupWizard
    {
        private const string TestWorldPath = "Assets/Scenes/Sandbox/TestWorld.unity";
        private const string CanvasName = "Game_HUD_Canvas";
        private const string RussoSdfPath = "Assets/Fonts/RussoOne-Regular SDF.asset";
        private const string ChakraSemiSdfPath = "Assets/Fonts/ChakraPetch-SemiBold SDF.asset";
        private const string ChakraBoldSdfPath = "Assets/Fonts/ChakraPetch-Bold SDF.asset";

        [MenuItem("+62 Apocalypse/Player Sandbox/5. Buat Crosshair di TestWorld", false, 70)]
        public static void Step1_CreateCrosshair()
        {
            if (!EnsureTestWorldActive()) return;

            MenuUiHelper.EnsureEventSystem();
            Canvas canvas = CreateOrReplaceHudCanvas();

            GameObject chRoot = new GameObject("HUD_Crosshair");
            chRoot.transform.SetParent(canvas.transform, false);
            RectTransform rt = chRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(44f, 44f);

            Color white = MenuUiHelper.ParseHex("#F8FAFC", Color.white);
            Color outline = MenuUiHelper.ParseHex("#0F1412", Color.black);

            CreateCrosshairPiece(chRoot.transform, "Dot", Vector2.zero, new Vector2(4f, 4f), white, outline);
            CreateCrosshairPiece(chRoot.transform, "Tick_Top", new Vector2(0f, 11f), new Vector2(2f, 9f), white, outline);
            CreateCrosshairPiece(chRoot.transform, "Tick_Bottom", new Vector2(0f, -11f), new Vector2(2f, 9f), white, outline);
            CreateCrosshairPiece(chRoot.transform, "Tick_Left", new Vector2(-11f, 0f), new Vector2(9f, 2f), white, outline);
            CreateCrosshairPiece(chRoot.transform, "Tick_Right", new Vector2(11f, 0f), new Vector2(9f, 2f), white, outline);

            Selection.activeGameObject = chRoot;
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] HUD Langkah 1 selesai: Crosshair tengah layar dibuat.");
        }

        [MenuItem("+62 Apocalypse/Player Sandbox/6. Buat Panel HP, Wave & Score", false, 71)]
        public static void Step2_CreateHpWaveScorePanels()
        {
            if (!EnsureTestWorldActive()) return;

            GameObject canvasGo = GameObject.Find(CanvasName);
            if (canvasGo == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Jalankan Langkah 5 (Crosshair) terlebih dahulu.");
                return;
            }

            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraBoldSdfPath);

            DestroyChildIfExists(canvasGo.transform, "HUD_HP_Panel");
            DestroyChildIfExists(canvasGo.transform, "HUD_Wave_Panel");
            DestroyChildIfExists(canvasGo.transform, "HUD_Score_Panel");
            DestroyChildIfExists(canvasGo.transform, "Txt_WaveBanner");

            Color bg = MenuUiHelper.ParseHex("#0F1412", Color.black, 0.84f);

            // 1. HP Panel (Kiri Atas)
            GameObject hpPanel = CreateAnchoredPanel(canvasGo.transform, "HUD_HP_Panel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(370f, 88f), bg);
            CreateAnchoredPanel(hpPanel.transform, "HP_Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 0f), MenuUiHelper.ParseHex("#EF4444", Color.red));
            CreateCrossIcon(hpPanel.transform, new Vector2(26f, -24f), MenuUiHelper.ParseHex("#22C55E", Color.green));
            CreateHudText(hpPanel.transform, "Txt_HP", "HP: 100 / 100", chakraBold, 22f, MenuUiHelper.ParseHex("#F8FAFC", Color.white), TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(52f, -10f), new Vector2(290f, 30f));
            CreateHpSlider(hpPanel.transform);

            // 2. Wave Panel (Atas Tengah)
            GameObject wavePanel = CreateAnchoredPanel(canvasGo.transform, "HUD_Wave_Panel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(260f, 62f), bg);
            CreateHudText(wavePanel.transform, "Txt_Wave", "WAVE 1 / 10", russo, 30f, MenuUiHelper.ParseHex("#EAB308", Color.yellow), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 50f));

            TextMeshProUGUI banner = CreateHudText(canvasGo.transform, "Txt_WaveBanner", "WAVE SELESAI! HP PULIH", chakraBold, 24f, MenuUiHelper.ParseHex("#22C55E", Color.green), TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(420f, 36f));
            banner.gameObject.SetActive(false);

            // 3. Score Panel (Kanan Atas)
            GameObject scorePanel = CreateAnchoredPanel(canvasGo.transform, "HUD_Score_Panel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(270f, 62f), bg);
            CreateHudText(scorePanel.transform, "Txt_Score", "SCORE: 0000", russo, 26f, MenuUiHelper.ParseHex("#F8FAFC", Color.white), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(245f, 50f));

            Selection.activeGameObject = hpPanel;
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] HUD Langkah 2 selesai: Panel HP, Wave, & Score dibuat.");
        }

        [MenuItem("+62 Apocalypse/Player Sandbox/7. Tambah Amunisi Unlimited & Hubungkan HUD", false, 72)]
        public static void Step3_CreateUnlimitedAmmoAndWire()
        {
            if (!EnsureTestWorldActive()) return;

            GameObject canvasGo = GameObject.Find(CanvasName);
            if (canvasGo == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Jalankan Langkah 5 & 6 terlebih dahulu.");
                return;
            }

            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraSemi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraSemiSdfPath);

            DestroyChildIfExists(canvasGo.transform, "HUD_Ammo_Panel");

            Color bg = MenuUiHelper.ParseHex("#0F1412", Color.black, 0.84f);
            GameObject ammoPanel = CreateAnchoredPanel(canvasGo.transform, "HUD_Ammo_Panel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(320f, 86f), bg);
            CreateAnchoredPanel(ammoPanel.transform, "Ammo_Accent", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(5f, 0f), MenuUiHelper.ParseHex("#EAB308", Color.yellow));

            CreateHudText(ammoPanel.transform, "Txt_WeaponLabel", "SENJATA API (TANPA RELOAD)", chakraSemi, 15f, MenuUiHelper.ParseHex("#94A3B8", Color.gray), TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(280f, 22f));
            TextMeshProUGUI ammoTxt = CreateHudText(ammoPanel.transform, "Txt_Ammo", "AMMO: UNLIMITED", russo, 25f, MenuUiHelper.ParseHex("#EAB308", Color.yellow), TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(-18f, -40f), new Vector2(280f, 34f));

            HUDController hud = canvasGo.GetComponent<HUDController>();
            if (hud == null) hud = canvasGo.AddComponent<HUDController>();

            GameObject playerGo = GameObject.Find("Player");
            PlayerCombat combat = playerGo != null ? playerGo.GetComponent<PlayerCombat>() : null;
            PlayerHealth health = playerGo != null ? playerGo.GetComponent<PlayerHealth>() : null;

            SerializedObject soHud = new SerializedObject(hud);
            soHud.FindProperty("hpSlider").objectReferenceValue = canvasGo.transform.Find("HUD_HP_Panel/Slider_HP")?.GetComponent<Slider>();
            soHud.FindProperty("hpFillImage").objectReferenceValue = canvasGo.transform.Find("HUD_HP_Panel/Slider_HP/Fill Area/Fill")?.GetComponent<Image>();
            soHud.FindProperty("hpText").objectReferenceValue = canvasGo.transform.Find("HUD_HP_Panel/Txt_HP")?.GetComponent<TextMeshProUGUI>();
            soHud.FindProperty("waveText").objectReferenceValue = canvasGo.transform.Find("HUD_Wave_Panel/Txt_Wave")?.GetComponent<TextMeshProUGUI>();
            soHud.FindProperty("scoreText").objectReferenceValue = canvasGo.transform.Find("HUD_Score_Panel/Txt_Score")?.GetComponent<TextMeshProUGUI>();
            soHud.FindProperty("waveBannerText").objectReferenceValue = canvasGo.transform.Find("Txt_WaveBanner")?.GetComponent<TextMeshProUGUI>();
            soHud.FindProperty("ammoText").objectReferenceValue = ammoTxt;
            soHud.FindProperty("crosshairRoot").objectReferenceValue = canvasGo.transform.Find("HUD_Crosshair")?.GetComponent<RectTransform>();
            soHud.FindProperty("playerCombat").objectReferenceValue = combat;
            soHud.ApplyModifiedPropertiesWithoutUndo();

            if (health != null)
            {
                SerializedObject soHealth = new SerializedObject(health);
                soHealth.FindProperty("hudControllerRef").objectReferenceValue = hud;
                soHealth.ApplyModifiedPropertiesWithoutUndo();
            }

            Selection.activeGameObject = canvasGo;
            MenuUiHelper.RefreshCanvasesAndSave();
            Debug.Log("[+62 Apocalypse] HUD Langkah 3 selesai: Amunisi Unlimited & HUDController terhubung.");
        }

        private static Canvas CreateOrReplaceHudCanvas()
        {
            GameObject existing = GameObject.Find(CanvasName);
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject go = new GameObject(CanvasName);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateCrosshairPiece(Transform parent, string name, Vector2 pos, Vector2 size, Color fill, Color outlineColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = fill;
            img.raycastTarget = false;

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = outlineColor;
            ol.effectDistance = new Vector2(1f, -1f);
        }

        private static GameObject CreateAnchoredPanel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = MenuUiHelper.CreatePanel(parent, name, min, max, pivot, pos, size, color);
            Image img = go.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;
            return go;
        }

        private static TextMeshProUGUI CreateHudText(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 boxSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.ForceMeshUpdate(true);
            return tmp;
        }

        private static void CreateCrossIcon(Transform parent, Vector2 pos, Color color)
        {
            CreateCrosshairPiece(parent, "Icon_V", Vector2.zero, new Vector2(6f, 18f), color, Color.clear);
            CreateCrosshairPiece(parent, "Icon_H", Vector2.zero, new Vector2(18f, 6f), color, Color.clear);
            foreach (string n in new[] { "Icon_V", "Icon_H" })
            {
                RectTransform rt = parent.Find(n)?.GetComponent<RectTransform>();
                if (rt == null) continue;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                Outline ol = rt.GetComponent<Outline>();
                if (ol != null) Object.DestroyImmediate(ol);
            }
        }

        private static void CreateHpSlider(Transform parent)
        {
            GameObject sliderGo = new GameObject("Slider_HP");
            sliderGo.transform.SetParent(parent, false);
            RectTransform rt = sliderGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(8f, 14f);
            rt.sizeDelta = new Vector2(-42f, 20f);

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.value = 100f;

            CreateAnchoredPanel(sliderGo.transform, "Background", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, MenuUiHelper.ParseHex("#1A221E", Color.black));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.sizeDelta = Vector2.zero;

            GameObject fill = CreateAnchoredPanel(fillArea.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, MenuUiHelper.ParseHex("#22C55E", Color.green));
            slider.fillRect = fill.GetComponent<RectTransform>();
        }

        private static bool EnsureTestWorldActive()
        {
            if (SceneManager.GetActiveScene().path == TestWorldPath) return true;
            if (!File.Exists(TestWorldPath)) return false;
            EditorSceneManager.OpenScene(TestWorldPath, OpenSceneMode.Single);
            return true;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
    }
}
