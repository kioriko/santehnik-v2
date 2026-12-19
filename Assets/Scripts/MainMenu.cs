using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Главное меню в стиле CS2: 3D-лобби с игроком в центре, верхние вкладки,
// иконки слева, колонка игроков (лобби) справа.
public class MainMenu : MonoBehaviour
{
    static readonly Color C_Accent = new Color(0.914f, 0.631f, 0.106f, 1f);
    static readonly Color C_DarkText = new Color(0.07f, 0.055f, 0.02f, 1f);
    static readonly Color C_Panel = new Color(0.062f, 0.078f, 0.096f, 0.86f);
    static readonly Color C_PanelHi = new Color(0.11f, 0.135f, 0.17f, 0.94f);
    static readonly Color C_Border = new Color(1f, 1f, 1f, 0.12f);
    static readonly Color C_Text = new Color(0.95f, 0.96f, 0.97f, 1f);
    static readonly Color C_TextDim = new Color(0.60f, 0.65f, 0.71f, 1f);
    static readonly Color C_TextMuted = new Color(0.42f, 0.46f, 0.52f, 1f);
    static readonly Color C_Green = new Color(0.31f, 0.78f, 0.42f, 1f);

    // --- вкладки верхней панели ---
    static readonly string[] TabNames = { "ИНВЕНТАРЬ", "СНАРЯЖЕНИЕ", "ИГРАТЬ", "МАГАЗИН", "НОВОСТИ" };
    // индексы реальных экранов для вкладок (-1 = заглушка)
    static readonly int[] TabViews = { 3, 9, 0, 5, -1 }; // ИНВЕНТАРЬ -> 3 (ножи), СНАРЯЖЕНИЕ -> 9 (оружие + скины), МАГАЗИН -> 5 (кейс)
    const int CaseViewIdx = 5, LobbyViewIdx = 6, CostumeViewIdx = 8, LoadoutViewIdx = 9;
    const int CaseLayer = 11;

    GameObject playView, savesView, settingsView, stubView, invView, caseView, lobbyView;
    Transform savesList;
    Image[] tabLines;
    Text[] tabTexts;
    Text stubTitle, stubDesc;

    Text profileName, profileRole, profileOrders, profileMoney;
    Transform lobbyList;
    Text lobbyCaption;
    int stubTab = -1;

    // 3D-лобби
    Camera menuCam;
    Transform lobbyRoot;
    Transform spotlight;
    readonly List<GameObject> lobbyModels = new List<GameObject>();
    int shownPlayers = 0;

    struct Flake { public RectTransform rt; public float speed, drift, phase, baseX, y; }
    List<Flake> flakes = new List<Flake>();
    float time;

    int currentView = -1;
    bool switching;

    // --- экран «МАГАЗИН · КЕЙС»: выбор кейса, кошелёк, 3D-кейс, рулетка ---
    Text caseBalanceT, caseBalanceRubT, caseCashT, caseStatusT, caseLastT, caseOpenT;
    Text caseHeadingT, caseSubT, casePriceT;
    Button caseOpenBtn;
    Button[] caseTopupBtns;
    static readonly int[] CaseTopupRub = { 1000, 5000, 10000 };
    Text[] caseOwnedT;
    RawImage caseRaw;
    Camera caseCam;
    RenderTexture caseRT;
    Transform caseRig, caseModelRoot;
    float caseYaw = -28f, caseTargetYaw = -28f, casePitch = 12f, caseTargetPitch = 12f, caseIdle = 10f;
    bool caseDragging;
    string caseFlashText = "";
    float caseFlashUntil;

    // рулетка открытия кейса (по скинам)
    GameObject rouletteGo;
    RectTransform rouletteRow;
    Transform rouletteCardsRoot;
    Text rouletteHeadT, rouletteNameT, rouletteSubT, rouletteAgainT;
    Button rouletteTakeBtn, rouletteAgainBtn;
    Image rouletteWinBorder;
    bool rouletteOpen, rouletteSpinning;
    string rouletteWinSkinId = "";
    bool rouletteWinNew;
    int rouletteRefund;
    bool hasLastDrop;
    string lastDropSkinId = "";
    bool lastDropNew;
    int lastDropRefund;

    // --- инвентарь и кейс: скиновая коллекция (4 ножа × 5 скинов) ---
    int invKnifeTab = 0;
    int invInspected = 0;
    const int InvSkinSlots = 6;
    Button[] invKnifeTabBtns;
    Text[] invKnifeTabT;
    Image[] invKnifeTabLines;
    GameObject[] invSkinCardGo;
    Image[] invSkinCardBorder;
    Image[] invSkinCardFill;
    RawImage[] invSkinRaw;
    GameObject[] invSkinLockGo;
    Text[] invSkinBadgeT;
    Text[] invSkinNameT;
    Text[] invSkinRarityT;
    Text[] invSkinPriceT;
    Text[] invSkinLockT;
    Text[] invCardMiniT;
    readonly Dictionary<string, Texture2D> skinTexCache = new Dictionary<string, Texture2D>();

    int caseSelected = 0;
    Button[] caseTabBtns;
    Text[] caseTabT;
    Image[] caseTabLines;
    RawImage[] caseContentPreviews;
    Text[] caseContentNameT;
    Text[] caseContentFinishT;
    Text[] caseContentChanceT;
    Text[] caseContentOwnedT;
    GameObject[] caseContentRowGo;
    // строки содержимого для кейсов костюмов (2 колонки по 9)
    Text[] cstNameT, cstChanceT, cstOwnedT;
    GameObject[] cstRowGo;
    Text caseContentCapT;
    int caseStartIdx = -1;
    const int CaseTabMax = 6;

    Text invSubT, invInfoStateT, invInfoNameT, invInfoFinishT, invInfoRarityT, invInfoPriceT, invDescT;
    Button invCaseBtn;
    RawImage invInspRaw;
    Text[] invKnifeTabCountT;

    // --- «СНАРЯЖЕНИЕ»: стволы и скины на них ---
    GameObject loadoutView;
    Text loadoutSubT, loadoutStatusT, loadoutGunNameT;
    Button[] loadoutGunTabBtns;
    Text[] loadoutGunTabT;
    Image[] loadoutGunTabLines;
    const int LoadoutSkinSlots = 8;
    GameObject[] loadoutSkinCardGo;
    Image[] loadoutSkinBorder, loadoutSkinFill, loadoutSkinStrip, loadoutSkinSw1, loadoutSkinSw2;
    RawImage[] loadoutSkinRaw;
    Text[] loadoutSkinNameT, loadoutSkinRarityT, loadoutSkinPriceT, loadoutSkinStateT, loadoutSkinDescT;
    readonly Dictionary<string, Texture2D> loadoutTexCache = new Dictionary<string, Texture2D>();
    int loadoutGunSel = 0;

    // --- костюмы инструментов и персонажа ---
    GameObject costumeView;
    Text costumeStatusT, costumeSubT;
    Image[] costumeSwatch, costumeCardBorder, costumeCardFill;
    Text[] costumeNameT, costumeRarityT, costumeStateT;
    int costumeAutoOpenCase = -1;
    Text profileMCoin, profileMCoinRub;
    Vector3 lobbyOff;

    // --- лобби (задел под онлайн) ---
    Transform lobbyViewList;
    Text lobbyStateT, lobbyCodeT, lobbyHeadSubT, lobbyNowT, lobbyRailText;
    Button lobbyCreateBtn, lobbyStartBtn, lobbyLeaveBtn, lobbyRailBtn;
    const string LobbyTitle = "НОЧНАЯ СМЕНА";
    // приглашения в лобби (тестовый вариант, без сети)
    string lobbyInviteInput = "";
    Text lobbyInviteT, lobbyInviteStatusT;
    Button lobbyInviteCopyBtn, lobbyInviteJoinBtn;

    float menuShotDelay = 2.5f;
    bool caseAuto;
    int lobbyFill;
    string loadAuto = "";

    // --- промокоды ---
    GameObject promoGo;
    Text promoInputT, promoPlaceholderT, promoStatusT, promoCounterT, promoUsedT;
    bool promoOpen;
    string promoInput = "";
    Button promoSubmitBtn;
    bool promoAutoOpen, promoAutoSubmit;
    string promoAutoCode = "";
    Keyboard promoKb;

    // ======================================================================
    // Запуск
    // ======================================================================

    void Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        string openScreen = null;
        string shotPath = null;
        float scrollTo = -1f;
        Account.Load();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-screenshot" || args[i] == "-location")
            {
                GameState.PendingSave = null;
                SceneManager.LoadScene("Location");
                return;
            }
            if (args[i] == "-screenshotmenu" && i + 1 < args.Length)
            {
                shotPath = args[i + 1];
            }
            if (args[i] == "-menuscreen" && i + 1 < args.Length)
            {
                openScreen = args[i + 1];
            }
            if (args[i] == "-scrollto" && i + 1 < args.Length)
            {
                float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out scrollTo);
            }
            if (args[i] == "-menushotdelay" && i + 1 < args.Length)
            {
                float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out menuShotDelay);
            }
            if (args[i] == "-caseauto") caseAuto = true;
            if (args[i].StartsWith("-caseidx="))
            {
                int.TryParse(args[i].Substring(9), out caseStartIdx);
            }
            if (args[i] == "-lobbyfill" && i + 1 < args.Length)
            {
                int.TryParse(args[i + 1], out lobbyFill);
            }
            if (args[i] == "-loadauto" && i + 1 < args.Length)
            {
                loadAuto = args[i + 1];
            }
            if (args[i] == "-skipintro") GameState.SkipIntro = true;
            if (args[i] == "-promodialog") promoAutoOpen = true;
            if (args[i].StartsWith("-promo="))
            {
                promoAutoSubmit = true;
                promoAutoCode = args[i].Substring(7);
            }
            if (args[i].StartsWith("-caseyaw="))
            {
                float.TryParse(args[i].Substring(9), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out caseTargetYaw);
                caseYaw = caseTargetYaw;
            }
            if (args[i].StartsWith("-casepitch="))
            {
                float.TryParse(args[i].Substring(11), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out caseTargetPitch);
                casePitch = caseTargetPitch;
            }
            if (args[i].StartsWith("-own="))
            {
                foreach (var k in args[i].Substring(5).Split(',')) Account.Grant(k.Trim());
            }
            if (args[i].StartsWith("-costume="))
            {
                foreach (var k in args[i].Substring(9).Split(',')) Account.GrantCostume(k.Trim());
            }
            if (args[i].StartsWith("-costumeopen="))
            {
                int.TryParse(args[i].Substring(13), out costumeAutoOpenCase);
            }
            if (args[i] == "-knife" && i + 1 < args.Length)
            {
                GameState.SelectedKnife = args[i + 1];
            }
            if (args[i].StartsWith("-knife="))
            {
                GameState.SelectedKnife = args[i].Substring(7);
            }
        }
        Account.EnsureSelection();

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettings.ApplyAll();
        UiKit.EnsureEventSystem();
        promoKb = Keyboard.current;
        if (promoKb != null) promoKb.onTextInput += OnPromoTextInput;

        BuildLobbyScene();

        var canvasGo = UiKit.MakeCanvas("MenuCanvas", 0);
        Transform c = canvasGo.transform;

        BuildGradients(c);
        BuildSnow(c);
        BuildTopBar(c);
        BuildSideIcons(c);
        BuildPlayView(c);
        BuildSavesView(c);
        BuildInventoryView(c);
        BuildCaseView(c);
        BuildLobbyView(c);
        BuildLoadoutView(c);
        BuildCostumeView(c);
        settingsView = UiKit.BuildSettingsPanel(c, () => ShowView(0), true);
        BuildStubView(c);
        BuildRightRail(c);

        currentView = 0;
        playView.SetActive(true);
        savesView.SetActive(false);
        settingsView.SetActive(false);
        stubView.SetActive(false);
        invView.SetActive(false);
        caseView.SetActive(false);
        lobbyView.SetActive(false);
        loadoutView.SetActive(false);
        costumeView.SetActive(false);
        UpdateTabs();
        RefreshPlayCard();
        RefreshProfile();
        RefreshLobby();

        var fader = ScreenFade.Ensure();
        fader.SetAlpha(1f);
        fader.FadeIn(1.0f);

        if (lobbyFill > 0)
        {
            if (!GameState.LobbyCreated) CreateLobby();
            for (int i = 0; i < lobbyFill && lobbyMembers.Count < LobbySlots.Length; i++) AddLobbyGuest();
        }
        if (openScreen == "settings") { ShowView(2); }
        if (openScreen == "inventory") { ShowView(3); }
        if (openScreen == "case") { ShowView(CaseViewIdx); }
        if (openScreen == "lobby") { ShowView(LobbyViewIdx); }
        if (openScreen == "loadout") { ShowView(LoadoutViewIdx); }
        if (openScreen == "costumes") { ShowView(CostumeViewIdx); }
        if (costumeAutoOpenCase >= 0) OpenCostumeCaseU(costumeAutoOpenCase);
        if (caseAuto) StartCoroutine(CaseAutoRoutine());
        if (promoAutoOpen || promoAutoSubmit) StartCoroutine(PromoAutoRoutine());
        if (loadAuto == "play") StartCoroutine(LoadAutoRoutine(false));
        else if (loadAuto == "lobby") StartCoroutine(LoadAutoRoutine(true));
        if (shotPath != null) DelayedShot.Schedule(shotPath, menuShotDelay);
        if (scrollTo >= 0f) StartCoroutine(ScrollDebugRoutine(scrollTo));
    }

    void OnDestroy()
    {
        if (promoKb != null) promoKb.onTextInput -= OnPromoTextInput;
    }

    IEnumerator ScrollDebugRoutine(float v)
    {
        yield return new WaitForSecondsRealtime(1.0f);
        var sr = FindFirstObjectByType<ScrollRect>();
        if (sr != null) sr.verticalNormalizedPosition = Mathf.Clamp01(v);
    }

    // ======================================================================
    // 3D-лобби: камера, свет, фон-двор, игроки
    // ======================================================================

    void BuildLobbyScene()
    {
        var camGo = new GameObject("MenuCamera");
        camGo.transform.position = new Vector3(0f, 0.95f, 5.15f);
        camGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        menuCam = camGo.AddComponent<Camera>();
        menuCam.fieldOfView = 28f;
        menuCam.nearClipPlane = 0.05f;
        menuCam.farClipPlane = 300f;
        menuCam.clearFlags = CameraClearFlags.SolidColor;
        menuCam.backgroundColor = new Color(0.025f, 0.032f, 0.045f, 1f);
        menuCam.depth = 0;
        menuCam.allowHDR = true;
        menuCam.allowMSAA = true;
        menuCam.cullingMask = ~(1 << CaseLayer); // сцену кейса рисует отдельная камера в RenderTexture
        camGo.AddComponent<AudioListener>();

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.022f;
        RenderSettings.fogColor = new Color(0.075f, 0.088f, 0.12f, 1f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.26f, 0.30f, 0.38f, 1f);
        RenderSettings.skybox = null;

        var keyGo = new GameObject("LobbyKeyLight");
        keyGo.transform.position = new Vector3(-1.7f, 2.9f, 3.6f);
        keyGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.05f, 0f) - keyGo.transform.position);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Spot;
        key.color = new Color(1f, 0.93f, 0.82f);
        key.intensity = 3.4f;
        key.range = 12f;
        key.spotAngle = 62f;
        key.innerSpotAngle = 38f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.75f;

        var rimGo = new GameObject("LobbyRimLight");
        rimGo.transform.position = new Vector3(1.6f, 2.6f, -2.6f);
        rimGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.1f, 0f) - rimGo.transform.position);
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Spot;
        rim.color = new Color(0.55f, 0.7f, 1f);
        rim.intensity = 2.6f;
        rim.range = 12f;
        rim.spotAngle = 60f;
        rim.shadows = LightShadows.None;

        BuildLobbyBackdrop();

        lobbyRoot = new GameObject("LobbyPlayers").transform;
        lobbyRoot.position = Vector3.zero;
        lobbyRoot.rotation = Quaternion.identity;
        SetLobbyPlayers(1);

        BuildCaseRig();
    }

    void BuildLobbyBackdrop()
    {
        // снежный пол
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "LobbyGround";
        ground.transform.position = new Vector3(0f, 0f, 0f);
        ground.transform.localScale = new Vector3(4f, 1f, 4f);
        var gRend = ground.GetComponent<Renderer>();
        var gMat = MakeMat(new Color(0.34f, 0.37f, 0.43f));
        var snowTex = Resources.Load<Texture2D>("Textures/snow_ground");
        if (snowTex != null) gMat.mainTexture = snowTex;
        gMat.mainTextureScale = new Vector2(4f, 4f);
        gRend.sharedMaterial = gMat;
        var gCol = ground.GetComponent<Collider>();
        if (gCol != null) Destroy(gCol);

        // панельная стена сзади
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "LobbyBuilding";
        wall.transform.position = new Vector3(0.4f, 4.4f, -8.2f);
        wall.transform.localScale = new Vector3(11f, 9f, 0.4f);
        var wRend = wall.GetComponent<Renderer>();
        var wMat = MakeMat(new Color(0.16f, 0.18f, 0.23f));
        var panelTex = Resources.Load<Texture2D>("Textures/panel_wall");
        if (panelTex != null) wMat.mainTexture = panelTex;
        wMat.mainTextureScale = new Vector2(2.2f, 2.6f);
        wRend.sharedMaterial = wMat;
        var wCol = wall.GetComponent<Collider>();
        if (wCol != null) Destroy(wCol);

        // тёплые окна на стене
        var rnd = new System.Random(4242);
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 6; col++)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.name = "Win";
                w.transform.position = new Vector3(-3.4f + col * 1.35f, 2.0f + row * 1.5f, -7.92f);
                w.transform.localScale = new Vector3(0.62f, 0.78f, 0.08f);
                var mat = MakeMat(new Color(0.95f, 0.82f, 0.52f));
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.82f, 0.62f, 0.30f) * 0.55f);
                w.GetComponent<Renderer>().sharedMaterial = mat;
                var wc = w.GetComponent<Collider>();
                if (wc != null) Destroy(wc);
            }
        }

        // ёлки по бокам объёмной группы
        var fir = Resources.Load<GameObject>("Models/Dvor/fir_tree");
        if (fir != null)
        {
            for (int i = 0; i < 3; i++)
            {
                var t = Instantiate(fir, new Vector3(-3.6f + i * 3.6f, 0f, -6.8f), Quaternion.Euler(0f, 40f + i * 77f, 0f));
                t.name = "LobbyTree" + i;
                t.transform.localScale = Vector3.one * (1.1f + i * 0.15f);
                var cols = t.GetComponentsInChildren<Collider>();
                foreach (var col in cols) Destroy(col);
            }
        }
    }

    // Лобби игроков: 1 = локальный (сейчас), массив можно заполнить для мультиплеера.
    // spawnPoints — места в ряду слева/справа от центрального игрока.
    static readonly Vector3[] LobbySlots =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(-0.95f, 0f, 0.45f),
        new Vector3(0.95f, 0f, 0.45f),
        new Vector3(-1.95f, 0f, 0.9f),
        new Vector3(1.95f, 0f, 0.9f),
    };

    void SetLobbyPlayers(int count)
    {
        count = Mathf.Clamp(count, 1, LobbySlots.Length);
        shownPlayers = count;
        foreach (var g in lobbyModels) if (g != null) Destroy(g);
        lobbyModels.Clear();
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("LobbyPlayer" + i);
            go.transform.SetParent(lobbyRoot, false);
            go.transform.localPosition = LobbySlots[i];
            go.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 0f : (i == 1 ? -16f : 16f), 0f);
            if (i > 0) go.transform.localScale = Vector3.one * 0.94f;
            var pm = go.AddComponent<PlayerModel>();
            pm.BuildForShowcase(false);
            lobbyModels.Add(go);
        }
        RefreshHeldKnife();
    }

    // Нож выбранного типа в правой руке модели в лобби (обновляется при выборе в инвентаре).
    void RefreshHeldKnife()
    {
        string key = KnifeModels.CurrentKey(); // только нож из коллекции (получен из кейса); "" — ножей нет
        for (int li = 0; li < lobbyModels.Count; li++)
        {
            var g = lobbyModels[li];
            if (g == null) continue;
            var pm = g.GetComponent<PlayerModel>();
            if (pm == null || pm.armR == null) continue;
            var old = pm.armR.Find("HeldKnife");
            if (old != null) Destroy(old.gameObject);
            if (string.IsNullOrEmpty(key)) continue;
            var hand = new GameObject("HeldKnife").transform;
            hand.SetParent(pm.armR, false);
            hand.localPosition = new Vector3(0f, -0.02f, -0.63f);
            // клинок вниз, плоскость клинка — к камере
            hand.rotation = g.transform.rotation * Quaternion.Euler(0f, 0f, 100f);
            var kn = KnifeModels.Spawn(key, hand);
            if (kn == null) continue;
            kn.transform.localPosition = new Vector3(-0.075f, 0f, 0f);
            kn.transform.localRotation = Quaternion.identity;
            kn.transform.localScale = Vector3.one * 1.65f;   // крупнее, чтобы нож хорошо читался в руке
        }
    }

    // ======================================================================
    // 3D-сцена кейса: отдельная камера в RenderTexture (не видна основной камере)
    // ======================================================================

    void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
            SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
    }

    void BuildCaseRig()
    {
        caseRT = new RenderTexture(900, 800, 24, RenderTextureFormat.ARGB32);
        caseRT.name = "CaseRT";
        caseRT.antiAliasing = 4;
        caseRT.Create();

        var rigGo = new GameObject("CaseRig");
        rigGo.transform.position = new Vector3(-40f, 0f, 0f);
        caseRig = rigGo.transform;

        var camGo = new GameObject("CaseCamera");
        camGo.transform.SetParent(rigGo.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.99f, 1.14f);
        camGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0.80f, 0f) - camGo.transform.localPosition, Vector3.up);
        caseCam = camGo.AddComponent<Camera>();
        caseCam.fieldOfView = 30f;
        caseCam.nearClipPlane = 0.05f;
        caseCam.farClipPlane = 12f;
        caseCam.clearFlags = CameraClearFlags.SolidColor;
        caseCam.backgroundColor = new Color(0.03f, 0.04f, 0.056f, 1f);
        caseCam.cullingMask = 1 << CaseLayer;
        caseCam.targetTexture = caseRT;
        caseCam.depth = 1;
        caseCam.enabled = false;
        caseCam.allowHDR = true;
        caseCam.allowMSAA = true;

        // студия: задник и пол
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "CaseBackdrop";
        Destroy(back.GetComponent<Collider>());
        back.transform.SetParent(rigGo.transform, false);
        back.transform.localPosition = new Vector3(0f, 1.5f, -3.0f);
        back.transform.localScale = new Vector3(12f, 7f, 0.1f);
        back.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.045f, 0.056f, 0.078f));
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "CaseFloor";
        Destroy(floor.GetComponent<Collider>());
        floor.transform.SetParent(rigGo.transform, false);
        floor.transform.localPosition = new Vector3(0f, 0.692f, 0.4f);
        floor.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
        var fmat = MakeMat(new Color(0.062f, 0.074f, 0.096f));
        if (fmat.HasProperty("_Smoothness")) fmat.SetFloat("_Smoothness", 0.35f);
        floor.GetComponent<Renderer>().sharedMaterial = fmat;

        // сама модель кейса
        var model = CaseModel.Build(rigGo.transform);
        model.transform.localPosition = new Vector3(0f, 0.80f, 0f);
        model.transform.localRotation = Quaternion.Euler(casePitch, caseYaw, 0f);
        caseModelRoot = model.transform;

        // свет: тёплый ключевой, холодный контровой, мягкая подсветка и янтарное свечение снизу
        AddCaseSpot(rigGo.transform, "CaseKey", new Vector3(-1.3f, 1.85f, 1.55f), new Vector3(0f, 0.80f, 0f), new Color(1f, 0.95f, 0.88f), 4.6f, 58f, 34f, true);
        AddCaseSpot(rigGo.transform, "CaseRim", new Vector3(1.35f, 1.55f, -1.25f), new Vector3(0f, 0.80f, 0f), new Color(0.52f, 0.7f, 1f), 4.6f, 56f, 30f, false);
        AddCaseSpot(rigGo.transform, "CaseFill", new Vector3(-0.25f, 0.95f, 1.85f), new Vector3(0f, 0.80f, 0f), new Color(0.82f, 0.88f, 1f), 1.6f, 70f, 40f, false);
        var underGo = new GameObject("CaseUnderGlow");
        underGo.transform.SetParent(rigGo.transform, false);
        underGo.transform.localPosition = new Vector3(0f, 0.75f, 0.55f);
        var under = underGo.AddComponent<Light>();
        under.type = LightType.Point;
        under.color = new Color(1f, 0.62f, 0.24f);
        under.intensity = 0.28f;
        under.range = 1.0f;
        under.shadows = LightShadows.None;

        SetLayerRecursive(rigGo, CaseLayer);
    }

    void AddCaseSpot(Transform parent, string name, Vector3 pos, Vector3 target, Color color, float intensity, float angle, float inner, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.LookRotation(target - pos, Vector3.up);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = color;
        l.intensity = intensity;
        l.range = 9f;
        l.spotAngle = angle;
        l.innerSpotAngle = inner;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        l.shadowStrength = 0.8f;
    }

    void BuildGradients(Transform c)
    {
        // верхняя полоса-затемнение под вкладки
        var top = UiKit.MakeImage(c, "TopGrad", new Color(0f, 0f, 0f, 0.86f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -170f), new Vector2(0f, 0f));
        top.sprite = MakeGradientSprite(true);
        top.raycastTarget = false;

        // нижнее затемнение под карточку/кнопки
        var bottom = UiKit.MakeImage(c, "BottomGrad", new Color(0f, 0f, 0f, 0.78f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 300f));
        bottom.sprite = MakeGradientSprite(false);
        bottom.raycastTarget = false;
    }

    Sprite MakeGradientSprite(bool darkAtTop)
    {
        const int N = 256;
        var tex = new Texture2D(1, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[N];
        for (int i = 0; i < N; i++)
        {
            float t = i / (float)(N - 1); // 0 = низ, 1 = верх
            float a = darkAtTop ? t : (1f - t);
            px[i] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, 1f, N), new Vector2(0.5f, 0.5f), 100f);
    }

    void BuildSnow(Transform c)
    {
        var tex = Resources.Load<Texture2D>("Textures/snow_flake");
        if (tex == null) return;
        var spr = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        var root = new GameObject("Snow", typeof(RectTransform));
        root.transform.SetParent(c, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var rng = new System.Random(1337);
        for (int i = 0; i < 40; i++)
        {
            var img = new GameObject("F", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(root.transform, false);
            img.raycastTarget = false;
            img.sprite = spr;
            img.color = new Color(1f, 1f, 1f, 0.10f + (float)rng.NextDouble() * 0.26f);
            var frt = img.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0f);
            frt.pivot = new Vector2(0.5f, 0.5f);
            float size = 4f + (float)rng.NextDouble() * 9f;
            frt.sizeDelta = new Vector2(size, size);
            var f = new Flake();
            f.baseX = (float)rng.NextDouble() * 1920f;
            f.y = (float)rng.NextDouble() * 1080f;
            f.speed = 18f + (float)rng.NextDouble() * 40f;
            f.drift = 10f + (float)rng.NextDouble() * 26f;
            f.phase = (float)rng.NextDouble() * 6.28f;
            f.rt = frt;
            frt.anchoredPosition = new Vector2(f.baseX, f.y);
            flakes.Add(f);
        }
    }

    // ======================================================================
    // Верхняя панель: вкладки по центру
    // ======================================================================

    void BuildTopBar(Transform c)
    {
        var bar = UiKit.MakeImage(c, "TopBar", new Color(0.03f, 0.038f, 0.05f, 0.72f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -76f), new Vector2(0f, 0f));
        bar.raycastTarget = false;

        tabLines = new Image[TabNames.Length];
        tabTexts = new Text[TabNames.Length];
        float cx = 960f;
        const float gap = 34f;
        float[] widths = new float[TabNames.Length];
        float total = 0f;
        for (int i = 0; i < TabNames.Length; i++)
        {
            widths[i] = 16f * TabNames[i].Length + 44f;
            total += widths[i];
        }
        total += gap * (TabNames.Length - 1);
        float x = cx - total * 0.5f;

        for (int i = 0; i < TabNames.Length; i++)
        {
            int tabIndex = i;
            var b = FlatButton(bar.transform, "Tab_" + TabNames[i], new Color(1f, 1f, 1f, 0f),
                new Color(1f, 1f, 1f, 0.07f), new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0f),
                () => OnTabClicked(tabIndex));
            var brt = (RectTransform)b.transform;
            UiKit.PlaceTopLeft(brt, x, 0f, widths[i], 76f);
            var tx = UiKit.Label(b.transform, TabNames[i], 25, C_TextDim);
            tx.fontStyle = FontStyle.Bold;
            var ln = UiKit.MakeImage(b.transform, "Line", C_Accent,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f));
            ln.raycastTarget = false;
            tabLines[i] = ln; tabTexts[i] = tx;
            x += widths[i] + gap;
        }

        // версия — левее правой колонки, чтобы не накладывалась на «ЛОББИ»
        var ver = UiKit.Label(bar.transform, "v0.1 · прототип локации", 14, C_TextMuted, TextAnchor.MiddleRight);
        var vrt = ver.rectTransform;
        vrt.anchorMin = new Vector2(1f, 0.5f); vrt.anchorMax = new Vector2(1f, 0.5f); vrt.pivot = new Vector2(1f, 0.5f);
        vrt.anchoredPosition = new Vector2(-270f, 0f); vrt.sizeDelta = new Vector2(360f, 30f);
    }

    void OnTabClicked(int tabIndex)
    {
        int view = TabViews[tabIndex];
        if (view < 0)
        {
            stubTab = tabIndex;
            stubTitle.text = TabNames[tabIndex];
            stubDesc.text = "Раздел появится позже";
            ShowView(4);
        }
        else
        {
            ShowView(view);
        }
    }

    // ======================================================================
    // Левая колонка иконок
    // ======================================================================

    void BuildSideIcons(Transform c)
    {
        // горизонтальный ряд в левом верхнем углу, как в референсе CS2
        float x = 20f, y = 18f;
        IconButton(c, "IcoHome", MenuIcons.Home, "Главная", () => ShowView(0), x, y, 42f);
        IconButton(c, "IcoDisk", MenuIcons.Disk, "Сохранения", () => ShowView(1), x + 46f, y, 42f);
        IconButton(c, "IcoGear", MenuIcons.Gear, "Настройки", () => ShowView(2), x + 92f, y, 42f);
        IconButton(c, "IcoPower", MenuIcons.Power, "Выход", () => ScreenFade.Ensure().FadeOutAndQuit(0.25f), x + 138f, y, 42f);
    }

    Button IconButton(Transform parent, string name, Sprite icon, string tip, System.Action onClick, float x, float y, float size)
    {
        var b = FlatButton(parent, name, new Color(1f, 1f, 1f, 0.06f), new Color(1f, 1f, 1f, 0.16f),
            new Color(1f, 1f, 1f, 0.24f), new Color(1f, 1f, 1f, 0.04f), onClick);
        UiKit.PlaceTopLeft((RectTransform)b.transform, x, y, size, size);
        var img = UiKit.MakeImage(b.transform, "Icon", C_Text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        img.sprite = icon;
        img.rectTransform.sizeDelta = new Vector2(size * 0.56f, size * 0.56f);
        img.raycastTarget = false;
        var hv = b.gameObject.AddComponent<UiHover>();
        var imgC = img;
        var bImg = b.GetComponent<Image>();
        hv.onEnter = () => { imgC.color = C_Accent; };
        hv.onExit = () => { imgC.color = C_Text; };
        return b;
    }

    // ======================================================================
    // Центральный экран «Играть»: большая кнопка под персонажем
    // ======================================================================

    // Нижняя плашка под персонажем (ник, ранг, статы) — как в референсе CS2
    Text tagName, tagExp, tagRank;
    Button playBig, savesBtn;
    Text playBigText;

    void BuildPlayView(Transform c)
    {
        playView = new GameObject("PlayView", typeof(RectTransform));
        playView.transform.SetParent(c, false);
        var prt = playView.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
        Transform t = playView.transform;

        // плашка под ногами персонажа
        var tag = UiKit.MakeImage(t, "PlayerTag", new Color(0.05f, 0.06f, 0.08f, 0.62f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
        tag.rectTransform.pivot = new Vector2(0.5f, 0f);
        tag.rectTransform.anchoredPosition = new Vector2(0f, 158f);
        tag.rectTransform.sizeDelta = new Vector2(280f, 132f);
        tag.raycastTarget = false;

        tagName = UiKit.Label(tag.transform, "САНТЕХНИК", 20, C_Text, TextAnchor.MiddleCenter);
        tagName.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(tagName.rectTransform, 0f, 8f, 280f, 28f);

        tagExp = UiKit.Label(tag.transform, "0 / 24", 15, C_Accent, TextAnchor.MiddleCenter);
        tagExp.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(tagExp.rectTransform, 0f, 36f, 280f, 22f);

        tagRank = UiKit.Label(tag.transform, "УРОВЕНЬ 1 · АВАРИЙНАЯ СЛУЖБА", 11, C_TextDim, TextAnchor.MiddleCenter);
        UiKit.PlaceTopLeft(tagRank.rectTransform, 0f, 60f, 280f, 18f);

        // жёлтая полоска-акцент, как уровень в CS2
        var lvl = UiKit.MakeImage(tag.transform, "LvlBar", C_Accent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceTopLeft(lvl.rectTransform, 40f, 86f, 200f, 22f);
        lvl.raycastTarget = false;
        var lt = UiKit.Label(lvl.transform, "СМЕНА 01", 13, C_DarkText);
        lt.fontStyle = FontStyle.Bold;

        // главная кнопка «ИГРАТЬ» слева внизу
        playBig = FlatButton(t, "PlayBig", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f),
            new Color(0.6f, 0.45f, 0.2f, 1f), null);
        var pbrt = (RectTransform)playBig.transform;
        pbrt.anchorMin = pbrt.anchorMax = new Vector2(0f, 0f);
        pbrt.pivot = new Vector2(0f, 0f);
        pbrt.anchoredPosition = new Vector2(96f, 96f);
        pbrt.sizeDelta = new Vector2(360f, 74f);
        playBigText = UiKit.Label(playBig.transform, "ИГРАТЬ", 30, C_DarkText);
        playBigText.fontStyle = FontStyle.Bold;
        playBig.onClick.AddListener(OnPlayBig);

        // вторая кнопка «СОХРАНЕНИЯ»
        savesBtn = FlatButton(t, "SavesBtn", new Color(1f, 1f, 1f, 0.07f), new Color(1f, 1f, 1f, 0.16f),
            new Color(1f, 1f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.05f), () => ShowView(1));
        var sbrt = (RectTransform)savesBtn.transform;
        sbrt.anchorMin = sbrt.anchorMax = new Vector2(0f, 0f);
        sbrt.pivot = new Vector2(0f, 0f);
        sbrt.anchoredPosition = new Vector2(96f, 40f);
        sbrt.sizeDelta = new Vector2(360f, 42f);
        var sbt = UiKit.Label(savesBtn.transform, "СОХРАНЕНИЯ", 17, C_Text, TextAnchor.MiddleLeft);
        sbt.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(sbt.rectTransform, 18f, 0f, 300f, 42f);

        // подсказка внизу слева
        var hint = UiKit.Label(t, "ENTER — играть   ·   ESC — назад", 13, C_TextMuted, TextAnchor.MiddleLeft);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0f, 0f);
        hint.rectTransform.pivot = new Vector2(0f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(96f, 14f);
        hint.rectTransform.sizeDelta = new Vector2(500f, 20f);
    }

    void OnPlayBig()
    {
        if (SaveSystem.Latest() != null) ContinueGame(); else StartNewGame();
    }

    // ======================================================================
    // Экран сохранений
    // ======================================================================

    void BuildSavesView(Transform c)
    {
        savesView = new GameObject("SavesView", typeof(RectTransform));
        savesView.transform.SetParent(c, false);
        var rt = savesView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = savesView.transform;

        var kicker = UiKit.Label(t, "АРХИВ СМЕН", 14, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 100f, 100f, 420f, 22f);
        var heading = UiKit.Label(t, "СОХРАНЕННЫЕ ИГРЫ", 40, C_Text, TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(heading.rectTransform, 96f, 122f, 900f, 54f);

        var listGo = new GameObject("List", typeof(RectTransform));
        listGo.transform.SetParent(t, false);
        savesList = listGo.transform;
        UiKit.PlaceTopLeft((RectTransform)listGo.transform, 100f, 192f, 980f, 760f);

        savesView.SetActive(false);
    }

    void ShowSaves()
    {
        if (savesList == null) return;
        foreach (Transform ch in savesList) Destroy(ch.gameObject);
        var list = SaveSystem.List();
        if (list.Count == 0)
        {
            var empty = UiKit.Label(savesList, "Сохранений пока нет — начните новую смену", 24, C_TextDim, TextAnchor.MiddleLeft);
            UiKit.PlaceTopLeft(empty.rectTransform, 0f, 120f, 980f, 40f);
            return;
        }
        int shown = Mathf.Min(list.Count, 7);
        for (int i = 0; i < shown; i++)
        {
            var s = list[i];
            float y = i * 92f;
            var row = MakeCard(savesList, "Row" + i, C_Panel, 0f, y, 980f, 82f, -1f);

            var nm = UiKit.Label(row.transform, s.name ?? "Сохранение", 23, C_Text, TextAnchor.MiddleLeft);
            nm.fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(nm.rectTransform, 24f, 10f, 420f, 30f);
            var dt = UiKit.Label(row.transform, s.savedAt ?? "", 14, C_TextMuted, TextAnchor.MiddleLeft);
            UiKit.PlaceTopLeft(dt.rectTransform, 24f, 44f, 420f, 20f);

            string stat = "Заказов: " + s.ordersDone + " / 24   ·   " + s.money + " ₽";
            var st = UiKit.Label(row.transform, stat, 16, C_TextDim, TextAnchor.MiddleLeft);
            UiKit.PlaceTopLeft(st.rectTransform, 420f, 26f, 320f, 28f);

            var bLoad = UiKit.MakeButton(row.transform, "ЗАГРУЗИТЬ", 17, null);
            var lrt = (RectTransform)bLoad.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(1f, 0.5f); lrt.anchorMax = new Vector2(1f, 0.5f); lrt.pivot = new Vector2(1f, 0.5f);
            lrt.anchoredPosition = new Vector2(-210f, 0f); lrt.sizeDelta = new Vector2(170f, 42f);
            bLoad.GetComponent<Image>().color = C_Accent;
            var lt = bLoad.GetComponentInChildren<Text>();
            if (lt != null) { lt.color = C_DarkText; lt.fontStyle = FontStyle.Bold; }
            bLoad.onClick.AddListener(() => { GameState.PendingSave = s; GameState.LobbyLaunchMembers = null; LoadingScreen.LoadScene("Location", 3.3f, "Загрузка сохранения · " + (s.name ?? "смена")); });

            var bDel = UiKit.MakeButton(row.transform, "УДАЛИТЬ", 17, null);
            var drt = (RectTransform)bDel.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(1f, 0.5f); drt.anchorMax = new Vector2(1f, 0.5f); drt.pivot = new Vector2(1f, 0.5f);
            drt.anchoredPosition = new Vector2(-24f, 0f); drt.sizeDelta = new Vector2(150f, 42f);
            bDel.onClick.AddListener(() => { SaveSystem.Delete(s); ShowSaves(); RefreshPlayCard(); RefreshProfile(); });
        }
    }

    // ======================================================================
    // ======================================================================
    // Экран «ИНВЕНТАРЬ»: коллекция скинов (4 ножа × 5 скинов, включая радужный 0.02%)
    // ======================================================================

    void BuildInventoryView(Transform c)
    {
        invView = new GameObject("InventoryView", typeof(RectTransform));
        invView.transform.SetParent(c, false);
        var rt = invView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = invView.transform;

        // затемнение под левой колонкой, чтобы модель с ножом справа оставалась яркой
        var leftDim = UiKit.MakeImage(t, "LeftDim", new Color(0.02f, 0.025f, 0.03f, 0.78f),
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(876f, -80f));
        leftDim.raycastTarget = false;

        var kicker = UiKit.Label(t, "КОЛЛЕКЦИЯ · " + SkinCatalog.Skins.Length + " СКИНОВ", 14, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 100f, 86f, 420f, 22f);
        var heading = UiKit.Label(t, "ИНВЕНТАРЬ", 40, C_Text, TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(heading.rectTransform, 96f, 108f, 460f, 54f);
        invSubT = UiKit.Label(t, "", 14, C_TextDim, TextAnchor.MiddleLeft);
        invSubT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(invSubT.rectTransform, 100f, 160f, 590f, 22f);

        // кнопка «КОСТЮМЫ» в шапке (витрина убрана)
        var invCostumeBtn = FlatButton(t, "InvCostumeBtn", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.4f, 0.36f, 0.28f, 1f), () => ShowView(CostumeViewIdx));
        var icb2Rt = (RectTransform)invCostumeBtn.transform;
        icb2Rt.anchorMin = icb2Rt.anchorMax = new Vector2(0f, 1f); icb2Rt.pivot = new Vector2(0f, 1f);
        icb2Rt.anchoredPosition = new Vector2(700f, -112f); icb2Rt.sizeDelta = new Vector2(160f, 38f);
        var icb2T = UiKit.Label(invCostumeBtn.transform, "КОСТЮМЫ", 13, C_DarkText);
        icb2T.fontStyle = FontStyle.Bold;

        // левая колонка категорий — как список предметов в инвентаре CS2
        string[] tabNames = { "КЕРАМБИТ", "НОЖ-БАБОЧКА", "ШТЫК-НОЖ M9", "ОХОТНИЧИЙ НОЖ" };
        invKnifeTabBtns = new Button[KnifeModels.Keys.Length];
        invKnifeTabT = new Text[KnifeModels.Keys.Length];
        invKnifeTabCountT = new Text[KnifeModels.Keys.Length];
        invKnifeTabLines = new Image[KnifeModels.Keys.Length];
        for (int i = 0; i < KnifeModels.Keys.Length; i++)
        {
            int ki = i;
            var tb = MakeCard(t, "KnifeTab" + i, C_Panel, 96f, 198f + i * 72f, 190f, 64f, 1.03f);
            tb.onClick.AddListener(() => SelectKnifeTab(ki));
            invKnifeTabBtns[i] = tb;
            invKnifeTabLines[i] = UiKit.MakeImage(tb.transform, "Line", C_Accent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1.5f, 1.5f), new Vector2(5f, -1.5f));
            invKnifeTabLines[i].raycastTarget = false;
            invKnifeTabT[i] = UiKit.Label(tb.transform, tabNames[i], 13, C_Text, TextAnchor.MiddleLeft);
            invKnifeTabT[i].fontStyle = FontStyle.Bold;
            invKnifeTabT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(invKnifeTabT[i].rectTransform, 16f, 12f, 166f, 20f);
            invKnifeTabCountT[i] = UiKit.Label(tb.transform, "", 11, C_TextDim, TextAnchor.MiddleLeft);
            invKnifeTabCountT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(invKnifeTabCountT[i].rectTransform, 16f, 34f, 166f, 18f);
        }

        // сетка скинов выбранного ножа: 3×2 карточки
        invSkinCardGo = new GameObject[InvSkinSlots];
        invSkinCardBorder = new Image[InvSkinSlots];
        invSkinCardFill = new Image[InvSkinSlots];
        invSkinRaw = new RawImage[InvSkinSlots];
        invSkinLockGo = new GameObject[InvSkinSlots];
        invSkinBadgeT = new Text[InvSkinSlots];
        invSkinNameT = new Text[InvSkinSlots];
        invSkinRarityT = new Text[InvSkinSlots];
        invSkinPriceT = new Text[InvSkinSlots];
        invSkinLockT = new Text[InvSkinSlots];
        invCardMiniT = new Text[InvSkinSlots];
        for (int i = 0; i < InvSkinSlots; i++)
        {
            float x = 300f + (i % 3) * 188f;
            float y = 198f + (i / 3) * 232f;
            var card = MakeCard(t, "Skin" + i, C_Panel, x, y, 178f, 220f, -1f);
            invSkinCardGo[i] = card.gameObject;
            invSkinCardBorder[i] = card.GetComponent<Image>();
            var fillTr = card.transform.Find("Fill");
            invSkinCardFill[i] = fillTr != null ? fillTr.GetComponent<Image>() : null;

            var strip = UiKit.MakeImage(card.transform, "Strip", C_Accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1.5f, -5f), new Vector2(-1.5f, -1.5f));
            strip.raycastTarget = false;

            var imgGo = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
            imgGo.transform.SetParent(card.transform, false);
            var irt = imgGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 1f); irt.anchorMax = new Vector2(0.5f, 1f); irt.pivot = new Vector2(0.5f, 1f);
            irt.anchoredPosition = new Vector2(0f, -8f);
            irt.sizeDelta = new Vector2(158f, 92f);
            var raw = imgGo.GetComponent<RawImage>();
            raw.color = Color.white;
            raw.raycastTarget = false;
            invSkinRaw[i] = raw;

            invSkinNameT[i] = UiKit.Label(card.transform, "", 13, C_Text, TextAnchor.MiddleLeft);
            invSkinNameT[i].fontStyle = FontStyle.Bold;
            invSkinNameT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(invSkinNameT[i].rectTransform, 10f, 104f, 158f, 20f);
            invSkinRarityT[i] = UiKit.Label(card.transform, "", 11, C_Accent, TextAnchor.MiddleLeft);
            invSkinRarityT[i].fontStyle = FontStyle.Bold;
            invSkinRarityT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(invSkinRarityT[i].rectTransform, 10f, 124f, 158f, 16f);
            invSkinPriceT[i] = UiKit.Label(card.transform, "", 11, C_TextDim, TextAnchor.MiddleLeft);
            invSkinPriceT[i].fontStyle = FontStyle.Bold;
            invSkinPriceT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(invSkinPriceT[i].rectTransform, 10f, 142f, 158f, 16f);
            var mini = UiKit.Label(card.transform, "", 10, C_TextMuted, TextAnchor.UpperLeft);
            mini.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.PlaceTopLeft(mini.rectTransform, 10f, 160f, 158f, 40f);
            invCardMiniT[i] = mini;

            invSkinBadgeT[i] = UiKit.Label(card.transform, "В КОЛЛЕКЦИИ", 10, C_Green, TextAnchor.UpperLeft);
            invSkinBadgeT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(invSkinBadgeT[i].rectTransform, 12f, 8f, 150f, 14f);

            var lockGo = new GameObject("Lock", typeof(RectTransform), typeof(Image));
            lockGo.transform.SetParent(card.transform, false);
            var lrt = lockGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 1f); lrt.anchorMax = new Vector2(0.5f, 1f); lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, -8f);
            lrt.sizeDelta = new Vector2(158f, 92f);
            var limg = lockGo.GetComponent<Image>();
            limg.color = new Color(0.03f, 0.04f, 0.055f, 0.68f);
            limg.raycastTarget = false;
            var licoGo = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
            licoGo.transform.SetParent(lockGo.transform, false);
            var lic = licoGo.GetComponent<Image>();
            lic.sprite = MenuIcons.Lock;
            lic.color = new Color(0.95f, 0.94f, 0.9f, 0.9f);
            lic.raycastTarget = false;
            UiKit.PlaceCenter(licoGo.GetComponent<RectTransform>(), 0f, 10f, 28f, 28f);
            invSkinLockT[i] = UiKit.Label(lockGo.transform, "ИЗ КЕЙСА", 10, C_Accent);
            invSkinLockT[i].fontStyle = FontStyle.Bold;
            invSkinLockT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceCenter(invSkinLockT[i].rectTransform, 0f, -22f, 150f, 16f);
            invSkinLockGo[i] = lockGo;

            int si = i;
            card.onClick.AddListener(() => SelectSkinSlot(si));
        }

        // нижняя панель: осмотр предмета с превью (как окно осмотра в CS2)
        var info = MakeCard(t, "KnifeInfo", C_Panel, 96f, 668f, 748f, 330f, -1f);
        var infoR = (RectTransform)info.transform;
        var infoKicker = UiKit.Label(infoR, "ОСМОТР ПРЕДМЕТА", 12, C_Accent, TextAnchor.MiddleLeft);
        infoKicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(infoKicker.rectTransform, 18f, 10f, 380f, 18f);

        var prevGo = new GameObject("InspectPreview", typeof(RectTransform), typeof(RawImage));
        prevGo.transform.SetParent(infoR, false);
        invInspRaw = prevGo.GetComponent<RawImage>();
        invInspRaw.raycastTarget = false;
        UiKit.PlaceTopLeft(invInspRaw.rectTransform, 18f, 34f, 300f, 170f);

        invInfoNameT = UiKit.Label(infoR, "", 24, C_Text, TextAnchor.MiddleLeft);
        invInfoNameT.fontStyle = FontStyle.Bold;
        invInfoNameT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(invInfoNameT.rectTransform, 334f, 34f, 396f, 32f);
        invInfoRarityT = UiKit.Label(infoR, "", 12, C_Accent, TextAnchor.MiddleLeft);
        invInfoRarityT.fontStyle = FontStyle.Bold;
        invInfoRarityT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(invInfoRarityT.rectTransform, 334f, 70f, 396f, 18f);
        invInfoStateT = UiKit.Label(infoR, "", 12, C_Green, TextAnchor.MiddleLeft);
        invInfoStateT.fontStyle = FontStyle.Bold;
        invInfoStateT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(invInfoStateT.rectTransform, 334f, 96f, 396f, 20f);
        invInfoFinishT = UiKit.Label(infoR, "", 12, C_TextDim, TextAnchor.UpperLeft);
        invInfoFinishT.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(invInfoFinishT.rectTransform, 334f, 122f, 396f, 44f);
        invInfoPriceT = UiKit.Label(infoR, "", 19, C_Accent, TextAnchor.MiddleLeft);
        invInfoPriceT.fontStyle = FontStyle.Bold;
        invInfoPriceT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(invInfoPriceT.rectTransform, 334f, 172f, 396f, 26f);

        var sep = UiKit.MakeImage(infoR, "Sep", new Color(1f, 1f, 1f, 0.10f), new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        sep.raycastTarget = false;
        UiKit.PlaceTopLeft(sep.rectTransform, 18f, 214f, 712f, 1f);

        var desc = UiKit.Label(infoR, "", 14, C_TextMuted, TextAnchor.UpperLeft);
        desc.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(desc.rectTransform, 18f, 224f, 490f, 92f);
        invDescT = desc;

        invCaseBtn = FlatButton(infoR, "InvCaseBtn", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.4f, 0.36f, 0.28f, 1f), () => OpenCaseOfInspected());
        var icbRt = (RectTransform)invCaseBtn.transform;
        icbRt.anchorMin = icbRt.anchorMax = new Vector2(0f, 1f); icbRt.pivot = new Vector2(0f, 1f);
        icbRt.anchoredPosition = new Vector2(532f, -252f); icbRt.sizeDelta = new Vector2(196f, 52f);
        var icbT = UiKit.Label(invCaseBtn.transform, "ОТКРЫТЬ КЕЙС", 15, C_DarkText);
        icbT.fontStyle = FontStyle.Bold;

        invView.SetActive(false);

        // стартовый нож и скин — из выбранного в аккаунте
        string curId = KnifeModels.CurrentSkinId();
        var curSkin = SkinCatalog.Find(curId);
        invKnifeTab = curSkin != null ? Mathf.Max(0, KnifeModels.KnifeIndex(curSkin.knife)) : 0;
        invInspected = curSkin != null ? SkinCatalog.FindSkin(curId) : 0;
        RebuildSkinCards();
    }

    void SelectKnifeTab(int knifeIdx)
    {
        invKnifeTab = Mathf.Clamp(knifeIdx, 0, KnifeModels.Keys.Length - 1);
        invInspected = -1;
        RebuildSkinCards();
    }

    // Перерисовывает вкладки ножей и карточки скинов выбранного ножа.
    void RebuildSkinCards()
    {
        if (invSkinCardGo == null) return;
        var skins = SkinCatalog.SkinsOfKnife(KnifeModels.Keys[invKnifeTab]);
        string selId = KnifeModels.CurrentSkinId();

        // если осмотренный скин не из этой вкладки — осматриваем выбранный в руке или первый
        bool inTab = false;
        for (int i = 0; i < skins.Length; i++)
            if (SkinCatalog.FindSkin(skins[i].id) == invInspected) inTab = true;
        if (!inTab)
        {
            invInspected = -1;
            for (int i = 0; i < skins.Length; i++)
                if (skins[i].id == selId) invInspected = SkinCatalog.FindSkin(skins[i].id);
            if (invInspected < 0) invInspected = SkinCatalog.FindSkin(skins[0].id);
        }

        for (int i = 0; i < KnifeModels.Keys.Length; i++)
        {
            bool act = i == invKnifeTab;
            var kSkins = SkinCatalog.SkinsOfKnife(KnifeModels.Keys[i]);
            int ownCnt = 0;
            for (int j = 0; j < kSkins.Length; j++) if (Account.Owns(kSkins[j].id)) ownCnt++;
            if (invKnifeTabLines[i] != null) invKnifeTabLines[i].enabled = act;
            if (invKnifeTabT[i] != null) invKnifeTabT[i].color = act ? C_Accent : C_Text;
            if (invKnifeTabCountT != null && invKnifeTabCountT[i] != null)
            {
                invKnifeTabCountT[i].text = ownCnt + " / " + kSkins.Length + " в коллекции";
                invKnifeTabCountT[i].color = act ? C_Text : C_TextDim;
            }
            if (invKnifeTabBtns[i] != null)
            {
                var img = invKnifeTabBtns[i].GetComponent<Image>();
                if (img != null) img.color = act ? C_Accent : C_Border;
                var fillT = invKnifeTabBtns[i].transform.Find("Fill");
                if (fillT != null)
                {
                    var fim = fillT.GetComponent<Image>();
                    if (fim != null) fim.color = act ? C_PanelHi : C_Panel;
                }
            }
        }

        for (int i = 0; i < InvSkinSlots; i++)
        {
            bool show = i < skins.Length;
            invSkinCardGo[i].SetActive(show);
            if (!show) continue;
            var s = skins[i];
            int sidx = SkinCatalog.FindSkin(s.id);
            int caseIdx = Account.CaseIndexOfSkin(sidx);
            bool owned = Account.Owns(s.id);
            bool selected = owned && selId == s.id;
            var col = s.rainbow ? new Color(0.95f, 0.55f, 0.85f) : SkinCatalog.Col(s.rgb);
            var strip = invSkinCardGo[i].transform.Find("Strip");
            if (strip != null) strip.GetComponent<Image>().color = col;
            invSkinRaw[i].texture = SkinTex(s);
            invSkinRaw[i].color = owned ? Color.white : new Color(0.30f, 0.32f, 0.37f, 0.55f);
            invSkinNameT[i].text = s.finish;
            invSkinNameT[i].color = s.rainbow ? new Color(1f, 0.72f, 0.95f) : C_Text;
            invSkinRarityT[i].text = s.rarity;
            invSkinRarityT[i].color = s.rainbow ? new Color(1f, 0.5f, 0.85f) : C_Accent;
            invSkinPriceT[i].text = s.priceRub.ToString("N0") + " ₽ · " + Account.PriceMc(s).ToString("N0") + " MC";
            invCardMiniT[i].text = s.desc.Length > 44 ? s.desc.Substring(0, 42) + "…" : s.desc;
            invSkinBadgeT[i].gameObject.SetActive(owned);
            invSkinBadgeT[i].text = selected ? "◀ В РУКЕ" : "В КОЛЛЕКЦИИ";
            invSkinBadgeT[i].color = selected ? C_Accent : C_Green;
            invSkinLockGo[i].SetActive(!owned);
            invSkinLockT[i].text = "ИЗ КЕЙСА " + (caseIdx >= 0 ? SkinCatalog.Cases[caseIdx].name : "");
        }
        RefreshSkinCardVisuals();
        UpdateSkinInfo();
        RefreshInvOwnership();
    }

    void RefreshInvOwnership()
    {
        if (invSubT != null)
            invSubT.text = "Скины  ·  в коллекции " + Account.OwnedCount + " / " + SkinCatalog.Skins.Length + "  ·  выбранный — в руке и в хотбаре (слот 2)";
    }

    void RefreshSkinCardVisuals()
    {
        var skins = SkinCatalog.SkinsOfKnife(KnifeModels.Keys[invKnifeTab]);
        for (int i = 0; i < skins.Length && i < InvSkinSlots; i++)
        {
            bool ins = SkinCatalog.FindSkin(skins[i].id) == invInspected;
            if (invSkinCardBorder[i] != null) invSkinCardBorder[i].color = ins ? C_Accent : C_Border;
            if (invSkinCardFill[i] != null) invSkinCardFill[i].color = ins ? new Color(0.155f, 0.13f, 0.085f, 0.97f) : C_Panel;
        }
    }

    // Клик по карточке скина: полученный — сразу берём в руку, неполученный — только осматриваем.
    void SelectSkinSlot(int slot)
    {
        var skins = SkinCatalog.SkinsOfKnife(KnifeModels.Keys[invKnifeTab]);
        if (slot < 0 || slot >= skins.Length) return;
        var s = skins[slot];
        invInspected = SkinCatalog.FindSkin(s.id);
        if (Account.Owns(s.id))
        {
            Account.SetSelection(s.id);
            GameState.SelectedKnife = s.id;
            RefreshHeldKnife();
        }
        RebuildSkinCards();
    }

    void UpdateSkinInfo()
    {
        int idx = invInspected;
        if (idx < 0 || idx >= SkinCatalog.Skins.Length) return;
        var s = SkinCatalog.Skins[idx];
        int caseIdx = Account.CaseIndexOfSkin(idx);
        bool owned = Account.Owns(s.id);
        bool selected = owned && GameState.SelectedKnife == s.id;
        if (invInfoNameT != null) invInfoNameT.text = s.name;
        if (invInspRaw != null)
        {
            invInspRaw.texture = SkinTex(s);
            invInspRaw.color = owned ? Color.white : new Color(0.50f, 0.54f, 0.60f, 0.80f);
        }
        if (invInfoRarityT != null) invInfoRarityT.text = s.rarity + "  ·  " + (owned ? "В КОЛЛЕКЦИИ" : "ИЗ КЕЙСА");
        if (invInfoStateT != null)
        {
            if (!owned)
            {
                invInfoStateT.text = "НЕ ПОЛУЧЕН · ВЫПАДАЕТ ИЗ КЕЙСА " + (caseIdx >= 0 ? SkinCatalog.Cases[caseIdx].name : "") + " · ШАНС " + SkinCatalog.ChanceText(SkinCatalog.ChanceInCase(SkinCatalog.Cases[Mathf.Max(0, caseIdx)], s));
                invInfoStateT.color = C_TextMuted;
            }
            else if (selected) { invInfoStateT.text = "В РУКЕ ПЕРСОНАЖА И В ХОТБАРЕ (СЛОТ 2)"; invInfoStateT.color = C_Green; }
            else { invInfoStateT.text = "В КОЛЛЕКЦИИ · НАЖМИТЕ, ЧТОБЫ ВЗЯТЬ"; invInfoStateT.color = C_TextDim; }
        }
        if (invInfoFinishT != null)
        {
            invInfoFinishT.text = "Шанс в кейсе: " + SkinCatalog.ChanceText(SkinCatalog.ChanceInCase(SkinCatalog.Cases[Mathf.Max(0, caseIdx)], s)) + "  ·  " + (caseIdx >= 0 ? SkinCatalog.Cases[caseIdx].sub : "");
            invInfoFinishT.color = C_TextDim;
        }
        if (invInfoPriceT != null) invInfoPriceT.text = s.priceRub.ToString("N0") + " ₽ · " + Account.PriceMc(s).ToString("N0") + " MC";
        if (invDescT != null) invDescT.text = s.desc;
        if (invCaseBtn != null) invCaseBtn.gameObject.SetActive(!owned);
    }

    void OpenCaseOfInspected()
    {
        int idx = invInspected;
        if (idx >= 0 && idx < SkinCatalog.Skins.Length)
        {
            int ci = Account.CaseIndexOfSkin(idx);
            if (ci >= 0) { caseSelected = ci; Account.SetSelectedCase(SkinCatalog.Cases[ci].id); }
        }
        ShowView(CaseViewIdx);
    }

// ======================================================================
    // Экран «МАГАЗИН · КЕЙС»: выбор кейса, кошелёк, 3D-кейс, рулетка по скинам
    // ======================================================================

    int TotalCaseCount { get { return SkinCatalog.Cases.Length + CostumeCatalog.Cases.Length; } }
    bool IsCostumeCase(int idx) { return idx >= SkinCatalog.Cases.Length; }
    CostumeCatalog.CostumeCase CostumeCaseAt(int idx)
    {
        return CostumeCatalog.Cases[Mathf.Clamp(idx - SkinCatalog.Cases.Length, 0, CostumeCatalog.Cases.Length - 1)];
    }

    bool AllCostumesOwnedOfCase(CostumeCatalog.CostumeCase cc)
    {
        var pool = CostumeCatalog.Pool(cc);
        if (pool.Length == 0) return true;
        for (int i = 0; i < pool.Length; i++) if (!Account.OwnsCostume(pool[i].id)) return false;
        return true;
    }

    void SelectCase(int idx)
    {
        idx = Mathf.Clamp(idx, 0, TotalCaseCount - 1);
        caseSelected = idx;
        if (!IsCostumeCase(idx)) Account.SetSelectedCase(SkinCatalog.Cases[idx].id);
        if (caseView != null)
        {
            RebuildCaseTabs();
            ApplyCaseLook();
            BuildCaseContents();
            RefreshCaseUi();
        }
    }

    Texture2D SkinTex(SkinCatalog.Skin s)
    {
        if (s == null) return null;
        Texture2D t;
        if (skinTexCache.TryGetValue(s.preview, out t) && t != null) return t;
        t = Resources.Load<Texture2D>("Textures/Knives/" + s.preview);
        skinTexCache[s.preview] = t;
        return t;
    }

    void RebuildCaseTabs()
    {
        if (caseTabBtns == null) return;
        for (int i = 0; i < caseTabBtns.Length; i++)
        {
            bool act = i == caseSelected;
            if (caseTabLines != null && caseTabLines[i] != null) caseTabLines[i].enabled = act;
            if (caseTabT != null && caseTabT[i] != null) caseTabT[i].color = act ? C_DarkText : C_Text;
            if (caseTabBtns[i] != null)
            {
                var img = caseTabBtns[i].GetComponent<Image>();
                if (img != null) img.color = act ? new Color(0.91f, 0.63f, 0.11f, 0.96f) : Color.white;
            }
        }
    }

    // Перекраска 3D-кейса под выбранный: корпус — тёмный базовый, акцент (полосы/эмблема) — цветовой.
    void ApplyCaseLook()
    {
        if (caseModelRoot == null) return;
        Color baseCol, acc;
        if (IsCostumeCase(caseSelected))
        {
            var cc = CostumeCaseAt(caseSelected);
            baseCol = CostumeCatalog.Col(cc.rgbBase);
            acc = CostumeCatalog.Col(cc.rgbAccent);
        }
        else
        {
            var c = SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
            baseCol = SkinCatalog.Col(c.rgbBase);
            acc = SkinCatalog.Col(c.rgbAccent);
        }
        Color darkBase = new Color(baseCol.r * 0.45f, baseCol.g * 0.45f, baseCol.b * 0.45f, 1f);
        Color accEm = new Color(acc.r * 0.5f, acc.g * 0.5f, acc.b * 0.5f, 1f);
        foreach (var mr in caseModelRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = mr.sharedMaterial;
            if (m == null) continue;
            string n = mr.name;
            bool accent = n.IndexOf("AmberBand") >= 0 || n.IndexOf("EmblemStripe") >= 0;
            bool body = n.IndexOf("Body") >= 0 || n.IndexOf("Lid") >= 0 || n.IndexOf("TopPlate") >= 0 || n.IndexOf("TopRib") >= 0
                || n.IndexOf("Rib") >= 0 || n.IndexOf("Seam") >= 0 || n.IndexOf("Plate") >= 0;
            if (accent)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", acc);
                if (m.HasProperty("_Color")) m.SetColor("_Color", acc);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", accEm);
            }
            else if (body)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", darkBase);
                if (m.HasProperty("_Color")) m.SetColor("_Color", darkBase);
            }
        }
    }

    void BuildCaseContents()
    {
        if (caseContentNameT == null) return;

        if (IsCostumeCase(caseSelected))
        {
            // строки скинов скрываем
            if (caseContentRowGo != null)
                for (int i = 0; i < caseContentRowGo.Length; i++)
                    if (caseContentRowGo[i] != null) caseContentRowGo[i].SetActive(false);
            if (caseContentCapT != null) caseContentCapT.text = "СОДЕРЖИМОЕ КЕЙСА КОСТЮМОВ · РЕДКИЕ 4–7%, ОСТАЛЬНЫЕ — ПО ЦЕНЕ";

            var cc = CostumeCaseAt(caseSelected);
            var pool = CostumeCatalog.Pool(cc);
            if (cstRowGo != null)
                for (int i = 0; i < cstRowGo.Length; i++)
                {
                    bool show = i < pool.Length && cstRowGo[i] != null;
                    cstRowGo[i].SetActive(show);
                    if (!show) continue;
                    var cs = pool[i];
                    cstNameT[i].text = cs.name;
                    cstNameT[i].color = cs.rare ? new Color(1f, 0.72f, 0.95f) : C_Text;
                    cstChanceT[i].text = CostumeCatalog.ChanceText(CostumeCatalog.ChanceInCase(cc, cs));
                    bool o = Account.OwnsCostume(cs.id);
                    cstOwnedT[i].text = o ? "В КОЛЛЕКЦИИ" : "не получен";
                    cstOwnedT[i].color = o ? C_Green : C_TextMuted;
                }
            return;
        }

        if (cstRowGo != null)
            for (int i = 0; i < cstRowGo.Length; i++)
                if (cstRowGo[i] != null) cstRowGo[i].SetActive(false);
        if (caseContentCapT != null) caseContentCapT.text = "СОДЕРЖИМОЕ КЕЙСА · ШАНС ОБРАТНО ПРОПОРЦИОНАЛЕН ЦЕНЕ";

        var c = SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
        var poolSkin = SkinCatalog.CasePools(c);
        for (int i = 0; i < caseContentNameT.Length; i++)
        {
            bool show = i < poolSkin.Length;
            if (caseContentRowGo != null && caseContentRowGo[i] != null) caseContentRowGo[i].SetActive(show);
            if (!show) continue;
            var s = poolSkin[i];
            if (caseContentPreviews[i] != null) caseContentPreviews[i].texture = SkinTex(s);
            if (caseContentNameT[i] != null) caseContentNameT[i].text = s.name;
            if (caseContentFinishT[i] != null) { caseContentFinishT[i].text = s.finish; caseContentFinishT[i].color = s.rainbow ? new Color(1f, 0.55f, 0.85f) : SkinCatalog.Col(s.rgb); }
            if (caseContentChanceT[i] != null) caseContentChanceT[i].text = SkinCatalog.ChanceText(SkinCatalog.ChanceInCase(c, s));
            if (caseContentOwnedT[i] != null)
            {
                bool o = Account.Owns(s.id);
                caseContentOwnedT[i].text = o ? "В КОЛЛЕКЦИИ" : "не получен";
                caseContentOwnedT[i].color = o ? C_Green : C_TextMuted;
            }
        }
    }

    void BuildCaseView(Transform c)
    {
        caseView = new GameObject("CaseView", typeof(RectTransform));
        caseView.transform.SetParent(c, false);
        var rt = caseView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = caseView.transform;

        var dim = UiKit.FullScreen(t, "Dim", new Color(0.018f, 0.022f, 0.03f, 1f));
        dim.raycastTarget = false;

        var kicker = UiKit.Label(t, "МАГАЗИН · КЕЙСЫ", 14, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 100f, 72f, 420f, 22f);
        caseHeadingT = UiKit.Label(t, "", 32, C_Text, TextAnchor.MiddleLeft);
        caseHeadingT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(caseHeadingT.rectTransform, 96f, 94f, 900f, 46f);
        caseSubT = UiKit.Label(t, "", 14, C_TextDim, TextAnchor.MiddleLeft);
        caseSubT.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(caseSubT.rectTransform, 100f, 140f, 1500f, 36f);

        // кнопка «ПРОМОКОДЫ»
        var promoBtn = MakeCard(t, "PromoBtn", C_PanelHi, 640f, 106f, 190f, 48f, 1.03f);
        promoBtn.onClick.AddListener(OpenPromoDialog);
        var pbtnT = UiKit.Label(promoBtn.transform, "ПРОМОКОДЫ", 16, C_Accent);
        pbtnT.fontStyle = FontStyle.Bold;

        // вкладки кейсов: 4 кейса ножей + кейсы костюмов (TOOL DRESS, MASTER SUIT)
        var cases = SkinCatalog.Cases;
        int totalCases = cases.Length + CostumeCatalog.Cases.Length;
        caseTabBtns = new Button[totalCases];
        caseTabT = new Text[totalCases];
        caseTabLines = new Image[totalCases];
        for (int i = 0; i < totalCases; i++)
        {
            int ci = i;
            string tabName;
            int tabPrice;
            if (i < cases.Length) { tabName = cases[i].name; tabPrice = cases[i].priceMc; }
            else { var cd0 = CostumeCatalog.Cases[i - cases.Length]; tabName = cd0.name; tabPrice = cd0.priceMc; }
            var tb = MakeCard(t, "CaseTab" + i, C_Panel, 100f + i * 166f, 194f, 160f, 44f, 1.03f);
            tb.onClick.AddListener(() => SelectCase(ci));
            caseTabBtns[i] = tb;
            caseTabT[i] = UiKit.Label(tb.transform, tabName, 11, C_Text, TextAnchor.MiddleCenter);
            caseTabT[i].fontStyle = FontStyle.Bold;
            var priceTag = UiKit.Label(tb.transform, Account.FormatMc(tabPrice), 10, C_TextDim, TextAnchor.MiddleCenter);
            UiKit.PlaceTopLeft(priceTag.rectTransform, 2f, 26f, 156f, 14f);
            caseTabLines[i] = UiKit.MakeImage(tb.transform, "Line", C_Accent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(6f, 1f), new Vector2(-6f, 5f));
            caseTabLines[i].raycastTarget = false;
        }

        // ---- кошелёк ----
        var bal = MakeCard(t, "CaseBalance", C_Panel, 100f, 250f, 730f, 122f, -1f);
        bal.GetComponent<Image>().raycastTarget = false;
        var brt = (RectTransform)bal.transform;
        var bCap = UiKit.Label(brt, "КОШЕЛЁК MCOIN", 12, C_TextMuted, TextAnchor.MiddleLeft);
        bCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(bCap.rectTransform, 20f, 12f, 360f, 18f);
        caseBalanceT = UiKit.Label(brt, "0 MC", 34, C_Text, TextAnchor.MiddleLeft);
        caseBalanceT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(caseBalanceT.rectTransform, 20f, 32f, 380f, 46f);
        caseBalanceRubT = UiKit.Label(brt, "≈ 0 ₽  ·  1 MC = 0,1 ₽", 16, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(caseBalanceRubT.rectTransform, 20f, 84f, 420f, 24f);
        var cCap = UiKit.Label(brt, "КЕЙС СТОИТ", 12, C_TextMuted, TextAnchor.MiddleRight);
        cCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(cCap.rectTransform, 470f, 12f, 240f, 18f);
        casePriceT = UiKit.Label(brt, "", 24, C_Accent, TextAnchor.MiddleRight);
        casePriceT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(casePriceT.rectTransform, 420f, 32f, 290f, 32f);
        var cRub = UiKit.Label(brt, "≈ 10 000 ₽  ·  курс 1 ₽ = 10 MC", 14, C_TextDim, TextAnchor.MiddleRight);
        UiKit.PlaceTopLeft(cRub.rectTransform, 400f, 68f, 310f, 22f);
        var cRate = UiKit.Label(brt, "10 MC = 1 ₽", 13, C_TextMuted, TextAnchor.MiddleRight);
        UiKit.PlaceTopLeft(cRate.rectTransform, 500f, 90f, 210f, 20f);

        // ---- пополнение ----
        var top = MakeCard(t, "CaseTopup", C_Panel, 100f, 384f, 730f, 150f, -1f);
        top.GetComponent<Image>().raycastTarget = false;
        var trt = (RectTransform)top.transform;
        var tCap = UiKit.Label(trt, "ПОПОЛНИТЬ MCoin ЗА РУБЛИ · 1 ₽ = 10 MC", 12, C_TextMuted, TextAnchor.MiddleLeft);
        tCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(tCap.rectTransform, 20f, 12f, 500f, 18f);
        caseTopupBtns = new Button[CaseTopupRub.Length];
        for (int i = 0; i < CaseTopupRub.Length; i++)
        {
            int rub = CaseTopupRub[i];
            var tb = FlatButton(trt, "Topup" + i, new Color(1f, 1f, 1f, 0.08f), new Color(1f, 1f, 1f, 0.17f), new Color(1f, 1f, 1f, 0.25f), new Color(1f, 1f, 1f, 0.035f), () => TopUpMCoin(rub));
            var tbr = (RectTransform)tb.transform;
            tbr.anchorMin = tbr.anchorMax = new Vector2(0f, 1f); tbr.pivot = new Vector2(0f, 1f);
            tbr.anchoredPosition = new Vector2(20f + i * 235f, -42f);
            tbr.sizeDelta = new Vector2(220f, 56f);
            var tl = UiKit.Label(tb.transform, Account.RublesToMc(rub).ToString("N0") + " MC\nза " + rub.ToString("N0") + " ₽", 16, C_Text);
            tl.fontStyle = FontStyle.Bold;
            tl.lineSpacing = 0.95f;
            caseTopupBtns[i] = tb;
        }
        caseCashT = UiKit.Label(trt, "", 14, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(caseCashT.rectTransform, 20f, 104f, 690f, 22f);

        // ---- кнопка открытия ----
        caseOpenBtn = FlatButton(t, "CaseOpenBtn", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.32f, 0.30f, 0.26f, 1f), OpenCasePressed);
        var obr = (RectTransform)caseOpenBtn.transform;
        obr.anchorMin = obr.anchorMax = new Vector2(0f, 1f); obr.pivot = new Vector2(0f, 1f);
        obr.anchoredPosition = new Vector2(100f, -546f);
        obr.sizeDelta = new Vector2(730f, 70f);
        caseOpenT = UiKit.Label(caseOpenBtn.transform, "ОТКРЫТЬ КЕЙС", 23, C_DarkText);
        caseOpenT.fontStyle = FontStyle.Bold;

        caseStatusT = UiKit.Label(t, "", 15, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(caseStatusT.rectTransform, 104f, 616f, 800f, 26f);

        // ---- содержимое кейса (пул скинов) ----
        var content = MakeCard(t, "CaseContents", C_Panel, 100f, 652f, 730f, 352f, -1f);
        content.GetComponent<Image>().raycastTarget = false;
        var crt = (RectTransform)content.transform;
        caseContentCapT = UiKit.Label(crt, "СОДЕРЖИМОЕ КЕЙСА · ШАНС ОБРАТНО ПРОПОРЦИОНАЛЕН ЦЕНЕ", 12, C_TextMuted, TextAnchor.MiddleLeft);
        caseContentCapT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(caseContentCapT.rectTransform, 20f, 10f, 690f, 18f);
        const int maxRows = 12;
        caseContentPreviews = new RawImage[maxRows];
        caseContentNameT = new Text[maxRows];
        caseContentFinishT = new Text[maxRows];
        caseContentChanceT = new Text[maxRows];
        caseContentOwnedT = new Text[maxRows];
        caseContentRowGo = new GameObject[maxRows];
        for (int i = 0; i < maxRows; i++)
        {
            float y = 30f + i * 26f;
            var rowGo = new GameObject("SkinRow" + i, typeof(RectTransform));
            rowGo.transform.SetParent(crt, false);
            caseContentRowGo[i] = rowGo;
            var rrt = rowGo.GetComponent<RectTransform>();
            rrt.anchorMin = rrt.anchorMax = new Vector2(0f, 1f); rrt.pivot = new Vector2(0f, 1f);
            rrt.anchoredPosition = new Vector2(16f, -y);
            rrt.sizeDelta = new Vector2(698f, 24f);
            caseContentNameT[i] = UiKit.Label(rowGo.transform, "", 13, C_Text, TextAnchor.MiddleLeft);
            caseContentNameT[i].fontStyle = FontStyle.Bold;
            caseContentNameT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(caseContentNameT[i].rectTransform, 4f, 0f, 250f, 22f);
            caseContentFinishT[i] = UiKit.Label(rowGo.transform, "", 12, C_TextDim, TextAnchor.MiddleLeft);
            caseContentFinishT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(caseContentFinishT[i].rectTransform, 260f, 1f, 150f, 20f);
            caseContentChanceT[i] = UiKit.Label(rowGo.transform, "", 13, C_Accent, TextAnchor.MiddleRight);
            caseContentChanceT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(caseContentChanceT[i].rectTransform, 470f, 0f, 92f, 22f);
            caseContentOwnedT[i] = UiKit.Label(rowGo.transform, "", 11, C_TextMuted, TextAnchor.MiddleRight);
            caseContentOwnedT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(caseContentOwnedT[i].rectTransform, 566f, 2f, 128f, 20f);
        }

        // строки содержимого для кейсов костюмов (до 18 костюмов, компактные)
        const int maxCstRows = 18;
        cstRowGo = new GameObject[maxCstRows];
        cstNameT = new Text[maxCstRows];
        cstChanceT = new Text[maxCstRows];
        cstOwnedT = new Text[maxCstRows];
        for (int i = 0; i < maxCstRows; i++)
        {
            float y = 30f + i * 17f;
            var rowGo = new GameObject("CostumeRow" + i, typeof(RectTransform));
            rowGo.transform.SetParent(crt, false);
            cstRowGo[i] = rowGo;
            var rrt = rowGo.GetComponent<RectTransform>();
            rrt.anchorMin = rrt.anchorMax = new Vector2(0f, 1f); rrt.pivot = new Vector2(0f, 1f);
            rrt.anchoredPosition = new Vector2(16f, -y);
            rrt.sizeDelta = new Vector2(698f, 16f);
            cstNameT[i] = UiKit.Label(rowGo.transform, "", 11, C_Text, TextAnchor.MiddleLeft);
            cstNameT[i].fontStyle = FontStyle.Bold;
            cstNameT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(cstNameT[i].rectTransform, 4f, 0f, 360f, 16f);
            cstChanceT[i] = UiKit.Label(rowGo.transform, "", 11, C_Accent, TextAnchor.MiddleRight);
            cstChanceT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(cstChanceT[i].rectTransform, 470f, 0f, 92f, 16f);
            cstOwnedT[i] = UiKit.Label(rowGo.transform, "", 10, C_TextMuted, TextAnchor.MiddleRight);
            cstOwnedT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(cstOwnedT[i].rectTransform, 566f, 1f, 128f, 16f);
            rowGo.SetActive(false);
        }

        // ---- 3D-просмотр кейса ----
        var panel = MakeCard(t, "CasePanel", C_Panel, 860f, 250f, 790f, 680f, -1f);
        var prt = (RectTransform)panel.transform;
        var rawGo = new GameObject("CaseViewRaw", typeof(RectTransform), typeof(RawImage));
        rawGo.transform.SetParent(prt, false);
        var rrt2 = rawGo.GetComponent<RectTransform>();
        rrt2.anchorMin = Vector2.zero; rrt2.anchorMax = Vector2.one;
        rrt2.offsetMin = new Vector2(1.5f, 1.5f); rrt2.offsetMax = new Vector2(-1.5f, -1.5f);
        caseRaw = rawGo.GetComponent<RawImage>();
        caseRaw.texture = caseRT;
        caseRaw.color = Color.white;
        caseRaw.raycastTarget = true;
        var spin = rawGo.AddComponent<CaseSpinner>();
        spin.onDrag = (d) => OnCaseDrag(d);
        spin.onBegin = () => { caseDragging = true; };
        spin.onEnd = () => { caseDragging = false; caseIdle = 0f; };
        var pTag = UiKit.Label(panel.transform, "3D-ПРОСМОТР КЕЙСА", 12, C_TextMuted, TextAnchor.UpperLeft);
        pTag.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(pTag.rectTransform, 18f, 14f, 500f, 18f);
        var pHint = UiKit.Label(panel.transform, "ЗАЖМИ ЛКМ И ТЯНИ — ВРАЩАЙ КЕЙС В СТОРОНЫ И ВВЕРХ-ВНИЗ", 13, new Color(0.9f, 0.88f, 0.8f, 0.8f));
        pHint.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(pHint.rectTransform, 0f, 646f, 790f, 24f);

        // ---- последний дроп ----
        var last = MakeCard(t, "CaseLast", C_Panel, 860f, 946f, 790f, 76f, -1f);
        last.GetComponent<Image>().raycastTarget = false;
        var lrt = (RectTransform)last.transform;
        var lCap = UiKit.Label(lrt, "ПОСЛЕДНИЙ ДРОП", 11, C_TextMuted, TextAnchor.MiddleLeft);
        lCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(lCap.rectTransform, 20f, 8f, 300f, 16f);
        caseLastT = UiKit.Label(lrt, "", 18, C_Text, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(caseLastT.rectTransform, 20f, 26f, 750f, 34f);

        BuildRouletteOverlay(t);
        BuildPromoOverlay(t);

        caseSelected = 0;
        var cit0 = Account.SelectedCase();
        for (int i = 0; i < SkinCatalog.Cases.Length; i++) if (SkinCatalog.Cases[i].id == cit0.id) caseSelected = i;
        if (caseStartIdx >= 0) caseSelected = Mathf.Clamp(caseStartIdx, 0, Mathf.Max(0, totalCases - 1));
        RebuildCaseTabs();
        BuildCaseContents();
        RefreshCaseUi();
        ApplyCaseLook();
        caseView.SetActive(false);
    }

    void OnCaseDrag(Vector2 d)
    {
        caseTargetYaw += d.x * 0.45f;
        caseTargetPitch = Mathf.Clamp(caseTargetPitch - d.y * 0.32f, -60f, 60f);
        caseIdle = 0f;
    }

    float CaseScrollEase(float k)
    {
        return 1f - Mathf.Pow(1f - Mathf.Clamp01(k), 3.4f);
    }

    Button MakeRouletteCard(Transform row, SkinCatalog.Skin s, float x)
    {
        var card = MakeCard(row, "RC_" + s.id, C_Panel, 0f, 0f, 248f, 300f, -1f);
        var rt = (RectTransform)card.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(248f, 300f);
        var col = s.rainbow ? new Color(0.95f, 0.55f, 0.85f) : SkinCatalog.Col(s.rgb);
        var strip = UiKit.MakeImage(card.transform, "Strip", col, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1.5f, -5f), new Vector2(-1.5f, -1.5f));
        strip.raycastTarget = false;
        var imgGo = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
        imgGo.transform.SetParent(card.transform, false);
        var raw = imgGo.GetComponent<RawImage>();
        raw.texture = SkinTex(s);
        raw.raycastTarget = false;
        var irt = imgGo.GetComponent<RectTransform>();
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1f);
        irt.pivot = new Vector2(0.5f, 1f);
        irt.anchoredPosition = new Vector2(0f, -12f);
        irt.sizeDelta = new Vector2(232f, 160f);
        var nm = UiKit.Label(card.transform, s.name, 16, C_Text, TextAnchor.MiddleCenter);
        nm.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(nm.rectTransform, 8f, 190f, 232f, 26f);
        var fn = UiKit.Label(card.transform, s.finish + "  ·  " + s.rarity, 12, s.rainbow ? new Color(1f, 0.55f, 0.85f) : col, TextAnchor.MiddleCenter);
        UiKit.PlaceTopLeft(fn.rectTransform, 8f, 226f, 232f, 18f);
        var pr = UiKit.Label(card.transform, s.priceRub.ToString("N0") + " ₽", 13, C_TextDim, TextAnchor.MiddleCenter);
        UiKit.PlaceTopLeft(pr.rectTransform, 8f, 254f, 232f, 20f);
        return card;
    }

    Button MakeRouletteCardCostume(Transform row, CostumeCatalog.Costume cs, float x)
    {
        var card = MakeCard(row, "RCC_" + cs.id, C_Panel, 0f, 0f, 248f, 300f, -1f);
        var rt = (RectTransform)card.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(248f, 300f);
        Color col = CostumeCatalog.Col(cs.rgb);
        Color col2 = CostumeCatalog.Col(cs.rgb2);
        Color rareCol = new Color(1f, 0.72f, 0.95f);
        var strip = UiKit.MakeImage(card.transform, "Strip", cs.rare ? rareCol : col, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1.5f, -5f), new Vector2(-1.5f, -1.5f));
        strip.raycastTarget = false;

        var swGo = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
        swGo.transform.SetParent(card.transform, false);
        var sw = swGo.GetComponent<Image>();
        sw.color = col;
        sw.raycastTarget = false;
        var srt = swGo.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0f, -12f);
        srt.sizeDelta = new Vector2(232f, 130f);

        var acGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        acGo.transform.SetParent(card.transform, false);
        var ac = acGo.GetComponent<Image>();
        ac.color = col2;
        ac.raycastTarget = false;
        var art = acGo.GetComponent<RectTransform>();
        art.anchorMin = art.anchorMax = new Vector2(0.5f, 1f);
        art.pivot = new Vector2(0.5f, 1f);
        art.anchoredPosition = new Vector2(0f, -142f);
        art.sizeDelta = new Vector2(232f, 30f);

        var nm = UiKit.Label(card.transform, cs.name, 16, cs.rare ? rareCol : C_Text, TextAnchor.MiddleCenter);
        nm.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(nm.rectTransform, 8f, 190f, 232f, 26f);
        var fn = UiKit.Label(card.transform, cs.rarity, 12, cs.rare ? rareCol : col, TextAnchor.MiddleCenter);
        UiKit.PlaceTopLeft(fn.rectTransform, 8f, 226f, 232f, 18f);
        var pr = UiKit.Label(card.transform, cs.priceMc.ToString("N0") + " MC", 13, C_TextDim, TextAnchor.MiddleCenter);
        UiKit.PlaceTopLeft(pr.rectTransform, 8f, 254f, 232f, 20f);
        return card;
    }

    void BuildRouletteOverlay(Transform parent)
    {
        rouletteGo = new GameObject("Roulette", typeof(RectTransform));
        rouletteGo.transform.SetParent(parent, false);
        var rrt = rouletteGo.GetComponent<RectTransform>();
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
        var dim = UiKit.FullScreen(rouletteGo.transform, "Dim", new Color(0.015f, 0.018f, 0.025f, 0.95f));
        dim.raycastTarget = true;

        var head = UiKit.Label(rouletteGo.transform, "ОТКРЫТИЕ КЕЙСА", 30, C_Text);
        head.fontStyle = FontStyle.Bold;
        UiKit.PlaceCenter(head.rectTransform, 0f, 312f, 900f, 42f);

        var stripBg = UiKit.MakeImage(rouletteGo.transform, "StripBg", new Color(0.045f, 0.055f, 0.072f, 0.95f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceCenter(stripBg.rectTransform, 0f, 86f, 1540f, 328f);
        stripBg.raycastTarget = false;

        var winGo = new GameObject("StripWindow", typeof(RectTransform), typeof(RectMask2D));
        winGo.transform.SetParent(rouletteGo.transform, false);
        var wrt = winGo.GetComponent<RectTransform>();
        UiKit.PlaceCenter(wrt, 0f, 86f, 1500f, 320f);

        var rowGo = new GameObject("Row", typeof(RectTransform));
        rowGo.transform.SetParent(winGo.transform, false);
        rouletteRow = rowGo.GetComponent<RectTransform>();
        rouletteRow.anchorMin = rouletteRow.anchorMax = new Vector2(0.5f, 0.5f);
        rouletteRow.pivot = new Vector2(0.5f, 0.5f);
        rouletteRow.sizeDelta = new Vector2(0f, 300f);
        rouletteCardsRoot = rowGo.transform;

        var ptrGlow = UiKit.MakeImage(rouletteGo.transform, "PointerGlow", new Color(0.92f, 0.63f, 0.11f, 0.14f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        ptrGlow.rectTransform.sizeDelta = new Vector2(26f, 348f);
        ptrGlow.rectTransform.anchoredPosition = new Vector2(0f, 86f);
        ptrGlow.raycastTarget = false;
        var ptr = UiKit.MakeImage(rouletteGo.transform, "Pointer", C_Accent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        ptr.rectTransform.sizeDelta = new Vector2(4f, 360f);
        ptr.rectTransform.anchoredPosition = new Vector2(0f, 86f);
        ptr.raycastTarget = false;

        rouletteHeadT = UiKit.Label(rouletteGo.transform, "ВЫПАЛО", 15, C_Accent);
        rouletteHeadT.fontStyle = FontStyle.Bold;
        UiKit.PlaceCenter(rouletteHeadT.rectTransform, 0f, -150f, 1200f, 24f);
        rouletteNameT = UiKit.Label(rouletteGo.transform, "", 44, C_Text);
        rouletteNameT.fontStyle = FontStyle.Bold;
        UiKit.PlaceCenter(rouletteNameT.rectTransform, 0f, -196f, 1400f, 56f);
        rouletteSubT = UiKit.Label(rouletteGo.transform, "", 19, C_TextDim);
        UiKit.PlaceCenter(rouletteSubT.rectTransform, 0f, -244f, 1400f, 28f);

        rouletteTakeBtn = FlatButton(rouletteGo.transform, "RouletteTake", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 0.95f), new Color(0.4f, 0.36f, 0.28f, 1f), () => CloseRoulette());
        var tkRt = (RectTransform)rouletteTakeBtn.transform;
        tkRt.anchorMin = tkRt.anchorMax = new Vector2(0.5f, 0.5f); tkRt.pivot = new Vector2(0.5f, 0.5f);
        tkRt.anchoredPosition = new Vector2(-200f, -330f);
        tkRt.sizeDelta = new Vector2(340f, 58f);
        var tkT = UiKit.Label(rouletteTakeBtn.transform, "ЗАБРАТЬ", 20, C_DarkText);
        tkT.fontStyle = FontStyle.Bold;

        rouletteAgainBtn = FlatButton(rouletteGo.transform, "RouletteAgain", new Color(1f, 1f, 1f, 0.09f), new Color(1f, 1f, 1f, 0.18f), new Color(1f, 1f, 1f, 0.26f), new Color(1f, 1f, 1f, 0.04f), OpenCasePressed);
        var agRt = (RectTransform)rouletteAgainBtn.transform;
        agRt.anchorMin = agRt.anchorMax = new Vector2(0.5f, 0.5f); agRt.pivot = new Vector2(0.5f, 0.5f);
        agRt.anchoredPosition = new Vector2(200f, -330f);
        agRt.sizeDelta = new Vector2(420f, 58f);
        rouletteAgainT = UiKit.Label(rouletteAgainBtn.transform, "ОТКРЫТЬ ЕЩЁ", 18, C_Text);
        rouletteAgainT.fontStyle = FontStyle.Bold;

        var esc = UiKit.Label(rouletteGo.transform, "ESC — закрыть", 13, C_TextMuted);
        UiKit.PlaceCenter(esc.rectTransform, 0f, -400f, 600f, 20f);

        rouletteGo.SetActive(false);
    }

    void OpenCasePressed()
    {
        if (rouletteSpinning) return;
        if (IsCostumeCase(caseSelected))
        {
            var cc = CostumeCaseAt(caseSelected);
            if (AllCostumesOwnedOfCase(cc))
            {
                SetCaseFlash("Коллекция собрана: все костюмы кейса «" + cc.name + "» уже в коллекции");
                RefreshCaseUi();
                return;
            }
            if (Account.MCoins < cc.priceMc)
            {
                SetCaseFlash("Не хватает " + (cc.priceMc - Account.MCoins).ToString("N0") + " MCoin — пополните кошелёк за рубли");
                RefreshCaseUi();
                return;
            }
            if (!Account.OpenCostumeCase(cc.id, out rouletteWinSkinId, out rouletteWinNew, out rouletteRefund)) return;
            RefreshProfile();
            StartCoroutine(CaseSpinRoutine());
            return;
        }
        var c = SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
        if (Account.AllOwned)
        {
            SetCaseFlash("Коллекция собрана: все " + SkinCatalog.Skins.Length + " скинов уже в инвентаре");
            RefreshCaseUi();
            return;
        }
        if (Account.MCoins < c.priceMc)
        {
            SetCaseFlash("Не хватает " + (c.priceMc - Account.MCoins).ToString("N0") + " MCoin — пополните кошелёк за рубли");
            RefreshCaseUi();
            return;
        }
        if (!Account.OpenCase(c.id, out rouletteWinSkinId, out rouletteWinNew, out rouletteRefund)) return;
        RefreshProfile();
        StartCoroutine(CaseSpinRoutine());
    }

    void SetCaseFlash(string s)
    {
        caseFlashText = s;
        caseFlashUntil = Time.unscaledTime + 3.5f;
    }

    IEnumerator CaseSpinRoutine()
    {
        rouletteOpen = true;
        rouletteSpinning = true;
        rouletteGo.SetActive(true);
        rouletteHeadT.text = "";
        rouletteHeadT.color = C_Accent;
        rouletteNameT.text = "";
        rouletteSubT.text = "";
        rouletteTakeBtn.gameObject.SetActive(false);
        rouletteAgainBtn.gameObject.SetActive(false);
        RefreshCaseUi();

        bool costumeCase = IsCostumeCase(caseSelected);
        CostumeCatalog.CostumeCase cc = costumeCase ? CostumeCaseAt(caseSelected) : null;
        SkinCatalog.CaseDef c = costumeCase ? null : SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
        const float step = 264f;
        const int COUNT = 64;
        int winIdx = 42;
        for (int i = rouletteCardsRoot.childCount - 1; i >= 0; i--) Destroy(rouletteCardsRoot.GetChild(i).gameObject);
        if (costumeCase)
        {
            var winCos = CostumeCatalog.FindCostume(rouletteWinSkinId);
            for (int i = 0; i < COUNT; i++)
            {
                var s = i == winIdx ? winCos : CostumeCatalog.RollCase(cc);
                MakeRouletteCardCostume(rouletteCardsRoot, s, i * step);
            }
        }
        else
        {
            var winSkin = SkinCatalog.Find(rouletteWinSkinId);
            for (int i = 0; i < COUNT; i++)
            {
                var s = i == winIdx ? winSkin : SkinCatalog.RollCase(c);
                MakeRouletteCard(rouletteCardsRoot, s, i * step);
            }
        }
        rouletteWinBorder = rouletteCardsRoot.GetChild(winIdx).GetComponent<Image>();
        float jitter = UnityEngine.Random.Range(-0.26f, 0.26f) * step;
        float targetX = -winIdx * step + jitter;
        float startX = targetX + 31f * step;
        float dur = 3.7f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / dur;
            rouletteRow.anchoredPosition = new Vector2(Mathf.Lerp(startX, targetX, CaseScrollEase(t)), 0f);
            yield return null;
        }
        rouletteRow.anchoredPosition = new Vector2(targetX, 0f);
        if (rouletteWinBorder != null) rouletteWinBorder.color = C_Accent;

        rouletteSpinning = false;
        lastDropSkinId = rouletteWinSkinId;
        lastDropNew = rouletteWinNew;
        lastDropRefund = rouletteRefund;
        hasLastDrop = true;

        if (costumeCase)
        {
            var kc = CostumeCatalog.FindCostume(rouletteWinSkinId);
            rouletteHeadT.text = rouletteWinNew ? "НОВЫЙ КОСТЮМ В КОЛЛЕКЦИИ" : "ДУБЛИКАТ КОСТЮМА";
            rouletteHeadT.color = rouletteWinNew ? C_Green : C_Accent;
            rouletteNameT.text = kc != null ? kc.name : "";
            rouletteSubT.text = kc != null ? (kc.rarity + "  ·  " + kc.desc) : "";
            if (kc != null) rouletteSubT.color = CostumeCatalog.Col(kc.rgb2);
            rouletteTakeBtn.gameObject.SetActive(true);
            bool allC = AllCostumesOwnedOfCase(cc);
            bool canAgainC = !allC && Account.MCoins >= cc.priceMc;
            rouletteAgainBtn.gameObject.SetActive(canAgainC);
            if (!canAgainC && !allC)
            {
                int need = cc.priceMc - Account.MCoins;
                rouletteAgainT.text = "НЕ ХВАТАЕТ " + need.ToString("N0") + " MC";
                rouletteAgainBtn.interactable = false;
            }
            else
            {
                rouletteAgainT.text = "ОТКРЫТЬ ЕЩЁ · " + cc.priceMc.ToString("N0") + " MC";
                rouletteAgainBtn.interactable = true;
            }
            Debug.Log("[CASE] costume spin done id=" + rouletteWinSkinId + " new=" + rouletteWinNew + " refund=" + rouletteRefund);
            RefreshLobby();
            RefreshCostumeView();
        }
        else
        {
            var k = SkinCatalog.Find(rouletteWinSkinId);
            rouletteHeadT.text = rouletteWinNew ? "НОВЫЙ ПРЕДМЕТ В КОЛЛЕКЦИИ" : "ДУБЛИКАТ ПРЕДМЕТА";
            rouletteHeadT.color = rouletteWinNew ? C_Green : C_Accent;
            rouletteNameT.text = k != null ? k.name : "";
            rouletteSubT.text = k != null ? (k.finish + "  ·  " + k.rarity) : "";
            if (k != null) rouletteSubT.color = k.rainbow ? new Color(1f, 0.55f, 0.85f) : SkinCatalog.Col(k.rgb);
            rouletteTakeBtn.gameObject.SetActive(true);
            bool canAgain = !Account.AllOwned && Account.MCoins >= c.priceMc;
            rouletteAgainBtn.gameObject.SetActive(canAgain);
            if (!canAgain && !Account.AllOwned)
            {
                int need = c.priceMc - Account.MCoins;
                rouletteAgainT.text = "НЕ ХВАТАЕТ " + need.ToString("N0") + " MC";
                rouletteAgainBtn.interactable = false;
            }
            else
            {
                rouletteAgainT.text = "ОТКРЫТЬ ЕЩЁ · " + c.priceMc.ToString("N0") + " MC";
                rouletteAgainBtn.interactable = true;
            }
            Debug.Log("[CASE] spin done id=" + rouletteWinSkinId + " new=" + rouletteWinNew + " refund=" + rouletteRefund);
            Account.EnsureSelection();
            RefreshHeldKnife();
        }
        RefreshProfile();
        RefreshInvOwnership();
        RefreshCaseUi();
    }

    void CloseRoulette()
    {
        rouletteOpen = false;
        rouletteSpinning = false;
        if (rouletteGo != null) rouletteGo.SetActive(false);
        RefreshCaseUi();
        RefreshInvOwnership();
        RefreshProfile();
        RefreshHeldKnife();
    }

    void TopUpMCoin(int rub)
    {
        if (Account.ExchangeFromLatestSave(rub))
        {
            SetCaseFlash("Кошелёк пополнен: +" + Account.RublesToMc(rub).ToString("N0") + " MCoin за " + rub.ToString("N0") + " ₽");
            RefreshCaseUi();
            RefreshProfile();
            RefreshPlayCard();
        }
        else
        {
            SetCaseFlash("Недостаточно рублей в последнем сохранении");
            RefreshCaseUi();
        }
    }

    void RefreshCaseUi()
    {
        if (caseView == null) return;
        int mc = Account.MCoins;
        if (caseBalanceT != null) caseBalanceT.text = mc.ToString("N0") + " MC";
        if (caseBalanceRubT != null) caseBalanceRubT.text = "≈ " + Account.FormatMcRub(mc) + "  ·  1 MC = 0,1 ₽";

        var sv = SaveSystem.Latest();
        int cash = sv != null ? sv.money : 0;
        if (caseCashT != null)
            caseCashT.text = sv != null
                ? ("Наличные в последнем сохранении: " + cash.ToString("N0") + " ₽  ·  можно пополнить до " + Account.RublesToMc(cash).ToString("N0") + " MC")
                : "Сохранений пока нет — начните смену, чтобы заработать рубли и пополнить MCoin";
        if (caseTopupBtns != null)
            for (int i = 0; i < caseTopupBtns.Length; i++)
                if (caseTopupBtns[i] != null) caseTopupBtns[i].interactable = sv != null && cash >= CaseTopupRub[i] && !rouletteSpinning;

        if (IsCostumeCase(caseSelected))
        {
            var cc = CostumeCaseAt(caseSelected);
            if (casePriceT != null) casePriceT.text = Account.FormatMc(cc.priceMc);
            RebuildLastTag();
            bool all = AllCostumesOwnedOfCase(cc);
            bool can = !all && mc >= cc.priceMc && !rouletteSpinning;
            if (caseOpenBtn != null) caseOpenBtn.interactable = can;
            if (caseOpenT != null) caseOpenT.text = all ? "ВСЕ КОСТЮМЫ УЖЕ В КОЛЛЕКЦИИ" : "ОТКРЫТЬ КЕЙС · " + cc.priceMc.ToString("N0") + " MCoin (≈ " + Account.FormatMcRub(cc.priceMc) + ")";
            if (caseStatusT != null)
            {
                if (Time.unscaledTime < caseFlashUntil && !string.IsNullOrEmpty(caseFlashText)) caseStatusT.text = caseFlashText;
                else if (rouletteSpinning) caseStatusT.text = "Кейс крутится…";
                else if (all) caseStatusT.text = "Коллекция собрана: все костюмы кейса «" + cc.name + "» получены";
                else if (mc < cc.priceMc) caseStatusT.text = "Не хватает " + (cc.priceMc - mc).ToString("N0") + " MCoin — пополните кошелёк за рубли";
                else caseStatusT.text = "Хватает на открытие: нажмите «Открыть кейс» — выпадет один из костюмов кейса «" + cc.name + "»";
                caseStatusT.color = (mc >= cc.priceMc && !all) ? C_Green : C_TextDim;
            }
            RefreshStaleCase();
            if (caseLastT != null)
            {
                var lkc = (hasLastDrop && !string.IsNullOrEmpty(lastDropSkinId)) ? CostumeCatalog.FindCostume(lastDropSkinId) : null;
                if (lkc != null)
                    caseLastT.text = "ВЫПАЛ: " + lkc.name + "  ·  " + (lastDropNew ? "новый костюм в коллекции" : "дубликат (уже в коллекции)");
                else
                    caseLastT.text = "Кейсов открыто: " + Account.CasesOpened + "  ·  выберите «Открыть кейс»";
            }
            return;
        }

        var c = SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
        if (casePriceT != null) casePriceT.text = Account.FormatMc(c.priceMc);
        RebuildLastTag();

        bool allS = Account.AllOwned;
        bool canS = !allS && mc >= c.priceMc && !rouletteSpinning;
        if (caseOpenBtn != null) caseOpenBtn.interactable = canS;
        if (caseOpenT != null) caseOpenT.text = allS ? "ВСЕ СКИНЫ УЖЕ В КОЛЛЕКЦИИ" : "ОТКРЫТЬ КЕЙС · " + c.priceMc.ToString("N0") + " MCoin (≈ " + Account.FormatMcRub(c.priceMc) + ")";

        if (caseStatusT != null)
        {
            if (Time.unscaledTime < caseFlashUntil && !string.IsNullOrEmpty(caseFlashText)) caseStatusT.text = caseFlashText;
            else if (rouletteSpinning) caseStatusT.text = "Кейс крутится…";
            else if (allS) caseStatusT.text = "Коллекция собрана: все " + SkinCatalog.Skins.Length + " скинов получены из кейсов";
            else if (mc < c.priceMc) caseStatusT.text = "Не хватает " + (c.priceMc - mc).ToString("N0") + " MCoin — пополните кошелёк за рубли";
            else caseStatusT.text = "Хватает на открытие: нажмите «Открыть кейс» — выпадет один из скинов кейса «" + c.name + "»";
            caseStatusT.color = (mc >= c.priceMc && !allS) ? C_Green : C_TextDim;
        }
        RefreshStaleCase();
        if (caseLastT != null)
        {
            if (hasLastDrop && !string.IsNullOrEmpty(lastDropSkinId))
            {
                var lk = SkinCatalog.Find(lastDropSkinId);
                if (lk != null)
                    caseLastT.text = "ВЫПАЛ: " + lk.name + "  ·  " + (lastDropNew ? "новый предмет в коллекции" : "дубликат (уже в коллекции)");
            }
            else
            {
                caseLastT.text = "Кейсов открыто: " + Account.CasesOpened + "  ·  выберите «Открыть кейс»";
            }
        }
    }

    void RefreshStaleCase()
    {
        if (caseContentNameT == null) return;
        if (IsCostumeCase(caseSelected))
        {
            var cc = CostumeCaseAt(caseSelected);
            var poolC = CostumeCatalog.Pool(cc);
            for (int i = 0; i < cstNameT.Length && i < poolC.Length; i++)
            {
                var cs = poolC[i];
                bool o = Account.OwnsCostume(cs.id);
                if (cstNameT[i] != null) cstNameT[i].text = cs.name;
                if (cstOwnedT[i] != null) { cstOwnedT[i].text = o ? "В КОЛЛЕКЦИИ" : "не получен"; cstOwnedT[i].color = o ? C_Green : C_TextMuted; }
            }
            return;
        }
        var c = SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
        var pool = SkinCatalog.CasePools(c);
        for (int i = 0; i < caseContentNameT.Length && i < pool.Length; i++)
        {
            var s = pool[i];
            bool o = Account.Owns(s.id);
            if (caseContentNameT[i] != null) caseContentNameT[i].text = s.name;
            if (caseContentOwnedT[i] != null) { caseContentOwnedT[i].text = o ? "В КОЛЛЕКЦИИ" : "не получен"; caseContentOwnedT[i].color = o ? C_Green : C_TextMuted; }
        }
    }

    void RebuildLastTag()
    {
        if (IsCostumeCase(caseSelected))
        {
            var cc = CostumeCaseAt(caseSelected);
            if (caseHeadingT != null) caseHeadingT.text = "КЕЙС «" + cc.name + "»";
            if (caseSubT != null)
                caseSubT.text = cc.desc + "  ·  открытие — " + cc.priceMc.ToString("N0") + " MCoin (≈ " + Account.FormatMcRub(cc.priceMc) + ") · 1 MC = 0,1 ₽";
            return;
        }
        var c = SkinCatalog.Cases[Mathf.Max(0, caseSelected)];
        if (caseHeadingT != null) caseHeadingT.text = "КЕЙС «" + c.name + "»";
        if (caseSubT != null)
            caseSubT.text = c.desc + "  ·  открытие — " + c.priceMc.ToString("N0") + " MCoin (≈ " + Account.FormatMcRub(c.priceMc) + ") · 1 MC = 0,1 ₽";
    }

    IEnumerator CaseAutoRoutine()
    {
        yield return new WaitForSecondsRealtime(1.1f);
        if (currentView != CaseViewIdx) ShowView(CaseViewIdx);
        yield return new WaitForSecondsRealtime(0.35f);
        OpenCasePressed();
    }

void BuildPromoOverlay(Transform parent)
    {
        promoGo = new GameObject("PromoDialog", typeof(RectTransform));
        promoGo.transform.SetParent(parent, false);
        var rrt = promoGo.GetComponent<RectTransform>();
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
        var dim = UiKit.FullScreen(promoGo.transform, "Dim", new Color(0.008f, 0.01f, 0.016f, 0.88f));
        dim.raycastTarget = true;
        var dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(ClosePromoDialog);

        var box = MakeCard(promoGo.transform, "PromoBox", C_Panel, 0f, 0f, 820f, 552f, -1f);
        var br = (RectTransform)box.transform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = new Vector2(0f, 12f);
        br.sizeDelta = new Vector2(820f, 552f);
        box.onClick.AddListener(() => { });

        var kicker = UiKit.Label(br, "МАГАЗИН · БОНУСЫ", 12, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 34f, 24f, 400f, 18f);
        var heading = UiKit.Label(br, "ПРОМОКОДЫ", 34, C_Text, TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(heading.rectTransform, 32f, 44f, 600f, 46f);

        var closeBtn = FlatButton(br, "PromoClose", new Color(1f, 1f, 1f, 0.06f), new Color(1f, 1f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.03f), ClosePromoDialog);
        var cbr = (RectTransform)closeBtn.transform;
        cbr.anchorMin = cbr.anchorMax = new Vector2(0f, 1f); cbr.pivot = new Vector2(0f, 1f);
        cbr.anchoredPosition = new Vector2(690f, -24f); cbr.sizeDelta = new Vector2(100f, 38f);
        var cbt = UiKit.Label(closeBtn.transform, "ЗАКРЫТЬ", 13, C_Text);
        cbt.fontStyle = FontStyle.Bold;

        var desc = UiKit.Label(br, "Введите промокод из Telegram-канала. Все коды начинаются с TG:, сумма зашита в коде: 10KRUB — 10 000 ₽, 100KRUB — 100 000 ₽, 1MKRUB — 1 000 000 ₽. Каждый код можно активировать один раз.", 15, C_TextDim, TextAnchor.UpperLeft);
        desc.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(desc.rectTransform, 34f, 96f, 752f, 46f);

        // поле ввода (ввод через Input System: Keyboard.onTextInput)
        var inBorder = UiKit.MakeImage(br, "InputBorder", new Color(0.91f, 0.63f, 0.11f, 0.75f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceTopLeft(inBorder.rectTransform, 34f, 156f, 752f, 66f);
        inBorder.raycastTarget = false;
        var inBg = UiKit.MakeImage(br, "InputBg", new Color(0.022f, 0.028f, 0.038f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceTopLeft(inBg.rectTransform, 36f, 158f, 748f, 62f);
        inBg.raycastTarget = false;
        promoPlaceholderT = UiKit.Label(br, "TG:SNT10KRUB", 26, new Color(0.42f, 0.46f, 0.52f, 0.85f), TextAnchor.MiddleLeft);
        promoPlaceholderT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(promoPlaceholderT.rectTransform, 54f, 158f, 700f, 62f);
        promoInputT = UiKit.Label(br, "", 26, C_Text, TextAnchor.MiddleLeft);
        promoInputT.fontStyle = FontStyle.Bold;
        promoInputT.horizontalOverflow = HorizontalWrapMode.Overflow;
        promoInputT.supportRichText = false;
        UiKit.PlaceTopLeft(promoInputT.rectTransform, 54f, 158f, 720f, 62f);

        promoSubmitBtn = FlatButton(br, "PromoSubmit", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.34f, 0.31f, 0.26f, 1f), SubmitPromo);
        var sbr = (RectTransform)promoSubmitBtn.transform;
        sbr.anchorMin = sbr.anchorMax = new Vector2(0f, 1f); sbr.pivot = new Vector2(0f, 1f);
        sbr.anchoredPosition = new Vector2(34f, -234f); sbr.sizeDelta = new Vector2(752f, 60f);
        var sbt = UiKit.Label(promoSubmitBtn.transform, "АКТИВИРОВАТЬ ПРОМОКОД", 20, C_DarkText);
        sbt.fontStyle = FontStyle.Bold;

        promoStatusT = UiKit.Label(br, "", 18, C_TextDim, TextAnchor.MiddleCenter);
        promoStatusT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(promoStatusT.rectTransform, 34f, 304f, 752f, 56f);

        promoCounterT = UiKit.Label(br, "", 14, C_TextDim, TextAnchor.MiddleCenter);
        promoCounterT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(promoCounterT.rectTransform, 34f, 368f, 752f, 22f);

        promoUsedT = UiKit.Label(br, "", 13, C_TextMuted, TextAnchor.UpperLeft);
        promoUsedT.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(promoUsedT.rectTransform, 34f, 394f, 752f, 90f);

        var hint = UiKit.Label(br, "ENTER — активировать  ·  Backspace — стереть  ·  Ctrl+V — вставить  ·  ESC — закрыть", 12, C_TextMuted, TextAnchor.MiddleCenter);
        UiKit.PlaceTopLeft(hint.rectTransform, 34f, 500f, 752f, 20f);

        promoGo.SetActive(false);
    }

    void OpenPromoDialog()
    {
        promoOpen = true;
        promoInput = "";
        if (promoGo != null) promoGo.SetActive(true);
        if (promoStatusT != null) { promoStatusT.text = "Введите промокод и нажмите «Активировать»"; promoStatusT.color = C_TextDim; }
        RefreshPromoUi();
    }

    void ClosePromoDialog()
    {
        promoOpen = false;
        if (promoGo != null) promoGo.SetActive(false);
    }

    void SubmitPromo()
    {
        var res = Account.RedeemPromo(promoInput);
        if (promoStatusT != null)
        {
            promoStatusT.text = res.message;
            promoStatusT.color = res.ok ? C_Green : new Color(0.96f, 0.52f, 0.42f, 1f);
        }
        if (res.ok)
        {
            promoInput = "";
            RefreshProfile();
            RefreshCaseUi();
            RefreshPlayCard();
        }
        RefreshPromoUi();
    }

    void RefreshPromoUi()
    {
        if (promoGo == null || !promoOpen) return;
        bool caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
        bool empty = string.IsNullOrEmpty(promoInput);
        if (promoInputT != null) promoInputT.text = empty ? "" : promoInput + (caret ? "|" : "");
        if (promoPlaceholderT != null) promoPlaceholderT.gameObject.SetActive(empty);
        int used = Account.UsedPromoCount;
        int total = Account.TotalPromoCount;
        if (promoCounterT != null) promoCounterT.text = "Активировано: " + used + " из " + total + "  ·  осталось " + Mathf.Max(0, total - used);
        if (promoUsedT != null)
        {
            if (used == 0) promoUsedT.text = "Активированных промокодов пока нет";
            else
            {
                var sb = new System.Text.StringBuilder("Ваши промокоды: ");
                for (int i = 0; i < Account.Data.usedPromos.Count && i < 14; i++)
                {
                    if (i > 0) sb.Append("  ·  ");
                    sb.Append(Account.Data.usedPromos[i]);
                }
                if (Account.Data.usedPromos.Count > 14) sb.Append(" …");
                promoUsedT.text = sb.ToString();
            }
        }
        if (promoSubmitBtn != null) promoSubmitBtn.interactable = promoInput.Trim().Length > 0;
    }

    void OnPromoTextInput(char ch)
    {
        if (!promoOpen)
        {
            if (currentView == LobbyViewIdx && ch >= 32)
            {
                if (lobbyInviteInput.Length >= 12) return;
                char u = char.ToUpperInvariant(ch);
                if ((u >= 'A' && u <= 'Z') || (u >= '0' && u <= '9') || u == '-')
                {
                    lobbyInviteInput += u;
                    RefreshLobbyInviteUi();
                }
            }
            return;
        }
        if (ch < 32) return;
        if (promoInput.Length >= 32) return;
        promoInput += char.ToUpperInvariant(ch);
        RefreshPromoUi();
    }

    void RefreshLobbyInviteUi()
    {
        bool caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
        if (lobbyInviteT != null)
            lobbyInviteT.text = string.IsNullOrEmpty(lobbyInviteInput) ? "ВВЕДИТЕ КОД" : lobbyInviteInput + (caret ? "|" : "");
    }

    void CopyLobbyInvite()
    {
        if (!GameState.LobbyCreated) CreateLobby();
        string inv = "Приглашаю в лобби «Сантехник · " + LobbyTitle + "»! Код приглашения: " + GameState.LobbyCode + " — введи его в разделе ЛОББИ → ВОЙТИ ПО КОДУ";
        GUIUtility.systemCopyBuffer = inv;
        Debug.Log("[LOBBY] invite copied: " + GameState.LobbyCode);
        if (lobbyInviteStatusT != null) lobbyInviteStatusT.text = "Приглашение скопировано в буфер (" + GameState.LobbyCode + ")";
    }

    void JoinLobbyByCode()
    {
        string code = (lobbyInviteInput ?? "").Trim().ToUpperInvariant();
        if (code.Length < 3)
        {
            if (lobbyInviteStatusT != null) lobbyInviteStatusT.text = "Введите код приглашения (например VYG-AB12)";
            return;
        }
        // ТЕСТ: принимаем любой код, добавляем напарника по приглашению
        GameState.LobbyCreated = true;
        GameState.LobbyCode = code;
        if (lobbyMembers.Count < LobbySlots.Length) lobbyMembers.Add("ИГРОК ПО КОДУ");
        lobbyInviteInput = "";
        RefreshLobby();
        RefreshLobbyView();
        RefreshLobbyInviteUi();
        Debug.Log("[LOBBY] joined by code: " + code);
        if (lobbyInviteStatusT != null) lobbyInviteStatusT.text = "Подключено по коду " + code + " (тестовый режим)";
    }

    IEnumerator PromoAutoRoutine()
    {
        if (currentView != CaseViewIdx) { ShowView(CaseViewIdx); yield return new WaitForSecondsRealtime(0.45f); }
        yield return new WaitForSecondsRealtime(0.7f);
        OpenPromoDialog();
        if (promoAutoSubmit)
        {
            yield return new WaitForSecondsRealtime(0.15f);
            promoInput = promoAutoCode ?? "";
            RefreshPromoUi();
            SubmitPromo();
        }
    }

    

IEnumerator LoadAutoRoutine(bool lobby)
    {
        yield return new WaitForSecondsRealtime(1.2f);
        if (lobby)
        {
            if (!GameState.LobbyCreated) CreateLobby();
            if (lobbyMembers.Count < 2) AddLobbyGuest();
            LaunchLobby();
        }
        else OnPlayBig();
    }

    // ======================================================================
    // Экран «ЛОББИ»: создание лобби и запуск (задел под онлайн)
    // ======================================================================

    void BuildLobbyView(Transform c)
    {
        lobbyView = new GameObject("LobbyView", typeof(RectTransform));
        lobbyView.transform.SetParent(c, false);
        var rt = lobbyView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = lobbyView.transform;

        var dim = UiKit.FullScreen(t, "Dim", new Color(0.018f, 0.022f, 0.03f, 1f));
        dim.raycastTarget = false;

        var kicker = UiKit.Label(t, "СЕТЕВОЕ ЛОББИ · ЗАДЕЛ ПОД ОНЛАЙН", 14, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 100f, 86f, 520f, 22f);
        var heading = UiKit.Label(t, "ЛОББИ", 40, C_Text, TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(heading.rectTransform, 96f, 108f, 600f, 54f);
        var sub = UiKit.Label(t, "Соберите команду и запустите общую смену. Сейчас слоты заполняются локально — подключение по сети появится в будущих обновлениях.", 16, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(sub.rectTransform, 100f, 160f, 1500f, 24f);

        // ---- участники ----
        var members = MakeCard(t, "LobbyMembers", C_Panel, 100f, 198f, 730f, 500f, -1f);
        members.GetComponent<Image>().raycastTarget = false;
        var mrt = (RectTransform)members.transform;
        var mCap = UiKit.Label(mrt, "УЧАСТНИКИ ЛОББИ", 12, C_TextMuted, TextAnchor.MiddleLeft);
        mCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(mCap.rectTransform, 20f, 12f, 500f, 18f);
        var listGo = new GameObject("List", typeof(RectTransform));
        listGo.transform.SetParent(members.transform, false);
        lobbyViewList = listGo.transform;
        UiKit.PlaceTopLeft((RectTransform)listGo.transform, 16f, 40f, 698f, 448f);

        // ---- лобби-код и будущий онлайн ----
        var info = MakeCard(t, "LobbyInfo", C_Panel, 860f, 198f, 790f, 500f, -1f);
        info.GetComponent<Image>().raycastTarget = false;
        var irt = (RectTransform)info.transform;
        var ic = UiKit.Label(irt, "ЛОББИ-КОД", 12, C_TextMuted, TextAnchor.MiddleLeft);
        ic.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(ic.rectTransform, 24f, 14f, 400f, 18f);
        lobbyCodeT = UiKit.Label(irt, "— — — —", 34, C_Accent, TextAnchor.MiddleLeft);
        lobbyCodeT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(lobbyCodeT.rectTransform, 24f, 36f, 420f, 44f);
        var inv = UiKit.Label(irt, "Отправьте код напарникам. В онлайн-версии по нему они подключатся к вашему лобби.", 15, C_TextDim, TextAnchor.UpperLeft);
        inv.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(inv.rectTransform, 24f, 92f, 730f, 44f);
        var sep = UiKit.MakeImage(irt, "Sep", new Color(1f, 1f, 1f, 0.10f), new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        sep.raycastTarget = false;
        UiKit.PlaceTopLeft(sep.rectTransform, 24f, 150f, 742f, 1f);
        var wc = UiKit.Label(irt, "ЧТО БУДЕТ В ОНЛАЙНЕ", 12, C_TextMuted, TextAnchor.MiddleLeft);
        wc.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(wc.rectTransform, 24f, 170f, 500f, 18f);
        string[] lines = {
            "• подключение по сети и синхронизация участников лобби",
            "• общие заказы и общий прогресс смены",
            "• одновременный запуск смены у всех участников",
            "• приглашения, чат и готовность к смене"
        };
        for (int i = 0; i < lines.Length; i++)
        {
            var ln = UiKit.Label(irt, lines[i], 17, C_TextDim, TextAnchor.MiddleLeft);
            UiKit.PlaceTopLeft(ln.rectTransform, 24f, 204f + i * 34f, 740f, 26f);
        }
        var note = UiKit.Label(irt, "СЕЙЧАС: локальная смена с составом лобби (запуск как обычно)", 14, C_Accent, TextAnchor.MiddleLeft);
        note.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(note.rectTransform, 24f, 360f, 740f, 22f);

        // ---- приглашение по коду (тестовый вариант, без сети) ----
        var invc = UiKit.Label(irt, "ПРИГЛАШЕНИЕ ПО КОДУ (ТЕСТ)", 12, C_TextMuted, TextAnchor.MiddleLeft);
        invc.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(invc.rectTransform, 24f, 388f, 400f, 18f);
        lobbyInviteT = UiKit.Label(irt, "ВВЕДИТЕ КОД", 20, C_Text, TextAnchor.MiddleLeft);
        lobbyInviteT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(lobbyInviteT.rectTransform, 24f, 408f, 440f, 30f);
        lobbyInviteCopyBtn = FlatButton(irt, "InviteCopy", new Color(1f, 1f, 1f, 0.08f), new Color(1f, 1f, 1f, 0.18f), new Color(1f, 1f, 1f, 0.24f), new Color(1f, 1f, 1f, 0.04f), CopyLobbyInvite);
        var icb = (RectTransform)lobbyInviteCopyBtn.transform;
        icb.anchorMin = icb.anchorMax = new Vector2(0f, 1f); icb.pivot = new Vector2(0f, 1f);
        icb.anchoredPosition = new Vector2(24f, -442f); icb.sizeDelta = new Vector2(250f, 36f);
        var icbt = UiKit.Label(lobbyInviteCopyBtn.transform, "СКОПИРОВАТЬ ПРИГЛАШЕНИЕ", 13, C_Text);
        icbt.fontStyle = FontStyle.Bold;
        lobbyInviteJoinBtn = FlatButton(irt, "InviteJoin", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.4f, 0.36f, 0.28f, 1f), JoinLobbyByCode);
        var ijb = (RectTransform)lobbyInviteJoinBtn.transform;
        ijb.anchorMin = ijb.anchorMax = new Vector2(0f, 1f); ijb.pivot = new Vector2(0f, 1f);
        ijb.anchoredPosition = new Vector2(288f, -442f); ijb.sizeDelta = new Vector2(250f, 36f);
        var ijbt = UiKit.Label(lobbyInviteJoinBtn.transform, "ВОЙТИ ПО КОДУ", 13, C_DarkText);
        ijbt.fontStyle = FontStyle.Bold;
        lobbyInviteStatusT = UiKit.Label(irt, "", 14, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(lobbyInviteStatusT.rectTransform, 24f, 482f, 740f, 18f);

        // ---- запуск ----
        var launch = MakeCard(t, "LobbyLaunch", C_Panel, 100f, 714f, 730f, 270f, -1f);
        launch.GetComponent<Image>().raycastTarget = false;
        var lrt = (RectTransform)launch.transform;
        var lCap = UiKit.Label(lrt, "ЗАПУСК", 12, C_TextMuted, TextAnchor.MiddleLeft);
        lCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(lCap.rectTransform, 20f, 12f, 300f, 18f);
        lobbyStateT = UiKit.Label(lrt, "", 16, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(lobbyStateT.rectTransform, 20f, 34f, 690f, 24f);

        lobbyCreateBtn = FlatButton(lrt, "LobbyCreate", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.4f, 0.36f, 0.28f, 1f), CreateLobby);
        var cbr = (RectTransform)lobbyCreateBtn.transform;
        cbr.anchorMin = cbr.anchorMax = new Vector2(0f, 1f); cbr.pivot = new Vector2(0f, 1f);
        cbr.anchoredPosition = new Vector2(20f, -72f); cbr.sizeDelta = new Vector2(330f, 64f);
        var cbt = UiKit.Label(lobbyCreateBtn.transform, "СОЗДАТЬ ЛОББИ", 21, C_DarkText);
        cbt.fontStyle = FontStyle.Bold;

        lobbyStartBtn = FlatButton(lrt, "LobbyStart", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.4f, 0.36f, 0.28f, 1f), LaunchLobby);
        var sbr = (RectTransform)lobbyStartBtn.transform;
        sbr.anchorMin = sbr.anchorMax = new Vector2(0f, 1f); sbr.pivot = new Vector2(0f, 1f);
        sbr.anchoredPosition = new Vector2(20f, -72f); sbr.sizeDelta = new Vector2(330f, 64f);
        var sbt = UiKit.Label(lobbyStartBtn.transform, "ЗАПУСТИТЬ ЛОББИ", 21, C_DarkText);
        sbt.fontStyle = FontStyle.Bold;

        lobbyLeaveBtn = FlatButton(lrt, "LobbyLeave", new Color(1f, 1f, 1f, 0.07f), new Color(1f, 1f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.04f), LeaveLobby);
        var lbr = (RectTransform)lobbyLeaveBtn.transform;
        lbr.anchorMin = lbr.anchorMax = new Vector2(0f, 1f); lbr.pivot = new Vector2(0f, 1f);
        lbr.anchoredPosition = new Vector2(20f, -150f); lbr.sizeDelta = new Vector2(330f, 48f);
        var lbt = UiKit.Label(lobbyLeaveBtn.transform, "ПОКИНУТЬ ЛОББИ", 16, C_Text);
        lbt.fontStyle = FontStyle.Bold;

        var lnote = UiKit.Label(lrt, "Запуск откроет смену с участниками лобби\n(сейчас — локальная игра, задел под онлайн)", 14, C_TextMuted, TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(lnote.rectTransform, 380f, 148f, 330f, 60f);

        // ---- состав ----
        var now = MakeCard(t, "LobbyNow", C_Panel, 860f, 714f, 790f, 270f, -1f);
        now.GetComponent<Image>().raycastTarget = false;
        var nrt = (RectTransform)now.transform;
        var nCap = UiKit.Label(nrt, "СОСТАВ", 12, C_TextMuted, TextAnchor.MiddleLeft);
        nCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(nCap.rectTransform, 24f, 12f, 300f, 18f);
        lobbyHeadSubT = UiKit.Label(nrt, "", 20, C_Text, TextAnchor.MiddleLeft);
        lobbyHeadSubT.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(lobbyHeadSubT.rectTransform, 24f, 36f, 730f, 30f);
        lobbyNowT = UiKit.Label(nrt, "", 15, C_TextDim, TextAnchor.UpperLeft);
        lobbyNowT.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(lobbyNowT.rectTransform, 24f, 76f, 740f, 170f);

        lobbyView.SetActive(false);
    }

    void AddLobbyGuest()
    {
        if (lobbyMembers.Count >= LobbySlots.Length) return;
        if (!GameState.LobbyCreated) { GameState.LobbyCreated = true; if (string.IsNullOrEmpty(GameState.LobbyCode)) GameState.LobbyCode = MakeLobbyCode(); }
        lobbyMembers.Add("ИГРОК " + (lobbyMembers.Count + 1));
        RefreshLobby();
        RefreshLobbyView();
    }

    void RemoveLobbyGuest(int idx)
    {
        if (idx <= 0 || idx >= lobbyMembers.Count) return;
        lobbyMembers.RemoveAt(idx);
        RefreshLobby();
        RefreshLobbyView();
    }

    string MakeLobbyCode()
    {
        const string abc = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rnd = new System.Random(System.Environment.TickCount);
        string s = "VYG-";
        for (int i = 0; i < 4; i++) s += abc[rnd.Next(abc.Length)];
        return s;
    }

    void CreateLobby()
    {
        GameState.LobbyCreated = true;
        GameState.LobbyCode = MakeLobbyCode();
        RefreshLobby();
        RefreshLobbyView();
    }

    void LeaveLobby()
    {
        GameState.LobbyCreated = false;
        GameState.LobbyCode = "";
        lobbyMembers.Clear();
        lobbyMembers.Add("САНТЕХНИК");
        RefreshLobby();
        RefreshLobbyView();
    }

    void LaunchLobby()
    {
        if (!GameState.LobbyCreated) { CreateLobby(); return; }
        GameState.LobbyLaunchMembers = new List<string>(lobbyMembers);
        GameState.PendingSave = null;
        Debug.Log("[LOBBY] launch members=" + lobbyMembers.Count + " names=" + string.Join(",", lobbyMembers));
        LoadingScreen.LoadScene("Location", 3.3f, "Лобби «" + LobbyTitle + "» · " + lobbyMembers.Count + " / " + LobbySlots.Length + " игроков");
    }

    void RefreshLobbyView()
    {
        if (lobbyView == null) return;
        bool created = GameState.LobbyCreated;
        int n = lobbyMembers.Count;
        if (lobbyStateT != null)
            lobbyStateT.text = created
                ? ("Лобби «" + LobbyTitle + "» создано · " + n + " / " + LobbySlots.Length + " участников · открыто")
                : "Лобби ещё не создано — нажмите «Создать лобби»";
        if (lobbyCodeT != null) lobbyCodeT.text = created ? GameState.LobbyCode : "— — — —";
        RefreshLobbyInviteUi();
        if (lobbyCreateBtn != null) lobbyCreateBtn.gameObject.SetActive(!created);
        if (lobbyStartBtn != null) lobbyStartBtn.gameObject.SetActive(created);
        if (lobbyLeaveBtn != null) lobbyLeaveBtn.gameObject.SetActive(created);
        if (lobbyHeadSubT != null)
            lobbyHeadSubT.text = created
                ? ("Участники: " + n + " / " + LobbySlots.Length + " · " + (n > 1 ? "команда готова к запуску" : "можно добавить напарников"))
                : "Локальный игрок: САНТЕХНИК";
        if (lobbyNowT != null)
            lobbyNowT.text = created
                ? ("Ждут запуска: " + string.Join(" · ", lobbyMembers) + "\n\nЗапуск лобби откроет смену с этим составом. Сетевой код лобби: " + GameState.LobbyCode)
                : "Создайте лобби или добавьте напарника — состав появится здесь и в колонке «ЛОББИ» справа.";

        if (lobbyViewList != null)
        {
            for (int i = lobbyViewList.childCount - 1; i >= 0; i--) Destroy(lobbyViewList.GetChild(i).gameObject);
            for (int i = 0; i < LobbySlots.Length; i++)
            {
                bool filled = i < n;
                float y = i * 88f;
                var row = MakeCard(lobbyViewList, "LRow" + i, C_Panel, 0f, y, 698f, 80f, -1f);
                row.GetComponent<Image>().raycastTarget = false;
                var num = UiKit.Label(row.transform, (i + 1).ToString(), 22, filled ? C_Accent : C_TextMuted);
                num.fontStyle = FontStyle.Bold;
                UiKit.PlaceTopLeft(num.rectTransform, 10f, 0f, 44f, 80f);
                if (filled)
                {
                    AvatarImage(row.transform, 58f, 16f, 48f);
                    var nm = UiKit.Label(row.transform, lobbyMembers[i], 19, C_Text, TextAnchor.MiddleLeft);
                    nm.fontStyle = FontStyle.Bold;
                    UiKit.PlaceTopLeft(nm.rectTransform, 120f, 14f, 320f, 26f);
                    var st = UiKit.Label(row.transform, i == 0 ? (created ? "ВЫ · ХОЗЯИН ЛОББИ" : "ВЫ · ЛОКАЛЬНЫЙ ИГРОК") : "НАПАРНИК · ГОТОВ К СМЕНЕ", 13, i == 0 ? C_Accent : C_Green, TextAnchor.MiddleLeft);
                    UiKit.PlaceTopLeft(st.rectTransform, 120f, 42f, 420f, 20f);
                    if (i > 0)
                    {
                        int ri = i;
                        var rm = FlatButton(row.transform, "Rm", new Color(1f, 1f, 1f, 0.06f), new Color(1f, 0.45f, 0.4f, 0.22f), new Color(1f, 1f, 1f, 0.3f), new Color(1f, 1f, 1f, 0.03f), () => RemoveLobbyGuest(ri));
                        var rrt = (RectTransform)rm.transform;
                        rrt.anchorMin = rrt.anchorMax = new Vector2(1f, 0.5f); rrt.pivot = new Vector2(1f, 0.5f);
                        rrt.anchoredPosition = new Vector2(-12f, 0f); rrt.sizeDelta = new Vector2(96f, 40f);
                        var rmt = UiKit.Label(rm.transform, "УБРАТЬ", 13, C_TextDim);
                        rmt.fontStyle = FontStyle.Bold;
                    }
                }
                else
                {
                    var pl = UiKit.MakeImage(row.transform, "Plus", new Color(1f, 1f, 1f, 0.30f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    pl.sprite = MenuIcons.Plus;
                    pl.raycastTarget = false;
                    UiKit.PlaceTopLeft(pl.rectTransform, 66f, 26f, 28f, 28f);
                    var nm = UiKit.Label(row.transform, "СВОБОДНОЕ МЕСТО", 16, C_TextMuted, TextAnchor.MiddleLeft);
                    UiKit.PlaceTopLeft(nm.rectTransform, 120f, 0f, 300f, 80f);
                    var add = UiKit.MakeButton(row.transform, "ДОБАВИТЬ НАПАРНИКА", 14, () => AddLobbyGuest());
                    var art = (RectTransform)add.GetComponent<RectTransform>();
                    art.anchorMin = art.anchorMax = new Vector2(1f, 0.5f); art.pivot = new Vector2(1f, 0.5f);
                    art.anchoredPosition = new Vector2(-12f, 0f); art.sizeDelta = new Vector2(210f, 40f);
                }
            }
        }
    }

    // ======================================================================
    // Заглушка для вкладок «СНАРЯЖЕНИЕ / МАГАЗИН / НОВОСТИ»
    // ======================================================================

    // ======================================================================
    // Экран «СНАРЯЖЕНИЕ»: стволы и скины на них (G22 и будущие пушки для миссий)
    // ======================================================================

    void BuildLoadoutView(Transform c)
    {
        loadoutView = new GameObject("LoadoutView", typeof(RectTransform));
        loadoutView.transform.SetParent(c, false);
        var rt = loadoutView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = loadoutView.transform;

        var dim = UiKit.MakeImage(t, "Dim", new Color(0.016f, 0.02f, 0.028f, 0.96f), new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        dim.raycastTarget = false;

        var kicker = UiKit.Label(t, "ОРУЖИЕ · СКИНЫ И КАМУФЛЯЖ", 14, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 100f, 86f, 620f, 22f);
        var heading = UiKit.Label(t, "СНАРЯЖЕНИЕ", 40, C_Text, TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(heading.rectTransform, 96f, 108f, 700f, 54f);
        loadoutSubT = UiKit.Label(t, "", 14, C_TextDim, TextAnchor.MiddleLeft);
        loadoutSubT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(loadoutSubT.rectTransform, 100f, 160f, 1200f, 22f);

        var gunsCap = UiKit.Label(t, "СТВОЛЫ", 12, C_Accent, TextAnchor.MiddleLeft);
        gunsCap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(gunsCap.rectTransform, 100f, 196f, 280f, 18f);

        int gunCount = GunCatalog.Guns.Length;
        int tabCount = gunCount + 2; // два места под будущие стволы для миссий
        loadoutGunTabBtns = new Button[tabCount];
        loadoutGunTabT = new Text[tabCount];
        loadoutGunTabLines = new Image[tabCount];
        for (int i = 0; i < tabCount; i++)
        {
            int gi = i;
            float y = 224f + i * 104f;
            bool real = i < gunCount;
            var tb = MakeCard(t, "GunTab" + i, real ? C_Panel : new Color(0.05f, 0.058f, 0.072f, 0.72f), 100f, y, 280f, 92f, real ? 1.03f : -1f);
            tb.interactable = real;
            if (real) tb.onClick.AddListener(() => SelectLoadoutGun(gi));
            loadoutGunTabBtns[i] = tb;
            loadoutGunTabLines[i] = UiKit.MakeImage(tb.transform, "Line", C_Accent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1.5f, 1.5f), new Vector2(5f, -1.5f));
            loadoutGunTabLines[i].raycastTarget = false;
            if (real)
            {
                var g = GunCatalog.Guns[i];
                var imgGo = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
                imgGo.transform.SetParent(tb.transform, false);
                var irt = imgGo.GetComponent<RectTransform>();
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 1f); irt.pivot = new Vector2(0f, 1f);
                irt.anchoredPosition = new Vector2(8f, -8f);
                irt.sizeDelta = new Vector2(84f, 76f);
                var raw = imgGo.GetComponent<RawImage>();
                raw.texture = Resources.Load<Texture2D>(g.preview);
                raw.color = new Color(0.9f, 0.93f, 1f, 1f);
                raw.raycastTarget = false;
                loadoutGunTabT[i] = UiKit.Label(tb.transform, g.name, 20, C_Text, TextAnchor.MiddleLeft);
                loadoutGunTabT[i].fontStyle = FontStyle.Bold;
                UiKit.PlaceTopLeft(loadoutGunTabT[i].rectTransform, 100f, 12f, 172f, 24f);
                var sub = UiKit.Label(tb.transform, g.sub, 11, C_TextDim, TextAnchor.MiddleLeft);
                UiKit.PlaceTopLeft(sub.rectTransform, 100f, 38f, 172f, 18f);
                var sl = UiKit.Label(tb.transform, g.slotLabel, 10, C_Accent, TextAnchor.MiddleLeft);
                sl.fontStyle = FontStyle.Bold;
                UiKit.PlaceTopLeft(sl.rectTransform, 100f, 58f, 172f, 16f);
            }
            else
            {
                loadoutGunTabT[i] = UiKit.Label(tb.transform, "СКОРО", 16, C_TextMuted, TextAnchor.MiddleLeft);
                loadoutGunTabT[i].fontStyle = FontStyle.Bold;
                UiKit.PlaceTopLeft(loadoutGunTabT[i].rectTransform, 16f, 22f, 250f, 22f);
                var sub = UiKit.Label(tb.transform, "новые стволы для миссий", 11, C_TextMuted, TextAnchor.MiddleLeft);
                UiKit.PlaceTopLeft(sub.rectTransform, 16f, 48f, 250f, 18f);
            }
        }

        loadoutGunNameT = UiKit.Label(t, "", 20, C_Text, TextAnchor.MiddleLeft);
        loadoutGunNameT.fontStyle = FontStyle.Bold;
        loadoutGunNameT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(loadoutGunNameT.rectTransform, 430f, 184f, 800f, 28f);

        loadoutSkinCardGo = new GameObject[LoadoutSkinSlots];
        loadoutSkinBorder = new Image[LoadoutSkinSlots];
        loadoutSkinFill = new Image[LoadoutSkinSlots];
        loadoutSkinStrip = new Image[LoadoutSkinSlots];
        loadoutSkinSw1 = new Image[LoadoutSkinSlots];
        loadoutSkinSw2 = new Image[LoadoutSkinSlots];
        loadoutSkinRaw = new RawImage[LoadoutSkinSlots];
        loadoutSkinNameT = new Text[LoadoutSkinSlots];
        loadoutSkinRarityT = new Text[LoadoutSkinSlots];
        loadoutSkinPriceT = new Text[LoadoutSkinSlots];
        loadoutSkinStateT = new Text[LoadoutSkinSlots];
        loadoutSkinDescT = new Text[LoadoutSkinSlots];
        for (int i = 0; i < LoadoutSkinSlots; i++)
        {
            float x = 430f + (i % 4) * 292f;
            float y = 228f + (i / 4) * 304f;
            var card = MakeCard(t, "LoadoutSkin" + i, C_Panel, x, y, 268f, 288f, -1f);
            loadoutSkinCardGo[i] = card.gameObject;
            loadoutSkinBorder[i] = card.GetComponent<Image>();
            var fillTr = card.transform.Find("Fill");
            loadoutSkinFill[i] = fillTr != null ? fillTr.GetComponent<Image>() : null;

            var strip = UiKit.MakeImage(card.transform, "Strip", C_Accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1.5f, -5f), new Vector2(-1.5f, -1.5f));
            strip.raycastTarget = false;
            loadoutSkinStrip[i] = strip;

            var imgGo = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
            imgGo.transform.SetParent(card.transform, false);
            var irt = imgGo.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1f); irt.pivot = new Vector2(0.5f, 1f);
            irt.anchoredPosition = new Vector2(0f, -12f);
            irt.sizeDelta = new Vector2(232f, 110f);
            var raw = imgGo.GetComponent<RawImage>();
            raw.color = Color.white;
            raw.raycastTarget = false;
            loadoutSkinRaw[i] = raw;

            // две полоски-свотча: основные цвета скина
            var sw1 = UiKit.MakeImage(card.transform, "Sw1", Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            sw1.raycastTarget = false;
            UiKit.PlaceTopLeft(sw1.rectTransform, 12f, 126f, 120f, 7f);
            loadoutSkinSw1[i] = sw1;
            var sw2 = UiKit.MakeImage(card.transform, "Sw2", Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            sw2.raycastTarget = false;
            UiKit.PlaceTopLeft(sw2.rectTransform, 136f, 126f, 120f, 7f);
            loadoutSkinSw2[i] = sw2;

            loadoutSkinNameT[i] = UiKit.Label(card.transform, "", 16, C_Text, TextAnchor.MiddleLeft);
            loadoutSkinNameT[i].fontStyle = FontStyle.Bold;
            loadoutSkinNameT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(loadoutSkinNameT[i].rectTransform, 12f, 140f, 244f, 22f);
            loadoutSkinRarityT[i] = UiKit.Label(card.transform, "", 12, C_Accent, TextAnchor.MiddleLeft);
            loadoutSkinRarityT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(loadoutSkinRarityT[i].rectTransform, 12f, 164f, 244f, 18f);
            loadoutSkinPriceT[i] = UiKit.Label(card.transform, "", 12, C_TextDim, TextAnchor.MiddleLeft);
            loadoutSkinPriceT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(loadoutSkinPriceT[i].rectTransform, 12f, 184f, 244f, 18f);
            loadoutSkinStateT[i] = UiKit.Label(card.transform, "", 12, C_Green, TextAnchor.MiddleLeft);
            loadoutSkinStateT[i].fontStyle = FontStyle.Bold;
            loadoutSkinStateT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(loadoutSkinStateT[i].rectTransform, 12f, 208f, 244f, 18f);
            loadoutSkinDescT[i] = UiKit.Label(card.transform, "", 11, C_TextMuted, TextAnchor.UpperLeft);
            loadoutSkinDescT[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.PlaceTopLeft(loadoutSkinDescT[i].rectTransform, 12f, 232f, 244f, 48f);

            int si = i;
            card.onClick.AddListener(() => ClickLoadoutSkin(si));
        }

        loadoutStatusT = UiKit.Label(t, "", 13, C_Accent, TextAnchor.MiddleLeft);
        loadoutStatusT.fontStyle = FontStyle.Bold;
        loadoutStatusT.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiKit.PlaceTopLeft(loadoutStatusT.rectTransform, 430f, 846f, 1100f, 22f);

        loadoutView.SetActive(false);
    }

    void SelectLoadoutGun(int gunIdx)
    {
        loadoutGunSel = Mathf.Clamp(gunIdx, 0, Mathf.Max(0, GunCatalog.Guns.Length - 1));
        if (loadoutStatusT != null) loadoutStatusT.text = "";
        RefreshLoadout();
    }

    Texture2D GunPreviewTex(GunCatalog.Gun gun)
    {
        if (gun == null || string.IsNullOrEmpty(gun.preview)) return null;
        Texture2D t;
        if (loadoutTexCache.TryGetValue(gun.preview, out t) && t != null) return t;
        t = Resources.Load<Texture2D>(gun.preview);
        loadoutTexCache[gun.preview] = t;
        return t;
    }

    void RefreshLoadout()
    {
        if (loadoutView == null || GunCatalog.Guns.Length == 0) return;
        loadoutGunSel = Mathf.Clamp(loadoutGunSel, 0, GunCatalog.Guns.Length - 1);
        var gun = GunCatalog.Guns[loadoutGunSel];
        var skins = GunCatalog.SkinsOf(gun);

        for (int i = 0; i < loadoutGunTabBtns.Length; i++)
        {
            if (loadoutGunTabBtns[i] == null) continue;
            bool real = i < GunCatalog.Guns.Length;
            bool act = i == loadoutGunSel;
            if (loadoutGunTabLines[i] != null) loadoutGunTabLines[i].enabled = act;
            if (loadoutGunTabT[i] != null) loadoutGunTabT[i].color = act ? C_Accent : (real ? C_Text : C_TextMuted);
            var bimg = loadoutGunTabBtns[i].GetComponent<Image>();
            if (bimg != null) bimg.color = act ? C_Accent : C_Border;
            var fillT = loadoutGunTabBtns[i].transform.Find("Fill");
            if (fillT != null)
            {
                var fim = fillT.GetComponent<Image>();
                if (fim != null) fim.color = act ? C_PanelHi : (real ? C_Panel : new Color(0.05f, 0.058f, 0.072f, 0.72f));
            }
        }

        int ownedCount = 0;
        for (int i = 0; i < skins.Length; i++) if (Account.OwnsCostume(skins[i].id)) ownedCount++;
        if (loadoutSubT != null)
            loadoutSubT.text = "СТВОЛОВ: " + GunCatalog.Guns.Length + "  ·  СКИНЫ " + gun.name + ": " + ownedCount + " / " + skins.Length + "  ·  скины выпадают из кейса " + gun.caseHint + " в «МАГАЗИНЕ»";
        if (loadoutGunNameT != null)
            loadoutGunNameT.text = gun.name + "  ·  " + gun.sub + "  ·  СКИНЫ " + gun.name;

        string eqId = Account.EquippedCostumeId(gun.id);
        for (int i = 0; i < LoadoutSkinSlots; i++)
        {
            bool show = i < skins.Length;
            loadoutSkinCardGo[i].SetActive(show);
            if (!show) continue;
            var cs = skins[i];
            bool owned = Account.OwnsCostume(cs.id);
            bool equipped = owned && eqId == cs.id;
            Color c1 = CostumeCatalog.Col(cs.rgb);
            Color c2 = CostumeCatalog.Col(cs.rgb2);
            loadoutSkinStrip[i].color = c2;
            loadoutSkinSw1[i].color = c1;
            loadoutSkinSw2[i].color = c2;
            var raw = loadoutSkinRaw[i];
            raw.texture = GunPreviewTex(gun);
            raw.color = equipped ? Color.Lerp(Color.white, c1, 0.45f) : (owned ? Color.Lerp(Color.white, c1, 0.35f) : new Color(0.30f, 0.33f, 0.38f, 0.55f));
            loadoutSkinNameT[i].text = cs.finish;
            loadoutSkinNameT[i].color = owned ? C_Text : C_TextDim;
            loadoutSkinRarityT[i].text = cs.rarity + "  ·  " + (owned ? "В КОЛЛЕКЦИИ" : "КЕЙС " + gun.caseHint);
            loadoutSkinRarityT[i].color = cs.rare ? new Color(1f, 0.72f, 0.35f) : C_Accent;
            loadoutSkinPriceT[i].text = cs.priceMc.ToString("N0") + " MC · " + (cs.priceMc / Account.McPerRuble).ToString("N0") + " ₽";
            loadoutSkinStateT[i].text = equipped ? "В СНАРЯЖЕНИИ · В РУКЕ" : (owned ? "В КОЛЛЕКЦИИ · НАЖМИТЕ, ЧТОБЫ НАДЕТЬ" : "НЕ ПОЛУЧЕН");
            loadoutSkinStateT[i].color = equipped ? C_Green : (owned ? C_Accent : C_TextMuted);
            loadoutSkinDescT[i].text = cs.desc;
            loadoutSkinBorder[i].color = equipped ? C_Accent : C_Border;
            loadoutSkinFill[i].color = equipped ? new Color(0.155f, 0.13f, 0.085f, 0.97f) : C_Panel;
        }
    }

    void ClickLoadoutSkin(int slot)
    {
        if (GunCatalog.Guns.Length == 0) return;
        var gun = GunCatalog.Guns[Mathf.Clamp(loadoutGunSel, 0, GunCatalog.Guns.Length - 1)];
        var skins = GunCatalog.SkinsOf(gun);
        if (slot < 0 || slot >= skins.Length) return;
        var cs = skins[slot];
        if (!Account.OwnsCostume(cs.id))
        {
            if (loadoutStatusT != null) loadoutStatusT.text = "Скин «" + cs.finish + "» ещё не получен — откройте кейс " + gun.caseHint + " в разделе «МАГАЗИН»";
            return;
        }
        if (Account.IsCostumeEquipped(cs.id))
        {
            if (loadoutStatusT != null) loadoutStatusT.text = "Скин «" + cs.finish + "» уже надет на " + gun.name;
            return;
        }
        Account.EquipCostume(cs.id, true);
        if (loadoutStatusT != null) loadoutStatusT.text = "Надет скин «" + cs.finish + "» на " + gun.name + " — оружие в игре перекрашено";
        RefreshLoadout();
    }

    void BuildCostumeView(Transform c)
    {
        costumeView = new GameObject("CostumeView", typeof(RectTransform));
        costumeView.transform.SetParent(c, false);
        var rt = costumeView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = costumeView.transform;

        var dim = UiKit.MakeImage(t, "Dim", new Color(0.016f, 0.02f, 0.028f, 0.96f), new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        dim.raycastTarget = false;

        var kicker = UiKit.Label(t, "КОСТЮМЫ · ИНСТРУМЕНТЫ И МАСТЕР", 14, C_Accent, TextAnchor.MiddleLeft);
        kicker.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(kicker.rectTransform, 100f, 86f, 620f, 22f);
        var heading = UiKit.Label(t, "КОСТЮМЫ", 40, C_Text, TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(heading.rectTransform, 96f, 108f, 600f, 54f);
        costumeSubT = UiKit.Label(t, "", 16, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(costumeSubT.rectTransform, 100f, 160f, 1100f, 24f);

        // Кейсы костюмов справа
        for (int ci = 0; ci < CostumeCatalog.Cases.Length; ci++)
        {
            var cd = CostumeCatalog.Cases[ci];
            float cy = 200f + ci * 212f;
            var card = MakeCard(t, "CostumeCase" + ci, C_Panel, 1364f, cy, 292f, 196f, -1f);
            card.interactable = false;
            var bar = UiKit.MakeImage(card.transform, "Bar", CostumeCatalog.Col(cd.rgbAccent), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1.5f, -5f), new Vector2(-1.5f, -1.5f));
            bar.raycastTarget = false;
            var nm = UiKit.Label(card.transform, cd.name, 17, C_Text, TextAnchor.MiddleLeft);
            nm.fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(nm.rectTransform, 14f, 14f, 264f, 22f);
            var sb = UiKit.Label(card.transform, cd.sub, 12, C_TextDim, TextAnchor.MiddleLeft);
            UiKit.PlaceTopLeft(sb.rectTransform, 14f, 38f, 264f, 18f);
            var pr = UiKit.Label(card.transform, cd.priceMc.ToString("N0") + " MC · " + (cd.priceMc / Account.McPerRuble).ToString("N0") + " ₽", 14, C_Accent, TextAnchor.MiddleLeft);
            pr.fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(pr.rectTransform, 14f, 62f, 264f, 20f);
            var dsc = UiKit.Label(card.transform, cd.desc, 11, C_TextMuted, TextAnchor.UpperLeft);
            dsc.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.PlaceTopLeft(dsc.rectTransform, 14f, 88f, 264f, 42f);

            int caseIdx = ci;
            var ob = FlatButton(card.transform, "Open", C_Accent, new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.4f, 0.36f, 0.28f, 1f), () => OpenCostumeCaseU(caseIdx));
            var obr = (RectTransform)ob.transform;
            obr.anchorMin = obr.anchorMax = new Vector2(0f, 1f); obr.pivot = new Vector2(0f, 1f);
            obr.anchoredPosition = new Vector2(14f, -140f); obr.sizeDelta = new Vector2(264f, 42f);
            var obt = UiKit.Label(ob.transform, "ОТКРЫТЬ ЗА " + cd.priceMc.ToString("N0") + " MC", 13, C_DarkText);
            obt.fontStyle = FontStyle.Bold;
        }

        costumeStatusT = UiKit.Label(t, "", 13, C_Accent, TextAnchor.UpperLeft);
        costumeStatusT.fontStyle = FontStyle.Bold;
        costumeStatusT.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(costumeStatusT.rectTransform, 1364f, 632f, 292f, 90f);

        int n = CostumeCatalog.Costumes.Length;
        costumeCardBorder = new Image[n];
        costumeCardFill = new Image[n];
        costumeSwatch = new Image[n];
        costumeNameT = new Text[n];
        costumeRarityT = new Text[n];
        costumeStateT = new Text[n];
        for (int i = 0; i < n; i++)
        {
            float x = 100f + (i % 5) * 252f;
            float y = 330f + (i / 5) * 138f;
            var card = MakeCard(t, "Costume" + i, C_Panel, x, y, 240f, 132f, 1.03f);
            costumeCardBorder[i] = card.GetComponent<Image>();
            var ft = card.transform.Find("Fill");
            costumeCardFill[i] = ft != null ? ft.GetComponent<Image>() : null;
            var strip = UiKit.MakeImage(card.transform, "Strip", C_Accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1.5f, -5f), new Vector2(-1.5f, -1.5f));
            strip.raycastTarget = false;
            costumeSwatch[i] = strip;

            costumeNameT[i] = UiKit.Label(card.transform, "", 15, C_Text, TextAnchor.MiddleLeft);
            costumeNameT[i].fontStyle = FontStyle.Bold;
            costumeNameT[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(costumeNameT[i].rectTransform, 12f, 10f, 216f, 22f);
            costumeRarityT[i] = UiKit.Label(card.transform, "", 12, C_Accent, TextAnchor.MiddleLeft);
            costumeRarityT[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(costumeRarityT[i].rectTransform, 12f, 33f, 216f, 18f);
            costumeStateT[i] = UiKit.Label(card.transform, "", 12, C_TextDim, TextAnchor.UpperLeft);
            costumeStateT[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.PlaceTopLeft(costumeStateT[i].rectTransform, 12f, 55f, 216f, 72f);

            int idx = i;
            card.onClick.AddListener(() => OnCostumeCardClick(idx));
        }

        var back = FlatButton(t, "CostumeBack", C_Panel, C_PanelHi, new Color(0.10f, 0.10f, 0.12f, 1f), C_Panel, () => ShowView(3));
        var brt = (RectTransform)back.transform;
        brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f); brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(1560f, -112f); brt.sizeDelta = new Vector2(200f, 46f);
        var bt = UiKit.Label(back.transform, "НАЗАД", 15, C_Text);
        bt.fontStyle = FontStyle.Bold;

        costumeView.SetActive(false);
    }

    int CostumeCaseOf(string costumeId)
    {
        for (int i = 0; i < CostumeCatalog.Cases.Length; i++)
        {
            var pl = CostumeCatalog.Cases[i].pools;
            for (int j = 0; j < pl.Length; j++) if (pl[j] == costumeId) return i;
        }
        return -1;
    }

    void OpenCostumeCaseU(int caseIdx)
    {
        if (caseIdx < 0 || caseIdx >= CostumeCatalog.Cases.Length) return;
        // открываем кейс костюмов в «МАГАЗИНЕ» — с 3D-кейсом и рулеткой
        caseSelected = SkinCatalog.Cases.Length + caseIdx;
        if (caseView != null)
        {
            RebuildCaseTabs();
            ApplyCaseLook();
            BuildCaseContents();
            RefreshCaseUi();
        }
        if (currentView == CaseViewIdx)
        {
            OpenCasePressed();
            return;
        }
        ShowView(CaseViewIdx);
        StartCoroutine(OpenCostumeCaseAfterSwitch());
    }

    IEnumerator OpenCostumeCaseAfterSwitch()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        if (currentView == CaseViewIdx) OpenCasePressed();
    }

    void OnCostumeCardClick(int i)
    {
        if (i < 0 || i >= CostumeCatalog.Costumes.Length) return;
        var cos = CostumeCatalog.Costumes[i];
        if (!Account.OwnsCostume(cos.id))
        {
            int ci = CostumeCaseOf(cos.id);
            if (costumeStatusT != null)
            {
                costumeStatusT.color = C_TextDim;
                costumeStatusT.text = "Костюм «" + cos.name + "» выпадает из кейса " + (ci >= 0 ? CostumeCatalog.Cases[ci].name : "—") + ".";
            }
            return;
        }
        bool eq = Account.IsCostumeEquipped(cos.id);
        Account.EquipCostume(cos.id, !eq);
        if (costumeStatusT != null)
        {
            costumeStatusT.color = C_Accent;
            costumeStatusT.text = !eq ? "Надето: " + cos.name : "Снято: " + cos.name;
        }
        RefreshLobby();
        RefreshCostumeView();
    }

    void RefreshCostumeView()
    {
        if (costumeCardBorder == null) return;
        if (costumeSubT != null)
            costumeSubT.text = "В коллекции " + Account.OwnedCostumeCount + " / " + CostumeCatalog.Costumes.Length +
                " · обычные — до 400 000 MC, редкие — от 700 000 MC, шанс редких в кейсах 4–7% · клик — надеть/снять";
        for (int i = 0; i < CostumeCatalog.Costumes.Length; i++)
        {
            var cos = CostumeCatalog.Costumes[i];
            bool owned = Account.OwnsCostume(cos.id);
            bool eq = Account.IsCostumeEquipped(cos.id);
            int ci = CostumeCaseOf(cos.id);
            Color c1 = CostumeCatalog.Col(cos.rgb);
            Color c2 = CostumeCatalog.Col(cos.rgb2);
            if (costumeSwatch[i] != null)
                costumeSwatch[i].color = owned ? c1 : new Color(c1.r * 0.4f, c1.g * 0.4f, c1.b * 0.4f, 1f);
            costumeNameT[i].text = cos.name;
            costumeNameT[i].color = owned ? C_Text : C_TextDim;
            costumeRarityT[i].text = cos.rarity + " · " + cos.priceMc.ToString("N0") + " MC";
            costumeRarityT[i].color = cos.rare ? new Color(1f, 0.72f, 0.95f) : C_Accent;
            costumeStateT[i].color = eq ? C_Green : C_TextDim;
            costumeStateT[i].text = eq ? "НАДЕТО · клик — снять"
                : (owned ? "В КОЛЛЕКЦИИ · клик — надеть"
                         : "ИЗ КЕЙСА " + (ci >= 0 ? CostumeCatalog.Cases[ci].name : "—"));
            if (costumeCardBorder[i] != null) costumeCardBorder[i].color = eq ? C_Accent : C_Border;
            if (costumeCardFill[i] != null) costumeCardFill[i].color = eq ? new Color(0.155f, 0.13f, 0.085f, 0.97f) : C_Panel;
        }
    }

    void BuildStubView(Transform c)
    {
        stubView = new GameObject("StubView", typeof(RectTransform));
        stubView.transform.SetParent(c, false);
        var rt = stubView.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Transform t = stubView.transform;

        var box = MakeCard(t, "StubCard", C_Panel, 0f, 0f, 640f, 220f, -1f);
        var brt = (RectTransform)box.transform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -40f);
        brt.sizeDelta = new Vector2(640f, 220f);

        stubTitle = UiKit.Label(brt, "РАЗДЕЛ", 34, C_Text);
        stubTitle.fontStyle = FontStyle.Bold;
        UiKit.PlaceCenter(stubTitle.rectTransform, 0f, 30f, 560f, 46f);
        stubDesc = UiKit.Label(brt, "Раздел появится позже", 18, C_TextDim);
        UiKit.PlaceCenter(stubDesc.rectTransform, 0f, -30f, 560f, 30f);

        stubView.SetActive(false);
    }

    // ======================================================================
    // Правая колонка: лобби игроков
    // ======================================================================

    void BuildRightRail(Transform c)
    {
        var rail = UiKit.MakeImage(c, "RightRail", new Color(0.028f, 0.036f, 0.048f, 0.88f),
            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-250f, 0f), new Vector2(0f, 0f));
        rail.raycastTarget = false;

        var cap = UiKit.Label(rail.transform, "ЛОББИ · 1 / 5", 13, C_TextMuted);
        cap.fontStyle = FontStyle.Bold;
        cap.alignment = TextAnchor.MiddleLeft;
        UiKit.PlaceTopLeft(cap.rectTransform, 18f, 20f, 214f, 20f);
        lobbyCaption = cap;

        // карточка локального игрока
        var pc = MakeCard(rail.transform, "ProfileCard", C_Panel, 12f, 58f, 214f, 244f, -1f);
        pc.GetComponent<Image>().raycastTarget = false;
        var av = AvatarImage(pc.transform, 18f, 16f, 62f);
        if (av != null) av.raycastTarget = false;
        profileName = UiKit.Label(pc.transform, "САНТЕХНИК", 19, C_Text, TextAnchor.MiddleLeft);
        profileName.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(profileName.rectTransform, 90f, 22f, 118f, 26f);
        var dot = UiKit.MakeImage(pc.transform, "Dot", C_Green, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceTopLeft(dot.rectTransform, 90f, 52f, 9f, 9f);
        dot.raycastTarget = false;
        profileRole = UiKit.Label(pc.transform, "в сети", 13, C_TextDim, TextAnchor.MiddleLeft);
        UiKit.PlaceTopLeft(profileRole.rectTransform, 106f, 44f, 100f, 22f);

        var div = UiKit.MakeImage(pc.transform, "Div", C_Border, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceTopLeft(div.rectTransform, 18f, 96f, 178f, 1f);
        div.raycastTarget = false;
        profileOrders = MakeStat(pc.transform, 18f, 110f, "ЗАКАЗОВ", "0 / 24", 18f);
        profileMoney = MakeStat(pc.transform, 112f, 110f, "ДЕНЬГИ", "0 ₽", 18f);

        var mcap = UiKit.Label(pc.transform, "MCOIN · 1 MC = 0,1 ₽", 10, C_TextMuted, TextAnchor.UpperLeft);
        mcap.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(mcap.rectTransform, 18f, 168f, 180f, 14f);
        profileMCoin = UiKit.Label(pc.transform, "0 MC", 20, C_Accent, TextAnchor.MiddleLeft);
        profileMCoin.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(profileMCoin.rectTransform, 18f, 184f, 130f, 28f);
        profileMCoinRub = UiKit.Label(pc.transform, "≈ 0 ₽", 13, C_TextDim, TextAnchor.MiddleRight);
        UiKit.PlaceTopLeft(profileMCoinRub.rectTransform, 118f, 190f, 78f, 22f);

        lobbyList = new GameObject("LobbyList", typeof(RectTransform)).transform;
        lobbyList.SetParent(rail.transform, false);
        UiKit.PlaceTopLeft((RectTransform)lobbyList, 12f, 316f, 214f, 500f);

        // кнопка лобби под списком участников
        lobbyRailBtn = FlatButton(rail.transform, "RailLobby", new Color(0.91f, 0.63f, 0.11f, 0.92f), new Color(0.97f, 0.72f, 0.24f, 1f), new Color(0.80f, 0.54f, 0.08f, 1f), new Color(0.35f, 0.32f, 0.27f, 1f), () => ShowView(LobbyViewIdx));
        var lrrt = (RectTransform)lobbyRailBtn.transform;
        lrrt.anchorMin = lrrt.anchorMax = new Vector2(0f, 1f); lrrt.pivot = new Vector2(0f, 1f);
        lrrt.anchoredPosition = new Vector2(12f, -686f); lrrt.sizeDelta = new Vector2(214f, 42f);
        lobbyRailText = UiKit.Label(lobbyRailBtn.transform, "СОЗДАТЬ ЛОББИ", 15, C_DarkText);
        lobbyRailText.fontStyle = FontStyle.Bold;

        // внизу — кнопки быстрых действий
        var bSet = FlatButton(rail.transform, "RailSettings", new Color(1f, 1f, 1f, 0.05f),
            new Color(1f, 1f, 1f, 0.14f), new Color(1f, 1f, 1f, 0.2f), new Color(1f, 1f, 1f, 0.03f), () => ShowView(2));
        var srt = (RectTransform)bSet.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0f, 0f);
        srt.pivot = new Vector2(0f, 0f);
        srt.anchoredPosition = new Vector2(12f, 16f);
        srt.sizeDelta = new Vector2(214f, 42f);
        var si = UiKit.MakeImage(bSet.transform, "Icon", C_Text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        si.sprite = MenuIcons.Gear;
        si.rectTransform.sizeDelta = new Vector2(20f, 20f);
        UiKit.PlaceTopLeft(si.rectTransform, 14f, 11f, 20f, 20f);
        si.raycastTarget = false;
        var st = UiKit.Label(bSet.transform, "НАСТРОЙКИ", 15, C_Text, TextAnchor.MiddleLeft);
        st.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(st.rectTransform, 44f, 0f, 160f, 42f);
    }

    Text MakeStat(Transform parent, float x, float y, string cap, string val, float vx)
    {
        var c = UiKit.Label(parent, cap, 11, C_TextMuted, TextAnchor.UpperLeft);
        c.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(c.rectTransform, x, y, 100f, 16f);
        var v = UiKit.Label(parent, val, 22, C_Text, TextAnchor.UpperLeft);
        v.fontStyle = FontStyle.Bold;
        UiKit.PlaceTopLeft(v.rectTransform, x, y + 16f, 100f, 30f);
        return v;
    }

    Image AvatarImage(Transform parent, float x, float y, float size)
    {
        var avaTex = Resources.Load<Texture2D>("Textures/santehnik_avatar");
        if (avaTex == null) return null;
        var spr = Sprite.Create(avaTex, new Rect(0f, 0f, avaTex.width, avaTex.height), new Vector2(0.5f, 0.5f), 100f);
        var ava = UiKit.MakeImage(parent, "Avatar", Color.white, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        ava.sprite = spr;
        ava.preserveAspect = true;
        ava.raycastTarget = false;
        UiKit.PlaceTopLeft(ava.rectTransform, x, y, size, size);
        return ava;
    }

    // ======================================================================
    // Общие хелперы
    // ======================================================================

    Button MakeCard(Transform parent, string name, Color bg, float x, float y, float w, float h, float hoverScale)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x + w * 0.5f, -(y + h * 0.5f));
        rt.sizeDelta = new Vector2(w, h);
        var border = go.GetComponent<Image>();
        border.color = C_Border;
        border.raycastTarget = true;
        var fill = UiKit.MakeImage(go.transform, "Fill", bg, Vector2.zero, Vector2.one, new Vector2(1.5f, 1.5f), new Vector2(-1.5f, -1.5f));
        fill.raycastTarget = false;
        var b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = border;
        if (hoverScale > 0f)
        {
            var hv = go.AddComponent<UiHover>();
            hv.onEnter = () => { border.color = C_Accent; fill.color = C_PanelHi; rt.localScale = new Vector3(hoverScale, hoverScale, 1f); };
            hv.onExit = () => { border.color = C_Border; fill.color = bg; rt.localScale = Vector3.one; };
        }
        return b;
    }

    Button FlatButton(Transform parent, string name, Color normal, Color hover, Color press, Color disabled, System.Action onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = Color.white;
        var b = go.GetComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = normal;
        cb.highlightedColor = hover;
        cb.pressedColor = press;
        cb.selectedColor = normal;
        cb.disabledColor = disabled;
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    Material MakeMat(Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
        return m;
    }

    // ======================================================================
    // Обновление данных
    // ======================================================================

    void RefreshPlayCard()
    {
        var s = SaveSystem.Latest();
        bool has = s != null;
        if (playBigText != null) playBigText.text = has ? "ПРОДОЛЖИТЬ" : "ИГРАТЬ";
        if (tagExp != null) tagExp.text = has ? ("Заказов: " + s.ordersDone + " / 24 · " + s.money + " ₽") : "Заказов: 0 / 24 · 0 ₽";
        if (tagRank != null) tagRank.text = has ? ("СОХРАНЕНО: " + (s.savedAt ?? "")) : "УРОВЕНЬ 1 · АВАРИЙНАЯ СЛУЖБА";
    }

    void RefreshProfile()
    {
        var s = SaveSystem.Latest();
        if (s != null)
        {
            profileOrders.text = s.ordersDone + " / 24";
            profileMoney.text = s.money + " ₽";
        }
        else
        {
            profileOrders.text = "0 / 24";
            profileMoney.text = "0 ₽";
        }
        if (profileMCoin != null) profileMCoin.text = Account.MCoins.ToString("N0") + " MC";
        if (profileMCoinRub != null) profileMCoinRub.text = "≈ " + Account.FormatMcRub(Account.MCoins);
    }

    // Лобби игроков: список участников (хранится в GameState, чтобы состав жил между экранами;
    // при онлайне сюда добавляются подключившиеся игроки — их модели появятся в 3D-сцене).
    List<string> lobbyMembers { get { return GameState.LobbyMembers; } }

    void RefreshLobby()
    {
        if (lobbyCaption != null) lobbyCaption.text = "ЛОББИ · " + lobbyMembers.Count + " / " + LobbySlots.Length;
        if (lobbyRailText != null) lobbyRailText.text = GameState.LobbyCreated ? "УПРАВЛЕНИЕ ЛОББИ" : "СОЗДАТЬ ЛОББИ";
        if (lobbyList != null)
        {
            foreach (Transform ch in lobbyList) Destroy(ch.gameObject);
            for (int i = 0; i < LobbySlots.Length; i++)
            {
                bool filled = i < lobbyMembers.Count;
                var row = MakeCard(lobbyList, "Member" + i, C_Panel, 0f, i * 72f, 214f, 64f, 1.02f);
                row.onClick.AddListener(() => ShowView(LobbyViewIdx));
                if (filled)
                {
                    AvatarImage(row.transform, 10f, 8f, 48f);
                    var nm = UiKit.Label(row.transform, lobbyMembers[i], 16, C_Text, TextAnchor.MiddleLeft);
                    nm.fontStyle = FontStyle.Bold;
                    UiKit.PlaceTopLeft(nm.rectTransform, 68f, 8f, 140f, 22f);
                    string stxt = i == 0 ? (GameState.LobbyCreated ? "хозяин лобби" : "готов к смене") : "напарник · готов";
                    var st = UiKit.Label(row.transform, stxt, 12, C_TextDim, TextAnchor.MiddleLeft);
                    UiKit.PlaceTopLeft(st.rectTransform, 68f, 32f, 140f, 18f);
                }
                else
                {
                    var pl = UiKit.MakeImage(row.transform, "Plus", new Color(1f, 1f, 1f, 0.30f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    pl.sprite = MenuIcons.Plus;
                    pl.raycastTarget = false;
                    UiKit.PlaceTopLeft(pl.rectTransform, 21f, 19f, 26f, 26f);
                    var nm = UiKit.Label(row.transform, "Свободное место", 15, C_TextMuted, TextAnchor.MiddleLeft);
                    UiKit.PlaceTopLeft(nm.rectTransform, 68f, 0f, 140f, 64f);
                }
            }
        }
        SetLobbyPlayers(Mathf.Clamp(lobbyMembers.Count, 1, LobbySlots.Length));
        RefreshLobbyView();
    }

    // ======================================================================
    // Переключение экранов
    // ======================================================================

    void ShowView(int idx)
    {
        if (switching) return;
        if (idx == currentView)
        {
            if (idx == 1) ShowSaves();
            if (idx == CaseViewIdx) RefreshCaseUi();
            if (idx == LobbyViewIdx) RefreshLobbyView();
            if (idx == CostumeViewIdx) RefreshCostumeView();
            if (idx == LoadoutViewIdx) RefreshLoadout();
            return;
        }
        StartCoroutine(SwitchRoutine(idx));
    }

    IEnumerator SwitchRoutine(int idx)
    {
        switching = true;
        GameObject old = ViewOf(currentView);
        if (old != null && old.activeSelf)
        {
            var cg = old.GetComponent<CanvasGroup>();
            if (cg == null) cg = old.AddComponent<CanvasGroup>();
            float t = 1f;
            while (t > 0f) { t -= Time.unscaledDeltaTime / 0.08f; cg.alpha = Mathf.Clamp01(t); yield return null; }
            cg.alpha = 1f;
            old.SetActive(false);
        }
        GameObject nw = ViewOf(idx);
        if (idx == 1) ShowSaves();
        if (idx == 3) { RebuildSkinCards(); }
        if (idx == 0) { RefreshPlayCard(); }
        if (idx == CaseViewIdx) RefreshCaseUi();
        if (idx == LobbyViewIdx) RefreshLobbyView();
        if (idx == CostumeViewIdx) RefreshCostumeView();
        if (idx == LoadoutViewIdx) RefreshLoadout();
        RefreshProfile();
        if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(idx != CaseViewIdx && idx != LobbyViewIdx && idx != CostumeViewIdx && idx != LoadoutViewIdx);
        nw.SetActive(true);
        currentView = idx;
        UpdateTabs();
        var ncg = nw.GetComponent<CanvasGroup>();
        if (ncg == null) ncg = nw.AddComponent<CanvasGroup>();
        float t2 = 0f;
        while (t2 < 1f) { t2 += Time.unscaledDeltaTime / 0.12f; ncg.alpha = Mathf.Clamp01(t2); yield return null; }
        ncg.alpha = 1f;
        switching = false;
    }

    GameObject ViewOf(int idx)
    {
        if (idx == 0) return playView;
        if (idx == 1) return savesView;
        if (idx == 2) return settingsView;
        if (idx == 3) return invView;
        if (idx == CaseViewIdx) return caseView;
        if (idx == LobbyViewIdx) return lobbyView;
        if (idx == CostumeViewIdx) return costumeView;
        if (idx == LoadoutViewIdx) return loadoutView;
        return stubView;
    }

    void UpdateTabs()
    {
        for (int i = 0; i < tabTexts.Length; i++)
        {
            int view = TabViews[i];
            bool on = view >= 0 ? (view == currentView || (view == 3 && currentView == CostumeViewIdx)) : (currentView == 4 && stubTab == i);
            tabTexts[i].color = on ? C_Text : C_TextDim;
            tabTexts[i].fontSize = on ? 27 : 24;
            tabLines[i].enabled = on;
        }
    }

    void StartNewGame()
    {
        GameState.PendingSave = null;
        GameState.LobbyLaunchMembers = null;
        LoadingScreen.LoadScene("Location", 3.4f, "Новая смена · посёлок Вычегодский");
    }

    void ContinueGame()
    {
        var s = SaveSystem.Latest();
        if (s == null) return;
        GameState.PendingSave = s;
        GameState.LobbyLaunchMembers = null;
        LoadingScreen.LoadScene("Location", 3.3f, "Продолжение смены · заказов " + s.ordersDone + " / 24");
    }

    void Update()
    {
        time += Time.unscaledDeltaTime;
        KnifeModels.Tick(Time.unscaledTime);
        for (int i = 0; i < flakes.Count; i++)
        {
            var f = flakes[i];
            f.y -= f.speed * Time.unscaledDeltaTime;
            if (f.y < -20f) f.y = 1100f;
            f.rt.anchoredPosition = new Vector2(f.baseX + Mathf.Sin(time * 0.6f + f.phase) * f.drift, f.y);
            flakes[i] = f;
        }

        // лёгкое дыхание 3D-персонажа в лобби
        if (lobbyModels.Count > 0 && lobbyModels[0] != null)
        {
            var go = lobbyModels[0];
            float baseY = 0f;
            // в инвентаре модель сдвигается вправо, чтобы нож в руке был виден рядом с карточками
            Vector3 tgtOff = currentView == 3 ? new Vector3(-0.36f, 0f, 0f) : Vector3.zero;
            lobbyOff = Vector3.Lerp(lobbyOff, tgtOff, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            go.transform.position = new Vector3(lobbyOff.x, baseY + Mathf.Sin(time * 1.3f) * 0.006f, lobbyOff.z);
            go.transform.rotation = Quaternion.Euler(0f, Mathf.Sin(time * 0.45f) * 2.2f, 0f);
        }

        // 3D-кейс: камера рендерит только на экране «МАГАЗИН»; вращение мышью + плавное доворачивание
        bool caseOn = currentView == CaseViewIdx;
        if (caseCam != null && caseCam.enabled != caseOn) caseCam.enabled = caseOn;
        if (caseOn && caseModelRoot != null && !rouletteSpinning)
        {
            caseIdle += Time.unscaledDeltaTime;
            if (!caseDragging && caseIdle > 3.5f) caseTargetYaw += 16f * Time.unscaledDeltaTime;
            float cd = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            caseYaw = Mathf.LerpAngle(caseYaw, caseTargetYaw, cd);
            casePitch = Mathf.LerpAngle(casePitch, caseTargetPitch, cd);
            caseModelRoot.localRotation = Quaternion.Euler(casePitch, caseYaw, 0f);
        }

        var kb = Keyboard.current;
        if (promoOpen)
        {
            if (kb != null && !switching)
            {
                bool changed = false;
                if (kb.backspaceKey.wasPressedThisFrame && promoInput.Length > 0)
                {
                    promoInput = promoInput.Substring(0, promoInput.Length - 1);
                    changed = true;
                }
                if ((kb.ctrlKey.isPressed || kb.leftCtrlKey.isPressed) && kb.vKey.wasPressedThisFrame)
                {
                    string clip = GUIUtility.systemCopyBuffer;
                    if (!string.IsNullOrEmpty(clip))
                    {
                        string add = clip.Trim().ToUpperInvariant();
                        if (add.Length > 32) add = add.Substring(0, 32);
                        promoInput = add;
                        changed = true;
                    }
                }
                if (changed) RefreshPromoUi();
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { SubmitPromo(); return; }
                if (kb.escapeKey.wasPressedThisFrame) { ClosePromoDialog(); return; }
            }
            RefreshPromoUi();
            return;
        }
        if (kb == null || switching) return;
        if (currentView == LobbyViewIdx && kb.backspaceKey.wasPressedThisFrame && lobbyInviteInput.Length > 0)
        {
            lobbyInviteInput = lobbyInviteInput.Substring(0, lobbyInviteInput.Length - 1);
            RefreshLobbyInviteUi();
        }
        if (kb.enterKey.wasPressedThisFrame && currentView == 0)
        {
            if (SaveSystem.Latest() != null) ContinueGame(); else StartNewGame();
        }
        else if (kb.escapeKey.wasPressedThisFrame)
        {
            if (rouletteOpen) { if (!rouletteSpinning) CloseRoulette(); }
            else if (currentView != 0) ShowView(0);
        }
    }

    IEnumerator MenuShotRoutine(string path)
    {
        yield return new WaitForSecondsRealtime(menuShotDelay);
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForSecondsRealtime(1.5f);
        Application.Quit();
    }
}

public class CaseSpinner : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public System.Action<Vector2> onDrag;
    public System.Action onBegin;
    public System.Action onEnd;
    public void OnBeginDrag(PointerEventData e) { if (onBegin != null) onBegin(); }
    public void OnDrag(PointerEventData e) { if (onDrag != null) onDrag(e.delta); }
    public void OnEndDrag(PointerEventData e) { if (onEnd != null) onEnd(); }
}

// Скриншот меню/загрузки, который переживает смену сцены (DontDestroyOnLoad).
public class DelayedShot : MonoBehaviour
{
    string path;
    float delay;

    public static void Schedule(string path, float delay)
    {
        var go = new GameObject("DelayedShot");
        DontDestroyOnLoad(go);
        var s = go.AddComponent<DelayedShot>();
        s.path = path;
        s.delay = delay;
    }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(delay);
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForSecondsRealtime(1.5f);
        Application.Quit();
    }
}

public class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public System.Action onEnter;
    public System.Action onExit;
    public void OnPointerEnter(PointerEventData e) { if (onEnter != null) onEnter(); }
    public void OnPointerExit(PointerEventData e) { if (onExit != null) onExit(); }
}
