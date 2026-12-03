using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Tạo trường đua nhựa: mặt đường asphalt, lề đỏ/trắng, vạch trắng, lan can,
// biển quảng cáo, khán đài, lốp bảo vệ, tuabin gió và cảnh quan 4 vùng.
public static class TerrainGenerator
{
    public const float SizeX = 300f, SizeZ = 900f, MaxHeight = 60f;
    public const float StartZ = 30f, FinishZ = 850f, HalfWidth = 7.6f;
    public const float CurbWidth = 1.0f;

    static readonly float[] Ramps = { 160f, 380f, 620f };   // 3 đoạn dốc thoải

    // Đường tim của đường đua (uốn lượn trái - phải)
    public static float CenterX(float z) { return 150f + 45f * Mathf.Sin(z / 95f) + 12f * Mathf.Sin(z / 37f + 1f); }
    public static float Slope(float z) { return (CenterX(z + 1f) - CenterX(z - 1f)) * 0.5f; }
    public static float HeadingDeg(float z) { return Mathf.Atan(Slope(z)) * Mathf.Rad2Deg; }

    static float Gauss(float z, float c, float a, float s) { float d = (z - c) / s; return a * Mathf.Exp(-d * d * 0.5f); }

    public static float TrackHeight(float z)
    {
        float h = 6f;
        foreach (var c in Ramps) h += Gauss(z, c, 5f, 26f);
        return h;
    }

    public static float GroundY(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t == null ? 0f : t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    // X của một điểm lệch ngang w so với tim đường (w dương = bên phải)
    static float LateralX(float z, float w)
    {
        float sl = Slope(z);
        float norm = 1f / Mathf.Sqrt(1f + sl * sl);
        return CenterX(z) + w / Mathf.Max(norm, 0.2f);
    }

    static Vector3 RoadPoint(float z, float w, float up)
    {
        return new Vector3(LateralX(z, w), TrackHeight(z) + up, z);
    }

    static Texture2D NoiseTex(Color c, float variation, int seed)
    {
        int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGB24, true);
        var rnd = new System.Random(seed);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float k = Mathf.Lerp(1f - variation, 1f + variation * 0.5f, Mathf.PerlinNoise(x * 0.15f + seed, y * 0.15f));
                k *= 1f + ((float)rnd.NextDouble() - 0.5f) * variation * 0.5f;
                tex.SetPixel(x, y, new Color(c.r * k, c.g * k, c.b * k));
            }
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply();
        return tex;
    }

    // Nhựa đường: nền xám đậm + đốm sỏi nhỏ
    static Texture2D AsphaltTex()
    {
        int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGB24, true);
        var rnd = new System.Random(7);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float grain = (float)rnd.NextDouble() * 0.10f;
                float patch = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.06f;
                float k = 0.27f + grain + patch;
                tex.SetPixel(x, y, new Color(k, k, k * 1.03f));
            }
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply();
        return tex;
    }

    // type: 0 Sa mạc, 1 Rừng, 2 Đồi núi, 3 Mưa
    public static Terrain Build(int type)
    {
        type = Mathf.Clamp(type, 0, 3);
        Color[] ground =
        {
            new Color(0.52f, 0.47f, 0.33f),   // sa mạc: cỏ khô + cát
            new Color(0.22f, 0.40f, 0.18f),   // rừng: cỏ xanh
            new Color(0.34f, 0.38f, 0.30f),   // đồi núi: cỏ xám
            new Color(0.18f, 0.30f, 0.18f)    // mưa: cỏ ẩm tối
        };
        float[] amps = { 2.2f, 3.2f, 4.6f, 2.0f };
        float amp = amps[type];

        int res = 1025;
        var h = new float[res, res];
        for (int zi = 0; zi < res; zi++)
        {
            float z = zi / (res - 1f) * SizeZ;
            float cx = CenterX(z), sl = Slope(z), th = TrackHeight(z);
            float norm = 1f / Mathf.Sqrt(1f + sl * sl);
            for (int xi = 0; xi < res; xi++)
            {
                float x = xi / (res - 1f) * SizeX;
                float d = Mathf.Abs(x - cx) * norm;
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HalfWidth + 3f, HalfWidth + 30f, d));
                float noise = Mathf.PerlinNoise(x * 0.018f + 11.3f, z * 0.018f + 7.7f) * amp
                            + Mathf.PerlinNoise(x * 0.06f, z * 0.06f) * amp * 0.18f;
                float edge = Mathf.Min(Mathf.Min(x, SizeX - x), Mathf.Min(z, SizeZ - z));
                float outside = 8f + noise + Mathf.InverseLerp(HalfWidth + 12f, HalfWidth + 70f, d) * amp * 0.7f
                              + Mathf.InverseLerp(45f, 0f, edge) * 16f;
                h[zi, xi] = Mathf.Clamp01(Mathf.Lerp(th, outside, w) / MaxHeight);
            }
        }

        var td = new TerrainData();
        td.heightmapResolution = res;
        td.size = new Vector3(SizeX, MaxHeight, SizeZ);
        td.SetHeights(0, 0, h);

        var l0 = new TerrainLayer { diffuseTexture = NoiseTex(ground[type], 0.28f, 3), tileSize = new Vector2(10, 10) };
        var l1 = new TerrainLayer { diffuseTexture = NoiseTex(new Color(0.30f, 0.31f, 0.33f), 0.18f, 9), tileSize = new Vector2(6, 6) };
        td.terrainLayers = new[] { l0, l1 };
        int ar = 512;
        td.alphamapResolution = ar;
        var a = new float[ar, ar, 2];
        for (int zi = 0; zi < ar; zi++)
        {
            float z = zi / (ar - 1f) * SizeZ;
            float cx = CenterX(z), sl = Slope(z);
            float norm = 1f / Mathf.Sqrt(1f + sl * sl);
            for (int xi = 0; xi < ar; xi++)
            {
                float x = xi / (ar - 1f) * SizeX;
                float d = Mathf.Abs(x - cx) * norm;
                float t = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HalfWidth - 1f, HalfWidth + 3f, d));
                a[zi, xi, 0] = 1f - t; a[zi, xi, 1] = t;
            }
        }
        td.SetAlphamaps(0, 0, a);

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Terrain";
        var terrain = go.GetComponent<Terrain>();
        if (GraphicsSettings.currentRenderPipeline != null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (sh != null) terrain.materialTemplate = new Material(sh);
        }

        AddBounds();
        AddProps(type, terrain);
        BuildRaceTrack();
        AddGuardRails();
        AddBillboards();
        AddGrandstands();
        AddTireBarriers();
        AddWindTurbines(terrain);

        if (type == 1 || type == 3)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = type == 1 ? 0.004f : 0.006f;
            RenderSettings.fogColor = type == 1 ? new Color(0.62f, 0.72f, 0.66f) : new Color(0.48f, 0.52f, 0.55f);
        }
        else
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0016f;
            RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.84f);
        }
        return terrain;
    }

    // ---------- Mặt đường + lề + vạch ----------

    static void BuildRaceTrack()
    {
        var root = new GameObject("RaceTrack").transform;

        var asphalt = MakeRoadMaterial();
        AddStripMesh(root, "Asphalt", -HalfWidth, HalfWidth, 0.05f, asphalt, 15f);
        AddStripMesh(root, "LineL", -HalfWidth + 0.42f, -HalfWidth + 0.60f, 0.062f, MatHelper.MakePaint(new Color(0.92f, 0.92f, 0.90f)), 0f);
        AddStripMesh(root, "LineR", HalfWidth - 0.60f, HalfWidth - 0.42f, 0.062f, MatHelper.MakePaint(new Color(0.92f, 0.92f, 0.90f)), 0f);

        BuildCurbs(root);
    }

    static Material MakeRoadMaterial()
    {
        var m = new Material(Shader.Find("Standard"));
        m.mainTexture = AsphaltTex();
        m.mainTextureScale = new Vector2(3f, 90f);
        m.color = new Color(0.86f, 0.86f, 0.88f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.30f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f);
        return m;
    }

    static void AddStripMesh(Transform parent, string name, float wA, float wB, float up, Material mat, float uvScale)
    {
        const float step = 2.5f;
        int rows = Mathf.CeilToInt(SizeZ / step) + 1;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int i = 0; i < rows; i++)
        {
            float z = Mathf.Min(i * step, SizeZ);
            verts.Add(RoadPoint(z, wA, up));
            verts.Add(RoadPoint(z, wB, up));
            uvs.Add(new Vector2(0f, z / Mathf.Max(uvScale, 1f)));
            uvs.Add(new Vector2(1f, z / Mathf.Max(uvScale, 1f)));        }
        for (int i = 0; i < rows - 1; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        var mesh = new Mesh(); mesh.name = name;
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void BuildCurbs(Transform root)
    {
        var mats = new[]
        {
            MatHelper.MakePaint(new Color(0.82f, 0.08f, 0.06f)),
            MatHelper.MakePaint(new Color(0.93f, 0.93f, 0.91f))
        };
        for (int side = -1; side <= 1; side += 2)
            for (int color = 0; color < 2; color++)
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                const float seg = 3f;
                int count = Mathf.CeilToInt(SizeZ / seg);
                for (int i = 0; i < count; i++)
                {
                    if ((i & 1) != color) continue;
                    float z0 = i * seg, z1 = Mathf.Min(z0 + seg, SizeZ);
                    float wi = side * HalfWidth;
                    float wo = side * (HalfWidth + CurbWidth);
                    // mặt trên
                    int a = verts.Count;
                    verts.Add(RoadPoint(z0, wi, 0.12f));
                    verts.Add(RoadPoint(z0, wo, 0.20f));
                    verts.Add(RoadPoint(z1, wi, 0.12f));
                    verts.Add(RoadPoint(z1, wo, 0.20f));
                    if (side > 0)
                    {
                        tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                        tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
                        tris.Add(a + 1); tris.Add(a + 3); tris.Add(a + 2);
                    }
                    // mặt ngoài (dốc xuống)
                    int b = verts.Count;
                    verts.Add(RoadPoint(z0, wo, 0.20f));
                    verts.Add(RoadPoint(z0, side * (HalfWidth + CurbWidth + 0.30f), 0.0f));
                    verts.Add(RoadPoint(z1, wo, 0.20f));
                    verts.Add(RoadPoint(z1, side * (HalfWidth + CurbWidth + 0.30f), 0.0f));
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
                var mesh = new Mesh(); mesh.name = "Curb" + side + color;
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject("Curb" + side + color, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = mats[color];
            }
    }

    // ---------- Lan can + cột ----------

    static void AddGuardRails()
    {
        var root = new GameObject("GuardRails").transform;
        var metal = MatHelper.MakeMetal(new Color(0.62f, 0.64f, 0.68f), 0.75f);
        var dark = MatHelper.MakeMetal(new Color(0.34f, 0.36f, 0.40f), 0.55f);

        for (int side = -1; side <= 1; side += 2)
        {
            float w = side * (HalfWidth + 5.2f);
            const float step = 3f;
            int rows = Mathf.CeilToInt(SizeZ / step) + 1;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < rows; i++)
            {
                float z = Mathf.Min(i * step, SizeZ);
                verts.Add(RoadPoint(z, w, 0.62f));
                verts.Add(RoadPoint(z, w, 0.98f));
            }
            for (int i = 0; i < rows - 1; i++)
            {
                int a = i * 2;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
                // mặt sau để nhìn từ ngoài đường
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a);
                tris.Add(a + 3); tris.Add(a + 2); tris.Add(a + 1);
            }
            var mesh = new Mesh(); mesh.name = "Rail" + side;
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Rail" + side, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = metal;

            for (float z = 8f; z < SizeZ - 4f; z += 12f)
            {
                float x = LateralX(z, w);
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "RailPost";
                post.transform.SetParent(root, false);
                post.transform.position = new Vector3(x, TrackHeight(z) + 0.38f, z);
                post.transform.localScale = new Vector3(0.14f, 0.80f, 0.14f);
                post.GetComponent<Renderer>().sharedMaterial = dark;
                Object.Destroy(post.GetComponent<Collider>());
            }
        }
    }

    // ---------- Biển quảng cáo ----------

    static void AddBillboards()
    {
        var root = new GameObject("Billboards").transform;
        var boardMat = MatHelper.MakePaint(new Color(0.07f, 0.07f, 0.08f));
        var yellow = new Color(0.98f, 0.78f, 0.10f);
        var font = UIHelper.GetFont();
        string[] texts = { "PREMIUM", "DUA XE 3D", "OFF-ROAD", "PREMIUM", "TOC DO", "DUA XE 3D", "PREMIUM", "OFF-ROAD" };
        float[] zs = { 95f, 175f, 260f, 340f, 470f, 560f, 690f, 790f };

        for (int i = 0; i < texts.Length; i++)
        {
            int side = (i % 2 == 0) ? -1 : 1;
            float z = zs[i];
            float w = side * (HalfWidth + 7.5f);
            float x = LateralX(z, w);
            float y = TrackHeight(z) + 2.4f;
            var board = new GameObject("Board" + i);
            board.transform.SetParent(root, false);
            board.transform.position = new Vector3(x, y, z);
            board.transform.rotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);

            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Panel";
            back.transform.SetParent(board.transform, false);
            back.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            back.transform.localScale = new Vector3(8.2f, 2.3f, 0.14f);
            back.GetComponent<Renderer>().sharedMaterial = boardMat;
            Object.Destroy(back.GetComponent<Collider>());

            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "Stripe";
            stripe.transform.SetParent(board.transform, false);
            stripe.transform.localPosition = new Vector3(0f, -1.10f, 0.02f);
            stripe.transform.localScale = new Vector3(8.2f, 0.14f, 0.04f);
            stripe.GetComponent<Renderer>().sharedMaterial = MatHelper.MakeEmissive(yellow, 0.8f);
            Object.Destroy(stripe.GetComponent<Collider>());

            var txt = new GameObject("Text");
            txt.transform.SetParent(board.transform, false);
            txt.transform.localPosition = new Vector3(0f, 0.02f, -0.01f);
            var tm = txt.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = texts[i];
            tm.fontSize = 90;
            tm.characterSize = 0.055f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = yellow;
            tm.fontStyle = FontStyle.Bold;
            var mr = txt.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;

            var txt2 = new GameObject("TextBack");
            txt2.transform.SetParent(board.transform, false);
            txt2.transform.localPosition = new Vector3(0f, 0.02f, 0.26f);
            txt2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm2 = txt2.AddComponent<TextMesh>();
            tm2.font = font;
            tm2.text = texts[i];
            tm2.fontSize = 90;
            tm2.characterSize = 0.055f;
            tm2.anchor = TextAnchor.MiddleCenter;
            tm2.alignment = TextAlignment.Center;
            tm2.color = yellow;
            tm2.fontStyle = FontStyle.Bold;
            txt2.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }

    // ---------- Khán đài ----------

    static void AddGrandstands()
    {
        var root = new GameObject("Grandstands").transform;
        Color[] seatColors = { new Color(0.16f, 0.32f, 0.65f), new Color(0.72f, 0.14f, 0.12f), new Color(0.85f, 0.72f, 0.15f) };
        var fanMats = new Material[5];
        for (int i = 0; i < fanMats.Length; i++)
        {
            Color c = i == 0 ? new Color(0.90f, 0.90f, 0.92f) : i == 1 ? new Color(0.20f, 0.32f, 0.62f)
                    : i == 2 ? new Color(0.74f, 0.16f, 0.12f) : i == 3 ? new Color(0.88f, 0.70f, 0.12f)
                    : new Color(0.16f, 0.16f, 0.18f);
            fanMats[i] = MatHelper.MakePlastic(c, 0.3f);
        }
        float[] zs = { 150f, 430f, 700f };

        for (int s = 0; s < zs.Length; s++)
        {
            int side = (s % 2 == 0) ? -1 : 1;
            float z = zs[s];
            float w = side * (HalfWidth + 22f);
            float x = LateralX(z, w);
            float baseY = TrackHeight(z);
            var stand = new GameObject("Stand" + s);
            stand.transform.SetParent(root, false);
            stand.transform.position = new Vector3(x, baseY, z);
            stand.transform.rotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);

            // Nền
            BoxPart(stand.transform, "Base", new Vector3(13f, 1.2f, 56f), new Vector3(0f, 0.6f, 0f),
                MatHelper.MakePlastic(new Color(0.44f, 0.44f, 0.46f), 0.25f));
            // Bậc khán đài + ghế + khán giả
            for (int r = 0; r < 6; r++)
            {
                float yy = 1.2f + r * 0.55f;
                float zz = 4.2f - r * 1.15f;
                BoxPart(stand.transform, "Step" + r, new Vector3(4.6f, 0.55f, 56f), new Vector3(zz, yy, 0f),
                    MatHelper.MakePlastic(new Color(0.55f, 0.56f, 0.58f), 0.25f));
                BoxPart(stand.transform, "Seats" + r, new Vector3(0.85f, 0.20f, 54f), new Vector3(zz + 1.4f, yy + 0.35f, 0f),
                    MatHelper.MakePlastic(seatColors[r % seatColors.Length], 0.3f));
                for (int p = 0; p < 12; p++)
                {
                    float pz = -24f + p * 4.2f;
                    BoxPart(stand.transform, "Fan" + r + "_" + p, new Vector3(0.40f, 0.52f, 0.42f),
                        new Vector3(zz + 1.4f, yy + 0.71f, pz), fanMats[(r * 3 + p) % fanMats.Length]);
                }
            }
            // Mái + cột
            for (int c = 0; c < 5; c++)
            {
                float zz = -24f + c * 12f;
                BoxPart(stand.transform, "Col" + c, new Vector3(0.30f, 8.5f, 0.30f), new Vector3(5.0f, 4.6f, zz),
                    MatHelper.MakeMetal(new Color(0.35f, 0.37f, 0.40f), 0.5f));
            }
            BoxPart(stand.transform, "Roof", new Vector3(9.0f, 0.30f, 58f), new Vector3(2.0f, 8.9f, 0f),
                MatHelper.MakePaint(new Color(0.72f, 0.74f, 0.78f)));
        }
    }

    static void BoxPart(Transform parent, string name, Vector3 size, Vector3 pos, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Object.Destroy(g.GetComponent<Collider>());
    }

    // ---------- Lốp bảo vệ ở góc cua ----------

    static void AddTireBarriers()
    {
        var root = new GameObject("TireBarriers").transform;
        var rubber = MatHelper.MakeRubber();
        var band = MatHelper.MakePaint(new Color(0.92f, 0.92f, 0.90f));
        float[] zs = { 250f, 355f, 500f, 655f, 780f };
        for (int i = 0; i < zs.Length; i++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if ((i + (side > 0 ? 1 : 0)) % 2 != 0) continue;
                float z = zs[i] + side * 7f;
                float w = side * (HalfWidth + 2.6f);
                float x = LateralX(z, w);
                float y = TrackHeight(z);
                for (int k = 0; k < 3; k++)
                {
                    var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    t.name = "TireStack";
                    t.transform.SetParent(root, false);
                    t.transform.position = new Vector3(x, y + 0.20f + k * 0.36f, z);
                    t.transform.localScale = new Vector3(1.25f, 0.35f, 1.25f);
                    t.GetComponent<Renderer>().sharedMaterial = k == 1 ? band : rubber;
                    Object.Destroy(t.GetComponent<Collider>());
                }
            }
        }
    }

    // ---------- Tuabin gió xa ----------

    static void AddWindTurbines(Terrain terrain)
    {
        var root = new GameObject("WindTurbines").transform;
        var white = MatHelper.MakePaint(new Color(0.86f, 0.87f, 0.88f));
        Vector3[] spots = { new Vector3(40f, 0f, 210f), new Vector3(50f, 0f, 520f), new Vector3(255f, 0f, 330f), new Vector3(250f, 0f, 680f) };
        foreach (var s in spots)
        {
            float y = terrain.SampleHeight(new Vector3(s.x, 0f, s.z));
            var g = new GameObject("Turbine");
            g.transform.SetParent(root, false);
            g.transform.position = new Vector3(s.x, y, s.z);

            var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tower.name = "Tower";
            tower.transform.SetParent(g.transform, false);
            tower.transform.localPosition = new Vector3(0f, 19f, 0f);
            tower.transform.localScale = new Vector3(2.4f, 19f, 2.4f);
            tower.GetComponent<Renderer>().sharedMaterial = white;
            Object.Destroy(tower.GetComponent<Collider>());

            var hub = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hub.name = "Hub";
            hub.transform.SetParent(g.transform, false);
            hub.transform.localPosition = new Vector3(0f, 38f, 0f);
            hub.transform.localScale = Vector3.one * 2.2f;
            hub.GetComponent<Renderer>().sharedMaterial = white;
            Object.Destroy(hub.GetComponent<Collider>());

            for (int b = 0; b < 3; b++)
            {
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.name = "Blade" + b;
                blade.transform.SetParent(g.transform, false);
                blade.transform.localPosition = new Vector3(0f, 38f, 0f);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, b * 120f + 18f);
                var piv = new GameObject("BladePivot").transform;
                piv.SetParent(blade.transform, false);
                piv.localPosition = new Vector3(0f, 8f, 0f);
                blade.transform.localScale = new Vector3(0.55f, 16f, 0.12f);
                blade.transform.localPosition += blade.transform.up * 8f;
                blade.GetComponent<Renderer>().sharedMaterial = white;
                Object.Destroy(blade.GetComponent<Collider>());
            }
        }
    }

    // ---------- Vật thể cảnh quan ----------

    static void AddBounds()
    {
        var root = new GameObject("InvisibleWalls");
        Vector3[] pos = { new Vector3(SizeX / 2, 30, -2), new Vector3(SizeX / 2, 30, SizeZ + 2), new Vector3(-2, 30, SizeZ / 2), new Vector3(SizeX + 2, 30, SizeZ / 2) };
        Vector3[] size = { new Vector3(SizeX, 80, 4), new Vector3(SizeX, 80, 4), new Vector3(4, 80, SizeZ), new Vector3(4, 80, SizeZ) };
        for (int i = 0; i < 4; i++)
        {
            var w = new GameObject("Wall" + i); w.transform.SetParent(root.transform);
            w.transform.position = pos[i];
            w.AddComponent<BoxCollider>().size = size[i];
        }
    }

    static void AddProps(int type, Terrain terrain)
    {
        var root = new GameObject("Props").transform;
        var rnd = new System.Random(42);
        int count = type == 1 ? 220 : type == 2 ? 150 : type == 0 ? 110 : 70;
        for (int i = 0; i < count; i++)
        {
            float x = 6f + (float)rnd.NextDouble() * (SizeX - 12f), z = 6f + (float)rnd.NextDouble() * (SizeZ - 12f);
            float sl = Slope(z);
            float d = Mathf.Abs(x - CenterX(z)) / Mathf.Sqrt(1f + sl * sl);
            if (d < HalfWidth + 16f) continue;   // chừa khoảng trống quanh đường đua
            float y = terrain.SampleHeight(new Vector3(x, 0, z));
            float s = 0.7f + (float)rnd.NextDouble() * 1.1f;
            if (type == 1)   // cây
            {
                Prop(PrimitiveType.Cylinder, root, new Vector3(x, y + 2.5f * s, z), new Vector3(0.7f, 2.5f, 0.7f) * s, new Color(0.35f, 0.22f, 0.1f), true);
                Prop(PrimitiveType.Sphere, root, new Vector3(x, y + 6.2f * s, z), Vector3.one * 4.5f * s, new Color(0.12f, 0.38f, 0.12f), false);
            }
            else if (type == 0 && i % 3 != 0)   // xương rồng
                Prop(PrimitiveType.Capsule, root, new Vector3(x, y + 2f * s, z), new Vector3(0.9f, 2.2f, 0.9f) * s, new Color(0.2f, 0.5f, 0.2f), true);
            else   // đá
                Prop(PrimitiveType.Sphere, root, new Vector3(x, y + 0.6f * s, z), new Vector3(2.5f, 1.6f, 2.2f) * s * (type == 2 ? 1.8f : 1f),
                     type == 3 ? new Color(0.28f, 0.2f, 0.14f) : new Color(0.5f, 0.48f, 0.45f), true);
        }
    }

    static GameObject Prop(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, bool collider)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(parent);
        g.transform.position = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = MatHelper.Make(c);
        if (!collider) { var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col); }
        return g;
    }
}
