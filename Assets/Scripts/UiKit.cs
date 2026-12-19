using System;
using UnityEngine;
using UnityEngine.UI;

// Набор хелперов для сборки UI из кода (uGUI).
public static class UiKit
{
    delegate void SliderRowAdder(string label, float min, float max, Func<float> get, Action<float> set, Func<float, string> fmt = null, float step = 0f);

    static Font _font;
    public static Font Font
    {
        get
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }
    }

    public static GameObject MakeCanvas(string name, int sortOrder)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sortOrder;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        return go;
    }

    public static void EnsureEventSystem()
    {
        var es = UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            es = go.GetComponent<UnityEngine.EventSystems.EventSystem>();
        }
        var mod = es != null ? es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() : null;
        if (mod != null)
        {
            // В Run-режиме компонент добавляется уже после OnEnable, поэтому голый модуль
            // остаётся без действий вообще (колесо мыши не скроллит список). Ставим действия явно.
            if (mod.actionsAsset == null) mod.AssignDefaultActions();
        }
    }

    public static Image MakeImage(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    public static Image FullScreen(Transform parent, string name, Color color)
    {
        return MakeImage(parent, name, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }

    public static Text Label(Transform parent, string text, int size, Color color,
        TextAnchor align = TextAnchor.MiddleCenter)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public static void PlaceTopLeft(RectTransform rt, float x, float yFromTop, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -yFromTop);
        rt.sizeDelta = new Vector2(w, h);
    }

    public static void PlaceCenter(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    public static Button MakeButton(Transform parent, string text, int fontSize, Action onClick)
    {
        var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.16f, 0.18f, 0.22f, 0.96f);
        var b = go.GetComponent<Button>();
        b.targetGraphic = img;
        var c = b.colors;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(1f, 0.78f, 0.52f);
        c.pressedColor = new Color(0.8f, 0.58f, 0.35f);
        c.selectedColor = new Color(0.85f, 0.85f, 0.85f);
        c.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f);
        c.colorMultiplier = 1f;
        c.fadeDuration = 0.08f;
        b.colors = c;
        var lbl = Label(go.transform, text, fontSize, Color.white);
        lbl.name = "Text";
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    public static void SetButtonText(Button b, string text)
    {
        if (b == null) return;
        var t = b.GetComponentInChildren<Text>();
        if (t != null) t.text = text;
    }

    public static Slider BuildSlider(Transform parent, float x, float yTop, float w, float h,
        float min, float max, float value, Action<float> onChange)
    {
        var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        PlaceTopLeft(rt, x, yTop, w, h);
        var slider = go.GetComponent<Slider>();

        MakeImage(go.transform, "Background", new Color(0.18f, 0.20f, 0.24f, 1f),
            new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        var far = fillArea.GetComponent<RectTransform>();
        far.anchorMin = new Vector2(0f, 0.3f); far.anchorMax = new Vector2(1f, 0.7f);
        far.offsetMin = Vector2.zero; far.offsetMax = Vector2.zero;
        var fill = MakeImage(fillArea.transform, "Fill", new Color(0.78f, 0.5f, 0.22f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        var har = handleArea.GetComponent<RectTransform>();
        har.anchorMin = Vector2.zero; har.anchorMax = Vector2.one;
        har.offsetMin = Vector2.zero; har.offsetMax = Vector2.zero;
        var handle = MakeImage(handleArea.transform, "Handle", new Color(0.95f, 0.9f, 0.8f, 1f),
            new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        handle.rectTransform.sizeDelta = new Vector2(16f, 0f);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
        return slider;
    }

    // Панель настроек: возвращает GameObject (скрытый по умолчанию).
    // Прокручиваемый список разделов: графика, мир/погода/небо, звук, игрок, геймплей, интерфейс.
    public static GameObject BuildSettingsPanel(Transform parent, Action onBack, bool cs2 = false)
    {
        var panelGo = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(parent, false);
        var rt = panelGo.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1040f, 820f);
        rt.anchoredPosition = Vector2.zero;
        panelGo.GetComponent<Image>().color = cs2 ? new Color(0.055f, 0.065f, 0.083f, 0.985f) : new Color(0.07f, 0.08f, 0.10f, 0.98f);

        if (cs2)
        {
            var acc = MakeImage(panelGo.transform, "Accent", new Color(0.914f, 0.631f, 0.106f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            acc.rectTransform.offsetMin = new Vector2(0f, -3f);
            acc.rectTransform.offsetMax = new Vector2(0f, 0f);
            acc.raycastTarget = false;
        }

        var title = Label(panelGo.transform, "НАСТРОЙКИ", 42, new Color(0.93f, 0.89f, 0.8f));
        if (cs2)
        {
            title.alignment = TextAnchor.MiddleLeft;
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.95f, 0.96f, 0.97f, 1f);
            PlaceTopLeft(title.rectTransform, 30f, 16f, 980f, 52f);
        }
        else
        {
            PlaceTopLeft(title.rectTransform, 0f, 14f, 1040f, 52f);
        }

        // область прокрутки со списком параметров
        var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(panelGo.transform, false);
        var srt = scrollGo.GetComponent<RectTransform>();
        PlaceTopLeft(srt, 24f, 78f, 992f, 664f);

        // прозрачная зона на весь viewport: ловит колесо мыши и перетаскивание в любом месте списка
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport.transform.SetParent(scrollGo.transform, false);
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
        var vpImg = viewport.GetComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);
        vpImg.raycastTarget = true;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        var crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
        crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(0f, 100f);
        var sr = scrollGo.GetComponent<ScrollRect>();
        sr.viewport = vrt; sr.content = crt;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 52f;
        sr.inertia = true;
        sr.decelerationRate = 0.1f;

        // вертикальная полоса прокрутки с ползунком (рабочая, можно тягать мышью)
        var sbGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        sbGo.transform.SetParent(scrollGo.transform, false);
        var sbrt = sbGo.GetComponent<RectTransform>();
        sbrt.anchorMin = new Vector2(1f, 0f); sbrt.anchorMax = new Vector2(1f, 1f);
        sbrt.pivot = new Vector2(1f, 0.5f);
        sbrt.offsetMin = new Vector2(-11f, 2f); sbrt.offsetMax = new Vector2(-3f, -2f);
        var sbImg = sbGo.GetComponent<Image>();
        sbImg.color = new Color(1f, 1f, 1f, 0.08f);
        sbImg.raycastTarget = true;
        var slideArea = new GameObject("Sliding Area", typeof(RectTransform));
        slideArea.transform.SetParent(sbGo.transform, false);
        var sart = slideArea.GetComponent<RectTransform>();
        sart.anchorMin = Vector2.zero; sart.anchorMax = Vector2.one; sart.offsetMin = Vector2.zero; sart.offsetMax = Vector2.zero;
        var handle = MakeImage(slideArea.transform, "Handle", new Color(0.914f, 0.631f, 0.106f, 0.9f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        handle.raycastTarget = true;
        var sb = sbGo.GetComponent<Scrollbar>();
        sb.handleRect = handle.rectTransform;
        sb.targetGraphic = handle;
        sb.direction = Scrollbar.Direction.BottomToTop;
        sr.verticalScrollbar = sb;
        sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        float y = 6f;
        const float ROW_H = 44f;

        Action<string> section = (text) =>
        {
            y += 8f;
            var s = Label(content.transform, text, 25, new Color(1f, 0.72f, 0.36f), TextAnchor.MiddleLeft);
            PlaceTopLeft(s.rectTransform, 16f, y, 900f, 36f);
            s.fontStyle = FontStyle.Bold;
            var line = MakeImage(content.transform, "Line", new Color(0.85f, 0.6f, 0.32f, 0.45f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            line.rectTransform.pivot = new Vector2(0f, 1f);
            line.rectTransform.anchoredPosition = new Vector2(16f, -(y + 38f));
            line.rectTransform.sizeDelta = new Vector2(940f, 1.5f);
            line.raycastTarget = false;
            y += 46f;
        };
        Action finishRow = () => { y += ROW_H; crt.sizeDelta = new Vector2(0f, y + 14f); };

        SliderRowAdder slider =
            (label, min, max, get, set, fmt, step) =>
            {
                var l = Label(content.transform, label, 22, new Color(0.9f, 0.9f, 0.88f), TextAnchor.MiddleLeft);
                PlaceTopLeft(l.rectTransform, 30f, y, 370f, ROW_H);
                float val = get();
                string txt = fmt != null ? fmt(val) : val.ToString("0.00");
                Text vt = Label(content.transform, txt, 20, new Color(0.86f, 0.78f, 0.58f), TextAnchor.MiddleLeft);
                PlaceTopLeft(vt.rectTransform, 812f, y, 150f, ROW_H);
                BuildSlider(content.transform, 404f, y + 11f, 388f, 24f, min, max, val, v =>
                {
                    if (step > 0f) v = Mathf.Round(v / step) * step;
                    set(v);
                    vt.text = fmt != null ? fmt(v) : v.ToString("0.00");
                    GameSettings.ApplyAll();
                });
                finishRow();
            };

        Action<string, Func<bool>, Action<bool>> toggle = (label, get, set) =>
            {
                var l = Label(content.transform, label, 22, new Color(0.9f, 0.9f, 0.88f), TextAnchor.MiddleLeft);
                PlaceTopLeft(l.rectTransform, 30f, y, 620f, ROW_H);
                bool cur = get();
                Button b = MakeButton(content.transform, cur ? "ВКЛ" : "ВЫКЛ", 21, null);
                PlaceTopLeft((RectTransform)b.GetComponent<RectTransform>(), 790f, y + 3f, 170f, 38f);
                var bimg = b.GetComponent<Image>();
                bimg.color = cur ? new Color(0.2f, 0.36f, 0.22f, 0.96f) : new Color(0.16f, 0.18f, 0.22f, 0.96f);
                b.onClick.AddListener(() =>
                {
                    cur = !cur;
                    set(cur);
                    SetButtonText(b, cur ? "ВКЛ" : "ВЫКЛ");
                    bimg.color = cur ? new Color(0.2f, 0.36f, 0.22f, 0.96f) : new Color(0.16f, 0.18f, 0.22f, 0.96f);
                    GameSettings.ApplyAll();
                });
                finishRow();
            };

        Action<string, string[], Func<int>, Action<int>> choice = (label, opts, get, set) =>
            {
                var l = Label(content.transform, label, 22, new Color(0.9f, 0.9f, 0.88f), TextAnchor.MiddleLeft);
                PlaceTopLeft(l.rectTransform, 30f, y, 560f, ROW_H);
                int idx = Mathf.Clamp(get(), 0, opts.Length - 1);
                Button b = MakeButton(content.transform, opts[idx], 21, null);
                PlaceTopLeft((RectTransform)b.GetComponent<RectTransform>(), 712f, y + 3f, 250f, 38f);
                b.onClick.AddListener(() =>
                {
                    idx = (idx + 1) % opts.Length;
                    set(idx);
                    SetButtonText(b, opts[idx]);
                    GameSettings.ApplyAll();
                });
                finishRow();
            };

        // ---------------- ГРАФИКА ----------------
        section("ГРАФИКА И РЕНДЕР");
        toggle("Все эффекты камеры (VHS, объектив, зерно, постобработка)", () => GameSettings.Effects, v => GameSettings.Effects = v);
        slider("Размытие экрана при движении", 0f, 2f, () => GameSettings.MotionBlur, v => GameSettings.MotionBlur = v, v => "×" + v.ToString("0.0"));
        slider("Покачивание камеры (bodycam)", 0f, 2f, () => GameSettings.CameraBob, v => GameSettings.CameraBob = v, v => "×" + v.ToString("0.0"));
        choice("Качество графики", GameSettings.QualityNames, () => GameSettings.Quality, v => GameSettings.Quality = v);
        toggle("Полный экран", () => GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
        toggle("Вертикальная синхронизация (VSync)", () => GameSettings.Vsync, v => GameSettings.Vsync = v);
        choice("Лимит FPS", GameSettings.FpsOptionNames, () => GameSettings.FpsLimitIndex, v => GameSettings.FpsLimitIndex = v);
        slider("Масштаб разрешения", 50f, 125f, () => GameSettings.RenderScale * 100f, v => GameSettings.RenderScale = v / 100f, v => v.ToString("0") + "%", 1f);
        toggle("Тени", () => GameSettings.Shadows, v => GameSettings.Shadows = v);
        slider("Дальность теней", 10f, 120f, () => GameSettings.ShadowDistance, v => GameSettings.ShadowDistance = v, v => v.ToString("0") + " м", 1f);
        slider("Поле зрения (FOV)", 60f, 100f, () => GameSettings.Fov, v => GameSettings.Fov = v, v => v.ToString("0") + "°", 1f);
        toggle("Постобработка (Bloom / цвет)", () => GameSettings.PostFx, v => GameSettings.PostFx = v);
        slider("Свечение (Bloom)", 0f, 2f, () => GameSettings.Bloom, v => GameSettings.Bloom = v, v => v.ToString("0.00"));
        slider("Виньетка постобработки", 0f, 1f, () => GameSettings.Vignette, v => GameSettings.Vignette = v, v => v.ToString("0.00"));
        slider("Контраст", -30f, 60f, () => GameSettings.Contrast, v => GameSettings.Contrast = v, v => v.ToString("0"));
        slider("Насыщенность", -60f, 60f, () => GameSettings.Saturation, v => GameSettings.Saturation = v, v => v.ToString("0"));
        slider("Экспозиция", -0.5f, 0.8f, () => GameSettings.Exposure, v => GameSettings.Exposure = v, v => v.ToString("0.00"));
        slider("Зерно камеры", 0f, 2.5f, () => GameSettings.Grain, v => GameSettings.Grain = v, v => v.ToString("0.00"));
        slider("Хроматическая аберрация", 0f, 2.5f, () => GameSettings.ChromaticAberration, v => GameSettings.ChromaticAberration = v, v => v.ToString("0.00"));
        slider("Дисторсия объектива", 0f, 2.5f, () => GameSettings.LensDistortion, v => GameSettings.LensDistortion = v, v => v.ToString("0.00"));
        slider("Виньетка объектива", 0f, 1f, () => GameSettings.BodyVignette, v => GameSettings.BodyVignette = v, v => v.ToString("0.00"));
        slider("Скан-линии VHS", 0f, 2f, () => GameSettings.VhsScanlines, v => GameSettings.VhsScanlines = v, v => v.ToString("0.00"));
        slider("Виньетка VHS", 0f, 2f, () => GameSettings.VhsVignette, v => GameSettings.VhsVignette = v, v => v.ToString("0.00"));

        // ---------------- МИР ----------------
        section("МИР, ПОГОДА, НЕБО");
        toggle("Снегопад", () => GameSettings.SnowEnabled, v => GameSettings.SnowEnabled = v);
        slider("Интенсивность снега", 0f, 2f, () => GameSettings.SnowIntensity, v => GameSettings.SnowIntensity = v, v => "×" + v.ToString("0.0"));
        slider("Размер снежинок", 0.4f, 2.5f, () => GameSettings.SnowSize, v => GameSettings.SnowSize = v, v => "×" + v.ToString("0.0"));
        slider("Ветер", -3f, 3f, () => GameSettings.Wind, v => GameSettings.Wind = v, v => v.ToString("0.0"));
        slider("Яркость снега", 0.4f, 1.6f, () => GameSettings.SnowBrightness, v => GameSettings.SnowBrightness = v, v => "×" + v.ToString("0.0"));
        toggle("Туман", () => GameSettings.FogEnabled, v => GameSettings.FogEnabled = v);
        slider("Плотность тумана", 0f, 3f, () => GameSettings.FogDensity, v => GameSettings.FogDensity = v, v => "×" + v.ToString("0.0"));
        slider("Яркость луны", 0f, 2.5f, () => GameSettings.MoonBrightness, v => GameSettings.MoonBrightness = v, v => "×" + v.ToString("0.0"));
        slider("Время суток (час)", 0f, 24f, () => GameSettings.TimeOfDay, v => GameSettings.TimeOfDay = v, v => { int hh = Mathf.FloorToInt(v) % 24; int mm = Mathf.RoundToInt((v - Mathf.Floor(v)) * 60f); if (mm >= 60) { mm = 0; hh = (hh + 1) % 24; } return hh.ToString("00") + ":" + mm.ToString("00"); }, 0.5f);
        slider("Яркость звёзд", 0f, 2.5f, () => GameSettings.Stars, v => GameSettings.Stars = v, v => "×" + v.ToString("0.0"));

        // ---------------- ЗВУК ----------------
        section("ЗВУК");
        slider("Общая громкость", 0f, 1f, () => GameSettings.Volume, v => GameSettings.Volume = v, v => Mathf.RoundToInt(v * 100f) + "%");
        slider("Громкость эффектов", 0f, 1.5f, () => GameSettings.VolFx, v => GameSettings.VolFx = v, v => "×" + v.ToString("0.0"));
        slider("Громкость шагов", 0f, 1.5f, () => GameSettings.VolSteps, v => GameSettings.VolSteps = v, v => "×" + v.ToString("0.0"));
        slider("Громкость окружения", 0f, 1.5f, () => GameSettings.VolAmb, v => GameSettings.VolAmb = v, v => "×" + v.ToString("0.0"));
        slider("Громкость VHS-плёнки", 0f, 1.5f, () => GameSettings.VolVhs, v => GameSettings.VolVhs = v, v => "×" + v.ToString("0.0"));
        slider("Громкость сердцебиения", 0f, 1.5f, () => GameSettings.VolHeart, v => GameSettings.VolHeart = v, v => "×" + v.ToString("0.0"));

        // ---------------- ИГРОК ----------------
        section("ИГРОК");
        slider("Чувствительность мыши", 0.3f, 6f, () => GameSettings.Sensitivity, v => GameSettings.Sensitivity = v, v => v.ToString("0.0"));
        slider("Скорость ходьбы", 1.5f, 6f, () => GameSettings.WalkSpeed, v => GameSettings.WalkSpeed = v, v => v.ToString("0.0"));
        slider("Скорость бега", 3f, 10f, () => GameSettings.RunSpeed, v => GameSettings.RunSpeed = v, v => v.ToString("0.0"));
        slider("Яркость фонаря", 1f, 12f, () => GameSettings.FlashIntensity, v => GameSettings.FlashIntensity = v, v => v.ToString("0.0"));
        slider("Дальность фонаря", 8f, 40f, () => GameSettings.FlashRange, v => GameSettings.FlashRange = v, v => v.ToString("0") + " м");
        slider("Угол фонаря", 25f, 85f, () => GameSettings.FlashAngle, v => GameSettings.FlashAngle = v, v => v.ToString("0") + "°");
        slider("Покачивание рук", 0f, 2f, () => GameSettings.HandSway, v => GameSettings.HandSway = v, v => "×" + v.ToString("0.0"));

        // ---------------- ГЕЙМПЛЕЙ ----------------
        section("ГЕЙМПЛЕЙ");
        slider("Шанс заражённых жильцов", 0f, 100f, () => GameSettings.InfectedChance * 100f, v => GameSettings.InfectedChance = v / 100f, v => v.ToString("0") + "%", 1f);
        slider("Урон от заражённых", 0f, 2f, () => GameSettings.DamageScale, v => GameSettings.DamageScale = v, v => "×" + v.ToString("0.0"));

        // ---------------- ИНТЕРФЕЙС ----------------
        section("ИНТЕРФЕЙС");
        toggle("Счётчик FPS", () => GameSettings.FpsShow, v => GameSettings.FpsShow = v);
        toggle("Подробный счётчик FPS (мс, среднее, мин.)", () => GameSettings.FpsDetailed, v => GameSettings.FpsDetailed = v);
        toggle("Подсказки внизу экрана", () => GameSettings.ShowHints, v => GameSettings.ShowHints = v);
        toggle("Катсцена при новой игре", () => GameSettings.ShowCutscene, v => GameSettings.ShowCutscene = v);

        // Назад
        Button back = MakeButton(panelGo.transform, "НАЗАД", 26, onBack);
        PlaceCenter((RectTransform)back.GetComponent<RectTransform>(), 0f, -360f, 300f, 54f);
        if (cs2)
        {
            back.GetComponent<Image>().color = new Color(0.914f, 0.631f, 0.106f, 1f);
            var bt = back.GetComponentInChildren<Text>();
            if (bt != null) { bt.color = new Color(0.07f, 0.055f, 0.02f, 1f); bt.fontStyle = FontStyle.Bold; }
        }

        panelGo.SetActive(false);
        return panelGo;
    }
}
