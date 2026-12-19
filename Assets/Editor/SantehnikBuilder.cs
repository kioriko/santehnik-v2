using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Сборка проекта «Сантехник»: материалы из текстур, сцены, Build Settings, билд Windows.
public static class SantehnikBuilder
{
    static readonly string[] TexNames = {
        "snow_ground", "asphalt_snow", "panel_wall", "brick", "concrete",
        "metal_rust", "door", "roof", "bark", "fir", "window_lit", "window_dark", "paper",
        "pod_floor", "pod_ceiling", "apt_wall", "apt_wall2"
    };

    [MenuItem("Сантехник/Собрать всё")]
    public static void BuildAll()
    {
        AssetDatabase.Refresh();
        BuildMaterials();
        BuildModelMaterials();
        RemapModelMaterials();
        BuildSkybox();
        BuildSpecialMaterials();
        BuildScenes();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Location.unity", true)
        };
        PlayerSettings.productName = "Сантехник";
        PlayerSettings.companyName = "Santehnik";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/santehnik_avatar.png");
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        AssetDatabase.SaveAssets();
        Debug.Log("BUILD_ALL_DONE");
    }

    static void BuildSpecialMaterials()
    {
        // Чёрная пустота за дверями (URP Unlit)
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        if (unlit != null)
        {
            string bp = "Assets/Resources/Materials/void_black.mat";
            var bm = AssetDatabase.LoadAssetAtPath<Material>(bp);
            if (bm == null) { bm = new Material(unlit); AssetDatabase.CreateAsset(bm, bp); }
            bm.shader = unlit;
            bm.SetColor("_BaseColor", new Color(0f, 0f, 0f, 1f));
            if (bm.HasProperty("_Color")) bm.SetColor("_Color", Color.black);
            EditorUtility.SetDirty(bm);

            // Паутина: тонкие полупрозрачные нити
            string cp = "Assets/Resources/Materials/cobweb.mat";
            var cm = AssetDatabase.LoadAssetAtPath<Material>(cp);
            if (cm == null) { cm = new Material(unlit); AssetDatabase.CreateAsset(cm, cp); }
            cm.shader = unlit;
            cm.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.84f, 0.5f));
            if (cm.HasProperty("_Color")) cm.SetColor("_Color", new Color(0.78f, 0.8f, 0.84f, 0.5f));
            cm.SetFloat("_Surface", 1f);
            cm.SetFloat("_Blend", 0f);
            cm.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            cm.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            cm.SetInt("_ZWrite", 0);
            cm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            cm.SetOverrideTag("RenderType", "Transparent");
            cm.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(cm);
        }
        // Тепловизор с VHS
        var tsh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/ThermalVHS.shader");
        if (tsh != null)
        {
            string tp = "Assets/Resources/Materials/thermal_vhs.mat";
            var tm = AssetDatabase.LoadAssetAtPath<Material>(tp);
            if (tm == null) { tm = new Material(tsh); AssetDatabase.CreateAsset(tm, tp); }
            tm.shader = tsh;
            tm.SetFloat("_Palette", 0f);
            EditorUtility.SetDirty(tm);
            // Эффект нагрудной камеры с размытием движения
            var bsh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/BodycamBlur.shader");
            if (bsh != null)
            {
                string bp2 = "Assets/Resources/Materials/bodycam_blur.mat";
                var bm = AssetDatabase.LoadAssetAtPath<Material>(bp2);
                if (bm == null) { bm = new Material(bsh); AssetDatabase.CreateAsset(bm, bp2); }
                bm.shader = bsh;
                EditorUtility.SetDirty(bm);
            }
            else Debug.LogError("Нет шейдера BodycamBlur.shader");
        }
        else Debug.LogError("Нет шейдера ThermalVHS.shader");
        AssetDatabase.SaveAssets();
        Debug.Log("SPECIAL_MATERIALS_DONE");
    }

    static void BuildSkybox()
    {
        var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/NightSky.shader");
        if (sh == null) { Debug.LogError("Нет шейдера Assets/Shaders/NightSky.shader"); return; }
        string path = "Assets/Resources/Materials/night_sky.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = sh;
        mat.SetColor("_TopColor", new Color(0.004f, 0.008f, 0.026f, 1f));
        mat.SetColor("_HorizonColor", new Color(0.045f, 0.075f, 0.155f, 1f));
        mat.SetColor("_GlowColor", new Color(0.26f, 0.15f, 0.08f, 1f));
        mat.SetColor("_MoonColor", new Color(0.95f, 0.96f, 1.0f, 1f));
        Vector3 md = new Vector3(0.55f, 0.5f, -0.67f).normalized;
        mat.SetVector("_MoonDir", new Vector4(md.x, md.y, md.z, 0f));
        mat.SetFloat("_StarIntensity", 1.0f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
    }

    static void BuildMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Materials"))
            AssetDatabase.CreateFolder("Assets/Resources", "Materials");

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) { Debug.LogError("URP Lit shader не найден"); return; }

        foreach (var n in TexNames)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/" + n + ".png");
            if (tex == null) { Debug.LogError("Нет текстуры: " + n); continue; }

            string path = "Assets/Resources/Materials/" + n + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Metallic", 0f);

            if (n == "metal_rust") { mat.SetFloat("_Metallic", 0.35f); mat.SetFloat("_Smoothness", 0.3f); }
            if (n == "roof" || n == "door") { mat.SetFloat("_Metallic", 0.2f); mat.SetFloat("_Smoothness", 0.35f); }
            if (n == "window_dark") { mat.SetFloat("_Smoothness", 0.75f); mat.SetFloat("_Metallic", 0.4f); }
            if (n == "window_lit")
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.5f) * 1.4f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetFloat("_Smoothness", 0.5f);
            }
            if (n == "fir")
            {
                mat.SetFloat("_Cull", 0f); // двусторонняя, чтобы конусы были видны снаружи
            }
            EditorUtility.SetDirty(mat);
        }
        AssetDatabase.SaveAssets();
    }

    // --- материалы для новых 3D-моделей (Blender FBX): слот материала -> текстура/цвет ---
    static Material ModelMat(string slot, string tex, float metallic, float smooth, Color tint, bool transparent = false, Color? emission = null)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Debug.LogError("URP Lit shader не найден"); return null; }
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Materials"))
            AssetDatabase.CreateFolder("Assets/Resources", "Materials");
        string path = "Assets/Resources/Materials/Model_" + slot + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        Texture2D t = string.IsNullOrEmpty(tex) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/" + tex + ".png");
        if (t != null) mat.SetTexture("_BaseMap", t); else mat.SetTexture("_BaseMap", null);
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smooth);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
        if (transparent)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void BuildModelMaterials()
    {
        var c = Color.white;
        ModelMat("Ceramic", "ceramic_gloss", 0f, 0.85f, c);
        ModelMat("Steel", "metal_steel", 0.85f, 0.55f, c);
        ModelMat("Chrome", "metal_steel", 1f, 0.9f, new Color(0.95f, 0.97f, 1f));
        ModelMat("CastIron", "cast_iron", 0.55f, 0.35f, c);
        ModelMat("Brass", "brass", 0.9f, 0.6f, c);
        ModelMat("Rubber", "rubber", 0f, 0.15f, c);
        ModelMat("PlasticWhite", "plastic", 0f, 0.45f, new Color(0.95f, 0.95f, 0.93f));
        ModelMat("PlasticDark", "plastic", 0f, 0.45f, new Color(0.16f, 0.16f, 0.18f));
        ModelMat("ValveRed", "plastic", 0.1f, 0.4f, new Color(0.62f, 0.10f, 0.08f));
        ModelMat("Water", "", 0f, 0.9f, new Color(0.2f, 0.28f, 0.3f));
        ModelMat("DialFace", "gauge_dial", 0f, 0.3f, c);
        ModelMat("Wood", "wood_oak", 0f, 0.45f, c);
        ModelMat("WoodLight", "wood_oak", 0f, 0.45f, new Color(1f, 0.96f, 0.88f));
        ModelMat("WoodDark", "wood_dark", 0f, 0.5f, c);
        ModelMat("FabricBeige", "fabric_weave", 0f, 0.08f, new Color(0.62f, 0.55f, 0.44f));
        ModelMat("FabricBlue", "fabric_weave", 0f, 0.08f, new Color(0.24f, 0.32f, 0.44f));
        ModelMat("FabricGrey", "fabric_weave", 0f, 0.08f, new Color(0.34f, 0.35f, 0.37f));
        ModelMat("Mattress", "fabric_weave", 0f, 0.1f, new Color(0.85f, 0.83f, 0.78f));
        ModelMat("ScreenBlack", "", 0.2f, 0.85f, new Color(0.03f, 0.03f, 0.035f));
        ModelMat("CarpetRed", "carpet", 0f, 0.05f, c);
        ModelMat("CarpetGold", "carpet", 0f, 0.05f, new Color(0.95f, 0.9f, 0.8f));
        ModelMat("Concrete", "concrete", 0f, 0.15f, c);
        var fir = ModelMat("FirGreen", "fir", 0f, 0.08f, new Color(0.85f, 1f, 0.85f));
        if (fir != null) { fir.SetFloat("_Cull", 0f); EditorUtility.SetDirty(fir); }
        var fir2 = ModelMat("FirGreen2", "fir", 0f, 0.08f, new Color(0.95f, 1.08f, 0.95f));
        if (fir2 != null) { fir2.SetFloat("_Cull", 0f); EditorUtility.SetDirty(fir2); }
        ModelMat("Trunk", "bark", 0f, 0.15f, c);
        ModelMat("Snow", "snow_ground", 0f, 0.25f, c);
        ModelMat("Ice", "ice", 0f, 0.35f, c);
        ModelMat("BinGreen", "metal_steel", 0.5f, 0.4f, new Color(0.22f, 0.36f, 0.24f));
        ModelMat("SignRed", "plastic", 0.1f, 0.4f, new Color(0.65f, 0.1f, 0.08f));
        ModelMat("SignWhite", "plastic", 0f, 0.4f, new Color(0.95f, 0.95f, 0.93f));
        ModelMat("Brick", "brick", 0f, 0.12f, c);
        ModelMat("CarPaintBlue", "car_paint", 0.45f, 0.75f, c);
        // стекло и светящиеся (эмиссия)
        ModelMat("Glass", "ice", 0f, 0.85f, new Color(0.7f, 0.85f, 0.95f, 0.35f), true);
        ModelMat("GlassLit", "", 0f, 0.5f, new Color(1f, 0.85f, 0.55f), false, new Color(1f, 0.72f, 0.38f) * 1.6f);
        ModelMat("LampWarm", "", 0f, 0.3f, new Color(1f, 0.85f, 0.6f), false, new Color(1f, 0.82f, 0.55f) * 3.0f);
        ModelMat("Headlight", "", 0f, 0.1f, new Color(1f, 0.95f, 0.8f), false, new Color(1f, 0.92f, 0.7f) * 4.0f);
        ModelMat("Taillight", "", 0f, 0.15f, new Color(0.8f, 0.1f, 0.06f), false, new Color(1f, 0.1f, 0.05f) * 2.5f);
        AssetDatabase.SaveAssets();
        Debug.Log("MODEL_MATERIALS_DONE");
    }

    static readonly string[] ModelSlots = {
        "Ceramic","Steel","Chrome","CastIron","Brass","Rubber","PlasticWhite","PlasticDark","ValveRed","Water","DialFace",
        "Wood","WoodLight","WoodDark","FabricBeige","FabricBlue","FabricGrey","Mattress","ScreenBlack","CarpetRed","CarpetGold",
        "Concrete","FirGreen","FirGreen2","Trunk","Snow","Ice","BinGreen","SignRed","SignWhite","Brick","CarPaintBlue",
        "Glass","GlassLit","LampWarm","Headlight","Taillight"
    };

    // Назначаем FBX-моделям (Assets/Models/...) наши материалы по именам слотов
    static void RemapModelMaterials()
    {
        string[] folders = { "Assets/Resources/Models/Santehnika", "Assets/Resources/Models/Mebel", "Assets/Resources/Models/Dvor" };
        int remapped = 0, added = 0;
        foreach (var folder in folders)
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;
                var existing = mi.GetExternalObjectMap();
                bool changed = false;
                foreach (var slot in ModelSlots)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/Model_" + slot + ".mat");
                    if (mat == null) continue;
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                    bool has = false;
                    foreach (var kv in existing)
                        if (kv.Key.type == typeof(Material) && kv.Key.name == slot) { has = true; break; }
                    if (has) continue;
                    try { mi.AddRemap(id, mat); changed = true; added++; } catch { }
                }
                if (changed) { mi.SaveAndReimport(); remapped++; }
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("MODEL_REMAP_DONE models=" + remapped + " slots=" + added);
    }

    static void BuildScenes()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        // MainMenu
        var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var mgo = new GameObject("MainMenu");
        mgo.AddComponent<MainMenu>();
        EditorSceneManager.SaveScene(menu, "Assets/Scenes/MainMenu.unity");

        // Location
        var loc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lgo = new GameObject("Location");
        lgo.AddComponent<LocationBootstrap>();
        EditorSceneManager.SaveScene(loc, "Assets/Scenes/Location.unity");

        AssetDatabase.SaveAssets();
        Debug.Log("SCENES_DONE");
    }

    public static void BuildWindows()
    {
        BuildAll();
        var scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Location.unity" };
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Build/Santehnik.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("BUILD_RESULT=" + report.summary.result + " errors=" + report.summary.totalErrors);
    }
}
