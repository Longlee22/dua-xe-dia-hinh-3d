using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Scene 05_DuaXe: tạo địa hình, xe người chơi + AI, camera, âm thanh nền, HUD, vạch đích, xếp hạng.
public class RaceManager : MonoBehaviour
{
    CarController player;
    readonly List<CarController> all = new List<CarController>();
    Text hudCar, hudDriver, hudTerrain, hudSpeed, hudTime, hudRank, hudMsg;
    RectTransform nitroFill, progressFill;
    RaceMinimap minimap;
    float raceTime;
    bool running, ended;

    void Start()
    {
        Time.timeScale = 1f;
        int terrainType = GameData.SelectedTerrain;
        TerrainGenerator.Build(terrainType);

        float z0 = TerrainGenerator.StartZ;
        player = SpawnCar(GameData.SelectedCar, GameData.SelectedDriver, 0f, true, "Bạn", 1f);
        all.Add(player);
        all.Add(SpawnCar((GameData.SelectedCar + 1) % 3, (GameData.SelectedDriver + 1) % 3, -3.6f, false, "Đối thủ 1", 0.82f));
        all.Add(SpawnCar((GameData.SelectedCar + 2) % 3, (GameData.SelectedDriver + 2) % 3, 3.6f, false, "Đối thủ 2", 0.74f));
        all.Add(SpawnCar((GameData.SelectedCar + 1) % 3, (GameData.SelectedDriver + 2) % 3, -7.0f, false, "Đối thủ 3", 0.90f));
        all.Add(SpawnCar((GameData.SelectedCar + 2) % 3, (GameData.SelectedDriver + 1) % 3, 7.0f, false, "Đối thủ 4", 0.68f));
        foreach (var c in all) c.raceActive = false;

        SetupCamera();
        SetupMusic();
        CreateFinishLine();
        BuildHud();
        StartCoroutine(Countdown());
    }

    CarController SpawnCar(int type, int driver, float xOff, bool isPlayer, string racerName, float aiFactor)
    {
        float z = TerrainGenerator.StartZ;
        float x = TerrainGenerator.CenterX(z) + xOff;
        Vector3 pos = new Vector3(x, TerrainGenerator.GroundY(x, z) + 0.85f, z);
        var car = CarFactory.Create(type, driver, isPlayer, GameData.SelectedTerrain, pos, Quaternion.Euler(0f, TerrainGenerator.HeadingDeg(z), 0f), racerName);
        if (!isPlayer)
        {
            var ai = car.gameObject.AddComponent<AICarController>();
            ai.speedFactor = aiFactor; ai.laneOffset = xOff * 0.5f;
        }
        return car;
    }

    void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera"); g.tag = "MainCamera";
            cam = g.AddComponent<Camera>(); g.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.farClipPlane = 1500f;
        cam.fieldOfView = 60f;
        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = player.transform;
        follow.Snap();
    }

    void SetupMusic()
    {
        var g = new GameObject("BackgroundMusic");
        var src = g.AddComponent<AudioSource>();
        src.clip = AudioFactory.Music();
        src.loop = true; src.volume = 0.35f; src.spatialBlend = 0f;
        src.Play();
    }

    void CreateFinishLine()
    {
        float z = TerrainGenerator.FinishZ;
        float x = TerrainGenerator.CenterX(z);
        var root = new GameObject("FinishLine");
        root.transform.position = new Vector3(x, TerrainGenerator.GroundY(x, z), z);
        root.transform.rotation = Quaternion.Euler(0f, TerrainGenerator.HeadingDeg(z), 0f);

        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0, 5f, 0);
        trigger.size = new Vector3(26f, 10f, 3f);
        root.AddComponent<FinishLine>().manager = this;

        // Ô vuông đen trắng
        var tex = new Texture2D(16, 2, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        for (int y = 0; y < 2; y++) for (int xx = 0; xx < 16; xx++) tex.SetPixel(xx, y, ((xx + y) % 2 == 0) ? Color.white : Color.black);
        tex.Apply();

        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "Banner"; bar.transform.SetParent(root.transform, false);
        bar.transform.localPosition = new Vector3(0, 9f, 0); bar.transform.localScale = new Vector3(22f, 1.6f, 0.4f);
        bar.GetComponent<Renderer>().sharedMaterial = MatHelper.MakeTextured(tex, Vector2.one);
        Object.Destroy(bar.GetComponent<Collider>());
        for (int i = -1; i <= 1; i += 2)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.name = "Pole"; pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(i * 11f, 4.5f, 0); pole.transform.localScale = new Vector3(0.6f, 9f, 0.6f);
            pole.GetComponent<Renderer>().sharedMaterial = MatHelper.Make(new Color(0.9f, 0.9f, 0.9f));
            Object.Destroy(pole.GetComponent<Collider>());
        }
    }

    // ---------- HUD ----------
    void BuildHud()
    {
        var r = UIHelper.CreateCanvas().transform;

        // Thẻ thông tin xe / tay đua / địa hình
        var info = UIHelper.MakePanelAt(r, "HUD_InfoCard", new Color(0.045f, 0.052f, 0.066f, 0.85f), new Vector2(0f, 1f),
            new Vector2(30, -30), new Vector2(430, 156), 28);
        hudCar = UIHelper.MakeText(info.transform, "HUD_Car", "", 32, new Vector2(0f, 1f), new Vector2(24, -16),
            new Vector2(382, 40), TextAnchor.UpperLeft, UITheme.Ink, true);
        hudDriver = UIHelper.MakeText(info.transform, "HUD_Driver", "", 23, new Vector2(0f, 1f), new Vector2(24, -60),
            new Vector2(382, 30), TextAnchor.UpperLeft, UITheme.Muted);
        hudTerrain = UIHelper.MakeText(info.transform, "HUD_Terrain", "", 23, new Vector2(0f, 1f), new Vector2(24, -96),
            new Vector2(382, 30), TextAnchor.UpperLeft, UITheme.Muted);
        UIHelper.MakePanelAt(info.transform, "InfoAccent", UITheme.Accent, new Vector2(0f, 0.5f), new Vector2(0, 0),
            new Vector2(6, 96), 3);

        // Đồng hồ giữa trên
        var timeCard = UIHelper.MakePanelAt(r, "HUD_TimeCard", new Color(0.045f, 0.052f, 0.066f, 0.85f), new Vector2(0.5f, 1f),
            new Vector2(0, -30), new Vector2(320, 76), 30);
        UIHelper.MakeText(timeCard.transform, "Label", "THỜI GIAN", 16, new Vector2(0.5f, 1f), new Vector2(0, -14),
            new Vector2(300, 20), TextAnchor.MiddleCenter, UITheme.Muted, true);
        hudTime = UIHelper.MakeText(timeCard.transform, "HUD_Time", "00:00.0", 36, new Vector2(0.5f, 0f), new Vector2(0, 12),
            new Vector2(300, 44), TextAnchor.MiddleCenter, UITheme.Ink, true);

        // Thanh tiến độ đường đua
        var progBg = UIHelper.MakePanelAt(r, "HUD_Progress", new Color(0.045f, 0.052f, 0.066f, 0.82f), new Vector2(0.5f, 1f),
            new Vector2(0, -118), new Vector2(360, 14), 7);
        var pf = UIHelper.MakePanel(progBg.transform, "Fill", UITheme.Accent, Vector2.zero, Vector2.one, 7);
        progressFill = pf.rectTransform;
        progressFill.pivot = new Vector2(0f, 0.5f);
        progressFill.anchorMin = new Vector2(0f, 0f);
        progressFill.anchorMax = new Vector2(0f, 1f);
        progressFill.offsetMin = Vector2.zero;
        progressFill.offsetMax = Vector2.zero;
        UIHelper.MakeText(r, "HUD_StartTag", "XUẤT PHÁT", 15, new Vector2(0.5f, 1f), new Vector2(-142, -142),
            new Vector2(160, 20), TextAnchor.MiddleCenter, new Color(0.45f, 0.50f, 0.60f));
        UIHelper.MakeText(r, "HUD_FinishTag", "ĐÍCH", 15, new Vector2(0.5f, 1f), new Vector2(170, -142),
            new Vector2(160, 20), TextAnchor.MiddleCenter, new Color(0.45f, 0.50f, 0.60f));

        // Hạng
        var rankCard = UIHelper.MakePanelAt(r, "HUD_RankCard", new Color(0.045f, 0.052f, 0.066f, 0.85f), new Vector2(1f, 1f),
            new Vector2(-30, -30), new Vector2(272, 96), 30);
        hudRank = UIHelper.MakeText(rankCard.transform, "HUD_Rank", "HẠNG 1/5", 30, new Vector2(0.5f, 0.5f),
            new Vector2(0, 14), new Vector2(250, 40), TextAnchor.MiddleCenter, UITheme.AccentDark, true);
        UIHelper.MakeText(rankCard.transform, "HUD_Lap", "VÒNG 1/1", 17, new Vector2(0.5f, 0.5f),
            new Vector2(0, -26), new Vector2(250, 24), TextAnchor.MiddleCenter, UITheme.Muted, true);

        // Bản đồ nhỏ
        minimap = RaceMinimap.Create(r, all);

        // Đồng hồ tốc độ
        var speedCard = UIHelper.MakePanelAt(r, "HUD_SpeedCard", new Color(0.045f, 0.052f, 0.066f, 0.85f), new Vector2(1f, 0f),
            new Vector2(-30, 30), new Vector2(380, 152), 32);
        UIHelper.MakeText(speedCard.transform, "Label", "TỐC ĐỘ", 17, new Vector2(0.5f, 1f), new Vector2(0, -20),
            new Vector2(340, 22), TextAnchor.MiddleCenter, UITheme.Muted, true);
        hudSpeed = UIHelper.MakeText(speedCard.transform, "HUD_Speed", "0 km/h", 58, new Vector2(0.5f, 0f),
            new Vector2(0, 26), new Vector2(360, 70), TextAnchor.MiddleCenter, UITheme.Ink, true);

        // Nitro
        var nitroBg = UIHelper.MakePanelAt(r, "NitroBG", new Color(1f, 1f, 1f, 0.16f), new Vector2(0.5f, 0f),
            new Vector2(0, 44), new Vector2(520, 26), 13);
        var nf = UIHelper.MakePanel(nitroBg.transform, "NitroFill", UITheme.Accent, Vector2.zero, Vector2.one, 13);
        nitroFill = nf.rectTransform;
        nitroFill.pivot = new Vector2(0f, 0.5f);
        nitroFill.anchorMin = new Vector2(0f, 0f);
        nitroFill.anchorMax = new Vector2(1f, 1f);
        nitroFill.offsetMin = Vector2.zero;
        nitroFill.offsetMax = Vector2.zero;
        UIHelper.MakeText(r, "NitroLabel", "NITRO  (Shift)", 18, new Vector2(0.5f, 0f), new Vector2(0, 86),
            new Vector2(400, 26), TextAnchor.MiddleCenter, new Color(0.55f, 0.60f, 0.70f), true);

        // Gợi ý điều khiển
        var helpBar = UIHelper.MakePanelAt(r, "HUD_HelpBar", new Color(0.045f, 0.052f, 0.066f, 0.82f), new Vector2(0f, 0f),
            new Vector2(30, 30), new Vector2(760, 52), 26);
        UIHelper.MakeText(helpBar.transform, "HUD_Help", "W/S tiến/lùi   A/D lái   Space phanh   Shift nitro   R dựng xe   Esc menu", 19,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(730, 28), TextAnchor.MiddleCenter, UITheme.Muted);

        // Thông báo lớn giữa màn hình
        hudMsg = UIHelper.MakeText(r, "HUD_Message", "", 120, new Vector2(0.5f, 0.5f), new Vector2(0, 140),
            new Vector2(1600, 170), TextAnchor.MiddleCenter, UITheme.AccentDark, true);

        hudCar.text = "Xe: " + GameData.CarName;
        hudDriver.text = "Tay đua: " + GameData.DriverName;
        hudTerrain.text = "Địa hình: " + GameData.TerrainName;
    }

    IEnumerator Countdown()
    {
        yield return new WaitForSeconds(0.8f);
        for (int i = 3; i >= 1; i--) { hudMsg.text = i.ToString(); yield return new WaitForSeconds(1f); }
        hudMsg.text = "XUẤT PHÁT!";
        foreach (var c in all) c.raceActive = true;
        running = true;
        yield return new WaitForSeconds(1f);
        if (!ended) hudMsg.text = "";
    }

    // ---------- Xếp hạng ----------
    float Progress(CarController c) { return c.finished ? 100000f - c.finishTime : c.transform.position.z; }

    int RankOf(CarController c)
    {
        int rank = 1;
        foreach (var o in all) if (o != c && Progress(o) > Progress(c)) rank++;
        return rank;
    }

    void Update()
    {
        if (InputHelper.EscPressed()) { SceneManager.LoadScene(SceneNames.MenuChinh); return; }
        if (running && !ended) raceTime += Time.deltaTime;

        hudSpeed.text = Mathf.RoundToInt(player.SpeedKmh) + " km/h";
        hudTime.text = GameData.FormatTime(raceTime);
        hudRank.text = "HẠNG " + RankOf(player) + "/" + all.Count;
        nitroFill.anchorMax = new Vector2(Mathf.Clamp01(player.nitro / 100f), 1f);

        float t = Mathf.InverseLerp(TerrainGenerator.StartZ, TerrainGenerator.FinishZ, player.transform.position.z);
        progressFill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
    }

    public void OnCarFinished(CarController car)
    {
        if (car.finished) return;
        car.finished = true;
        car.finishTime = raceTime;
        if (car != player || ended) return;

        ended = true;
        player.raceActive = false;
        int rank = RankOf(player);

        var order = new List<CarController>(all);
        order.Sort((a, b) => Progress(b).CompareTo(Progress(a)));
        var names = new List<string>();
        foreach (var c in order) names.Add(c.racerName);

        GameData.LastRank = rank;
        GameData.LastWin = rank == 1;
        GameData.LastTime = raceTime;
        GameData.LastBoard = string.Join("|", names.ToArray());

        hudMsg.text = rank == 1 ? "Bạn đã chiến thắng!" : "Bạn về đích - Top " + rank;
        StartCoroutine(GoToResult());
    }

    IEnumerator GoToResult()
    {
        yield return new WaitForSeconds(3f);
        SceneManager.LoadScene(SceneNames.KetQua);
    }
}
