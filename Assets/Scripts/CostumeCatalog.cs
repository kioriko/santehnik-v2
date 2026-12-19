using System;
using System.Collections.Generic;

// Каталог костюмов: цвета инструментов и спецовки персонажа + отдельные кейсы костюмов.
// Обычные костюмы — до 400 000 MC, редкие — от 700 000 MC, шанс редких в кейсе 4–7%.
public static class CostumeCatalog
{
    public class Costume
    {
        public string id;       // "tool:flashlight:copper", "suit:shift"
        public string target;   // flashlight, wrench, rag, tape, crowbar, medkit, plunger, cable, g22, suit
        public string index;
        public string finish;
        public string name;
        public string rarity;   // "Обычный" / "Редкий"
        public bool rare;
        public int priceMc;
        public int rgb;
        public int rgb2;
        public float chance;    // шанс в кейсе для редких (0.04–0.07)
        public string desc;
        public string model;    // имя FBX костюма в Resources/Models/Player (для одежды персонажа)
    }

    public class CostumeCase
    {
        public string id;
        public string name;
        public string sub;
        public string nameRu;
        public string desc;
        public int priceMc;
        public int rgbBase;
        public int rgbAccent;
        public string[] pools;
    }

    public static readonly string[] TargetOrder = { "flashlight", "wrench", "rag", "tape", "crowbar", "medkit", "plunger", "cable", "g22", "suit" };
    public static readonly string[] TargetNames = { "ФОНАРЬ", "КЛЮЧ", "ТРЯПКА", "ИЗОЛЕНТА", "ЛОМ", "АПТЕЧКА", "ВАНТУЗ", "ТРОС", "G22", "КОСТЮМ" };
    public static readonly string[] TargetKeysRu = { "Фонарь", "Ключ", "Тряпка", "Изолента", "Лом", "Аптечка", "Вантуз", "Трос", "G22", "Костюм" };

    public static readonly Costume[] Costumes = Build();
    public static readonly CostumeCase[] Cases = BuildCases();

    static int Hex(int r, int g, int b) { return (r << 16) | (g << 8) | b; }

    public static UnityEngine.Color Col(int rgb)
    {
        return new UnityEngine.Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }

    public static string TargetName(string target)
    {
        int i = Array.IndexOf(TargetOrder, target);
        return i >= 0 ? TargetNames[i] : target;
    }

    public static string TargetKeyRu(string target)
    {
        int i = Array.IndexOf(TargetOrder, target);
        return i >= 0 ? TargetKeysRu[i] : target;
    }

    static void Add(List<Costume> l, string target, string index, string finish, bool rare, int priceMc, int rgb, int rgb2, float chance, string desc, string model = null)
    {
        var c = new Costume();
        c.id = "cost:" + target + ":" + index;
        c.target = target;
        c.index = index;
        c.finish = finish;
        c.name = TargetKeyRu(target) + " | " + finish;
        c.rarity = rare ? "Редкий" : "Обычный";
        c.rare = rare;
        c.priceMc = priceMc;
        c.rgb = rgb;
        c.rgb2 = rgb2;
        c.chance = chance;
        c.desc = desc;
        c.model = model;
        l.Add(c);
    }

    static Costume[] Build()
    {
        var l = new List<Costume>();

        // --- ФОНАРЬ ---
        Add(l, "flashlight", "copper", "Медь", false, 150000, Hex(198, 116, 58), Hex(120, 70, 30), 0f, "Тёплая медная оплётка корпуса фонаря.");
        Add(l, "flashlight", "gold", "Золото", true, 750000, Hex(255, 196, 60), Hex(255, 232, 140), 0.04f, "Позолоченный корпус — светит дорого.");

        // --- КЛЮЧ ---
        Add(l, "wrench", "blue", "Синяя сталь", false, 180000, Hex(70, 120, 220), Hex(30, 60, 120), 0f, "Воронёная синяя сталь разводного ключа.");
        Add(l, "wrench", "chrome", "Хром и золото", true, 800000, Hex(220, 230, 240), Hex(240, 190, 60), 0.04f, "Зеркальный хром с золотыми вставками.");

        // --- ТРЯПКА ---
        Add(l, "rag", "crimson", "Алый бархат", false, 120000, Hex(200, 50, 50), Hex(120, 24, 24), 0f, "Алая ткань с бархатистым отливом.");
        Add(l, "rag", "royal", "Королевский пурпур", true, 700000, Hex(130, 40, 170), Hex(230, 170, 255), 0.04f, "Пурпурная ткань — королевская уборка.");

        // --- ИЗОЛЕНТА ---
        Add(l, "tape", "acid", "Кислотный лайм", false, 130000, Hex(150, 230, 50), Hex(70, 130, 20), 0f, "Кислотно-зелёная изолента, видно издалека.");
        Add(l, "tape", "plasma", "Плазма", true, 720000, Hex(255, 80, 200), Hex(120, 220, 255), 0.05f, "Изолента с неоновым плазменным переливом.");

        // --- ЛОМ ---
        Add(l, "crowbar", "red", "Красный", false, 140000, Hex(220, 40, 30), Hex(110, 20, 16), 0f, "Классический красный лом.");
        Add(l, "crowbar", "fire", "Огненный", true, 780000, Hex(255, 140, 30), Hex(255, 220, 80), 0.05f, "Раскалённый оранжевый лом с золотыми краями.");

        // --- АПТЕЧКА ---
        Add(l, "medkit", "green", "Зелёный", false, 110000, Hex(30, 160, 90), Hex(190, 220, 200), 0f, "Зелёный чемоданчик санитара.");
        Add(l, "medkit", "white", "Санитар", true, 700000, Hex(240, 240, 240), Hex(220, 40, 40), 0.05f, "Белоснежная аптечка с красным крестом.");

        // --- ВАНТУЗ ---
        Add(l, "plunger", "blue", "Синий", false, 110000, Hex(40, 90, 200), Hex(160, 120, 70), 0f, "Синяя резиновая чаша и деревянная ручка.");
        Add(l, "plunger", "emerald", "Изумруд", true, 730000, Hex(20, 190, 110), Hex(180, 255, 210), 0.05f, "Изумрудный вантуз — сантехнический люкс.");

        // --- ТРОС ---
        Add(l, "cable", "yellow", "Жёлтый", false, 160000, Hex(240, 200, 40), Hex(120, 90, 20), 0f, "Жёлтая оплётка сантехнического троса.");
        Add(l, "cable", "neon", "Неон", true, 760000, Hex(60, 240, 220), Hex(220, 60, 240), 0.06f, "Неоновая оплётка: бирюза переходит в фиолет.");

        // --- G22 ---
        Add(l, "g22", "steelwood", "Сталь и дерево", false, 380000, Hex(110, 80, 50), Hex(190, 195, 205), 0f, "Тёмное дерево и полированная сталь затвора.");
        Add(l, "g22", "blackgold", "Чёрное золото", true, 900000, Hex(40, 36, 30), Hex(230, 186, 70), 0.06f, "Чёрный корпус с золотыми деталями — редкий костюм.");

        // --- КОСТЮМ ПЕРСОНАЖА ---
        Add(l, "suit", "shift", "Синяя смена", false, 250000, Hex(35, 70, 130), Hex(240, 168, 40), 0f, "Синяя спецовка мастера с жёлтым кантом.", "Player_suit_shift");
        Add(l, "suit", "hazmat", "Аварийная бригада", false, 280000, Hex(235, 132, 24), Hex(245, 245, 240), 0f, "Оранжевая химзащита: каска, респиратор и баллоны за спиной.", "Player_suit_hazmat");
        Add(l, "suit", "polar", "Полярник", false, 350000, Hex(205, 222, 240), Hex(46, 104, 180), 0f, "Белый пуховик, ушанка и шарф для зимних смен.", "Player_suit_polar");
        Add(l, "suit", "night", "Ночной дозор", true, 720000, Hex(26, 28, 44), Hex(80, 240, 220), 0.05f, "Тёмный капюшон, маска и неоновые полосы.", "Player_suit_night");
        Add(l, "suit", "gold", "Золотой мастер", true, 850000, Hex(60, 48, 26), Hex(240, 196, 70), 0.07f, "Чёрно-золотой костюм лучшего мастера участка.", "Player_suit_gold");

        return l.ToArray();
    }

    static CostumeCase[] BuildCases()
    {
        var list = new List<CostumeCase>();
        list.Add(new CostumeCase
        {
            id = "tool_dress", name = "TOOL DRESS", sub = "«Инструменты в цвете»", nameRu = "Инструменты в цвете",
            desc = "Кейс костюмов инструментов: обычные окрасы и редкие металлы с шансом 4–6%.",
            priceMc = 120000, rgbBase = Hex(64, 78, 100), rgbAccent = Hex(70, 190, 220),
            pools = new[] {
                "cost:flashlight:copper", "cost:wrench:blue", "cost:rag:crimson", "cost:tape:acid", "cost:crowbar:red",
                "cost:medkit:green", "cost:plunger:blue", "cost:cable:yellow", "cost:g22:steelwood",
                "cost:flashlight:gold", "cost:wrench:chrome", "cost:rag:royal", "cost:tape:plasma", "cost:crowbar:fire",
                "cost:medkit:white", "cost:plunger:emerald", "cost:cable:neon", "cost:g22:blackgold"
            }
        });
        list.Add(new CostumeCase
        {
            id = "master_suit", name = "MASTER SUIT", sub = "«Костюм мастера»", nameRu = "Костюм мастера",
            desc = "Кейс костюмов персонажа: 3 обычных и 2 редких костюма (шанс редких 5–7%).",
            priceMc = 150000, rgbBase = Hex(40, 44, 54), rgbAccent = Hex(240, 196, 70),
            pools = new[] { "cost:suit:shift", "cost:suit:hazmat", "cost:suit:polar", "cost:suit:night", "cost:suit:gold" }
        });
        return list.ToArray();
    }

    public static int Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < Costumes.Length; i++) if (Costumes[i].id == id) return i;
        return -1;
    }

    public static Costume FindCostume(string id)
    {
        int i = Find(id);
        return i >= 0 ? Costumes[i] : null;
    }

    // Надетый костюм на цель (инструмент или "suit"); null — костюм не выбран.
    public static Costume Equipped(string target)
    {
        string id = Account.EquippedCostumeId(target);
        if (string.IsNullOrEmpty(id)) return null;
        var c = FindCostume(id);
        return c != null && c.target == target ? c : null;
    }

    public static int FindCase(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < Cases.Length; i++) if (Cases[i].id == id) return i;
        return -1;
    }

    public static Costume[] Pool(CostumeCase c)
    {
        var l = new List<Costume>();
        for (int i = 0; i < c.pools.Length; i++) { var x = FindCostume(c.pools[i]); if (x != null) l.Add(x); }
        return l.ToArray();
    }

    static bool ContainsId(CostumeCase c, string id)
    {
        for (int i = 0; i < c.pools.Length; i++) if (c.pools[i] == id) return true;
        return false;
    }

    // Шанс костюма в кейсе: редкие — фиксированные 4–7% из каталога, обычные делят остаток пропорционально 1/цене.
    public static float ChanceInCase(CostumeCase c, Costume cos)
    {
        if (c == null || cos == null || !ContainsId(c, cos.id)) return 0f;
        var pool = Pool(c);
        float rareSum = 0f;
        double wSum = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i].rare) rareSum += pool[i].chance;
            else wSum += 1.0 / pool[i].priceMc;
        }
        if (cos.rare) return cos.chance;
        if (wSum <= 0) return 0f;
        return (float)((1.0 / cos.priceMc) / wSum) * (1f - rareSum);
    }

    public static Costume RollCase(CostumeCase c)
    {
        var pool = Pool(c);
        if (pool.Length == 0) return null;
        float r = UnityEngine.Random.value;
        float acc = 0f;
        for (int i = 0; i < pool.Length; i++)
        {
            acc += ChanceInCase(c, pool[i]);
            if (r <= acc) return pool[i];
        }
        return pool[pool.Length - 1];
    }

    public static string ChanceText(float chance)
    {
        float pct = chance * 100f;
        if (pct >= 10f) return pct.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
        if (pct >= 1f) return pct.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
        return pct.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }
}
