using System.Collections.Generic;

// Каталог оружия раздела «СНАРЯЖЕНИЕ»: стволы и их скины.
// Скины стволов хранятся в CostumeCatalog (target = id ствола), чтобы в игре они применялись
// тем же путём, что и костюмы инструментов (LocationBootstrap.ApplyItemCostume).
// Чтобы добавить новый ствол: дописать Gun в Guns и его скины в CostumeCatalog с target = id ствола.
public static class GunCatalog
{
    public class Gun
    {
        public string id;         // "g22" — совпадает с target скинов-костюмов
        public string name;       // "G22"
        public string sub;        // "9×19 мм · пистолет"
        public string preview;    // ресурс превью: "Textures/Tools/showcase_g22"
        public string slotLabel;  // "СЛОТ 10 · КЛАВИША 0"
        public string caseHint;   // кейс, откуда выпадают скины: "TOOL DRESS"
    }

    public static readonly Gun[] Guns = Build();

    static Gun[] Build()
    {
        var l = new List<Gun>();
        l.Add(new Gun
        {
            id = "g22",
            name = "G22",
            sub = "9×19 мм · пистолет",
            preview = "Textures/Tools/showcase_g22",
            slotLabel = "СЛОТ 10 · КЛАВИША 0",
            caseHint = "TOOL DRESS",
        });
        return l.ToArray();
    }

    public static Gun Find(string id)
    {
        for (int i = 0; i < Guns.Length; i++) if (Guns[i].id == id) return Guns[i];
        return null;
    }

    // Скины ствола — костюмы CostumeCatalog с target == id ствола.
    public static CostumeCatalog.Costume[] SkinsOf(Gun gun)
    {
        var l = new List<CostumeCatalog.Costume>();
        if (gun == null) return l.ToArray();
        for (int i = 0; i < CostumeCatalog.Costumes.Length; i++)
            if (CostumeCatalog.Costumes[i].target == gun.id) l.Add(CostumeCatalog.Costumes[i]);
        return l.ToArray();
    }
}
