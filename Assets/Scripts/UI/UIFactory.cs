using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Pembuat elemen UI (Canvas, panel, teks, tombol, slider, bar) lewat kode.</summary>
    public static class UIFactory
    {
        public static readonly Color Panel = new Color(0.04f, 0.05f, 0.09f, 0.86f);
        public static readonly Color Accent = new Color(1f, 0.35f, 0.05f, 1f);
        public static readonly Color ButtonColor = new Color(0.12f, 0.15f, 0.23f, 0.95f);
        private static Sprite circle;

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static RectTransform Canvas(string name, Transform parent, int order)
        {
            GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            Canvas c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            CanvasScaler s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)go.transform;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform r = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            return r;
        }

        public static Image Image(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            Image img = Rect("Image", parent, anchor, pos, size).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Vector2 anchor, Vector2 pos,
            Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI t = Rect("Text", parent, anchor, pos, box).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = Color.white;
            t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size,
            UnityAction onClick, Color? color = null, float fontSize = 32f)
        {
            RectTransform r = Rect("Btn_" + label, parent, anchor, pos, size);
            Image img = r.gameObject.AddComponent<Image>();
            img.color = color ?? ButtonColor;
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            b.colors = cb;
            if (onClick != null)
                b.onClick.AddListener(() => { AudioManager.Instance.Play(ProceduralAudio.Click()); onClick(); });
            TextMeshProUGUI t = Text(r, label, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            t.name = "Label";
            r.gameObject.AddComponent<UIHoverScale>();
            return b;
        }

        public static void SetLabel(Button b, string text)
        {
            b.GetComponentInChildren<TextMeshProUGUI>().text = text;
        }

        /// <summary>Bar isi: ubah fill.anchorMax.x lewat SetFill.</summary>
        public static RectTransform Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill)
        {
            Image back = Image(parent, anchor, pos, size, new Color(0f, 0f, 0f, 0.55f));
            RectTransform f = Stretch("Fill", back.transform);
            Image img = f.gameObject.AddComponent<Image>();
            img.color = fill;
            img.raycastTarget = false;
            return f;
        }

        public static void SetFill(RectTransform fill, float value)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        public static Slider Slider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float min, float max,
            float value, UnityAction<float> onChange)
        {
            RectTransform root = Rect("Slider", parent, anchor, pos, size);
            Image back = root.gameObject.AddComponent<Image>();
            back.color = new Color(0f, 0f, 0f, 0.6f);
            RectTransform fill = Stretch("Fill", root);
            fill.gameObject.AddComponent<Image>().color = Accent;
            RectTransform handleArea = Stretch("HandleArea", root);
            RectTransform handle = Rect("Handle", handleArea, Vector2.zero, Vector2.zero, new Vector2(24f, 18f));
            handle.pivot = new Vector2(0.5f, 0.5f);
            Image hi = handle.gameObject.AddComponent<Image>();
            hi.color = Color.white;
            Slider s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = hi;
            s.minValue = min;
            s.maxValue = max;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(onChange);
            return s;
        }

        public static Sprite Circle()
        {
            if (circle != null) return circle;
            const int n = 128;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(63f - d)));
                }
            t.Apply();
            circle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return circle;
        }
    }
}
