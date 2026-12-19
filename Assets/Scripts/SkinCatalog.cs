using System;
using System.Collections.Generic;

// Каталог скинов на ножи и кейсов.
// 4 ножа × 5 скинов = 20 скинов; у каждого ножа 4 обычных скина (цена, редкость, шанс по цене)
// и 1 радужный «RGB» (переливается всеми цветами, шанс 0,02%).
// 4 кейса: Night Shift (100 000 MC), Burning Storm (150 000 MC), Fire Tornado (200 000 MC), Neverheard (250 000 MC).
public static class SkinCatalog
{
    public class Skin
    {
        public string id;        // "karambit:ultraviolet"
        public string knife;     // "karambit"
        public string index;     // "ultraviolet"
        public string name;      // «Керамбит | Ультрафиолет»
        public string finish;    // Ультрафиолет
        public string rarity;    // Тайное / Запрещённое / Тайное
        public int priceRub;     // цена в рублях (для показа, дубликата и шансов)
        public bool rainbow;     // переливается всеми цветами радуги
        public int rgb;          // 0xRRGGBB акцентного цвета
        public string preview;   // имя PNG превью в Resources/Textures/Knives
        public string desc;
    }

    public class CaseDef
    {
        public string id;         // "night_shift"
        public string name;       // NIGHT SHIFT
        public string sub;        // «Ночная смена»
        public string nameRu;     // Ночная смена
        public int priceMc;
        public bool dark;         // тёмный корпус
        public int rgbBase;       // 0xRRGGBB основной цвет кейса
        public int rgbAccent;     // 0xRRGGBB акцент
        public string[] pools;    // id скинов, которые могут выпасть из этого кейса
        public string desc;
    }

    public const int BasePrice = 100000;
    public const float RainbowChance = 0.0002f; // 0,02%

    static readonly string[] KnifeNamesRu = { "Керамбит", "Нож-бабочка", "Штык-нож M9", "Охотничий нож" };

    public static readonly Skin[] Skins = BuildSkins();
    public static readonly CaseDef[] Cases = BuildCases();

    static int Hex(int r, int g, int b) { return (r << 16) | (g << 8) | b; }
    public static UnityEngine.Color Col(int rgb) { return new UnityEngine.Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

    static Skin Add(List<Skin> list, string knife, string index, string finish, string rarity, int price, int rgb, string desc)
    {
        int ki = Array.IndexOf(KnifeModels.Keys, knife);
        var s = new Skin();
        s.id = knife + ":" + index;
        s.knife = knife;
        s.index = index;
        s.name = KnifeNamesRu[Mathf_ClampIdx(ki)] + " | " + finish;
        s.finish = finish;
        s.rarity = rarity;
        s.priceRub = price;
        s.rainbow = false;
        s.rgb = rgb;
        s.preview = "skin_" + knife + "_" + index;
        s.desc = desc;
        list.Add(s);
        return s;
    }

    static int Mathf_ClampIdx(int ki) { return ki < 0 ? 0 : (ki >= KnifeNamesRu.Length ? KnifeNamesRu.Length - 1 : ki); }

    static Skin[] BuildSkins()
    {
        var l = new List<Skin>();

        // --- КЕРАМБИТ ---
        var a0 = Add(l, "karambit", "ultraviolet", "Ультрафиолет", "Тайное", 9800, Hex(122, 58, 214), "Фиолетовый керамический клинок — заводская классика.");
        var a1 = Add(l, "karambit", "nightstorm", "Ночная гроза", "Запрещённое", 11200, Hex(70, 120, 236), "Гроза в полночь: синие разводы молний по тёмной стали.");
        var a2 = Add(l, "karambit", "crimson", "Малиновое пламя", "Тайное", 13400, Hex(214, 42, 68), "Раскалённое лезвие с малиновым градиентом.");
        var a3 = Add(l, "karambit", "toxic", "Токсичный неон", "Тайное", 15100, Hex(90, 224, 96), "Ядовито-зелёный неон в темноте.");
        var a4 = Add(l, "karambit", "rainbow", "Радужный", "◈ Радужный · 0,02%", 900000, -1, "Клинок переливается всеми цветами радуги. Самый редкий скин кейсов — шанс 0,02%.");
        a4.rainbow = true;

        // --- НОЖ-БАБОЧКА ---
        var b0 = Add(l, "butterfly", "carbon", "Карбон", "Тайное", 11200, Hex(96, 108, 128), "Карбоновые накладки и матовая сталь.");
        var b1 = Add(l, "butterfly", "ocean", "Океан", "Тайное", 12500, Hex(40, 160, 240), "Глубокий сине-бирюзовый перелив клинка.");
        var b2 = Add(l, "butterfly", "poison", "Яд", "Запрещённое", 14100, Hex(176, 222, 40), "Кислотные потёки от рукояти к кончику.");
        var b3 = Add(l, "butterfly", "violet", "Фиолетовый дым", "Тайное", 15800, Hex(150, 74, 230), "Дымчатые фиолетовые узоры.");
        var b4 = Add(l, "butterfly", "rainbow", "Радужный", "◈ Радужный · 0,02%", 900000, -1, "Клинок переливается всеми цветами радуги. Самый редкий скин кейсов — шанс 0,02%.");
        b4.rainbow = true;

        // --- ШТЫК-НОЖ M9 ---
        var c0 = Add(l, "m9", "bluesteel", "Синяя сталь", "Тайное", 13400, Hex(72, 128, 232), "Тёмная сталь с синим отливом.");
        var c1 = Add(l, "m9", "fire", "Пламя", "Запрещённое", 15200, Hex(240, 92, 36), "Огненный градиент по лезвию.");
        var c2 = Add(l, "m9", "ghost", "Призрак", "Запрещённое", 17000, Hex(214, 226, 240), "Белая дымка, будто клинок наполовину растаял.");
        var c3 = Add(l, "m9", "emerald", "Изумруд", "Тайное", 18900, Hex(26, 178, 96), "Глубокий изумрудный лоск.");
        var c4 = Add(l, "m9", "rainbow", "Радужный", "◈ Радужный · 0,02%", 900000, -1, "Клинок переливается всеми цветами радуги. Самый редкий скин кейсов — шанс 0,02%.");
        c4.rainbow = true;

        // --- ОХОТНИЧИЙ НОЖ ---
        var d0 = Add(l, "hunter", "damascus", "Дамасская сталь", "Тайное", 10600, Hex(126, 134, 148), "Классический узор дамасской стали.");
        var d1 = Add(l, "hunter", "crimsonweb", "Багровая паутина", "Запрещённое", 12100, Hex(200, 34, 40), "Красные прожилки-паутина по стали.");
        var d2 = Add(l, "hunter", "autumn", "Золотая осень", "Запрещённое", 13800, Hex(236, 168, 40), "Тёплое золото и янтарь.");
        var d3 = Add(l, "hunter", "blizzard", "Ледяной шторм", "Тайное", 16200, Hex(96, 196, 244), "Голубой морозный узор.");
        var d4 = Add(l, "hunter", "rainbow", "Радужный", "◈ Радужный · 0,02%", 900000, -1, "Клинок переливается всеми цветами радуги. Самый редкий скин кейсов — шанс 0,02%.");
        d4.rainbow = true;

        return l.ToArray();
    }

    static string[] Ids(params Skin[] arr)
    {
        var r = new string[arr.Length];
        for (int i = 0; i < arr.Length; i++) r[i] = arr[i].id;
        return r;
    }

    static Skin[] s_all;

    static Skin[] All { get { if (s_all == null) s_all = Skins; return s_all; } }

    static Skin[] Pick(params string[] ids)
    {
        var r = new Skin[ids.Length];
        for (int i = 0; i < ids.Length; i++) r[i] = Find(ids[i]);
        return r;
    }

    static CaseDef[] BuildCases()
    {
        // пулы кейсов задаются id скинов; каждый кейс роняет один скин из своего пула
        var list = new List<CaseDef>();
        list.Add(new CaseDef
        {
            id = "night_shift", name = "NIGHT SHIFT", sub = "«Ночная смена»", nameRu = "Ночная смена",
            priceMc = 100000, dark = true, rgbBase = Hex(54, 66, 96), rgbAccent = Hex(240, 168, 40),
            pools = new[] { "karambit:ultraviolet", "hunter:damascus", "butterfly:carbon", "m9:bluesteel", "karambit:nightstorm", "hunter:crimsonweb", "butterfly:ocean", "m9:fire" },
            desc = "Базовый кейс: сталь, уголь и холодный неоновый свет ночной смены."
        });
        list.Add(new CaseDef
        {
            id = "burning_storm", name = "BURNING STORM", sub = "«Горящая буря»", nameRu = "Горящая буря",
            priceMc = 150000, dark = false, rgbBase = Hex(200, 84, 30), rgbAccent = Hex(255, 208, 64),
            pools = new[] { "karambit:crimson", "m9:fire", "hunter:autumn", "karambit:toxic", "hunter:crimsonweb", "m9:emerald", "butterfly:poison", "karambit:rainbow" },
            desc = "Оранжевый корпус с всполохами: раскалённая сталь и ядовитый неон."
        });
        list.Add(new CaseDef
        {
            id = "fire_tornado", name = "FIRE TORNADO", sub = "«Огненный смерч»", nameRu = "Огненный смерч",
            priceMc = 200000, dark = true, rgbBase = Hex(150, 52, 22), rgbAccent = Hex(255, 122, 36),
            pools = new[] { "butterfly:poison", "butterfly:violet", "m9:fire", "m9:ghost", "m9:emerald", "hunter:autumn", "hunter:blizzard", "karambit:toxic", "m9:rainbow", "butterfly:rainbow" },
            desc = "Тёмно-багровый с огненной спиралью: пламя затягивает редкие скины."
        });
        list.Add(new CaseDef
        {
            id = "neverheard", name = "NEVERHEARD", sub = "«Неизвестный в помине»", nameRu = "Неизвестный в помине",
            priceMc = 250000, dark = false, rgbBase = Hex(176, 180, 190), rgbAccent = Hex(20, 20, 24),
            pools = new[] { "karambit:nightstorm", "butterfly:ocean", "m9:ghost", "m9:emerald", "hunter:blizzard", "karambit:crimson", "butterfly:violet", "butterfly:carbon", "m9:rainbow", "karambit:rainbow", "butterfly:rainbow", "hunter:rainbow" },
            desc = "Никем не слыханный чёрно-белый кейс: шанс на радужный нож выше всего здесь."
        });
        return list.ToArray();
    }

    public static int FindSkin(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < Skins.Length; i++) if (Skins[i].id == id) return i;
        return -1;
    }

    public static Skin Find(string id)
    {
        int i = FindSkin(id);
        return i >= 0 ? Skins[i] : null;
    }

    // Найти скин по паре (нож, индекс скина).
    public static Skin Find(string knife, string index)
    {
        string id = knife + ":" + index;
        for (int i = 0; i < Skins.Length; i++) if (Skins[i].id == id) return Skins[i];
        return null;
    }

    public static Skin[] SkinsOfKnife(string knife)
    {
        var l = new List<Skin>();
        for (int i = 0; i < Skins.Length; i++) if (Skins[i].knife == knife) l.Add(Skins[i]);
        return l.ToArray();
    }

    public static int FindCase(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < Cases.Length; i++) if (Cases[i].id == id) return i;
        return -1;
    }

    // Скины, которые выпадают из кейса.
    public static Skin[] CasePools(CaseDef c)
    {
        var l = new List<Skin>();
        for (int i = 0; i < c.pools.Length; i++) { var s = Find(c.pools[i]); if (s != null) l.Add(s); }
        return l.ToArray();
    }

    // Шанс скина в кейсе: радужный — фиксированные 0,02%; остальные — обратно пропорционально цене
    // (чем дороже скин, тем меньше шанс). В сумме по кейсу всегда 100%.
    public static float ChanceInCase(CaseDef c, Skin s)
    {
        if (s == null) return 0f;
        var pool = CasePools(c);
        float rgbSum = 0f; double wSum = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i].rainbow) rgbSum += RainbowChance;
            else wSum += 1.0 / pool[i].priceRub;
        }
        if (s.rainbow) return RainbowChance;
        if (wSum <= 0 || !ContainsId(c, s.id)) return 0f;
        return (float)((1.0 / s.priceRub) / wSum) * (1f - rgbSum);
    }

    static bool ContainsId(CaseDef c, string id)
    {
        for (int i = 0; i < c.pools.Length; i++) if (c.pools[i] == id) return true;
        return false;
    }

    public static bool CaseHasRainbow(CaseDef c)
    {
        var pool = CasePools(c);
        for (int i = 0; i < pool.Length; i++) if (pool[i].rainbow) return true;
        return false;
    }

    public static int RainbowCountInCase(CaseDef c)
    {
        var pool = CasePools(c);
        int n = 0;
        for (int i = 0; i < pool.Length; i++) if (pool[i].rainbow) n++;
        return n;
    }

    public static string ChanceText(float chance)
    {
        float pct = chance * 100f;
        if (pct >= 10f) return pct.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
        if (pct >= 1f) return pct.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
        return pct.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }

    // Взвешенный случайный скин кейса.
    public static Skin RollCase(CaseDef c)
    {
        var pool = CasePools(c);
        float r = UnityEngine.Random.value;
        float acc = 0f;
        for (int i = 0; i < pool.Length; i++)
        {
            acc += ChanceInCase(c, pool[i]);
            if (r <= acc) return pool[i];
        }
        return pool[pool.Length - 1];
    }
}
