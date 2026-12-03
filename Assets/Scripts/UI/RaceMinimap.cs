using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Bản đồ nhỏ (minimap) hiển thị đường đua + vị trí các xe trong màn 05_DuaXe
public class RaceMinimap : MonoBehaviour
{
    const float MapXMin = 70f, MapXMax = 230f;
    static Texture2D cachedTexture;

    RectTransform area;
    readonly List<CarController> cars = new List<CarController>();
    readonly List<Image> dots = new List<Image>();

    public static RaceMinimap Create(Transform parent, List<CarController> all)
    {
        var panel = UIHelper.MakePanelAt(parent, "Minimap", new Color(0.045f, 0.052f, 0.066f, 0.90f), new Vector2(1f, 1f),
            new Vector2(-30, -120), new Vector2(272, 660), 30);

        UIHelper.MakeText(panel.transform, "Label", "BẢN ĐỒ", 21, new Vector2(0.5f, 1f), new Vector2(0, -20),
            new Vector2(200, 30), TextAnchor.MiddleCenter, UITheme.Muted, true);
        UIHelper.MakeText(panel.transform, "Sub", "Đường đua", 17, new Vector2(0.5f, 1f), new Vector2(0, -42),
            new Vector2(200, 24), TextAnchor.MiddleCenter, new Color(0.45f, 0.50f, 0.60f));

        var raw = UIHelper.MakeRawImageAt(panel.transform, "MapArea", TrackTexture(), new Vector2(0.5f, 0.5f),
            new Vector2(0, -18), new Vector2(224, 572));

        var mm = panel.gameObject.AddComponent<RaceMinimap>();
        mm.area = raw.rectTransform;

        for (int i = 0; i < all.Count; i++)
        {
            var car = all[i];
            mm.cars.Add(car);
            bool isPlayer = car.isPlayer;
            float size = isPlayer ? 22f : 16f;
            if (isPlayer)
                UIHelper.MakeCircle(mm.area, "DotRing" + i, new Color(1f, 1f, 1f, 0.95f), new Vector2(0f, 0f),
                    Vector2.zero, size + 8f);
            var dot = UIHelper.MakeCircle(mm.area, "Dot" + i,
                isPlayer ? UITheme.Accent : (i == 1 ? new Color(0.16f, 0.42f, 0.80f) : new Color(0.85f, 0.30f, 0.55f)),
                new Vector2(0f, 0f), Vector2.zero, size);
            mm.dots.Add(dot);
        }

        // Chú thích màu
        UIHelper.MakeCircle(panel.transform, "LegendYou", UITheme.Accent, new Vector2(0f, 0f), new Vector2(34, 34), 16);
        UIHelper.MakeText(panel.transform, "LegendYouText", "Bạn", 18, new Vector2(0f, 0f), new Vector2(76, 34),
            new Vector2(90, 24), TextAnchor.MiddleLeft, UITheme.Ink, true);
        UIHelper.MakeCircle(panel.transform, "LegendAI", new Color(0.16f, 0.42f, 0.80f), new Vector2(0f, 0f),
            new Vector2(150, 34), 14);
        UIHelper.MakeText(panel.transform, "LegendAIText", "Đối thủ", 18, new Vector2(0f, 0f), new Vector2(196, 34),
            new Vector2(100, 24), TextAnchor.MiddleLeft, UITheme.Muted);

        mm.Refresh();
        return mm;
    }

    static Texture2D TrackTexture()
    {
        if (cachedTexture != null) return cachedTexture;

        int w = 200, h = 600;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "MinimapTrack",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[w * h];
        Color32 bg = new Color32(17, 20, 27, 255);
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        Color32 edge = new Color32(44, 50, 64, 255);
        Color32 road = new Color32(78, 86, 105, 255);
        for (int y = 0; y < h; y++)
        {
            float z = y / (h - 1f) * TerrainGenerator.SizeZ;
            float x = TerrainGenerator.CenterX(z);
            int cx = Mathf.RoundToInt((x - MapXMin) / (MapXMax - MapXMin) * (w - 1));
            int half = Mathf.RoundToInt(TerrainGenerator.HalfWidth / (MapXMax - MapXMin) * (w - 1));
            for (int dx = -half - 3; dx <= half + 3; dx++)
            {
                int xx = cx + dx;
                if (xx < 0 || xx >= w) continue;
                px[y * w + xx] = edge;
            }
            for (int dx = -half; dx <= half; dx++)
            {
                int xx = cx + dx;
                if (xx < 0 || xx >= w) continue;
                px[y * w + xx] = road;
            }
        }

        DrawBand(px, w, h, TerrainGenerator.StartZ, new Color32(36, 205, 124, 255));
        DrawBand(px, w, h, TerrainGenerator.FinishZ, new Color32(236, 72, 66, 255));

        tex.SetPixels32(px);
        tex.Apply();
        cachedTexture = tex;
        return tex;
    }

    static void DrawBand(Color32[] px, int w, int h, float z, Color32 color)
    {
        int y = Mathf.Clamp(Mathf.RoundToInt(z / TerrainGenerator.SizeZ * (h - 1)), 0, h - 1);
        float x = TerrainGenerator.CenterX(z);
        int cx = Mathf.RoundToInt((x - MapXMin) / (MapXMax - MapXMin) * (w - 1));
        int half = Mathf.RoundToInt(TerrainGenerator.HalfWidth / (MapXMax - MapXMin) * (w - 1));
        for (int yy = y - 2; yy <= y + 2; yy++)
        {
            if (yy < 0 || yy >= h) continue;
            for (int dx = -half; dx <= half; dx++)
            {
                int xx = cx + dx;
                if (xx < 0 || xx >= w) continue;
                px[yy * w + xx] = color;
            }
        }
    }

    Vector2 MapPoint(Vector3 world)
    {
        float u = Mathf.InverseLerp(MapXMin, MapXMax, world.x);
        float v = Mathf.InverseLerp(0f, TerrainGenerator.SizeZ, world.z);
        return new Vector2(u, v);
    }

    void Refresh()
    {
        if (area == null) return;
        float w = area.rect.width, h = area.rect.height;
        for (int i = 0; i < dots.Count && i < cars.Count; i++)
        {
            if (dots[i] == null || cars[i] == null) continue;
            var p = MapPoint(cars[i].transform.position);
            var pos = new Vector2(p.x * w, p.y * h);
            dots[i].rectTransform.anchoredPosition = pos;

            // Vòng trắng của xe người chơi
            if (i == 0)
            {
                var ring = area.Find("DotRing" + i) as RectTransform;
                if (ring != null) ring.anchoredPosition = pos;
            }
        }
    }

    void Update()
    {
        Refresh();
    }
}
