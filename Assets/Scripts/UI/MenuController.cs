using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Scene 01_MenuChinh - giao diện tối kiểu game đua xe
public class MenuController : MonoBehaviour
{
    Button playBtn, quitBtn, settingsBtn, controlsBtn, garageBtn, logBtn;
    GameObject settingsPanel, controlsPanel;

    public void Build()
    {
        var canvas = UIHelper.CreateCanvas();
        var r = canvas.transform;
        var icon = UIHelper.LoadSprite("Images/Icon");
        var hero = UIHelper.LoadSprite("Images/Cars/Lamborghini");

        UIHelper.MakeImage(r, "Background", UITheme.Bg, Vector2.zero, Vector2.one);
        UIHelper.MakeGlow(r, "GlowA", new Color(0.88f, 0.14f, 0.12f, 0.22f), new Vector2(0.68f, 0.46f), Vector2.zero, 1400);
        UIHelper.MakeGlow(r, "GlowB", new Color(0.14f, 0.22f, 0.42f, 0.35f), new Vector2(0.16f, 0.14f), Vector2.zero, 1300);

        if (hero != null)
            UIHelper.MakeSpriteImage(r, "Hero", hero, new Vector2(0.5f, 0.5f), new Vector2(430, 40), new Vector2(560, 560));

        // ---------- Thanh điều hướng trên ----------
        var top = UIHelper.MakePanelAt(r, "TopBar", new Color(0.052f, 0.060f, 0.076f, 0.99f),
            new Vector2(0.5f, 1f), new Vector2(0, -33), new Vector2(1920, 66), 0);
        var t = top.transform;
        if (icon != null)
            UIHelper.MakeSpriteImage(t, "Logo", icon, new Vector2(0f, 1f), new Vector2(26, -15), new Vector2(36, 36));

        var brand = UIHelper.MakeText(t, "LogoText", "ĐUA XE", 23, new Vector2(0f, 1f), new Vector2(72, -18),
            new Vector2(180, 30), TextAnchor.MiddleLeft, UITheme.Ink, true);
        brand.fontStyle = FontStyle.BoldAndItalic;
        var brand3d = UIHelper.MakeText(t, "Logo3D", "3D", 23, new Vector2(0f, 1f), new Vector2(196, -18),
            new Vector2(60, 30), TextAnchor.MiddleLeft, UITheme.Accent, true);
        brand3d.fontStyle = FontStyle.BoldAndItalic;

        settingsBtn = NavItem(t, "CÀI ĐẶT", 500, false, ToggleSettings);
        controlsBtn = NavItem(t, "ĐIỀU KHIỂN", 650, false, ToggleControls);
        garageBtn = NavItem(t, "GARAGE", 830, false, () => SceneManager.LoadScene(SceneNames.ChonXe));
        logBtn = NavItem(t, "NHẬT KÝ", 970, false, () => SceneManager.LoadScene(SceneNames.KetQua));
        NavItem(t, "ĐUA XE", 360, true, () => SceneManager.LoadScene(SceneNames.ChonXe));

        // nút thông tin tròn bên phải
        var infoDot = UIHelper.MakeCircle(t, "InfoDot", UITheme.Soft, new Vector2(1f, 0.5f), new Vector2(-34, 0), 32);
        UIHelper.MakeText(infoDot.transform, "InfoText", "i", 20, new Vector2(0.5f, 0.5f), new Vector2(0, 1),
            new Vector2(32, 32), TextAnchor.MiddleCenter, UITheme.Muted, true);

        // ---------- Panel cài đặt / điều khiển ----------
        settingsPanel = BuildPanel(r, "CÀI ĐẶT", new[]
        {
            new[] { "Hồ sơ", "Mặc định" },
            new[] { "Tốc độ khung hình", "60" },
            new[] { "Cửa sổ", "Toàn màn hình" },
            new[] { "Bộ đếm FPS", "Tắt" },
            new[] { "Chất lượng đồ hoạ", "Cao" }
        });
        controlsPanel = BuildPanel(r, "ĐIỀU KHIỂN", new[]
        {
            new[] { "W / S", "Tiến / lùi" },
            new[] { "A / D", "Lái trái / phải" },
            new[] { "Space", "Phanh" },
            new[] { "Shift", "Nitro" },
            new[] { "R", "Dựng xe khi lật" },
            new[] { "Esc", "Về menu" }
        });
        settingsPanel.SetActive(false);
        controlsPanel.SetActive(false);

        // ---------- Khối tiêu đề dưới trái ----------
        UIHelper.MakeText(r, "Edition", "PHIÊN BẢN 1.0.0   •   UNITY 6", 18, new Vector2(0f, 0f), new Vector2(66, 276),
            new Vector2(700, 26), TextAnchor.MiddleLeft, UITheme.Muted, true);

        var title = UIHelper.MakeText(r, "Title", "ĐUA XE ĐỊA HÌNH 3D", 88, new Vector2(0f, 0f), new Vector2(62, 156),
            new Vector2(1300, 110), TextAnchor.MiddleLeft, UITheme.Ink, true);
        title.fontStyle = FontStyle.BoldAndItalic;

        var sub = UIHelper.MakeText(r, "Subtitle", "SUPERCAR CIRCUIT", 22, new Vector2(0f, 0f), new Vector2(66, 112),
            new Vector2(700, 30), TextAnchor.MiddleLeft, UITheme.Accent, true);
        sub.fontStyle = FontStyle.BoldAndItalic;

        UIHelper.MakePanelAt(r, "TitleBar", UITheme.Accent, new Vector2(0f, 0f), new Vector2(34, 210),
            new Vector2(5, 96), 2);

        // ---------- Thanh trạng thái dưới ----------
        var bottom = UIHelper.MakePanelAt(r, "BottomBar", new Color(0.047f, 0.054f, 0.067f, 0.99f),
            new Vector2(0.5f, 0f), new Vector2(0, 38), new Vector2(1920, 76), 0);
        var b = bottom.transform;

        UIHelper.MakeText(b, "Ver", "v1.0.0", 18, new Vector2(0f, 0.5f), new Vector2(40, 0),
            new Vector2(90, 30), TextAnchor.MiddleLeft, UITheme.Ink, true);

        float x = 140f;
        x = StatusItem(b, x, UITheme.Green, "Đã lưu");
        x = StatusItem(b, x, UITheme.Green, "Sẵn sàng");
        x = StatusItem(b, x, new Color(1f, 0.72f, 0.18f), "Cần cấu hình khi chơi");

        UIHelper.MakeText(b, "Keys", "W/S  A/D   Space   Shift   R", 17, new Vector2(0f, 0.5f), new Vector2(760, 0),
            new Vector2(520, 28), TextAnchor.MiddleLeft, new Color(0.45f, 0.50f, 0.60f));

        quitBtn = UIHelper.MakePillButton(b, "Btn_Quit", "THOÁT", new Vector2(1f, 0.5f), new Vector2(-330, 0),
            new Vector2(130, 48), UITheme.Soft, UITheme.Muted, 17, true);

        playBtn = UIHelper.MakePillButton(b, "Btn_Play", "CHƠI  ▶", new Vector2(1f, 0.5f), new Vector2(-30, 0),
            new Vector2(250, 56), UITheme.Accent, Color.white, 24, true);
    }

    Button NavItem(Transform parent, string label, float x, bool active, System.Action action)
    {
        var hit = UIHelper.MakePanelAt(parent, "Nav_" + label, new Color(0f, 0f, 0f, 0f), new Vector2(0f, 1f),
            new Vector2(x, -14), new Vector2(160, 38), 6, true);
        var btn = hit.gameObject.AddComponent<Button>();
        btn.targetGraphic = hit;
        UIHelper.MakeText(hit.transform, "Label", label, 17, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(160, 24), TextAnchor.MiddleCenter, active ? UITheme.Ink : UITheme.Muted, true);
        if (active)
            UIHelper.MakePanelAt(hit.transform, "Underline", UITheme.Accent, new Vector2(0.5f, 0f), new Vector2(0, 0),
                new Vector2(46, 3), 2);
        btn.onClick.AddListener(() => action());
        return btn;
    }

    float StatusItem(Transform parent, float x, Color dot, string text)
    {
        UIHelper.MakeCircle(parent, "Dot_" + text, dot, new Vector2(0f, 0.5f), new Vector2(x, 0), 10);
        var t = UIHelper.MakeText(parent, "Txt_" + text, text, 17, new Vector2(0f, 0.5f), new Vector2(x + 16, 0),
            new Vector2(300, 28), TextAnchor.MiddleLeft, UITheme.Muted);
        float w = t.preferredWidth;
        return x + 16f + w + 28f;
    }

    GameObject BuildPanel(Transform parent, string title, string[][] rows)
    {
        float h = 76 + rows.Length * 44 + 24;
        var panel = UIHelper.MakePanelAt(parent, "Panel_" + title, new Color(0.047f, 0.054f, 0.067f, 0.98f),
            new Vector2(1f, 1f), new Vector2(-40, -84), new Vector2(540, h), 10);
        var p = panel.transform;

        UIHelper.MakeText(p, "Head", title, 20, new Vector2(0f, 1f), new Vector2(26, -22),
            new Vector2(400, 30), TextAnchor.MiddleLeft, UITheme.Ink, true);
        UIHelper.MakePanelAt(p, "HeadLine", UITheme.Line, new Vector2(0.5f, 1f), new Vector2(0, -56),
            new Vector2(488, 1), 0);

        for (int i = 0; i < rows.Length; i++)
        {
            float y = -76 - i * 44;
            UIHelper.MakeText(p, "K" + i, rows[i][0], 18, new Vector2(0f, 1f), new Vector2(26, y),
                new Vector2(260, 30), TextAnchor.MiddleLeft, UITheme.Muted);
            UIHelper.MakeText(p, "V" + i, rows[i][1], 18, new Vector2(1f, 1f), new Vector2(-26, y),
                new Vector2(260, 30), TextAnchor.MiddleRight, UITheme.Ink, true);
        }
        return panel.gameObject;
    }

    void ToggleSettings()
    {
        bool show = !settingsPanel.activeSelf;
        settingsPanel.SetActive(show);
        if (show) controlsPanel.SetActive(false);
    }

    void ToggleControls()
    {
        bool show = !controlsPanel.activeSelf;
        controlsPanel.SetActive(show);
        if (show) settingsPanel.SetActive(false);
    }

    void Start()
    {
        var old = GameObject.Find("Canvas");
        if (old != null) Destroy(old);
        Build();
        Time.timeScale = 1f;

        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UITheme.Bg; }

        if (playBtn != null) playBtn.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.ChonXe));
        if (quitBtn != null) quitBtn.onClick.AddListener(Quit);
    }

    void Update()
    {
        if (InputHelper.EscPressed())
        {
            if (settingsPanel != null && settingsPanel.activeSelf) settingsPanel.SetActive(false);
            else if (controlsPanel != null && controlsPanel.activeSelf) controlsPanel.SetActive(false);
        }
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
