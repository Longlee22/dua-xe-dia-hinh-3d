using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Scene 06_KetQua
public class ResultController : MonoBehaviour
{
    Button againBtn, menuBtn, quitBtn;

    public void Build()
    {
        var canvas = UIHelper.CreateCanvas();
        var r = canvas.transform;
        bool win = GameData.LastWin;

        UIHelper.MakeImage(r, "Background", UITheme.Bg, Vector2.zero, Vector2.one);
        UIHelper.MakeCircle(r, "BlobTR", win ? new Color(0.10f, 0.60f, 0.36f, 0.12f) : new Color(0.16f, 0.42f, 0.80f, 0.10f),
            new Vector2(1f, 1f), new Vector2(260, 240), 900);
        UIHelper.MakeCircle(r, "BlobBL", new Color(0.97f, 0.53f, 0.10f, 0.10f), new Vector2(0f, 0f), new Vector2(-120, -160), 820);

        UIHelper.MakePanelAt(r, "CardShadow", new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 0.5f),
            new Vector2(0, -24), new Vector2(1120, 840), 44);
        var card = UIHelper.MakePanelAt(r, "Card", UITheme.Card, new Vector2(0.5f, 0.5f),
            new Vector2(0, -10), new Vector2(1120, 840), 44);
        var c = card.transform;

        // Huy hiệu thứ hạng
        Color badge = GameData.LastRank <= 1 ? UITheme.Accent : GameData.LastRank == 2 ? new Color(0.62f, 0.66f, 0.74f) : new Color(0.72f, 0.45f, 0.28f);
        UIHelper.MakeCircle(c, "BadgeGlow", new Color(badge.r, badge.g, badge.b, 0.18f), new Vector2(0.5f, 0.5f), new Vector2(0, 278), 210);
        UIHelper.MakeCircle(c, "Badge", badge, new Vector2(0.5f, 0.5f), new Vector2(0, 278), 150);
        UIHelper.MakeText(c, "BadgeText", "TOP " + GameData.LastRank, 44, new Vector2(0.5f, 0.5f), new Vector2(0, 278),
            new Vector2(160, 60), TextAnchor.MiddleCenter, Color.white, true);

        UIHelper.MakeText(c, "Title", win ? "BẠN ĐÃ CHIẾN THẮNG!" : "KẾT QUẢ CUỘC ĐUA", 58,
            new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1040, 80), TextAnchor.MiddleCenter,
            win ? UITheme.AccentDark : UITheme.Ink, true);

        UIHelper.MakePanelAt(c, "Divider", UITheme.Accent, new Vector2(0.5f, 0.5f), new Vector2(0, 108),
            new Vector2(96, 6), 3);

        // 3 ô thông tin nhanh
        string[][] stats =
        {
            new[] { "XE", GameData.CarName },
            new[] { "TAY ĐUA", GameData.DriverName },
            new[] { "ĐỊA HÌNH", GameData.TerrainName },
            new[] { "THỜI GIAN", GameData.FormatTime(GameData.LastTime) }
        };
        float sw = 236f, sgap = 16f;
        for (int i = 0; i < stats.Length; i++)
        {
            float x = (i - (stats.Length - 1) / 2f) * (sw + sgap);
            var box = UIHelper.MakePanelAt(c, "Stat_" + i, UITheme.Soft, new Vector2(0.5f, 0.5f), new Vector2(x, 26),
                new Vector2(sw, 108), 20);
            UIHelper.MakeText(box.transform, "K", stats[i][0], 18, new Vector2(0.5f, 1f), new Vector2(0, -22),
                new Vector2(sw - 16, 24), TextAnchor.MiddleCenter, UITheme.Muted, true);
            UIHelper.MakeText(box.transform, "V", stats[i][1], 26, new Vector2(0.5f, 0f), new Vector2(0, 30),
                new Vector2(sw - 16, 34), TextAnchor.MiddleCenter, UITheme.Ink, true);
        }

        // Bảng xếp hạng
        UIHelper.MakePanelAt(c, "Board", UITheme.Soft, new Vector2(0.5f, 0.5f), new Vector2(0, -160),
            new Vector2(760, 190), 24);
        var board = GameData.LastBoard;
        if (!string.IsNullOrEmpty(board))
        {
            var parts = board.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                float y = 58 - i * 46;
                UIHelper.MakeText(c, "BoardRow" + i, "Top " + (i + 1), 24, new Vector2(0.5f, 0.5f),
                    new Vector2(-300, -160 + y - 4), new Vector2(120, 34), TextAnchor.MiddleLeft,
                    i == 0 ? UITheme.AccentDark : UITheme.Muted, true);
                UIHelper.MakeText(c, "BoardName" + i, parts[i], 26, new Vector2(0.5f, 0.5f),
                    new Vector2(-120, -160 + y - 4), new Vector2(420, 34), TextAnchor.MiddleLeft, UITheme.Ink, false);
            }
        }

        againBtn = UIHelper.MakePillButton(c, "Btn_Again", "Chơi lại", new Vector2(0.5f, 0f), new Vector2(-330, 78),
            new Vector2(300, 84), UITheme.Accent, Color.white, 32);
        menuBtn = UIHelper.MakePillButton(c, "Btn_Menu", "Menu chính", new Vector2(0.5f, 0f), new Vector2(0, 78),
            new Vector2(300, 84), UITheme.Soft, UITheme.Ink, 32);
        quitBtn = UIHelper.MakePillButton(c, "Btn_Quit", "Thoát", new Vector2(0.5f, 0f), new Vector2(330, 78),
            new Vector2(300, 84), UITheme.Soft, UITheme.AccentDark, 32);
    }

    void Start()
    {
        var old = GameObject.Find("Canvas");
        if (old != null) Destroy(old);
        Build();
        Time.timeScale = 1f;

        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UITheme.Bg; }

        if (againBtn != null) againBtn.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.ChonXe));
        if (menuBtn != null) menuBtn.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.MenuChinh));
        if (quitBtn != null) quitBtn.onClick.AddListener(() =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }
}
