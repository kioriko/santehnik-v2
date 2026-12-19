using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Загрузочный экран: чёрный фон, в центре вращается шестерня, внутри неё — нож и фонарик.
// Живёт поверх сцен (DontDestroyOnLoad): экран гаснет, держится 3–5 секунд, затем грузит сцену
// и плавно растворяется, открывая меню, игру или катсцену.
public class LoadingScreen : MonoBehaviour
{
    public static bool Active { get; private set; }

    GameObject canvasGo;
    CanvasGroup group;
    RectTransform gearRt, gearBackRt, orbitRt, knifeItemRt, flashItemRt;
    Text loadText, tipText;
    Image barFill;

    float elapsed;
    float holdTime = 3.3f;
    float orbitAngle;

    static bool _discLoaded;
    static Sprite _disc;

    static Sprite Disc
    {
        get
        {
            if (!_discLoaded)
            {
                _discLoaded = true;
                const int S = 64;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.name = "load_disc";
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = ((x + 0.5f) / S) * 2f - 1f, dy = ((y + 0.5f) / S) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - r) / 0.05f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply();
                _disc = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
            return _disc;
        }
    }

    static Sprite _glow;
    static bool _glowLoaded;

    static Sprite Glow
    {
        get
        {
            if (!_glowLoaded)
            {
                _glowLoaded = true;
                const int S = 96;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.name = "load_glow";
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = ((x + 0.5f) / S) * 2f - 1f, dy = ((y + 0.5f) / S) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r < 1f ? Mathf.Pow(1f - r, 1.6f) : 0f;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply();
                _glow = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
            return _glow;
        }
    }

    // Запуск загрузочного экрана и смены сцены. hold — сколько держим экран (3–5 секунд).
    public static void LoadScene(string sceneName, float hold = 3.3f, string tip = null)
    {
        var go = new GameObject("LoadingScreen");
        DontDestroyOnLoad(go);
        var ls = go.AddComponent<LoadingScreen>();
        ls.Build(tip);
        ls.StartCoroutine(ls.Run(sceneName, hold));
    }

    void Build(string tip)
    {
        canvasGo = UiKit.MakeCanvas("LoadingCanvas", 700);
        DontDestroyOnLoad(canvasGo);
        group = canvasGo.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = true;
        group.interactable = false;
        Transform c = canvasGo.transform;

        var bg = UiKit.FullScreen(c, "Bg", new Color(0.006f, 0.008f, 0.011f, 1f));
        bg.raycastTarget = true;

        // мягкое тёплое свечение за шестернёй
        var glow = UiKit.MakeImage(c, "Glow", new Color(0.92f, 0.62f, 0.20f, 0.20f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        glow.sprite = Glow;
        UiKit.PlaceCenter(glow.rectTransform, 0f, 24f, 980f, 980f);
        glow.raycastTarget = false;

        // задняя тёмная шестерня (меньше, вращается в обратную сторону)
        var gear2Go = new GameObject("GearBack", typeof(RectTransform), typeof(Image));
        gear2Go.transform.SetParent(c, false);
        var g2 = gear2Go.GetComponent<Image>();
        g2.sprite = MenuIcons.GearBig;
        g2.color = new Color(0.17f, 0.19f, 0.23f, 0.9f);
        g2.raycastTarget = false;
        gearBackRt = gear2Go.GetComponent<RectTransform>();
        UiKit.PlaceCenter(gearBackRt, 150f, -98f, 236f, 236f);

        // главная шестерня
        var gearGo = new GameObject("Gear", typeof(RectTransform), typeof(Image));
        gearGo.transform.SetParent(c, false);
        var gimg = gearGo.GetComponent<Image>();
        gimg.sprite = MenuIcons.GearBig;
        gimg.color = new Color(0.82f, 0.67f, 0.40f, 0.97f);
        gimg.raycastTarget = false;
        gearRt = gearGo.GetComponent<RectTransform>();
        UiKit.PlaceCenter(gearRt, 0f, 24f, 450f, 450f);

        // тёмный круг внутри шестерни
        var hole = UiKit.MakeImage(c, "Hole", new Color(0.018f, 0.022f, 0.03f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        hole.sprite = Disc;
        UiKit.PlaceCenter(hole.rectTransform, 0f, 24f, 246f, 246f);
        hole.raycastTarget = false;

        // орбита: нож и фонарик вращаются внутри шестерни
        var orbGo = new GameObject("Orbit", typeof(RectTransform));
        orbGo.transform.SetParent(c, false);
        orbitRt = orbGo.GetComponent<RectTransform>();
        UiKit.PlaceCenter(orbitRt, 0f, 24f, 10f, 10f);

        var knGo = new GameObject("Knife", typeof(RectTransform), typeof(RawImage));
        knGo.transform.SetParent(orbitRt, false);
        var kraw = knGo.GetComponent<RawImage>();
        string key = KnifeModels.CurrentKey();
        if (string.IsNullOrEmpty(key)) key = "karambit";
        kraw.texture = Resources.Load<Texture2D>("Textures/Knives/preview_" + key);
        if (kraw.texture == null) kraw.texture = Resources.Load<Texture2D>("Textures/Knives/preview_karambit");
        kraw.color = Color.white;
        kraw.raycastTarget = false;
        knifeItemRt = knGo.GetComponent<RectTransform>();
        knifeItemRt.anchorMin = knifeItemRt.anchorMax = new Vector2(0.5f, 0.5f);
        knifeItemRt.pivot = new Vector2(0.5f, 0.5f);
        knifeItemRt.sizeDelta = new Vector2(136f, 85f);
        knifeItemRt.anchoredPosition = new Vector2(86f, 0f);

        var flGo = new GameObject("Flashlight", typeof(RectTransform), typeof(Image));
        flGo.transform.SetParent(orbitRt, false);
        var fimg = flGo.GetComponent<Image>();
        fimg.sprite = MenuIcons.Flashlight;
        fimg.color = new Color(0.95f, 0.93f, 0.86f, 0.97f);
        fimg.raycastTarget = false;
        flashItemRt = flGo.GetComponent<RectTransform>();
        flashItemRt.anchorMin = flashItemRt.anchorMax = new Vector2(0.5f, 0.5f);
        flashItemRt.pivot = new Vector2(0.5f, 0.5f);
        flashItemRt.sizeDelta = new Vector2(104f, 104f);
        flashItemRt.anchoredPosition = new Vector2(-86f, 0f);

        // подписи
        loadText = UiKit.Label(c, "ЗАГРУЗКА", 30, new Color(0.95f, 0.93f, 0.86f, 0.96f));
        loadText.fontStyle = FontStyle.Bold;
        UiKit.PlaceCenter(loadText.rectTransform, 0f, -296f, 700f, 40f);

        tipText = UiKit.Label(c, string.IsNullOrEmpty(tip) ? "Ночная смена · посёлок Вычегодский" : tip, 18, new Color(0.62f, 0.66f, 0.72f, 0.95f));
        UiKit.PlaceCenter(tipText.rectTransform, 0f, -336f, 1200f, 28f);

        // полоса прогресса
        var barBg = UiKit.MakeImage(c, "BarBg", new Color(1f, 1f, 1f, 0.10f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UiKit.PlaceCenter(barBg.rectTransform, 0f, -376f, 380f, 4f);
        barBg.raycastTarget = false;
        barFill = UiKit.MakeImage(barBg.transform, "BarFill", new Color(0.92f, 0.64f, 0.16f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        var brt = barFill.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f);
        brt.pivot = new Vector2(0f, 0.5f);
        brt.anchoredPosition = Vector2.zero;
        brt.sizeDelta = new Vector2(0f, 4f);
        barFill.raycastTarget = false;
    }

    IEnumerator Run(string sceneName, float hold)
    {
        Active = true;
        holdTime = Mathf.Max(0.5f, hold);

        // экран гаснет
        float t = 0f;
        const float fadeIn = 0.32f;
        while (t < fadeIn)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fadeIn));
            yield return null;
        }
        group.alpha = 1f;

        // держим загрузочный экран 3–5 секунд
        float wait = 0f;
        while (wait < holdTime)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        // грузим сцену, пока экран её накрывает
        SceneManager.LoadScene(sceneName);
        yield return null;
        yield return new WaitForSecondsRealtime(0.18f);

        // плавно растворяем чёрный экран — открывается меню, игра или катсцена
        t = 0f;
        const float fadeOut = 1.0f;
        while (t < fadeOut)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fadeOut));
            yield return null;
        }
        group.alpha = 0f;
        Active = false;
        if (canvasGo != null) Destroy(canvasGo);
        Destroy(gameObject);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;

        if (gearRt != null) gearRt.Rotate(0f, 0f, 26f * dt);
        if (gearBackRt != null) gearBackRt.Rotate(0f, 0f, -42f * dt);

        orbitAngle += 155f * dt;
        if (orbitRt != null) orbitRt.localRotation = Quaternion.Euler(0f, 0f, orbitAngle);
        if (knifeItemRt != null)
        {
            knifeItemRt.localRotation = Quaternion.Euler(0f, 0f, -orbitAngle);
            knifeItemRt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(elapsed * 3.4f));
        }
        if (flashItemRt != null)
        {
            flashItemRt.localRotation = Quaternion.Euler(0f, 0f, -orbitAngle + 14f);
            flashItemRt.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(elapsed * 3.4f + 2.1f));
        }

        if (loadText != null)
        {
            int dots = 1 + (int)(elapsed * 2.4f) % 3;
            loadText.text = "ЗАГРУЗКА" + new string('.', dots);
        }
        if (barFill != null)
        {
            float k = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, holdTime));
            barFill.rectTransform.sizeDelta = new Vector2(380f * (0.06f + 0.94f * k), 4f);
        }
    }
}
