using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

// Bảng màu tối kiểu game đua xe (DriveClub)
public static class UITheme
{
    public static readonly Color Bg = new Color(0.039f, 0.043f, 0.059f);
    public static readonly Color Card = new Color(0.075f, 0.086f, 0.110f, 0.97f);
    public static readonly Color Ink = new Color(0.95f, 0.96f, 0.98f);
    public static readonly Color Muted = new Color(0.58f, 0.63f, 0.71f);
    public static readonly Color Accent = new Color(0.88f, 0.14f, 0.12f);
    public static readonly Color AccentDark = new Color(1f, 0.32f, 0.26f);
    public static readonly Color Green = new Color(0.16f, 0.72f, 0.42f);
    public static readonly Color Blue = new Color(0.22f, 0.45f, 0.95f);
    public static readonly Color Red = new Color(0.88f, 0.14f, 0.12f);
    public static readonly Color Line = new Color(0.14f, 0.16f, 0.21f);
    public static readonly Color Soft = new Color(0.105f, 0.120f, 0.150f);
}

// Các hàm dựng UI bằng code (dùng được cả trong Editor lẫn lúc chạy)
public static class UIHelper
{
    static readonly Dictionary<int, Sprite> roundCache = new Dictionary<int, Sprite>();
    static Sprite circleSprite;
    static Sprite glowSprite;

    public static Font GetFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    public static Canvas CreateCanvas()
    {
        var go = new GameObject("Canvas");
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();
        return c;
    }

    public static void EnsureEventSystem()
    {
#if UNITY_2023_1_OR_NEWER
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
#else
        if (Object.FindObjectOfType<EventSystem>() != null) return;
#endif
        var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        es.AddComponent<InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    // ---------- Sprite sinh bằng code ----------

    // Hình chữ nhật bo góc, dùng chế độ 9-slice nên kéo giãn không méo
    public static Sprite RoundedSprite(int radius)
    {
        radius = Mathf.Clamp(radius, 2, 96);
        if (roundCache.TryGetValue(radius, out var cached) && cached != null) return cached;

        int size = radius * 2 + 8;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "Rounded" + radius
        };
        var px = new Color32[size * size];
        float half = size * 0.5f;
        float inner = half - radius;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - inner, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - inner, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();

        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sp.name = "Rounded" + radius;
        roundCache[radius] = sp;
        return sp;
    }

    public static Sprite CircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "Circle"
        };
        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(half - d - 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        circleSprite.name = "Circle";
        return circleSprite;
    }

    // Vệt sáng tròn mờ (radial gradient) để làm nền glow mềm
    public static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "Glow"
        };
        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / half;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a); // smoothstep cho mềm
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        glowSprite.name = "Glow";
        return glowSprite;
    }

    // Đốm sáng mềm đặt theo anchor
    public static Image MakeGlow(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, float diameter)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(diameter, diameter);
        var img = go.GetComponent<Image>();
        img.sprite = GlowSprite();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Nạp texture PNG trong Resources rồi tạo Sprite (không cần đổi Texture Type)
    public static Sprite LoadSprite(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---------- Tạo phần tử ----------

    public static Image MakeImage(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    // Tấm nền phủ kín theo anchor
    public static Image MakePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, float radius = 24f)
    {
        var img = MakeImage(parent, name, color, anchorMin, anchorMax);
        img.sprite = RoundedSprite(Mathf.RoundToInt(Mathf.Min(radius, 96f)));
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    // Tấm nền đặt theo vị trí + kích thước
    public static Image MakePanelAt(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size,
        float radius = 24f, bool raycast = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = RoundedSprite(Mathf.RoundToInt(Mathf.Min(radius, Mathf.Min(size.x, size.y) * 0.5f)));
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    public static Image MakeCircle(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, float diameter)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(diameter, diameter);
        var img = go.GetComponent<Image>();
        img.sprite = CircleSprite();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image MakeSpriteImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = Color.white;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    public static RawImage MakeRawImageAt(Transform parent, string name, Texture texture, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var raw = go.GetComponent<RawImage>();
        raw.texture = texture;
        raw.color = Color.white;
        raw.raycastTarget = false;
        return raw;
    }

    public static Text MakeText(Transform parent, string name, string text, int size, Vector2 anchor, Vector2 pos, Vector2 sizeDelta,
        TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, bool bold = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var t = go.AddComponent<Text>();
        t.font = GetFont();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = align;
        t.color = color.HasValue ? color.Value : UITheme.Ink;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // Nút chữ nhật (kiểu cũ, giữ để tương thích)
    public static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize = 34)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        var b = go.GetComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.highlightedColor = new Color(0.8f, 0.9f, 1f, 1f);
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        b.colors = cb;
        if (!string.IsNullOrEmpty(label))
            MakeText(go.transform, "Label", label, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return b;
    }

    // Nút bo góc cho giao diện sáng
    public static Button MakePillButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size,
        Color color, Color textColor, int fontSize = 34, bool bold = true)
    {
        var img = MakePanelAt(parent, name, color, anchor, pos, size, Mathf.Min(size.y * 0.5f, 40f), true);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.93f, 0.93f, 0.95f, 1f);
        cb.pressedColor = new Color(0.82f, 0.84f, 0.88f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.70f, 0.70f, 0.70f, 0.6f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        if (!string.IsNullOrEmpty(label))
            MakeText(img.transform, "Label", label, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, textColor, bold);
        return b;
    }
}
