using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Локация «Двор»: снег, 5-этажки, дом, уходящий в небо, деревья, мусор,
// игрок от первого лица, пауза (Esc), сохранение.
public class LocationBootstrap : MonoBehaviour
{
    public const int BodyLayer = 9; // тело: видно камере и общим лучам, но не лучу собственного фонаря
    public const int PlayerLayer = 10; // предметы в руке
    Material mSnow, mAsphalt, mPanel, mBrick, mConcrete, mRust, mDoor, mRoof, mBark, mFir, mWinLit, mWinDark, mPaper;
    Material mPodFloor, mPodCeil, mSky;
    Material mBlack, mCobweb, mThermal, mAptWall, mAptWall2;
    Transform worldRoot;
    Transform dynamicRoot;
    GameObject playerGo;
    PlayerController pc;
    Camera cam;
    GameObject pausePanel, settingsPanel;
    CanvasGroup pauseGroup;
    bool uiSwitching = false;
    Text hintText;
    Text toastText;
    Text interactText;
    Text locText;
    bool paused = false;
    float toastUntil = 0f;
    float consciousness = 100f;
    readonly System.Random rng = new System.Random(unchecked(System.Environment.TickCount * 397 ^ (int)(System.DateTime.Now.Ticks & 0x7fffffff)));
    Mesh coneMesh;

    // --- подъезд ---
    public class PodDoor
    {
        public Transform hinge;
        public Quaternion closedRot;
        public Vector3 outside;
        public float outsideYaw;
        public Vector3 inside;
    }
    static readonly Vector3 PodOrigin = new Vector3(300f, 0f, 300f);
    readonly List<PodDoor> doors = new List<PodDoor>();
    Transform podExitHinge;
    Vector3 podDoorCenter;
    Light podLamp;
    PodDoor nearestDoor;
    PodDoor currentDoor;
    bool inPod = false;
    bool entering = false;
    float autoEAt = -1f;
    float autoJAt = -1f;
    float shotDelay = 2.2f;
    bool testMode = false;
    bool hintsVisible = true;

    // --- лифт, этажи и квартиры ---
    const int PodFloors = 8;               // 8 этажей по 3 квартиры = 24
    const float PodF2Y = 3.34f;            // высота этажа (дельта между полами)
    readonly Vector3[] liftPanel = new Vector3[PodFloors];
    Transform liftCabin, liftDoorL, liftDoorR;
    Vector3 liftCabinBase;
    readonly BoxCollider[] liftBlocker = new BoxCollider[PodFloors];
    Light podLamp2;
    int liftFloor = 0;
    int liftTarget = 0;
    int liftState = 0;                     // 0 Idle, 1 Opening, 2 Open, 3 Closing, 4 Moving
    float liftDoorT = 0f, liftOpenTimer = 0f, liftMoveT = 0f, liftMoveDur = 1.2f;
    float liftRideOffsetY = 0f;
    bool liftRideWithPlayer = false;

    // --- квартиры и заказы ---
    static readonly Vector3 AptOrigin = new Vector3(600f, 0f, 0f);
    public class AptDoor
    {
        public int flat, floor, slot;
        public Transform hinge;
        public Quaternion closedRot, openRot;
        public Vector3 center, outside;
        public float yaw;
    }
    public class AptAnomaly
    {
        public string name;
        public string fault;      // тип поломки: Течь / Сырость / Перекос / Засор / Замыкание / Заклинило
        public int needSlot;      // индекс слота хотбара с нужным инструментом
        public Vector3 pos;
        public bool found;
        public int stateIndex;
        public GameObject go;
    }
    readonly List<AptDoor> aptDoors = new List<AptDoor>();
    readonly List<AptAnomaly> anomalies = new List<AptAnomaly>();
    Transform aptRoot, aptExitHinge;
    Vector3 aptExitCenter, aptExitSpawn, aptReturnPos;
    float aptReturnYaw = 0f;
    bool inApartment = false;
    int aptFlat = 0;
    int orderFlat = 1, orderFloor = 0, orderSlot = 0, orderAnomalies = 2, foundAnomalies = 0;
    readonly List<int> orderQueue = new List<int>();
    bool allOrdersDone = false;
    Text taskText;

    // --- прогресс смены, «честная» квартира на заказ, ремонт ---
    const int OrderReward = 250;
    // новая игра начинается со стартовой суммы (если не загружено сохранение)
    int money = 1500, ordersDone = 0;
    float shiftTime = 0f;
    int orderSeed = 0;
    readonly bool[] orderAnomalyFound = new bool[2];
    readonly bool[] orderPickupTaken = new bool[16];
    int orderPickupCounter = 0;
    bool orderNpcGone = false;
    Text moneyText;
    float repairHoldT = 0f, repairTargetT = 0f;
    AptAnomaly repairTarget = null;
    float debugHoldEAt = -1f, debugHoldEUntil = -1f;
    int debugRepairSlot = -1;
    bool debugForceInfected = false;

    // --- поручения к заказу (доп. задания): мусор, счётчик, стояк ---
    const int ExtraReward = 100;
    int orderExtra = 0;                    // 0 — вынести мусор, 1 — показания счётчика, 2 — перекрыть стояк
    bool orderTaskDone = false;
    float extraHoldT = 0f, extraHoldTick = 0f;
    public class TrashBag { public Vector3 pos; public bool taken; public int stateIndex; public GameObject go; }
    readonly List<TrashBag> trashBags = new List<TrashBag>();
    readonly bool[] orderBagsTaken = new bool[2];
    int orderBagsDelivered = 0;
    bool carryingBag = false;
    Transform bagHandRoot;
    Vector3 meterPos = Vector3.zero;
    GameObject meterObj;
    readonly Transform[] podValveSpin = new Transform[PodFloors];
    readonly float[] podValveAngle = new float[PodFloors];
    static readonly Vector3 BinsPos = new Vector3(-18.45f, 0f, -18f);
    Text extraText;
    AudioClip clipDump;
    int debugForceExtra = -1;

    // --- VHS, нагрудная камера, тепловизор ---
    bool thermalOn = false;
    bool thermalGreen = false;
    Material mBodycam;
    RenderTexture sceneRT;
    GameObject bodycamPanel;
    RawImage bodycamImage;
    GameObject thermalPanel;
    RawImage thermalImage;
    Text thermalTimeText;
    RawImage vhsScan;
    float thermalStart = 0f;
    float autoQAt = -1f;
    float prevYaw = 0f, prevPitch = 0f;
    Vector3 prevBlurPos = Vector3.zero;

    // --- дневник, инструменты, скримеры, звук ---
    public class Pickup { public string name; public Vector3 pos; public bool taken; public GameObject go; public int stateIndex; public int letterIndex = -1; }
    readonly List<Pickup> pickups = new List<Pickup>();
    bool hasKnife = false, hasKey = false;
    readonly List<string> diary = new List<string>();
    GameObject diaryPanel;
    Text diaryText;
    bool diaryOpen = false;
    readonly System.Random liftRng = new System.Random(1337);
    public class TreeModel { public Mesh mesh; public Texture2D tex; }
    readonly List<TreeModel> modelTrees = new List<TreeModel>();
    Transform silhouette;
    float silhouetteUntil = 0f;
    Transform exit100Hinge; Quaternion exit100Closed, exit100Open; Vector3 exit100Center;
    bool endingShown = false;
    float endingAt = 0f;
    GameObject endingPanel;
    AudioSource sfxLoop, sfxOne, vhsAudio;
    AudioClip clipHum, clipVhs, clipStep, clipCreak, clipDing, clipScream, clipGrowl, clipRepair, clipWrong;
    float stepTimer = 0f, creakTimer = 8f;
    Vector3 prevSoundPos = Vector3.zero;

    // --- НПС (жильцы) и диалоги ---
    public class NpcInfo
    {
        public GameObject go; public Transform tr; public string name; public string[] lines; public bool infected; public bool gone;
        public int state = 0;       // 0 стоит, 1 преследует, 2 замах, 3 передышка
        public float stateT = 0f;
        public float stunT = 0f;
        public float lostT = 0f;    // сколько секунд не видит игрока (чтобы успокоиться)
        public Vector3 home;
        public int hits = 0;
        // тип заражённого: 0 обычный, 1 бегун, 2 крепыш, 3 озлобленный
        public int ztype = 0;
        public float zSpeed = 1.75f, zDmg = 20f, zVision = 7.5f;
        // --- риг для анимации ---
        public Transform rig, body, head, armL, armR, legL, legR;
        public Transform mouth;   // рот (куб) — масштабируется по Y при разговоре
        public Vector3 mouthScale0 = Vector3.one; // базовый масштаб рта
        public float walkPhase = 0f, animT = 0f, seed = 0f;
    }
    NpcInfo npc;
    GameObject dialogPanel; Text dialogName; Text dialogText;
    bool dialogOpen = false; int dialogMode = 0; int dialogIdx = 0; string[] dialogLines;
    Text endingText;

    // --- сознание, галлюцинации, обморок ---
    float hallucTimer = 0f;
    float hallucTextUntil = 0f;
    float mindPulse = 0f;
    float camRoll = 0f, blackoutRoll = 0f;
    float blackoutAt = -1f;
    bool blackoutActive = false;
    Text hallucText, mindHud;
    RawImage mindVignette;
    Image mindRed;
    GameObject blackoutPanel;
    CanvasGroup blackoutGroup;
    Text blackoutText;
    Transform hallucShadow;
    float hallucShadowUntil = 0f;
    AudioClip clipWhisper, clipFall;
    string hallucDebug = null;
    float hallucDebugAt = -1f;

    // --- дополнительная аудиосистема (CC0-звуки из Resources/Sounds) ---
    AudioSource ambSource, heartSource;
    AudioClip[] stepSnowClips, stepFloorClips, screamClips, growlClips, painClips,
        swingClips, hitClips, clankClips, repairClips, paperClips, ghostClips, doorCreakClips;
    AudioClip clipDoorOpen, clipDoorClose, clipDoorSlam, clipPodDoor, clipLiftDoor,
        clipSwitch, clipDripSnd, clipHeartSlow, clipHeartFast, clipAmbWind, clipAmbPod,
        clipCloth, clipWeird, clipTools, clipRattle, clipMech;
    System.Random sndRng;
    static readonly string[] SndStepSnow = { "Sounds/step_snow1", "Sounds/step_snow2" };
    static readonly string[] SndStepFloor = { "Sounds/step_floor1", "Sounds/step_floor2", "Sounds/step_floor3" };
    static readonly string[] SndScream = { "Sounds/scream1", "Sounds/scream2", "Sounds/scream3", "Sounds/scream4" };
    static readonly string[] SndGrowl = { "Sounds/growl1", "Sounds/growl2", "Sounds/growl3", "Sounds/growl4", "Sounds/growl5", "Sounds/growl6" };
    static readonly string[] SndPain = { "Sounds/pain1", "Sounds/pain2", "Sounds/pain3" };
    static readonly string[] SndSwing = { "Sounds/swing1", "Sounds/swing2", "Sounds/swing3" };
    static readonly string[] SndHit = { "Sounds/hit1", "Sounds/hit2", "Sounds/hit3" };
    static readonly string[] SndClank = { "Sounds/clank1", "Sounds/clank2", "Sounds/clank3" };
    static readonly string[] SndRepair = { "Sounds/ratchet1", "Sounds/ratchet2", "Sounds/rattle", "Sounds/mech1", "Sounds/mech2" };
    static readonly string[] SndPaper = { "Sounds/paper1", "Sounds/paper2" };
    static readonly string[] SndGhost = { "Sounds/ghost1", "Sounds/ghost2", "Sounds/weird1" };
    static readonly string[] SndDoorCreak = { "Sounds/door_creak" };
    float dripTimer = 6f, ambientTimer = 0f;

    // --- катсцена старта (машина → выход → багажник → карта → наезд камеры) ---
    static readonly Vector3 SpawnPos = new Vector3(0f, 0.15f, -12f);
    static readonly Vector3 IntroCarStop = new Vector3(-1.6f, 0f, -21.2f);
    const float IntroCarTravel = 16f;
    const float T_carEnd = 4.3f;
    const float T_doorOpenEnd = 4.85f;
    const float T_exitEnd = 6.0f;
    const float T_doorCloseEnd = 6.4f;
    const float T_fpEnd = 9.4f;
    const float T_walkEnd = 11.4f;
    const float T_trunkOpenEnd = 11.9f;
    const float T_takeEnd = 12.55f;
    const float T_trunkCloseEnd = 12.95f;
    const float T_fadeStart = 12.95f;
    const float T_black = 13.5f;
    const float T_mapIn = 13.7f;
    const float T_mapOut = 16.9f;
    const float T_mapEnd = 17.2f;
    const float T_dollyEnd = 19.7f;
    const float T_introTotal = 19.9f;
    bool introActive = false;
    bool introForce = false;
    float introT = 0f, introAtArg = -1f;
    int introVariant = 0; // в мультиплеере (Mirror) каждый игрок получает свой вариант анимации по номеру
    Camera introCam;
    PlayerModel introPm;
    Transform introCar, introCarBody, introDoorHinge, introTrunkHinge, introBagTrunk, introBagHand,
        introWheelFL, introWheelFR, introWheelRL, introWheelRR;
    Light introHeadL, introHeadR, introTrunkLight, introFillLight;
    CanvasGroup hudGroup;
    GameObject introMapGo, introSkipGo;
    float introSkipAt = -1f;
    RectTransform introMapRect, introMapMarker, introMapPulse;
    Text introMapHint;
    float introWheelAngle = 0f;
    static readonly Vector2[] IntroRoute = {
        new Vector2(-1.6f, -21.2f), new Vector2(-1.6f, -18.3f), new Vector2(-0.35f, -15.2f), new Vector2(0f, -12f)
    };

    // --- магазин на улице («Хозтовары») ---
    static readonly Vector3 ShopPos = new Vector3(7f, 0f, -31.2f);
    static readonly Vector3 ShopDoorPoint = new Vector3(7f, 1.2f, -28.2f);
    // Нож в магазине не продаётся: ножи выпадают только из кейса в меню (100 000 MCoin).
    static readonly int[] ShopSlots = { 5, 2, 3, 4, 8, 7, 6 };     // Лом, Ключ, Тряпка, Изолента, Трос, Вантуз, Аптечка
    static readonly int[] ShopPrices = { 420, 300, 60, 90, 200, 180, 250 };
    bool shopOpen = false;
    GameObject shopPanel;
    Text shopMoneyText, shopStatusText;
    Button[] shopBuyBtn = new Button[8];
    Text[] shopBuyTxt = new Text[8];
    bool debugShopOpen = false;
    int debugShopBuy = -1, debugMoneyVal = 0;

    // --- расширенные настройки (применение в сцене) и счётчик FPS ---
    int lastSettingsVersion = -1;
    float appliedRenderScale = -1f;
    Light moonLight;
    ParticleSystem snowPs;
    Material snowGroundMat;
    RawImage vhsVig;
    Volume postVol;
    Bloom fxBloom;
    ColorAdjustments fxCa;
    Vignette fxVig;
    float gDawn = 0f;
    Text fpsText;
    float fpsWinTime = 0f, fpsWorstDt = 0f, fpsSumDt = 0f, fpsCur = 0f, fpsAvg = 0f, fpsMin = 0f;
    int fpsWinFrames = 0, fpsSumFrames = 0;
    System.Collections.Generic.Dictionary<string, float> tuneOverrides = new System.Collections.Generic.Dictionary<string, float>();
    bool debugSettingsOpen = false;
    float debugSettingsScroll = 1f;
    bool gFxOn = true;
    float gMotionBlur = 1f, gVhsScan = 1f;
    Camera handCam;
    RenderTexture handRT;
    RawImage handImage;

    // --- хотбар 1–9, предметы в руке ---
    const int HotbarSlots = 10;
    static readonly string[] SlotNames = { "Фонарь", "Нож", "Ключ", "Тряпка", "Изолента", "Лом", "Аптечка", "Вантуз", "Трос", "Пистолет" };
    static string[] SlotLabels = { "ФОНАРЬ", "НОЖ", "КЛЮЧ", "ТРЯПКА", "ИЗОЛЕНТА", "ЛОМ", "АПТЕЧКА", "ВАНТУЗ", "ТРОС", "G22" };
    readonly bool[] slotOwned = new bool[HotbarSlots];
    readonly GameObject[] slotModels = new GameObject[HotbarSlots];
    int hbSlot = 0, shownSlot = -1, pendingSlot = -1;
    bool drawing = false, holstering = false;
    float drawT = 1f, holsterT = 0f, useT = -1f, useDur = 0.34f;
    float pendingHitAt = -1f; int pendingHitKind = 0; // 1 нож, 2 лом
    const float DrawDur = 0.9f;       // 54 кадра при 60 FPS — в диапазоне 45–60
    const float HolsterDur = 0.26f;
    Transform handRoot, itemHolder;
    Image[] hotbarBg = new Image[HotbarSlots];
    Image[] hotbarAccent = new Image[HotbarSlots];
    Text[] hotbarNum = new Text[HotbarSlots];
    Text[] hotbarLabel = new Text[HotbarSlots];
    float hbSwayX = 0f, hbSwayY = 0f, hbBobPhase = 0f, hbBobAmt = 0f, hbPrevYaw = 0f, hbPrevPitch = 0f;
    // покачивание камеры bodycam
    float cbBobPhase = 0f, cbBobAmt = 0f, cbTilt = 0f, cbPrevPosYaw = 0f, cbPrevPosPitch = 0f, cbPrevPosX = 0f, cbPrevPosZ = 0f, cbShake = 0f;
    Mesh hbTorus;
    Material imSteel, imDarkSteel, imWood, imRubber, imCloth, imTape, imWhite, imRed, imSkin, imSleeve, imCuff, imLens, imCore, imBlack;
    AudioClip clipTap;
    int debugSlot = -1, autoSlotIdx = -1;
    string slotKnifeKey = "";
    // G22: магазин, перезарядка, осечки, отдача
    int pistolAmmo = 15, pistolMag = 15;
    bool pistolChambered = true, pistolReloading = false, pistolAiming = false;
    float pistolReloadEndAt = 0f, pistolMisfireAt = -1f, pistolRecoil = 0f, pistolFireCd = 0f;
    float pistolShotFlasht = 0f, pistolMuzzleX = 0f;
    Light pistolMuzzleLight = null;
    // ящик GUNFIRE за башней
    bool boxOpened = false;
    bool whoGoneByGun = false;
    Transform boxRoot = null;
    Vector3 boxWorldPos = Vector3.zero;
    bool gunfireCrateBuilt = false;
    readonly bool[] lettersFound = new bool[7];
    const string GunfireCode = "GUNFIRE";
    bool debugItems = false, debugFlash = false;
    float autoSlotAt = -1f;
    static readonly Vector3 HandRestPos = new Vector3(0.27f, -0.24f, 0.50f);
    static readonly Vector3 HandRestEuler = new Vector3(0f, -14f, -6f);
    // поза предмета в руке (относительно кисти) и как он лежит на полу
    static readonly Vector3[] SlotHandPos = {
        new Vector3(0f, 0f, 0f), new Vector3(0f, -0.02f, 0f), new Vector3(0f, -0.01f, 0f),
        new Vector3(0f, 0.02f, 0.04f), new Vector3(0.005f, 0f, 0.06f), new Vector3(0f, -0.08f, 0f),
        new Vector3(0f, 0.03f, 0.085f), new Vector3(0f, -0.02f, 0f), new Vector3(0.005f, -0.07f, 0.03f),
        new Vector3(0f, 0f, 0.02f)
    };
    static readonly Vector3[] SlotHandEuler = {
        new Vector3(84f, 0f, 0f), new Vector3(-10f, -8f, 6f), new Vector3(-14f, -8f, 8f),
        new Vector3(6f, 18f, 4f), new Vector3(-20f, 22f, 8f), new Vector3(-16f, -10f, 5f),
        new Vector3(-10f, 194f, -6f), new Vector3(-14f, -10f, 4f), new Vector3(-12f, 26f, 8f),
        new Vector3(-16f, -4f, 6f)
    };
    static readonly Vector3[] SlotGroundPos = {
        new Vector3(0f, 0.035f, -0.12f), new Vector3(0f, 0.02f, 0f), new Vector3(-0.10f, 0.02f, 0f),
        new Vector3(0f, 0.035f, 0f), new Vector3(0f, 0.02f, 0f), new Vector3(-0.13f, 0.016f, 0f),
        new Vector3(0f, 0.006f, 0.025f), new Vector3(-0.02f, 0.05f, 0f), new Vector3(0f, 0.014f, 0f),
        new Vector3(0f, 0.05f, 0f)
    };
    static readonly Vector3[] SlotGroundEuler = {
        new Vector3(90f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, -90f),
        new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, -90f),
        new Vector3(-90f, 0f, 12f), new Vector3(0f, 0f, -90f), new Vector3(90f, 0f, 0f),
        new Vector3(-90f, 0f, 0f)
    };

    const string HINT = "WASD — идти · Shift — бег · F — фонарь · E — действие / удерживай — ремонт · 1–9 — предметы в руку · ЛКМ — применить · Q — тепловизор · J — подсказки / палитра · T — дневник · F3 — FPS · Esc — меню";

    // Выбранный нож: из сохранения (если грузим сейв), иначе из инвентаря меню; -knife <key> переопределяет (отладка).
    void ResolveKnifeArg()
    {
        if (GameState.PendingSave != null && !string.IsNullOrEmpty(GameState.PendingSave.knife))
            GameState.SelectedKnife = GameState.PendingSave.knife;
        foreach (var a in Environment.GetCommandLineArgs())
        {
            if (a.StartsWith("-knife=")) GameState.SelectedKnife = a.Substring(7);
        }
    }
    void Start()
    {
        Debug.Log("[ARGS] " + string.Join("|", Environment.GetCommandLineArgs()));
        ResolveKnifeArg();
        Time.timeScale = 1f;
        GameSettings.ApplyAll();
        LoadMaterials();
        LoadTreeModels();
        SetupEnvironment();
        BuildWorld();
        SpawnPlayer();
        BuildUi();
        InitHotbar();
        InitOrders();
        AddDiary("Начало смены. Заказ: кв. " + orderFlat);
        if (GameState.LobbyLaunchMembers != null && GameState.LobbyLaunchMembers.Count > 0)
        {
            Debug.Log("[LOBBY] launch members=" + GameState.LobbyLaunchMembers.Count + " names=" + string.Join(",", GameState.LobbyLaunchMembers));
            AddDiary("Лобби запущено: " + string.Join(", ", GameState.LobbyLaunchMembers));
            Toast("Лобби запущено · " + GameState.LobbyLaunchMembers.Count + " / 5 · " + string.Join(", ", GameState.LobbyLaunchMembers));
        }
        SetupBodycam();
        SetupPostFx();
        InitAudio();
        lastSettingsVersion = GameSettings.Version;
        ApplySceneSettings();
        StaticBatchingUtility.Combine(worldRoot.gameObject);

        var aargs = Environment.GetCommandLineArgs();
        if (GameState.PendingSave == null && Array.IndexOf(aargs, "-load") >= 0)
        {
            var latest = SaveSystem.Latest();
            if (latest != null) GameState.PendingSave = latest;
        }
        if (GameState.PendingSave != null) ApplySave(GameState.PendingSave);
        // отладочные аргументы для скриншотов: -pod (внутри подъезда), -pos x,z,yaw
        for (int i = 0; i < aargs.Length; i++)
        {
            if (aargs[i] == "-pod")
            {
                inPod = true;
                playerGo.transform.position = PodOrigin + new Vector3(0f, 0.1f, 2.0f);
                playerGo.transform.rotation = Quaternion.identity;
            }
            if (aargs[i] == "-pod2")
            {
                inPod = true;
                playerGo.transform.position = PodOrigin + new Vector3(0f, PodF2Y + 0.1f, 2.0f);
                playerGo.transform.rotation = Quaternion.identity;
            }
            if (aargs[i] == "-lift")
            {
                liftState = 2;
                liftDoorT = 1f;
                liftOpenTimer = 0f;
                ApplyLiftDoors();
            }
            if (aargs[i] == "-pos" && i + 1 < aargs.Length)
            {
                var parts = aargs[i + 1].Split(',');
                if (parts.Length >= 3)
                {
                    float px = float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
                    float pz = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    float pyaw = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                    float py = 0.12f;
                    if (parts.Length >= 4) py = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                    playerGo.transform.position = new Vector3(px, py, pz);
                    playerGo.transform.rotation = Quaternion.Euler(0f, pyaw, 0f);
                }
            }
            if (aargs[i] == "-autoE" && i + 1 < aargs.Length)
            {
                float ed;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out ed))
                    autoEAt = Time.unscaledTime + ed;
            }
            if (aargs[i] == "-autoJ" && i + 1 < aargs.Length)
            {
                float jd;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out jd))
                    autoJAt = Time.unscaledTime + jd;
            }
            if (aargs[i] == "-autoQ" && i + 1 < aargs.Length)
            {
                float qd;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out qd))
                    autoQAt = Time.unscaledTime + qd;
            }
            if (aargs[i] == "-order" && i + 1 < aargs.Length)
            {
                int of;
                if (int.TryParse(aargs[i + 1], out of)) DebugSetOrder(Mathf.Clamp(of, 1, PodFloors * 3));
            }
            if (aargs[i] == "-mind" && i + 1 < aargs.Length)
            {
                float mf;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out mf))
                    consciousness = Mathf.Clamp(mf, 0f, 100f);
            }
            if (aargs[i] == "-autoBlackout" && i + 1 < aargs.Length)
            {
                float bd;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out bd))
                    blackoutAt = Time.unscaledTime + bd;
            }
            if (aargs[i] == "-halluc" && i + 1 < aargs.Length) hallucDebug = aargs[i + 1];
            if (aargs[i] == "-testInfected") debugForceInfected = true;
            if (aargs[i] == "-extra" && i + 1 < aargs.Length)
            {
                int ex;
                if (int.TryParse(aargs[i + 1], out ex)) debugForceExtra = Mathf.Clamp(ex, 0, 2);
            }
            if (aargs[i] == "-items") debugItems = true;
            if (aargs[i] == "-fl") debugFlash = true;
            if (aargs[i] == "-hb" && i + 1 < aargs.Length)
            {
                int hs;
                if (int.TryParse(aargs[i + 1], out hs)) debugSlot = Mathf.Clamp(hs - 1, 0, HotbarSlots - 1);
            }
            if (aargs[i] == "-autoSlot" && i + 1 < aargs.Length)
            {
                var sp = aargs[i + 1].Split(':');
                if (sp.Length == 2)
                {
                    float st; int sn;
                    if (float.TryParse(sp[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out st) &&
                        int.TryParse(sp[1], out sn))
                    {
                        autoSlotAt = Time.unscaledTime + st;
                        autoSlotIdx = Mathf.Clamp(sn - 1, 0, HotbarSlots - 1);
                    }
                }
            }
            if (aargs[i] == "-screenshot") testMode = true;
            if (aargs[i] == "-intro") introForce = true;
            if (aargs[i] == "-set" && i + 1 < aargs.Length)
            {
                var kv = aargs[i + 1].Split('=');
                if (kv.Length == 2)
                {
                    float tv;
                    if (float.TryParse(kv[1], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out tv)) tuneOverrides[kv[0]] = tv;
                }
            }
            if (aargs[i] == "-settingsUi") debugSettingsOpen = true;
            if (aargs[i] == "-settingsScroll" && i + 1 < aargs.Length)
            {
                float sc;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out sc)) debugSettingsScroll = Mathf.Clamp01(sc);
            }
            if (aargs[i] == "-money" && i + 1 < aargs.Length)
            {
                int mv; if (int.TryParse(aargs[i + 1], out mv)) debugMoneyVal = mv;
            }
            if (aargs[i] == "-shopUi") debugShopOpen = true;
            if (aargs[i] == "-shopBuy" && i + 1 < aargs.Length)
            {
                int sb; if (int.TryParse(aargs[i + 1], out sb)) { debugShopBuy = Mathf.Clamp(sb, 0, ShopSlots.Length - 1); debugShopOpen = true; }
            }
            if (aargs[i] == "-autoSkip" && i + 1 < aargs.Length)
            {
                float sv;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out sv)) introSkipAt = Time.unscaledTime + sv;
            }
            if (aargs[i] == "-introAt" && i + 1 < aargs.Length)
            {
                float iv;
                if (float.TryParse(aargs[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out iv)) introAtArg = iv;
            }
        }
        if (tuneOverrides.Count > 0) lastSettingsVersion = -1;
        if (orderFlat < 1) orderFlat = 1;
        if (debugForceExtra >= 0)
        {
            orderExtra = debugForceExtra;
            orderTaskDone = false;
            orderBagsDelivered = 0;
            UpdateOrderText();
        }
        if (Array.IndexOf(aargs, "-apt") >= 0)
        {
            inApartment = true; inPod = false;
            BuildApartment(orderFlat);
            TeleportPlayer(aptExitSpawn, 33f);
            for (int i = 0; i < aargs.Length - 1; i++)
            {
                if (aargs[i] != "-pos") continue;
                var parts = aargs[i + 1].Split(',');
                if (parts.Length >= 3)
                {
                    float px = float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
                    float pz = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    float pyaw = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                    float py = parts.Length >= 4 ? float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture) : 0.12f;
                    TeleportPlayer(new Vector3(px, py, pz), pyaw);
                }
            }
        }
        if (Array.IndexOf(aargs, "-testRepair") >= 0 && inApartment && anomalies.Count > 0)
        {
            AptAnomaly an0 = anomalies[0];
            for (int ai = 1; ai < anomalies.Count; ai++)
                if (new Vector2(anomalies[ai].pos.x - aptExitCenter.x, anomalies[ai].pos.z - aptExitCenter.z).magnitude >
                    new Vector2(an0.pos.x - aptExitCenter.x, an0.pos.z - aptExitCenter.z).magnitude) an0 = anomalies[ai];
            Vector3 lp = an0.pos - AptOrigin;
            float px = Mathf.Clamp(lp.x, -3.3f, 3.3f);
            float pz = Mathf.Clamp(lp.z - 1.5f, 1.1f, 10.2f);
            Vector3 stand = AptOrigin + new Vector3(px, 0.1f, pz);
            Vector3 to = new Vector3(an0.pos.x - stand.x, 0f, an0.pos.z - stand.z);
            float yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
            float dy = (an0.pos.y > 1.5f ? an0.pos.y - 0.2f : an0.pos.y + 0.5f) - (stand.y + 1.72f);
            float pitch = -Mathf.Atan2(dy, Mathf.Max(0.5f, to.magnitude)) * Mathf.Rad2Deg;
            TeleportPlayer(stand, yaw);
            pc.SetPitch(pitch);
            debugRepairSlot = an0.needSlot;
            debugHoldEAt = Time.unscaledTime + 1.4f;
            debugHoldEUntil = Time.unscaledTime + 6.5f;
        }
        if (debugForceInfected && inApartment && npc != null && npc.go != null && !npc.gone)
        {
            Vector3 npcPos = npc.go.transform.position;
            Vector3 stand = npcPos + new Vector3(0f, 0.1f, -2.3f);
            stand.x = Mathf.Clamp(stand.x, AptOrigin.x - 3.2f, AptOrigin.x + 3.2f);
            stand.z = Mathf.Clamp(stand.z, AptOrigin.z + 1.2f, AptOrigin.z + 9.6f);
            Vector3 to = npcPos - stand; to.y = 0f;
            float yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
            TeleportPlayer(stand, yaw);
            pc.SetPitch(-4f);
        }
        if (hallucDebug != null) hallucDebugAt = Time.unscaledTime + 1.5f;
        if (debugItems)
        {
            for (int i = 0; i < HotbarSlots; i++) slotOwned[i] = true;
            hasKnife = true; hasKey = true;
        }
        if (debugSlot >= 0 && slotOwned[debugSlot])
        {
            hbSlot = debugSlot;
            ShowSlotInstant(debugSlot);
        }
        if (debugRepairSlot >= 0 && debugRepairSlot < HotbarSlots)
        {
            slotOwned[debugRepairSlot] = true;
            hasKnife = slotOwned[1]; hasKey = slotOwned[2];
            hbSlot = debugRepairSlot;
            ShowSlotInstant(debugRepairSlot);
        }
        // бонусные рубли из промокодов (если на момент активации сохранений не было)
        if (GameState.PendingSave == null && Account.Data.bonusRubles > 0)
        {
            int promoBonus = Account.Data.bonusRubles;
            money += promoBonus;
            Account.Data.bonusRubles = 0;
            Account.Save();
            Toast("Промокоды: +" + promoBonus.ToString("N0") + " ₽");
            AddDiary("Бонус по промокодам: +" + promoBonus.ToString("N0") + " ₽");
            Debug.Log("[PROMO] bonus applied rub=" + promoBonus + " money=" + money);
        }
        RefreshHotbar();
        UpdateMoneyHud();
        if (debugFlash && pc.flashlight != null) pc.flashlight.enabled = true;
        if (debugMoneyVal > 0) money = debugMoneyVal;
        if (testMode) pc.frozen = true;
        ApplyFog();
        if (locText != null) locText.text = inApartment
            ? ("посёлок Вычегодский · кв. " + aptFlat)
            : (inPod ? "посёлок Вычегодский · подъезд · " + (PodPlayerFloor(playerGo.transform.position) + 1) + " этаж" : "посёлок Вычегодский · двор");
        if (Array.IndexOf(aargs, "-green") >= 0) { thermalGreen = true; if (mThermal != null) mThermal.SetFloat("_Palette", 1f); }
        if (Array.IndexOf(aargs, "-thermal") >= 0) ToggleThermal();
        if (Array.IndexOf(aargs, "-diary") >= 0) ToggleDiary();
        if (Array.IndexOf(aargs, "-dlg") >= 0)
        {
            dialogMode = 0; dialogIdx = 0;
            dialogLines = new[] { "Сантехник? У меня кран сам по себе на потолке висит.", "Тише, соседи наверху опять стучат." };
            dialogOpen = true;
            if (dialogPanel != null) dialogPanel.SetActive(true);
            if (dialogName != null) dialogName.text = "Жилец · кв. " + orderFlat;
            if (dialogText != null) dialogText.text = dialogLines[0];
        }
        var fader = ScreenFade.Ensure();
        bool loaderOn = LoadingScreen.Active; // сцену прикрывает загрузочный экран (шестерня с ножом и фонариком)
        bool runIntro = introForce || (GameSettings.ShowCutscene && !GameState.SkipIntro && GameState.PendingSave == null && !testMode && !inApartment && !inPod && Array.IndexOf(aargs, "-load") < 0);
        if (!runIntro)
        {
            if (loaderOn) fader.SetAlpha(0f); // загрузочный экран сам плавно растворится в игру
            else { fader.SetAlpha(1f); fader.FadeIn(0.8f); }
        }
        if (Array.IndexOf(aargs, "-testSave") >= 0) StartCoroutine(TestSaveRoutine());
        if (Array.IndexOf(aargs, "-testFinish") >= 0) StartCoroutine(TestRepairAllRoutine());
        if (Array.IndexOf(aargs, "-testExtra") >= 0) StartCoroutine(TestExtraRoutine());
        if (Array.IndexOf(aargs, "-testMelee") >= 0) StartCoroutine(TestMeleeRoutine());
        CheckScreenshotArg();
        if (debugShopOpen || debugShopBuy >= 0) StartCoroutine(TestShopRoutine(debugShopBuy));
        if (debugSettingsOpen) StartCoroutine(TestSettingsUiRoutine(debugSettingsScroll));
        if (runIntro)
        {
            fader.SetAlpha(0f);
            StartIntro(introAtArg >= 0f ? introAtArg : 0f);
        }
    }

    // --- автономный режим трейлера: -trailer <dir> ---
    // Камера 3-го лица позади героя, реальная ходьба по сценарию, покадровый PNG-захват.
    bool trOn = false;
    float trT = 0f, trNext = 0f;
    int trFrm = 0;
    string trDir = "";
    GameObject trShotter = null;

    void Update()
    {
        KnifeModels.Tick(Time.unscaledTime);
        if (trOn)
        {
            TrailerTick();
            return;
        }
        if (lastSettingsVersion != GameSettings.Version)
        {
            lastSettingsVersion = GameSettings.Version;
            ApplySceneSettings();
        }
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
        {
            GameSettings.FpsShow = !GameSettings.FpsShow;
            Toast(GameSettings.FpsShow ? "Счётчик FPS включён (F3)" : "Счётчик FPS выключен (F3)");
        }
        UpdateFps(Time.unscaledDeltaTime);
        if (introActive)
        {
            bool skipNow = Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
            if (introSkipAt >= 0f && Time.unscaledTime >= introSkipAt) { introSkipAt = -1f; skipNow = true; }
            if (skipNow) { FinishIntro(); return; }
            float idt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            introT += idt;
            ApplyIntro(introT);
            UpdateSound(idt);
            if (introT >= T_introTotal) FinishIntro();
            return;
        }
        if (shopOpen)
        {
            var skb = Keyboard.current;
            if (skb != null && (skb.escapeKey.wasPressedThisFrame || skb.eKey.wasPressedThisFrame)) CloseShop();
            return;
        }
        if (!paused) shiftTime += Time.deltaTime;
        if (toastText != null)
        {
            bool show = Time.unscaledTime < toastUntil;
            toastText.text = show ? toastText.text : "";
        }
        if (podLamp != null)
        {
            float n = Mathf.PerlinNoise(Time.unscaledTime * 7f, 0.3f);
            podLamp.intensity = 2.6f * (0.8f + n * 0.35f);
        }
        if (podLamp2 != null)
        {
            float n2 = Mathf.PerlinNoise(Time.unscaledTime * 5f, 7.3f);
            podLamp2.intensity = 2.4f * (0.82f + n2 * 0.32f);
        }
        UpdateLift(Time.deltaTime);
        UpdateMind();
        UpdateValveAnim(Time.deltaTime);
        UpdateHotbar();
        bool pressJ = Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
        if (autoJAt >= 0f && Time.unscaledTime >= autoJAt)
        {
            pressJ = true;
            autoJAt = -1f;
        }
        if (pressJ)
        {
            if (thermalOn)
            {
                thermalGreen = !thermalGreen;
                if (mThermal != null) mThermal.SetFloat("_Palette", thermalGreen ? 1f : 0f);
                Toast(thermalGreen ? "Тепловизор: зелёный режим" : "Тепловизор: обычный режим");
            }
            else
            {
                hintsVisible = !hintsVisible;
                if (hintText != null) hintText.gameObject.SetActive(hintsVisible);
                GameSettings.ShowHints = hintsVisible;
                Toast(hintsVisible ? "Подсказки включены" : "Подсказки скрыты (J — вернуть)");
            }
        }
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) ToggleDiary();
        if (diaryOpen && diaryText != null) diaryText.text = DiaryContent();
        UpdateBodycam();
        UpdateSound(Time.deltaTime);
        if (silhouette != null && silhouette.gameObject.activeSelf && Time.unscaledTime > silhouetteUntil)
            silhouette.gameObject.SetActive(false);
        if (endingShown && Time.unscaledTime > endingAt + 1.2f && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            endingShown = false;
            ScreenFade.Ensure().SetAlpha(1f);
            SceneManager.LoadScene("MainMenu");
        }
        bool pressQ = Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
        if (autoQAt >= 0f && Time.unscaledTime >= autoQAt)
        {
            pressQ = true;
            autoQAt = -1f;
        }
        if (pressQ) ToggleThermal();
        if (thermalOn && thermalTimeText != null)
            thermalTimeText.text = "● REC   " + FormatTime(Time.unscaledTime - thermalStart);
        if (vhsScan != null)
        {
            float fa = (0.12f + 0.04f * Mathf.PerlinNoise(Time.unscaledTime * 9f, 1.7f)) * gVhsScan * (gFxOn ? 1f : 0f);
            vhsScan.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fa));
        }
        if (inApartment && locText != null && playerGo != null)
        {
            string lta = "посёлок Вычегодский · кв. " + aptFlat;
            if (locText.text != lta) locText.text = lta;
        }
        if (inPod && locText != null && playerGo != null)
        {
            string lt = "посёлок Вычегодский · подъезд · " + (PodPlayerFloor(playerGo.transform.position) + 1) + " этаж";
            if (locText.text != lt) locText.text = lt;
        }
        if (dialogOpen)
        {
            var dkb = Keyboard.current;
            if (dkb != null)
            {
                if (dialogMode == 1)
                {
                    if (dkb.digit1Key.wasPressedThisFrame) { CloseDialog(); StartCoroutine(EndingRoutine(1)); }
                    else if (dkb.digit2Key.wasPressedThisFrame) { CloseDialog(); StartCoroutine(EndingRoutine(2)); }
                    else if (dkb.digit3Key.wasPressedThisFrame) { CloseDialog(); StartCoroutine(EndingRoutine(3)); }
                }
                else
                {
                    if (dkb.eKey.wasPressedThisFrame || dkb.enterKey.wasPressedThisFrame || dkb.spaceKey.wasPressedThisFrame) AdvanceDialog();
                    if (dkb.escapeKey.wasPressedThisFrame) CloseDialog();
                }
            }
        }
        if (npc != null && !npc.gone && npc.go != null && npc.go.activeSelf && playerGo != null)
        {
            if (npc.infected)
            {
                if (inApartment) UpdateInfectedNpc(Time.deltaTime);
            }
            else
            {
                Vector3 toP = playerGo.transform.position - npc.go.transform.position; toP.y = 0f;
                if (toP.magnitude < 5f && toP.sqrMagnitude > 0.05f)
                    npc.go.transform.rotation = Quaternion.Slerp(npc.go.transform.rotation, Quaternion.LookRotation(toP.normalized, Vector3.up), Time.deltaTime * 2.5f);
            }
            if (inApartment) UpdateNpcVisual(npc, Time.deltaTime);
        }
        if (!dialogOpen && !blackoutActive && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel.activeSelf)
            {
                settingsPanel.SetActive(false);
                pausePanel.SetActive(true);
            }
            else
            {
                TogglePause();
            }
        }
        else
        {
            UpdateInteract();
        }
    }

    void Toast(string s)
    {
        if (toastText == null) return;
        toastText.text = s;
        toastUntil = Time.unscaledTime + 2.5f;
    }

    // --- материалы, окружение ------------------------------------------------

    void LoadMaterials()
    {
        mSnow = Resources.Load<Material>("Materials/snow_ground");
        mAsphalt = Resources.Load<Material>("Materials/asphalt_snow");
        mPanel = Resources.Load<Material>("Materials/panel_wall");
        mBrick = Resources.Load<Material>("Materials/brick");
        mConcrete = Resources.Load<Material>("Materials/concrete");
        mRust = Resources.Load<Material>("Materials/metal_rust");
        mDoor = Resources.Load<Material>("Materials/door");
        mRoof = Resources.Load<Material>("Materials/roof");
        mBark = Resources.Load<Material>("Materials/bark");
        mFir = Resources.Load<Material>("Materials/fir");
        mWinLit = Resources.Load<Material>("Materials/window_lit");
        mWinDark = Resources.Load<Material>("Materials/window_dark");
        mPaper = Resources.Load<Material>("Materials/paper");
        mPodFloor = Resources.Load<Material>("Materials/pod_floor");
        mPodCeil = Resources.Load<Material>("Materials/pod_ceiling");
        mSky = Resources.Load<Material>("Materials/night_sky");
        mBlack = Resources.Load<Material>("Materials/void_black");
        mCobweb = Resources.Load<Material>("Materials/cobweb");
        mThermal = Resources.Load<Material>("Materials/thermal_vhs");
        mAptWall = Resources.Load<Material>("Materials/apt_wall");
        mAptWall2 = Resources.Load<Material>("Materials/apt_wall2");
        mBodycam = Resources.Load<Material>("Materials/bodycam_blur");
        if (mBlack == null) mBlack = mConcrete;
        if (mCobweb == null) mCobweb = mConcrete;
        if (mAptWall == null) mAptWall = mPanel;
        if (mAptWall2 == null) mAptWall2 = mAptWall;
    }

    // Ночное небо: skybox со звёздами и луной, тёмный туман, холодный лунный свет.
    static readonly Vector3 MoonDir = new Vector3(0.55f, 0.5f, -0.67f).normalized;

    void SetupEnvironment()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.009f;
        RenderSettings.fogColor = new Color(0.045f, 0.07f, 0.13f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.21f, 0.31f);
        if (mSky != null) RenderSettings.skybox = mSky;

        var lgo = new GameObject("Moon");
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(0.62f, 0.72f, 1.0f);
        l.intensity = 0.42f;
        l.shadows = LightShadows.Soft;
        lgo.transform.rotation = Quaternion.LookRotation(-MoonDir);
        moonLight = l;
    }

    // --- мир -----------------------------------------------------------------

    void BuildWorld()
    {
        worldRoot = new GameObject("World").transform;
        dynamicRoot = new GameObject("Dynamic").transform;

        // Земля (снег)
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "SnowGround";
        ground.transform.SetParent(worldRoot, false);
        ground.transform.localScale = new Vector3(80f, 1f, 80f); // 800x800 м
        var gm = new Material(mSnow);
        gm.SetTextureScale("_BaseMap", new Vector2(70f, 70f));
        snowGroundMat = gm;
        ground.GetComponent<Renderer>().material = gm;

        // Дорога и дорожки
        AddPlane("Road", new Vector3(0f, 0.02f, -22f), 90f, 9f, mAsphalt, new Vector2(16f, 2f));
        AddPlane("PathW", new Vector3(-13f, 0.025f, -7f), 3f, 20f, mAsphalt, new Vector2(2f, 6f));
        AddPlane("PathE", new Vector3(13f, 0.025f, -7f), 3f, 20f, mAsphalt, new Vector2(2f, 6f));
        AddPlane("PathN", new Vector3(0f, 0.025f, 10f), 26f, 3f, mAsphalt, new Vector2(5f, 2f));

        // Пятиэтажки по периметру двора
        AddHouse("HouseWest", new Vector3(-23f, 0f, 3f), 90f, 26f, 12f, 5, 0.30f);
        AddHouse("HouseEast", new Vector3(23f, 0f, 3f), -90f, 26f, 12f, 5, 0.30f);
        AddHouse("HouseNorth", new Vector3(0f, 0f, 26f), 180f, 28f, 12f, 5, 0.25f);

        // Дом, уходящий в небо (33 этажа)
        AddTower(new Vector3(0f, 0f, 64f));

        // Ящик GUNFIRE за башней — открывается паролем из собранных букв
        BuildGunfireCrate();

        // Деревья
        AddFir(new Vector3(-8f, 0f, -12f), 1.1f);
        AddFir(new Vector3(-11f, 0f, 14f), 1.3f);
        AddFir(new Vector3(10f, 0f, 16f), 1.0f);
        AddFir(new Vector3(15f, 0f, -14f), 1.2f);
        AddFir(new Vector3(-16f, 0f, -16f), 0.9f);
        AddBirch(new Vector3(8f, 0f, -16f));
        AddBirch(new Vector3(-2f, 0f, 19f));
        AddBirch(new Vector3(17f, 0f, 6f));

        // Побольше зимних ёлок по двору и за его пределами (процедурные, со снегом).
        // FBX-модели из «3D MODELS» (TreesBushLOW) — билборд-карточки, в URP дают тёмные плиты, поэтому пока отключены.
        var treeRng = new System.Random(31337);
        int firs = 0, ftry = 0;
        while (firs < 28 && ftry < 500)
        {
            ftry++;
            float ang = (float)(treeRng.NextDouble() * Math.PI * 2.0);
            float rad = 16f + (float)treeRng.NextDouble() * 30f;
            float tx = Mathf.Cos(ang) * rad, tz = Mathf.Sin(ang) * rad;
            if (!TreeSpotFree(tx, tz)) continue;
            AddFir(new Vector3(tx, 0f, tz), 0.8f + (float)treeRng.NextDouble() * 0.8f);
            firs++;
        }

        // Сугробы
        AddSnowPile(new Vector3(-18f, 0f, -14f), 6f, 1.2f, 4f);
        AddSnowPile(new Vector3(18f, 0f, -11f), 5f, 1.0f, 3.5f);
        AddSnowPile(new Vector3(-4f, 0f, 22f), 7f, 1.4f, 3.5f);
        AddSnowPile(new Vector3(12f, 0f, 20f), 5f, 1.1f, 3f);

        // Фонари
        AddLamp(new Vector3(-11f, 0f, -13f));
        AddLamp(new Vector3(11f, 0f, -13f));
        AddLamp(new Vector3(-11f, 0f, 12f));
        AddLamp(new Vector3(11f, 0f, 12f));

        // Дорожные знаки (модели)
        SpawnModel("Models/Dvor/road_sign", worldRoot, new Vector3(5.5f, 0f, -17.4f), 0f);
        SpawnModel("Models/Dvor/road_sign", worldRoot, new Vector3(-5.5f, 0f, -17.4f), 0f);

        // Мусор, скамейки, баки
        AddTrash();
        AddBench(new Vector3(-9f, 0f, -18f), 15f);
        AddBench(new Vector3(9f, 0f, -18f), -15f);
        AddBins(new Vector3(-19f, 0f, -18f));

        // Дополнительные объекты двора (расширение мира)
        BuildYardExtras();

        // Снегопад
        AddSnowfall();

        // Магазин на улице (через дорогу от двора)
        BuildShop();

        // Интерьер подъезда (отдельная зона далеко от двора)
        BuildPod();
    }

    // --- расширение двора: дальние дома, забор, площадка, доп. фонари и сугробы ---
    void BuildYardExtras()
    {
        // Дальние пятиэтажки за дорогой (силуэты)
        AddHouse("HouseFarW", new Vector3(-30f, 0f, -34f), 0f, 26f, 12f, 5, 0.15f);
        AddHouse("HouseFarE", new Vector3(22f, 0f, -34f), 0f, 26f, 12f, 5, 0.15f);
        AddHouse("HouseFar2", new Vector3(-4f, 0f, -46f), 180f, 30f, 12f, 5, 0.12f);

        // Забор вдоль южной стороны дороги (столбы + перекладина)
        for (int i = -8; i <= 8; i++)
        {
            float x = i * 4.5f;
            if (Mathf.Abs(x) < 5f) continue;   // проезд через дорогу
            BoxR(worldRoot, new Vector3(x, 0.55f, -28f), new Vector3(0.12f, 1.1f, 0.12f), Vector3.zero, mRust, true);
        }
        BoxR(worldRoot, new Vector3(-27f, 0.85f, -28f), new Vector3(34f, 0.06f, 0.06f), Vector3.zero, mRust, false);
        BoxR(worldRoot, new Vector3(27f, 0.85f, -28f), new Vector3(34f, 0.06f, 0.06f), Vector3.zero, mRust, false);
        BoxR(worldRoot, new Vector3(-27f, 0.45f, -28f), new Vector3(34f, 0.06f, 0.06f), Vector3.zero, mRust, false);
        BoxR(worldRoot, new Vector3(27f, 0.45f, -28f), new Vector3(34f, 0.06f, 0.06f), Vector3.zero, mRust, false);

        // Детская площадка: песочница и качели
        BoxR(worldRoot, new Vector3(-6f, 0.16f, 6f), new Vector3(2.4f, 0.32f, 2.4f), Vector3.zero, mDoor, true);
        BoxR(worldRoot, new Vector3(-6f, 0.34f, 6f), new Vector3(2.0f, 0.06f, 2.0f), Vector3.zero, mSnow, false);
        BoxR(worldRoot, new Vector3(6f, 1.1f, 6f), new Vector3(0.12f, 2.2f, 0.12f), Vector3.zero, mRust, true);
        BoxR(worldRoot, new Vector3(9.4f, 1.1f, 6f), new Vector3(0.12f, 2.2f, 0.12f), Vector3.zero, mRust, true);
        BoxR(worldRoot, new Vector3(7.7f, 2.15f, 6f), new Vector3(3.6f, 0.10f, 0.10f), Vector3.zero, mRust, false);

        // Доп. сугробы и фонари
        AddSnowPile(new Vector3(-10f, 0f, 24f), 5f, 1.0f, 3f);
        AddSnowPile(new Vector3(20f, 0f, 8f), 4f, 0.9f, 3f);
        AddSnowPile(new Vector3(-20f, 0f, 8f), 4f, 0.9f, 3f);
        AddLamp(new Vector3(-16f, 0f, -20f));
        AddLamp(new Vector3(16f, 0f, -20f));
        AddLamp(new Vector3(0f, 0f, 22f));

        // Доп. скамейки
        AddBench(new Vector3(-16f, 0f, -10f), 90f);
        AddBench(new Vector3(16f, 0f, -10f), -90f);
    }

    void AddPlane(string name, Vector3 pos, float width, float depth, Material baseMat, Vector2 tiling)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(worldRoot, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(width, depth, 1f);
        var m = new Material(baseMat);
        m.SetTextureScale("_BaseMap", tiling);
        go.GetComponent<Renderer>().material = m;
        var c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
    }

    GameObject Cube(Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
        return go;
    }

    // --- 3D-модели из Resources/Models (Blender FBX, материалы ремапнуты в SantehnikBuilder) ---
    GameObject SpawnModel(string resPath, Transform parent, Vector3 localPos, float yawDeg = 0f, float scale = 1f)
    {
        return SpawnModelQ(resPath, parent, localPos, Quaternion.Euler(0f, yawDeg, 0f), scale);
    }

    GameObject SpawnModelQ(string resPath, Transform parent, Vector3 localPos, Quaternion localRot, float scale = 1f)
    {
        var prefab = Resources.Load<GameObject>(resPath);
        if (prefab == null) { Debug.LogWarning("[MODEL] не найдена модель: " + resPath); return null; }
        var go = Instantiate(prefab, parent, false);
        go.name = prefab.name;
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    void AddWindow(Transform parent, Vector3 localPos, float yaw, bool lit)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.transform.SetParent(parent, false);
        w.transform.localPosition = localPos;
        w.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        w.transform.localScale = new Vector3(1.4f, 1.5f, 0.06f);
        w.GetComponent<Renderer>().sharedMaterial = lit ? mWinLit : mWinDark;
        var c = w.GetComponent<Collider>();
        if (c != null) Destroy(c);
    }

    void AddHouse(string name, Vector3 pos, float yaw, float width, float depth, int floors, float litChance)
    {
        float h = floors * 2.8f;
        var root = new GameObject(name).transform;
        root.SetParent(worldRoot, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);

        // цоколь
        var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plinth.transform.SetParent(root, false);
        plinth.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        plinth.transform.localScale = new Vector3(width + 0.4f, 0.9f, depth + 0.4f);
        var pm = new Material(mConcrete);
        pm.SetTextureScale("_BaseMap", new Vector2(width / 4f, 0.5f));
        plinth.GetComponent<Renderer>().material = pm;

        // стены
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(root, false);
        body.transform.localPosition = new Vector3(0f, 0.9f + h * 0.5f, 0f);
        body.transform.localScale = new Vector3(width, h, depth);
        var wm = new Material(mPanel);
        wm.SetTextureScale("_BaseMap", new Vector2(width / 12f, h / 12f));
        body.GetComponent<Renderer>().material = wm;

        // крыша
        var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.transform.SetParent(root, false);
        roof.transform.localPosition = new Vector3(0f, 0.9f + h + 0.2f, 0f);
        roof.transform.localScale = new Vector3(width + 0.8f, 0.4f, depth + 0.8f);
        var rm = new Material(mRoof);
        rm.SetTextureScale("_BaseMap", new Vector2(width / 3f, depth / 3f));
        roof.GetComponent<Renderer>().material = rm;

        // окна: фасады
        int cols = Mathf.Max(2, Mathf.FloorToInt(width / 2.8f));
        for (int f = 0; f < floors; f++)
        {
            for (int c = 0; c < cols; c++)
            {
                float x = -width * 0.5f + (c + 0.5f) * (width / cols);
                float y = 0.9f + 1.7f + f * 2.8f;
                bool lit = rng.NextDouble() < litChance;
                AddWindow(root, new Vector3(x, y, depth * 0.5f + 0.03f), 0f, lit);
                AddWindow(root, new Vector3(x, y, -depth * 0.5f - 0.03f), 0f, lit);
            }
        }
        int sideCols = Mathf.Max(1, Mathf.FloorToInt(depth / 3.5f));
        for (int f = 0; f < floors; f++)
        {
            for (int c = 0; c < sideCols; c++)
            {
                float z = -depth * 0.5f + (c + 0.5f) * (depth / sideCols);
                float y = 0.9f + 1.7f + f * 2.8f;
                bool lit = rng.NextDouble() < litChance * 0.7f;
                AddWindow(root, new Vector3(width * 0.5f + 0.03f, y, z), 90f, lit);
                AddWindow(root, new Vector3(-width * 0.5f - 0.03f, y, z), 90f, lit);
            }
        }

        // подъезд: дверь на петле (в обход статик-батчинга), козырёк, ступень
        var hinge = new GameObject(name + "_DoorHinge").transform;
        hinge.SetParent(dynamicRoot, false);
        hinge.position = root.TransformPoint(new Vector3(-0.75f, 0.9f + 1.1f, depth * 0.5f + 0.06f));
        hinge.rotation = root.rotation;
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.transform.SetParent(hinge, false);
        door.transform.localPosition = new Vector3(0.75f, 0f, 0f);
        door.transform.localScale = new Vector3(1.5f, 2.2f, 0.1f);
        door.GetComponent<Renderer>().sharedMaterial = mDoor;
        var dc = door.GetComponent<Collider>();
        if (dc != null) Destroy(dc);

        var pd = new PodDoor();
        pd.hinge = hinge;
        pd.closedRot = hinge.localRotation;
        pd.outside = root.TransformPoint(new Vector3(0f, 0.1f, depth * 0.5f + 2.4f));
        pd.outsideYaw = root.eulerAngles.y + 180f;
        pd.inside = PodOrigin + new Vector3(0f, 0.1f, 2.0f);
        doors.Add(pd);

        Cube(root, new Vector3(0f, 0.9f + 2.5f, depth * 0.5f + 0.7f), new Vector3(3.2f, 0.18f, 1.4f), mConcrete, false);
        Cube(root, new Vector3(0f, 0.42f, depth * 0.5f + 0.85f), new Vector3(2.8f, 0.84f, 1.5f), mConcrete, true);

        AddPointLight(root, new Vector3(0f, 2.85f, depth * 0.5f + 1.05f), new Color(1f, 0.82f, 0.55f), 1.3f, 8f);
    }

    void AddTower(Vector3 pos)
    {
        int floors = 33;
        float w = 18f, d = 14f, floorH = 3.0f;
        float h = floors * floorH;
        var root = new GameObject("SkyTower").transform;
        root.SetParent(worldRoot, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0f, 180f, 0f);

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(root, false);
        body.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
        body.transform.localScale = new Vector3(w, h, d);
        var wm = new Material(mPanel);
        wm.SetTextureScale("_BaseMap", new Vector2(w / 9f, h / 9f));
        body.GetComponent<Renderer>().material = wm;

        int cols = 6;
        for (int f = 1; f < floors; f++)
        {
            for (int c = 0; c < cols; c++)
            {
                float x = -w * 0.5f + (c + 0.5f) * (w / cols);
                float y = f * floorH + 1.5f;
                bool lit = rng.NextDouble() < 0.16f;
                AddWindow(root, new Vector3(x, y, d * 0.5f + 0.03f), 0f, lit);
                if (f < 24) AddWindow(root, new Vector3(x, y, -d * 0.5f - 0.03f), 0f, lit);
            }
        }

        var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.transform.SetParent(root, false);
        roof.transform.localPosition = new Vector3(0f, h + 0.3f, 0f);
        roof.transform.localScale = new Vector3(w + 1f, 0.6f, d + 1f);
        roof.GetComponent<Renderer>().sharedMaterial = mRoof;
    }

    // Ящик GUNFIRE за башней: военный контейнер с цифровым замком-панелью.
    // Открывается по паролю GUNFIRE, когда собраны все 7 букв (lettersFound).
    void BuildGunfireCrate()
    {
        InitItemMaterials();
        Vector3 pos = new Vector3(0f, 0f, 86f);
        boxWorldPos = pos;
        boxRoot = new GameObject("GunfireCrate").transform;
        boxRoot.SetParent(worldRoot, false);
        boxRoot.position = pos;

        float w = 3.0f, depth = 2.0f, hgt = 1.4f;
        var darkSteel = Tint(imDarkSteel, new Color(0.28f, 0.30f, 0.30f));
        var plate = Tint(imDarkSteel, new Color(0.10f, 0.11f, 0.12f));
        // корпус контейнера
        BoxR(boxRoot, new Vector3(0f, hgt * 0.5f, 0f), new Vector3(w, hgt, depth), Vector3.zero, darkSteel, true);
        // рёбра
        BoxR(boxRoot, new Vector3(0f, hgt * 0.5f, depth * 0.5f + 0.03f), new Vector3(w + 0.1f, hgt, 0.05f), Vector3.zero, imBlack, true);
        // панель замка спереди
        BoxR(boxRoot, new Vector3(0f, hgt * 0.5f, depth * 0.5f + 0.07f), new Vector3(0.7f, 0.55f, 0.06f), Vector3.zero, plate, false);
        // светящаяся строка кода
        for (int i = 0; i < 7; i++)
        {
            float x = -0.21f + i * 0.07f;
            var cell = BoxR(boxRoot, new Vector3(x, hgt * 0.66f, depth * 0.5f + 0.11f), new Vector3(0.045f, 0.06f, 0.02f), Vector3.zero,
                lettersFound[i] ? mWinLit : mWinDark, false);
            cell.name = "Cell_" + i;
        }
        (new GameObject("GunfireCrateInteract")).transform.SetParent(boxRoot, false);
    }

    // Состояние пароля: сколько букв уже найдено
    int GunfireCodeLetters()
    {
        int n = 0;
        for (int i = 0; i < lettersFound.Length && i < GunfireCode.Length; i++) if (lettersFound[i]) n++;
        return n;
    }

    void TryOpenGunfireCrate()
    {
        if (GunfireCodeLetters() < GunfireCode.Length)
        {
            Toast("Ящик закрыт. Нужны все 7 букв — ищи их в квартирах");
            PlayOne(clipWrong, 0.55f);
            return;
        }
        boxOpened = true;
        PlayOne(clipDing, 0.6f);
        // открыть крышку (наклон панели)
        if (boxRoot != null)
        {
            var top = boxRoot.Find("GunfireCrateInteract");
            // повернуть крышку лёгким наклоном нельзя просто так; пока что лёгкий подпрыг
        }
        slotOwned[9] = true;
        RefreshHotbar();
        AddDiary("Открыл ящик GUNFIRE — внутри чёрный пистолет G22 (слот 10, клавиша 0)");
        Toast("Пароль принят! Ты получил пистолет G22 — слот 10, клавиша 0");
    }

    Mesh BuildCone()
    {
        int seg = 12;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = Mathf.PI * 2f * i / seg;
            verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            uvs.Add(new Vector2((float)i / seg, 0f));
        }
        verts.Add(new Vector3(0f, 1f, 0f));
        uvs.Add(new Vector2(0.5f, 1f));
        int apex = verts.Count - 1;
        for (int i = 0; i < seg; i++)
        {
            tris.Add(i); tris.Add(apex); tris.Add(i + 1);
        }
        var m = new Mesh();
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    void AddFir(Vector3 pos, float scale)
    {
        var root = new GameObject("Fir").transform;
        root.SetParent(worldRoot, false);
        root.position = pos;
        root.localScale = Vector3.one * scale;

        var firModel = SpawnModel("Models/Dvor/fir_tree", root, Vector3.zero, (pos.x * 37.7f + pos.z * 11.3f) % 360f);
        if (firModel != null) return;

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.transform.SetParent(root, false);
        trunk.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        trunk.transform.localScale = new Vector3(0.28f, 0.9f, 0.28f);
        trunk.GetComponent<Renderer>().sharedMaterial = mBark;

        if (coneMesh == null) coneMesh = BuildCone();
        for (int i = 0; i < 3; i++)
        {
            var c = new GameObject("Cone");
            c.transform.SetParent(root, false);
            var mf = c.AddComponent<MeshFilter>();
            mf.sharedMesh = coneMesh;
            var mr = c.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mFir;
            float s = 1f - i * 0.25f;
            c.transform.localPosition = new Vector3(0f, 1.4f + i * 1.1f, 0f);
            c.transform.localScale = new Vector3(1.9f * s, 2.0f * s, 1.9f * s);
        }
    }

    void AddBirch(Vector3 pos)
    {
        var root = new GameObject("Birch").transform;
        root.SetParent(worldRoot, false);
        root.position = pos;

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.transform.SetParent(root, false);
        trunk.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        trunk.transform.localScale = new Vector3(0.22f, 2.6f, 0.22f);
        trunk.GetComponent<Renderer>().sharedMaterial = mBark;

        var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.transform.SetParent(root, false);
        crown.transform.localPosition = new Vector3(0f, 5.4f, 0f);
        crown.transform.localScale = new Vector3(3.4f, 3.0f, 3.4f);
        var cm = new Material(mSnow);
        cm.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
        crown.GetComponent<Renderer>().material = cm;
        var col = crown.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    void AddSnowPile(Vector3 pos, float sx, float sy, float sz)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.transform.SetParent(worldRoot, false);
        s.transform.position = new Vector3(pos.x, sy * 0.15f, pos.z);
        s.transform.localScale = new Vector3(sx, sy, sz);
        var m = new Material(mSnow);
        m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
        s.GetComponent<Renderer>().material = m;
        var col = s.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    void AddPointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    void AddLamp(Vector3 pos)
    {
        var root = new GameObject("Lamp").transform;
        root.SetParent(worldRoot, false);
        root.position = pos;

        var lampModel = SpawnModel("Models/Dvor/street_lamp", root, Vector3.zero, 0f);
        if (lampModel == null)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(root, false);
            pole.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            pole.transform.localScale = new Vector3(0.16f, 2.6f, 0.16f);
            pole.GetComponent<Renderer>().sharedMaterial = mRust;

            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.transform.SetParent(root, false);
            head.transform.localPosition = new Vector3(0f, 5.25f, 0f);
            head.transform.localScale = new Vector3(0.5f, 0.14f, 0.5f);
            head.GetComponent<Renderer>().sharedMaterial = mWinLit;
            var hc = head.GetComponent<Collider>();
            if (hc != null) Destroy(hc);
            AddPointLight(root, new Vector3(0f, 5.0f, 0f), new Color(1f, 0.85f, 0.6f), 3.0f, 15f);
        }
        else
        {
            AddPointLight(root, new Vector3(0.74f, 3.05f, 0f), new Color(1f, 0.85f, 0.6f), 3.0f, 15f);
        }
    }

    void AddTrash()
    {
        for (int i = 0; i < 34; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Paper";
            go.transform.SetParent(worldRoot, false);
            go.transform.position = new Vector3(Rng(-18f, 18f), 0.03f, Rng(-16f, 20f));
            go.transform.rotation = Quaternion.Euler(Rng(-4f, 4f), Rng(0f, 360f), Rng(-4f, 4f));
            go.transform.localScale = new Vector3(Rng(0.22f, 0.42f), 0.012f, Rng(0.28f, 0.5f));
            go.GetComponent<Renderer>().sharedMaterial = mPaper;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
        for (int i = 0; i < 14; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Can";
            go.transform.SetParent(worldRoot, false);
            go.transform.position = new Vector3(Rng(-18f, 18f), 0.08f, Rng(-16f, 20f));
            go.transform.rotation = Quaternion.Euler(90f, Rng(0f, 360f), 0f);
            go.transform.localScale = new Vector3(Rng(0.12f, 0.16f), 0.1f, Rng(0.12f, 0.16f));
            go.GetComponent<Renderer>().sharedMaterial = mRust;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
    }

    void AddBench(Vector3 pos, float yaw)
    {
        var root = new GameObject("Bench").transform;
        root.SetParent(worldRoot, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
        var benchModel = SpawnModel("Models/Dvor/bench", root, Vector3.zero, 0f);
        if (benchModel == null)
        {
            Cube(root, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.5f), mBark, true);
            Cube(root, new Vector3(0f, 0.8f, -0.22f), new Vector3(1.8f, 0.5f, 0.06f), mBark, true);
            Cube(root, new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.08f, 0.45f, 0.45f), mConcrete, true);
            Cube(root, new Vector3(0.75f, 0.22f, 0f), new Vector3(0.08f, 0.45f, 0.45f), mConcrete, true);
        }
        else
        {
            var bc = root.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.45f, 0f);
            bc.size = new Vector3(1.6f, 0.9f, 0.55f);
        }
    }

    void AddBins(Vector3 pos)
    {
        var root = new GameObject("Bins").transform;
        root.SetParent(worldRoot, false);
        root.position = pos;
        for (int i = 0; i < 2; i++)
        {
            var bin = SpawnModel("Models/Dvor/trash_bin", root, new Vector3(i * 1.1f, 0f, 0f), i * 37f);
            if (bin == null)
            {
                var oldBin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                oldBin.transform.SetParent(root, false);
                oldBin.transform.localPosition = new Vector3(i * 1.1f, 0.5f, 0f);
                oldBin.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
                oldBin.GetComponent<Renderer>().sharedMaterial = mRust;
            }
        }
        Cube(root, new Vector3(2.6f, 0.65f, 0.2f), new Vector3(2.0f, 1.3f, 1.3f), mRust, true);
    }

    void AddSnowfall()
    {
        var go = new GameObject("Snowfall");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 8f;
        main.startSpeed = 0.7f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
        main.maxParticles = 2200;
        main.startColor = new Color(1f, 1f, 1f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.04f;
        var em = ps.emission;
        em.rateOverTime = 280f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, 1f, 44f);
        go.transform.position = new Vector3(0f, 12f, 2f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        var sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            var mat = new Material(sh);
            mat.mainTexture = Resources.Load<Texture2D>("Textures/snow_flake");
            mat.color = Color.white;
            r.material = mat;
        }
        snowPs = ps;
    }

    // --- подъезд ---------------------------------------------------------------

    Material TiledMat(Material src, float w, float l, float unit)
    {
        var m = new Material(src);
        m.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(0.05f, w / unit), Mathf.Max(0.05f, l / unit)));
        return m;
    }

    Material Tint(Material src, Color c)
    {
        var m = new Material(src);
        m.SetColor("_BaseColor", c);
        return m;
    }

    GameObject BoxR(Transform parent, Vector3 pos, Vector3 size, Vector3 euler, Material mat, bool col = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!col) { var c = go.GetComponent<Collider>(); if (c != null) Destroy(c); }
        return go;
    }

    void ApplyFog()
    {
        float k = GameSettings.FogDensity;
        float d = gDawn;
        RenderSettings.fog = GameSettings.FogEnabled && k > 0.001f;
        if (inApartment)
        {
            RenderSettings.fogDensity = 0.055f * k;
            RenderSettings.fogColor = new Color(0.10f, 0.09f, 0.08f);
        }
        else if (inPod)
        {
            RenderSettings.fogDensity = 0.020f * k;
            RenderSettings.fogColor = new Color(0.07f, 0.08f, 0.11f);
        }
        else
        {
            RenderSettings.fogDensity = 0.009f * k;
            RenderSettings.fogColor = Color.Lerp(new Color(0.045f, 0.07f, 0.13f), new Color(0.17f, 0.12f, 0.11f), d);
        }
    }

    // --- заказ и квартиры --------------------------------------------------------

    void SetOrder(int flat)
    {
        orderFlat = Mathf.Clamp(flat, 1, PodFloors * 3);
        orderFloor = (orderFlat - 1) / 3;
        orderSlot = (orderFlat - 1) % 3;
        orderAnomalies = 2;
        foundAnomalies = 0;
        // сид квартиры: пока заказ активен, планировка, аномалии, хлам и жилец — одни и те же
        orderSeed = rng.Next(1, int.MaxValue);
        for (int i = 0; i < orderAnomalyFound.Length; i++) orderAnomalyFound[i] = false;
        for (int i = 0; i < orderPickupTaken.Length; i++) orderPickupTaken[i] = false;
        orderPickupCounter = 0;
        orderNpcGone = false;
        repairHoldT = 0f; repairTarget = null;
        // доп. поручение заказа
        orderExtra = rng.Next(0, 3);
        orderTaskDone = false;
        extraHoldT = 0f; extraHoldTick = 0f;
        for (int i = 0; i < orderBagsTaken.Length; i++) orderBagsTaken[i] = false;
        orderBagsDelivered = 0;
        if (carryingBag)
        {
            carryingBag = false;
            ShowBagInHand(false);
            if (shownSlot >= 0 && shownSlot < HotbarSlots && slotModels[shownSlot] != null) slotModels[shownSlot].SetActive(true);
            drawing = true; drawT = 0f;
        }
        for (int i = 0; i < podValveAngle.Length; i++) podValveAngle[i] = 0f;
        UpdateOrderText();
    }

    // Очередь заказов: все 24 квартиры в случайном порядке, каждая — один раз
    void InitOrders()
    {
        orderQueue.Clear();
        for (int i = 1; i <= PodFloors * 3; i++) orderQueue.Add(i);
        for (int i = orderQueue.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            int t = orderQueue[i]; orderQueue[i] = orderQueue[j]; orderQueue[j] = t;
        }
        allOrdersDone = false;
        SetOrder(orderQueue[0]);
        var qlog = new System.Text.StringBuilder();
        for (int i = 0; i < Mathf.Min(8, orderQueue.Count); i++) { if (i > 0) qlog.Append(','); qlog.Append(orderQueue[i]); }
        Debug.Log("[ORDERS] first=" + orderFlat + " next=" + qlog.ToString());
    }

    // Отладочный выбор заказа: эта квартира первая, остальные — после неё
    void DebugSetOrder(int flat)
    {
        flat = Mathf.Clamp(flat, 1, PodFloors * 3);
        orderQueue.Clear();
        orderQueue.Add(flat);
        var rest = new List<int>();
        for (int i = 1; i <= PodFloors * 3; i++) if (i != flat) rest.Add(i);
        for (int i = rest.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            int t = rest[i]; rest[i] = rest[j]; rest[j] = t;
        }
        orderQueue.AddRange(rest);
        allOrdersDone = false;
        SetOrder(flat);
    }

    void NextOrder()
    {
        if (orderQueue.Count > 0) orderQueue.RemoveAt(0);
        if (orderQueue.Count == 0)
        {
            allOrdersDone = true;
            UpdateOrderText();
            return;
        }
        allOrdersDone = false;
        SetOrder(orderQueue[0]);
    }

    void UpdateOrderText()
    {
        if (taskText == null) return;
        taskText.text = allOrdersDone
            ? "Все заказы выполнены! Открыт выход: квартира 100 (8 этаж)"
            : ("Заказ: кв. " + orderFlat + " (этаж " + (orderFloor + 1) + ") · починено " + foundAnomalies + "/" + orderAnomalies + " · осталось заказов: " + orderQueue.Count);
        UpdateExtraText();
    }

    string ExtraName()
    {
        if (orderExtra == 0) return "вынести мусор";
        if (orderExtra == 1) return "показания счётчика";
        return "перекрыть стояк";
    }

    void UpdateExtraText()
    {
        if (extraText == null) return;
        if (allOrdersDone)
        {
            extraText.text = "Все поручения выполнены";
            extraText.color = new Color(0.65f, 0.85f, 0.6f, 0.95f);
            return;
        }
        string line;
        if (orderExtra == 0)
            line = "Поручение: вынести мусор (" + orderBagsDelivered + "/2)" + (carryingBag ? " · неси к бакам во дворе" : "");
        else if (orderExtra == 1)
            line = "Поручение: записать показания счётчика (кв. " + orderFlat + ")";
        else
            line = "Поручение: перекрыть стояк на " + (orderFloor + 1) + " этаже";
        if (orderTaskDone)
        {
            extraText.text = "✓ " + line + " — выполнено";
            extraText.color = new Color(0.65f, 0.85f, 0.6f, 0.95f);
        }
        else
        {
            extraText.text = line;
            extraText.color = new Color(0.7f, 0.8f, 0.92f, 0.95f);
        }
    }

    void UpdateMoneyHud()
    {
        if (moneyText != null)
            moneyText.text = "Заработано: " + money + " ₽ · заказов " + ordersDone + "/" + (PodFloors * 3);
    }

    void AddQuad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float unit)
    {
        int i0 = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        for (int i = 0; i < 4; i++) n.Add(normal);
        uv.Add(new Vector2(a.x / unit, a.z / unit)); uv.Add(new Vector2(b.x / unit, b.z / unit));
        uv.Add(new Vector2(c.x / unit, c.z / unit)); uv.Add(new Vector2(d.x / unit, d.z / unit));
        t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
    }

    // Пол/перекрытие одним мешем с единой сеткой текстуры (и проёмом под лестницу)
    GameObject MakeSlabMesh(Transform parent, string name, float yTop, float thick, float x0, float x1, float z0, float z1,
        float hx0, float hx1, float hz0, float hz1, Material mat, float unit, bool collider)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float yb = yTop - thick;
        bool hasHole = hx1 > hx0 + 0.001f && hz1 > hz0 + 0.001f;
        var rects = new List<Vector4>();
        if (!hasHole) rects.Add(new Vector4(x0, x1, z0, z1));
        else
        {
            rects.Add(new Vector4(x0, hx0, z0, z1));
            rects.Add(new Vector4(hx1, x1, z0, z1));
            rects.Add(new Vector4(Mathf.Max(x0, hx0), Mathf.Min(x1, hx1), z0, hz0));
            rects.Add(new Vector4(Mathf.Max(x0, hx0), Mathf.Min(x1, hx1), hz1, z1));
        }
        foreach (var r in rects)
        {
            float ax0 = r.x, ax1 = r.y, az0 = r.z, az1 = r.w;
            if (ax1 - ax0 < 0.002f || az1 - az0 < 0.002f) continue;
            AddQuad(v, n, uv, t, new Vector3(ax0, yTop, az0), new Vector3(ax0, yTop, az1), new Vector3(ax1, yTop, az1), new Vector3(ax1, yTop, az0), Vector3.up, unit);
            AddQuad(v, n, uv, t, new Vector3(ax0, yb, az0), new Vector3(ax1, yb, az0), new Vector3(ax1, yb, az1), new Vector3(ax0, yb, az1), Vector3.down, unit);
        }
        if (hasHole)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector3 a, b, c, d; Vector3 nn;
                if (side == 0) { a = new Vector3(hx0, yTop, hz0); b = new Vector3(hx0, yTop, hz1); c = new Vector3(hx0, yb, hz1); d = new Vector3(hx0, yb, hz0); nn = Vector3.right; }
                else if (side == 1) { a = new Vector3(hx1, yTop, hz1); b = new Vector3(hx1, yTop, hz0); c = new Vector3(hx1, yb, hz0); d = new Vector3(hx1, yb, hz1); nn = Vector3.left; }
                else if (side == 2) { a = new Vector3(hx0, yTop, hz0); b = new Vector3(hx1, yTop, hz0); c = new Vector3(hx1, yb, hz0); d = new Vector3(hx0, yb, hz0); nn = Vector3.back; }
                else { a = new Vector3(hx1, yTop, hz1); b = new Vector3(hx0, yTop, hz1); c = new Vector3(hx0, yb, hz1); d = new Vector3(hx1, yb, hz1); nn = Vector3.forward; }
                AddQuad(v, n, uv, t, a, b, c, d, nn, unit);
                AddQuad(v, n, uv, t, b, a, d, c, -nn, unit);
            }
        }
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; }
        return go;
    }

    void AddTileQuad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float x0, float x1, float z0, float z1)
    {
        int i0 = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        for (int i = 0; i < 4; i++) n.Add(normal);
        float sx = Mathf.Max(0.001f, x1 - x0), sz = Mathf.Max(0.001f, z1 - z0);
        uv.Add(new Vector2((a.x - x0) / sx, (a.z - z0) / sz));
        uv.Add(new Vector2((b.x - x0) / sx, (b.z - z0) / sz));
        uv.Add(new Vector2((c.x - x0) / sx, (c.z - z0) / sz));
        uv.Add(new Vector2((d.x - x0) / sx, (d.z - z0) / sz));
        t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
    }

    // Пол одной плиткой: UV 0..1 на всю площадь (без повторения рисунка)
    GameObject MakeSingleTileFloor(Transform parent, string name, float yTop, float thick, float x0, float x1, float z0, float z1, Material mat)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float yb = yTop - thick;
        AddTileQuad(v, n, uv, t, new Vector3(x0, yTop, z0), new Vector3(x0, yTop, z1), new Vector3(x1, yTop, z1), new Vector3(x1, yTop, z0), Vector3.up, x0, x1, z0, z1);
        AddTileQuad(v, n, uv, t, new Vector3(x0, yb, z0), new Vector3(x1, yb, z0), new Vector3(x1, yb, z1), new Vector3(x0, yb, z1), Vector3.down, x0, x1, z0, z1);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh;
        return go;
    }

    void AddCobweb(Transform parent, Vector3 corner, Vector3 dirA, Vector3 dirB, float size)
    {
        Vector3 na = dirA.normalized, nb = dirB.normalized;
        int count = 4;
        for (int i = 0; i < count; i++)
        {
            float t0 = (i + 0.6f) / count * 0.65f;
            Vector3 pa = corner + na * (size * t0);
            Vector3 pb = corner + nb * (size * (1f - t0 * 1.15f));
            Vector3 diff = pb - pa;
            float len = diff.magnitude;
            if (len < 0.04f) continue;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (pa + pb) * 0.5f;
            Vector3 fwd = diff.normalized;
            Vector3 up = Vector3.Cross(fwd, na);
            if (up.sqrMagnitude < 0.01f) up = Vector3.up;
            go.transform.localRotation = Quaternion.LookRotation(fwd, up.normalized);
            go.transform.localScale = new Vector3(0.008f, 0.008f, len);
            go.GetComponent<Renderer>().sharedMaterial = mCobweb;
            var c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
        }
    }

    // --- подъезд: 8 этажей по 3 квартиры -----------------------------------------

    void BuildShop()
    {
        var shop = new GameObject("Shop").transform;
        shop.SetParent(worldRoot, false);
        shop.position = ShopPos;

        var wallMat = new Material(mBrick); wallMat.SetTextureScale("_BaseMap", new Vector2(2.2f, 1.4f));
        var snowMat = Tint(mSnow, new Color(0.92f, 0.94f, 1f));
        var trim = Tint(mConcrete, new Color(0.34f, 0.36f, 0.4f));
        var frame = Tint(mConcrete, new Color(0.64f, 0.65f, 0.62f));
        float H = 3.4f, gy = 0.24f, cy = gy + H * 0.5f;

        // цоколь/пол, стены с проёмом под дверь в передней стене (z=+2.3)
        BoxR(shop, new Vector3(0f, 0.12f, 0f), new Vector3(6.7f, 0.24f, 4.8f), Vector3.zero, mConcrete);
        BoxR(shop, new Vector3(-1.95f, cy, 2.3f), new Vector3(2.7f, H, 0.2f), Vector3.zero, wallMat);
        BoxR(shop, new Vector3(1.95f, cy, 2.3f), new Vector3(2.7f, H, 0.2f), Vector3.zero, wallMat);
        BoxR(shop, new Vector3(0f, 2.94f, 2.3f), new Vector3(1.2f, 1.4f, 0.2f), Vector3.zero, wallMat);
        BoxR(shop, new Vector3(0f, cy, -2.3f), new Vector3(6.6f, H, 0.2f), Vector3.zero, wallMat);
        BoxR(shop, new Vector3(-3.3f, cy, 0f), new Vector3(0.2f, H, 4.8f), Vector3.zero, wallMat);
        BoxR(shop, new Vector3(3.3f, cy, 0f), new Vector3(0.2f, H, 4.8f), Vector3.zero, wallMat);
        // крыша со снегом
        BoxR(shop, new Vector3(0f, gy + H + 0.1f, 0f), new Vector3(7.0f, 0.2f, 5.2f), Vector3.zero, mRoof, false);
        BoxR(shop, new Vector3(0f, gy + H + 0.27f, 0f), new Vector3(7.05f, 0.14f, 5.25f), Vector3.zero, snowMat, false);
        // козырёк над входом, стойки и ступенька
        BoxR(shop, new Vector3(0f, 2.64f, 2.86f), new Vector3(2.5f, 0.08f, 1.05f), new Vector3(-6f, 0f, 0f), mRoof, false);
        BoxR(shop, new Vector3(-1.1f, 2.34f, 3.32f), new Vector3(0.06f, 0.66f, 0.06f), Vector3.zero, trim, false);
        BoxR(shop, new Vector3(1.1f, 2.34f, 3.32f), new Vector3(0.06f, 0.66f, 0.06f), Vector3.zero, trim, false);
        BoxR(shop, new Vector3(0f, 0.08f, 2.9f), new Vector3(2.4f, 0.16f, 1.0f), Vector3.zero, mConcrete, true);
        // дверь (закрыта) с ручкой
        BoxR(shop, new Vector3(0f, gy + 1.0f, 2.3f), new Vector3(1.2f, 2.0f, 0.08f), Vector3.zero, mDoor, true);
        BoxR(shop, new Vector3(0.42f, gy + 1.0f, 2.36f), new Vector3(0.05f, 0.16f, 0.04f), Vector3.zero, trim, false);
        BoxR(shop, new Vector3(0f, 2.36f, 2.44f), new Vector3(1.6f, 0.3f, 0.06f), Vector3.zero, Tint(mWinLit, new Color(1f, 0.5f, 0.25f)), false);
        // витрины с рамами и подоконниками
        for (int s = -1; s <= 1; s += 2)
        {
            float wx = s * 1.95f;
            BoxR(shop, new Vector3(wx, 1.95f, 2.43f), new Vector3(1.9f, 1.3f, 0.06f), Vector3.zero, mWinDark, false);
            BoxR(shop, new Vector3(wx, 1.95f, 2.455f), new Vector3(1.7f, 1.1f, 0.04f), Vector3.zero, mWinLit, false);
            BoxR(shop, new Vector3(wx, 1.95f, 2.47f), new Vector3(0.04f, 1.1f, 0.03f), Vector3.zero, frame, false);
            BoxR(shop, new Vector3(wx, 1.95f, 2.47f), new Vector3(1.7f, 0.04f, 0.03f), Vector3.zero, frame, false);
            BoxR(shop, new Vector3(wx, 1.26f, 2.5f), new Vector3(1.95f, 0.08f, 0.14f), Vector3.zero, frame, false);
        }
        // вывеска (мировой canvas) над козырьком
        var signGo = new GameObject("ShopSign", typeof(RectTransform), typeof(Canvas));
        signGo.transform.SetParent(shop, false);
        signGo.transform.localPosition = new Vector3(0f, 3.3f, 2.44f);
        signGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        signGo.transform.localScale = Vector3.one * 0.01f;
        var signCanvas = signGo.GetComponent<Canvas>();
        signCanvas.renderMode = RenderMode.WorldSpace;
        var signRt = signGo.GetComponent<RectTransform>();
        signRt.sizeDelta = new Vector2(560f, 56f);
        var signBg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        signBg.transform.SetParent(signGo.transform, false);
        var sirt = signBg.GetComponent<RectTransform>();
        sirt.anchorMin = Vector2.zero; sirt.anchorMax = Vector2.one; sirt.offsetMin = Vector2.zero; sirt.offsetMax = Vector2.zero;
        signBg.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.15f, 1f);
        var signTxt = UiKit.Label(signGo.transform, "ХОЗТОВАРЫ · 24 ЧАСА", 36, new Color(1f, 0.78f, 0.34f), TextAnchor.MiddleCenter);
        signTxt.fontStyle = FontStyle.Bold;
        // подсветка витрин и входа
        AddShopLight(shop, new Vector3(-1.95f, 2.2f, 3.4f));
        AddShopLight(shop, new Vector3(1.95f, 2.2f, 3.4f));
        AddShopLight(shop, new Vector3(0f, 2.5f, 3.2f));
    }

    void AddShopLight(Transform parent, Vector3 localPos)
    {
        var go = new GameObject("ShopLight");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.82f, 0.58f);
        l.intensity = 2.4f;
        l.range = 7.5f;
        l.shadows = LightShadows.None;
    }

    void BuildPod()
    {
        var pod = new GameObject("Podiezd").transform;
        pod.SetParent(dynamicRoot, false);
        pod.position = PodOrigin;

        var wallMat = new Material(mPanel); wallMat.SetTextureScale("_BaseMap", new Vector2(2.2f, 1.2f));
        var wallMat2 = new Material(mPanel); wallMat2.SetTextureScale("_BaseMap", new Vector2(1.1f, 1.2f));
        var shaftMat = new Material(mPanel); shaftMat.SetTextureScale("_BaseMap", new Vector2(1.1f, 8f));
        float topY = 7 * PodF2Y + 3.2f;     // 26.58 — потолок верхнего этажа

        // === полы и перекрытия: один меш на этаж, сетка плитки непрерывная ===
        // пол 1-го этажа — одной плиткой: текстура натянута на весь пол без повторов
        var fl0Mat = new Material(mPodFloor);
        fl0Mat.SetTextureScale("_BaseMap", Vector2.one);
        fl0Mat.SetTextureOffset("_BaseMap", Vector2.zero);
        MakeSingleTileFloor(pod, "PodFloor0", 0f, 0.12f, -3.2f, 3.2f, -0.25f, 12.25f, fl0Mat);
        for (int k = 1; k < PodFloors; k++)
        {
            float y = k * PodF2Y;
            MakeSlabMesh(pod, "PodFloor" + k, y, 0.14f, -3.2f, 3.2f, -0.25f, 10.2f, 1.0f, 3.2f, 1.9f, 9.1f, mPodFloor, 1.6f, true);
            MakeSlabMesh(pod, "PodCeil" + k, y - 0.14f, 0.02f, -3.2f, 3.2f, -0.25f, 10.2f, 1.0f, 3.2f, 1.9f, 9.1f, mPodCeil, 2.6f, false);
        }
        MakeSlabMesh(pod, "PodRoof", topY + 0.12f, 0.12f, -3.2f, 3.2f, -0.25f, 10.2f, 0f, 0f, 0f, 0f, mConcrete, 2.6f, false);
        MakeSlabMesh(pod, "PodCeilTop", topY, 0.02f, -3.1f, 3.1f, -0.1f, 10.1f, 0f, 0f, 0f, 0f, mPodCeil, 2.6f, false);
        Cube(pod, new Vector3(0f, topY + 0.06f, 11.2f), new Vector3(2.8f, 0.12f, 2.3f), mConcrete, false);

        // === стены и лампы по этажам ===
        var podPuddle = new Material(mConcrete);
        podPuddle.SetColor("_BaseColor", new Color(0.07f, 0.09f, 0.12f, 1f));
        podPuddle.SetFloat("_Smoothness", 0.92f);
        podPuddle.SetFloat("_Metallic", 0.12f);
        for (int k = 0; k < PodFloors; k++)
        {
            float y0 = k * PodF2Y;
            float h = (k == PodFloors - 1) ? 3.2f : 3.34f;
            float cy = y0 + h * 0.5f;
            Cube(pod, new Vector3(-3.1f, cy, 4.925f), new Vector3(0.2f, h, 10.45f), wallMat2, true);
            Cube(pod, new Vector3(3.1f, cy, 4.925f), new Vector3(0.2f, h, 10.45f), wallMat2, true);
            if (k == 0)
            {
                Cube(pod, new Vector3(-1.975f, cy, -0.1f), new Vector3(2.45f, h, 0.2f), wallMat2, true);
                Cube(pod, new Vector3(1.975f, cy, -0.1f), new Vector3(2.45f, h, 0.2f), wallMat2, true);
                Cube(pod, new Vector3(0f, 2.77f, -0.1f), new Vector3(1.5f, 1.14f, 0.2f), wallMat2, true);
            }
            else Cube(pod, new Vector3(0f, cy, -0.1f), new Vector3(6.4f, h, 0.2f), wallMat2, true);
            // задняя стена с проёмом под лифт (x ±0.9, 2.2 м)
            Cube(pod, new Vector3(-2.05f, cy, 10.1f), new Vector3(2.3f, h, 0.2f), wallMat, true);
            Cube(pod, new Vector3(2.05f, cy, 10.1f), new Vector3(2.3f, h, 0.2f), wallMat, true);
            float lh = h - 2.2f;
            Cube(pod, new Vector3(0f, y0 + 2.2f + lh * 0.5f, 10.1f), new Vector3(1.8f, lh, 0.2f), wallMat, true);
            // труба, лампа, паутина
            AddPodPipe(pod, y0 + 2.95f);
            Cube(pod, new Vector3(0f, y0 + 3.12f, 5f), new Vector3(0.4f, 0.12f, 0.4f), mWinLit, false);
            // стояк с красным вентилем у левой стены (поручение «перекрыть стояк»)
            Cube(pod, new Vector3(-2.86f, y0 + 1.65f, 4.0f), new Vector3(0.09f, 3.3f, 0.09f), mRust, true);
            Cube(pod, new Vector3(-2.86f, y0 + 1.35f, 4.0f), new Vector3(0.15f, 0.15f, 0.15f), mRust, false);
            var vr = new GameObject("Valve" + k).transform;
            vr.SetParent(pod, false);
            vr.localPosition = new Vector3(-2.72f, y0 + 1.35f, 4.0f);
            vr.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var vspin = new GameObject("Spin").transform;
            vspin.SetParent(vr, false);
            var vtw = Tint(mRust, new Color(0.58f, 0.12f, 0.1f));
            HPartMesh(vspin, Vector3.zero, new Vector3(0.088f, 0.088f, 0.088f), Vector3.zero, vtw);
            HPart(vspin, PrimitiveType.Cube, Vector3.zero, new Vector3(0.15f, 0.016f, 0.016f), Vector3.zero, vtw);
            HPart(vspin, PrimitiveType.Cube, Vector3.zero, new Vector3(0.016f, 0.15f, 0.016f), Vector3.zero, vtw);
            HPart(vspin, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.01f), new Vector3(0.03f, 0.03f, 0.03f), new Vector3(90f, 0f, 0f), mRust);
            podValveSpin[k] = vspin;
            var lgo = new GameObject("PodLamp" + k);
            lgo.transform.SetParent(pod, false);
            lgo.transform.localPosition = new Vector3(0f, y0 + 2.8f, 5f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.86f, 0.62f);
            l.intensity = 2.5f; l.range = 9.5f; l.shadows = LightShadows.None;
            if (k == 0) podLamp = l; else if (k == 1) podLamp2 = l;
            AddCobweb(pod, new Vector3(-2.99f, y0 + (k == PodFloors - 1 ? 3.18f : 3.18f), 10.0f), new Vector3(0f, 0f, -1f), new Vector3(1f, 0f, 0f), 0.42f);
            AddCobweb(pod, new Vector3(2.99f, y0 + 3.18f, 0.0f), new Vector3(0f, 0f, 1f), new Vector3(-1f, 0f, 0f), 0.34f);
            // лужа на полу этажа, провода под потолком
            float pxs = k == 0 ? -2.4f + ((k * 37) % 50) / 50f * 4.6f : -2.6f + ((k * 37) % 50) / 50f * 2.6f;
            float pzs = k == 0 ? 2.2f + ((k * 53) % 60) / 60f * 6.6f : 3.0f + ((k * 53) % 60) / 60f * 5.0f;
            BoxR(pod, new Vector3(pxs, y0 + 0.009f, pzs), new Vector3(0.9f + (k % 3) * 0.25f, 0.006f, 0.7f + (k % 2) * 0.4f), new Vector3(0f, 20f + k * 17f, 0f), podPuddle, false);
            BoxR(pod, new Vector3(-1.4f, y0 + h - 0.12f, 5.0f), new Vector3(0.025f, 0.025f, 9.4f), Vector3.zero, mBlack, false);
            BoxR(pod, new Vector3(1.9f, y0 + h - 0.1f, 4.6f), new Vector3(0.02f, 0.02f, 8.0f), Vector3.zero, mBlack, false);
            // доска объявлений на 1 этаже (правая стена)
            if (k == 0)
            {
                BoxR(pod, new Vector3(2.96f, 1.55f, 6.4f), new Vector3(0.04f, 0.9f, 1.4f), Vector3.zero, Tint(mDoor, new Color(0.28f, 0.2f, 0.14f)), false);
                BoxR(pod, new Vector3(2.93f, 1.7f, 6.1f), new Vector3(0.012f, 0.42f, 0.32f), new Vector3(0f, 0f, 4f), mPaper, false);
                BoxR(pod, new Vector3(2.93f, 1.42f, 6.5f), new Vector3(0.012f, 0.36f, 0.3f), new Vector3(0f, 0f, -3f), mPaper, false);
                BoxR(pod, new Vector3(2.93f, 1.62f, 6.85f), new Vector3(0.012f, 0.5f, 0.34f), new Vector3(0f, 0f, 2f), mPaper, false);
            }
        }
        // доп. лампа у входа на 1 этаже
        var lgo2 = new GameObject("PodLampEntry");
        lgo2.transform.SetParent(pod, false);
        lgo2.transform.localPosition = new Vector3(0f, 2.8f, 1.6f);
        var l2 = lgo2.AddComponent<Light>();
        l2.type = LightType.Point; l2.color = new Color(1f, 0.84f, 0.6f);
        l2.intensity = 1.6f; l2.range = 8f; l2.shadows = LightShadows.None;

        // === шахта лифта ===
        float shH = topY + 0.24f;
        float shCy = topY * 0.5f + 0.06f - 0.12f + 0.0f;
        shCy = (topY + 0.12f - 0.12f) * 0.5f;
        Cube(pod, new Vector3(-1.075f, shCy, 11.175f), new Vector3(0.15f, shH, 1.95f), shaftMat, true);
        Cube(pod, new Vector3(1.075f, shCy, 11.175f), new Vector3(0.15f, shH, 1.95f), shaftMat, true);
        Cube(pod, new Vector3(0f, shCy, 12.075f), new Vector3(2.3f, shH, 0.15f), shaftMat, true);

        // входная дверь (петля слева) + чёрная пустота проёма
        var hinge = new GameObject("PodExitDoorHinge").transform;
        hinge.SetParent(pod, false);
        hinge.localPosition = new Vector3(-0.75f, 1.1f, 0.02f);
        podExitHinge = hinge;
        var pdoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pdoor.transform.SetParent(hinge, false);
        pdoor.transform.localPosition = new Vector3(0.75f, 0f, 0f);
        pdoor.transform.localScale = new Vector3(1.5f, 2.2f, 0.08f);
        pdoor.GetComponent<Renderer>().sharedMaterial = mDoor;
        var pc0 = pdoor.GetComponent<Collider>(); if (pc0 != null) Destroy(pc0);
        Cube(pod, new Vector3(0f, 1.1f, -0.19f), new Vector3(1.5f, 2.2f, 0.02f), mBlack, false);
        podDoorCenter = PodOrigin + new Vector3(0f, 1.1f, 0.4f);

        // почтовые ящики (1 этаж) — модель на левой стене
        SpawnModel("Models/Dvor/mailboxes", pod, new Vector3(-3.02f, 0.9f, 2.62f), 90f);

        // === кнопки вызова и заглушки проёмов лифта на каждом этаже ===
        for (int fl = 0; fl < PodFloors; fl++)
        {
            float fy = PodFloorY(fl);
            Cube(pod, new Vector3(1.35f, fy + 1.25f, 9.94f), new Vector3(0.16f, 0.3f, 0.06f), mRust, false);
            Cube(pod, new Vector3(1.35f, fy + 1.33f, 9.9f), new Vector3(0.07f, 0.07f, 0.03f), mWinLit, false);
            liftPanel[fl] = PodOrigin + new Vector3(1.35f, fy + 1.25f, 9.7f);
            var bgo = new GameObject("LiftBlocker" + fl);
            bgo.transform.SetParent(pod, false);
            bgo.transform.localPosition = new Vector3(0f, fy + 1.1f, 10.13f);
            var bc = bgo.AddComponent<BoxCollider>(); bc.size = new Vector3(1.8f, 2.2f, 0.1f);
            liftBlocker[fl] = bc;
        }

        // === кабина лифта ===
        var cabin = new GameObject("LiftCabin").transform;
        cabin.SetParent(pod, false);
        liftCabinBase = new Vector3(0f, 0f, 11.05f);
        cabin.localPosition = liftCabinBase;
        liftCabin = cabin;
        var cabMat = new Material(mRust);
        Cube(cabin, new Vector3(0f, -0.05f, 0f), new Vector3(1.9f, 0.1f, 1.55f), TiledMat(mPodFloor, 1.9f, 1.55f, 1.6f), true);
        Cube(cabin, new Vector3(0f, 1.1f, 0.735f), new Vector3(1.9f, 2.2f, 0.08f), cabMat, true);
        Cube(cabin, new Vector3(-0.92f, 1.1f, 0f), new Vector3(0.08f, 2.2f, 1.55f), cabMat, true);
        Cube(cabin, new Vector3(0.92f, 1.1f, 0f), new Vector3(0.08f, 2.2f, 1.55f), cabMat, true);
        Cube(cabin, new Vector3(0f, 2.2f, 0f), new Vector3(1.9f, 0.08f, 1.55f), cabMat, false);
        Cube(cabin, new Vector3(0f, 2.14f, 0f), new Vector3(0.3f, 0.04f, 0.3f), mWinLit, false);
        var clgo = new GameObject("CabinLight");
        clgo.transform.SetParent(cabin, false);
        clgo.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        var cl = clgo.AddComponent<Light>();
        cl.type = LightType.Point; cl.color = new Color(1f, 0.87f, 0.65f);
        cl.intensity = 1.6f; cl.range = 4.5f; cl.shadows = LightShadows.None;
        liftDoorL = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        liftDoorL.SetParent(cabin, false);
        liftDoorL.localPosition = new Vector3(-0.45f, 1.1f, -0.77f);
        liftDoorL.localScale = new Vector3(0.9f, 2.2f, 0.05f);
        liftDoorL.GetComponent<Renderer>().sharedMaterial = mRust;
        liftDoorR = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        liftDoorR.SetParent(cabin, false);
        liftDoorR.localPosition = new Vector3(0.45f, 1.1f, -0.77f);
        liftDoorR.localScale = new Vector3(0.9f, 2.2f, 0.05f);
        liftDoorR.GetComponent<Renderer>().sharedMaterial = mRust;
        ApplyLiftDoors();

        // === лестница: 7 маршей друг над другом (перед → зад), лёгкие ступени ===
        int steps = 18;
        float rise = PodF2Y / steps;
        for (int k = 0; k < PodFloors - 1; k++)
        {
            float y0 = k * PodF2Y;
            for (int i = 0; i < steps; i++)
            {
                float top = y0 + (i + 1) * rise;
                Cube(pod, new Vector3(2.0f, top - rise * 0.5f, 2.1f + i * 0.4f), new Vector3(1.85f, rise, 0.4f), TiledMat(mPodCeil, 1.85f, 0.4f, 1.2f), true);
            }
        }
        // перила у проёма на этажах 2..8
        for (int k = 1; k < PodFloors; k++)
        {
            float fy = k * PodF2Y;
            float rY = fy + 0.95f;
            Cube(pod, new Vector3(0.99f, rY, 5.5f), new Vector3(0.05f, 0.05f, 7.15f), mRust, true);
            Cube(pod, new Vector3(0.99f, fy + 0.5f, 5.5f), new Vector3(0.04f, 0.04f, 7.15f), mRust, false);
            foreach (float pz in new float[] { 2.0f, 4.2f, 6.4f, 8.6f, 9.07f })
                Cube(pod, new Vector3(0.99f, fy + 0.475f, pz), new Vector3(0.05f, 0.95f, 0.05f), mRust, false);
        }
        // на верхнем этаже — ещё и с переднего края проёма
        {
            float fy = (PodFloors - 1) * PodF2Y;
            float rY = fy + 0.95f;
            Cube(pod, new Vector3(2.02f, rY, 1.93f), new Vector3(2.1f, 0.05f, 0.05f), mRust, true);
            Cube(pod, new Vector3(2.02f, fy + 0.5f, 1.93f), new Vector3(2.1f, 0.04f, 0.04f), mRust, false);
            foreach (float px in new float[] { 1.0f, 2.05f, 3.05f })
                Cube(pod, new Vector3(px, fy + 0.475f, 1.93f), new Vector3(0.05f, 0.95f, 0.05f), mRust, false);
        }

        // === двери квартир (по 3 на этаж) с чёрной пустотой за полотном ===
        for (int k = 0; k < PodFloors; k++)
        {
            float fy = PodFloorY(k);
            for (int s = 0; s < 3; s++)
            {
                int flat = k * 3 + s + 1;
                var ad = new AptDoor(); ad.flat = flat; ad.floor = k; ad.slot = s;
                var hgo = new GameObject("AptHinge_" + flat).transform;
                hgo.SetParent(pod, false);
                if (s < 2)
                {
                    float zc = s == 0 ? 3.2f : 6.8f;
                    Cube(pod, new Vector3(-2.99f, fy + 1.1f, zc), new Vector3(0.06f, 2.34f, 1.46f), mConcrete, false);
                    Cube(pod, new Vector3(-2.955f, fy + 1.1f, zc), new Vector3(0.01f, 2.2f, 1.3f), mBlack, false);
                    hgo.localPosition = new Vector3(-2.96f, fy + 1.1f, zc - 0.65f);
                    hgo.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    ad.openRot = hgo.localRotation * Quaternion.Euler(0f, 90f, 0f);
                    ad.outside = PodOrigin + new Vector3(-2.0f, fy + 0.1f, zc);
                    ad.yaw = 270f;
                    ad.center = PodOrigin + new Vector3(-2.96f, fy + 1.1f, zc);
                }
                else
                {
                    Cube(pod, new Vector3(-1.9f, fy + 1.1f, 0.0f), new Vector3(1.46f, 2.34f, 0.06f), mConcrete, false);
                    Cube(pod, new Vector3(-1.9f, fy + 1.1f, 0.035f), new Vector3(1.3f, 2.2f, 0.01f), mBlack, false);
                    hgo.localPosition = new Vector3(-2.55f, fy + 1.1f, 0.03f);
                    hgo.localRotation = Quaternion.identity;
                    ad.openRot = Quaternion.Euler(0f, -90f, 0f);
                    ad.outside = PodOrigin + new Vector3(-1.9f, fy + 0.1f, 1.4f);
                    ad.yaw = 0f;
                    ad.center = PodOrigin + new Vector3(-1.9f, fy + 1.1f, 0.03f);
                }
                ad.hinge = hgo; ad.closedRot = hgo.localRotation;
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leaf.transform.SetParent(hgo, false);
                leaf.transform.localPosition = new Vector3(0.65f, 0f, 0f);
                leaf.transform.localScale = new Vector3(1.3f, 2.2f, 0.08f);
                leaf.GetComponent<Renderer>().sharedMaterial = mDoor;
                var lc = leaf.GetComponent<Collider>(); if (lc != null) Destroy(lc);
                aptDoors.Add(ad);
            }
        }

        // === квартира 100 — выход (8 этаж, правая стена у лифта) ===
        {
            float fy = PodFloorY(PodFloors - 1);
            float zc = 9.65f;
            Cube(pod, new Vector3(2.99f, fy + 1.1f, zc), new Vector3(0.06f, 2.34f, 1.46f), mConcrete, false);
            Cube(pod, new Vector3(2.955f, fy + 1.1f, zc), new Vector3(0.01f, 2.2f, 1.3f), mBlack, false);
            Cube(pod, new Vector3(2.93f, fy + 2.42f, zc), new Vector3(0.04f, 0.24f, 1.1f), mWinLit, false);
            var g100 = new GameObject("Exit100Hinge").transform;
            g100.SetParent(pod, false);
            g100.localPosition = new Vector3(2.96f, fy + 1.1f, zc - 0.65f);
            g100.localRotation = Quaternion.Euler(0f, -90f, 0f);
            exit100Hinge = g100;
            exit100Closed = g100.localRotation;
            exit100Open = exit100Closed * Quaternion.Euler(0f, -90f, 0f);
            var leaf100 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf100.transform.SetParent(g100, false);
            leaf100.transform.localPosition = new Vector3(0.65f, 0f, 0f);
            leaf100.transform.localScale = new Vector3(1.3f, 2.2f, 0.08f);
            leaf100.GetComponent<Renderer>().sharedMaterial = mDoor;
            var lc100 = leaf100.GetComponent<Collider>(); if (lc100 != null) Destroy(lc100);
            exit100Center = PodOrigin + new Vector3(2.96f, fy + 1.1f, zc);
        }
    }

    void AddPodPipe(Transform pod, float y)
    {
        var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pipe.transform.SetParent(pod, false);
        pipe.transform.localPosition = new Vector3(-2.72f, y, 5f);
        pipe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        pipe.transform.localScale = new Vector3(0.12f, 5f, 0.12f);
        pipe.GetComponent<Renderer>().sharedMaterial = mRust;
        var pc2 = pipe.GetComponent<Collider>(); if (pc2 != null) Destroy(pc2);
    }

    // --- лифт -------------------------------------------------------------------

    float PodFloorY(int fl) { return fl * PodF2Y; }

    int PodPlayerFloor(Vector3 p)
    {
        return Mathf.Clamp(Mathf.RoundToInt((p.y - PodOrigin.y) / PodF2Y), 0, PodFloors - 1);
    }

    Vector3 LiftCabinWorld() { return PodOrigin + liftCabin.localPosition; }

    bool PlayerInCabin(Vector3 p)
    {
        if (liftCabin == null) return false;
        Vector3 c = LiftCabinWorld();
        float dx = p.x - c.x, dz = p.z - c.z;
        return Mathf.Abs(dx) < 0.88f && dz > -0.88f && dz < 0.8f && Mathf.Abs(p.y - c.y) < 1.2f;
    }

    bool PlayerInLiftDoorway(Vector3 p)
    {
        if (liftCabin == null) return false;
        Vector3 c = LiftCabinWorld();
        float dx = p.x - c.x, dz = p.z - c.z;
        return Mathf.Abs(dx) < 1.05f && dz >= -1.35f && dz <= -0.85f;
    }

    int PodLiftPanelNear(Vector3 p)
    {
        int res = -1; float best = 1.75f;
        for (int fl = 0; fl < PodFloors; fl++)
        {
            float dpan = new Vector2(p.x - liftPanel[fl].x, p.z - liftPanel[fl].z).magnitude;
            if (dpan < best && Mathf.Abs(p.y - (PodOrigin.y + PodFloorY(fl))) < 1.3f) { best = dpan; res = fl; }
        }
        return res;
    }

    void ApplyLiftDoors()
    {
        if (liftDoorL == null) return;
        float off = 0.86f * liftDoorT;
        var lp = liftDoorL.localPosition; lp.x = -0.45f - off; liftDoorL.localPosition = lp;
        var rp = liftDoorR.localPosition; rp.x = 0.45f + off; liftDoorR.localPosition = rp;
        UpdateLiftBlockers();
    }

    void UpdateLiftBlockers()
    {
        bool openAtFloor = liftState == 1 || liftState == 2 || liftState == 3;
        for (int fl = 0; fl < PodFloors; fl++)
            if (liftBlocker[fl] != null) liftBlocker[fl].enabled = !(openAtFloor && liftFloor == fl);
    }

    void UpdateLift(float dt)
    {
        if (liftCabin == null) return;
        switch (liftState)
        {
            case 1:
                liftDoorT = Mathf.Min(1f, liftDoorT + dt / 0.55f);
                ApplyLiftDoors();
                if (liftDoorT >= 1f)
                {
                    liftState = 2; liftOpenTimer = 0f;
                    if (liftRideWithPlayer)
                    {
                        liftRideWithPlayer = false;
                        if (!testMode) pc.frozen = false;
                        PlayOne(clipDing, 0.5f);
                        Toast("Этаж " + (liftFloor + 1) + (!allOrdersDone && liftFloor == orderFloor ? " — здесь заказ" : (allOrdersDone && liftFloor == PodFloors - 1 ? " — здесь выход" : "")));
                    }
                }
                break;
            case 2:
                liftOpenTimer += dt;
                if (liftOpenTimer > 2.8f)
                {
                    Vector3 pp = playerGo.transform.position;
                    if (!PlayerInCabin(pp) && !PlayerInLiftDoorway(pp))
                    { liftTarget = liftFloor; liftState = 3; liftOpenTimer = 0f; }
                }
                break;
            case 3:
                if (liftDoorT >= 1f && clipLiftDoor != null) PlayClip(clipLiftDoor, 0.35f);
                liftDoorT = Mathf.Max(0f, liftDoorT - dt / 0.55f);
                ApplyLiftDoors();
                if (liftDoorT <= 0f)
                {
                    if (liftTarget != liftFloor)
                    {
                        Vector3 pp = playerGo.transform.position;
                        bool inside = PlayerInCabin(pp);
                        liftRideWithPlayer = inside;
                        if (inside) { liftRideOffsetY = pp.y - LiftCabinWorld().y; pc.frozen = true; }
                        liftMoveT = 0f;
                        liftMoveDur = 0.7f + 0.3f * Mathf.Abs(liftTarget - liftFloor);
                        liftState = 4; UpdateLiftBlockers();
                    }
                    else { liftState = 0; UpdateLiftBlockers(); }
                }
                break;
            case 4:
                liftMoveT += dt;
                float k = Mathf.Clamp01(liftMoveT / liftMoveDur);
                float s = k * k * (3f - 2f * k);
                float y = Mathf.Lerp(PodFloorY(liftFloor), PodFloorY(liftTarget), s);
                liftCabin.localPosition = liftCabinBase + new Vector3(0f, y, 0f);
                if (liftRideWithPlayer)
                {
                    Vector3 pp = playerGo.transform.position;
                    playerGo.transform.position = new Vector3(pp.x, PodOrigin.y + y + liftRideOffsetY, pp.z);
                }
                if (k >= 1f)
                {
                    liftFloor = liftTarget;
                    if (liftRideWithPlayer)
                    {
                        Vector3 pp = playerGo.transform.position;
                        TeleportPlayer(new Vector3(pp.x, PodOrigin.y + y + liftRideOffsetY, pp.z), playerGo.transform.eulerAngles.y);
                    }
                    liftState = 1;
                }
                break;
        }
    }

    // --- квартира: интерьер, хлам, аномалии ---------------------------------------

    void AddAnomaly(Transform apt, int type, System.Random rnd, int idx)
    {
        var g = new GameObject("Anomaly_" + type).transform;
        g.SetParent(apt, false);
        float H = 2.8f;
        float ax = -2.9f + (float)rnd.NextDouble() * 5.8f;
        float az = 3.2f + (float)rnd.NextDouble() * 6.0f;
        string name; Vector3 anchorPos;
        var fabric = Tint(mConcrete, new Color(0.45f, 0.32f, 0.28f));
        var wood = Tint(mDoor, new Color(0.62f, 0.45f, 0.3f));
        var white = Tint(mConcrete, new Color(0.82f, 0.82f, 0.78f));
        var red = Tint(mConcrete, new Color(0.5f, 0.16f, 0.14f));
        switch (type)
        {
            case 0:
                name = "Кран на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(180f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.15f, 0f), new Vector3(0.05f, 0.3f, 0.05f), Vector3.zero, mRust);
                BoxR(g, new Vector3(0.16f, 0.28f, 0f), new Vector3(0.32f, 0.05f, 0.05f), Vector3.zero, mRust);
                BoxR(g, new Vector3(0.3f, 0.23f, 0f), new Vector3(0.05f, 0.12f, 0.05f), Vector3.zero, mRust);
                BoxR(g, new Vector3(0f, 0.02f, 0f), new Vector3(0.22f, 0.04f, 0.22f), Vector3.zero, mRust);
                break;
            case 1:
                name = "Диван на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(180f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.24f, 0f), new Vector3(2.0f, 0.48f, 0.85f), Vector3.zero, fabric);
                BoxR(g, new Vector3(0f, 0.64f, 0.33f), new Vector3(2.0f, 0.55f, 0.2f), Vector3.zero, fabric);
                BoxR(g, new Vector3(-0.95f, 0.34f, 0f), new Vector3(0.2f, 0.55f, 0.85f), Vector3.zero, fabric);
                BoxR(g, new Vector3(0.95f, 0.34f, 0f), new Vector3(0.2f, 0.55f, 0.85f), Vector3.zero, fabric);
                break;
            case 2:
                name = "Стол на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(180f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.74f, 0f), new Vector3(1.4f, 0.06f, 0.85f), Vector3.zero, wood);
                BoxR(g, new Vector3(-0.6f, 0.36f, 0.35f), new Vector3(0.06f, 0.72f, 0.06f), Vector3.zero, wood);
                BoxR(g, new Vector3(0.6f, 0.36f, 0.35f), new Vector3(0.06f, 0.72f, 0.06f), Vector3.zero, wood);
                BoxR(g, new Vector3(-0.6f, 0.36f, -0.35f), new Vector3(0.06f, 0.72f, 0.06f), Vector3.zero, wood);
                BoxR(g, new Vector3(0.6f, 0.36f, -0.35f), new Vector3(0.06f, 0.72f, 0.06f), Vector3.zero, wood);
                break;
            case 3:
                name = "Стул на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(180f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.05f, 0.42f), Vector3.zero, wood);
                BoxR(g, new Vector3(0f, 0.72f, 0.2f), new Vector3(0.42f, 0.5f, 0.05f), Vector3.zero, wood);
                break;
            case 4:
                name = "Холодильник на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(180f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.9f, 0f), new Vector3(0.62f, 1.78f, 0.62f), Vector3.zero, white);
                break;
            case 5:
                name = "Люстра на полу";
                anchorPos = new Vector3(ax, 0f, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(90f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.3f, 0f), new Vector3(0.04f, 0.6f, 0.04f), Vector3.zero, mRust);
                BoxR(g, new Vector3(0f, 0.75f, 0f), new Vector3(0.4f, 0.12f, 0.2f), Vector3.zero, mWinLit);
                break;
            case 6:
                name = "Ковёр на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(0f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, -0.02f, 0f), new Vector3(1.9f, 0.03f, 1.4f), Vector3.zero, red, false);
                break;
            default:
                name = "Дверь на потолке";
                anchorPos = new Vector3(ax, H, az);
                g.localPosition = anchorPos; g.localRotation = Quaternion.Euler(180f, (float)rnd.Next(0, 360), 0f);
                BoxR(g, new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.08f, 2.0f), Vector3.zero, wood);
                break;
        }
        // тип поломки и нужный инструмент (слоты: 2 Ключ, 3 Тряпка, 4 Изолента, 5 Лом, 7 Вантуз, 8 Трос)
        string[] faults = { "Течь", "Сырость", "Перекос", "Перекос", "Засор", "Замыкание", "Засор", "Заклинило" };
        int[] need = { 2, 3, 5, 5, 7, 4, 8, 5 };
        var an = new AptAnomaly();
        an.name = name;
        an.fault = faults[type];
        an.needSlot = need[type];
        an.pos = AptOrigin + anchorPos;
        an.found = false;
        an.stateIndex = idx;
        an.go = g.gameObject;
        if (idx >= 0 && idx < orderAnomalyFound.Length && orderAnomalyFound[idx])
        {
            an.found = true;
            g.gameObject.SetActive(false);
        }
        anomalies.Add(an);
    }

    void BuildApartment(int flat)
    {
        if (aptRoot != null) Destroy(aptRoot.gameObject);
        aptExitHinge = null;
        anomalies.Clear();
        pickups.Clear();
        trashBags.Clear();
        meterObj = null;
        silhouette = null;
        npc = null;
        aptFlat = flat;
        var apt = new GameObject("Apartment_" + flat).transform;
        apt.SetParent(dynamicRoot, false);
        apt.position = AptOrigin;
        aptRoot = apt;
        // сид заказа: пока заказ активен, квартира каждый раз одна и та же (нельзя выйти и зайти, чтобы перекрутить)
        var rnd = new System.Random(orderSeed);
        orderPickupCounter = 0;

        var wallBase = ((orderSeed & 1) == 1) ? mAptWall2 : mAptWall;
        var wallMat = new Material(wallBase); wallMat.SetTextureScale("_BaseMap", new Vector2(2.8f, 1.35f));
        float H = 2.8f;
        float XW = 4.2f;    // полуширина комнаты
        float ZL = 10.6f;   // длина комнаты

        var flMat = new Material(mPodFloor);
        flMat.SetTextureScale("_BaseMap", new Vector2(5.5f, 6.8f));
        flMat.SetColor("_BaseColor", new Color(0.62f, 0.52f, 0.4f, 1f));
        MakeSlabMesh(apt, "AptFloor", 0f, 0.12f, -XW - 0.2f, XW + 0.2f, -0.25f, ZL + 0.3f, 0f, 0f, 0f, 0f, flMat, 1.6f, true);
        MakeSlabMesh(apt, "AptCeil", H + 0.12f, 0.12f, -XW - 0.2f, XW + 0.2f, -0.25f, ZL + 0.3f, 0f, 0f, 0f, 0f, mPodCeil, 2.6f, false);
        // стены
        Cube(apt, new Vector3(-XW - 0.1f, H * 0.5f, ZL * 0.5f), new Vector3(0.2f, H, ZL + 0.3f), wallMat, true);
        Cube(apt, new Vector3(XW + 0.1f, H * 0.5f, ZL * 0.5f), new Vector3(0.2f, H, ZL + 0.3f), wallMat, true);
        Cube(apt, new Vector3(0f, H * 0.5f, ZL + 0.1f), new Vector3(XW * 2f + 0.4f, H, 0.2f), wallMat, true);
        Cube(apt, new Vector3(-3.45f, H * 0.5f, -0.1f), new Vector3(2.1f, H, 0.2f), wallMat, true);
        Cube(apt, new Vector3(1.6f, H * 0.5f, -0.1f), new Vector3(5.6f, H, 0.2f), wallMat, true);
        Cube(apt, new Vector3(-1.8f, 2.5f, -0.1f), new Vector3(1.2f, 0.6f, 0.2f), wallMat, true);
        // чёрная пустота в проёме и дверь на петле
        Cube(apt, new Vector3(-1.8f, 1.05f, -0.21f), new Vector3(1.2f, 2.1f, 0.02f), mBlack, false);
        var h = new GameObject("AptExitHinge").transform;
        h.SetParent(apt, false);
        h.localPosition = new Vector3(-2.4f, 1.05f, -0.06f);
        aptExitHinge = h;
        var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leaf.transform.SetParent(h, false);
        leaf.transform.localPosition = new Vector3(0.6f, 0f, 0f);
        leaf.transform.localScale = new Vector3(1.2f, 2.1f, 0.08f);
        leaf.GetComponent<Renderer>().sharedMaterial = mDoor;
        var lc = leaf.GetComponent<Collider>(); if (lc != null) Destroy(lc);
        aptExitCenter = AptOrigin + new Vector3(-1.8f, 1.05f, 0.35f);
        aptExitSpawn = AptOrigin + new Vector3(-1.8f, 0.1f, 1.25f);

        var wood = Tint(mDoor, new Color(0.62f, 0.45f, 0.3f));
        var fabric = Tint(mConcrete, new Color(0.42f, 0.3f, 0.28f));
        var red = Tint(mConcrete, new Color(0.5f, 0.16f, 0.14f));
        var white = Tint(mConcrete, new Color(0.82f, 0.82f, 0.78f));

        // --- мебель: 3D-модели (Blender FBX из Resources/Models, материалы ремапнуты в билдере) ---
        // диван у задней стены (спиной к стене, лицом в комнату)
        SpawnModel("Models/Mebel/sofa", apt, new Vector3(-2.5f, 0f, 9.15f), 180f);
        // стол и стулья (стулья раскиданы)
        SpawnModel("Models/Mebel/table", apt, new Vector3(0.9f, 0f, 5.0f), 0f);
        var ch1 = new GameObject("Chair1").transform; ch1.SetParent(apt, false);
        ch1.localPosition = new Vector3(0.15f, 0f, 5.05f); ch1.localRotation = Quaternion.Euler(0f, 250f + (float)rnd.Next(-20, 20), 0f);
        SpawnModel("Models/Mebel/chair", ch1, Vector3.zero, 0f);
        var ch2 = new GameObject("Chair2").transform; ch2.SetParent(apt, false);
        ch2.localPosition = new Vector3(2.4f, 0.21f, 6.8f); ch2.localRotation = Quaternion.Euler(90f, 35f + (float)rnd.Next(-20, 20), 0f);
        SpawnModel("Models/Mebel/chair", ch2, Vector3.zero, 0f);
        // шкаф у правой стены
        SpawnModel("Models/Mebel/wardrobe", apt, new Vector3(3.85f, 0f, 9.7f), -90f);
        // холодильник у левой стены
        SpawnModel("Models/Mebel/fridge", apt, new Vector3(-3.85f, 0f, 8.0f), 90f);
        // кухня: умывальник с тумбой и смесителем + плита
        SpawnModel("Models/Santehnika/sink", apt, new Vector3(-3.8f, 0f, 5.6f), 90f);
        SpawnModel("Models/Mebel/stove", apt, new Vector3(3.82f, 0f, 3.0f), -90f);
        // тумба с телевизором
        SpawnModel("Models/Mebel/nightstand", apt, new Vector3(3.85f, 0f, 6.6f), -90f);
        SpawnModel("Models/Mebel/tv", apt, new Vector3(3.82f, 0.63f, 6.6f), -90f);
        // кровать у правой стены
        SpawnModel("Models/Mebel/bed", apt, new Vector3(3.3f, 0f, 2.2f), 0f);
        // ковёр на стене (вертикально)
        SpawnModelQ("Models/Mebel/carpet", apt, new Vector3(-XW + 0.04f, 1.5f, 7.6f), Quaternion.Euler(0f, 0f, 90f));
        // окно на задней стене
        SpawnModel("Models/Mebel/window", apt, new Vector3(1.6f, 0.9f, ZL - 0.13f), 0f);
        // люстра на потолке
        SpawnModel("Models/Mebel/chandelier", apt, new Vector3(0f, H - 0.57f, 5.4f), 0f);
        var al = new GameObject("AptLamp");
        al.transform.SetParent(apt, false);
        al.transform.localPosition = new Vector3(0f, 2.1f, 5.4f);
        var alight = al.AddComponent<Light>();
        alight.type = LightType.Point; alight.color = new Color(1f, 0.78f, 0.55f);
        alight.intensity = 0.62f; alight.range = 9f; alight.shadows = LightShadows.None;
        var al2 = new GameObject("AptLamp2");
        al2.transform.SetParent(apt, false);
        al2.transform.localPosition = new Vector3(-2.4f, 2.3f, 2.2f);
        var alight2 = al2.AddComponent<Light>();
        alight2.type = LightType.Point; alight2.color = new Color(0.55f, 0.62f, 0.85f);
        alight2.intensity = 0.36f; alight2.range = 6.5f; alight2.shadows = LightShadows.None;

        // --- разбросанные вещи ---
        for (int i = 0; i < 26; i++)
        {
            float x = -3.6f + (float)rnd.NextDouble() * 7.2f;
            float z = 1.0f + (float)rnd.NextDouble() * 9.0f;
            int kind = rnd.Next(0, 4);
            Vector3 yaw = new Vector3((float)rnd.Next(-6, 7), (float)rnd.Next(0, 360), (float)rnd.Next(-6, 7));
            if (kind == 0) BoxR(apt, new Vector3(x, 0.008f, z), new Vector3(0.3f, 0.01f, 0.4f), yaw, mPaper, false);
            else if (kind == 1) BoxR(apt, new Vector3(x, 0.13f, z), new Vector3(0.07f, 0.26f, 0.07f), new Vector3(90f, yaw.y, 30f), mWinDark, false);
            else if (kind == 2) BoxR(apt, new Vector3(x, 0.03f, z), new Vector3(0.2f, 0.05f, 0.28f), yaw, wood, false);
            else BoxR(apt, new Vector3(x, 0.06f, z), new Vector3(0.09f, 0.12f, 0.09f), yaw, mRust, false);
        }
        // --- детали: батарея под окном, трубы, лужи, бумажки на стенах ---
        var radMat = Tint(mConcrete, new Color(0.74f, 0.74f, 0.7f));
        var pipeMat = Tint(mConcrete, new Color(0.5f, 0.45f, 0.38f));
        var puddleMat = new Material(mConcrete);
        puddleMat.SetColor("_BaseColor", new Color(0.07f, 0.09f, 0.12f, 1f));
        puddleMat.SetFloat("_Smoothness", 0.92f);
        puddleMat.SetFloat("_Metallic", 0.12f);
        // батарея-модель под окном
        SpawnModel("Models/Santehnika/radiator", apt, new Vector3(1.6f, 0.29f, ZL - 0.16f), 0f);
        BoxR(apt, new Vector3(1.1f, 0.55f, ZL - 0.14f), new Vector3(0.05f, 0.55f, 0.06f), Vector3.zero, pipeMat, false);
        BoxR(apt, new Vector3(1.1f, 0.1f, ZL - 0.14f), new Vector3(0.05f, 0.34f, 0.06f), Vector3.zero, pipeMat, false);
        // стояк в углу и труба под потолком
        BoxR(apt, new Vector3(-XW + 0.09f, 1.4f, ZL - 0.16f), new Vector3(0.08f, 2.8f, 0.08f), Vector3.zero, pipeMat, false);
        BoxR(apt, new Vector3(-XW + 0.09f, 2.64f, ZL * 0.5f), new Vector3(0.08f, 0.08f, ZL - 0.3f), Vector3.zero, pipeMat, false);
        BoxR(apt, new Vector3(-XW + 0.24f, 1.3f, ZL - 0.16f), new Vector3(0.36f, 0.16f, 0.18f), Vector3.zero, mRust, false);
        // лужи на полу (2–3)
        int pn = 2 + rnd.Next(0, 2);
        for (int i = 0; i < pn; i++)
        {
            float px = -3.0f + (float)rnd.NextDouble() * 6.0f;
            float pz = 1.6f + (float)rnd.NextDouble() * 8.0f;
            float sx = 0.5f + (float)rnd.NextDouble() * 0.9f;
            float sz = 0.5f + (float)rnd.NextDouble() * 1.0f;
            BoxR(apt, new Vector3(px, 0.009f, pz), new Vector3(sx, 0.006f, sz), new Vector3(0f, (float)rnd.Next(0, 180), 0f), puddleMat, false);
        }
        // бумажки на стенах
        for (int i = 0; i < 4; i++)
        {
            float pz = 1.5f + (float)rnd.NextDouble() * 8.5f;
            float py = 0.9f + (float)rnd.NextDouble() * 1.0f;
            BoxR(apt, new Vector3(XW - 0.015f, py, pz), new Vector3(0.02f, 0.26f, 0.2f), new Vector3(0f, 0f, (float)rnd.Next(-8, 9)), mPaper, false);
        }
        for (int i = 0; i < 3; i++)
        {
            float px = -3.2f + (float)rnd.NextDouble() * 6.0f;
            float py = 0.9f + (float)rnd.NextDouble() * 1.0f;
            BoxR(apt, new Vector3(px, py, ZL - 0.02f), new Vector3(0.22f, 0.28f, 0.02f), new Vector3(0f, 0f, (float)rnd.Next(-8, 9)), mPaper, false);
        }
        // паутина по углам квартиры
        AddCobweb(apt, new Vector3(-XW + 0.01f, H - 0.02f, ZL - 0.01f), new Vector3(0f, 0f, -1f), new Vector3(1f, 0f, 0f), 0.44f);
        AddCobweb(apt, new Vector3(XW - 0.01f, H - 0.02f, 0.0f), new Vector3(0f, 0f, 1f), new Vector3(-1f, 0f, 0f), 0.36f);
        AddCobweb(apt, new Vector3(-XW + 0.01f, H - 0.02f, 0.0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), 0.3f);

        // --- аномалии: 2 разные из 8 типов, сид заказа; уже починенные скрываются ---
        int a1 = rnd.Next(0, 8);
        int a2;
        do { a2 = rnd.Next(0, 8); } while (a2 == a1);
        AddAnomaly(apt, a1, rnd, 0);
        AddAnomaly(apt, a2, rnd, 1);

        // --- инструменты среди разбросанных вещей (каждый слот хотбара) ---
        rnd.NextDouble(); // (нож в квартирах не спавнится: ножи выпадают только из кейса в меню — см. Account.cs)
        if (rnd.NextDouble() < 0.75) AddPickup(apt, "Ключ", RandFloor(rnd), rnd);
        if (rnd.NextDouble() < 0.60) AddPickup(apt, "Тряпка", RandFloor(rnd), rnd);
        if (rnd.NextDouble() < 0.60) AddPickup(apt, "Изолента", RandFloor(rnd), rnd);
        if (rnd.NextDouble() < 0.60) AddPickup(apt, "Лом", RandFloor(rnd), rnd);
        if (rnd.NextDouble() < 0.45) AddPickup(apt, "Аптечка", RandFloor(rnd), rnd);
        if (rnd.NextDouble() < 0.55) AddPickup(apt, "Вантуз", RandFloor(rnd), rnd);
        if (rnd.NextDouble() < 0.55) AddPickup(apt, "Трос", RandFloor(rnd), rnd);

        // --- буква GUNFIRE: в случайной квартире лежит буква, часть пароля ящика ---
        TryAddGunfireLetter(apt, rnd, flat);

        // --- поручение заказа: мусорные пакеты или счётчик (стояк — в подъезде) ---
        if (orderExtra == 0)
        {
            AddTrashBag(apt, RandFloor(rnd), 0);
            AddTrashBag(apt, RandFloor(rnd), 1);
        }
        else if (orderExtra == 1)
        {
            BuildMeter(apt);
        }

        // жилец в квартире (иногда заражённый)
        BuildNpc(apt, rnd, flat);
    }

    // --- поручения: мусор, счётчик, стояк ---------------------------------------------

    GameObject BuildTrashBagModel(Transform parent)
    {
        var bagDark = Tint(mWinDark, new Color(0.05f, 0.055f, 0.065f));
        var bagMid = Tint(mConcrete, new Color(0.1f, 0.11f, 0.125f));
        var rootGo = new GameObject("BagModel");
        var root = rootGo.transform;
        root.SetParent(parent, false);
        HPart(root, PrimitiveType.Sphere, new Vector3(0f, 0f, 0f), new Vector3(0.30f, 0.34f, 0.28f), new Vector3(0f, 15f, 0f), bagDark);
        HPart(root, PrimitiveType.Sphere, new Vector3(-0.07f, -0.07f, 0.05f), new Vector3(0.20f, 0.22f, 0.20f), new Vector3(10f, 40f, 12f), bagMid);
        HPart(root, PrimitiveType.Sphere, new Vector3(0.08f, -0.05f, -0.04f), new Vector3(0.18f, 0.20f, 0.18f), new Vector3(-12f, 20f, 8f), bagDark);
        HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.07f, 0.035f, 0.07f), Vector3.zero, bagMid);
        HPart(root, PrimitiveType.Sphere, new Vector3(0.015f, 0.225f, 0f), new Vector3(0.075f, 0.055f, 0.075f), Vector3.zero, bagDark);
        return rootGo;
    }

    void AddTrashBag(Transform apt, Vector3 localPos, int idx)
    {
        var g = new GameObject("TrashBag_" + idx).transform;
        g.SetParent(apt, false);
        g.localPosition = localPos;
        g.localRotation = Quaternion.Euler(0f, idx * 57f + 20f, 0f);
        var model = BuildTrashBagModel(g);
        model.transform.localPosition = new Vector3(0f, 0.17f, 0f);
        var tb = new TrashBag();
        tb.pos = AptOrigin + localPos; tb.stateIndex = idx; tb.go = g.gameObject;
        if (orderBagsTaken[idx]) { tb.taken = true; g.gameObject.SetActive(false); }
        trashBags.Add(tb);
    }

    void BuildMeter(Transform apt)
    {
        float XW = 4.2f;
        var mg = new GameObject("Meter").transform;
        mg.SetParent(apt, false);
        mg.localPosition = new Vector3(-XW + 0.05f, 1.55f, 2.5f);
        var body = Tint(mConcrete, new Color(0.5f, 0.52f, 0.55f));
        BoxR(mg, new Vector3(0f, 0f, 0f), new Vector3(0.08f, 0.32f, 0.26f), Vector3.zero, body, false);
        BoxR(mg, new Vector3(0.045f, 0.04f, 0f), new Vector3(0.012f, 0.13f, 0.18f), Vector3.zero, mWinDark, false);
        BoxR(mg, new Vector3(0.05f, -0.09f, 0.09f), new Vector3(0.012f, 0.03f, 0.03f), Vector3.zero, mWinLit, false);
        BoxR(mg, new Vector3(0.02f, -0.22f, 0f), new Vector3(0.03f, 0.14f, 0.03f), Vector3.zero, mRust, false);
        meterPos = AptOrigin + new Vector3(-XW + 0.16f, 1.55f, 2.5f);
        meterObj = mg.gameObject;
    }

    void BuildBagHand()
    {
        bagHandRoot = new GameObject("BagHand").transform;
        bagHandRoot.SetParent(handRoot, false);
        bagHandRoot.localPosition = new Vector3(0f, -0.02f, 0.08f);
        bagHandRoot.localRotation = Quaternion.Euler(12f, 0f, 0f);
        var bagModel = BuildTrashBagModel(bagHandRoot);
        bagModel.transform.localPosition = new Vector3(0f, -0.09f, 0f);
        bagModel.transform.localScale = Vector3.one * 0.82f;
        SetLayerRecursive(bagHandRoot.gameObject, PlayerLayer);
        bagHandRoot.gameObject.SetActive(false);
    }

    void ShowBagInHand(bool show)
    {
        if (bagHandRoot == null) return;
        bagHandRoot.gameObject.SetActive(show);
        if (show)
        {
            if (handRoot != null) handRoot.gameObject.SetActive(true);
            for (int i = 0; i < HotbarSlots; i++) if (slotModels[i] != null) slotModels[i].SetActive(false);
        }
        else
        {
            if (shownSlot >= 0 && shownSlot < HotbarSlots && slotModels[shownSlot] != null && slotOwned[shownSlot]) slotModels[shownSlot].SetActive(true);
        }
    }

    void PickupBag(TrashBag bag)
    {
        if (bag == null || bag.taken || carryingBag) return;
        bag.taken = true;
        if (bag.go != null) bag.go.SetActive(false);
        if (bag.stateIndex >= 0 && bag.stateIndex < orderBagsTaken.Length) orderBagsTaken[bag.stateIndex] = true;
        carryingBag = true;
        ShowBagInHand(true);
        PlayRandOr(paperClips, clipCloth, 0.55f);
        AddDiary("Взял мусорный пакет (кв. " + aptFlat + ") — неси к бакам во дворе");
        Toast("Взял мусорный пакет — неси к бакам во дворе");
        UpdateOrderText();
    }

    void DeliverBag()
    {
        if (!carryingBag) return;
        carryingBag = false;
        orderBagsDelivered++;
        ShowBagInHand(false);
        drawing = true; drawT = 0f;
        PlayClip(clipDoorSlam, 0.6f);
        PlayRandOr(paperClips, clipCloth, 0.5f);
        AddDiary("Мусор выброшен в баки (" + orderBagsDelivered + "/2)");
        if (orderBagsDelivered >= 2) CompleteExtraTask("Мусор вынесен");
        else { Toast("Мусор выброшен (" + orderBagsDelivered + "/2) — за вторым пакетом в кв. " + orderFlat); UpdateOrderText(); }
    }

    void CompleteMeter()
    {
        if (orderTaskDone || orderExtra != 1) return;
        PlayClip(clipSwitch, 0.6f);
        PlayRand(repairClips, 0.4f, 0.9f, 1.1f);
        AddDiary("Показания счётчика записаны: 0" + rng.Next(1000, 9999) + " кВт·ч (кв. " + aptFlat + ")");
        CompleteExtraTask("Показания счётчика записаны");
    }

    void CompleteValve()
    {
        if (orderTaskDone || orderExtra != 2) return;
        PlayRand(repairClips, 0.6f, 0.85f, 1.05f);
        AddDiary("Стояк перекрыт (" + (orderFloor + 1) + " этаж)");
        CompleteExtraTask("Стояк перекрыт");
    }

    void CompleteExtraTask(string toastMsg = null)
    {
        if (orderTaskDone) return;
        orderTaskDone = true;
        money += ExtraReward;
        UpdateMoneyHud();
        UpdateOrderText();
        AddDiary("Поручение выполнено: " + ExtraName() + " · +" + ExtraReward + " ₽");
        Toast((string.IsNullOrEmpty(toastMsg) ? ("Поручение выполнено: " + ExtraName()) : toastMsg) + " · +" + ExtraReward + " ₽");
        PlayOne(clipDing, 0.35f);
        CheckOrderFinish();
    }

    void CheckOrderFinish()
    {
        if (allOrdersDone) return;
        if (foundAnomalies >= orderAnomalies && orderTaskDone) FinishOrder();
    }

    void UpdateValveAnim(float dt)
    {
        for (int k = 0; k < PodFloors; k++)
        {
            if (podValveSpin[k] == null) continue;
            float target = (k == orderFloor && orderExtra == 2 && orderTaskDone) ? 540f : 0f;
            if (Mathf.Abs(podValveAngle[k] - target) > 0.1f)
            {
                podValveAngle[k] = Mathf.MoveTowards(podValveAngle[k], target, dt * 420f);
                podValveSpin[k].localRotation = Quaternion.Euler(0f, 0f, podValveAngle[k]);
            }
        }
    }

    void BuildNpc(Transform apt, System.Random rnd, int flat)
    {
        npc = null;
        double infRoll = rnd.NextDouble();
        bool infected = debugForceInfected || infRoll < GameSettings.InfectedChance;
        var root = new GameObject("Npc").transform;
        root.SetParent(apt, false);
        root.localPosition = new Vector3(-2.6f + (float)rnd.NextDouble() * 5.2f, 0f, 3.4f + (float)rnd.NextDouble() * 5.8f);
        root.localRotation = Quaternion.Euler(0f, 180f + (float)rnd.Next(-40, 40), 0f);

        var coatColor = infected ? new Color(0.22f, 0.26f, 0.2f) : new Color(0.32f + (float)rnd.NextDouble() * 0.22f, 0.3f + (float)rnd.NextDouble() * 0.18f, 0.28f + (float)rnd.NextDouble() * 0.18f);
        var coat = Tint(mConcrete, coatColor);
        var skinCol = infected ? new Color(0.46f, 0.56f, 0.4f) : new Color(0.78f, 0.62f, 0.5f);
        var skin = Tint(mConcrete, skinCol);
        var pants = Tint(mConcrete, infected ? new Color(0.13f, 0.14f, 0.13f) : new Color(0.18f, 0.18f, 0.22f));
        var hair = Tint(mConcrete, new Color(0.11f, 0.09f, 0.08f) + new Color(0f, (float)rnd.NextDouble() * 0.06f, (float)rnd.NextDouble() * 0.03f));
        var shoe = Tint(mConcrete, new Color(0.08f, 0.07f, 0.07f));
        var eyeWhite = Tint(mConcrete, infected ? new Color(0.9f, 0.9f, 0.75f) : new Color(0.86f, 0.84f, 0.8f));
        var eyeGlow = Tint(mWinLit, infected ? new Color(1f, 0.4f, 0.25f) : new Color(0.25f, 0.22f, 0.2f));
        var socket = Tint(mConcrete, new Color(0.07f, 0.06f, 0.06f));
        var mouthMat = Tint(mConcrete, infected ? new Color(0.28f, 0.05f, 0.05f) : new Color(0.45f, 0.24f, 0.22f));

        // корпус — всё, что качается/дышит (выше бёдер)
        var body = new GameObject("Body").transform;
        body.SetParent(root, false);
        body.localPosition = new Vector3(0f, 0.9f, 0f);

        // таз и торс
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f, 0.2f, 0.24f), Vector3.zero, pants);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(0.44f, 0.5f, 0.26f), Vector3.zero, coat);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.53f, 0f), new Vector3(0.5f, 0.16f, 0.29f), Vector3.zero, coat);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.135f), new Vector3(0.05f, 0.44f, 0.02f), Vector3.zero, Tint(mConcrete, coatColor * 0.8f));
        if (infected)
        {
            // горб и рваные пятна на одежде
            HPart(body, PrimitiveType.Sphere, new Vector3(0f, 0.5f, -0.14f), new Vector3(0.38f, 0.3f, 0.24f), new Vector3(15f, 0f, 0f), coat);
            HPart(body, PrimitiveType.Sphere, new Vector3(0.1f, 0.24f, 0.135f), new Vector3(0.16f, 0.2f, 0.02f), new Vector3(0f, 0f, 20f), Tint(mConcrete, new Color(0.12f, 0.14f, 0.1f)));
        }

        // шея и голова
        HPart(body, PrimitiveType.Cylinder, new Vector3(0f, 0.64f, 0f), new Vector3(0.11f, 0.045f, 0.11f), Vector3.zero, skin);
        var head = new GameObject("Head").transform;
        head.SetParent(body, false);
        head.localPosition = new Vector3(0f, 0.7f, 0f);
        HPart(head, PrimitiveType.Sphere, new Vector3(0f, 0.13f, 0f), new Vector3(0.25f, 0.29f, 0.25f), Vector3.zero, skin);
        HPart(head, PrimitiveType.Sphere, new Vector3(0f, 0.23f, -0.025f), new Vector3(0.27f, 0.2f, 0.27f), Vector3.zero, hair);
        HPart(head, PrimitiveType.Sphere, new Vector3(0f, 0.15f, -0.11f), new Vector3(0.24f, 0.25f, 0.12f), Vector3.zero, hair);
        // глазницы, глаза, брови
        for (int s = -1; s <= 1; s += 2)
        {
            HPart(head, PrimitiveType.Sphere, new Vector3(s * 0.056f, 0.145f, 0.098f), new Vector3(infected ? 0.085f : 0.07f, infected ? 0.08f : 0.06f, 0.05f), Vector3.zero, socket);
            HPart(head, PrimitiveType.Sphere, new Vector3(s * 0.056f, 0.145f, 0.112f), new Vector3(infected ? 0.052f : 0.042f, infected ? 0.052f : 0.036f, 0.03f), Vector3.zero, infected ? eyeGlow : eyeWhite);
            if (!infected) HPart(head, PrimitiveType.Sphere, new Vector3(s * 0.056f, 0.143f, 0.125f), new Vector3(0.02f, 0.022f, 0.014f), Vector3.zero, socket);
            HPart(head, PrimitiveType.Cube, new Vector3(s * 0.06f, 0.19f, 0.108f), new Vector3(0.085f, 0.018f, 0.03f), new Vector3(0f, 0f, s * (infected ? 16f : -8f)), hair);
        }
        // нос и рот
        HPart(head, PrimitiveType.Cube, new Vector3(0f, 0.11f, 0.125f), new Vector3(0.038f, 0.06f, 0.05f), new Vector3(-8f, 0f, 0f), skin);
        var mouthGo = HPart(head, PrimitiveType.Cube, new Vector3(0f, 0.045f, 0.112f), new Vector3(infected ? 0.12f : 0.085f, infected ? 0.035f : 0.016f, 0.025f), Vector3.zero, mouthMat);
        Vector3 mouthScale0 = mouthGo.transform.localScale;   // базовая форма рта для анимации открывания

        // руки — шарнир в плече (вращение вокруг X качает руку вперёд-назад)
        var armL = new GameObject("ArmL").transform;
        armL.SetParent(body, false);
        armL.localPosition = new Vector3(-0.27f, 0.55f, 0f);
        HPart(armL, PrimitiveType.Cube, new Vector3(0f, -0.16f, 0f), new Vector3(0.135f, 0.34f, 0.155f), Vector3.zero, coat);
        HPart(armL, PrimitiveType.Cube, new Vector3(0f, -0.45f, 0f), new Vector3(0.115f, 0.28f, 0.13f), Vector3.zero, coat);
        HPart(armL, PrimitiveType.Sphere, new Vector3(0f, -0.62f, 0f), new Vector3(0.105f, 0.13f, 0.1f), Vector3.zero, skin);
        var armR = new GameObject("ArmR").transform;
        armR.SetParent(body, false);
        armR.localPosition = new Vector3(0.27f, 0.55f, 0f);
        HPart(armR, PrimitiveType.Cube, new Vector3(0f, -0.16f, 0f), new Vector3(0.135f, 0.34f, 0.155f), Vector3.zero, coat);
        HPart(armR, PrimitiveType.Cube, new Vector3(0f, -0.45f, 0f), new Vector3(0.115f, 0.28f, 0.13f), Vector3.zero, coat);
        HPart(armR, PrimitiveType.Sphere, new Vector3(0f, -0.62f, 0f), new Vector3(0.105f, 0.13f, 0.1f), Vector3.zero, skin);

        // ноги — шарнир в бедре
        var legL = new GameObject("LegL").transform;
        legL.SetParent(root, false);
        legL.localPosition = new Vector3(-0.105f, 0.9f, 0f);
        HPart(legL, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.155f, 0.44f, 0.175f), Vector3.zero, pants);
        HPart(legL, PrimitiveType.Cube, new Vector3(0f, -0.63f, 0f), new Vector3(0.13f, 0.4f, 0.15f), Vector3.zero, pants);
        HPart(legL, PrimitiveType.Cube, new Vector3(0f, -0.855f, 0.04f), new Vector3(0.14f, 0.09f, 0.25f), Vector3.zero, shoe);
        var legR = new GameObject("LegR").transform;
        legR.SetParent(root, false);
        legR.localPosition = new Vector3(0.105f, 0.9f, 0f);
        HPart(legR, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.155f, 0.44f, 0.175f), Vector3.zero, pants);
        HPart(legR, PrimitiveType.Cube, new Vector3(0f, -0.63f, 0f), new Vector3(0.13f, 0.4f, 0.15f), Vector3.zero, pants);
        HPart(legR, PrimitiveType.Cube, new Vector3(0f, -0.855f, 0.04f), new Vector3(0.14f, 0.09f, 0.25f), Vector3.zero, shoe);

        float sc = 0.94f + (float)rnd.NextDouble() * 0.12f;
        root.localScale = Vector3.one * sc;

        // случайная история жильца, привязанная к его квартире (flat), этажу и заражению
        int fl = flat;
        int flr = (fl - 1) / 3 + 1;            // этаж (1..8)
        int slot = (fl - 1) % 3 + 1;           // квартира на этаже (1..3)
        string whoName = infected ? "заражённый жилец" : "жилец";
        string[] storyIntro = {
            "Я «" + whoName + "» из кв. " + fl + " (" + flr + " этаж, квартира " + slot + ").",
            "Держись, я из " + fl + "-й, на " + flr + " этаже.",
            "Меня зовут... неважно. Кв. " + fl + ", этаж " + flr + "."
        };
        string[] storyBody;
        if (infected)
        {
            storyBody = new[] {
                "Мне всё хуже. Иногда ловишь себя на том, что смотришь в зеркало и не узнаёшь лицо.",
                "Это не болезнь. Дом что-то делает с нами — с этажа на этаж я теряю себя по кусочкам.",
                "Если увидишь меня в коридоре — беги. Я уже не зову это «руками»."
            };
        }
        else
        {
            storyBody = new[] {
                "У меня уже давно что-то не так с сантехникой, но здесь это не просто поломка — дом сам себя чинит и ломает.",
                "Говорят, на " + flr + " этаже квартиры не раз меняют планировку. Моя — " + fl + "-я — сегодня выглядит иначе, чем вчера.",
                "Так странно: аномалии появляются ровно тогда, когда я начинаю верить, что всё наладится.",
                "Сосед сверху говорит, будто у него люстра дышит. Не проверял — страшно."
            };
        }
        string[] storyTail = {
            "Найди, что здесь не так, и, может, мы оба выберемся.",
            "Только не смотри на аномалию слишком долго.",
            "Почини всё — и я расскажу остальное про этот дом."
        };
        var lines = new List<string>();
        lines.Add(storyIntro[rnd.Next(0, storyIntro.Length)]);
        lines.Add(storyBody[rnd.Next(0, storyBody.Length)]);
        lines.Add(storyTail[rnd.Next(0, storyTail.Length)]);
        var n = new NpcInfo();
        n.go = root.gameObject; n.tr = root; n.infected = infected; n.gone = false;
        n.name = (infected ? "Заражённый жилец · кв. " : "Жилец · кв. ") + flat;
        if (infected)
        {
            n.ztype = rnd.Next(0, 4);
            if (n.ztype == 1) { n.zSpeed = 2.7f; n.zDmg = 15f; n.zVision = 8.5f; n.name = "Бегун · кв. " + flat; }
            else if (n.ztype == 2) { n.zSpeed = 1.15f; n.zDmg = 30f; n.zVision = 6.5f; n.name = "Крепыш · кв. " + flat; }
            else if (n.ztype == 3) { n.zSpeed = 2.1f; n.zDmg = 25f; n.zVision = 9.5f; n.name = "Озлобленный · кв. " + flat; }
        }
        n.lines = lines.ToArray();
        n.home = root.localPosition;
        n.state = 0; n.stateT = 0f; n.stunT = 0f;
        n.rig = root; n.body = body; n.head = head;
        n.armL = armL; n.armR = armR; n.legL = legL; n.legR = legR;
        n.mouth = mouthGo.transform; n.mouthScale0 = mouthScale0;
        n.seed = (float)rnd.NextDouble() * 10f;
        if (orderNpcGone) { n.gone = true; root.gameObject.SetActive(false); }
        npc = n;
    }

    void OpenDialog(NpcInfo who)
    {
        dialogOpen = true; dialogMode = 0; dialogIdx = 0;
        dialogLines = who.lines;
        if (dialogPanel != null) dialogPanel.SetActive(true);
        if (dialogName != null) dialogName.text = who.name;
        if (dialogText != null && dialogLines.Length > 0) dialogText.text = dialogLines[0];
    }

    void OpenEndingChoice()
    {
        dialogOpen = true; dialogMode = 1; dialogIdx = 0;
        if (dialogPanel != null) dialogPanel.SetActive(true);
        if (dialogName != null) dialogName.text = "Квартира 100";
        if (dialogText != null)
            dialogText.text = "«Ты дошёл. Дальше — как решишь.»\n[1] Взять ключ и уйти\n[2] Забрать аномалию с собой\n[3] Остаться чинить дом";
    }

    void AdvanceDialog()
    {
        if (dialogMode == 1) return;
        dialogIdx++;
        if (dialogLines == null || dialogIdx >= dialogLines.Length) { CloseDialog(); return; }
        if (dialogText != null) dialogText.text = dialogLines[dialogIdx];
    }

    void CloseDialog()
    {
        dialogOpen = false;
        if (dialogPanel != null) dialogPanel.SetActive(false);
    }

    Vector3 RandFloor(System.Random rnd)
    {
        return new Vector3(-3.2f + (float)rnd.NextDouble() * 6.4f, 0.02f, 1.8f + (float)rnd.NextDouble() * 7.2f);
    }

    void AddPickup(Transform apt, string name, Vector3 localPos, System.Random rnd)
    {
        int slot = SlotByName(name);
        if (slot < 0) slot = 2;
        var g = new GameObject("Pickup_" + name).transform;
        g.SetParent(apt, false);
        g.localPosition = localPos;
        g.localRotation = Quaternion.Euler(0f, (float)rnd.Next(0, 360), 0f);
        var model = BuildItemModel(slot, g);
        model.transform.localPosition = SlotGroundPos[slot];
        model.transform.localRotation = Quaternion.Euler(SlotGroundEuler[slot]);
        var pk = new Pickup();
        pk.name = name; pk.pos = AptOrigin + localPos; pk.taken = false; pk.go = g.gameObject;
        pk.stateIndex = orderPickupCounter++;
        if (pk.stateIndex < orderPickupTaken.Length && orderPickupTaken[pk.stateIndex])
        {
            pk.taken = true;
            g.gameObject.SetActive(false);
        }
        pickups.Add(pk);
    }

    // Буква GUNFIRE: лёгкий зелёный светящийся обломок с меткой. Буква — часть пароля ящика.
    void TryAddGunfireLetter(Transform apt, System.Random rnd, int flat)
    {
        // 7 букв раскиданы по квартирам; каждая буква закреплена за диапазоном квартир.
        // В этой квартире может лежать буква, если ещё не найдена и если совпала случайность.
        if (boxOpened) return;
        int idx = -1;
        int baseFlat = PodFloors * 3; // всего квартир
        bool anyLeft = false;
        for (int i = 0; i < GunfireCode.Length; i++) if (!lettersFound[i]) { anyLeft = true; break; }
        if (!anyLeft) return;
        // каждая буква живёт в своей зоне этажей — чтобы игрок проходил их по ходу заказов
        int zone = Mathf.Clamp((flat - 1) / 3, 0, PodFloors - 1);
        if (rnd.NextDouble() < 0.30)
        {
            idx = zone % GunfireCode.Length;
            if (lettersFound[idx]) idx = -1;
        }
        if (idx < 0) return;

        char letter = GunfireCode[idx];
        var g = new GameObject("Letter_" + letter).transform;
        g.SetParent(apt, false);
        g.localPosition = RandFloor(rnd) + new Vector3(0f, 0.3f, 0f);
        g.localRotation = Quaternion.Euler(0f, (float)rnd.Next(0, 360), 0f);
        // светящаяся плитка
        var glow = GameObject.CreatePrimitive(PrimitiveType.Cube);
        glow.transform.SetParent(g, false);
        glow.transform.localScale = new Vector3(0.28f, 0.05f, 0.28f);
        glow.GetComponent<Renderer>().sharedMaterial = mWinLit;
        // свечение
        var l = new GameObject("LetterLight");
        l.transform.SetParent(g, false);
        l.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        var lc = l.AddComponent<Light>();
        lc.type = LightType.Point; lc.color = new Color(0.3f, 0.9f, 0.35f); lc.intensity = 1.4f; lc.range = 3f; lc.shadows = LightShadows.None;

        var pk = new Pickup();
        pk.name = "Буква " + letter;
        pk.pos = AptOrigin + g.localPosition;
        pk.taken = false;
        pk.go = g.gameObject;
        pk.stateIndex = -1; // не участвует в order pickups
        pk.letterIndex = idx; // помечаем, какую букву даёт
        pickups.Add(pk);
    }

    void UpdateGunfireCrateLights()
    {
        if (boxRoot == null) return;
        for (int i = 0; i < GunfireCode.Length; i++)
        {
            // панель строилась с именами по индексу; прокрутим всех детей кубов — обновим свет
            var cell = boxRoot.Find("Cell_" + i);
            if (cell != null) cell.GetComponent<Renderer>().sharedMaterial = lettersFound[i] ? mWinLit : mWinDark;
        }
    }

    IEnumerator OpenHingeTo(Transform hinge, Quaternion to, float dur)
    {
        if (hinge == null) yield break;
        float t = 0f;
        Quaternion from = hinge.localRotation;
        while (t < dur)
        {
            t += Time.deltaTime;
            hinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur)));
            yield return null;
        }
        hinge.localRotation = to;
    }

    IEnumerator EnterApartmentRoutine(AptDoor d)
    {
        entering = true; interactText.text = ""; pc.frozen = true;
        if (clipDoorOpen != null) PlayClip(clipDoorOpen, 0.5f);
        yield return OpenHingeTo(d.hinge, d.openRot, 0.45f);
        yield return new WaitForSecondsRealtime(0.35f);
        var f = ScreenFade.Ensure(); bool done = false;
        f.FadeOut(0.5f, () => done = true);
        while (!done) yield return null;
        BuildApartment(orderFlat);
        inApartment = true; inPod = false;
        aptReturnPos = d.outside; aptReturnYaw = d.yaw;
        TeleportPlayer(aptExitSpawn, 33f);
        pc.SetPitch(0f);
        d.hinge.localRotation = d.closedRot;
        ApplyFog();
        if (locText != null) locText.text = "посёлок Вычегодский · кв. " + aptFlat;
        if (!testMode) pc.frozen = false;
        f.FadeIn(0.6f);
        yield return new WaitForSecondsRealtime(0.65f);
        entering = false;
    }

    IEnumerator ExitApartmentRoutine()
    {
        entering = true; interactText.text = ""; pc.frozen = true;
        if (clipDoorClose != null) PlayClip(clipDoorClose, 0.5f);
        yield return OpenHingeTo(aptExitHinge, Quaternion.Euler(0f, -95f, 0f), 0.4f);
        yield return new WaitForSecondsRealtime(0.3f);
        var f = ScreenFade.Ensure(); bool done = false;
        f.FadeOut(0.5f, () => done = true);
        while (!done) yield return null;
        inApartment = false; inPod = true;
        // зомби в квартире успокаивается и возвращается на своё место
        if (npc != null && npc.infected && !npc.gone && npc.go != null)
        {
            npc.state = 0; npc.stateT = 0f; npc.lostT = 0f; npc.stunT = 0f;
            npc.go.transform.localPosition = npc.home;
        }
        if (aptExitHinge != null) aptExitHinge.localRotation = Quaternion.identity;
        TeleportPlayer(aptReturnPos, aptReturnYaw);
        pc.SetPitch(0f);
        ApplyFog();
        if (!testMode) pc.frozen = false;
        f.FadeIn(0.6f);
        yield return new WaitForSecondsRealtime(0.65f);
        entering = false;
        AutoSave();
    }

    // --- хотбар 1–9 и предметы в руке ----------------------------------------------

    int SlotByName(string n)
    {
        for (int i = 0; i < HotbarSlots; i++) if (SlotNames[i] == n) return i;
        return -1;
    }

    void InitHotbar()
    {
        slotOwned[0] = true;
        BuildHand();
        BuildBagHand();
        for (int i = 0; i < HotbarSlots; i++) slotModels[i] = BuildSlotModel(i);
        ApplyKnifeSlot();
        hbSlot = 0;
        ShowSlotInstant(0);
        hbPrevYaw = playerGo.transform.eulerAngles.y;
        hbPrevPitch = pc.GetPitch();
        RefreshHotbar();
    }

    GameObject BuildSlotModel(int slot)
    {
        var m = BuildItemModel(slot, itemHolder);
        SetLayerRecursive(m, PlayerLayer);
        m.SetActive(false);
        return m;
    }

    // ГЛАВНОЕ: слот 2 «Нож» показывает ТОЛЬКО выбранный нож из коллекции (получен из кейса в меню).
    // Пока нож не выпал из кейса — слот закрыт, в руке пусто.
    void ApplyKnifeSlot()
    {
        string key = KnifeModels.CurrentKey();
        if (string.IsNullOrEmpty(key))
        {
            GameState.SelectedKnife = "";
            slotKnifeKey = "";
            if (SlotLabels.Length > 1) SlotLabels[1] = "НОЖ";
            if (SlotNames.Length > 1) SlotNames[1] = "Нож";
            slotOwned[1] = false;
            hasKnife = false;
            if (slotModels[1] != null) { slotModels[1].SetActive(false); Destroy(slotModels[1]); slotModels[1] = null; }
            var lockedRoot = BuildItemModel(1, itemHolder);
            SetLayerRecursive(lockedRoot, PlayerLayer);
            lockedRoot.SetActive(false);
            slotModels[1] = lockedRoot;
            if (shownSlot == 1) ShowSlotInstant(0);
            Debug.Log("[KNIFE] slot2=locked (no owned knife)");
            return;
        }
        GameState.SelectedKnife = key;
        string label = KnifeModels.HotbarLabel(key);
        slotKnifeKey = key;
        if (SlotLabels.Length > 1) SlotLabels[1] = label;
        if (SlotNames.Length > 1) SlotNames[1] = "Нож";
        slotOwned[1] = true;
        hasKnife = true;
        if (slotModels[1] != null) { slotModels[1].SetActive(false); Destroy(slotModels[1]); slotModels[1] = null; }
        var root = new GameObject("Item_Knife_" + key).transform;
        root.SetParent(itemHolder, false);
        var kn = KnifeModels.Spawn(key, root);
        if (kn == null)
        {
            // модель не нашлась — старый процедурный нож
            root.gameObject.SetActive(false); Destroy(root.gameObject);
            root = BuildItemModel(1, itemHolder).transform;
        }
        else
        {
            // FBX: рукоять +X, клинок -X, толщина по Z. Поворот -90° вокруг Z: клинок вверх (+Y), рукоять вниз (-Y).
            // Крупнее, чтобы нож хорошо читался в руке от первого лица.
            kn.transform.localPosition = new Vector3(0f, 0.095f, 0f);
            kn.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            kn.transform.localScale = Vector3.one * 1.45f;
        }
        SetLayerRecursive(root.gameObject, PlayerLayer);
        root.gameObject.SetActive(false);
        slotModels[1] = root.gameObject;
        if (shownSlot == 1)
        {
            root.gameObject.SetActive(true);
            itemHolder.localPosition = SlotHandPos[1];
            itemHolder.localRotation = Quaternion.Euler(SlotHandEuler[1]);
        }
        Debug.Log("[KNIFE] slot2=" + key + " label=" + SlotLabels[1] + " owned=" + slotOwned[1] + " model=" + (kn != null));
    }

    void RefreshHotbar()
    {
        if (hotbarBg == null) return;
        for (int i = 0; i < HotbarSlots; i++)
        {
            bool sel = i == hbSlot;
            bool owned = slotOwned[i];
            if (hotbarBg[i] != null)
                hotbarBg[i].color = sel ? new Color(0.30f, 0.21f, 0.09f, 0.96f)
                    : (owned ? new Color(0.07f, 0.08f, 0.09f, 0.88f) : new Color(0.05f, 0.05f, 0.06f, 0.5f));
            if (hotbarAccent[i] != null)
                hotbarAccent[i].color = sel ? new Color(1f, 0.72f, 0.34f, 1f)
                    : (owned ? new Color(0.5f, 0.45f, 0.32f, 0.75f) : new Color(0.25f, 0.25f, 0.25f, 0.35f));
            if (hotbarNum[i] != null)
                hotbarNum[i].color = sel ? new Color(1f, 0.86f, 0.55f, 1f) : new Color(0.85f, 0.78f, 0.6f, owned ? 0.9f : 0.45f);
            if (hotbarLabel[i] != null)
            {
                hotbarLabel[i].color = sel ? new Color(1f, 0.95f, 0.85f, 1f)
                    : (owned ? new Color(0.86f, 0.84f, 0.78f, 0.92f) : new Color(0.62f, 0.6f, 0.56f, 0.45f));
                hotbarLabel[i].text = SlotLabels[i];
            }
        }
    }

    bool DigitPressed(int i)
    {
        var kb = Keyboard.current;
        if (kb == null) return false;
        switch (i)
        {
            case 0: return kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
            case 1: return kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
            case 2: return kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame;
            case 3: return kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame;
            case 4: return kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame;
            case 5: return kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame;
            case 6: return kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame;
            case 7: return kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame;
            case 8: return kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame;
            case 9: return kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame;
        }
        return false;
    }

    void UpdateG22Input()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        // перезарядка — R
        if (kb != null && kb.rKey.wasPressedThisFrame) StartG22Reload();
        // прицел — зажать ПКМ
        if (!pistolReloading && mouse != null) pistolAiming = mouse.rightButton.isPressed;
        UpdateG22(Time.deltaTime);
    }

    void StartG22Reload()
    {
        if (pistolReloading) return;
        if (pistolMag >= pistolAmmo)
        {
            Toast("Магазин полон");
            return;
        }
        if (pistolMag <= 0 && pistolChambered) { pistolChambered = true; } // пустой магазин: сначала дослать
        pistolReloading = true;
        pistolReloadEndAt = Time.time + 1.6f;
        PlayOne(clipRepair, 0.7f);
        Toast("Перезарядка…");
    }

    void UpdateG22(float dt)
    {
        if (pc == null) return;
        // завершение перезарядки
        if (pistolReloading && Time.time >= pistolReloadEndAt)
        {
            int need = pistolAmmo - pistolMag;
            pistolMag = pistolAmmo;
            pistolChambered = true;
            pistolReloading = false;
            PlayOne(clipTap, 0.7f);
            RefreshHotbar();
            Toast("Магазин заряжен: " + pistolMag + "/" + pistolAmmo);
        }
        // затухание отдачи камеры (положительная отдача — вверх, плавно возвращается к 0)
        if (pc != null && Mathf.Abs(pc.recoilOffset) > 0.001f)
        {
            float k = Mathf.Clamp01(dt * 7f);
            pc.recoilOffset -= pc.recoilOffset * k;
            if (Mathf.Abs(pc.recoilOffset) < 0.02f) pc.recoilOffset = 0f;
        }
        // дульная вспышка
        if (pistolShotFlasht > Time.time)
        {
            SetPistolMuzzle(true);
        }
        else
        {
            SetPistolMuzzle(false);
        }
        // прицельная поза (рука ближе, слегка выше)
        if (pistolAiming && itemHolder != null && shownSlot == 9)
        {
            Vector3 ta = new Vector3(0f, 0.02f, -0.02f);
            itemHolder.localPosition = Vector3.Lerp(itemHolder.localPosition, SlotHandPos[9] + ta, Mathf.Clamp01(dt * 10f));
        }
        else if (itemHolder != null && shownSlot == 9)
        {
            itemHolder.localPosition = Vector3.Lerp(itemHolder.localPosition, SlotHandPos[9], Mathf.Clamp01(dt * 6f));
        }
    }

    void SetPistolMuzzle(bool on)
    {
        if (!on)
        {
            if (pistolMuzzleLight != null) pistolMuzzleLight.enabled = false;
            return;
        }
        if (pistolMuzzleLight == null && itemHolder != null)
        {
            var go = new GameObject("PistolMuzzleLight");
            go.transform.SetParent(itemHolder, false);
            go.transform.localPosition = new Vector3(0f, 0.23f, 0f);
            pistolMuzzleLight = go.AddComponent<Light>();
            pistolMuzzleLight.type = LightType.Point;
            pistolMuzzleLight.color = new Color(1f, 0.85f, 0.5f);
            pistolMuzzleLight.range = 9f;
            pistolMuzzleLight.intensity = 0f;
        }
        if (pistolMuzzleLight != null)
        {
            pistolMuzzleLight.enabled = true;
            pistolMuzzleLight.intensity = 4f + UnityEngine.Random.value * 2f;
        }
    }

    void UpdateHotbar()
    {
        float dt = Time.deltaTime;
        bool canUse = !paused && !dialogOpen && !entering && !endingShown && !blackoutActive;
        if (canUse && Keyboard.current != null)
        {
            for (int i = 0; i < HotbarSlots; i++)
                if (DigitPressed(i)) { SelectSlot(i); break; }
        }
        if (autoSlotAt >= 0f && Time.unscaledTime >= autoSlotAt)
        {
            autoSlotAt = -1f;
            if (slotOwned[autoSlotIdx]) { hbSlot = autoSlotIdx; RefreshHotbar(); SelectSlot(autoSlotIdx); }
        }
        if (canUse && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) UseCurrentItem();
        if (canUse && shownSlot == 9 && slotOwned[9]) UpdateG22Input();

        if (holstering)
        {
            holsterT += dt / HolsterDur;
            if (holsterT >= 1f)
            {
                holsterT = 1f; holstering = false;
                if (pendingSlot >= 0) ShowSlot(pendingSlot);
                else
                {
                    if (shownSlot >= 0 && slotModels[shownSlot] != null) slotModels[shownSlot].SetActive(false);
                    shownSlot = -1;
                    if (handRoot != null) handRoot.gameObject.SetActive(false);
                }
            }
        }
        else if (drawing)
        {
            drawT += dt / DrawDur;
            if (drawT >= 1f) { drawT = 1f; drawing = false; }
        }
        if (useT >= 0f)
        {
            useT += dt / useDur;
            if (pendingHitAt >= 0f && Time.time >= pendingHitAt)
            {
                pendingHitAt = -1f;
                DoMeleeHit(pendingHitKind);
            }
            if (useT >= 1f) useT = -1f;
        }
    }

    void SelectSlot(int idx)
    {
        if (idx < 0 || idx >= HotbarSlots) return;
        if (carryingBag)
        {
            Toast("Руки заняты мусором — донеси его до баков во дворе");
            return;
        }
        if (!slotOwned[idx])
        {
            Toast("Слот " + (idx + 1) + " пуст — " + SlotNames[idx].ToLower() + " ещё не найден");
            return;
        }
        if (shownSlot == idx && !holstering && !drawing)
        {
            hbSlot = idx; RefreshHotbar();
            drawing = true; drawT = 0f;
            return;
        }
        hbSlot = idx;
        RefreshHotbar();
        if (holstering) { pendingSlot = idx; return; }
        if (shownSlot >= 0) { holstering = true; holsterT = 0f; pendingSlot = idx; }
        else ShowSlot(idx);
    }

    void ShowSlot(int idx)
    {
        for (int i = 0; i < HotbarSlots; i++)
            if (slotModels[i] != null) slotModels[i].SetActive(i == idx);
        shownSlot = idx;
        pendingSlot = -1;
        holstering = false;
        useT = -1f;
        if (idx >= 0 && slotModels[idx] != null)
        {
            itemHolder.localPosition = SlotHandPos[idx];
            itemHolder.localRotation = Quaternion.Euler(SlotHandEuler[idx]);
            drawing = true; drawT = 0f;
            if (handRoot != null) handRoot.gameObject.SetActive(true);
        }
        else
        {
            drawing = false;
            if (handRoot != null) handRoot.gameObject.SetActive(false);
        }
    }

    void ShowSlotInstant(int idx)
    {
        for (int i = 0; i < HotbarSlots; i++)
            if (slotModels[i] != null) slotModels[i].SetActive(i == idx);
        shownSlot = idx;
        pendingSlot = -1;
        holstering = false; drawing = false; drawT = 1f; holsterT = 0f; useT = -1f;
        if (idx >= 0 && slotModels[idx] != null)
        {
            itemHolder.localPosition = SlotHandPos[idx];
            itemHolder.localRotation = Quaternion.Euler(SlotHandEuler[idx]);
            if (handRoot != null) handRoot.gameObject.SetActive(true);
        }
        else if (handRoot != null) handRoot.gameObject.SetActive(false);
    }

    void UseCurrentItem()
    {
        if (carryingBag) return;
        if (shownSlot < 0 || drawing || holstering) return;
        if (shownSlot == 0)
        {
            if (pc != null && pc.flashlight != null) pc.flashlight.enabled = !pc.flashlight.enabled;
            PlayOne(clipTap, 0.45f);
            useT = 0f;
            return;
        }
        if (shownSlot == 6)
        {
            if (consciousness >= 99f) { Toast("Сознание и так в порядке"); return; }
            consciousness = Mathf.Min(100f, consciousness + 35f);
            slotOwned[6] = false;
            AddDiary("Использована аптечка: сознание " + Mathf.RoundToInt(consciousness) + "%");
            Toast("Аптечка использована. Сознание " + Mathf.RoundToInt(consciousness) + "%");
            pendingSlot = -1;
            holstering = true; holsterT = 0f;
            RefreshHotbar();
            PlayOne(clipTap, 0.5f);
            return;
        }
        if (shownSlot == 1)
        {
            useDur = 0.32f;
            useT = 0f;
            pendingHitKind = 1;
            pendingHitAt = Time.time + 0.14f;
            PlayRand(swingClips, 0.6f, 1.1f, 1.35f);
            return;
        }
        if (shownSlot == 5)
        {
            useDur = 0.46f;
            useT = 0f;
            pendingHitKind = 2;
            pendingHitAt = Time.time + 0.2f;
            PlayRand(swingClips, 0.75f, 0.7f, 0.9f);
            return;
        }
        if (shownSlot == 9)
        {
            FireG22();
            return;
        }
        useT = 0f;
        useDur = 0.34f;
        PlayOne(clipTap, 0.45f);
    }

    void FireG22()
    {
        if (!slotOwned[9] || pistolReloading || pistolMisfireAt > Time.time) { if (pistolMisfireAt > Time.time) Toast("Осечка! Проверь патронник"); return; }
        if (pistolFireCd > Time.time) return;
        if (pistolMag <= 0)
        {
            Toast("Магазин пуст — нажми R, чтобы перезарядить");
            PlayOne(clipTap, 0.6f);
            return;
        }
        pistolFireCd = Time.time + 0.14f;
        // отдача камеры вверх (мягко спадает в UpdateG22)
        if (pc != null) pc.recoilOffset = Mathf.Min(3.2f, pc.recoilOffset + 1.1f);
        // осечка: ~4% шанс
        if (!pistolChambered || UnityEngine.Random.value < 0.04f)
        {
            pistolChambered = false;
            pistolMisfireAt = Time.time + 0.6f;
            PlayOne(clipWrong, 0.55f);
            AddDiary("Осечка G22 — патрон не сработал. Передёрни затвор (R)");
            Toast("Осечка! Передёрни затвор — R");
            return;
        }
        pistolMag--;
        pistolChambered = true;
        useT = 0f; useDur = 0.16f;
        pistolShotFlasht = Time.time + 0.06f;
        PlayOne(clipDump, 0.9f);
        // звук выстрела будит заражённых поблизости
        AlertNpcByNoise(24f);
        // трассировка и попадание по заражённому в квартире
        if (inApartment && npc != null && npc.infected && !npc.gone && npc.go != null && npc.go.activeSelf)
        {
            Vector3 pp = cam.transform.position;
            Vector3 fp = pp + cam.transform.forward * 20f;
            RaycastHit hit;
            Vector3 hitPos = fp;
            if (Physics.Raycast(pp, cam.transform.forward, out hit, 20f)) hitPos = hit.point;
            SpawnBulletHole(hitPos);
            Vector3 toN = npc.go.transform.position - playerGo.transform.position; toN.y = 0f;
            RaycastHit nHit;
            if (Physics.Raycast(pp, npc.go.transform.position - pp, out nHit, 25f) &&
                (nHit.collider != null) && nHit.collider.transform == npc.go.transform)
            {
                // попадание: 1 в голову / 3 в корпус
                bool head = nHit.point.y > npc.go.transform.position.y + 1.25f;
                npc.hits += head ? 3 : 1;
                SpawnBlood(nHit.point);
                PlayRandOr(hitClips, clipTap, 0.7f, 0.9f, 1.1f);
                if (npc.hits >= 3)
                {
                    whoGoneByGun = true;
                    // заражённый падает
                    npc.gone = true; orderNpcGone = true;
                    npc.go.SetActive(false);
                    AddDiary("Заражённый жилец застрелен из G22 (кв. " + aptFlat + ")");
                    Toast("Заражённый жилец застрелен");
                }
                else
                {
                    npc.state = 1; npc.stunT = 0.5f; npc.stateT = 0f;
                    PlayRandOr(painClips, clipGrowl, 0.75f, 0.9f, 1.1f);
                }
            }
        }
        // гильза летит
        SpawnShell();
        RefreshHotbar();
    }

    void SpawnShell()
    {
        if (itemHolder == null) return;
        var g = new GameObject("Shell").transform;
        g.SetParent(worldRoot != null ? worldRoot : transform, false);
        g.position = cam.transform.position;
        Vector3 dir = cam.transform.right * 0.35f + Vector3.up * 0.3f + cam.transform.forward * 0.1f;
        g.localScale = Vector3.one * 0.03f;
        var rb = g.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.01f;
        rb.AddForce(dir * 1.5f + Vector3.up * 1.2f, ForceMode.Impulse);
        rb.AddTorque(new Vector3(UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(-10f, 10f)), ForceMode.Impulse);
        Destroy(g.gameObject, 2.5f);
    }

    void SpawnBulletHole(Vector3 point)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.name = "BulletHole";
        g.transform.position = point + cam.transform.forward * 0.01f;
        g.transform.rotation = Quaternion.LookRotation(-cam.transform.forward);
        g.transform.localScale = new Vector3(0.06f, 0.06f, 1f);
        var r = g.GetComponent<Renderer>();
        r.material = imBlack;
        Destroy(g, 6f);
    }

    void SpawnBlood(Vector3 point)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "Blood";
        g.transform.position = point;
        g.transform.localScale = new Vector3(0.07f, 0.07f, 0.07f);
        g.GetComponent<Renderer>().material = imRed;
        Destroy(g, 1.6f);
    }

    void DoMeleeHit(int kind)
    {
        if (!inApartment || npc == null || !npc.infected || npc.gone || npc.go == null || !npc.go.activeSelf) return;
        Vector3 toN = npc.go.transform.position - playerGo.transform.position; toN.y = 0f;
        float range = kind == 2 ? 2.6f : 2.3f;
        if (toN.magnitude > range) return;
        Vector3 fwd = playerGo.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        float dot = toN.sqrMagnitude > 0.0001f ? Vector3.Dot(fwd.normalized, toN.normalized) : 1f;
        if (dot < 0.25f) return;
        if (kind == 2) CrowbarHitNpc(npc);
        else
        {
            PlayRandOr(hitClips, clipTap, 0.75f, 0.95f, 1.1f);
            RepelInfected(npc);
        }
    }

    void CrowbarHitNpc(NpcInfo who)
    {
        if (who == null || who.gone || who.go == null) return;
        who.hits++;
        useT = 0f; useDur = 0.46f;
        PlayRandOr(clankClips, clipRepair, 0.85f, 0.95f, 1.1f);
        PlayRandOr(painClips, clipGrowl, 0.75f, 0.9f, 1.1f);
        PlayRandOr(growlClips, clipGrowl, 0.55f, 0.9f, 1.15f);
        mindPulse = Mathf.Max(mindPulse, 0.35f);
        Vector3 np = who.go.transform.position;
        Vector3 dir = np - playerGo.transform.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = playerGo.transform.forward;
        Vector3 lp = who.go.transform.localPosition + dir.normalized * 2.0f;
        lp.x = Mathf.Clamp(lp.x, -3.6f, 3.6f);
        lp.z = Mathf.Clamp(lp.z, 1.4f, 10.0f);
        who.go.transform.localPosition = lp;
        who.stunT = 2.2f; who.state = 1; who.stateT = 0f;
        if (who.hits >= 2) RepelInfected(who, true);
        else
        {
            AddDiary("Ударил заражённого жильца ломом (кв. " + aptFlat + ")");
            Toast("Удар ломом! Ещё раз — и он отступит");
        }
    }

    float EaseOutBack(float t, float s)
    {
        t = Mathf.Clamp01(t) - 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }

    // Поза руки персонажа с предметом. Рукой правит не отдельная вьюмодель, а сама рука модельки:
    // при подъёме предмета ArmR поднимается из висячей позы к камере, при уборке — опускается.
    // itemHolder при этом остаётся дочерним к кисти (itemSocket), поэтому предмет повторяет движение руки.
    void SetHandViewPose(Vector3 camLocalPos, Quaternion camLocalRot)
    {
        if (handRoot == null || cam == null) return;
        // положим кисть в пространстве игрока в точку HandRestPos (как раньше),
        // а руку подставим через rightArmPivot — кисть всё равно едет за рукой.
        handRoot.position = cam.transform.TransformPoint(camLocalPos);
        handRoot.rotation = cam.transform.rotation * camLocalRot;
    }

    void UpdateHandPose()
    {
        if (introActive || trOn) return;
        if (rightArmPivot == null) { UpdateHandPoseQuad(); return; }
        if (shownSlot < 0 || handRoot == null || !handRoot.gameObject.activeSelf)
        {
            // предмет убран — правая рука опускается в покой (вдоль тела)
            rightArmPivot.localRotation = armBaseRotStore;
            return;
        }

        float up;
        if (holstering) up = 1f - Mathf.SmoothStep(0f, 1f, holsterT);
        else if (drawing) up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(drawT)) + 0.04f * Mathf.Sin(Mathf.Clamp01(drawT) * Mathf.PI);
        else up = 1f;

        // рука висит (0) -> держит предмет (1); при замахе добавляется небольшой выпад
        float w = Mathf.Clamp01(up);
        float useP = useT >= 0f ? Mathf.Sin(Mathf.Clamp01(useT) * Mathf.PI) : 0f;
        float sway = Time.unscaledTime;
        float sev = MindSeverity;
        Quaternion q = Quaternion.Slerp(armBaseRotStore, armHoldRot, w);
        q = q * Quaternion.Euler(-34f * useP, 8f * useP, -6f * useP);
        if (sev > 0.05f)
            q = q * Quaternion.Euler(Mathf.Sin(sway * 1.7f) * 2.5f * sev, Mathf.Sin(sway * 1.1f) * 3.0f * sev, 0f);
        rightArmPivot.localRotation = q;

        // линза фонаря светится, когда луч включён
        if (imLens != null && pc != null && pc.flashlight != null)
        {
            bool on = pc.flashlight.enabled;
            imLens.SetColor("_EmissionColor", on ? new Color(1f, 0.86f, 0.58f) * 3.2f : Color.black);
            imLens.SetColor("_BaseColor", on ? new Color(1f, 0.92f, 0.72f, 1f) : new Color(0.3f, 0.31f, 0.34f, 1f));
        }
    }

    // Fallback-режим: если у модели нет правой руки (старая процедурная), работает прежняя вьюмодель.
    void UpdateHandPoseQuad()
    {
        if (handRoot == null || shownSlot < 0 || !handRoot.gameObject.activeSelf) return;
        if (paused) { SetHandViewPose(HandRestPos, Quaternion.Euler(HandRestEuler)); return; }
        float up;
        if (holstering) up = 1f - Mathf.SmoothStep(0f, 1f, holsterT);
        else if (drawing) up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(drawT)) + 0.04f * Mathf.Sin(Mathf.Clamp01(drawT) * Mathf.PI);
        else up = 1f;

        Vector3 downPos = HandRestPos + new Vector3(-0.03f, -0.46f, -0.08f);
        Vector3 downEuler = HandRestEuler + new Vector3(58f, 14f, 22f);
        Vector3 pos = Vector3.Lerp(downPos, HandRestPos, up);
        Quaternion rot = Quaternion.Slerp(Quaternion.Euler(downEuler), Quaternion.Euler(HandRestEuler), up);

        if (useT >= 0f)
        {
            float useP = Mathf.Sin(Mathf.Clamp01(useT) * Mathf.PI);
            pos += new Vector3(-0.02f * useP, -0.03f * useP, 0.06f * useP);
            rot = rot * Quaternion.Euler(-26f * useP, 6f * useP, -8f * useP);
        }
        float sev = MindSeverity;
        if (sev > 0.05f)
            rot = rot * Quaternion.Euler(Mathf.Sin(Time.unscaledTime * 1.7f) * 2.5f * sev, Mathf.Sin(Time.unscaledTime * 1.1f) * 3.0f * sev, 0f);

        SetHandViewPose(pos, rot);

        if (imLens != null && pc != null && pc.flashlight != null)
        {
            bool on = pc.flashlight.enabled;
            imLens.SetColor("_EmissionColor", on ? new Color(1f, 0.86f, 0.58f) * 3.2f : Color.black);
            imLens.SetColor("_BaseColor", on ? new Color(1f, 0.92f, 0.72f, 1f) : new Color(0.3f, 0.31f, 0.34f, 1f));
        }
    }

    void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
            SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
    }

    void InitItemMaterials()
    {
        if (imSteel != null) return;
        imSteel = Tint(mWinDark, new Color(0.5f, 0.53f, 0.58f));
        imDarkSteel = Tint(mRust, new Color(0.3f, 0.32f, 0.36f));
        imBlack = Tint(mRust, new Color(0.07f, 0.08f, 0.09f));
        imWood = Tint(mDoor, new Color(0.48f, 0.34f, 0.21f));
        imRubber = Tint(mConcrete, new Color(0.24f, 0.05f, 0.04f));
        imCloth = Tint(mConcrete, new Color(0.46f, 0.43f, 0.37f));
        imTape = Tint(mWinDark, new Color(0.04f, 0.05f, 0.07f));
        imWhite = Tint(mConcrete, new Color(0.64f, 0.62f, 0.56f));
        imRed = Tint(mConcrete, new Color(0.6f, 0.1f, 0.08f));
        imSkin = Tint(mConcrete, new Color(0.58f, 0.44f, 0.35f));
        imSleeve = Tint(mDoor, new Color(0.13f, 0.17f, 0.23f));
        imCuff = Tint(mDoor, new Color(0.08f, 0.1f, 0.14f));
        imCore = Tint(mConcrete, new Color(0.46f, 0.37f, 0.26f));
        imLens = new Material(mWinLit);
        imLens.SetColor("_BaseColor", new Color(0.3f, 0.31f, 0.34f, 1f));
        imLens.SetColor("_EmissionColor", Color.black);
    }

    GameObject HPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        return go;
    }

    GameObject HCyl(Transform parent, Vector3 a, Vector3 b, float radius, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.transform.SetParent(parent, false);
        Vector3 d = b - a;
        go.transform.localPosition = (a + b) * 0.5f;
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        go.transform.localScale = new Vector3(radius * 2f, d.magnitude * 0.5f, radius * 2f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        return go;
    }

    GameObject HPartMesh(Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        if (hbTorus == null)
        {
            int seg = 22, tube = 9; float R = 1f, r = 0.28f;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float u = (float)i / seg * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                for (int j = 0; j <= tube; j++)
                {
                    float v = (float)j / tube * Mathf.PI * 2f;
                    Vector3 n = (d * Mathf.Cos(v) + Vector3.forward * Mathf.Sin(v)).normalized;
                    verts.Add(d * R + n * r);
                    norms.Add(n);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < tube; j++)
                {
                    int a = i * (tube + 1) + j, b = (i + 1) * (tube + 1) + j;
                    int c2 = (i + 1) * (tube + 1) + j + 1, d2 = i * (tube + 1) + j + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c2);
                    tris.Add(a); tris.Add(c2); tris.Add(d2);
                }
            hbTorus = new Mesh();
            hbTorus.SetVertices(verts); hbTorus.SetNormals(norms); hbTorus.SetTriangles(tris, 0);
            hbTorus.RecalculateBounds();
        }
        var matDS = new Material(mat);
        matDS.SetFloat("_Cull", 0f);
        var go = new GameObject("Torus");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = hbTorus;
        go.AddComponent<MeshRenderer>().sharedMaterial = matDS;
        return go;
    }

    // Рука с предметом — это правая рука модели персонажа (FBX из Blender).
    // Отдельной руки-вьюмодели и отдельной камеры для неё больше нет.
    Transform rightArmPivot;
    Quaternion armHoldRot = Quaternion.identity;   // полный локальный поворот ArmR для позы «в руке»
    Quaternion armHoldDelta = Quaternion.identity; // добавка к базовому повороту FBX-пивота
    Quaternion armBaseRotStore = Quaternion.identity; // базовый (покой) локальный поворот ArmR
    static readonly Vector3 PalmLocal = new Vector3(0f, -0.02f, -0.60f); // кисть в локальных координатах пивота

    void BuildHand()
    {
        InitItemMaterials();
        var pm = playerGo.GetComponent<PlayerModel>();
        if (pm == null) pm = playerGo.AddComponent<PlayerModel>();
        pm.EnsureBuilt();
        rightArmPivot = pm.armR;

        handRoot = new GameObject("HandRoot").transform;
        if (rightArmPivot != null)
        {
            // Поза «рука держит предмет»: считаем в локальных координатах игрока, чтобы
            // не зависеть от поворота персонажа по Yaw. Мел-конечность FBX направлена
            // по локальной оси (0,0,-1) пивота; в покое (armBaseRotStore) кисть висит вниз.
            armBaseRotStore = rightArmPivot.localRotation;
            Vector3 armLocalDir = new Vector3(0f, 0f, -1f);
            Vector3 targetLocal = cam.transform.localPosition + HandRestPos;
            Vector3 shoulderLocal = rightArmPivot.localPosition;
            Vector3 d = (targetLocal - shoulderLocal).normalized;
            armHoldRot = Quaternion.FromToRotation(armLocalDir, d);

            handRoot.SetParent(rightArmPivot, false);
            handRoot.localPosition = PalmLocal;
            // кисть в позе «в руке» смотрит как старая рука-вьюмодель (HandRestEuler)
            handRoot.localRotation = Quaternion.Inverse(armHoldRot) * Quaternion.Euler(HandRestEuler);
            Debug.Log("[ARM] armPos=" + rightArmPivot.position + " lpos=" + rightArmPivot.localPosition + " lrot=" + rightArmPivot.localRotation.eulerAngles
                + " parent=" + rightArmPivot.parent.name + " prot=" + rightArmPivot.parent.rotation.eulerAngles + " scale=" + rightArmPivot.lossyScale
                + " shoulder=" + shoulderLocal + " d=" + d + " armHold=" + armHoldRot.eulerAngles + " playerRot=" + playerGo.transform.rotation.eulerAngles);
        }
        else
        {
            armBaseRotStore = Quaternion.identity;
            handRoot.SetParent(playerGo.transform, false);
        }

        itemHolder = new GameObject("ItemHolder").transform;
        itemHolder.SetParent(handRoot, false);
        SetLayerRecursive(handRoot.gameObject, PlayerLayer);
        handRoot.gameObject.SetActive(false);

        for (int ci = 0; ci < playerGo.transform.childCount; ci++) SetLayerRecursive(playerGo.transform.GetChild(ci).gameObject, BodyLayer);
        if (handRoot != null) SetLayerRecursive(handRoot.gameObject, PlayerLayer);
        // слабая подсветка предмета в руке (только слой предметов, стены не трогает)
        var lg = new GameObject("HandLight");
        lg.transform.SetParent(cam.transform, false);
        lg.transform.localPosition = new Vector3(0.2f, -0.1f, 0.36f);
        var hl = lg.AddComponent<Light>();
        hl.type = LightType.Point; hl.color = new Color(1f, 0.92f, 0.8f);
        hl.intensity = 0.42f; hl.range = 1.8f; hl.shadows = LightShadows.None;
        hl.cullingMask = 1 << PlayerLayer;
    }

    // Ремап материалов импортированного FBX на наши предметные материалы (im*).
    void RemapItemFbxMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                Material m;
                if (n.Contains("darksteel") || n.Contains("g22_dark") || n.Contains("g22_polymer")) m = imDarkSteel;
                else if (n.Contains("steel") || n.Contains("g22_slide")) m = imSteel;
                else if (n.Contains("lens")) m = imLens;
                else if (n.Contains("red") || n.Contains("g22_trigger")) m = imRed;
                else if (n.Contains("cloth") || n.Contains("fabric")) m = imCloth;
                else if (n.Contains("tape")) m = imTape;
                else if (n.Contains("core")) m = imCore;
                else if (n.Contains("wood")) m = imWood;
                else if (n.Contains("rubber")) m = imRubber;
                else if (n.Contains("white")) m = imWhite;
                else m = imSteel;
                mats[i] = m;
            }
            r.materials = mats;
        }
    }

    GameObject BuildItemModel(int slot, Transform parent)
    {
        InitItemMaterials();
        var rootGo = new GameObject("Item_" + SlotNames[slot]);
        var root = rootGo.transform;
        root.SetParent(parent, false);
        switch (slot)
        {
            case 0: // Фонарь: FBX из Blender; иначе процедурный
                {
                    var fpref = Resources.Load<GameObject>("Models/Tools/flashlight");
                    if (fpref != null)
                    {
                        var fi = Instantiate(fpref, root, false);
                        fi.name = "FlashlightModel";
                        fi.transform.localPosition = Vector3.zero;
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.085f, 0f), new Vector3(0.042f, 0.085f, 0.042f), Vector3.zero, imDarkSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0f), new Vector3(0.048f, 0.012f, 0.048f), Vector3.zero, imSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.185f, 0f), new Vector3(0.07f, 0.022f, 0.07f), Vector3.zero, imDarkSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.21f, 0f), new Vector3(0.076f, 0.008f, 0.076f), Vector3.zero, imSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.222f, 0f), new Vector3(0.146f, 0.003f, 0.146f), Vector3.zero, imLens);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.224f, 0f), new Vector3(0.062f, 0.004f, 0.062f), Vector3.zero, imLens);
                HPart(root, PrimitiveType.Cube, new Vector3(0.024f, 0.105f, 0f), new Vector3(0.012f, 0.03f, 0.022f), Vector3.zero, imRed);
                break;
            case 1: // Нож: выбранный нож из коллекции (получен из кейса; иначе — старый процедурный)
                {
                    var kn = KnifeModels.Spawn(KnifeModels.CurrentKey(), root);
                    if (kn != null)
                    {
                        kn.transform.localPosition = new Vector3(0f, 0.095f, 0f);
                        kn.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                        kn.transform.localScale = Vector3.one * 1.45f;
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 0f), new Vector3(0.034f, 0.055f, 0.028f), Vector3.zero, imWood);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.098f, 0f), new Vector3(0.06f, 0.012f, 0.026f), Vector3.zero, imSteel);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.185f, 0f), new Vector3(0.008f, 0.17f, 0.032f), Vector3.zero, imSteel);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.285f, 0.005f), new Vector3(0.008f, 0.04f, 0.018f), new Vector3(0f, 0f, 0f), imSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0.016f), new Vector3(0.012f, 0.002f, 0.012f), new Vector3(90f, 0f, 0f), imDarkSteel);
                break;
            case 2: // Разводной ключ: FBX из Blender; иначе процедурный
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/wrench");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "WrenchModel";
                        fi.transform.localPosition = Vector3.zero;
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.03f, 0.32f, 0.012f), Vector3.zero, imSteel);
                HPart(root, PrimitiveType.Cube, new Vector3(0.028f, 0.255f, 0f), new Vector3(0.024f, 0.11f, 0.014f), new Vector3(0f, 0f, -8f), imSteel);
                HPart(root, PrimitiveType.Cube, new Vector3(-0.014f, 0.25f, 0f), new Vector3(0.016f, 0.09f, 0.014f), new Vector3(0f, 0f, -8f), imSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.212f, 0f), new Vector3(0.042f, 0.012f, 0.042f), new Vector3(0f, 0f, 90f), imDarkSteel);
                break;
            case 3: // Тряпка: FBX из Blender; иначе процедурная
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/rag");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "RagModel";
                        fi.transform.localPosition = Vector3.zero;
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.03f, 0.03f), new Vector3(0.10f, 0.07f, 0.07f), new Vector3(10f, 20f, 15f), imCloth);
                HPart(root, PrimitiveType.Cube, new Vector3(-0.02f, -0.05f, 0.045f), new Vector3(0.07f, 0.10f, 0.022f), new Vector3(10f, 15f, 12f), imCloth);
                HPart(root, PrimitiveType.Cube, new Vector3(0.025f, -0.07f, 0.04f), new Vector3(0.06f, 0.12f, 0.02f), new Vector3(4f, -10f, -14f), imCloth);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, -0.115f, 0.035f), new Vector3(0.05f, 0.07f, 0.018f), new Vector3(-6f, 30f, 8f), imCloth);
                HPart(root, PrimitiveType.Cube, new Vector3(0.01f, 0.055f, 0.035f), new Vector3(0.08f, 0.022f, 0.05f), new Vector3(8f, 12f, 6f), imCloth);
                break;
            case 4: // Изолента: FBX из Blender; иначе процедурная
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/tape");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "TapeModel";
                        fi.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPartMesh(root, new Vector3(0f, 0f, 0f), new Vector3(0.048f, 0.048f, 0.048f), Vector3.zero, imTape);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.064f, 0.0135f, 0.064f), new Vector3(90f, 0f, 0f), imCore);
                break;
            case 5: // Лом: FBX из Blender; иначе процедурный
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/crowbar");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "CrowbarModel";
                        fi.transform.localPosition = Vector3.zero;
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.024f, 0.26f, 0.024f), Vector3.zero, imDarkSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0.05f, 0.385f, 0f), new Vector3(0.024f, 0.06f, 0.024f), new Vector3(0f, 0f, -55f), imDarkSteel);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, -0.175f, 0f), new Vector3(0.04f, 0.03f, 0.012f), new Vector3(0f, 0f, 35f), imDarkSteel);
                break;
            case 6: // Аптечка: FBX из Blender; иначе процедурная
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/medkit");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "MedkitModel";
                        fi.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.13f, 0.085f, 0.05f), Vector3.zero, imWhite);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.027f), new Vector3(0.08f, 0.022f, 0.006f), Vector3.zero, imRed);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.027f), new Vector3(0.022f, 0.072f, 0.006f), Vector3.zero, imRed);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.027f), new Vector3(0.08f, 0.022f, 0.006f), Vector3.zero, imRed);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.027f), new Vector3(0.022f, 0.072f, 0.006f), Vector3.zero, imRed);
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.068f, 0f), new Vector3(0.06f, 0.01f, 0.012f), Vector3.zero, imDarkSteel);
                break;
            case 7: // Вантуз: FBX из Blender; иначе процедурный
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/plunger");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "PlungerModel";
                        fi.transform.localPosition = Vector3.zero;
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, -0.01f, 0f), new Vector3(0.026f, 0.19f, 0.026f), Vector3.zero, imWood);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.09f, 0.03f, 0.09f), Vector3.zero, imRubber);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.238f, 0f), new Vector3(0.14f, 0.022f, 0.14f), Vector3.zero, imRubber);
                HPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.255f, 0f), new Vector3(0.13f, 0.03f, 0.13f), Vector3.zero, imRubber);
                break;
            case 8: // Сантехнический трос: FBX из Blender; иначе процедурный
                {
                    var pref = Resources.Load<GameObject>("Models/Tools/cable");
                    if (pref != null)
                    {
                        var fi = Instantiate(pref, root, false);
                        fi.name = "CableModel";
                        fi.transform.localPosition = Vector3.zero;
                        fi.transform.localRotation = Quaternion.identity;
                        fi.transform.localScale = Vector3.one;
                        RemapItemFbxMaterials(fi);
                        break;
                    }
                }
                HPartMesh(root, new Vector3(0f, 0f, -0.016f), new Vector3(0.05f, 0.05f, 0.05f), new Vector3(0f, 0f, 0f), imDarkSteel);
                HPartMesh(root, new Vector3(0f, 0f, 0f), new Vector3(0.044f, 0.044f, 0.044f), new Vector3(0f, 0f, 8f), imSteel);
                HPartMesh(root, new Vector3(0f, 0f, 0.016f), new Vector3(0.038f, 0.038f, 0.038f), new Vector3(0f, 0f, 0f), imDarkSteel);
                HPart(root, PrimitiveType.Cylinder, new Vector3(0.06f, -0.025f, 0f), new Vector3(0.016f, 0.045f, 0.016f), new Vector3(0f, 0f, 20f), imSteel);
                break;
            case 9: // Пистолет G22: FBX-модель из Blender; если её нет — процедурный корпус
                {
                    var g22prefab = Resources.Load<GameObject>("Models/Weapons/g22");
                    if (g22prefab != null)
                    {
                        var gi = Instantiate(g22prefab, root, false);
                        gi.name = "G22Body";
                        gi.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                        gi.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                        gi.transform.localScale = Vector3.one * 2.0f;
                        RemapItemFbxMaterials(gi);
                        break;
                    }
                }
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.10f, 0f), new Vector3(0.036f, 0.16f, 0.028f), Vector3.zero, imDarkSteel);       // затвор
                HPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.20f, 0f), new Vector3(0.022f, 0.045f, 0.022f), Vector3.zero, imDarkSteel);   // ствол
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.045f, 0f), new Vector3(0.040f, 0.075f, 0.026f), Vector3.zero, imSteel);         // рамка
                HPart(root, PrimitiveType.Cube, new Vector3(0.006f, -0.06f, 0.004f), new Vector3(0.036f, 0.085f, 0.022f), new Vector3(8f, 0f, 0f), imDarkSteel); // рукоять
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.020f), new Vector3(0.040f, 0.018f, 0.012f), Vector3.zero, imBlack);     // спусковая скоба (нижняя часть)
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.205f, 0f), new Vector3(0.012f, 0.020f, 0.024f), Vector3.zero, imSteel);        // прицел сзади
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.235f, 0f), new Vector3(0.008f, 0.014f, 0.020f), Vector3.zero, imSteel);        // мушка спереди
                HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.155f, 0f), new Vector3(0.038f, 0.008f, 0.030f), Vector3.zero, imSteel);        // защёлка затвора
                break;
        }
        ApplyItemCostume(rootGo, slot);
        return rootGo;
    }

    // Костюм инструмента (цвет по надетому костюму из CostumeCatalog): возвращает true, если найден.
    static readonly string[] CostumeSlotTargets = { "flashlight", "", "wrench", "rag", "tape", "crowbar", "medkit", "plunger", "cable", "g22" };

    void ApplyItemCostume(GameObject rootGo, int slot)
    {
        if (rootGo == null || slot < 0 || slot >= CostumeSlotTargets.Length) return;
        string target = CostumeSlotTargets[slot];
        if (string.IsNullOrEmpty(target)) return; // нож красится своим скином
        CostumeCatalog.Costume cos = null;
        try { cos = CostumeCatalog.Equipped(target); } catch { cos = null; }
        if (cos == null) return;
        Color c1 = CostumeCatalog.Col(cos.rgb);
        Color c2 = CostumeCatalog.Col(cos.rgb2);
        foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                string nm = m.name.ToLowerInvariant();
                if (nm.Contains("lens")) continue;
                Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                float lum = baseCol.r * 0.3f + baseCol.g * 0.59f + baseCol.b * 0.11f;
                bool dark = lum < 0.2f;
                Color tint = dark ? Color.Lerp(baseCol, c2, 0.5f) : Color.Lerp(baseCol, c1, 0.7f);
                tint.a = baseCol.a;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
                m.color = tint;
            }
            r.materials = mats;
        }
    }

    // --- сознание: помутнение, галлюцинации, обморок -----------------------------

    float MindSeverity { get { return Mathf.Clamp01(1f - consciousness / 100f); } }

    void UpdateMind()
    {
        float sev = MindSeverity;
        float dt = Time.unscaledDeltaTime;

        // индикатор сознания в HUD
        if (mindHud != null)
        {
            int c = Mathf.RoundToInt(consciousness);
            string txt = "Сознание: " + c + "%";
            if (mindHud.text != txt) mindHud.text = txt;
            Color mc = sev < 0.35f ? new Color(0.72f, 0.82f, 0.7f, 0.85f)
                     : sev < 0.65f ? new Color(0.96f, 0.84f, 0.5f, 0.95f)
                     : new Color(0.96f, 0.4f, 0.32f, 1f);
            mindHud.color = Color.Lerp(mindHud.color, mc, Mathf.Clamp01(dt * 5f));
        }

        // обморок при нулевом сознании
        if (blackoutAt >= 0f && Time.unscaledTime >= blackoutAt)
        {
            blackoutAt = -1f;
            if (!blackoutActive && !endingShown) StartCoroutine(BlackoutRoutine());
        }
        if (consciousness <= 0f && !blackoutActive && !entering && !endingShown && !paused)
            StartCoroutine(BlackoutRoutine());

        // «помутнение»: красная пелена и тёмная виньетка
        mindPulse = Mathf.Max(0f, mindPulse - dt * 1.5f);
        if (blackoutActive) mindPulse = Mathf.Max(mindPulse, 0.6f);
        float fxK = gFxOn ? 1f : 0f;
        float vigA = Mathf.Clamp01(sev * 0.52f + mindPulse * 0.24f + (sev > 0.55f ? 0.06f * Mathf.Sin(Time.unscaledTime * 5.2f) : 0f)) * fxK;
        if (mindVignette != null) mindVignette.color = new Color(1f, 1f, 1f, vigA);
        if (mindRed != null) mindRed.color = new Color(0.42f, 0.04f, 0.03f, Mathf.Clamp01(sev * sev * 0.16f + mindPulse * 0.07f) * fxK);

        // искажение картинки в шейдере нагрудной камеры
        if (mBodycam != null) mBodycam.SetFloat("_Mind", gFxOn ? Mathf.Clamp01(sev + mindPulse * 0.35f) : 0f);

        // лёгкий крен камеры при помутнении
        if (!blackoutActive)
            camRoll = Mathf.Lerp(camRoll, (Mathf.Sin(Time.unscaledTime * 0.9f) * 2.8f * sev + Mathf.Sin(Time.unscaledTime * 2.3f) * 1.1f * sev) * fxK, Mathf.Clamp01(dt * 3f));

        if (hallucDebugAt >= 0f && Time.unscaledTime >= hallucDebugAt)
        {
            hallucDebugAt = -1f;
            mindPulse = 1f;
            if (hallucDebug == "shadow")
            {
                ShowHallucShadow();
                if (testMode) hallucShadowUntil = Time.unscaledTime + 2.5f;
            }
            else if (hallucDebug == "text") ShowHallucText(sev > 0.15f ? sev : 0.4f);
            else PlayRandOr(ghostClips, clipWhisper, 0.6f, 0.9f, 1.1f);
        }

        bool canHallucinate = !paused && !dialogOpen && !entering && !endingShown && !blackoutActive;
        if (canHallucinate && sev > 0.15f)
        {
            if (hallucTimer <= 0f)
            {
                hallucTimer = Mathf.Lerp(11f, 3.4f, sev) + (float)rng.NextDouble() * 3f;
                TriggerHallucination(sev);
            }
            else hallucTimer -= dt;
        }
        else if (hallucTimer < 0.8f) hallucTimer = 0.8f;

        // фраза галлюцинации бледнеет
        if (hallucText != null)
        {
            float rem = Mathf.Clamp01((hallucTextUntil - Time.unscaledTime) / 0.7f);
            var hc = hallucText.color; hc.a = rem * 0.92f; hallucText.color = hc;
            if (rem <= 0f && hallucText.text.Length > 0) hallucText.text = "";
        }
        if (hallucShadow != null && hallucShadow.gameObject.activeSelf && Time.unscaledTime > hallucShadowUntil)
            hallucShadow.gameObject.SetActive(false);
    }

    void TriggerHallucination(float sev)
    {
        mindPulse = 1f;
        double r = rng.NextDouble();
        if (r < 0.38) ShowHallucShadow();
        else if (r < 0.68) PlayRandOr(ghostClips, clipWhisper, 0.35f + 0.35f * sev, 0.9f, 1.1f);
        else ShowHallucText(sev);
    }

    void ShowHallucText(float sev)
    {
        if (hallucText == null) return;
        string[] mild = { "Тень в углу не двигалась.", "Запах хлорки на пустом этаже.", "Капля. Ты не видел, откуда." };
        string[] bad = { "Отражение в зеркале стояло на полшага левее.", "Ты слышал шаги — свои, сверху.", "Дверь открылась сама. За ней — твоя спина." };
        string[] worst = { "Ты видел, как ты вышел из лифта. Ты в это время стоял у двери.", "Голос из стены назвал твой номер квартиры.", "Ты помнишь этот этаж. Ты здесь жил. Ты забыл." };
        string[] pool = sev < 0.35f ? mild : (sev < 0.65f ? bad : worst);
        hallucText.text = pool[rng.Next(0, pool.Length)];
        hallucText.color = new Color(0.86f, 0.83f, 0.78f, 0.95f);
        hallucTextUntil = Time.unscaledTime + 2.8f;
    }

    void ShowHallucShadow()
    {
        if (playerGo == null || dynamicRoot == null) return;
        if (hallucShadow == null)
        {
            var sg = new GameObject("HallucShadow").transform;
            sg.SetParent(dynamicRoot, false);
            BoxR(sg, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.56f, 0.24f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0f, 0.66f, 0f), new Vector3(0.52f, 0.64f, 0.28f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0f, 1.1f, 0f), new Vector3(0.3f, 0.34f, 0.28f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(-0.37f, 0.64f, 0f), new Vector3(0.14f, 0.74f, 0.16f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0.37f, 0.64f, 0f), new Vector3(0.14f, 0.74f, 0.16f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(-0.14f, 0.02f, 0f), new Vector3(0.16f, 0.52f, 0.18f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0.14f, 0.02f, 0f), new Vector3(0.16f, 0.52f, 0.18f), Vector3.zero, mBlack, false);
            hallucShadow = sg;
        }
        Vector3 fwd = playerGo.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        float side = rng.Next(0, 2) == 0 ? -1f : 1f;
        Vector3 dir = Quaternion.Euler(0f, side * (24f + (float)rng.NextDouble() * 16f), 0f) * fwd;
        float dist = 2.4f + (float)rng.NextDouble() * 1.2f;
        Vector3 p = playerGo.transform.position + dir * dist;
        if (inApartment)
        {
            Vector3 lp = p - AptOrigin;
            lp.x = Mathf.Clamp(lp.x, -3.55f, 3.55f);
            lp.z = Mathf.Clamp(lp.z, 1.3f, 9.9f);
            p = AptOrigin + new Vector3(lp.x, AptOrigin.y, lp.z);
        }
        else if (inPod)
        {
            Vector3 lp = p - PodOrigin;
            lp.x = Mathf.Clamp(lp.x, -2.65f, 2.65f);
            lp.z = Mathf.Clamp(lp.z, 1.0f, 9.4f);
            p = PodOrigin + new Vector3(lp.x, PodFloorY(PodPlayerFloor(playerGo.transform.position)), lp.z);
        }
        else p.y = 0f;
        hallucShadow.position = p;
        Vector3 toP = playerGo.transform.position - p; toP.y = 0f;
        if (toP.sqrMagnitude > 0.01f) hallucShadow.rotation = Quaternion.LookRotation(toP.normalized, Vector3.up);
        hallucShadow.gameObject.SetActive(true);
        hallucShadowUntil = Time.unscaledTime + 0.28f + (float)rng.NextDouble() * 0.3f;
        PlayRandOr(ghostClips, clipWhisper, 0.32f, 0.9f, 1.1f);
    }

    IEnumerator BlackoutRoutine()
    {
        if (blackoutActive || endingShown) yield break;
        blackoutActive = true;
        entering = true;
        pc.frozen = true;
        if (interactText != null) interactText.text = "";
        CloseDialog();
        PlayOne(clipFall, 0.85f);
        int fromFloor = inApartment ? orderFloor : (inPod ? PodPlayerFloor(playerGo.transform.position) : 0);
        int toFloor = Mathf.Max(0, fromFloor - 10);

        if (blackoutPanel != null) blackoutPanel.SetActive(true);
        if (blackoutGroup != null) blackoutGroup.alpha = 0f;
        if (blackoutText != null) blackoutText.text = "Сознание гаснет…";
        float sign = rng.Next(0, 2) == 0 ? 1f : -1f;
        float t = 0f;
        while (t < 1.35f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 1.35f);
            if (blackoutGroup != null) blackoutGroup.alpha = k * k;
            blackoutRoll = sign * 24f * k;
            yield return null;
        }
        if (blackoutGroup != null) blackoutGroup.alpha = 1f;
        blackoutRoll = 0f;

        // игрок приходит в себя в лифте — на 10 этажей ниже (не ниже первого)
        if (aptRoot != null) { Destroy(aptRoot.gameObject); aptRoot = null; }
        anomalies.Clear();
        pickups.Clear();
        silhouette = null;
        npc = null;
        inApartment = false;
        inPod = true;
        liftRideWithPlayer = false;
        liftRideOffsetY = 0f;
        liftFloor = toFloor;
        liftTarget = toFloor;
        liftState = 0;
        liftDoorT = 0f;
        liftOpenTimer = 0f;
        liftCabin.localPosition = liftCabinBase + new Vector3(0f, PodFloorY(liftFloor), 0f);
        ApplyLiftDoors();
        TeleportPlayer(LiftCabinWorld() + new Vector3(0f, 0.1f, 0.25f), 180f);
        pc.SetPitch(0f);
        ApplyFog();
        liftState = 1;
        liftDoorT = 0f;
        if (clipLiftDoor != null) PlayClip(clipLiftDoor, 0.45f);
        UpdateLiftBlockers();
        consciousness = 40f;
        if (blackoutText != null)
            blackoutText.text = "Ты очнулся в лифте.\nЭтаж " + (liftFloor + 1) + "\n\nСознание " + Mathf.RoundToInt(consciousness) + "%";
        AddDiary("Обморок. Ты очнулся в лифте на " + (liftFloor + 1) + " этаже. Сознание " + Mathf.RoundToInt(consciousness) + "%");
        yield return new WaitForSecondsRealtime(1.3f);

        float t2 = 0f;
        while (t2 < 1.9f)
        {
            t2 += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t2 / 1.9f);
            if (blackoutGroup != null) blackoutGroup.alpha = 1f - k * k;
            yield return null;
        }
        if (blackoutPanel != null) blackoutPanel.SetActive(false);
        Toast("Ты очнулся в лифте. Этаж " + (liftFloor + 1));
        if (!testMode) pc.frozen = false;
        blackoutActive = false;
        entering = false;
        AutoSave();
    }

    void LateUpdate()
    {
        if (cam == null || pc == null) return;
        float sev = MindSeverity;
        float roll = camRoll + blackoutRoll + Mathf.Sin(Time.unscaledTime * 7.5f) * 4.5f * mindPulse * (1f - sev * 0.5f);
        roll += UpdateCameraBob();
        cam.transform.localRotation = Quaternion.Euler(pc.GetPitch(), 0f, roll);
        cam.fieldOfView = GameSettings.Fov + Mathf.Sin(Time.unscaledTime * 1.1f) * 2.2f * sev + mindPulse * 3f;
        UpdateHandPose();
    }

    // Покачивание камеры в стиле нагрудной камеры: камера кренится при повороте головы.
    // Возвращает добавку к roll камеры (градусы). При выключенных эффектах/паузе/интро — 0.
    float UpdateCameraBob()
    {
        float k = GameSettings.CameraBob;
        if (k <= 0.001f || pc.frozen || introActive || paused || Time.timeScale <= 0f || playerGo == null) { cbTilt = 0f; return 0f; }

        float h = Time.unscaledDeltaTime;
        h = Mathf.Min(h, 0.05f);

        // наклон головы при повороте (инерция): чем резче повернули — тем больше крен
        float yawNow = playerGo.transform.eulerAngles.y;
        float dyaw = Mathf.DeltaAngle(cbPrevPosYaw, yawNow);
        cbPrevPosYaw = yawNow;
        float dpitch = pc.GetPitch() - cbPrevPosPitch;
        cbPrevPosPitch = pc.GetPitch();

        // усиленный крен: поворот влево кренит левее, наклон вверх/вниз добавляет крен;
        // амплитуда заметно больше + лёгкая возвратная «пружина»
        float tiltTarget = Mathf.Clamp(dyaw * 2.6f, -12f, 12f) + Mathf.Clamp(-dpitch * 1.9f, -7f, 7f);
        cbTilt = Mathf.Lerp(cbTilt, tiltTarget, Mathf.Clamp01(h * 9f));

        // небольшой фактор низкого сознания усиливает крен
        float fearK = 1f + (1f - Mathf.Clamp01(MindSeverity / 0.6f)) * 0.6f + mindPulse * 0.9f;
        return cbTilt * k * fearK;
    }

    // --- VHS и тепловизор -------------------------------------------------------

    string FormatTime(float sec)
    {
        int s = Mathf.Max(0, (int)sec);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    void ToggleThermal()
    {
        thermalOn = !thermalOn;
        if (thermalOn)
        {
            if (thermalImage != null) thermalImage.texture = sceneRT;
            if (thermalPanel != null) thermalPanel.SetActive(true);
            thermalStart = Time.unscaledTime;
        }
        else if (thermalPanel != null) thermalPanel.SetActive(false);
    }

    // --- взаимодействие ----------------------------------------------------------

    void UpdateInteract()
    {
        if (interactText == null || playerGo == null) return;
        if (paused || uiSwitching || entering || dialogOpen || ScreenFade.Ensure().Alpha > 0.05f)
        { interactText.text = ""; return; }
        var kb = Keyboard.current;
        string prompt = "";
        PodDoor target = null;
        Vector3 p = playerGo.transform.position;
        AptAnomaly nearAn = null;
        Pickup nearPk = null;
        NpcInfo nearNpc = null;
        AptDoor aptNear = null;
        TrashBag nearBag = null;
        bool nearMeter = false, valveNear = false, shopNear = false;
        float shopD = 99f;
        bool inCabin = false; int pf = 0; int panelFloor = -1;
        int selKind = 0;            // 1 предмет-подбор, 2 мусорный пакет, 3 аномалия, 4 счётчик
        float aptD = 99f, valveD = 99f;

        if (inApartment)
        {
            float dExit = new Vector2(p.x - aptExitCenter.x, p.z - aptExitCenter.z).magnitude;
            float anD = 99f, pkD = 99f, bagD = 99f, meterD = 99f;
            foreach (var a in anomalies)
            {
                if (a.found) continue;
                float dd = new Vector2(p.x - a.pos.x, p.z - a.pos.z).magnitude;
                if (dd < 2.7f && dd < anD) { anD = dd; nearAn = a; }
            }
            foreach (var pk in pickups)
            {
                if (pk.taken) continue;
                float dd = new Vector2(p.x - pk.pos.x, p.z - pk.pos.z).magnitude;
                if (dd < 1.7f && dd < pkD) { pkD = dd; nearPk = pk; }
            }
            if (npc != null && !npc.gone && npc.go != null && npc.go.activeSelf)
            {
                Vector3 np = npc.go.transform.position;
                if (new Vector2(p.x - np.x, p.z - np.z).magnitude < 2.0f) nearNpc = npc;
            }
            if (orderExtra == 0 && !carryingBag)
            {
                foreach (var tb in trashBags)
                {
                    if (tb.taken) continue;
                    float dd = new Vector2(p.x - tb.pos.x, p.z - tb.pos.z).magnitude;
                    if (dd < 1.7f && dd < bagD) { bagD = dd; nearBag = tb; }
                }
            }
            if (orderExtra == 1 && !orderTaskDone)
            {
                float dm = new Vector2(p.x - meterPos.x, p.z - meterPos.z).magnitude;
                if (dm < 2.0f && Mathf.Abs(p.y - meterPos.y) < 1.6f) { meterD = dm; nearMeter = true; }
            }
            // выбор ближайшей цели с учётом направления взгляда (что перед глазами — то и в приоритете)
            Vector3 fwd = playerGo.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            float bestS = 999f;
            if (nearPk != null) { float s = TargetScore(p, fwd, nearPk.pos, pkD); if (s < bestS) { bestS = s; selKind = 1; } }
            if (nearBag != null) { float s = TargetScore(p, fwd, nearBag.pos, bagD); if (s < bestS) { bestS = s; selKind = 2; } }
            if (nearAn != null) { float s = TargetScore(p, fwd, nearAn.pos, anD); if (s < bestS) { bestS = s; selKind = 3; } }
            if (nearMeter) { float s = TargetScore(p, fwd, meterPos, meterD); if (s < bestS) { bestS = s; selKind = 4; } }

            if (dExit < 2.0f) prompt = "[E] Выйти в подъезд";
            else if (nearNpc != null)
                prompt = nearNpc.infected ? (hasKnife ? "[E] Отпугнуть ножом" : (slotOwned[5] ? "[E] Ударить ломом" : "[E] Оттолкнуть заражённого")) : "[E] Поговорить с жильцом";
            else if (selKind == 1) prompt = "[E] Взять: " + nearPk.name;
            else if (selKind == 2) prompt = "[E] Взять мусорный пакет";
            else if (selKind == 3)
            {
                bool hasTool = shownSlot == nearAn.needSlot && slotOwned[nearAn.needSlot];
                if (hasTool)
                {
                    float pct = (repairTarget == nearAn ? Mathf.Clamp01(repairHoldT / RepairTime(nearAn)) : 0f) * 100f;
                    prompt = "Ремонт: " + nearAn.name + " (" + nearAn.fault + ") · удерживай E · " + Mathf.RoundToInt(pct) + "%";
                }
                else prompt = "Починить: " + nearAn.name + " (" + nearAn.fault + ") · нужен " + SlotNames[nearAn.needSlot] + " · слот " + (nearAn.needSlot + 1);
            }
            else if (selKind == 4)
            {
                float mpct = Mathf.Clamp01(extraHoldT / 1.2f) * 100f;
                prompt = extraHoldT > 0.02f
                    ? "Счётчик: записываю показания… " + Mathf.RoundToInt(mpct) + "%"
                    : "Записать показания счётчика · удерживай E";
            }
        }
        else if (inPod)
        {
            float dExit = new Vector2(p.x - podDoorCenter.x, p.z - podDoorCenter.z).magnitude;
            pf = PodPlayerFloor(p);
            inCabin = PlayerInCabin(p);
            panelFloor = PodLiftPanelNear(p);
            float bestApt = 1.85f;
            foreach (var ad in aptDoors)
            {
                if (ad.floor != pf) continue;
                float dd = new Vector2(p.x - ad.center.x, p.z - ad.center.z).magnitude;
                if (dd < bestApt) { bestApt = dd; aptNear = ad; aptD = dd; }
            }
            bool exitAvail = dExit < 2.2f && pf == 0;
            if (pf == orderFloor && orderExtra == 2 && !orderTaskDone)
            {
                Vector3 vp = PodOrigin + new Vector3(-2.72f, PodFloorY(pf) + 1.35f, 4.0f);
                valveD = new Vector2(p.x - vp.x, p.z - vp.z).magnitude;
                valveNear = valveD < 1.55f;
            }
            bool aptCloser = aptNear != null && (!exitAvail || aptD < dExit) && !(valveNear && valveD < aptD);
            if (aptCloser)
                prompt = aptNear.flat == orderFlat ? ("[E] Открыть кв. " + aptNear.flat) : ("Дверь кв. " + aptNear.flat + " заперта");
            else if (exitAvail) prompt = "[E] Выйти во двор";
            else if (valveNear)
                prompt = extraHoldT > 0.02f
                    ? ("Стояк: перекрываю… " + Mathf.RoundToInt(Mathf.Clamp01(extraHoldT / 1.4f) * 100f) + "%")
                    : "Перекрыть стояк · удерживай E";
            else if (pf == PodFloors - 1 && new Vector2(p.x - exit100Center.x, p.z - exit100Center.z).magnitude < 1.6f)
                prompt = allOrdersDone ? "[E] КВАРТИРА 100 — ВЫХОД" : ("Кв. 100 заперта: выполни все заказы (осталось " + orderQueue.Count + ")");
            else if (inCabin)
            {
                if (liftState == 2 && liftFloor == pf)
                {
                    int dest = allOrdersDone ? (PodFloors - 1) : (orderFloor != liftFloor ? orderFloor : 0);
                    prompt = "[E] Ехать на " + (dest + 1) + " этаж" + (allOrdersDone && dest == PodFloors - 1 ? " (выход)" : "");
                }
            }
            else if (panelFloor >= 0 && liftState == 0)
                prompt = liftFloor == panelFloor ? "[E] Открыть лифт" : "[E] Вызвать лифт";
        }
        else
        {
            float bd = 2.3f;
            foreach (var d in doors)
            {
                float dd = new Vector2(p.x - d.outside.x, p.z - d.outside.z).magnitude;
                if (dd < bd) { bd = dd; target = d; }
            }
            float dbins = new Vector2(p.x - BinsPos.x, p.z - BinsPos.z).magnitude;
            shopD = new Vector2(p.x - ShopDoorPoint.x, p.z - ShopDoorPoint.z).magnitude;
            shopNear = shopD < 2.7f;
            float dbox = boxWorldPos.sqrMagnitude > 0.01f ? new Vector2(p.x - boxWorldPos.x, p.z - boxWorldPos.z).magnitude : 999f;
            bool boxNear = dbox < 2.8f;
            if (dbins < 2.6f && (carryingBag || (target == null && !shopNear && !boxNear)))
                prompt = carryingBag ? "[E] Выбросить мусор в бак" : "Мусорные баки";
            else if (boxNear)
            {
                int got = GunfireCodeLetters();
                if (boxOpened) prompt = "Ящик GUNFIRE открыт — G22 у тебя";
                else if (got >= 7) prompt = "[E] Ввести пароль и открыть ящик GUNFIRE";
                else prompt = "Ящик GUNFIRE · найдено букв: " + got + "/7";
            }
            else if (shopNear && target == null) prompt = "[E] Магазин «Хозтовары»";
            else if (target != null) prompt = "[E] Открыть подъезд";
        }

        interactText.text = prompt;
        nearestDoor = target;

        bool holdE = kb != null && kb.eKey.isPressed;
        if (debugHoldEAt >= 0f && Time.unscaledTime >= debugHoldEAt && Time.unscaledTime <= debugHoldEUntil) holdE = true;
        bool pressE = kb != null && kb.eKey.wasPressedThisFrame;
        if (autoEAt >= 0f && Time.unscaledTime >= autoEAt) { pressE = true; autoEAt = -1f; }

        // Удержание E: ремонт аномалии (нужный инструмент в руке), счётчик, стояк
        if (inApartment)
        {
            bool holdingOnAn = selKind == 3 && nearAn != null && shownSlot == nearAn.needSlot && slotOwned[nearAn.needSlot] && holdE && !carryingBag;
            if (holdingOnAn)
            {
                if (repairTarget != nearAn) { repairTarget = nearAn; repairHoldT = 0f; repairTargetT = 0f; }
                repairHoldT += Time.deltaTime;
                repairTargetT += Time.deltaTime;
                if (repairTargetT >= 0.35f) { repairTargetT = 0f; PlayRand(repairClips, 0.28f, 0.9f, 1.1f); }
                if (repairHoldT >= RepairTime(nearAn))
                {
                    repairHoldT = 0f; repairTargetT = 0f; repairTarget = null;
                    CompleteAnomaly(nearAn);
                    return;
                }
            }
            else if (repairTarget != null)
            {
                repairHoldT = Mathf.Max(0f, repairHoldT - Time.deltaTime * 1.6f);
                repairTargetT = 0f;
                if (repairHoldT <= 0f) repairTarget = null;
            }
            if (selKind == 4 && holdE && !carryingBag && !holdingOnAn)
            {
                extraHoldT += Time.deltaTime;
                extraHoldTick += Time.deltaTime;
                if (extraHoldTick >= 0.45f) { extraHoldTick = 0f; if (clipSwitch != null) PlayClip(clipSwitch, 0.4f); else PlayOne(clipTap, 0.4f); }
                if (extraHoldT >= 1.2f)
                {
                    extraHoldT = 0f; extraHoldTick = 0f;
                    CompleteMeter();
                    return;
                }
            }
            else if (extraHoldT > 0f && selKind != 4)
            {
                extraHoldT = Mathf.Max(0f, extraHoldT - Time.deltaTime * 1.6f);
                extraHoldTick = 0f;
            }
        }
        else if (inPod)
        {
            if (valveNear && holdE && !carryingBag)
            {
                extraHoldT += Time.deltaTime;
                extraHoldTick += Time.deltaTime;
                if (extraHoldTick >= 0.45f) { extraHoldTick = 0f; PlayRand(repairClips, 0.28f, 0.9f, 1.1f); }
                if (extraHoldT >= 1.4f)
                {
                    extraHoldT = 0f; extraHoldTick = 0f;
                    CompleteValve();
                    return;
                }
            }
            else if (extraHoldT > 0f)
            {
                extraHoldT = Mathf.Max(0f, extraHoldT - Time.deltaTime * 1.6f);
                extraHoldTick = 0f;
            }
        }
        if (!pressE) return;

        if (inApartment)
        {
            float dExit = new Vector2(p.x - aptExitCenter.x, p.z - aptExitCenter.z).magnitude;
            if (dExit < 2.0f) { StartCoroutine(ExitApartmentRoutine()); return; }
            if (nearNpc != null)
            {
                if (nearNpc.infected)
                {
                    if (hasKnife) RepelInfected(nearNpc);
                    else if (slotOwned[5]) CrowbarHitNpc(nearNpc);
                    else PushInfected(nearNpc);
                    return;
                }
                OpenDialog(nearNpc);
                return;
            }
            if (selKind == 1 && nearPk != null && !nearPk.taken)
            {
                nearPk.taken = true;
                if (nearPk.go != null) nearPk.go.SetActive(false);
                // буква GUNFIRE
                if (nearPk.letterIndex >= 0)
                {
                    lettersFound[nearPk.letterIndex] = true;
                    char ch = GunfireCode[nearPk.letterIndex];
                    PlayOne(clipDing, 0.6f);
                    int got = GunfireCodeLetters();
                    AddDiary("Найдена буква «" + ch + "» — " + got + "/7 (" + GunfireCode + ")");
                    Toast("Буква «" + ch + "» найдена! " + got + "/7 — пароль ящика");
                    UpdateGunfireCrateLights();
                    return;
                }
                if (aptFlat == orderFlat && nearPk.stateIndex >= 0 && nearPk.stateIndex < orderPickupTaken.Length) orderPickupTaken[nearPk.stateIndex] = true;
                if (nearPk.name == "Нож")
                {
                    // ножи выпадают только из кейса в меню — в квартирах их не подобрать
                    Toast("Ножи выпадают из кейса в меню («МАГАЗИН» → Кейс)");
                    return;
                }
                int si = SlotByName(nearPk.name);
                bool already = si >= 0 && slotOwned[si];
                if (si < 0) { si = 2; hasKey = true; }
                slotOwned[si] = true;
                if (si == 2) hasKey = true;
                RefreshHotbar();
                AddDiary((already ? "Ещё один инструмент: " : "Найден инструмент: ") + nearPk.name + " (слот " + (si + 1) + ", кв. " + aptFlat + ")");
                Toast(already ? ("Уже есть: " + nearPk.name) : ("Взято: " + nearPk.name + " · слот " + (si + 1) + " — нажми " + (si + 1)));
                return;
            }
            if (selKind == 2 && nearBag != null && !carryingBag)
            {
                PickupBag(nearBag);
                return;
            }
            if (selKind == 3 && nearAn != null)
            {
                if (shownSlot == nearAn.needSlot && slotOwned[nearAn.needSlot])
                    Toast("Удерживай E, чтобы починить: " + nearAn.name);
                else
                {
                    PlayOne(clipWrong, 0.6f);
                    Toast("Нужен инструмент: " + SlotNames[nearAn.needSlot] + " — слот " + (nearAn.needSlot + 1) + " (нажми " + (nearAn.needSlot + 1) + ")");
                }
                return;
            }
            if (selKind == 4 && nearMeter)
            {
                Toast("Удерживай E, чтобы записать показания счётчика");
                return;
            }
            return;
        }
        if (inPod)
        {
            float dExit = new Vector2(p.x - podDoorCenter.x, p.z - podDoorCenter.z).magnitude;
            bool exitHere = dExit < 2.2f && pf == 0;
            bool aptCloser = aptNear != null && (!exitHere || aptD < dExit) && !(valveNear && valveD < aptD);
            if (aptCloser)
            {
                if (aptNear.flat == orderFlat) StartCoroutine(EnterApartmentRoutine(aptNear));
                else Toast("Дверь заперта. Нужен заказ в эту квартиру.");
                return;
            }
            if (exitHere) { StartCoroutine(ExitPodRoutine()); return; }
            if (valveNear)
            {
                Toast("Удерживай E, чтобы перекрыть стояк");
                return;
            }
            if (inCabin)
            {
                if (liftState == 2 && liftFloor == pf)
                {
                    int dest = allOrdersDone ? (PodFloors - 1) : (orderFloor != liftFloor ? orderFloor : 0);
                    if (!allOrdersDone && dest == orderFloor && liftFloor != orderFloor && liftRng.NextDouble() > 0.04)
                    {
                        do { dest = liftRng.Next(0, PodFloors); } while (dest == liftFloor || dest == orderFloor);
                        AddDiary("Лифт повёз не туда: этаж " + (dest + 1));
                        Toast("Лифт поехал куда-то не туда...");
                    }
                    else Toast("Лифт едет на " + (dest + 1) + " этаж");
                    liftTarget = dest; liftState = 3; liftOpenTimer = 0f;
                }
                return;
            }
            if (pf == PodFloors - 1 && new Vector2(p.x - exit100Center.x, p.z - exit100Center.z).magnitude < 1.6f)
            {
                if (allOrdersDone) { OpenEndingChoice(); return; }
                Toast("Заперто. Сначала выполни все заказы (осталось " + orderQueue.Count + ")");
                return;
            }
            if (panelFloor >= 0 && liftState == 0)
            {
                if (liftFloor == panelFloor) { liftState = 1; liftDoorT = 0f; if (clipLiftDoor != null) PlayClip(clipLiftDoor, 0.45f); }
                else
                {
                    liftTarget = panelFloor; liftMoveT = 0f;
                    liftMoveDur = 0.7f + 0.3f * Mathf.Abs(panelFloor - liftFloor);
                    liftState = 4; UpdateLiftBlockers();
                }
            }
            return;
        }
        if (carryingBag && new Vector2(p.x - BinsPos.x, p.z - BinsPos.z).magnitude < 2.6f) { DeliverBag(); return; }
        float dboxE = boxWorldPos.sqrMagnitude > 0.01f ? new Vector2(p.x - boxWorldPos.x, p.z - boxWorldPos.z).magnitude : 999f;
        if (!boxOpened && dboxE < 2.8f)
        {
            TryOpenGunfireCrate();
            return;
        }
        if (shopNear) { OpenShop(); return; }
        if (target != null) StartCoroutine(EnterPodRoutine(target));
    }

    // --- ремонт, прогресс смены, ИИ заражённого -----------------------------------------

    // Оценка цели взаимодействия: ближе — лучше; то, что прямо перед глазами, в приоритете
    float TargetScore(Vector3 p, Vector3 fwd, Vector3 target, float d)
    {
        Vector3 to = target - p; to.y = 0f;
        float align = to.sqrMagnitude > 0.0001f ? Vector3.Dot(fwd, to.normalized) : 0f;
        float k = align > 0.55f ? 0.65f : (align < 0f ? 1.3f : 1f);
        return d * k;
    }

    float RepairTime(AptAnomaly an)
    {
        if (an == null) return 1.6f;
        if (an.needSlot == 5) return 2.0f;   // Лом
        if (an.needSlot == 4) return 1.2f;   // Изолента
        return 1.6f;
    }

    void CompleteAnomaly(AptAnomaly an)
    {
        if (an == null || an.found) return;
        an.found = true;
        if (aptFlat == orderFlat && an.stateIndex >= 0 && an.stateIndex < orderAnomalyFound.Length) orderAnomalyFound[an.stateIndex] = true;
        foundAnomalies++;
        UpdateOrderText();
        PlayRandOr(repairClips, clipRepair, 0.72f, 0.9f, 1.05f);
        mindPulse = Mathf.Max(mindPulse, 0.45f);
        AddDiary("Починено: " + an.name + " (" + an.fault + ", " + SlotNames[an.needSlot] + ") · кв. " + aptFlat);
        StartCoroutine(RepairFx(an));
        AlertNpcByNoise(6.5f);
        if (foundAnomalies >= orderAnomalies)
        {
            if (orderTaskDone) FinishOrder();
            else Toast("Починено: " + an.name + " (" + foundAnomalies + "/" + orderAnomalies + ") · осталось поручение: " + ExtraName());
        }
        else Toast("Починено: " + an.name + " (" + foundAnomalies + "/" + orderAnomalies + ")");
    }

    IEnumerator RepairFx(AptAnomaly an)
    {
        Transform tr = an.go != null ? an.go.transform : null;
        var fxRoot = new GameObject("RepairFx").transform;
        fxRoot.SetParent(dynamicRoot, false);
        fxRoot.position = an.pos;
        var matA = Tint(mWinLit, new Color(1f, 0.85f, 0.5f));
        var matB = Tint(mWinDark, new Color(0.6f, 0.75f, 0.9f));
        var frnd = new System.Random();
        var parts = new List<Transform>();
        var vels = new List<Vector3>();
        var scales = new List<float>();
        for (int i = 0; i < 12; i++)
        {
            float sc = 0.025f + (float)frnd.NextDouble() * 0.035f;
            var p = HPart(fxRoot, PrimitiveType.Cube, Vector3.zero, Vector3.one * sc, Vector3.zero, i % 3 == 0 ? matB : matA);
            p.transform.position = an.pos + new Vector3(((float)frnd.NextDouble() - 0.5f) * 0.5f, ((float)frnd.NextDouble() - 0.5f) * 0.35f, ((float)frnd.NextDouble() - 0.5f) * 0.5f);
            parts.Add(p.transform);
            vels.Add(new Vector3(((float)frnd.NextDouble() - 0.5f) * 2.4f, 0.8f + (float)frnd.NextDouble() * 2.0f, ((float)frnd.NextDouble() - 0.5f) * 2.4f));
            scales.Add(sc);
        }
        float t = 0f;
        Vector3 baseScale = tr != null ? tr.localScale : Vector3.one;
        while (t < 0.55f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.5f);
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null) continue;
                vels[i] += Vector3.down * 6f * Time.deltaTime;
                parts[i].position += vels[i] * Time.deltaTime;
                parts[i].localScale = Vector3.one * Mathf.Lerp(scales[i], 0f, k);
            }
            if (tr != null) tr.localScale = baseScale * Mathf.Max(0.01f, 1f - k * k);
            yield return null;
        }
        if (tr != null) tr.gameObject.SetActive(false);
        if (fxRoot != null) Destroy(fxRoot.gameObject);
    }

    void FinishOrder()
    {
        int old = orderFlat;
        ordersDone++;
        money += OrderReward;
        UpdateMoneyHud();
        AddDiary("Заказ выполнен: кв. " + old + " · +" + OrderReward + " ₽ (всего " + money + " ₽)");
        if (carryingBag) { carryingBag = false; ShowBagInHand(false); drawing = true; drawT = 0f; }
        AlertNpcByNoise(9f);
        NextOrder();
        if (allOrdersDone)
        {
            AddDiary("Все заказы выполнены! Открыт выход — кв. 100, 8 этаж");
            Toast("Все заказы выполнены! Выход открыт: кв. 100, 8 этаж · всего " + money + " ₽");
        }
        else
        {
            Toast("Заказ выполнен (кв. " + old + ")! +" + OrderReward + " ₽ · новый заказ: кв. " + orderFlat);
        }
        AutoSave();
    }

    void RepelInfected(NpcInfo who) { RepelInfected(who, false); }

    void RepelInfected(NpcInfo who, bool byCrowbar)
    {
        if (who == null) return;
        who.gone = true;
        orderNpcGone = true;
        if (who.go != null) who.go.SetActive(false);
        if (byCrowbar)
        {
            PlayRandOr(clankClips, clipRepair, 0.9f, 0.9f, 1.05f);
            PlayRandOr(screamClips, clipScream, 0.75f, 0.9f, 1.15f);
            AddDiary("Заражённый жилец прогнан ломом (кв. " + aptFlat + ")");
            Toast("Ты прогнал заражённого жильца ломом");
        }
        else
        {
            PlayRandOr(screamClips, clipScream, 0.6f, 0.95f, 1.15f);
            AddDiary("Заражённый жилец отпугнут ножом (кв. " + aptFlat + ")");
            Toast("Ты отпугнул заражённого жильца ножом");
        }
    }

    void PushInfected(NpcInfo who)
    {
        if (who == null || who.go == null) return;
        Vector3 np = who.go.transform.position;
        Vector3 toN = np - playerGo.transform.position; toN.y = 0f;
        if (toN.sqrMagnitude < 0.01f) toN = playerGo.transform.forward;
        Vector3 lp = who.go.transform.localPosition + toN.normalized * 1.8f;
        lp.x = Mathf.Clamp(lp.x, -3.6f, 3.6f);
        lp.z = Mathf.Clamp(lp.z, 1.4f, 10.0f);
        who.go.transform.localPosition = lp;
        who.state = 1; who.stunT = 1.3f; who.stateT = 0f;
        PlayRandOr(growlClips, clipGrowl, 0.85f, 0.9f, 1.1f);
        consciousness = Mathf.Max(0f, consciousness - 10f);
        mindPulse = 0.7f;
        AddDiary("Оттолкнул заражённого жильца. Сознание: " + Mathf.RoundToInt(consciousness));
        Toast("Ты оттолкнул заражённого. Сознание " + Mathf.RoundToInt(consciousness));
    }

    // Зомби реагируют только на то, что видят: шум их не поднимает (просто стоят на месте).
    void AlertNpcByNoise(float radius)
    {
    }

    void UpdateInfectedNpc(float dt)
    {
        if (npc == null || npc.gone || npc.go == null || !npc.go.activeSelf || playerGo == null) return;
        if (paused || dialogOpen || entering || blackoutActive || endingShown) return;
        Vector3 pp = playerGo.transform.position;
        Vector3 np = npc.go.transform.position;
        Vector3 toP = pp - np; toP.y = 0f;
        float dist = toP.magnitude;

        if (npc.stunT > 0f)
        {
            npc.stunT -= dt;
            return;
        }
        Vector3 lpb = npc.go.transform.localPosition;
        if (lpb.y != 0f) { lpb.y = 0f; npc.go.transform.localPosition = lpb; }

        var cc = playerGo.GetComponent<CharacterController>();

        switch (npc.state)
        {
            case 0: // просто стоит на месте; нападает, только когда увидел игрока
                if (CanSeePlayer(npc, pp))
                {
                    npc.state = 1; npc.stateT = 0f; npc.lostT = 0f;
                    PlayRandOr(growlClips, clipGrowl, 0.75f, 0.9f, 1.1f);
                    Toast("Заражённый жилец заметил тебя!");
                    AddDiary("Заражённый жилец в кв. " + aptFlat + " увидел тебя и бросился на тебя");
                    Debug.Log("[ZOMBIE] notice dist=" + dist.ToString("0.0") + " flat=" + aptFlat);
                }
                break;
            case 1: // видит игрока — идёт к нему и атакует
                if (toP.sqrMagnitude > 0.01f)
                    npc.go.transform.rotation = Quaternion.Slerp(npc.go.transform.rotation, Quaternion.LookRotation(toP.normalized, Vector3.up), dt * 6f);
                if (dist > 0.9f)
                {
                    Vector3 step = toP.normalized * npc.zSpeed * dt;
                    Vector3 tl = npc.go.transform.localPosition + step;
                    tl.x = Mathf.Clamp(tl.x, -3.6f, 3.6f);
                    tl.z = Mathf.Clamp(tl.z, 1.4f, 10.0f);
                    npc.go.transform.localPosition = tl;
                }
                if (dist < 1.3f) { npc.state = 2; npc.stateT = 0f; PlayRandOr(growlClips, clipGrowl, 0.95f, 0.85f, 1.15f); Debug.Log("[ZOMBIE] attack windup flat=" + aptFlat); }
                else if (!CanSeePlayer(npc, pp))
                {
                    npc.lostT += dt;
                    if (npc.lostT > 4f) { npc.state = 0; npc.stateT = 0f; npc.lostT = 0f; Debug.Log("[ZOMBIE] lost player, calm down flat=" + aptFlat); }
                }
                else npc.lostT = 0f;
                break;
            case 2: // замах
                npc.stateT += dt;
                if (toP.sqrMagnitude > 0.01f)
                    npc.go.transform.rotation = Quaternion.Slerp(npc.go.transform.rotation, Quaternion.LookRotation(toP.normalized, Vector3.up), dt * 8f);
                if (npc.stateT >= 0.45f)
                {
                    Vector3 pnow = playerGo.transform.position;
                    Vector3 npw = npc.go.transform.position;
                    Vector3 d2 = pnow - npw; d2.y = 0f;
                    if (d2.magnitude < 1.6f) { NpcHitPlayer(npw, d2); Debug.Log("[ZOMBIE] hit flat=" + aptFlat + " mind=" + Mathf.RoundToInt(consciousness)); }
                    npc.state = 3; npc.stateT = 0f;
                }
                break;
            case 3: // передышка
                npc.stateT += dt;
                if (npc.stateT >= 0.85f) { npc.state = 1; npc.stateT = 0f; npc.lostT = 0f; }
                break;
        }
    }

    // Зрение зомби: замечает игрока, только если тот в конусе взгляда, ближе 7.5 м и не за стеной.
    const float ZombieVisionRange = 7.5f;
    const float ZombieVisionHalfAngle = 62f;
    bool CanSeePlayer(NpcInfo who, Vector3 pp)
    {
        if (who == null || who.go == null) return false;
        Vector3 eye = who.go.transform.position + Vector3.up * 1.55f;
        Vector3 tgt = pp + Vector3.up * 1.15f;
        Vector3 to = tgt - eye;
        float d = to.magnitude;
        if (d > who.zVision || d < 0.01f) return false;
        Vector3 flat = pp - who.go.transform.position; flat.y = 0f;
        if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(who.go.transform.forward, flat) > ZombieVisionHalfAngle) return false;
        int mask = ~((1 << 8) | (1 << PlayerLayer));
        RaycastHit hit;
        if (Physics.Linecast(eye, tgt, out hit, mask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == null) return true;
            return hit.collider.transform == playerGo.transform || hit.collider.transform.IsChildOf(playerGo.transform);
        }
        return true;
    }

    void SetRot(Transform tr, Vector3 euler, float dt, float speed)
    {
        if (tr == null) return;
        tr.localRotation = Quaternion.Slerp(tr.localRotation, Quaternion.Euler(euler), Mathf.Clamp01(dt * speed));
    }

    void UpdateNpcVisual(NpcInfo n, float dt)
    {
        if (n == null || n.body == null || paused) return;
        float t = Time.time + n.seed;
        if (!n.infected)
        {
            float breath = Mathf.Sin(t * 1.5f);
            SetRot(n.body, new Vector3(1.2f + breath * 1.3f, 0f, Mathf.Sin(t * 0.7f) * 1.2f), dt, 4f);
            SetRot(n.head, new Vector3(Mathf.Sin(t * 0.6f) * 3f, Mathf.Sin(t * 0.45f) * 8f, 0f), dt, 3f);
            SetRot(n.armL, new Vector3(3f + breath * 2f, 0f, 4f), dt, 4f);
            SetRot(n.armR, new Vector3(3f - breath * 2f, 0f, -4f), dt, 4f);
            SetRot(n.legL, Vector3.zero, dt, 6f);
            SetRot(n.legR, Vector3.zero, dt, 6f);
            return;
        }
        if (n.stunT > 0f)
        {
            SetRot(n.body, new Vector3(-14f + Mathf.Sin(t * 9f) * 4f, 0f, Mathf.Sin(t * 13f) * 9f), dt, 14f);
            SetRot(n.head, new Vector3(18f + Mathf.Sin(t * 11f) * 8f, Mathf.Sin(t * 7f) * 10f, 0f), dt, 14f);
            SetRot(n.armL, new Vector3(-10f + Mathf.Sin(t * 12f) * 8f, 0f, 14f), dt, 14f);
            SetRot(n.armR, new Vector3(-10f + Mathf.Sin(t * 12f + 1.5f) * 8f, 0f, -14f), dt, 14f);
            SetRot(n.legL, new Vector3(8f, 0f, 0f), dt, 10f);
            SetRot(n.legR, new Vector3(-8f, 0f, 0f), dt, 10f);
            return;
        }
        switch (n.state)
        {
            case 1:
            {
                n.walkPhase += dt * 9.5f;
                float sw = Mathf.Sin(n.walkPhase);
                float bob = Mathf.Abs(Mathf.Cos(n.walkPhase));
                n.body.localPosition = new Vector3(0f, 0.9f + bob * 0.03f, 0f);
                SetRot(n.body, new Vector3(8f, 0f, Mathf.Sin(n.walkPhase) * 5f), dt, 14f);
                SetRot(n.head, new Vector3(-4f + Mathf.Sin(t * 8f) * 3f, Mathf.Sin(t * 5f) * 12f, 0f), dt, 10f);
                SetRot(n.legL, new Vector3(sw * 34f, 0f, 0f), dt, 18f);
                SetRot(n.legR, new Vector3(-sw * 34f, 0f, 0f), dt, 18f);
                SetRot(n.armL, new Vector3(-sw * 28f - 15f, 0f, 8f), dt, 18f);
                SetRot(n.armR, new Vector3(sw * 28f - 15f, 0f, -8f), dt, 18f);
                break;
            }
            case 2:
            {
                n.body.localPosition = new Vector3(0f, 0.9f, 0f);
                SetRot(n.body, new Vector3(14f, 0f, 0f), dt, 12f);
                SetRot(n.head, new Vector3(-6f, 0f, 0f), dt, 10f);
                SetRot(n.armL, new Vector3(-105f, 0f, 12f), dt, 16f);
                SetRot(n.armR, new Vector3(-105f, 0f, -12f), dt, 16f);
                SetRot(n.legL, new Vector3(6f, 0f, 0f), dt, 10f);
                SetRot(n.legR, new Vector3(-6f, 0f, 0f), dt, 10f);
                break;
            }
            case 3:
            {
                n.body.localPosition = new Vector3(0f, 0.88f, 0f);
                SetRot(n.body, new Vector3(10f + Mathf.Sin(t * 6f) * 2f, 0f, 0f), dt, 10f);
                SetRot(n.head, new Vector3(6f, 0f, 0f), dt, 8f);
                SetRot(n.armL, new Vector3(-20f, 0f, 8f), dt, 10f);
                SetRot(n.armR, new Vector3(-20f, 0f, -8f), dt, 10f);
                SetRot(n.legL, new Vector3(4f, 0f, 0f), dt, 8f);
                SetRot(n.legR, new Vector3(-4f, 0f, 0f), dt, 8f);
                break;
            }
            default:
            {
                n.body.localPosition = new Vector3(0f, 0.9f + Mathf.Sin(t * 2f) * 0.008f, 0f);
                SetRot(n.body, new Vector3(6f + Mathf.Sin(t * 2f) * 2f, 0f, Mathf.Sin(t * 1.3f) * 3f), dt, 6f);
                SetRot(n.head, new Vector3(10f, Mathf.Sin(t * 3.1f) * 14f, Mathf.Sin(t * 4.3f) * 5f), dt, 8f);
                SetRot(n.armL, new Vector3(4f, 0f, 6f), dt, 6f);
                SetRot(n.armR, new Vector3(4f, 0f, -6f), dt, 6f);
                SetRot(n.legL, Vector3.zero, dt, 8f);
                SetRot(n.legR, Vector3.zero, dt, 8f);
                break;
            }
        }

        // анимация рта: открывается/закрывается, пока идёт диалог (жилец «говорит»)
        if (n.mouth != null)
        {
            if (dialogOpen && !n.infected && npc == n)
            {
                // открывание в «такте речи» (псевдослучайно быстрее при разговоре)
                float talk = Mathf.Sin(t * 9f) * 0.5f + Mathf.Sin(t * 4.7f) * 0.5f;
                float open = Mathf.Clamp01(0.35f + talk * 0.65f);
                float sy = n.mouthScale0.y * Mathf.Max(1f, 1f + open * 2.6f);
                n.mouth.localScale = new Vector3(n.mouthScale0.x, sy, n.mouthScale0.z);
            }
            else
            {
                n.mouth.localScale = Vector3.Slerp(n.mouth.localScale, n.mouthScale0, Mathf.Clamp01(dt * 10f));
            }
        }
    }

    void NpcHitPlayer(Vector3 npw, Vector3 d2)
    {
        if (screamClips.Length > 0) PlayRand(screamClips, 0.9f, 0.9f, 1.15f);
        else PlayOne(clipScream, 0.9f);
        float zdmg = npc != null && npc.infected ? npc.zDmg : 20f;
        consciousness = Mathf.Max(0f, consciousness - zdmg * GameSettings.DamageScale);
        mindPulse = 1f;
        Vector3 dir = d2.sqrMagnitude > 0.01f ? d2.normalized : Vector3.back;
        Vector3 pnow = playerGo.transform.position;
        Vector3 np = pnow + dir * 1.15f;
        Vector3 lp = np - AptOrigin;
        lp.x = Mathf.Clamp(lp.x, -3.7f, 3.7f);
        lp.z = Mathf.Clamp(lp.z, 1.0f, 10.0f);
        TeleportPlayer(new Vector3(AptOrigin.x + lp.x, pnow.y, AptOrigin.z + lp.z), playerGo.transform.eulerAngles.y);
        AddDiary("Заражённый жилец ударил! Сознание: " + Mathf.RoundToInt(consciousness));
        Toast("Заражённый жилец ударил! Сознание " + Mathf.RoundToInt(consciousness));
    }

    // --- сохранение прогресса ------------------------------------------------------------

    SaveData BuildSaveData(out Vector3 pos, out float yaw, out float pitch)
    {
        pos = playerGo.transform.position; yaw = playerGo.transform.eulerAngles.y; pitch = pc.GetPitch();
        bool saveInPod = inPod;
        if (inApartment)
        {
            // из квартиры сохраняемся у её двери в подъезде
            pos = aptReturnPos; yaw = aptReturnYaw; pitch = 0f; saveInPod = true;
        }
        var d = new SaveData();
        d.consciousness = consciousness;
        d.money = money; d.ordersDone = ordersDone; d.shiftTime = shiftTime;
        d.allOrdersDone = allOrdersDone;
        d.orderFlat = orderFlat; d.orderSeed = orderSeed; d.foundAnomalies = foundAnomalies;
        d.orderQueue = new List<int>(orderQueue);
        d.anomalyFound = new List<bool>(orderAnomalyFound);
        d.pickupTaken = new List<bool>(orderPickupTaken);
        d.npcGone = orderNpcGone;
        d.slotOwned = new List<bool>(slotOwned);
        d.diary = new List<string>(diary);
        d.inPod = saveInPod;
        d.orderExtra = orderExtra;
        d.orderTaskDone = orderTaskDone;
        d.orderBagsDelivered = orderBagsDelivered;
        d.orderBagsTaken = new List<bool>(orderBagsTaken);
        d.carryingBag = carryingBag;
        d.knife = KnifeModels.CurrentKey();
        // G22 / ящик GUNFIRE
        d.boxOpened = boxOpened;
        d.lettersFound = lettersFound; // 7 фикс. ссылка уже readonly-массив
        d.pistolMag = pistolMag; d.pistolAmmo = pistolAmmo; d.pistolChambered = pistolChambered;
        d.gunFound = slotOwned[9];
        return d;
    }

    void ApplySave(SaveData s)
    {
        if (s == null) return;
        playerGo.transform.position = new Vector3(s.x, s.y, s.z);
        playerGo.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
        pc.SetPitch(s.pitch);
        consciousness = Mathf.Clamp(s.consciousness, 0f, 100f);
        money = s.money; ordersDone = s.ordersDone; shiftTime = s.shiftTime;
        if (s.slotOwned != null && s.slotOwned.Count == HotbarSlots)
        {
            for (int i = 0; i < HotbarSlots; i++) slotOwned[i] = s.slotOwned[i];
            if (!string.IsNullOrEmpty(s.knife)) GameState.SelectedKnife = s.knife;
            ApplyKnifeSlot();
            hasKnife = slotOwned[1]; hasKey = slotOwned[2];
            if (shownSlot >= 0 && shownSlot < HotbarSlots && !slotOwned[shownSlot]) ShowSlotInstant(0);
            RefreshHotbar();
        }
        if (s.diary != null && s.diary.Count > 0) { diary.Clear(); diary.AddRange(s.diary); }
        if (s.orderQueue != null && s.orderQueue.Count > 0)
        {
            orderQueue.Clear();
            orderQueue.AddRange(s.orderQueue);
            allOrdersDone = s.allOrdersDone;
            if (!allOrdersDone)
            {
                orderFlat = Mathf.Clamp(s.orderFlat, 1, PodFloors * 3);
                orderFloor = (orderFlat - 1) / 3;
                orderSlot = (orderFlat - 1) % 3;
                orderAnomalies = 2;
                foundAnomalies = Mathf.Clamp(s.foundAnomalies, 0, orderAnomalies);
                orderSeed = s.orderSeed != 0 ? s.orderSeed : rng.Next(1, int.MaxValue);
                if (s.anomalyFound != null)
                    for (int i = 0; i < orderAnomalyFound.Length && i < s.anomalyFound.Count; i++) orderAnomalyFound[i] = s.anomalyFound[i];
                if (s.pickupTaken != null)
                    for (int i = 0; i < orderPickupTaken.Length && i < s.pickupTaken.Count; i++) orderPickupTaken[i] = s.pickupTaken[i];
                orderNpcGone = s.npcGone;
                orderExtra = Mathf.Clamp(s.orderExtra, 0, 2);
                orderTaskDone = s.orderTaskDone;
                orderBagsDelivered = Mathf.Clamp(s.orderBagsDelivered, 0, 2);
                if (s.orderBagsTaken != null)
                    for (int i = 0; i < orderBagsTaken.Length && i < s.orderBagsTaken.Count; i++) orderBagsTaken[i] = s.orderBagsTaken[i];
                carryingBag = s.carryingBag;
                if (carryingBag) ShowBagInHand(true);
                else ShowBagInHand(false);
                for (int i = 0; i < podValveAngle.Length; i++)
                    podValveAngle[i] = (i == orderFloor && orderExtra == 2 && orderTaskDone) ? 540f : 0f;
            }
            UpdateOrderText();
        }
        else if (s.allOrdersDone)
        {
            allOrdersDone = true;
            orderQueue.Clear();
            UpdateOrderText();
        }
        UpdateMoneyHud();
        inApartment = false;
        inPod = s.inPod || Vector3.Distance(new Vector3(s.x, 0f, s.z), new Vector3(PodOrigin.x, 0f, PodOrigin.z)) < 40f;
        // G22 / ящик GUNFIRE
        boxOpened = s.boxOpened;
        if (s.lettersFound != null && s.lettersFound.Length >= GunfireCode.Length)
            for (int i = 0; i < GunfireCode.Length; i++) lettersFound[i] = s.lettersFound[i];
        if (s.gunFound) slotOwned[9] = true;
        pistolMag = s.pistolMag; pistolAmmo = s.pistolAmmo; pistolChambered = s.pistolChambered;
        GameState.PendingSave = null;
    }

    void AutoSave()
    {
        if (testMode || playerGo == null) return;
        Vector3 pos; float yaw, pitch;
        var d = BuildSaveData(out pos, out yaw, out pitch);
        SaveSystem.Save(d, pos, yaw, pitch, true);
    }

    IEnumerator TestSaveRoutine()
    {
        yield return new WaitForSecondsRealtime(1.0f);
        Vector3 pos; float yaw, pitch;
        var d = BuildSaveData(out pos, out yaw, out pitch);
        d.name = "Тестовое сохранение";
        SaveSystem.Save(d, pos, yaw, pitch, false);
    }

    // Автотест ремонта: чинит обе аномалии подряд и завершает заказ (проверка награды и смены заказа)
    IEnumerator TestRepairAllRoutine()
    {
        yield return new WaitForSecondsRealtime(1.0f);
        for (int guard = 0; guard < 4; guard++)
        {
            if (!inApartment) break;
            AptAnomaly target = null;
            foreach (var a in anomalies)
                if (!a.found && a.go != null && a.go.activeSelf) { target = a; break; }
            if (target == null) break;
            Vector3 lp = target.pos - AptOrigin;
            float px = Mathf.Clamp(lp.x, -3.3f, 3.3f);
            float pz = Mathf.Clamp(lp.z - 1.5f, 1.1f, 10.2f);
            Vector3 stand = AptOrigin + new Vector3(px, 0.1f, pz);
            Vector3 to = new Vector3(target.pos.x - stand.x, 0f, target.pos.z - stand.z);
            float yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
            float dy = (target.pos.y > 1.5f ? target.pos.y - 0.2f : target.pos.y + 0.5f) - (stand.y + 1.72f);
            TeleportPlayer(stand, yaw);
            pc.SetPitch(-Mathf.Atan2(dy, Mathf.Max(0.5f, to.magnitude)) * Mathf.Rad2Deg);
            if (target.needSlot >= 0 && target.needSlot < HotbarSlots)
            {
                slotOwned[target.needSlot] = true;
                hasKnife = slotOwned[1]; hasKey = slotOwned[2];
                hbSlot = target.needSlot;
                ShowSlotInstant(target.needSlot);
                RefreshHotbar();
            }
            float holdStart = Time.unscaledTime + 0.4f;
            debugHoldEAt = holdStart;
            debugHoldEUntil = holdStart + RepairTime(target) + 1.5f;
            int guard2 = 0;
            while (inApartment && !target.found && guard2 < 600) { guard2++; yield return null; }
            debugHoldEAt = -1f; debugHoldEUntil = -1f;
            yield return new WaitForSecondsRealtime(1.2f);
        }
        // после ремонта — выполнить поручение заказа (для проверки полного цикла)
        if (!orderTaskDone && !allOrdersDone && foundAnomalies >= orderAnomalies)
        {
            if (orderExtra == 0)
            {
                orderBagsDelivered = 2;
                carryingBag = false;
                ShowBagInHand(false);
                CompleteExtraTask("Мусор вынесен");
            }
            else if (orderExtra == 1) CompleteMeter();
            else CompleteValve();
        }
    }

    // Автотест поручения: мусор (пакет → баки во дворе), счётчик, стояк
    IEnumerator TestExtraRoutine()
    {
        yield return new WaitForSecondsRealtime(1.0f);
        if (orderExtra == 0)
        {
            if (inApartment && trashBags.Count > 0)
            {
                TrashBag bag = null;
                foreach (var tb in trashBags) if (!tb.taken) { bag = tb; break; }
                if (bag != null)
                {
                    Vector3 lp = bag.pos - AptOrigin;
                    float px = Mathf.Clamp(lp.x, -3.3f, 3.3f);
                    float pz = Mathf.Clamp(lp.z - 1.0f, 1.1f, 10.2f);
                    Vector3 stand = AptOrigin + new Vector3(px, 0.1f, pz);
                    Vector3 to = new Vector3(bag.pos.x - stand.x, 0f, bag.pos.z - stand.z);
                    float yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
                    TeleportPlayer(stand, yaw);
                    pc.SetPitch(50f);
                    yield return new WaitForSecondsRealtime(0.35f);
                    autoEAt = Time.unscaledTime + 0.15f;
                    yield return new WaitForSecondsRealtime(0.9f);
                }
            }
            yield return new WaitForSecondsRealtime(1.4f);
            // двор: к бакам с пакетом в руках
            if (aptRoot != null) { Destroy(aptRoot.gameObject); aptRoot = null; }
            inApartment = false; inPod = false;
            TeleportPlayer(BinsPos + new Vector3(0f, 0.12f, -2.0f), 0f);
            pc.SetPitch(8f);
            ApplyFog();
            if (locText != null) locText.text = "посёлок Вычегодский · двор";
            yield return new WaitForSecondsRealtime(0.5f);
            autoEAt = Time.unscaledTime + 0.15f;
            yield return new WaitForSecondsRealtime(1.2f);
        }
        else if (orderExtra == 1)
        {
            Vector3 stand = meterPos + new Vector3(1.5f, 0.1f - meterPos.y, 0f);
            Vector3 to = meterPos - stand; to.y = 0f;
            float yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
            TeleportPlayer(stand, yaw);
            pc.SetPitch(4f);
            debugHoldEAt = Time.unscaledTime + 0.5f;
            debugHoldEUntil = Time.unscaledTime + 3.5f;
            yield return new WaitForSecondsRealtime(4.0f);
            debugHoldEAt = -1f; debugHoldEUntil = -1f;
        }
        else
        {
            if (aptRoot != null) { Destroy(aptRoot.gameObject); aptRoot = null; }
            inApartment = false; inPod = true;
            float fy = PodFloorY(orderFloor);
            Vector3 stand = PodOrigin + new Vector3(-1.55f, fy + 0.1f, 4.0f);
            TeleportPlayer(stand, 270f);
            pc.SetPitch(2f);
            ApplyFog();
            yield return new WaitForSecondsRealtime(0.6f);
            debugHoldEAt = Time.unscaledTime + 0.4f;
            debugHoldEUntil = Time.unscaledTime + 3.5f;
            yield return new WaitForSecondsRealtime(4.0f);
            debugHoldEAt = -1f; debugHoldEUntil = -1f;
        }
    }

    // --- применение расширенных настроек к сцене, счётчик FPS ---
    float Tune(string key, float normal)
    {
        float v;
        return tuneOverrides.TryGetValue(key, out v) ? v : normal;
    }

    void ApplyRenderScale()
    {
        if (cam == null) return;
        float rs = Mathf.Clamp(Tune("RenderScale", GameSettings.RenderScale), 0.5f, 1.25f);
        if (sceneRT != null && Mathf.Abs(rs - appliedRenderScale) < 0.01f) return;
        appliedRenderScale = rs;
        int bw = Mathf.Min(1280, Mathf.Max(640, Screen.width));
        int bh = Mathf.Min(720, Mathf.Max(360, Screen.height));
        int w = Mathf.Clamp(Mathf.RoundToInt(bw * rs), 320, 3840);
        int h = Mathf.Clamp(Mathf.RoundToInt(bh * rs), 180, 2160);
        RenderTexture old = sceneRT;
        sceneRT = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        sceneRT.filterMode = FilterMode.Bilinear;
        sceneRT.Create();
        cam.targetTexture = sceneRT;
        if (introCam != null) introCam.targetTexture = sceneRT;
        if (bodycamImage != null) bodycamImage.texture = sceneRT;
        if (old != null) old.Release();
        CreateHandRT();
    }

    void ApplySnowSettings()
    {
        bool on = Tune("SnowEnabled", GameSettings.SnowEnabled ? 1f : 0f) > 0.5f;
        float rate = Tune("SnowIntensity", GameSettings.SnowIntensity);
        float size = Tune("SnowSize", GameSettings.SnowSize);
        float wind = Tune("Wind", GameSettings.Wind);
        float bright = Tune("SnowBrightness", GameSettings.SnowBrightness);
        if (snowPs != null)
        {
            var r = snowPs.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.enabled = on;
            if (on && !snowPs.isPlaying) snowPs.Play();
            if (!on && snowPs.isPlaying) snowPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var main = snowPs.main;
            var em = snowPs.emission;
            var vol = snowPs.velocityOverLifetime;
            em.rateOverTime = 280f * rate;
            main.maxParticles = Mathf.Clamp(Mathf.RoundToInt(2200f * Mathf.Max(0.2f, rate)), 100, 6000);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f * size, 0.06f * size);
            vol.enabled = true;
            vol.space = ParticleSystemSimulationSpace.World;
            vol.x = new ParticleSystem.MinMaxCurve(wind * 1.1f);
            vol.y = new ParticleSystem.MinMaxCurve(-0.15f);
            vol.z = new ParticleSystem.MinMaxCurve(wind * 0.3f);
        }
        if (snowGroundMat != null)
            snowGroundMat.SetColor("_BaseColor", new Color(bright, bright, Mathf.Min(1.2f, bright * 1.02f), 1f));
    }

    void ApplyWorldSettings()
    {
        float hour = Mathf.Repeat(Tune("TimeOfDay", GameSettings.TimeOfDay), 24f);
        // ночь: 18:00 → 06:00; nightT: 0 в 18:00, 0.5 в полночь, 1 в 06:00
        float nightT = hour >= 18f ? (hour - 18f) / 12f : (hour + 6f) / 12f;
        gDawn = Mathf.Clamp01((nightT - 0.80f) / 0.20f) * 0.85f;
        Vector3 dir = new Vector3(0.55f, 0.12f + 0.62f * Mathf.Sin(nightT * Mathf.PI), -0.67f).normalized;
        if (moonLight != null)
        {
            moonLight.transform.rotation = Quaternion.LookRotation(-dir);
            moonLight.intensity = 0.42f * Tune("MoonBrightness", GameSettings.MoonBrightness) * (0.55f + 0.45f * Mathf.Sin(nightT * Mathf.PI));
            moonLight.color = Color.Lerp(new Color(0.62f, 0.72f, 1f), new Color(1f, 0.74f, 0.56f), gDawn);
        }
        if (mSky != null)
        {
            mSky.SetVector("_MoonDir", new Vector4(dir.x, dir.y, dir.z, 0f));
            mSky.SetFloat("_StarIntensity", Tune("Stars", GameSettings.Stars) * (1f - 0.75f * gDawn));
        }
        RenderSettings.ambientLight = Color.Lerp(new Color(0.17f, 0.21f, 0.31f), new Color(0.42f, 0.34f, 0.32f), gDawn);
        ApplyFog();
        if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
    }

    void ApplySceneSettings()
    {
        GameSettings.ApplyAll();
        int lim = GameSettings.FpsLimit;
        Application.targetFrameRate = (GameSettings.Vsync || lim <= 0) ? -1 : lim;
        QualitySettings.shadowDistance = GameSettings.ShadowDistance;
        if (cam != null && !introActive) cam.fieldOfView = GameSettings.Fov;
        ApplyRenderScale();
        // мастер-переключатель эффектов и сила размытия
        gFxOn = Tune("Effects", GameSettings.Effects ? 1f : 0f) > 0.5f;
        gMotionBlur = Tune("MotionBlur", GameSettings.MotionBlur);
        gVhsScan = Tune("VhsScanlines", GameSettings.VhsScanlines);
        // постобработка
        bool postOn = gFxOn && Tune("PostFx", GameSettings.PostFx ? 1f : 0f) > 0.5f;
        if (postVol != null) postVol.weight = postOn ? 1f : 0f;
        if (fxBloom != null) fxBloom.intensity.Override(gFxOn ? Tune("Bloom", GameSettings.Bloom) : 0f);
        if (fxCa != null)
        {
            fxCa.contrast.Override(gFxOn ? Tune("Contrast", GameSettings.Contrast) : 0f);
            fxCa.saturation.Override(gFxOn ? Tune("Saturation", GameSettings.Saturation) : 0f);
            fxCa.postExposure.Override(gFxOn ? Tune("Exposure", GameSettings.Exposure) : 0f);
        }
        if (fxVig != null) fxVig.intensity.Override(gFxOn ? Tune("Vignette", GameSettings.Vignette) : 0f);
        // эффекты нагрудной камеры
        if (mBodycam != null)
        {
            mBodycam.SetFloat("_Grain", gFxOn ? Tune("Grain", GameSettings.Grain) : 0f);
            mBodycam.SetFloat("_CA", gFxOn ? Tune("ChromaticAberration", GameSettings.ChromaticAberration) : 0f);
            mBodycam.SetFloat("_Distort", gFxOn ? Tune("LensDistortion", GameSettings.LensDistortion) : 0f);
            mBodycam.SetFloat("_BodyVig", gFxOn ? Tune("BodyVignette", GameSettings.BodyVignette) : 0f);
        }
        if (vhsVig != null)
        {
            float va = gFxOn ? Mathf.Clamp01(Tune("VhsVignette", GameSettings.VhsVignette) * 0.85f) : 0f;
            vhsVig.color = new Color(1f, 1f, 1f, va);
        }
        // мир: снег, небо, туман, луна, время суток
        ApplySnowSettings();
        ApplyWorldSettings();
        // звук
        if (sfxOne != null) sfxOne.volume = Mathf.Clamp01(Tune("VolFx", GameSettings.VolFx));
        if (vhsAudio != null) vhsAudio.volume = 0.22f * Tune("VolVhs", GameSettings.VolVhs);
        // игрок
        if (pc != null)
        {
            pc.walkSpeed = Tune("WalkSpeed", GameSettings.WalkSpeed);
            pc.sprintSpeed = Tune("RunSpeed", GameSettings.RunSpeed);
            if (pc.flashlight != null)
            {
                pc.flashlight.intensity = Tune("FlashIntensity", GameSettings.FlashIntensity);
                pc.flashlight.range = Tune("FlashRange", GameSettings.FlashRange);
                pc.flashlight.spotAngle = Tune("FlashAngle", GameSettings.FlashAngle);
            }
        }
        // подсказки
        bool showHints = Tune("ShowHints", GameSettings.ShowHints ? 1f : 0f) > 0.5f;
        if (hintsVisible != showHints)
        {
            hintsVisible = showHints;
            if (hintText != null) hintText.gameObject.SetActive(hintsVisible);
        }
    }

    void UpdateFps(float dt)
    {
        if (fpsText == null) return;
        bool show = Tune("FpsShow", GameSettings.FpsShow ? 1f : 0f) > 0.5f;
        if (fpsText.gameObject.activeSelf != show) fpsText.gameObject.SetActive(show);
        if (!show) return;
        if (dt <= 0.00005f) return;
        fpsWinFrames++;
        fpsWinTime += dt;
        if (dt > fpsWorstDt) fpsWorstDt = dt;
        fpsSumDt += dt; fpsSumFrames++;
        if (fpsWinTime >= 0.25f)
        {
            fpsCur = fpsWinFrames / fpsWinTime;
            fpsAvg = fpsSumDt > 0.001f ? fpsSumFrames / fpsSumDt : fpsCur;
            fpsMin = 1f / Mathf.Max(0.0001f, fpsWorstDt);
            bool detailed = Tune("FpsDetailed", GameSettings.FpsDetailed ? 1f : 0f) > 0.5f;
            if (detailed)
                fpsText.text = "FPS " + Mathf.RoundToInt(fpsCur) + " · " + (1000f / Mathf.Max(1f, fpsCur)).ToString("0.0") + " мс · сред. " + Mathf.RoundToInt(fpsAvg) + " · мин. " + Mathf.RoundToInt(fpsMin);
            else
                fpsText.text = "FPS " + Mathf.RoundToInt(fpsCur);
            if (fpsSumDt > 6f) { fpsSumDt = 0f; fpsSumFrames = 0; }
            fpsWinFrames = 0; fpsWinTime = 0f; fpsWorstDt = 0f;
        }
    }

    IEnumerator TestSettingsUiRoutine(float scroll)
    {
        yield return new WaitForSecondsRealtime(0.6f);
        if (settingsPanel == null) yield break;
        settingsPanel.SetActive(true);
        yield return null;
        var sr = settingsPanel.GetComponentInChildren<ScrollRect>();
        if (sr != null) { Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = Mathf.Clamp01(scroll); }
    }

    void SetupPostFx()
    {
        if (cam == null) return;
        var camData = cam.GetUniversalAdditionalCameraData();
        if (camData != null) camData.renderPostProcessing = true;
        var volGo = new GameObject("PostFxVolume");
        volGo.transform.SetParent(cam.transform, false);
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.weight = 1f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = prof.Add<Bloom>(true);
        if (bloom != null)
        {
            bloom.intensity.Override(0.75f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));
        }
        var ca = prof.Add<ColorAdjustments>(true);
        if (ca != null)
        {
            ca.contrast.Override(8f);
            ca.saturation.Override(-6f);
            ca.postExposure.Override(0.05f);
        }
        var vig = prof.Add<Vignette>(true);
        if (vig != null)
        {
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(new Color(0.02f, 0.02f, 0.03f));
        }
        vol.sharedProfile = prof;
        postVol = vol;
        fxBloom = bloom;
        fxCa = ca;
        fxVig = vig;
    }

    void SetupBodycam()
    {
        if (cam == null) return;
        int w = Mathf.Min(1280, Mathf.Max(640, Screen.width));
        int h = Mathf.Min(720, Mathf.Max(360, Screen.height));
        sceneRT = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        sceneRT.filterMode = FilterMode.Bilinear;
        sceneRT.Create();
        cam.targetTexture = sceneRT;
        if (bodycamImage != null) bodycamImage.texture = sceneRT;
        SetupHandLayer();
        prevYaw = playerGo.transform.eulerAngles.y;
        prevPitch = pc.GetPitch();
        prevBlurPos = playerGo.transform.position;
    }

    // Рука с предметом теперь рисуется главной камерой как часть модели персонажа —
    // отдельная камера рук, RenderTexture и HandCanvas-слой больше не нужны.
    void SetupHandLayer()
    {
    }

    void CreateHandRT()
    {
    }

    void UpdateBodycam()
    {
        if (playerGo == null || cam == null) return;
        float yawNow = playerGo.transform.eulerAngles.y;
        float pitchNow = pc.GetPitch();
        float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        float dyaw = Mathf.DeltaAngle(prevYaw, yawNow);
        float dpitch = pitchNow - prevPitch;
        Vector3 pos = playerGo.transform.position;
        float moveSpeed = (pos - prevBlurPos).magnitude / dt;
        prevYaw = yawNow; prevPitch = pitchNow; prevBlurPos = pos;
        float angSpeed = (Mathf.Abs(dyaw) + Mathf.Abs(dpitch)) / dt;
        float strength = Mathf.Clamp01(angSpeed / 480f) * 0.085f + Mathf.Clamp01(moveSpeed / 3.2f) * 0.02f;
        strength *= gMotionBlur * (gFxOn ? 1f : 0f);
        Vector2 dv = new Vector2(-Mathf.Clamp(dyaw, -35f, 35f), Mathf.Clamp(dpitch, -25f, 25f));
        if (dv.sqrMagnitude > 0.0001f) dv.Normalize(); else dv = Vector2.zero;
        if (mBodycam != null) mBodycam.SetVector("_BlurDir", new Vector4(dv.x, dv.y, strength, 0f));
        // камера рук повторяет поле зрения основной камеры
        if (handCam != null && cam != null && !Mathf.Approximately(handCam.fieldOfView, cam.fieldOfView)) handCam.fieldOfView = cam.fieldOfView;
    }

    void AddDiary(string s)
    {
        diary.Add("• " + s);
        if (diary.Count > 10) diary.RemoveAt(0);
    }

    string DiaryContent()
    {
        string s = allOrdersDone
            ? "Все заказы выполнены! Выход открыт: кв. 100 (8 этаж)\n"
            : ("Заказ: кв. " + orderFlat + " (этаж " + (orderFloor + 1) + "), починено " + foundAnomalies + "/" + orderAnomalies + ", осталось заказов: " + orderQueue.Count + "\n");
        s += "Сознание: " + Mathf.RoundToInt(consciousness) + "%\n";
        s += "Заработано: " + money + " ₽ · заказов выполнено: " + ordersDone + "/" + (PodFloors * 3) + " · смена: " + FormatTime(shiftTime) + "\n";
        if (!allOrdersDone)
            s += "Поручение: " + ExtraName() + (orderTaskDone ? " ✓" : (orderExtra == 0 ? " (пакеты " + orderBagsDelivered + "/2)" : " — не выполнено")) + "\n";
        string tl = "";
        for (int i = 0; i < HotbarSlots; i++)
            if (slotOwned[i]) tl += (tl.Length > 0 ? " · " : "") + SlotNames[i];
        s += "Инструменты: " + (tl.Length > 0 ? tl : "—") + "\n";
        s += "Чем чинить: Ключ — течь · Тряпка — сырость · Изолента — замыкание · Лом — перекос · Вантуз/Трос — засор\n\nЗаписи:\n";
        for (int i = diary.Count - 1; i >= 0; i--) s += diary[i] + "\n";
        return s;
    }

    void ToggleDiary()
    {
        diaryOpen = !diaryOpen;
        if (diaryPanel != null) diaryPanel.SetActive(diaryOpen);
        if (diaryOpen && diaryText != null) diaryText.text = DiaryContent();
    }

    void PlayOne(AudioClip clip, float vol)
    {
        if (sfxOne != null && clip != null) { sfxOne.pitch = 1f; sfxOne.PlayOneShot(clip, vol); }
    }

    AudioClip LoadSnd(string path)
    {
        var c = Resources.Load<AudioClip>(path);
        if (c == null) Debug.LogWarning("[SND] не найден клип Resources/" + path);
        return c;
    }

    AudioClip[] LoadSndArr(string[] paths)
    {
        var list = new System.Collections.Generic.List<AudioClip>();
        for (int i = 0; i < paths.Length; i++)
        {
            var c = LoadSnd(paths[i]);
            if (c != null) list.Add(c);
        }
        return list.ToArray();
    }

    float SndRand01()
    {
        if (sndRng == null) sndRng = new System.Random();
        return (float)sndRng.NextDouble();
    }

    void PlayClip(AudioClip clip, float vol, float pitch = 1f)
    {
        if (sfxOne == null || clip == null) return;
        sfxOne.pitch = pitch;
        sfxOne.PlayOneShot(clip, vol);
    }

    void PlayRand(AudioClip[] arr, float vol, float pmin = 0.94f, float pmax = 1.06f)
    {
        if (sfxOne == null || arr == null || arr.Length == 0) return;
        var c = arr[sndRng != null ? sndRng.Next(arr.Length) : 0];
        if (c == null) return;
        sfxOne.pitch = pmin + SndRand01() * (pmax - pmin);
        sfxOne.PlayOneShot(c, vol);
    }

    void PlayRandOr(AudioClip[] arr, AudioClip fallback, float vol, float pmin = 0.94f, float pmax = 1.06f)
    {
        if (arr != null && arr.Length > 0) PlayRand(arr, vol, pmin, pmax);
        else PlayOne(fallback, vol);
    }

    AudioClip GenClip(string name, int rate, float seconds, System.Func<float, float> gen)
    {
        int n = Mathf.Max(1, (int)(rate * seconds));
        float[] data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(gen(i / (float)rate), -1f, 1f);
        var c = AudioClip.Create(name, n, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    void InitAudio()
    {
        int rate = 22050;
        var nrnd = new System.Random(77);
        clipVhs = GenClip("vhs", rate, 2f, t => ((float)nrnd.NextDouble() - 0.5f) * 0.045f + Mathf.Sin(t * 2f * Mathf.PI * 50f) * 0.008f);
        clipHum = GenClip("hum", rate, 2f, t => (Mathf.Sin(t * 2f * Mathf.PI * 55f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 110f) * 0.22f + Mathf.Sin(t * 2f * Mathf.PI * 27.5f) * 0.3f) * 0.55f);
        clipStep = GenClip("step", rate, 0.18f, t => (Mathf.Sin(t * 2f * Mathf.PI * 70f) * 0.6f + (((float)nrnd.NextDouble()) - 0.5f) * 0.4f) * Mathf.Exp(-t * 26f));
        clipCreak = GenClip("creak", rate, 0.7f, t => Mathf.Sin(t * 2f * Mathf.PI * (240f + 180f * t)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.7f)) * 0.35f);
        clipDing = GenClip("ding", rate, 1.0f, t => (t < 0.42f ? Mathf.Sin(t * 2f * Mathf.PI * 880f) * Mathf.Exp(-t * 4f) : Mathf.Sin(t * 2f * Mathf.PI * 660f) * Mathf.Exp(-(t - 0.42f) * 5f)) * 0.5f);
        clipScream = GenClip("scream", rate, 0.85f, t => (Mathf.Sin(t * 2f * Mathf.PI * (700f + 900f * t)) * 0.5f + ((float)nrnd.NextDouble() - 0.5f) * 0.9f) * Mathf.Clamp01(t * 30f) * Mathf.Exp(-t * 4.2f));
        clipWhisper = GenClip("whisper", rate, 1.6f, t => (((float)nrnd.NextDouble() - 0.5f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 1300f + Mathf.Sin(t * 2f * Mathf.PI * 7f) * 5f) * 0.12f) * (0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * 3.3f)) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.6f)) * 0.6f);
        clipFall = GenClip("fall", rate, 2.2f, t => (Mathf.Sin(t * 2f * Mathf.PI * Mathf.Max(30f, 120f - 55f * t)) * 0.5f + ((float)nrnd.NextDouble() - 0.5f) * 0.35f) * Mathf.Clamp01(t * 1.5f) * Mathf.Exp(-t * 1.5f) * 0.6f);
        clipTap = GenClip("tap", rate, 0.16f, t => (Mathf.Sin(t * 2f * Mathf.PI * 180f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 420f) * 0.25f) * Mathf.Exp(-t * 38f));
        clipGrowl = GenClip("growl", rate, 0.7f, t => (Mathf.Sin(t * 2f * Mathf.PI * 85f + Mathf.Sin(t * 2f * Mathf.PI * 6f) * 2f) * 0.55f + ((float)nrnd.NextDouble() - 0.5f) * 0.3f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.7f)) * 0.8f);
        clipRepair = GenClip("repair", rate, 0.95f, t => Mathf.Sin(t * 2f * Mathf.PI * 1450f + Mathf.Sin(t * 2f * Mathf.PI * 38f) * 3f) * (0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * 17f)) * Mathf.Exp(-t * 2.4f) * 0.55f);
        clipWrong = GenClip("wrong", rate, 0.28f, t => Mathf.Sin(t * 2f * Mathf.PI * 120f) * 0.4f * ((t < 0.11f || (t > 0.16f && t < 0.27f)) ? 1f : 0f));
        clipDump = GenClip("dump", rate, 0.5f, t => (Mathf.Sin(t * 2f * Mathf.PI * 72f) * 0.8f + ((float)nrnd.NextDouble() - 0.5f) * 0.35f * Mathf.Exp(-t * 5f)) * Mathf.Exp(-t * 12f) * 0.9f);
        // реальные CC0-записи из Resources/Sounds (если нет — остаются процедурные)
        sndRng = new System.Random();
        stepSnowClips = LoadSndArr(SndStepSnow);
        stepFloorClips = LoadSndArr(SndStepFloor);
        screamClips = LoadSndArr(SndScream);
        growlClips = LoadSndArr(SndGrowl);
        painClips = LoadSndArr(SndPain);
        swingClips = LoadSndArr(SndSwing);
        hitClips = LoadSndArr(SndHit);
        clankClips = LoadSndArr(SndClank);
        repairClips = LoadSndArr(SndRepair);
        paperClips = LoadSndArr(SndPaper);
        ghostClips = LoadSndArr(SndGhost);
        doorCreakClips = LoadSndArr(SndDoorCreak);
        clipDoorOpen = LoadSnd("Sounds/door_open");
        clipDoorClose = LoadSnd("Sounds/door_close");
        clipDoorSlam = LoadSnd("Sounds/door_slam");
        clipPodDoor = LoadSnd("Sounds/door_open");
        clipLiftDoor = LoadSnd("Sounds/lift_door");
        clipSwitch = LoadSnd("Sounds/switch");
        clipDripSnd = LoadSnd("Sounds/drip");
        clipHeartSlow = LoadSnd("Sounds/heart_slow");
        clipHeartFast = LoadSnd("Sounds/heart_fast");
        clipAmbWind = LoadSnd("Sounds/amb_wind");
        clipAmbPod = LoadSnd("Sounds/amb_pod");
        clipCloth = LoadSnd("Sounds/cloth");
        clipWeird = LoadSnd("Sounds/weird1");
        clipTools = LoadSnd("Sounds/tools");
        clipRattle = LoadSnd("Sounds/rattle");
        clipMech = LoadSnd("Sounds/mech1");
        var realDing = LoadSnd("Sounds/lift_ding");
        if (realDing != null) clipDing = realDing;
        if (screamClips.Length > 0) clipScream = screamClips[0];
        if (growlClips.Length > 0) clipGrowl = growlClips[0];
        Debug.Log("[SND] loaded snow=" + stepSnowClips.Length + " floor=" + stepFloorClips.Length + " scream=" + screamClips.Length + " growl=" + growlClips.Length + " hit=" + hitClips.Length + " clank=" + clankClips.Length + " repair=" + repairClips.Length + " ghost=" + ghostClips.Length + " door=" + (clipDoorOpen != null ? 1 : 0) + " heart=" + (clipHeartSlow != null ? 1 : 0) + "/" + (clipHeartFast != null ? 1 : 0));
        vhsAudio = gameObject.AddComponent<AudioSource>();
        vhsAudio.clip = clipVhs; vhsAudio.loop = true; vhsAudio.volume = 0.22f; vhsAudio.playOnAwake = false; vhsAudio.Play();
        sfxLoop = gameObject.AddComponent<AudioSource>();
        sfxLoop.clip = clipHum; sfxLoop.loop = true; sfxLoop.volume = 0f; sfxLoop.playOnAwake = false; sfxLoop.Play();
        sfxOne = gameObject.AddComponent<AudioSource>();
        sfxOne.playOnAwake = false;
        ambSource = gameObject.AddComponent<AudioSource>();
        ambSource.clip = clipAmbPod != null ? clipAmbPod : clipAmbWind;
        ambSource.loop = true; ambSource.volume = 0f; ambSource.playOnAwake = false; ambSource.Play();
        heartSource = gameObject.AddComponent<AudioSource>();
        heartSource.clip = clipHeartSlow != null ? clipHeartSlow : clipHeartFast;
        heartSource.loop = true; heartSource.volume = 0f; heartSource.playOnAwake = false; heartSource.Play();
        prevSoundPos = playerGo.transform.position;
    }

    void UpdateSound(float dt)
    {
        if (playerGo == null || sfxOne == null) return;
        float targetVol = liftState == 4 ? 0.55f : ((liftState == 1 || liftState == 2 || liftState == 3) ? 0.12f : 0f);
        if (sfxLoop != null) sfxLoop.volume = Mathf.Lerp(sfxLoop.volume, inPod ? targetVol : 0f, dt * 4f);

        Vector3 pos = playerGo.transform.position;
        var cc = playerGo.GetComponent<CharacterController>();
        float speed2d = cc != null ? new Vector2(cc.velocity.x, cc.velocity.z).magnitude : 0f;
        bool running = cc != null && cc.isGrounded && speed2d > 3.9f;
        bool moved = cc != null && cc.isGrounded && speed2d > 0.8f && !pc.frozen;
        if (moved)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                float sv = Mathf.Clamp01(GameSettings.VolSteps);
                if (inApartment) { stepTimer = running ? 0.28f : 0.42f; PlayRand(stepFloorClips, 0.34f * sv, 1.0f, 1.14f); }
                else if (inPod) { stepTimer = running ? 0.31f : 0.46f; PlayRand(stepFloorClips, 0.4f * sv, 0.9f, 1.02f); }
                else { stepTimer = running ? 0.31f : 0.46f; PlayRand(stepSnowClips, 0.3f * sv, 0.92f, 1.1f); }
            }
        }

        // эмбиент: двор / подъезд / квартира
        if (ambSource != null)
        {
            float ambTarget = 0f;
            AudioClip ambClip = ambSource.clip;
            if (inApartment) { ambTarget = 0.05f; ambClip = clipAmbPod != null ? clipAmbPod : ambClip; }
            else if (inPod) { ambTarget = 0.16f; ambClip = clipAmbPod != null ? clipAmbPod : ambClip; }
            else { ambTarget = 0.28f; ambClip = clipAmbWind != null ? clipAmbWind : ambClip; }
            if (ambSource.clip != ambClip) { ambSource.clip = ambClip; ambSource.Play(); }
            ambSource.volume = Mathf.Lerp(ambSource.volume, Mathf.Clamp01(ambTarget * Mathf.Max(0f, GameSettings.VolAmb)), dt * 2.2f);
        }

        // сердцебиение по уровню сознания
        float sev = MindSeverity;
        if (heartSource != null && sev > 0.3f)
        {
            bool fast = sev > 0.62f;
            AudioClip hc = fast ? clipHeartFast : clipHeartSlow;
            if (hc != null && heartSource.clip != hc) { heartSource.clip = hc; heartSource.Play(); }
            heartSource.volume = Mathf.Lerp(heartSource.volume, Mathf.Clamp01(Mathf.Clamp((sev - 0.3f) / 0.7f, 0f, 0.65f) * Mathf.Max(0f, GameSettings.VolHeart)), dt * 5f);
            if (heartSource.pitch < 1.45f) heartSource.pitch = 1f + sev * 0.3f;
        }
        else if (heartSource != null && heartSource.volume > 0f)
        {
            heartSource.volume = Mathf.Lerp(heartSource.volume, 0f, dt * 6f);
        }

        // редкие скрипы / капли внутри квартиры и подъезда
        ambientTimer -= dt;
        creakTimer -= dt;
        dripTimer -= dt;
        if (creakTimer <= 0f)
        {
            creakTimer = 9f + SndRand01() * 11f;
            if (inPod || inApartment)
            {
                if (doorCreakClips != null && doorCreakClips.Length > 0) PlayRand(doorCreakClips, 0.3f, 0.85f, 1.15f);
                else PlayOne(clipCreak, 0.22f);
            }
        }
        if (dripTimer <= 0f && inApartment)
        {
            dripTimer = 5f + SndRand01() * 9f;
            PlayClip(clipDripSnd, 0.3f, 0.85f + SndRand01() * 0.3f);
        }
        if (ambientTimer <= 0f)
        {
            // редкий далёкий вой/гул в подъезде
        }
    }

    void ScareNearPlayer()
    {
        PlayOne(clipScream, 0.85f);
        if (aptRoot == null || playerGo == null) return;
        if (silhouette == null)
        {
            var sg = new GameObject("Silhouette").transform;
            sg.SetParent(aptRoot, false);
            BoxR(sg, new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.5f, 0.22f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0f, 0.62f, 0f), new Vector3(0.5f, 0.62f, 0.26f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0f, 1.05f, 0f), new Vector3(0.28f, 0.32f, 0.26f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(-0.36f, 0.6f, 0f), new Vector3(0.14f, 0.7f, 0.16f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0.36f, 0.6f, 0f), new Vector3(0.14f, 0.7f, 0.16f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(-0.14f, 0.0f, 0f), new Vector3(0.16f, 0.5f, 0.18f), Vector3.zero, mBlack, false);
            BoxR(sg, new Vector3(0.14f, 0.0f, 0f), new Vector3(0.16f, 0.5f, 0.18f), Vector3.zero, mBlack, false);
            silhouette = sg;
        }
        Vector3 fwd = playerGo.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        Vector3 lp = playerGo.transform.position + fwd.normalized * 2.3f;
        Vector3 local = lp - AptOrigin;
        local.x = Mathf.Clamp(local.x, -3.7f, 3.7f);
        local.z = Mathf.Clamp(local.z, 0.9f, 10.0f);
        local.y = 0f;
        silhouette.localPosition = local;
        Vector3 toP = playerGo.transform.position - (AptOrigin + local); toP.y = 0f;
        if (toP.sqrMagnitude > 0.01f) silhouette.localRotation = Quaternion.LookRotation(toP.normalized, Vector3.up);
        silhouette.gameObject.SetActive(true);
        silhouetteUntil = Time.unscaledTime + 0.55f;
    }

    IEnumerator EndingRoutine(int kind)
    {
        entering = true; interactText.text = ""; pc.frozen = true;
        yield return OpenHingeTo(exit100Hinge, exit100Open, 0.5f);
        yield return new WaitForSecondsRealtime(0.35f);
        if (exit100Hinge != null) exit100Hinge.localRotation = exit100Closed;
        endingShown = true;
        endingAt = Time.unscaledTime;
        if (endingText != null)
        {
            string stats = "\n\nЗаказов выполнено: " + ordersDone + " · Заработано: " + money + " ₽ · Время смены: " + FormatTime(shiftTime);
            if (kind == 2) endingText.text = "КВАРТИРА 100 — ВЫХОД\n\nТы унёс аномалию с собой.\nДом отпустил тебя — но она нет." + stats + "\n\nНажми любую клавишу";
            else if (kind == 3) endingText.text = "КВАРТИРА 100 — ВЫХОД\n\nТы остался.\nКто-то же должен чинить этот дом." + stats + "\n\nНажми любую клавишу";
            else if (kind == 1) endingText.text = "КВАРТИРА 100 — ВЫХОД\n\nТы вышел из дома.\nУтро. Ты жив." + stats + "\n\nНажми любую клавишу";
        }
        if (endingPanel != null) endingPanel.SetActive(true);
        if (interactText != null) interactText.text = "";
        entering = false;
    }

    IEnumerator OpenHinge(Transform hinge, float dur)
    {
        if (hinge == null) yield break;
        float t = 0f;
        Quaternion from = hinge.localRotation;
        Quaternion to = from * Quaternion.Euler(0f, -98f, 0f);
        while (t < dur)
        {
            t += Time.deltaTime;
            hinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur)));
            yield return null;
        }
        hinge.localRotation = to;
    }

    void TeleportPlayer(Vector3 pos, float yaw)
    {
        var cc = playerGo.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        playerGo.transform.position = pos;
        playerGo.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cc != null) cc.enabled = true;
    }

    IEnumerator EnterPodRoutine(PodDoor d)
    {
        entering = true;
        interactText.text = "";
        pc.frozen = true;
        currentDoor = d;

        // дверь открывается
        if (clipPodDoor != null) PlayClip(clipPodDoor, 0.45f);
        yield return OpenHinge(d.hinge, 0.45f);

        // экран темнеет
        var f = ScreenFade.Ensure();
        bool done = false;
        f.FadeOut(0.5f, () => done = true);
        while (!done) yield return null;

        // входим в подъезд
        inPod = true;
        TeleportPlayer(d.inside, 0f);
        pc.SetPitch(0f);
        d.hinge.localRotation = d.closedRot;
        ApplyFog();
        if (!testMode) pc.frozen = false;
        if (locText != null) locText.text = "посёлок Вычегодский · подъезд · 1 этаж";

        f.FadeIn(0.6f);
        yield return new WaitForSecondsRealtime(0.65f);
        entering = false;
    }

    IEnumerator ExitPodRoutine()
    {
        entering = true;
        interactText.text = "";
        pc.frozen = true;

        if (clipPodDoor != null) PlayClip(clipPodDoor, 0.5f);
        yield return OpenHinge(podExitHinge, 0.4f);

        var f = ScreenFade.Ensure();
        bool done = false;
        f.FadeOut(0.5f, () => done = true);
        while (!done) yield return null;

        inPod = false;
        inApartment = false;
        var d = currentDoor;
        if (d == null && doors.Count > 0) d = doors[0];
        if (d != null)
        {
            TeleportPlayer(d.outside, d.outsideYaw);
            d.hinge.localRotation = d.closedRot;
        }
        if (podExitHinge != null) podExitHinge.localRotation = Quaternion.identity;
        pc.SetPitch(0f);
        ApplyFog();
        if (!testMode) pc.frozen = false;
        if (locText != null) locText.text = "посёлок Вычегодский · двор";

        f.FadeIn(0.6f);
        yield return new WaitForSecondsRealtime(0.65f);
        entering = false;
    }

    float Rng(float a, float b)
    {
        return a + (float)rng.NextDouble() * (b - a);
    }

    // --- игрок ---------------------------------------------------------------

    void LoadTreeModels()
    {
        modelTrees.Clear();
        var tPine1 = Resources.Load<Texture2D>("Models/Trees/pine1");
        var tPine2 = Resources.Load<Texture2D>("Models/Trees/pine2");
        var tTree1 = Resources.Load<Texture2D>("Models/Trees/tree1");
        var tTree2 = Resources.Load<Texture2D>("Models/Trees/tree2");
        var tTree = Resources.Load<Texture2D>("Models/Trees/Tree");
        string[] names = { "Models/Trees/TreesBushLOW", "Models/Trees/Tree1and2" };
        foreach (var n in names)
        {
            var prefab = Resources.Load<GameObject>(n);
            if (prefab == null) continue;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null) continue;
                Vector3 s = m.bounds.size;
                if (s.y < s.x * 0.9f || s.y < 1.0f) continue; // отсекаем кусты и землю
                string nm = (mf.name + " " + m.name).ToLowerInvariant();
                // только хвойные «pine»-карточки с альфа-вырезом (tree1/tree2 — прямоугольные фото, дают «зелёные плиты»)
                if (!nm.Contains("pine")) continue;
                Texture2D tex = (nm.Contains("pine2") || nm.Contains("pine_2") || nm.Contains("pine 2"))
                    ? (tPine2 != null ? tPine2 : tPine1) : (tPine1 != null ? tPine1 : tPine2);
                if (tex == null) continue;
                var tm = new TreeModel(); tm.mesh = m; tm.tex = tex;
                modelTrees.Add(tm);
            }
        }
        if (modelTrees.Count == 0)
        {
            // запасной вариант, если имён pine нет: любые высокие меши с текстурой pine1
            foreach (var n in names)
            {
                var prefab = Resources.Load<GameObject>(n);
                if (prefab == null) continue;
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh;
                    if (m == null) continue;
                    Vector3 s = m.bounds.size;
                    if (s.y < s.x * 0.9f || s.y < 1.0f) continue;
                    var tm = new TreeModel(); tm.mesh = m; tm.tex = tPine1 != null ? tPine1 : tPine2;
                    if (tm.tex != null) modelTrees.Add(tm);
                }
            }
        }
    }

    Material MakeTreeMaterial(Shader sh, Texture2D tex)
    {
        var mat = new Material(sh);
        mat.SetColor("_BaseColor", new Color(0.82f, 0.9f, 1.0f, 1f));
        mat.SetFloat("_Smoothness", 0.08f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Cull", 0f);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.33f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = 2450;
        }
        return mat;
    }

    bool TreeSpotFree(float x, float z)
    {
        if (Mathf.Abs(x) < 3f && Mathf.Abs(z) < 3f) return false;
        if (x > -31f && x < -15f && z > -12f && z < 18f) return false;   // западный дом
        if (x > 15f && x < 31f && z > -12f && z < 18f) return false;     // восточный дом
        if (x > -18f && x < 18f && z > 18f && z < 34f) return false;     // северный дом
        if (x > -13f && x < 13f && z > 53f && z < 75f) return false;     // башня
        if (z > -25f && z < -19f) return false;                          // дорога
        if (x > 0.5f && x < 13.5f && z > -37.5f && z < -25f) return false; // магазин у дороги
        if (Mathf.Abs(x - 13f) < 2.2f && z > -18f && z < 4f) return false;
        if (Mathf.Abs(x + 13f) < 2.2f && z > -18f && z < 4f) return false;
        if (Mathf.Abs(z - 10f) < 2.2f && Mathf.Abs(x) < 14f) return false;
        Vector2[] fixedT = { new Vector2(-8, -12), new Vector2(-11, 14), new Vector2(10, 16), new Vector2(15, -14), new Vector2(-16, -16), new Vector2(8, -16), new Vector2(-2, 19), new Vector2(17, 6) };
        foreach (var t in fixedT) if ((new Vector2(x, z) - t).sqrMagnitude < 3.5f) return false;
        if (x * x + (z + 12f) * (z + 12f) < 20f) return false;          // спавн
        return true;
    }

    void BuildModelTrees()
    {
        if (modelTrees.Count == 0) return;
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) return;
        var trng = new System.Random(4242);
        var root = new GameObject("WinterTrees").transform;
        root.SetParent(worldRoot, false);
        int placed = 0, tries = 0;
        while (placed < 96 && tries < 1400)
        {
            tries++;
            float ang = (float)(trng.NextDouble() * Math.PI * 2.0);
            float rad = 15f + (float)trng.NextDouble() * 37f;
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            if (!TreeSpotFree(x, z)) continue;
            var tm = modelTrees[trng.Next(0, modelTrees.Count)];
            float h = 4.5f + (float)trng.NextDouble() * 5f;
            float mh = Mathf.Max(0.01f, tm.mesh.bounds.size.y);
            float sc = h / mh;
            var go = new GameObject("TreeModel_" + placed);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, 0f, z);
            go.transform.rotation = Quaternion.Euler(0f, (float)trng.NextDouble() * 360f, 0f);
            go.transform.localScale = new Vector3(sc * (0.9f + (float)trng.NextDouble() * 0.25f), sc, sc * (0.9f + (float)trng.NextDouble() * 0.25f));
            go.AddComponent<MeshFilter>().sharedMesh = tm.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MakeTreeMaterial(sh, tm.tex);
            placed++;
        }
        // ещё несколько ёлок внутри двора (между домами и дорожками)
        Vector2[] inner = { new Vector2(-5, 5), new Vector2(4, 7), new Vector2(-7, -5), new Vector2(6, -7), new Vector2(-9, -15), new Vector2(9.5f, -12), new Vector2(-9, 17.5f), new Vector2(9, 17.5f), new Vector2(-14, 15) };
        foreach (var sp in inner)
        {
            if (!TreeSpotFree(sp.x, sp.y)) continue;
            var tm = modelTrees[trng.Next(0, modelTrees.Count)];
            float h = 4.0f + (float)trng.NextDouble() * 3.5f;
            float sc = h / Mathf.Max(0.01f, tm.mesh.bounds.size.y);
            var go = new GameObject("TreeModel_in");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(sp.x, 0f, sp.y);
            go.transform.rotation = Quaternion.Euler(0f, (float)trng.NextDouble() * 360f, 0f);
            go.transform.localScale = new Vector3(sc, sc, sc);
            go.AddComponent<MeshFilter>().sharedMesh = tm.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MakeTreeMaterial(sh, tm.tex);
        }
    }

    void SpawnPlayer()
    {
        playerGo = new GameObject("Player");
        playerGo.transform.position = SpawnPos;
        playerGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

        var cc = playerGo.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(playerGo.transform, false);
        // камера на уровне глаз, но вынесена вперёд от лица (за пределы головы/шапки),
        // чтобы не сидеть внутри модели головы; сама голова скрыта слоем HiddenLayer
        camGo.transform.localPosition = new Vector3(0f, 1.68f, 0.30f);
        cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = GameSettings.Fov;
        // от первого лица видно всё тело (торс, руки, ноги); скрыта только голова — слой HiddenLayer
        cam.cullingMask = ~(1 << PlayerModel.HiddenLayer);

        playerGo.AddComponent<AudioListener>();

        var flGo = new GameObject("Flashlight");
        flGo.transform.SetParent(camGo.transform, false);
        flGo.transform.localPosition = new Vector3(0.15f, -0.1f, 0.1f);
        var fl = flGo.AddComponent<Light>();
        fl.type = LightType.Spot;
        fl.color = new Color(1f, 0.95f, 0.8f);
        fl.intensity = 5.6f;
        fl.range = 26f;
        fl.spotAngle = 52f;
        fl.innerSpotAngle = 30f;
        fl.shadows = LightShadows.Soft;
        fl.shadowStrength = 0.85f;
        fl.enabled = false;
        fl.cullingMask = ~((1 << PlayerModel.HiddenLayer) | (1 << BodyLayer)); // луч не слепит голову и подсвечивает предмет в руке

        pc = playerGo.AddComponent<PlayerController>();
        pc.cam = cam;
        pc.flashlight = fl;
        pc.ApplySettings();
        playerGo.AddComponent<PlayerModel>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // --- UI и пауза ----------------------------------------------------------

    void BuildUi()
    {
        UiKit.EnsureEventSystem();
        var canvasGo = UiKit.MakeCanvas("HudCanvas", 10);
        hudGroup = canvasGo.AddComponent<CanvasGroup>();
        Transform c = canvasGo.transform;

        // прицел
        var dot = UiKit.MakeImage(c, "Crosshair", new Color(1f, 1f, 1f, 0.55f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        dot.rectTransform.sizeDelta = new Vector2(4f, 4f);
        dot.rectTransform.anchoredPosition = Vector2.zero;

        // название места
        locText = UiKit.Label(c, "посёлок Вычегодский · двор", 22, new Color(0.93f, 0.9f, 0.82f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(locText.rectTransform, 24f, 16f, 700f, 30f);

        // уровень сознания
        mindHud = UiKit.Label(c, "Сознание: 100%", 20, new Color(0.72f, 0.82f, 0.7f, 0.85f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(mindHud.rectTransform, 24f, 48f, 400f, 28f);

        // заработок и выполненные заказы
        moneyText = UiKit.Label(c, "Заработано: 0 ₽ · заказов 0/" + (PodFloors * 3), 20, new Color(0.85f, 0.8f, 0.62f, 0.85f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(moneyText.rectTransform, 24f, 78f, 600f, 28f);

        // строка лобби (если смена запущена из лобби)
        if (GameState.LobbyLaunchMembers != null && GameState.LobbyLaunchMembers.Count > 1)
        {
            var lbt = UiKit.Label(c, "ЛОББИ · " + GameState.LobbyLaunchMembers.Count + " / 5 · " + string.Join(" · ", GameState.LobbyLaunchMembers), 16, new Color(0.62f, 0.78f, 0.95f, 0.85f), TextAnchor.UpperLeft);
            UiKit.PlaceTopLeft(lbt.rectTransform, 24f, 108f, 700f, 24f);
        }

        // текст заказа (справа сверху)
        taskText = UiKit.Label(c, "", 20, new Color(0.96f, 0.84f, 0.55f, 0.95f), TextAnchor.UpperRight);
        taskText.rectTransform.anchorMin = new Vector2(1f, 1f);
        taskText.rectTransform.anchorMax = new Vector2(1f, 1f);
        taskText.rectTransform.pivot = new Vector2(1f, 1f);
        taskText.rectTransform.anchoredPosition = new Vector2(-24f, -16f);
        taskText.rectTransform.sizeDelta = new Vector2(900f, 30f);

        // строка поручения (доп. задание к заказу)
        extraText = UiKit.Label(c, "", 20, new Color(0.7f, 0.8f, 0.92f, 0.95f), TextAnchor.UpperRight);
        extraText.rectTransform.anchorMin = new Vector2(1f, 1f);
        extraText.rectTransform.anchorMax = new Vector2(1f, 1f);
        extraText.rectTransform.pivot = new Vector2(1f, 1f);
        extraText.rectTransform.anchoredPosition = new Vector2(-24f, -48f);
        extraText.rectTransform.sizeDelta = new Vector2(900f, 30f);

        // VHS-плёнка: скан-линии и виньетка (под HUD)
        var vhsCanvas = UiKit.MakeCanvas("VhsCanvas", 4);
        var scanGo = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage));
        scanGo.transform.SetParent(vhsCanvas.transform, false);
        var srt = scanGo.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
        vhsScan = scanGo.GetComponent<RawImage>();
        vhsScan.texture = Resources.Load<Texture2D>("Textures/vhs_scan");
        vhsScan.color = new Color(1f, 1f, 1f, 0.14f);
        vhsScan.raycastTarget = false;
        vhsScan.uvRect = new Rect(0f, 0f, Screen.width / 4f, Screen.height / 4f);
        var vigGo = new GameObject("Vignette", typeof(RectTransform), typeof(RawImage));
        vigGo.transform.SetParent(vhsCanvas.transform, false);
        var vrt = vigGo.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
        vhsVig = vigGo.GetComponent<RawImage>();
        vhsVig.texture = Resources.Load<Texture2D>("Textures/vhs_vignette");
        vhsVig.color = new Color(1f, 1f, 1f, 0.85f);
        vhsVig.raycastTarget = false;

        // Помутнение сознания: красная пелена, тёмная виньетка, фразы галлюцинаций
        var mindCanvas = UiKit.MakeCanvas("MindCanvas", 5);
        var mrGo = new GameObject("MindRed", typeof(RectTransform), typeof(Image));
        mrGo.transform.SetParent(mindCanvas.transform, false);
        var mrrt = mrGo.GetComponent<RectTransform>();
        mrrt.anchorMin = Vector2.zero; mrrt.anchorMax = Vector2.one; mrrt.offsetMin = Vector2.zero; mrrt.offsetMax = Vector2.zero;
        mindRed = mrGo.GetComponent<Image>();
        mindRed.color = new Color(0.42f, 0.04f, 0.03f, 0f);
        mindRed.raycastTarget = false;
        var mvGo = new GameObject("MindVignette", typeof(RectTransform), typeof(RawImage));
        mvGo.transform.SetParent(mindCanvas.transform, false);
        var mvrt = mvGo.GetComponent<RectTransform>();
        mvrt.anchorMin = Vector2.zero; mvrt.anchorMax = Vector2.one; mvrt.offsetMin = Vector2.zero; mvrt.offsetMax = Vector2.zero;
        mindVignette = mvGo.GetComponent<RawImage>();
        mindVignette.texture = Resources.Load<Texture2D>("Textures/vhs_vignette");
        mindVignette.color = new Color(1f, 1f, 1f, 0f);
        mindVignette.raycastTarget = false;
        hallucText = UiKit.Label(mindCanvas.transform, "", 28, new Color(0.86f, 0.83f, 0.78f, 0f), TextAnchor.MiddleCenter);
        hallucText.fontStyle = FontStyle.Italic;
        UiKit.PlaceCenter(hallucText.rectTransform, 0f, 170f, 1200f, 70f);

        // Экран обморока (поверх всего, под финальным затемнением ScreenFade)
        var boCanvas = UiKit.MakeCanvas("BlackoutCanvas", 60);
        blackoutPanel = new GameObject("Blackout", typeof(RectTransform), typeof(CanvasGroup));
        blackoutPanel.transform.SetParent(boCanvas.transform, false);
        var bort = blackoutPanel.GetComponent<RectTransform>();
        bort.anchorMin = Vector2.zero; bort.anchorMax = Vector2.one; bort.offsetMin = Vector2.zero; bort.offsetMax = Vector2.zero;
        blackoutGroup = blackoutPanel.GetComponent<CanvasGroup>();
        blackoutGroup.alpha = 0f;
        UiKit.FullScreen(blackoutPanel.transform, "Black", Color.black);
        blackoutText = UiKit.Label(blackoutPanel.transform, "", 38, new Color(0.9f, 0.86f, 0.8f), TextAnchor.MiddleCenter);
        blackoutText.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceCenter(blackoutText.rectTransform, 0f, 0f, 1200f, 360f);
        blackoutPanel.SetActive(false);

        // Тепловизор (Q) — отдельный слой под VHS и HUD
        var thCanvas = UiKit.MakeCanvas("ThermalCanvas", 3);
        thermalPanel = new GameObject("ThermalView", typeof(RectTransform), typeof(RawImage));
        thermalPanel.transform.SetParent(thCanvas.transform, false);
        var trt = thermalPanel.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        thermalImage = thermalPanel.GetComponent<RawImage>();
        if (mThermal != null) thermalImage.material = mThermal;
        thermalImage.color = Color.white;
        thermalImage.raycastTarget = false;
        thermalTimeText = UiKit.Label(thermalPanel.transform, "● REC  00:00", 24, new Color(0.98f, 0.25f, 0.2f, 0.95f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(thermalTimeText.rectTransform, 30f, 20f, 600f, 32f);
        var spLab = UiKit.Label(thermalPanel.transform, "SP  PLAY ▶", 24, new Color(0.92f, 0.95f, 0.98f, 0.9f), TextAnchor.UpperRight);
        spLab.rectTransform.anchorMin = new Vector2(1f, 1f); spLab.rectTransform.anchorMax = new Vector2(1f, 1f);
        spLab.rectTransform.pivot = new Vector2(1f, 1f); spLab.rectTransform.anchoredPosition = new Vector2(-30f, -20f); spLab.rectTransform.sizeDelta = new Vector2(420f, 32f);
        var dateLab = UiKit.Label(thermalPanel.transform, "15.12.2026", 22, new Color(0.9f, 0.93f, 0.95f, 0.85f), TextAnchor.LowerLeft);
        dateLab.rectTransform.anchorMin = new Vector2(0f, 0f); dateLab.rectTransform.anchorMax = new Vector2(0f, 0f);
        dateLab.rectTransform.pivot = new Vector2(0f, 0f); dateLab.rectTransform.anchoredPosition = new Vector2(30f, 50f); dateLab.rectTransform.sizeDelta = new Vector2(600f, 28f);
        // Нагрудная камера: сцена рендерится в RT и выводится с эффектами
        var bcCanvas = UiKit.MakeCanvas("BodycamCanvas", 2);
        bodycamPanel = new GameObject("BodycamView", typeof(RectTransform), typeof(RawImage));
        bodycamPanel.transform.SetParent(bcCanvas.transform, false);
        var bcrt = bodycamPanel.GetComponent<RectTransform>();
        bcrt.anchorMin = Vector2.zero; bcrt.anchorMax = Vector2.one; bcrt.offsetMin = Vector2.zero; bcrt.offsetMax = Vector2.zero;
        bodycamImage = bodycamPanel.GetComponent<RawImage>();
        if (mBodycam != null) bodycamImage.material = mBodycam;
        bodycamImage.color = Color.white;
        bodycamImage.raycastTarget = false;

        // Дневник сантехника (T)
        diaryPanel = new GameObject("DiaryPanel", typeof(RectTransform));
        diaryPanel.transform.SetParent(c, false);
        var drt = diaryPanel.GetComponent<RectTransform>();
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
        UiKit.MakeImage(diaryPanel.transform, "Dim", new Color(0f, 0f, 0f, 0.75f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var dbox = UiKit.MakeImage(diaryPanel.transform, "Box", new Color(0.09f, 0.1f, 0.09f, 0.97f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UiKit.PlaceCenter(dbox.rectTransform, 0f, 0f, 980f, 640f);
        var dtitle = UiKit.Label(dbox.transform, "ДНЕВНИК САНТЕХНИКА", 34, new Color(0.96f, 0.84f, 0.55f), TextAnchor.UpperCenter);
        dtitle.rectTransform.anchorMin = new Vector2(0f, 1f); dtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        dtitle.rectTransform.pivot = new Vector2(0.5f, 1f); dtitle.rectTransform.anchoredPosition = new Vector2(0f, -26f); dtitle.rectTransform.sizeDelta = new Vector2(0f, 44f);
        diaryText = UiKit.Label(dbox.transform, "", 24, new Color(0.9f, 0.9f, 0.86f), TextAnchor.UpperLeft);
        diaryText.horizontalOverflow = HorizontalWrapMode.Wrap;
        diaryText.verticalOverflow = VerticalWrapMode.Truncate;
        UiKit.PlaceCenter(diaryText.rectTransform, 0f, -30f, 900f, 520f);
        var dhint = UiKit.Label(dbox.transform, "T — закрыть", 18, new Color(0.6f, 0.62f, 0.6f), TextAnchor.LowerCenter);
        dhint.rectTransform.anchorMin = new Vector2(0f, 0f); dhint.rectTransform.anchorMax = new Vector2(1f, 0f);
        dhint.rectTransform.pivot = new Vector2(0.5f, 0f); dhint.rectTransform.anchoredPosition = new Vector2(0f, 18f); dhint.rectTransform.sizeDelta = new Vector2(0f, 26f);
        diaryPanel.SetActive(false);

        // Финальный экран (квартира 100 — выход)
        endingPanel = new GameObject("EndingPanel", typeof(RectTransform));
        endingPanel.transform.SetParent(c, false);
        var ert = endingPanel.GetComponent<RectTransform>();
        ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one; ert.offsetMin = Vector2.zero; ert.offsetMax = Vector2.zero;
        UiKit.FullScreen(endingPanel.transform, "Black", Color.black);
        endingText = UiKit.Label(endingPanel.transform, "КВАРТИРА 100 — ВЫХОД\n\nТы вышел из дома.\nУтро. Ты жив.\n\nНажми любую клавишу", 40, new Color(0.95f, 0.9f, 0.8f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(endingText.rectTransform, 0f, 0f, 1400f, 500f);
        endingPanel.SetActive(false);

        // Панель диалога с жильцом
        dialogPanel = new GameObject("DialogPanel", typeof(RectTransform));
        dialogPanel.transform.SetParent(c, false);
        var dgrt = dialogPanel.GetComponent<RectTransform>();
        dgrt.anchorMin = new Vector2(0.5f, 0f); dgrt.anchorMax = new Vector2(0.5f, 0f); dgrt.pivot = new Vector2(0.5f, 0f);
        dgrt.anchoredPosition = new Vector2(0f, 70f); dgrt.sizeDelta = new Vector2(1120f, 210f);
        UiKit.MakeImage(dialogPanel.transform, "Bg", new Color(0.03f, 0.035f, 0.035f, 0.92f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dialogName = UiKit.Label(dialogPanel.transform, "", 24, new Color(0.96f, 0.84f, 0.55f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(dialogName.rectTransform, 28f, 14f, 1000f, 32f);
        dialogText = UiKit.Label(dialogPanel.transform, "", 26, new Color(0.92f, 0.92f, 0.88f), TextAnchor.UpperLeft);
        dialogText.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiKit.PlaceTopLeft(dialogText.rectTransform, 28f, 56f, 1060f, 130f);
        var dgh = UiKit.Label(dialogPanel.transform, "E / Enter — далее · Esc — закрыть", 18, new Color(0.6f, 0.62f, 0.6f), TextAnchor.LowerRight);
        dgh.rectTransform.anchorMin = new Vector2(0f, 0f); dgh.rectTransform.anchorMax = new Vector2(1f, 0f);
        dgh.rectTransform.pivot = new Vector2(0.5f, 0f); dgh.rectTransform.anchoredPosition = new Vector2(0f, 10f); dgh.rectTransform.sizeDelta = new Vector2(-36f, 24f);
        dialogPanel.SetActive(false);

        thermalPanel.SetActive(false);
        UpdateOrderText();

        // подсказка
        hintText = UiKit.Label(c, HINT, 20, new Color(0.9f, 0.88f, 0.82f, 0.85f), TextAnchor.LowerCenter);
        var hrt = hintText.rectTransform;
        hrt.anchorMin = new Vector2(0f, 0f); hrt.anchorMax = new Vector2(1f, 0f);
        hrt.pivot = new Vector2(0.5f, 0f);
        hrt.anchoredPosition = new Vector2(0f, 18f);
        hrt.sizeDelta = new Vector2(0f, 30f);

        // Хотбар 1–9 (над строкой подсказок)
        var hbRoot = new GameObject("Hotbar", typeof(RectTransform));
        hbRoot.transform.SetParent(c, false);
        var hbrt = hbRoot.GetComponent<RectTransform>();
        hbrt.anchorMin = new Vector2(0.5f, 0f); hbrt.anchorMax = new Vector2(0.5f, 0f); hbrt.pivot = new Vector2(0.5f, 0f);
        float hcw = 92f, hgap = 6f;
        float htw = HotbarSlots * hcw + (HotbarSlots - 1) * hgap;
        hbrt.anchoredPosition = new Vector2(0f, 54f);
        hbrt.sizeDelta = new Vector2(htw, 86f);
        for (int i = 0; i < HotbarSlots; i++)
        {
            var cell = new GameObject("Slot" + (i + 1), typeof(RectTransform), typeof(Image));
            cell.transform.SetParent(hbRoot.transform, false);
            var crt = cell.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f); crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = new Vector2(-htw * 0.5f + i * (hcw + hgap) + hcw * 0.5f, 0f);
            crt.sizeDelta = new Vector2(hcw, 86f);
            hotbarBg[i] = cell.GetComponent<Image>();
            hotbarBg[i].color = new Color(0.07f, 0.08f, 0.09f, 0.88f);
            hotbarBg[i].raycastTarget = false;
            hotbarNum[i] = UiKit.Label(cell.transform, (i + 1 == HotbarSlots ? "0" : (i + 1).ToString()), 16, new Color(0.96f, 0.86f, 0.6f), TextAnchor.UpperLeft);
            hotbarNum[i].fontStyle = FontStyle.Bold;
            UiKit.PlaceTopLeft(hotbarNum[i].rectTransform, 8f, 4f, 26f, 20f);
            hotbarLabel[i] = UiKit.Label(cell.transform, SlotLabels[i], 14, new Color(0.86f, 0.84f, 0.78f), TextAnchor.MiddleCenter);
            hotbarLabel[i].fontStyle = FontStyle.Bold;
            hotbarLabel[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            hotbarLabel[i].verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.PlaceCenter(hotbarLabel[i].rectTransform, 0f, -10f, hcw - 4f, 40f);
            hotbarAccent[i] = UiKit.MakeImage(cell.transform, "Accent", new Color(0.5f, 0.45f, 0.32f, 0.75f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            hotbarAccent[i].raycastTarget = false;
            hotbarAccent[i].rectTransform.sizeDelta = new Vector2(hcw - 16f, 4f);
            hotbarAccent[i].rectTransform.anchoredPosition = new Vector2(0f, 6f);
        }

        // счётчик FPS (включается в настройках)
        fpsText = UiKit.Label(c, "", 20, new Color(0.86f, 0.92f, 0.74f, 0.95f), TextAnchor.UpperRight);
        fpsText.rectTransform.anchorMin = new Vector2(1f, 1f);
        fpsText.rectTransform.anchorMax = new Vector2(1f, 1f);
        fpsText.rectTransform.pivot = new Vector2(1f, 1f);
        fpsText.rectTransform.anchoredPosition = new Vector2(-24f, -82f);
        fpsText.rectTransform.sizeDelta = new Vector2(660f, 28f);
        fpsText.fontStyle = FontStyle.Bold;
        fpsText.gameObject.SetActive(false);

        // всплывающее сообщение (сохранено и т.п.)
        toastText = UiKit.Label(c, "", 26, new Color(1f, 0.82f, 0.5f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(toastText.rectTransform, 0f, -320f, 900f, 40f);

        // подсказка взаимодействия («[E] Открыть подъезд»)
        interactText = UiKit.Label(c, "", 26, new Color(1f, 0.86f, 0.55f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(interactText.rectTransform, 0f, -70f, 900f, 40f);

        // Панель паузы
        pausePanel = new GameObject("PausePanel", typeof(RectTransform));
        pausePanel.transform.SetParent(c, false);
        pauseGroup = pausePanel.AddComponent<CanvasGroup>();
        var prt = pausePanel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;

        UiKit.FullScreen(pausePanel.transform, "Dim", new Color(0f, 0f, 0f, 0.62f));

        var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(pausePanel.transform, false);
        var brt = box.GetComponent<RectTransform>();
        UiKit.PlaceCenter(brt, 0f, 0f, 520f, 560f);
        box.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.10f, 0.97f);

        var ttl = UiKit.Label(box.transform, "ПАУЗА", 46, new Color(0.93f, 0.89f, 0.8f));
        UiKit.PlaceCenter(ttl.rectTransform, 0f, 218f, 480f, 56f);

        var bResume = UiKit.MakeButton(box.transform, "ПРОДОЛЖИТЬ", 26, TogglePause);
        UiKit.PlaceCenter((RectTransform)bResume.GetComponent<RectTransform>(), 0f, 130f, 380f, 58f);
        var bSave = UiKit.MakeButton(box.transform, "СОХРАНИТЬ ИГРУ", 26, SaveGame);
        UiKit.PlaceCenter((RectTransform)bSave.GetComponent<RectTransform>(), 0f, 58f, 380f, 58f);
        var bSet = UiKit.MakeButton(box.transform, "НАСТРОЙКИ", 26, () => SwitchUi(pausePanel, settingsPanel));
        UiKit.PlaceCenter((RectTransform)bSet.GetComponent<RectTransform>(), 0f, -14f, 380f, 58f);
        var bMenu = UiKit.MakeButton(box.transform, "В ГЛАВНОЕ МЕНЮ", 26, () =>
        {
            Time.timeScale = 1f;
            ScreenFade.Ensure().FadeToScene("MainMenu", 0.4f);
        });
        UiKit.PlaceCenter((RectTransform)bMenu.GetComponent<RectTransform>(), 0f, -86f, 380f, 58f);
        var bQuit = UiKit.MakeButton(box.transform, "ВЫХОД", 26, () => ScreenFade.Ensure().FadeOutAndQuit(0.3f));
        UiKit.PlaceCenter((RectTransform)bQuit.GetComponent<RectTransform>(), 0f, -158f, 380f, 58f);

        settingsPanel = UiKit.BuildSettingsPanel(c, () => SwitchUi(settingsPanel, pausePanel));
        BuildShopUi(c);

        pausePanel.SetActive(false);
    }

    void BuildShopUi(Transform c)
    {
        shopPanel = new GameObject("ShopPanel", typeof(RectTransform));
        shopPanel.transform.SetParent(c, false);
        var srt = shopPanel.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
        srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
        UiKit.FullScreen(shopPanel.transform, "Dim", new Color(0f, 0f, 0f, 0.66f));
        var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(shopPanel.transform, false);
        var brt = box.GetComponent<RectTransform>();
        UiKit.PlaceCenter(brt, 0f, 0f, 1120f, 780f);
        box.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.1f, 0.98f);

        var ttl = UiKit.Label(box.transform, "ХОЗТОВАРЫ · 24 ЧАСА", 38, new Color(1f, 0.82f, 0.45f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(ttl.rectTransform, 0f, 335f, 900f, 50f);
        shopMoneyText = UiKit.Label(box.transform, "Наличные: 0 ₽", 26, new Color(0.9f, 0.9f, 0.86f), TextAnchor.MiddleLeft);
        UiKit.PlaceCenter(shopMoneyText.rectTransform, -260f, 280f, 520f, 40f);
        var sub = UiKit.Label(box.transform, "Всё для сантехника: инструмент, расходники, аптечка", 20, new Color(0.6f, 0.66f, 0.74f), TextAnchor.MiddleRight);
        UiKit.PlaceCenter(sub.rectTransform, 220f, 280f, 640f, 32f);

        for (int i = 0; i < ShopSlots.Length; i++)
        {
            int idx = i;
            int slot = ShopSlots[i];
            float y = 212f - i * 54f;
            var name = UiKit.Label(box.transform, SlotNames[slot] + "  ·  " + ShopPrices[i] + " ₽", 26, new Color(0.92f, 0.9f, 0.84f), TextAnchor.MiddleLeft);
            UiKit.PlaceCenter(name.rectTransform, -250f, y, 520f, 42f);
            Button b = UiKit.MakeButton(box.transform, "КУПИТЬ", 22, () => BuyShopItem(idx));
            UiKit.PlaceCenter((RectTransform)b.GetComponent<RectTransform>(), 380f, y, 200f, 46f);
            shopBuyBtn[i] = b;
            shopBuyTxt[i] = b.GetComponentInChildren<Text>();
        }
        shopStatusText = UiKit.Label(box.transform, "Выбери, что нужно для работы.", 24, new Color(0.78f, 0.82f, 0.72f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(shopStatusText.rectTransform, 0f, -262f, 1000f, 36f);
        var hint = UiKit.Label(box.transform, "E / Esc — закрыть · ЛКМ — купить", 18, new Color(0.6f, 0.62f, 0.6f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(hint.rectTransform, 0f, -345f, 900f, 26f);
        shopPanel.SetActive(false);
    }

    void OpenShop()
    {
        if (shopPanel == null) return;
        shopOpen = true;
        shopPanel.SetActive(true);
        if (pc != null) pc.frozen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (shopStatusText != null) shopStatusText.text = "Выбери, что нужно для работы.";
        RefreshShopUi();
    }

    void CloseShop()
    {
        shopOpen = false;
        if (shopPanel != null) shopPanel.SetActive(false);
        if (pc != null && !paused && !testMode && !liftRideWithPlayer) pc.frozen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (pc != null) pc.ApplySettings();
        AutoSave();
    }

    void RefreshShopUi()
    {
        if (shopMoneyText != null) shopMoneyText.text = "Наличные: " + money + " ₽";
        for (int i = 0; i < ShopSlots.Length; i++)
        {
            if (shopBuyTxt[i] == null) continue;
            bool owned = slotOwned[ShopSlots[i]];
            shopBuyTxt[i].text = owned ? "КУПЛЕНО" : "КУПИТЬ";
            if (shopBuyBtn[i] != null) shopBuyBtn[i].interactable = !owned;
        }
    }

    void BuyShopItem(int i)
    {
        if (i < 0 || i >= ShopSlots.Length) return;
        int slot = ShopSlots[i], price = ShopPrices[i];
        if (slotOwned[slot])
        {
            if (shopStatusText != null) shopStatusText.text = SlotNames[slot] + " уже есть в наборе.";
            return;
        }
        if (money < price)
        {
            if (shopStatusText != null) shopStatusText.text = "Не хватает " + (price - money) + " ₽ на «" + SlotNames[slot] + "»";
            PlayOne(clipWrong, 0.5f);
            return;
        }
        money -= price;
        slotOwned[slot] = true;
        hasKey = slotOwned[2];
        RefreshHotbar();
        UpdateMoneyHud();
        AddDiary("Куплено в магазине: " + SlotNames[slot] + " (−" + price + " ₽)");
        if (shopStatusText != null) shopStatusText.text = "Куплено: " + SlotNames[slot] + " · слот " + (slot + 1);
        if (paperClips != null && paperClips.Length > 0) PlayRand(paperClips, 0.5f); else PlayOne(clipTap, 0.5f);
        RefreshShopUi();
    }

    IEnumerator TestShopRoutine(int buyIdx)
    {
        yield return new WaitForSecondsRealtime(0.6f);
        OpenShop();
        if (buyIdx >= 0)
        {
            yield return new WaitForSecondsRealtime(0.15f);
            BuyShopItem(buyIdx);
        }
    }

    void SwitchUi(GameObject hide, GameObject show)
    {
        if (uiSwitching) return;
        uiSwitching = true;
        var f = ScreenFade.Ensure();
        f.FadeOut(0.12f, () =>
        {
            if (hide != null) hide.SetActive(false);
            if (show != null) show.SetActive(true);
            f.FadeIn(0.18f);
            uiSwitching = false;
        });
    }

    IEnumerator FadeGroup(CanvasGroup g, float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur && g != null)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
            yield return null;
        }
        if (g != null) g.alpha = to;
    }

    IEnumerator HidePauseRoutine()
    {
        yield return FadeGroup(pauseGroup, pauseGroup != null ? pauseGroup.alpha : 1f, 0f, 0.12f);
        if (!paused) pausePanel.SetActive(false);
    }

    void TogglePause()
    {
        paused = !paused;
        if (paused)
        {
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
            if (pauseGroup != null)
            {
                pauseGroup.alpha = 0f;
                StartCoroutine(FadeGroup(pauseGroup, 0f, 1f, 0.15f));
            }
            pc.frozen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Time.timeScale = 1f;
            StartCoroutine(HidePauseRoutine());
            if (!testMode && !liftRideWithPlayer) pc.frozen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            pc.ApplySettings();
        }
    }

    void SaveGame()
    {
        Vector3 pos; float yaw, pitch;
        var d = BuildSaveData(out pos, out yaw, out pitch);
        d.name = "Сохранение " + DateTime.Now.ToString("dd.MM HH:mm");
        SaveSystem.Save(d, pos, yaw, pitch, false);
        Toast("Игра сохранена");
    }

    // --- скриншот для проверки: -screenshot <путь> ----------------------------

    IEnumerator TestMeleeRoutine()
    {
        yield return new WaitForSecondsRealtime(1.6f);
        if (npc == null || npc.gone || npc.go == null || !inApartment) yield break;
        Vector3 npcPos = npc.go.transform.position;
        Vector3 stand = npcPos + new Vector3(0f, 0.1f, -1.9f);
        stand.x = Mathf.Clamp(stand.x, AptOrigin.x - 3.2f, AptOrigin.x + 3.2f);
        stand.z = Mathf.Clamp(stand.z, AptOrigin.z + 1.2f, AptOrigin.z + 9.6f);
        Vector3 to = npcPos - stand; to.y = 0f;
        float yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
        TeleportPlayer(stand, yaw);
        pc.SetPitch(-3f);
        hbSlot = 5; RefreshHotbar(); ShowSlotInstant(5);
        yield return new WaitForSecondsRealtime(0.35f);
        UseCurrentItem();
        yield return new WaitForSecondsRealtime(0.75f);
        Debug.Log("[MELEE] after hit1: hits=" + npc.hits + " gone=" + npc.gone + " stun=" + npc.stunT.ToString("0.00"));
        if (npc.gone || npc.go == null) yield break;
        // после отброса подойти снова
        npcPos = npc.go.transform.position;
        stand = npcPos + new Vector3(0f, 0.1f, -1.7f);
        stand.x = Mathf.Clamp(stand.x, AptOrigin.x - 3.2f, AptOrigin.x + 3.2f);
        stand.z = Mathf.Clamp(stand.z, AptOrigin.z + 1.2f, AptOrigin.z + 9.6f);
        to = npcPos - stand; to.y = 0f;
        yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y : 0f;
        TeleportPlayer(stand, yaw);
        pc.SetPitch(-3f);
        yield return new WaitForSecondsRealtime(0.15f);
        UseCurrentItem();
        yield return new WaitForSecondsRealtime(0.9f);
        Debug.Log("[MELEE] after hit2: hits=" + npc.hits + " gone=" + npc.gone);
    }

    // --- катсцена старта новой игры ------------------------------------------------

    static float IntroSeg(float t, float a, float b)
    {
        return Mathf.Clamp01((t - a) / Mathf.Max(0.0001f, b - a));
    }

    static float IntroSmooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    Vector3 IntroCarPoint(float lx, float ly, float lz)
    {
        // локальные координаты машины у точки остановки → мир (нос на +x, левый борт на +z)
        return new Vector3(IntroCarStop.x + lz, ly, IntroCarStop.z - lx);
    }

    static Vector2 IntroRoutePoint(float k)
    {
        k = Mathf.Clamp01(k);
        float total = 0f;
        for (int i = 0; i < IntroRoute.Length - 1; i++) total += Vector2.Distance(IntroRoute[i], IntroRoute[i + 1]);
        float d = k * total;
        for (int i = 0; i < IntroRoute.Length - 1; i++)
        {
            float seg = Vector2.Distance(IntroRoute[i], IntroRoute[i + 1]);
            if (d <= seg) return Vector2.Lerp(IntroRoute[i], IntroRoute[i + 1], d / Mathf.Max(0.0001f, seg));
            d -= seg;
        }
        return IntroRoute[IntroRoute.Length - 1];
    }

    static float IntroMapU(float wx) { return (wx + 73.3f) / 146.6f; }
    static float IntroMapV(float wz) { return (wz + 30f) / 108f; }

    Vector2 IntroMapPoint(float wx, float wz, float mapW = 950f, float mapH = 700f)
    {
        return new Vector2((IntroMapU(wx) - 0.5f) * mapW, (IntroMapV(wz) - 0.5f) * mapH);
    }

    static void IntroMapFill(Color32[] px, int W, int H, float x0, float x1, float z0, float z1, Color32 c)
    {
        int px0 = Mathf.Clamp(Mathf.RoundToInt(IntroMapU(x0) * W), 0, W - 1);
        int px1 = Mathf.Clamp(Mathf.RoundToInt(IntroMapU(x1) * W), 0, W - 1);
        int py0 = Mathf.Clamp(Mathf.RoundToInt(IntroMapV(z0) * H), 0, H - 1);
        int py1 = Mathf.Clamp(Mathf.RoundToInt(IntroMapV(z1) * H), 0, H - 1);
        for (int y = py0; y <= py1; y++)
            for (int x = px0; x <= px1; x++)
                px[y * W + x] = c;
    }

    static void IntroMapBox(Color32[] px, int W, int H, float x0, float x1, float z0, float z1, Color32 fill, Color32 line)
    {
        float t = 0.32f;
        IntroMapFill(px, W, H, x0, x1, z0, z1, fill);
        IntroMapFill(px, W, H, x0 - t, x1 + t, z0 - t, z0 + t, line);
        IntroMapFill(px, W, H, x0 - t, x1 + t, z1 - t, z1 + t, line);
        IntroMapFill(px, W, H, x0 - t, x0 + t, z0 - t, z1 + t, line);
        IntroMapFill(px, W, H, x1 - t, x1 + t, z0 - t, z1 + t, line);
    }

    static void IntroMapCircle(Color32[] px, int W, int H, float wx, float wz, float radM, Color32 c)
    {
        float cu = IntroMapU(wx) * W, cv = IntroMapV(wz) * H;
        float rpx = radM * (W / 146.6f);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(cu - rpx), 0, W - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(cu + rpx), 0, W - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(cv - rpx), 0, H - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(cv + rpx), 0, H - 1);
        float r2 = rpx * rpx;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x - cu, dy = y - cv;
                if (dx * dx + dy * dy <= r2) px[y * W + x] = c;
            }
    }

    static Color32 IntroCol(int r, int g, int b) { return new Color32((byte)r, (byte)g, (byte)b, 255); }

    Texture2D BuildIntroMapTexture()
    {
        int W = 950, H = 700;
        var px = new Color32[W * H];
        Color32 bg = IntroCol(9, 14, 24);
        for (int i = 0; i < px.Length; i++) px[i] = bg;
        // сетка каждые 10 м
        Color32 grid = IntroCol(18, 27, 42);
        for (float gx = -70f; gx <= 70f; gx += 10f) IntroMapFill(px, W, H, gx - 0.12f, gx + 0.12f, -30f, 78f, grid);
        for (float gz = -30f; gz <= 78f; gz += 10f) IntroMapFill(px, W, H, -73.3f, 73.3f, gz - 0.12f, gz + 0.12f, grid);
        // лес по периметру
        var lrnd = new System.Random(20261215);
        Color32 forest = IntroCol(18, 34, 32);
        for (int i = 0; i < 460; i++)
        {
            float fx = -72f + (float)lrnd.NextDouble() * 144f;
            float fz = -28f + (float)lrnd.NextDouble() * 104f;
            bool central = Mathf.Abs(fx) < 34f && fz > -30f && fz < 42f;
            if (central) continue;
            IntroMapCircle(px, W, H, fx, fz, 1.1f + (float)lrnd.NextDouble() * 1.5f, forest);
        }
        // дороги
        Color32 road = IntroCol(54, 62, 76), roadEdge = IntroCol(98, 110, 126), dashes = IntroCol(140, 138, 110);
        IntroMapFill(px, W, H, -73f, 73f, -26.5f, -17.5f, road);
        IntroMapFill(px, W, H, -73f, 73f, -26.85f, -26.45f, roadEdge);
        IntroMapFill(px, W, H, -73f, 73f, -17.55f, -17.15f, roadEdge);
        for (float dx = -70f; dx < 70f; dx += 5f) IntroMapFill(px, W, H, dx, dx + 2.2f, -22.15f, -21.85f, dashes);
        IntroMapFill(px, W, H, -14.5f, -11.5f, -17.5f, 3f, road);
        IntroMapFill(px, W, H, 11.5f, 14.5f, -17.5f, 3f, road);
        IntroMapFill(px, W, H, -13f, 13f, 8.5f, 11.5f, road);
        // пятиэтажки
        Color32 house = IntroCol(74, 92, 108), houseLine = IntroCol(128, 152, 176);
        IntroMapBox(px, W, H, -30f, -16f, -10f, 16f, house, houseLine);
        IntroMapBox(px, W, H, 16f, 30f, -10f, 16f, house, houseLine);
        IntroMapBox(px, W, H, -14f, 14f, 20f, 33f, house, houseLine);
        // дом, уходящий в небо
        Color32 tower = IntroCol(96, 140, 166), towerLine = IntroCol(170, 220, 245);
        IntroMapBox(px, W, H, -11f, 11f, 52f, 74f, tower, towerLine);
        IntroMapFill(px, W, H, -1.6f, 1.6f, 52f, 74f, towerLine);
        IntroMapFill(px, W, H, -11f, 11f, 62f, 64f, towerLine);
        // ёлки во дворе
        Color32 fir = IntroCol(46, 96, 72);
        float[] txs = { -8f, -11f, 10f, 15f, -16f, 8f, -2f, 17f };
        float[] tzs = { -12f, 14f, 16f, -14f, -16f, -16f, 19f, 6f };
        for (int i = 0; i < txs.Length; i++) IntroMapCircle(px, W, H, txs[i], tzs[i], 1.7f, fir);
        // маршрут от машины к точке старта (пунктир)
        Color32 route = IntroCol(240, 205, 96);
        float acc = 0f, next = 0.25f, stepMark = 0.95f;
        for (int i = 0; i <= 400; i++)
        {
            float k = i / 400f;
            Vector2 rp = IntroRoutePoint(k);
            if (acc >= next) { IntroMapCircle(px, W, H, rp.x, rp.y, 0.3f, route); next += stepMark; }
            if (i < 400) acc += Vector2.Distance(rp, IntroRoutePoint((i + 1) / 400f));
        }
        // точка старта (кольцо)
        Color32 cy = IntroCol(120, 220, 255);
        Vector2 sp = IntroRoute[IntroRoute.Length - 1];
        IntroMapCircle(px, W, H, sp.x, sp.y, 1.45f, cy);
        IntroMapCircle(px, W, H, sp.x, sp.y, 0.95f, bg);
        IntroMapCircle(px, W, H, sp.x, sp.y, 0.5f, cy);
        // машина на дороге
        IntroMapFill(px, W, H, IntroCarStop.x - 0.85f, IntroCarStop.x + 0.85f, IntroCarStop.z - 2.1f, IntroCarStop.z + 2.1f, IntroCol(250, 235, 180));
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    Texture2D MakeIntroDotTexture(int size, bool ring)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var p = new Color32[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                float a = ring ? Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.13f) : Mathf.Clamp01((0.78f - d) / 0.14f);
                p[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        t.SetPixels32(p);
        t.filterMode = FilterMode.Bilinear;
        t.Apply();
        return t;
    }

    void BuildIntroMap()
    {
        introMapGo = UiKit.MakeCanvas("IntroMapCanvas", 520);
        introMapGo.AddComponent<CanvasGroup>();
        Transform c = introMapGo.transform;
        UiKit.FullScreen(c, "MapBg", new Color(0.026f, 0.038f, 0.06f, 1f));
        var title = UiKit.Label(c, "ПОСЁЛОК ВЫЧЕГОДСКИЙ", 40, new Color(0.93f, 0.9f, 0.8f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(title.rectTransform, 56f, 30f, 900f, 50f);
        var sub = UiKit.Label(c, "схема района · ночь · −27 °C · 23:40", 22, new Color(0.62f, 0.72f, 0.82f, 0.9f), TextAnchor.UpperLeft);
        UiKit.PlaceTopLeft(sub.rectTransform, 58f, 84f, 900f, 30f);

        var mapGo = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        mapGo.transform.SetParent(c, false);
        introMapRect = mapGo.GetComponent<RectTransform>();
        UiKit.PlaceCenter(introMapRect, 0f, -16f, 950f, 700f);
        var raw = mapGo.GetComponent<RawImage>();
        raw.texture = BuildIntroMapTexture();
        raw.raycastTarget = false;
        // рамка карты
        var frc = new Color(0.4f, 0.5f, 0.6f, 0.6f);
        UiKit.MakeImage(mapGo.transform, "FrT", frc, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 2f));
        UiKit.MakeImage(mapGo.transform, "FrB", frc, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, -2f), new Vector2(0f, 2f));
        UiKit.MakeImage(mapGo.transform, "FrL", frc, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-2f, 0f), new Vector2(2f, 0f));
        UiKit.MakeImage(mapGo.transform, "FrR", frc, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-2f, 0f), new Vector2(2f, 0f));

        // подписи на карте
        var lTower = UiKit.Label(mapGo.transform, "ДОМ,\nУХОДЯЩИЙ В НЕБО", 17, new Color(0.88f, 0.96f, 1f, 0.95f), TextAnchor.MiddleLeft);
        UiKit.PlaceCenter(lTower.rectTransform, IntroMapPoint(26f, 63f).x, IntroMapPoint(26f, 63f).y, 170f, 54f);
        var lYard = UiKit.Label(mapGo.transform, "ДВОР", 16, new Color(0.7f, 0.82f, 0.92f, 0.8f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(lYard.rectTransform, IntroMapPoint(-5f, 3f).x, IntroMapPoint(-5f, 3f).y, 120f, 24f);
        var lRoad = UiKit.Label(mapGo.transform, "ДОРОГА", 15, new Color(0.85f, 0.84f, 0.7f, 0.9f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(lRoad.rectTransform, IntroMapPoint(-34f, -22f).x, IntroMapPoint(-34f, -22f).y, 120f, 24f);
        var lStart = UiKit.Label(mapGo.transform, "СТАРТ", 16, new Color(0.6f, 0.92f, 1f, 0.95f), TextAnchor.MiddleLeft);
        UiKit.PlaceCenter(lStart.rectTransform, IntroMapPoint(4.5f, -12f).x, IntroMapPoint(4.5f, -12f).y, 90f, 24f);
        var lWest = UiKit.Label(mapGo.transform, "5-этажка", 14, new Color(0.85f, 0.92f, 0.98f, 0.85f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(lWest.rectTransform, IntroMapPoint(-23f, -3f).x, IntroMapPoint(-23f, -3f).y, 130f, 22f);
        var lEast = UiKit.Label(mapGo.transform, "5-этажка", 14, new Color(0.85f, 0.92f, 0.98f, 0.85f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(lEast.rectTransform, IntroMapPoint(23f, -3f).x, IntroMapPoint(23f, -3f).y, 130f, 22f);

        // маркер игрока и пульс
        var plGo = new GameObject("Pulse", typeof(RectTransform), typeof(RawImage));
        plGo.transform.SetParent(mapGo.transform, false);
        introMapPulse = plGo.GetComponent<RectTransform>();
        introMapPulse.anchorMin = introMapPulse.anchorMax = new Vector2(0.5f, 0.5f);
        introMapPulse.sizeDelta = new Vector2(26f, 26f);
        var praw = plGo.GetComponent<RawImage>();
        praw.texture = MakeIntroDotTexture(64, true);
        praw.color = new Color(0.45f, 0.9f, 1f, 0.7f);
        praw.raycastTarget = false;

        var mkGo = new GameObject("Marker", typeof(RectTransform), typeof(RawImage));
        mkGo.transform.SetParent(mapGo.transform, false);
        introMapMarker = mkGo.GetComponent<RectTransform>();
        introMapMarker.anchorMin = introMapMarker.anchorMax = new Vector2(0.5f, 0.5f);
        introMapMarker.sizeDelta = new Vector2(24f, 24f);
        var mraw = mkGo.GetComponent<RawImage>();
        mraw.texture = MakeIntroDotTexture(64, false);
        mraw.color = new Color(0.55f, 0.96f, 1f, 1f);
        mraw.raycastTarget = false;

        introMapHint = UiKit.Label(c, "", 24, new Color(0.86f, 0.83f, 0.72f, 0.95f), TextAnchor.MiddleCenter);
        UiKit.PlaceCenter(introMapHint.rectTransform, 0f, -415f, 1400f, 40f);

        introMapGo.SetActive(false);
    }

    GameObject BuildIntroBagModel(Transform parent)
    {
        var root = new GameObject("IntroBag").transform;
        root.SetParent(parent, false);
        var cloth = Tint(mConcrete, new Color(0.24f, 0.21f, 0.16f));
        var strap = Tint(mConcrete, new Color(0.09f, 0.08f, 0.07f));
        var metal = Tint(mWinDark, new Color(0.45f, 0.46f, 0.48f));
        HPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.52f, 0.26f, 0.32f), Vector3.zero, cloth);
        HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.135f, 0f), new Vector3(0.54f, 0.04f, 0.34f), Vector3.zero, strap);
        HPart(root, PrimitiveType.Cube, new Vector3(-0.16f, 0.02f, 0.165f), new Vector3(0.06f, 0.24f, 0.015f), Vector3.zero, strap);
        HPart(root, PrimitiveType.Cube, new Vector3(0.16f, 0.02f, 0.165f), new Vector3(0.06f, 0.24f, 0.015f), Vector3.zero, strap);
        HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.17f, 0f), new Vector3(0.2f, 0.035f, 0.04f), Vector3.zero, strap);
        HPart(root, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.17f), new Vector3(0.09f, 0.05f, 0.02f), Vector3.zero, metal);
        return root.gameObject;
    }

    Light MakeIntroHeadlight(Transform parent, Vector3 localPos)
    {
        var go = new GameObject("Headlight");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = new Color(1f, 0.93f, 0.78f);
        l.intensity = 7f;
        l.range = 30f;
        l.spotAngle = 58f;
        l.innerSpotAngle = 34f;
        l.shadows = LightShadows.None;
        l.cullingMask = ~0;
        return l;
    }

    Transform MakeIntroWheel(Transform parent, Vector3 localPos, Material tire, Material rim)
    {
        var pivot = new GameObject("Wheel").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = localPos;
        HPart(pivot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.68f, 0.11f, 0.68f), new Vector3(0f, 0f, 90f), tire);
        HPart(pivot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.36f, 0.115f, 0.36f), new Vector3(0f, 0f, 90f), rim);
        return pivot;
    }

    void BuildIntroCarModel()
    {
        var car = new GameObject("IntroCar").transform;
        car.SetParent(dynamicRoot != null ? dynamicRoot : transform, false);
        introCar = car;
        var paint = Tint(mDoor, new Color(0.16f, 0.2f, 0.27f));
        paint.SetFloat("_Smoothness", 0.55f); paint.SetFloat("_Metallic", 0.3f);
        var dark = Tint(mConcrete, new Color(0.05f, 0.05f, 0.06f));
        var chrome = Tint(mConcrete, new Color(0.5f, 0.52f, 0.56f));
        chrome.SetFloat("_Metallic", 0.6f); chrome.SetFloat("_Smoothness", 0.55f);
        var tire = Tint(mConcrete, new Color(0.035f, 0.035f, 0.04f));
        var rim = Tint(mConcrete, new Color(0.42f, 0.44f, 0.47f));
        var seatMat = Tint(mConcrete, new Color(0.12f, 0.1f, 0.09f));
        var tailMat = Tint(mWinLit, new Color(1f, 0.18f, 0.12f));
        tailMat.EnableKeyword("_EMISSION");
        tailMat.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.08f) * 1.5f);

        var body = new GameObject("CarBody").transform;
        body.SetParent(car, false);
        introCarBody = body;
        // кузов, порог, капот, решётка, бамперы
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), new Vector3(1.74f, 0.52f, 4.2f), Vector3.zero, paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.14f, 4.1f), Vector3.zero, dark);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.945f, 1.5f), new Vector3(1.64f, 0.08f, 1.2f), Vector3.zero, paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.64f, 2.11f), new Vector3(1.0f, 0.2f, 0.04f), Vector3.zero, dark);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.42f, 2.12f), new Vector3(1.78f, 0.16f, 0.16f), Vector3.zero, dark);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.42f, -2.12f), new Vector3(1.78f, 0.16f, 0.16f), Vector3.zero, dark);
        // фары и стопы
        HPart(body, PrimitiveType.Cube, new Vector3(-0.62f, 0.7f, 2.11f), new Vector3(0.34f, 0.14f, 0.05f), Vector3.zero, mWinLit);
        HPart(body, PrimitiveType.Cube, new Vector3(0.62f, 0.7f, 2.11f), new Vector3(0.34f, 0.14f, 0.05f), Vector3.zero, mWinLit);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.64f, 0.72f, -2.11f), new Vector3(0.3f, 0.12f, 0.05f), Vector3.zero, tailMat);
        HPart(body, PrimitiveType.Cube, new Vector3(0.64f, 0.72f, -2.11f), new Vector3(0.3f, 0.12f, 0.05f), Vector3.zero, tailMat);
        // кабина: крыша, стёкла, стойки
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 1.48f, -0.33f), new Vector3(1.54f, 0.07f, 1.56f), Vector3.zero, paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 1.2f, 0.73f), new Vector3(1.44f, 0.72f, 0.03f), new Vector3(-38f, 0f, 0f), mWinDark);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 1.2f, -1.24f), new Vector3(1.44f, 0.62f, 0.03f), new Vector3(38f, 0f, 0f), mWinDark);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.8f, 1.2f, -0.3f), new Vector3(0.03f, 0.4f, 1.5f), Vector3.zero, mWinDark);
        HPart(body, PrimitiveType.Cube, new Vector3(0.8f, 1.2f, -0.3f), new Vector3(0.03f, 0.4f, 1.5f), Vector3.zero, mWinDark);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.79f, 0.97f, -0.3f), new Vector3(0.08f, 0.1f, 1.9f), Vector3.zero, paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0.79f, 0.97f, -0.3f), new Vector3(0.08f, 0.1f, 1.9f), Vector3.zero, paint);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.72f, 1.2f, 0.69f), new Vector3(0.07f, 0.07f, 0.72f), new Vector3(42f, 0f, 0f), paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0.72f, 1.2f, 0.69f), new Vector3(0.07f, 0.07f, 0.72f), new Vector3(42f, 0f, 0f), paint);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.72f, 1.2f, -1.22f), new Vector3(0.07f, 0.07f, 0.5f), new Vector3(-52f, 0f, 0f), paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0.72f, 1.2f, -1.22f), new Vector3(0.07f, 0.07f, 0.5f), new Vector3(-52f, 0f, 0f), paint);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.8f, 1.2f, -0.2f), new Vector3(0.05f, 0.42f, 0.06f), Vector3.zero, paint);
        HPart(body, PrimitiveType.Cube, new Vector3(0.8f, 1.2f, -0.2f), new Vector3(0.05f, 0.42f, 0.06f), Vector3.zero, paint);
        // сиденья и руль
        HPart(body, PrimitiveType.Cube, new Vector3(-0.38f, 0.64f, 0.05f), new Vector3(0.48f, 0.16f, 0.5f), Vector3.zero, seatMat);
        HPart(body, PrimitiveType.Cube, new Vector3(-0.38f, 0.98f, -0.22f), new Vector3(0.48f, 0.5f, 0.14f), new Vector3(-8f, 0f, 0f), seatMat);
        HPart(body, PrimitiveType.Cube, new Vector3(0.38f, 0.64f, 0.05f), new Vector3(0.48f, 0.16f, 0.5f), Vector3.zero, seatMat);
        HPart(body, PrimitiveType.Cube, new Vector3(0.38f, 0.98f, -0.22f), new Vector3(0.48f, 0.5f, 0.14f), new Vector3(-8f, 0f, 0f), seatMat);
        HPartMesh(body, new Vector3(-0.38f, 0.98f, 0.56f), new Vector3(0.17f, 0.17f, 0.17f), new Vector3(-66f, 0f, 0f), dark);
        // фары-прожекторы
        introHeadL = MakeIntroHeadlight(body, new Vector3(-0.62f, 0.7f, 2.28f));
        introHeadR = MakeIntroHeadlight(body, new Vector3(0.62f, 0.7f, 2.28f));
        // подсветка багажника (включается при открытии)
        var tlg = new GameObject("TrunkLight");
        tlg.transform.SetParent(body, false);
        tlg.transform.localPosition = new Vector3(0f, 1.3f, -2.35f);
        introTrunkLight = tlg.AddComponent<Light>();
        introTrunkLight.type = LightType.Point;
        introTrunkLight.color = new Color(1f, 0.86f, 0.62f);
        introTrunkLight.intensity = 2.6f;
        introTrunkLight.range = 5f;
        introTrunkLight.shadows = LightShadows.None;
        introTrunkLight.cullingMask = ~0;
        introTrunkLight.enabled = false;

        // дверь водителя (шарнир спереди, с левого борта)
        var dh = new GameObject("DoorHinge").transform;
        dh.SetParent(body, false);
        dh.localPosition = new Vector3(-0.89f, 0.7f, 0.62f);
        introDoorHinge = dh;
        HPart(dh, PrimitiveType.Cube, new Vector3(0f, 0f, -0.45f), new Vector3(0.05f, 0.5f, 0.9f), Vector3.zero, paint);
        HPart(dh, PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.45f), new Vector3(0.05f, 0.36f, 0.82f), Vector3.zero, mWinDark);
        HPart(dh, PrimitiveType.Cube, new Vector3(0.03f, 0.06f, -0.78f), new Vector3(0.05f, 0.03f, 0.12f), Vector3.zero, chrome);

        // багажник
        var th = new GameObject("TrunkHinge").transform;
        th.SetParent(body, false);
        th.localPosition = new Vector3(0f, 0.98f, -1.14f);
        introTrunkHinge = th;
        HPart(th, PrimitiveType.Cube, new Vector3(0f, 0f, -0.48f), new Vector3(1.6f, 0.05f, 0.96f), Vector3.zero, paint);
        HPart(th, PrimitiveType.Cube, new Vector3(0f, -0.035f, -0.48f), new Vector3(1.5f, 0.02f, 0.86f), Vector3.zero, dark);
        HPart(body, PrimitiveType.Cube, new Vector3(0f, 0.86f, -1.62f), new Vector3(1.5f, 0.24f, 0.86f), Vector3.zero, dark);
        var bagT = BuildIntroBagModel(body);
        bagT.transform.localPosition = new Vector3(0f, 1.02f, -1.62f);
        bagT.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
        introBagTrunk = bagT.transform;

        // колёса
        introWheelFL = MakeIntroWheel(car, new Vector3(-0.86f, 0.34f, 1.35f), tire, rim);
        introWheelFR = MakeIntroWheel(car, new Vector3(0.86f, 0.34f, 1.35f), tire, rim);
        introWheelRL = MakeIntroWheel(car, new Vector3(-0.86f, 0.34f, -1.35f), tire, rim);
        introWheelRR = MakeIntroWheel(car, new Vector3(0.86f, 0.34f, -1.35f), tire, rim);

        // сумка в руке игрока
        var bagH = BuildIntroBagModel(playerGo.transform);
        bagH.transform.localPosition = new Vector3(0.33f, 0.7f, 0.2f);
        bagH.transform.localRotation = Quaternion.identity;
        bagH.SetActive(false);
        introBagHand = bagH.transform;

        car.position = new Vector3(IntroCarStop.x - IntroCarTravel, 0f, IntroCarStop.z);
        car.rotation = Quaternion.Euler(0f, 90f, 0f);
        // коллайдер, чтобы после катсцены в припаркованную машину нельзя было пройти насквозь
        var carCol = new GameObject("CarCol");
        carCol.transform.SetParent(car, false);
        var cbc = carCol.AddComponent<BoxCollider>();
        cbc.center = new Vector3(0f, 0.75f, 0f);
        cbc.size = new Vector3(1.84f, 1.5f, 4.3f);
    }

    void EnsureIntroActors()
    {
        if (introCar != null) return;
        var icGo = new GameObject("IntroCamera");
        introCam = icGo.AddComponent<Camera>();
        introCam.nearClipPlane = 0.05f;
        introCam.farClipPlane = 400f;
        introCam.clearFlags = CameraClearFlags.Skybox;
        introCam.backgroundColor = RenderSettings.fogColor;
        introCam.fieldOfView = 55f;
        introCam.cullingMask = ~0;
        if (sceneRT != null) introCam.targetTexture = sceneRT;
        introCam.enabled = false;
        // подсказка «G — пропустить катсцену»
        introSkipGo = UiKit.MakeCanvas("IntroSkipCanvas", 530);
        var skgo = new GameObject("SkipText", typeof(RectTransform), typeof(Text));
        skgo.transform.SetParent(introSkipGo.transform, false);
        var skrt = skgo.GetComponent<RectTransform>();
        skrt.anchorMin = new Vector2(1f, 0f); skrt.anchorMax = new Vector2(1f, 0f); skrt.pivot = new Vector2(1f, 0f);
        skrt.anchoredPosition = new Vector2(-36f, 30f); skrt.sizeDelta = new Vector2(460f, 36f);
        var skt = skgo.GetComponent<Text>();
        skt.font = UiKit.Font; skt.fontSize = 22; skt.color = new Color(0.92f, 0.9f, 0.8f, 0.72f);
        skt.alignment = TextAnchor.LowerRight; skt.text = "G — пропустить катсцену"; skt.raycastTarget = false;
        introSkipGo.SetActive(false);
        // мягкая подсветка от камеры в видах от третьего лица
        var flg = new GameObject("IntroFill");
        flg.transform.SetParent(introCam.transform, false);
        flg.transform.localPosition = new Vector3(0.45f, 0.35f, 0.3f);
        introFillLight = flg.AddComponent<Light>();
        introFillLight.type = LightType.Point;
        introFillLight.color = new Color(0.82f, 0.87f, 1f);
        introFillLight.intensity = 3.2f;
        introFillLight.range = 11f;
        introFillLight.shadows = LightShadows.None;
        introFillLight.cullingMask = ~0;
        introFillLight.enabled = false;
        BuildIntroCarModel();
        BuildIntroMap();
    }

    void StartIntro(float at)
    {
        introActive = true;
        introT = at;
        introPm = playerGo.GetComponent<PlayerModel>();
        EnsureIntroActors();
        if (hudGroup != null) { hudGroup.alpha = 0f; hudGroup.blocksRaycasts = false; }
        var cc = playerGo.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        if (pc != null) { pc.frozen = true; pc.SetPitch(0f); }
        if (handRoot != null) handRoot.gameObject.SetActive(false);
        if (introPm != null) introPm.SetCutscene(true);
        if (cam != null) cam.enabled = false;
        if (introCam != null) introCam.enabled = true;
        if (introMapGo != null) introMapGo.SetActive(false);
        if (introSkipGo != null) introSkipGo.SetActive(true);
        ApplyIntro(introT);
    }

    void FinishIntro()
    {
        introActive = false;
        if (introCam != null) introCam.enabled = false;
        if (cam != null) cam.enabled = true;
        if (introSkipGo != null) introSkipGo.SetActive(false);
        if (introMapGo != null) introMapGo.SetActive(false);
        if (introBagHand != null) introBagHand.gameObject.SetActive(false);
        if (introPm != null) introPm.SetCutscene(false);
        if (hudGroup != null) { hudGroup.alpha = 1f; hudGroup.blocksRaycasts = true; }
        if (introHeadL != null) introHeadL.enabled = false;
        if (introHeadR != null) introHeadR.enabled = false;
        if (introTrunkLight != null) introTrunkLight.enabled = false;
        if (introFillLight != null) introFillLight.enabled = false;
        // машина остаётся припаркованной у дома
        if (introCar != null)
        {
            introCar.gameObject.SetActive(true);
            introCar.position = new Vector3(IntroCarStop.x, 0f, IntroCarStop.z);
            introCar.rotation = Quaternion.Euler(0f, 90f, 0f);
            if (introDoorHinge != null) introDoorHinge.localRotation = Quaternion.identity;
            if (introTrunkHinge != null) introTrunkHinge.localRotation = Quaternion.identity;
            if (introCarBody != null) introCarBody.localRotation = Quaternion.identity;
            if (introBagTrunk != null) introBagTrunk.gameObject.SetActive(false);
        }
        TeleportPlayer(SpawnPos, 0f);
        if (pc != null) pc.SetPitch(0f);
        hbSlot = 0;
        if (slotOwned[0]) ShowSlotInstant(0);
        RefreshHotbar();
        ScreenFade.Ensure().SetAlpha(0f);
        if (locText != null) locText.text = "посёлок Вычегодский · двор";
        if (!testMode && pc != null) pc.frozen = false;
    }

    void ApplyIntro(float t)
    {
        if (introCar == null || playerGo == null) return;
        // --- машина: подъезд с плавным торможением ---
        float uCar = IntroSeg(t, 0f, T_carEnd);
        float eCar = 1f - (1f - uCar) * (1f - uCar);
        float carX = (IntroCarStop.x - IntroCarTravel) + IntroCarTravel * eCar;
        introCar.position = new Vector3(carX, 0f, IntroCarStop.z);
        introCar.rotation = Quaternion.Euler(0f, 90f, 0f);
        introWheelAngle = -((carX - (IntroCarStop.x - IntroCarTravel)) / 0.34f) * Mathf.Rad2Deg;
        Quaternion wq = Quaternion.Euler(introWheelAngle, 0f, 0f);
        if (introWheelFL != null) introWheelFL.localRotation = wq;
        if (introWheelFR != null) introWheelFR.localRotation = wq;
        if (introWheelRL != null) introWheelRL.localRotation = wq;
        if (introWheelRR != null) introWheelRR.localRotation = wq;
        float dip = Mathf.Sin(IntroSeg(t, T_carEnd - 0.55f, T_carEnd) * Mathf.PI) * 1.8f;
        if (introCarBody != null) introCarBody.localRotation = Quaternion.Euler(dip, 0f, 0f);
        bool carLights = t < T_fadeStart + 0.8f;
        if (introHeadL != null) introHeadL.enabled = carLights;
        if (introHeadR != null) introHeadR.enabled = carLights;

        // --- дверь и багажник ---
        float doorOpen = IntroSmooth(IntroSeg(t, T_carEnd + 0.05f, T_doorOpenEnd)) * (1f - IntroSmooth(IntroSeg(t, T_exitEnd - 0.15f, T_doorCloseEnd)));
        if (introDoorHinge != null) introDoorHinge.localRotation = Quaternion.Euler(0f, 72f * doorOpen, 0f);
        float trunkOpen = IntroSmooth(IntroSeg(t, T_walkEnd, T_trunkOpenEnd)) * (1f - IntroSmooth(IntroSeg(t, T_takeEnd, T_trunkCloseEnd)));
        if (introTrunkHinge != null) introTrunkHinge.localRotation = Quaternion.Euler(72f * trunkOpen, 0f, 0f);
        if (introTrunkLight != null) introTrunkLight.enabled = trunkOpen > 0.04f && t < T_black;

        // --- ключевые точки мира ---
        Vector3 seatW = new Vector3(carX + 0.12f, -0.45f, IntroCarStop.z + 0.38f);
        Vector3 standW = IntroCarPoint(-1.7f, 0.1f, 0.15f);
        Vector3 sideW = IntroCarPoint(-1.55f, 0.1f, -1.75f);
        Vector3 trunkW = IntroCarPoint(0f, 0.1f, -3.0f);
        float dirYaw = Mathf.Atan2(trunkW.x - sideW.x, trunkW.z - sideW.z) * Mathf.Rad2Deg;

        // --- фаза и поза игрока ---
        Vector3 pPos; float pYaw = 0f, legL = 0f, legR = 0f, armL = 0f, armR = 0f, lean = 0f, bob = 0f, pitch = 0f;
        bool bagInHand = false;
        float wp = (t - T_fpEnd) * 9.2f;
        if (t < T_doorOpenEnd)
        {
            pPos = seatW; pYaw = 90f; legL = legR = -80f; armL = armR = -55f;
        }
        else if (t < T_exitEnd)
        {
            float k = IntroSmooth(IntroSeg(t, T_doorOpenEnd, T_exitEnd));
            pPos = Vector3.Lerp(seatW, standW, k);
            pPos.y = Mathf.Lerp(seatW.y, standW.y, k) + Mathf.Sin(k * Mathf.PI) * 0.14f;
            pYaw = Mathf.LerpAngle(90f, 0f, IntroSmooth(IntroSeg(k, 0.15f, 0.75f)));
            float sw = Mathf.Sin(k * Mathf.PI * 3f) * Mathf.Sin(k * Mathf.PI);
            legL = -80f * (1f - k) + sw * 26f;
            legR = -80f * (1f - k) - sw * 26f;
            armL = -55f * (1f - k) + sw * 14f;
            armR = -55f * (1f - k) - sw * 14f;
            lean = 9f * Mathf.Sin(k * Mathf.PI);
        }
        else if (t < T_fpEnd)
        {
            pPos = standW;
            float k = IntroSeg(t, T_doorCloseEnd, T_fpEnd);
            pYaw = 17f * Mathf.Sin(k * Mathf.PI * 2f) * (1f - 0.25f * k) + introVariant * 7f;
            pitch = 4f * Mathf.Sin(k * Mathf.PI);
        }
        else if (t < T_walkEnd)
        {
            float k = IntroSeg(t, T_fpEnd, T_walkEnd);
            Vector3 from, to;
            if (k < 0.55f)
            {
                float k1 = k / 0.55f;
                from = standW; to = sideW; pPos = Vector3.Lerp(from, to, k1);
            }
            else
            {
                float k2 = (k - 0.55f) / 0.45f;
                from = sideW; to = trunkW; pPos = Vector3.Lerp(from, to, k2);
            }
            Vector3 d = to - from; d.y = 0f;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pYaw = Mathf.LerpAngle(0f, yaw, IntroSmooth(IntroSeg(k, 0f, 0.1f)));
            float sw = Mathf.Sin(wp) * 30f;
            legL = sw; legR = -sw; armL = -sw * 0.7f; armR = sw * 0.7f;
            bob = Mathf.Abs(Mathf.Cos(wp)) * 0.03f;
        }
        else if (t < T_black)
        {
            pPos = trunkW;
            float kTurn = IntroSmooth(IntroSeg(t, T_walkEnd, T_walkEnd + 0.4f));
            float kBack = IntroSmooth(IntroSeg(t, T_takeEnd, T_trunkCloseEnd + 0.25f));
            pYaw = Mathf.LerpAngle(Mathf.LerpAngle(dirYaw, 90f, kTurn), 0f, kBack);
            float reach = IntroSmooth(IntroSeg(t, T_walkEnd + 0.35f, T_trunkOpenEnd + 0.1f)) * (1f - IntroSmooth(IntroSeg(t, T_takeEnd - 0.1f, T_takeEnd + 0.12f)));
            armR = -82f * reach;
            armL = -8f * reach;
            lean = 10f * reach;
            bagInHand = t >= T_takeEnd - 0.3f;
        }
        else
        {
            pPos = SpawnPos; pYaw = 0f;
        }
        playerGo.transform.position = pPos;
        playerGo.transform.rotation = Quaternion.Euler(0f, pYaw, 0f);
        if (introPm != null)
        {
            introPm.CutscenePose(legL, legR, armL, armR, lean);
            introPm.SetRootOffset(new Vector3(0f, bob, 0f));
        }
        if (introBagTrunk != null) introBagTrunk.gameObject.SetActive(!bagInHand && t < T_black);
        if (introBagHand != null) introBagHand.gameObject.SetActive(bagInHand && t < T_black);
        if (pc != null) pc.SetPitch(pitch);

        // --- камеры ---
        bool fpPhase = (t >= T_exitEnd && t < T_fpEnd);
        if (cam != null) cam.enabled = fpPhase;
        if (introFillLight != null) introFillLight.enabled = !fpPhase && t < T_mapEnd;
        if (introCam != null)
        {
            introCam.enabled = !fpPhase;
            if (!fpPhase)
            {
                Vector3 headW = standW + new Vector3(0f, 1.62f, 0f);
                Vector3 headSpawn = SpawnPos + new Vector3(0f, 1.62f, 0f);
                bool nearHead = false;
                float fov = 55f;
                if (t < T_exitEnd)
                {
                    Vector3 c0 = new Vector3(IntroCarStop.x + 6.0f, 1.7f, IntroCarStop.z + 5.4f);
                    Vector3 c1 = new Vector3(IntroCarStop.x + 3.7f, 1.4f, IntroCarStop.z + 4.3f);
                    Vector3 carLook = new Vector3(carX + 0.2f, 0.95f, IntroCarStop.z);
                    Vector3 posA = Vector3.Lerp(c0, c1, IntroSmooth(uCar));
                    Vector3 lookA = carLook;
                    float kEx = IntroSmooth(IntroSeg(t, T_doorOpenEnd, T_exitEnd));
                    posA = Vector3.Lerp(posA, headW, kEx) + Vector3.up * (Mathf.Sin(kEx * Mathf.PI) * 0.12f);
                    Vector3 playerLook = new Vector3(pPos.x, pPos.y + 1.15f, pPos.z);
                    Vector3 lookB = headW + new Vector3(0f, 0f, 4f);
                    lookA = Vector3.Lerp(kEx < 0.55f ? Vector3.Lerp(carLook, playerLook, IntroSmooth(IntroSeg(kEx, 0f, 0.4f))) : playerLook, lookB, IntroSmooth(IntroSeg(kEx, 0.7f, 1f)));
                    introCam.transform.position = posA;
                    introCam.transform.rotation = Quaternion.LookRotation((lookA - posA).normalized, Vector3.up);
                    fov = Mathf.Lerp(55f, GameSettings.Fov, kEx);
                    nearHead = kEx > 0.88f;
                }
                else if (t < T_black)
                {
                    Vector3 cp = new Vector3(IntroCarStop.x - 5.7f, 1.72f, IntroCarStop.z + 2.8f);
                    Vector3 cl = new Vector3(IntroCarStop.x - 2.5f, 0.95f, IntroCarStop.z + 0.35f);
                    float drift = IntroSmooth(IntroSeg(t, T_fpEnd, T_walkEnd));
                    cp = Vector3.Lerp(cp + new Vector3(0.5f, 0.1f, 0.5f), cp, drift);
                    introCam.transform.position = cp;
                    introCam.transform.rotation = Quaternion.LookRotation((cl - cp).normalized, Vector3.up);
                    fov = 55f;
                }
                else if (t >= T_mapEnd)
                {
                    float k = IntroSmooth(IntroSeg(t, T_mapEnd, T_dollyEnd));
                    Vector3 p0 = new Vector3(1.6f, 2.9f, SpawnPos.z - 6.6f);
                    Vector3 pos = Vector3.Lerp(p0, headSpawn, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
                    Vector3 lookStart = SpawnPos + new Vector3(0f, 1.15f, 0f);
                    Vector3 lookEnd = headSpawn + new Vector3(0f, 0f, 4f);
                    Vector3 look = Vector3.Lerp(lookStart, lookEnd, IntroSmooth(IntroSeg(k, 0.5f, 1f)));
                    introCam.transform.position = pos;
                    introCam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
                    fov = Mathf.Lerp(55f, GameSettings.Fov, k);
                    nearHead = k > 0.86f;
                }
                introCam.fieldOfView = fov;
                introCam.cullingMask = ~0;
            }
        }

        // --- затемнение и карта ---
        var fade = ScreenFade.Ensure();
        float alpha = 0f;
        if (t >= T_fadeStart && t < T_black) alpha = IntroSmooth(IntroSeg(t, T_fadeStart, T_black));
        else if (t >= T_black && t < T_mapEnd) alpha = 1f;
        else if (t >= T_mapEnd && t < T_mapEnd + 0.9f) alpha = 1f - IntroSmooth(IntroSeg(t, T_mapEnd, T_mapEnd + 0.9f));
        fade.SetAlpha(alpha);

        if (introMapGo != null)
        {
            bool mapOn = t >= T_mapIn && t < T_mapEnd;
            if (introMapGo.activeSelf != mapOn) introMapGo.SetActive(mapOn);
            if (mapOn)
            {
                float mk = IntroSmooth(IntroSeg(t, T_mapIn + 0.55f, T_mapOut));
                Vector2 rp = IntroRoutePoint(mk);
                Vector2 mp = IntroMapPoint(rp.x, rp.y);
                if (introMapMarker != null) introMapMarker.anchoredPosition = mp;
                if (introMapPulse != null)
                {
                    float pulse = Mathf.Repeat((t - T_mapIn) * 1.15f, 1f);
                    introMapPulse.anchoredPosition = mp;
                    introMapPulse.sizeDelta = Vector2.one * (26f + pulse * 46f);
                    var pr = introMapPulse.GetComponent<RawImage>();
                    if (pr != null) pr.color = new Color(0.45f, 0.9f, 1f, (1f - pulse) * 0.8f);
                }
                if (introMapHint != null)
                    introMapHint.text = mk < 0.995f ? "Сантехник идёт к точке старта…" : "Точка старта · двор у пятиэтажек";
                var cg = introMapGo.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    float ma = Mathf.Min(IntroSeg(t, T_mapIn, T_mapIn + 0.4f), 1f - IntroSeg(t, T_mapEnd - 0.35f, T_mapEnd));
                    cg.alpha = Mathf.Clamp01(ma);
                }
            }
        }
    }

    void CheckScreenshotArg()
    {
        var args = Environment.GetCommandLineArgs();
        string path = null;
        float pitchVal = float.NaN;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-screenshot") path = args[i + 1];
            if (args[i] == "-shotDelay")
            {
                float sd;
                if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out sd)) shotDelay = sd;
            }
            if (args[i] == "-pitch")
            {
                float pv;
                if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out pv)) pitchVal = pv;
            }
            if (args[i] == "-trailer" && i + 1 < args.Length) trDir = args[i + 1];
        }
        if (path != null) StartCoroutine(ShotRoutine(path, pitchVal));
        if (trDir.Length > 0) { Debug.Log("[TRAILER] StartTrailer dir=" + trDir); StartTrailer(trDir); }
    }

    // --- старт трейлера: 3-го лица камера позади героя, реальная ходьба к подъезду ---
    void StartTrailer(string dir)
    {
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
        trDir = dir; trOn = true; trNext = Time.unscaledTime;
        // убрать HUD и эффект-объём
        if (hudGroup != null) { hudGroup.alpha = 0f; hudGroup.blocksRaycasts = false; }
        // скрыть руку-«холд», чтобы было видно героя
        if (handRoot != null) handRoot.gameObject.SetActive(false);
        // следящая 3-я камера (позади-сверху), пишет напрямую в RT и файл
        var go = new GameObject("TrailerCam");
        go.transform.SetParent(playerGo.transform, false);
        go.transform.localPosition = new Vector3(0f, 2.6f, -3.4f);
        cam.enabled = false;
        var tc = go.AddComponent<Camera>();
        tc.nearClipPlane = 0.05f; tc.farClipPlane = 400f;
        tc.clearFlags = CameraClearFlags.Skybox;
        tc.fieldOfView = 62f;
        tc.cullingMask = ~0;
        tc.depth = 2;
        trShotter = go;
    }

    // тик трейлера: читаем с RT и сохраняем PNG, реальная ходьба к подъезду, ~15 сек
    void TrailerTick()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        trT += dt;

        // реальная ходьба к подъезду
        Vector3 target = new Vector3(300f, 0.15f, 292f);
        Vector3 p = playerGo.transform.position;
        Vector3 to = target - new Vector3(p.x, 0f, p.z);
        to.y = 0f;
        float dist = to.magnitude;
        if (dist > 0.6f)
        {
            to.Normalize();
            float spd = 3.4f;
            Vector3 np = new Vector3(p.x + to.x * spd * dt, 0.15f, p.z + to.z * spd * dt);
            var cc = playerGo.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerGo.transform.position = np;
            playerGo.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            if (cc != null) cc.enabled = true;
        }

        if (Time.unscaledTime >= trNext)
        {
            trNext += 0.0833f;
            CaptureTrailerFrame();
        }
        if (trT >= 15f)
        {
            Debug.Log("[TRAILER] frames=" + trFrm + " dir=" + trDir);
            Application.Quit();
        }
    }

    // сохранить текущий кадр из RT камеры трейлера в PNG (без окна)
    void CaptureTrailerFrame()
    {
        if (trShotter == null) return;
        var tc = trShotter.GetComponent<Camera>();
        int W = 1280, H = 720;
        var rt = RenderTexture.GetTemporary(W, H, 16);
        var prev = tc.targetTexture;
        tc.targetTexture = rt;
        tc.Render();
        tc.targetTexture = prev;
        var active = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = active;
        var png = tex.EncodeToPNG();
        Destroy(tex);
        RenderTexture.ReleaseTemporary(rt);
        if (png != null)
        {
            string full = System.IO.Path.Combine(trDir, "f" + trFrm.ToString("D4") + ".png");
            System.IO.File.WriteAllBytes(full, png);
            trFrm++;
        }
    }

    IEnumerator ShotRoutine(string path, float pitchVal)
    {
        yield return new WaitForSecondsRealtime(shotDelay);
        if (!float.IsNaN(pitchVal))
        {
            pc.SetPitch(pitchVal);
            pc.frozen = true;
        }
        yield return new WaitForSecondsRealtime(0.4f);
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForSecondsRealtime(1.5f);
        Application.Quit();
    }
}
