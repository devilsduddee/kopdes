using System.Collections.Generic;
using System.IO;
using Apocalypse62.Core;
using Apocalypse62.Enemy;
using Apocalypse62.Player;
using Apocalypse62.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Wizard untuk memasang WaveManager (Wave 1-10 + 4 spawn point Goa), Damage Flash Vignette,
    /// serta Panel Game Over & Victory ke dalam Game.unity agar gameplay tembak-tembakan langsung siap diuji.
    /// </summary>
    public static class WaveIntegrationWizard
    {
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string RussoSdfPath = "Assets/Fonts/RussoOne-Regular SDF.asset";
        private const string ChakraBoldSdfPath = "Assets/Fonts/ChakraPetch-Bold SDF.asset";
        private const string ChakraSemiSdfPath = "Assets/Fonts/ChakraPetch-SemiBold SDF.asset";

        [MenuItem("+62 Apocalypse/Integration/4. Integrasikan WaveManager & End Screens di Game.unity", false, 83)]
        public static void Step4_WireWaveManagerAndEndScreens()
        {
            if (!File.Exists(GameScenePath))
            {
                Debug.LogError("[+62 Apocalypse] Game.unity tidak ditemukan.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            MenuUiHelper.EnsureEventSystem();

            SceneFlowManager flowManager = EnsureSceneFlowManager();
            HUDController hud = EnsureHudEndScreens(flowManager);
            WaveManager waveManager = SetupWaveManager(hud);
            WirePlayerReferences(waveManager, hud);

            if (waveManager != null) Selection.activeGameObject = waveManager.gameObject;

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.orthographic = false;
                sv.pivot = new Vector3(0f, 3f, 0f);
                sv.rotation = Quaternion.Euler(34f, 20f, 0f);
                sv.size = 46f;
                sv.Repaint();
            }

            EditorSceneManager.SaveScene(scene, GameScenePath);
            Debug.Log("[+62 Apocalypse] Integrasi WaveManager, 4 Goa Spawn, & End Screens selesai di Game.unity.");
        }

        private static SceneFlowManager EnsureSceneFlowManager()
        {
            GameObject go = GameObject.Find("_SceneFlowManager");
            if (go == null) go = new GameObject("_SceneFlowManager");

            SceneFlowManager flow = go.GetComponent<SceneFlowManager>();
            if (flow == null) flow = go.AddComponent<SceneFlowManager>();

            SerializedObject so = new SerializedObject(flow);
            so.FindProperty("gameSceneName").stringValue = "Game";
            so.FindProperty("storySceneName").stringValue = "StoryIntro";
            so.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            so.ApplyModifiedPropertiesWithoutUndo();
            return flow;
        }

        private static WaveManager SetupWaveManager(HUDController hud)
        {
            GameObject wmGo = GameObject.Find("_WaveManager");
            if (wmGo == null) wmGo = new GameObject("_WaveManager");

            WaveManager wm = wmGo.GetComponent<WaveManager>();
            if (wm == null) wm = wmGo.AddComponent<WaveManager>();

            GameObject zombiePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePrefabWizard.ZombiePrefabPath);
            ZombieDataSO petaniData = AssetDatabase.LoadAssetAtPath<ZombieDataSO>(ZombiePrefabWizard.ZombieDataPath);

            List<WaveDataSO> waveList = new List<WaveDataSO>();
            for (int w = 1; w <= 10; w++)
            {
                WaveDataSO wd = AssetDatabase.LoadAssetAtPath<WaveDataSO>($"{ZombiePrefabWizard.WavesFolder}/Wave_{w:D2}.asset");
                if (wd != null) waveList.Add(wd);
            }

            Transform[] spawnPoints = FindGoaSpawnMarkers();
            PlayerHealth playerHealth = Object.FindObjectOfType<PlayerHealth>();
            PlayerMovementTPS playerMove = Object.FindObjectOfType<PlayerMovementTPS>();
            PlayerCombat playerCombat = Object.FindObjectOfType<PlayerCombat>();

            SerializedObject so = new SerializedObject(wm);
            SerializedProperty wavesProp = so.FindProperty("waves");
            wavesProp.ClearArray();
            for (int i = 0; i < waveList.Count; i++)
            {
                wavesProp.InsertArrayElementAtIndex(i);
                wavesProp.GetArrayElementAtIndex(i).objectReferenceValue = waveList[i];
            }

            SerializedProperty spProp = so.FindProperty("spawnPoints");
            spProp.ClearArray();
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                spProp.InsertArrayElementAtIndex(i);
                spProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
            }

            so.FindProperty("fallbackZombiePrefab").objectReferenceValue = zombiePrefab;
            so.FindProperty("fallbackZombieData").objectReferenceValue = petaniData;
            so.FindProperty("playerHealth").objectReferenceValue = playerHealth;
            so.FindProperty("playerMovement").objectReferenceValue = playerMove;
            so.FindProperty("playerCombat").objectReferenceValue = playerCombat;
            so.FindProperty("hudController").objectReferenceValue = hud;
            so.ApplyModifiedPropertiesWithoutUndo();

            return wm;
        }

        private static Transform[] FindGoaSpawnMarkers()
        {
            string[] names = { "Spawn_North", "Spawn_South", "Spawn_East", "Spawn_West" };
            List<Transform> found = new List<Transform>();
            GameObject markers = GameObject.Find("World_Markers");

            foreach (string n in names)
            {
                Transform t = markers != null ? markers.transform.Find(n) : GameObject.Find(n)?.transform;
                if (t != null) found.Add(t);
            }

            return found.ToArray();
        }

        private static void WirePlayerReferences(WaveManager waveManager, HUDController hud)
        {
            PlayerHealth health = Object.FindObjectOfType<PlayerHealth>();
            if (health != null)
            {
                SerializedObject so = new SerializedObject(health);
                so.FindProperty("waveManagerRef").objectReferenceValue = waveManager;
                so.FindProperty("hudControllerRef").objectReferenceValue = hud;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PlayerCombat combat = Object.FindObjectOfType<PlayerCombat>();
            if (combat != null)
            {
                SerializedObject soCombat = new SerializedObject(combat);
                if (soCombat.FindProperty("aimCamera").objectReferenceValue == null && Camera.main != null)
                {
                    soCombat.FindProperty("aimCamera").objectReferenceValue = Camera.main;
                    soCombat.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static HUDController EnsureHudEndScreens(SceneFlowManager flowManager)
        {
            GameObject canvasGo = GameObject.Find("Game_HUD_Canvas");
            if (canvasGo == null) return null;

            HUDController hud = canvasGo.GetComponent<HUDController>();
            if (hud == null) hud = canvasGo.AddComponent<HUDController>();

            DestroyChildIfExists(canvasGo.transform, "HUD_DamageFlash");
            DestroyChildIfExists(canvasGo.transform, "Panel_GameOver");
            DestroyChildIfExists(canvasGo.transform, "Panel_Victory");

            Image flashImg = CreateFullStretchFlash(canvasGo.transform);
            flashImg.transform.SetAsFirstSibling();

            GameObject goPanel = CreateEndOverlayPanel(
                canvasGo.transform,
                "Panel_GameOver",
                "GAME OVER",
                MenuUiHelper.ParseHex("#EF4444", Color.red),
                "BERTAHAN HINGGA WAVE 1 / 10\nSCORE AKHIR: 0000",
                "ULANG DARI WAVE 1",
                flowManager,
                out TextMeshProUGUI goStatsText);

            GameObject vicPanel = CreateEndOverlayPanel(
                canvasGo.transform,
                "Panel_Victory",
                "VICTORY! KEBUN AMAN",
                MenuUiHelper.ParseHex("#22C55E", Color.green),
                "WAVE 10 SELESAI! KEBUN SAWIT AMAN\nTOTAL SCORE: 0000",
                "MAIN LAGI",
                flowManager,
                out TextMeshProUGUI vicStatsText);

            SerializedObject soHud = new SerializedObject(hud);
            soHud.FindProperty("damageFlashOverlay").objectReferenceValue = flashImg;
            soHud.FindProperty("gameOverPanel").objectReferenceValue = goPanel;
            soHud.FindProperty("gameOverStatsText").objectReferenceValue = goStatsText;
            soHud.FindProperty("victoryPanel").objectReferenceValue = vicPanel;
            soHud.FindProperty("victoryStatsText").objectReferenceValue = vicStatsText;
            soHud.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        private static Image CreateFullStretchFlash(Transform parent)
        {
            GameObject go = new GameObject("HUD_DamageFlash");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.937f, 0.267f, 0.267f, 0f);
            img.raycastTarget = false;
            return img;
        }

        private static GameObject CreateEndOverlayPanel(
            Transform parent,
            string panelName,
            string title,
            Color accentColor,
            string defaultStats,
            string retryLabel,
            SceneFlowManager flowManager,
            out TextMeshProUGUI statsTmp)
        {
            TMP_FontAsset russo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RussoSdfPath);
            TMP_FontAsset chakraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraBoldSdfPath);
            TMP_FontAsset chakraSemi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChakraSemiSdfPath);

            GameObject overlay = MenuUiHelper.CreatePanel(
                parent,
                panelName,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                MenuUiHelper.ParseHex("#0F1412", Color.black, 0.88f));

            RectTransform rt = overlay.GetComponent<RectTransform>();
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            GameObject card = MenuUiHelper.CreatePanel(
                overlay.transform,
                "Card",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(640f, 380f),
                MenuUiHelper.ParseHex("#1A221E", Color.black, 0.96f));

            MenuUiHelper.CreatePanel(card.transform, "TopAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 6f), accentColor);
            MenuUiHelper.CreateTmpText(card.transform, "Txt_Title", title, russo, 46f, accentColor, TextAlignmentOptions.Center, 30f, -28f, 580f, 64f);

            statsTmp = MenuUiHelper.CreateTmpText(card.transform, "Txt_Stats", defaultStats, chakraSemi, 22f, MenuUiHelper.ParseHex("#F8FAFC", Color.white), TextAlignmentOptions.Center, 40f, -112f, 560f, 84f);

            Color retryNormal = MenuUiHelper.ParseHex("#EAB308", Color.yellow);
            Color retryHover = MenuUiHelper.ParseHex("#FACC15", Color.yellow);
            Color retryPress = MenuUiHelper.ParseHex("#CA8A04", Color.yellow);
            MenuUiHelper.CreateMenuButton(
                card.transform,
                "Btn_Retry",
                retryLabel,
                chakraBold,
                22f,
                140f,
                -220f,
                360f,
                54f,
                retryNormal,
                retryHover,
                retryPress,
                MenuUiHelper.ParseHex("#0F1412", Color.black),
                Color.clear);

            Color menuNormal = MenuUiHelper.ParseHex("#4D7C0F", Color.green);
            Color menuHover = MenuUiHelper.ParseHex("#65A30D", Color.green);
            Color menuPress = MenuUiHelper.ParseHex("#365314", Color.green);
            MenuUiHelper.CreateMenuButton(
                card.transform,
                "Btn_MainMenu",
                "KEMBALI KE MENU",
                chakraBold,
                20f,
                140f,
                -290f,
                360f,
                50f,
                menuNormal,
                menuHover,
                menuPress,
                MenuUiHelper.ParseHex("#F8FAFC", Color.white),
                MenuUiHelper.ParseHex("#EAB308", Color.yellow));

            Button retryBtn = card.transform.Find("Btn_Retry")?.GetComponent<Button>();
            Button menuBtn = card.transform.Find("Btn_MainMenu")?.GetComponent<Button>();
            if (flowManager != null && retryBtn != null && menuBtn != null)
            {
                UnityEventTools.AddPersistentListener(retryBtn.onClick, new UnityAction(flowManager.LoadGameScene));
                UnityEventTools.AddPersistentListener(menuBtn.onClick, new UnityAction(flowManager.LoadMainMenu));
            }

            overlay.SetActive(false);
            return overlay;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
