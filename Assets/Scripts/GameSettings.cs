using UnityEngine;

// Настройки игры: хранятся в PlayerPrefs, применяются через ApplyAll() и сценой (LocationBootstrap.ApplySceneSettings).
// Version увеличивается при любом изменении — сцена замечает и применяет настройки на лету.
public static class GameSettings
{
    public static readonly string[] QualityNames = { "Низкое", "Среднее", "Высокое" };
    public static readonly int[] FpsOptions = { 0, 30, 60, 90, 120, 144, 240 };
    public static readonly string[] FpsOptionNames = { "Без лимита", "30", "60", "90", "120", "144", "240" };

    public static int Version { get; private set; } = 0;

    static float F(string k, float def, float min, float max) { return Mathf.Clamp(PlayerPrefs.GetFloat(k, def), min, max); }
    static void SF(string k, float v, float min, float max) { PlayerPrefs.SetFloat(k, Mathf.Clamp(v, min, max)); PlayerPrefs.Save(); Version++; }
    static bool B(string k, bool def) { return PlayerPrefs.GetInt(k, def ? 1 : 0) == 1; }
    static void SB(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); PlayerPrefs.Save(); Version++; }
    static int I(string k, int def, int min, int max) { return Mathf.Clamp(PlayerPrefs.GetInt(k, def), min, max); }
    static void SI(string k, int v, int min, int max) { PlayerPrefs.SetInt(k, Mathf.Clamp(v, min, max)); PlayerPrefs.Save(); Version++; }

    // === Графика (19) ===
    public static float Sensitivity { get => F("s_sens", 2.0f, 0.3f, 6f); set => SF("s_sens", value, 0.3f, 6f); }
    public static float Volume { get => F("s_vol", 0.9f, 0f, 1f); set => SF("s_vol", value, 0f, 1f); }
    public static float Fov { get => F("s_fov", 75f, 60f, 100f); set => SF("s_fov", value, 60f, 100f); }
    public static int Quality { get => I("s_quality", 1, 0, 2); set => SI("s_quality", value, 0, 2); }
    public static bool Fullscreen { get => B("s_full", false); set => SB("s_full", value); }
    public static bool Vsync { get => B("s_vsync", true); set => SB("s_vsync", value); }
    public static bool Shadows { get => B("s_shadows", true); set => SB("s_shadows", value); }
    public static int FpsLimitIndex { get => I("s_fpslimit", 0, 0, FpsOptions.Length - 1); set => SI("s_fpslimit", value, 0, FpsOptions.Length - 1); }
    public static int FpsLimit { get { return FpsOptions[FpsLimitIndex]; } }
    public static float RenderScale { get => F("s_renderscale", 1f, 0.5f, 1.25f); set => SF("s_renderscale", value, 0.5f, 1.25f); }
    public static float ShadowDistance { get => F("s_shadowdist", 50f, 10f, 120f); set => SF("s_shadowdist", value, 10f, 120f); }
    public static bool PostFx { get => B("s_postfx", true); set => SB("s_postfx", value); }
    public static float Bloom { get => F("s_bloom", 0.75f, 0f, 2f); set => SF("s_bloom", value, 0f, 2f); }
    public static float Vignette { get => F("s_vignette", 0.22f, 0f, 1f); set => SF("s_vignette", value, 0f, 1f); }
    public static float Contrast { get => F("s_contrast", 8f, -30f, 60f); set => SF("s_contrast", value, -30f, 60f); }
    public static float Saturation { get => F("s_saturation", -6f, -60f, 60f); set => SF("s_saturation", value, -60f, 60f); }
    public static float Exposure { get => F("s_exposure", 0.05f, -0.5f, 0.8f); set => SF("s_exposure", value, -0.5f, 0.8f); }
    public static float Grain { get => F("s_grain", 1f, 0f, 2.5f); set => SF("s_grain", value, 0f, 2.5f); }
    public static float ChromaticAberration { get => F("s_ca", 1f, 0f, 2.5f); set => SF("s_ca", value, 0f, 2.5f); }
    public static float LensDistortion { get => F("s_distort", 1f, 0f, 2.5f); set => SF("s_distort", value, 0f, 2.5f); }
    public static float BodyVignette { get => F("s_bodyvig", 1f, 0f, 1f); set => SF("s_bodyvig", value, 0f, 1f); }
    public static float VhsScanlines { get => F("s_vhsscan", 1f, 0f, 2f); set => SF("s_vhsscan", value, 0f, 2f); }
    public static float VhsVignette { get => F("s_vhsvig", 1f, 0f, 2f); set => SF("s_vhsvig", value, 0f, 2f); }

    // === Мир, погода, небо (10) ===
    public static bool SnowEnabled { get => B("s_snow", true); set => SB("s_snow", value); }
    public static float SnowIntensity { get => F("s_snowrate", 1f, 0f, 2f); set => SF("s_snowrate", value, 0f, 2f); }
    public static float SnowSize { get => F("s_snowsize", 1f, 0.4f, 2.5f); set => SF("s_snowsize", value, 0.4f, 2.5f); }
    public static float Wind { get => F("s_wind", 0.5f, -3f, 3f); set => SF("s_wind", value, -3f, 3f); }
    public static float SnowBrightness { get => F("s_snowbright", 1f, 0.4f, 1.6f); set => SF("s_snowbright", value, 0.4f, 1.6f); }
    public static bool FogEnabled { get => B("s_fog", true); set => SB("s_fog", value); }
    public static float FogDensity { get => F("s_fogdensity", 1f, 0f, 3f); set => SF("s_fogdensity", value, 0f, 3f); }
    public static float MoonBrightness { get => F("s_moonbright", 1f, 0f, 2.5f); set => SF("s_moonbright", value, 0f, 2.5f); }
    public static float TimeOfDay { get => F("s_timeofday", 0f, 0f, 24f); set => SF("s_timeofday", value, 0f, 24f); }
    public static float Stars { get => F("s_stars", 1f, 0f, 2.5f); set => SF("s_stars", value, 0f, 2.5f); }

    // === Звук (6) ===
    public static float VolFx { get => F("s_volfx", 1f, 0f, 1.5f); set => SF("s_volfx", value, 0f, 1.5f); }
    public static float VolSteps { get => F("s_volsteps", 1f, 0f, 1.5f); set => SF("s_volsteps", value, 0f, 1.5f); }
    public static float VolAmb { get => F("s_volamb", 1f, 0f, 1.5f); set => SF("s_volamb", value, 0f, 1.5f); }
    public static float VolVhs { get => F("s_volvhs", 1f, 0f, 1.5f); set => SF("s_volvhs", value, 0f, 1.5f); }
    public static float VolHeart { get => F("s_volheart", 1f, 0f, 1.5f); set => SF("s_volheart", value, 0f, 1.5f); }

    // === Игрок (6) ===
    public static float WalkSpeed { get => F("s_walk", 3.2f, 1.5f, 6f); set => SF("s_walk", value, 1.5f, 6f); }
    public static float RunSpeed { get => F("s_run", 5.4f, 3f, 10f); set => SF("s_run", value, 3f, 10f); }
    public static float FlashIntensity { get => F("s_flint", 5.6f, 1f, 12f); set => SF("s_flint", value, 1f, 12f); }
    public static float FlashRange { get => F("s_flrange", 26f, 8f, 40f); set => SF("s_flrange", value, 8f, 40f); }
    public static float FlashAngle { get => F("s_flangle", 52f, 25f, 85f); set => SF("s_flangle", value, 25f, 85f); }
    public static float HandSway { get => F("s_handsway", 1f, 0f, 2f); set => SF("s_handsway", value, 0f, 2f); }

    // === Геймплей (2) ===
    public static float InfectedChance { get => F("s_infchance", 0.22f, 0f, 1f); set => SF("s_infchance", value, 0f, 1f); }
    public static float DamageScale { get => F("s_damage", 1.25f, 0f, 2f); set => SF("s_damage", value, 0f, 2f); }

    // === Эффекты (4) ===
    // Мастер-отключение всех эффектов камеры (VHS, зерно, объектив, дисторсия, виньетки, постобработка) И размытия экрана.
    // Руки рисуются в отдельном handRT и НЕ размываются — при выключенном мастере изображение чистое.
    public static bool Effects { get => B("s_fxall", true); set => SB("s_fxall", value); }
    public static float MotionBlur { get => F("s_motionblur", 1f, 0f, 2f); set => SF("s_motionblur", value, 0f, 2f); }
    // Покачивание камеры как на нагрудной камере (bob при ходьбе/беге + наклон при поворотах). 0 = выкл.
    public static float CameraBob { get => F("s_combob", 1f, 0f, 2f); set => SF("s_combob", value, 0f, 2f); }

    // === Интерфейс (5) ===
    // Счётчик FPS по умолчанию ВКЛЮЧЁН (пользователь не видел его — теперь виден сразу, F3 в игре переключает).
    public static bool FpsShow { get => B("s_fpsshow2", true); set => SB("s_fpsshow2", value); }
    public static bool FpsDetailed { get => B("s_fpsdetail", false); set => SB("s_fpsdetail", value); }
    public static bool ShowHints { get => B("s_hints", true); set => SB("s_hints", value); }
    public static bool ShowCutscene { get => B("s_cutscene", true); set => SB("s_cutscene", value); }

    public static void ApplyAll()
    {
        AudioListener.volume = Volume;
        QualitySettings.vSyncCount = Vsync ? 1 : 0;
        int lvl = Mathf.Clamp(Quality, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        if (QualitySettings.GetQualityLevel() != lvl) QualitySettings.SetQualityLevel(lvl, true);
        QualitySettings.shadows = Shadows ? ShadowQuality.All : ShadowQuality.Disable;
        QualitySettings.shadowDistance = ShadowDistance;
        if (Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
        int lim = FpsLimit;
        Application.targetFrameRate = (Vsync || lim <= 0) ? -1 : lim;
    }
}
