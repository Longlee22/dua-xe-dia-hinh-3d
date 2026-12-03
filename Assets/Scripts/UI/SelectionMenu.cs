using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Dùng chung cho 3 scene: 02_ChonXe, 03_ChonNhanVat, 04_ChonDiaHinh
public class SelectionMenu : MonoBehaviour
{
    public enum Kind { Xe, NhanVat, DiaHinh }
    public Kind kind = Kind.Xe;

    readonly List<Button> cardButtons = new List<Button>();
    Button backBtn;

    string[] Names()
    {
        switch (kind) { case Kind.Xe: return GameData.CarNames; case Kind.NhanVat: return GameData.DriverNames; default: return GameData.TerrainNames; }
    }
    string[] Subs()
    {
        switch (kind)
        {
            case Kind.Xe: return new[] { "V12 - Siêu xe nước Ý", "Ngựa chồm - Tốc độ", "Siêu xe Pháp - W16" };
            case Kind.NhanVat: return new[] { "Màu xanh dương", "Màu vàng", "Màu hồng" };
            default: return new[] { "Nhựa giữa sa mạc", "Nhựa xuyên rừng", "Nhựa trên đồi núi", "Nhựa ướt, trơn" };
        }
    }
    // Tên file ảnh đặt trong Assets/Resources/Images/<Folder>/
    string[] SpriteNames()
    {
        switch (kind)
        {
            case Kind.Xe: return new[] { "Lamborghini", "Ferrari", "Bugatti" };
            case Kind.NhanVat: return new[] { "Driver1", "Driver2", "Driver3" };
            default: return new[] { "Desert", "Forest", "Hills", "Mud" };
        }
    }
    string Folder() { return kind == Kind.Xe ? "Images/Cars" : kind == Kind.NhanVat ? "Images/Characters" : "Images/Terrains"; }
    string Title() { return kind == Kind.Xe ? "CHỌN XE" : kind == Kind.NhanVat ? "CHỌN NHÂN VẬT" : "CHỌN ĐỊA HÌNH"; }
    string Subtitle()
    {
        switch (kind)
        {
            case Kind.Xe: return "Chọn chiếc xe bạn muốn lái";
            case Kind.NhanVat: return "Chọn tay đua đồng hành";
            default: return "Chọn địa hình cho đường đua";
        }
    }
    string PrevScene() { return kind == Kind.Xe ? SceneNames.MenuChinh : kind == Kind.NhanVat ? SceneNames.ChonXe : SceneNames.ChonNhanVat; }
    string NextScene() { return kind == Kind.Xe ? SceneNames.ChonNhanVat : kind == Kind.NhanVat ? SceneNames.ChonDiaHinh : SceneNames.DuaXe; }
    int Step() { return kind == Kind.Xe ? 1 : kind == Kind.NhanVat ? 2 : 3; }
    Color[] Colors()
    {
        switch (kind)
        {
            case Kind.Xe: return new[] { new Color(0.97f, 0.74f, 0.05f), new Color(0.86f, 0.04f, 0.04f), new Color(0.97f, 0.66f, 0.04f) };
            case Kind.NhanVat: return new[] { new Color(0.55f, 0.72f, 0.94f), new Color(0.98f, 0.86f, 0.50f), new Color(0.97f, 0.66f, 0.82f) };
            default: return new[] { new Color(0.95f, 0.85f, 0.64f), new Color(0.62f, 0.79f, 0.58f), new Color(0.74f, 0.74f, 0.78f), new Color(0.60f, 0.48f, 0.36f) };
        }
    }

    public void Build()
    {
        var canvas = UIHelper.CreateCanvas();
        var r = canvas.transform;

        UIHelper.MakeImage(r, "Background", UITheme.Bg, Vector2.zero, Vector2.one);
        UIHelper.MakeCircle(r, "BlobTR", new Color(0.97f, 0.53f, 0.10f, 0.10f), new Vector2(1f, 1f), new Vector2(320, 260), 860);
        UIHelper.MakeCircle(r, "BlobBL", new Color(0.16f, 0.42f, 0.80f, 0.08f), new Vector2(0f, 0f), new Vector2(-140, -140), 760);

        // Thanh tiến trình bước
        UIHelper.MakeText(r, "Step", "BƯỚC " + Step() + " / 3", 24, new Vector2(0.5f, 1f), new Vector2(0, -58),
            new Vector2(600, 32), TextAnchor.MiddleCenter, UITheme.Accent, true);
        UIHelper.MakeText(r, "Title", Title(), 74, new Vector2(0.5f, 1f), new Vector2(0, -112),
            new Vector2(1400, 96), TextAnchor.MiddleCenter, UITheme.Ink, true);
        UIHelper.MakeText(r, "Sub", Subtitle(), 27, new Vector2(0.5f, 1f), new Vector2(0, -198),
            new Vector2(1200, 40), TextAnchor.MiddleCenter, UITheme.Muted);

        var names = Names(); var subs = Subs(); var cols = Colors(); var sprites = SpriteNames();
        int n = names.Length;
        float cw = 372f, ch = 540f, gap = 44f;
        for (int i = 0; i < n; i++)
        {
            float x = (i - (n - 1) / 2f) * (cw + gap);

            UIHelper.MakePanelAt(r, "CardShadow_" + i, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 0.5f),
                new Vector2(x, -40), new Vector2(cw, ch), 32);
            var card = UIHelper.MakePillButton(r, "Card_" + i, "", new Vector2(0.5f, 0.5f), new Vector2(x, -34),
                new Vector2(cw, ch), UITheme.Card, UITheme.Ink);
            card.GetComponent<Image>().raycastTarget = true;
            cardButtons.Add(card);

            // Ảnh minh hoạ bo góc
            var pic = UIHelper.MakePanelAt(card.transform, "Pic", cols[i], new Vector2(0.5f, 1f), new Vector2(0, -18),
                new Vector2(cw - 32, 320), 26);

            var sp = Resources.Load<Sprite>(Folder() + "/" + sprites[i]);
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>(Folder() + "/" + sprites[i]);
                if (tex != null)
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (sp != null)
            {
                var img = UIHelper.MakeSpriteImage(pic.transform, "Photo", sp, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(cw - 32, 320));
                img.preserveAspect = true;
            }
            else
            {
                UIHelper.MakeText(pic.transform, "Hint", "(Thêm ảnh vào\nResources/" + Folder() + ")", 20,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cw - 60, 80), TextAnchor.MiddleCenter,
                    new Color(1f, 1f, 1f, 0.9f));
            }

            UIHelper.MakeText(card.transform, "Name", names[i], 38, new Vector2(0.5f, 0f), new Vector2(0, 132),
                new Vector2(cw - 24, 52), TextAnchor.MiddleCenter, UITheme.Ink, true);
            UIHelper.MakeText(card.transform, "Sub", subs[i], 23, new Vector2(0.5f, 0f), new Vector2(0, 90),
                new Vector2(cw - 24, 36), TextAnchor.MiddleCenter, UITheme.Muted);
            UIHelper.MakePanelAt(card.transform, "Dash", UITheme.Accent, new Vector2(0.5f, 0f), new Vector2(0, 62),
                new Vector2(48, 6), 3);
            UIHelper.MakeText(card.transform, "Action", "Nhấn để chọn", 20, new Vector2(0.5f, 0f), new Vector2(0, 30),
                new Vector2(cw - 24, 30), TextAnchor.MiddleCenter, UITheme.Accent, true);
        }

        backBtn = UIHelper.MakePillButton(r, "Btn_Back", "< Quay lại", new Vector2(0f, 1f), new Vector2(46, -46),
            new Vector2(240, 68), UITheme.Soft, UITheme.Ink, 26, true);

        UIHelper.MakeText(r, "Footer", "Esc để quay lại", 20, new Vector2(0.5f, 0f), new Vector2(0, 40),
            new Vector2(600, 30), TextAnchor.MiddleCenter, new Color(0.45f, 0.50f, 0.60f));
    }

    void Start()
    {
        var old = GameObject.Find("Canvas");
        if (old != null) Destroy(old);
        Build();

        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UITheme.Bg; }

        var names = Names();
        for (int i = 0; i < cardButtons.Count && i < names.Length; i++)
        {
            int idx = i;
            cardButtons[i].onClick.AddListener(() => Select(idx));
        }
        if (backBtn != null) backBtn.onClick.AddListener(() => SceneManager.LoadScene(PrevScene()));
    }

    void Update()
    {
        if (InputHelper.EscPressed()) SceneManager.LoadScene(PrevScene());
    }

    void Select(int index)
    {
        switch (kind)
        {
            case Kind.Xe: GameData.SelectedCar = index; break;
            case Kind.NhanVat: GameData.SelectedDriver = index; break;
            default: GameData.SelectedTerrain = index; break;
        }
        SceneManager.LoadScene(NextScene());
    }
}
