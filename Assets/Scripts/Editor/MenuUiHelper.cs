using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Helper pembuatan elemen UI standar Unity Canvas + TextMeshPro untuk wizard Editor.
    /// </summary>
    public static class MenuUiHelper
    {
        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        public static GameObject CreatePanel(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        public static GameObject CreateTopLeftBox(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            return CreatePanel(
                parent, name,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y), new Vector2(w, h), color);
        }

        public static TextMeshProUGUI CreateTmpText(
            Transform parent, string name, string text,
            TMP_FontAsset font, float size, Color color, TextAlignmentOptions align,
            float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableWordWrapping = true;
            tmp.ForceMeshUpdate(true);
            return tmp;
        }

        public static void CreateMenuButton(
            Transform parent, string name, string label,
            TMP_FontAsset font, float fontSize,
            float x, float y, float w, float h,
            Color normalColor, Color hoverColor, Color pressedColor,
            Color textColor, Color leftStripeColor)
        {
            GameObject btnGo = CreateTopLeftBox(parent, name, x, y, w, h, normalColor);
            Button btn = btnGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = hoverColor == Color.clear
                ? Color.white
                : new Color(
                    hoverColor.r / Mathf.Max(normalColor.r, 0.01f),
                    hoverColor.g / Mathf.Max(normalColor.g, 0.01f),
                    hoverColor.b / Mathf.Max(normalColor.b, 0.01f),
                    1f);
            cb.pressedColor = pressedColor;
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            if (leftStripeColor.a > 0.01f)
            {
                CreatePanel(btnGo.transform, "BtnAccent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f), leftStripeColor);
            }

            TextMeshProUGUI tmp = CreateTmpText(btnGo.transform, "Txt_Label", label, font, fontSize, textColor, TextAlignmentOptions.Center, 0f, 0f, w, h);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tmp.rectTransform.anchoredPosition = Vector2.zero;
            tmp.rectTransform.sizeDelta = Vector2.zero;
        }

        public static void RefreshCanvasesAndSave()
        {
            Canvas.ForceUpdateCanvases();
            foreach (TextMeshProUGUI tmp in Object.FindObjectsOfType<TextMeshProUGUI>())
            {
                tmp.ForceMeshUpdate(true);
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        public static Color ParseHex(string hex, Color fallback, float alpha = 1f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color c)) return fallback;
            c.a = alpha;
            return c;
        }
    }
}
