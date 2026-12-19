using System.Collections.Generic;
using UnityEngine;

// Ножи из Blender: Assets/Resources/Models/Knives/*.fbx + текстуры Assets/Resources/Textures/Knives/*.png.
// Скины (20 шт.) задаёт SkinCatalog: для каждого скина — своя палитра материалов по под-мешам FBX.
// Радужные скины переливаются всеми цветами: Tick(time) каждый кадр сдвигает оттенок материалов.
public static class KnifeModels
{
    public static readonly string[] Keys = { "karambit", "butterfly", "m9", "hunter" };
    public static readonly string[] HotbarLabels = { "КЕРАМБИТ", "БАБОЧКА", "M9", "ОХОТНИЧИЙ" };

    static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();
    static readonly List<Material> rainbowMats = new List<Material>();
    static readonly List<float> rainbowPhase = new List<float>();

    public static int KnifeIndex(string knifeKey)
    {
        if (!string.IsNullOrEmpty(knifeKey) && knifeKey.IndexOf(':') >= 0)
        {
            // id скина вида "karambit:ultraviolet" -> имя ножа "karambit"
            knifeKey = knifeKey.Substring(0, knifeKey.IndexOf(':'));
        }
        return System.Array.IndexOf(Keys, knifeKey);
    }

    public static string HotbarLabel(string knifeKey)
    {
        int i = KnifeIndex(knifeKey);
        return i >= 0 ? HotbarLabels[i] : HotbarLabels[0];
    }

    // Выбранный скин, но только если он есть в коллекции (получен из кейса).
    // Если выбранный не получен — первый полученный. Если скинов нет совсем — null.
    public static SkinCatalog.Skin CurrentSkin()
    {
        string sel = GameState.SelectedKnife;
        if (!string.IsNullOrEmpty(sel) && Account.Owns(sel))
        {
            var s = SkinCatalog.Find(sel);
            if (s != null) return s;
        }
        for (int i = 0; i < SkinCatalog.Skins.Length; i++)
        {
            if (Account.Owns(SkinCatalog.Skins[i].id))
            {
                GameState.SelectedKnife = SkinCatalog.Skins[i].id;
                return SkinCatalog.Skins[i];
            }
        }
        return null;
    }

    public static string CurrentSkinId()
    {
        var s = CurrentSkin();
        return s != null ? s.id : "";
    }

    // Совместимость: прежнее название для выбранного скина (возвращает id скина).
    public static string CurrentKey()
    {
        return CurrentSkinId();
    }

    // --- рецепты материалов скинов ---
    struct SlotSpec { public string tex; public Color tint; public bool rb; public float phase; }
    static SlotSpec S(string tex, float r, float g, float b) { return new SlotSpec { tex = tex, tint = new Color(r, g, b, 1f) }; }
    static SlotSpec R(string tex, float phase) { return new SlotSpec { tex = tex, tint = Color.white, rb = true, phase = phase }; }

    static SlotSpec[] Recipe(SkinCatalog.Skin skin)
    {
        switch (skin.knife + ":" + skin.index)
        {
            // --- керамбит (4 под-меша: клинок, рукоять, кольцо, сталь) ---
            case "karambit:ultraviolet": return new[] { S("knife_purple", 1f, 1f, 1f), S("knife_leather", 1f, 1f, 1f), S("knife_ring", 1f, 1f, 1f), S("steel_dark", 1f, 1f, 1f) };
            case "karambit:nightstorm": return new[] { S("knife_steel", 0.45f, 0.65f, 1.20f), S("knife_g10", 0.42f, 0.60f, 1.10f), S("knife_ring", 0.50f, 0.75f, 1.20f), S("steel_dark", 0.55f, 0.70f, 1.10f) };
            case "karambit:crimson": return new[] { S("knife_damascus", 1.20f, 0.42f, 0.32f), S("knife_leather", 0.95f, 0.32f, 0.28f), S("knife_ring", 1.15f, 0.38f, 0.34f), S("steel_dark", 0.85f, 0.30f, 0.28f) };
            case "karambit:toxic": return new[] { S("knife_steel", 0.45f, 1.10f, 0.40f), S("knife_leather", 0.42f, 0.90f, 0.38f), S("knife_ring", 0.50f, 1.05f, 0.45f), S("steel_dark", 0.42f, 0.85f, 0.36f) };
            case "karambit:rainbow": return new[] { R("knife_purple", 0f), R("knife_leather", 0.22f), R("knife_ring", 0.45f), R("steel_dark", 0.70f) };

            // --- нож-бабочка (клинок, накладка, кольцо, пины) ---
            case "butterfly:carbon": return new[] { S("knife_black", 1f, 1f, 1f), S("knife_g10", 1f, 1f, 1f), S("knife_ring", 1f, 1f, 1f), S("steel_dark", 1f, 1f, 1f) };
            case "butterfly:ocean": return new[] { S("knife_steel", 0.35f, 0.75f, 1.15f), S("knife_g10", 0.30f, 0.65f, 1.05f), S("knife_ring", 0.40f, 0.80f, 1.15f), S("steel_dark", 0.30f, 0.65f, 1.05f) };
            case "butterfly:poison": return new[] { S("knife_damascus", 0.85f, 1.05f, 0.35f), S("knife_g10_tan", 0.75f, 1.00f, 0.30f), S("knife_ring", 0.85f, 1.05f, 0.40f), S("steel_dark", 0.65f, 0.85f, 0.30f) };
            case "butterfly:violet": return new[] { S("knife_purple", 0.95f, 0.85f, 1.15f), S("knife_g10", 0.70f, 0.55f, 1.05f), S("knife_ring", 0.85f, 0.70f, 1.15f), S("steel_dark", 0.65f, 0.52f, 0.95f) };
            case "butterfly:rainbow": return new[] { R("knife_black", 0f), R("knife_g10", 0.22f), R("knife_ring", 0.45f), R("steel_dark", 0.70f) };

            // --- штык-нож M9 (клинок, рукоять-кольцо, накладка) ---
            case "m9:bluesteel": return new[] { S("steel_dark", 1f, 1f, 1f), S("knife_ring", 1f, 1f, 1f), S("knife_rocks", 1f, 1f, 1f) };
            case "m9:fire": return new[] { S("knife_steel", 1.15f, 0.60f, 0.30f), S("knife_ring", 1.10f, 0.55f, 0.28f), S("knife_rocks", 1.00f, 0.50f, 0.25f) };
            case "m9:ghost": return new[] { S("knife_steel", 0.85f, 0.90f, 0.95f), S("knife_ring", 0.85f, 0.90f, 0.95f), S("knife_rocks", 0.80f, 0.85f, 0.90f) };
            case "m9:emerald": return new[] { S("knife_steel", 0.22f, 0.82f, 0.50f), S("knife_ring", 0.25f, 0.85f, 0.55f), S("knife_rocks", 0.22f, 0.80f, 0.50f) };
            case "m9:rainbow": return new[] { R("steel_dark", 0f), R("knife_ring", 0.30f), R("knife_rocks", 0.60f) };

            // --- охотничий нож (клинок, гарда, рукоять, кольцо) ---
            case "hunter:damascus": return new[] { S("knife_damascus", 1f, 1f, 1f), S("brass", 1f, 1f, 1f), S("knife_wood", 1f, 1f, 1f), S("knife_ring", 1f, 1f, 1f) };
            case "hunter:crimsonweb": return new[] { S("knife_damascus", 1.15f, 0.45f, 0.38f), S("brass", 0.95f, 0.42f, 0.36f), S("knife_wood", 0.85f, 0.30f, 0.28f), S("knife_ring", 1.10f, 0.42f, 0.36f) };
            case "hunter:autumn": return new[] { S("knife_damascus", 1.10f, 0.90f, 0.55f), S("brass", 1.05f, 0.85f, 0.45f), S("knife_wood", 1.10f, 0.80f, 0.45f), S("knife_ring", 1.00f, 0.85f, 0.40f) };
            case "hunter:blizzard": return new[] { S("knife_damascus", 0.70f, 0.95f, 1.15f), S("brass", 0.70f, 0.95f, 1.10f), S("knife_wood", 0.60f, 0.90f, 1.10f), S("knife_ring", 0.70f, 0.95f, 1.15f) };
            case "hunter:rainbow": return new[] { R("knife_damascus", 0f), R("brass", 0.25f), R("knife_wood", 0.50f), R("knife_ring", 0.75f) };
        }
        return new[] { S("knife_steel", 1f, 1f, 1f) };
    }

    static Material MakeMat(SlotSpec spec, string cacheKey)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.name = "KnifeMat_" + cacheKey;

        Color baseCol = Color.white;
        float metallic = 0.82f, smooth = 0.62f;
        string texName = spec.tex;
        if (texName == "brass") { baseCol = new Color(0.80f, 0.60f, 0.28f, 1f); metallic = 1f; smooth = 0.55f; texName = null; }
        else if (texName == "steel_dark") { baseCol = new Color(0.16f, 0.17f, 0.19f, 1f); metallic = 1f; smooth = 0.5f; texName = null; }
        else if (texName == "knife_leather") { metallic = 0f; smooth = 0.25f; }
        else if (texName == "knife_g10" || texName == "knife_g10_tan") { metallic = 0.05f; smooth = 0.35f; }
        else if (texName == "knife_wood") { metallic = 0f; smooth = 0.35f; }

        baseCol = new Color(baseCol.r * spec.tint.r, baseCol.g * spec.tint.g, baseCol.b * spec.tint.b, 1f);
        if (texName != null)
        {
            var tex = Resources.Load<Texture2D>("Textures/Knives/" + texName + "_base");
            var nrm = Resources.Load<Texture2D>("Textures/Knives/" + texName + "_normal");
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            if (nrm != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
        if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);

        if (spec.rb)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * 0.8f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            rainbowMats.Add(m);
            rainbowPhase.Add(spec.phase);
        }
        return m;
    }

    // Радужный перелив: сдвигаем оттенок всех радужных материалов (вызывать каждый кадр из меню и игры).
    public static void Tick(float time)
    {
        for (int i = 0; i < rainbowMats.Count; i++)
        {
            var m = rainbowMats[i];
            if (m == null) continue;
            float hue = Mathf.Repeat(time * 0.14f + rainbowPhase[i], 1f);
            Color c = Color.HSVToRGB(hue, 0.85f, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 0.75f);
        }
    }

    // Возвращает контейнер "Knife_<skin>" с инстансом FBX внутри (или null, если модели нет).
    // Контейнер имеет identity-трансформ, так что его можно свободно ориентировать в руке.
    public static GameObject Spawn(SkinCatalog.Skin skin, Transform parent)
    {
        if (skin == null) return null;
        var prefab = Resources.Load<GameObject>("Models/Knives/" + skin.knife);
        if (prefab == null) return null;

        var holder = new GameObject("Knife_" + skin.index);
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = Vector3.zero;
        holder.transform.localRotation = Quaternion.identity;
        holder.transform.localScale = Vector3.one;

        var inst = Object.Instantiate(prefab, holder.transform, false);
        inst.name = "Mesh";
        // Сохраняем трансформ, с которым пришёл FBX (Unity сама разворачивает Blender Z-up -> Y-up).
        if (inst.transform.localRotation == Quaternion.identity)
            inst.transform.localRotation = Quaternion.Euler(270f, 0f, 0f);

        var rec = Recipe(skin);
        int total = 0;
        foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>();
            int n = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.subMeshCount : 1;
            if (n <= 0) n = 1;
            var arr = new Material[n];
            for (int i = 0; i < n; i++)
            {
                int si = Mathf.Min(i, rec.Length - 1);
                string ck = skin.id + "|" + si;
                Material m;
                if (!matCache.TryGetValue(ck, out m) || m == null)
                {
                    m = MakeMat(rec[si], ck);
                    matCache[ck] = m;
                }
                arr[i] = m;
            }
            mr.sharedMaterials = arr;
            total += n;
        }
        Debug.Log("[KNIFE] spawn " + skin.id + " rainbow=" + skin.rainbow + " submeshes=" + total);
        return holder;
    }

    // По id скина ("karambit:crimson") или по имени ножа (даст базовый скин).
    public static GameObject Spawn(string skinId, Transform parent)
    {
        var s = SkinCatalog.Find(skinId);
        if (s == null) return null;
        return Spawn(s, parent);
    }

    public static GameObject SpawnCurrent(Transform parent)
    {
        return Spawn(CurrentSkin(), parent);
    }
}
