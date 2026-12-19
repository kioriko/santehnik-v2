using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Аккаунт игрока: кошелёк MCoin, коллекция скинов ножей (получены из кейсов), промокоды.
// Общий для всех сохранений игры: persistentDataPath/account.json.
[Serializable]
public class AccountData
{
    public int mcoins = 0;
    public List<string> ownedSkins = new List<string>();   // id скинов "karambit:ultraviolet"
    public string selectedSkin = "";                        // выбранный скин (в руке и в слоте «Нож»)
    public int casesOpened = 0;
    public string selectedCase = "night_shift";
    public List<string> usedPromos = new List<string>();
    public int bonusRubles = 0;
    public List<string> ownedCostumes = new List<string>();   // id костюмов "cost:flashlight:gold"
    public List<string> equippedCostumes = new List<string>(); // надетые костюмы (по одному на цель)
}

public static class Account
{
    // Курс валюты: 1 MC = 0,1 ₽, то есть 1 ₽ = 10 MC.
    public const int McPerRuble = 10;

    static AccountData data;

    public static string FilePath { get { return Path.Combine(Application.persistentDataPath, "account.json"); } }

    public static AccountData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
            {
                var d = JsonUtility.FromJson<AccountData>(File.ReadAllText(FilePath));
                if (d != null) data = d;
            }
        }
        catch (Exception e) { Debug.LogWarning("[ACCOUNT] load failed: " + e.Message); }
        if (data == null) data = new AccountData();
        if (data.ownedSkins == null) data.ownedSkins = new List<string>();
        if (data.usedPromos == null) data.usedPromos = new List<string>();
        if (data.ownedCostumes == null) data.ownedCostumes = new List<string>();
        if (data.equippedCostumes == null) data.equippedCostumes = new List<string>();
        data.ownedSkins.RemoveAll(k => SkinCatalog.FindSkin(k) < 0);
        data.ownedCostumes.RemoveAll(k => CostumeCatalog.Find(k) < 0);
        data.equippedCostumes.RemoveAll(k => CostumeCatalog.Find(k) < 0 || !data.ownedCostumes.Contains(k));
        if (data.mcoins < 0) data.mcoins = 0;
        if (data.bonusRubles < 0) data.bonusRubles = 0;
        if (SkinCatalog.FindCase(data.selectedCase) < 0) data.selectedCase = SkinCatalog.Cases[0].id;
    }

    public static void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e) { Debug.LogWarning("[ACCOUNT] save failed: " + e.Message); }
    }

    public static int MCoins { get { return Data.mcoins; } }
    public static int CasesOpened { get { return Data.casesOpened; } }
    public static int OwnedCount { get { return Data.ownedSkins.Count; } }
    public static int TotalSkins { get { return SkinCatalog.Skins.Length; } }
    public static bool AllOwned { get { return OwnedCount >= TotalSkins; } }

    public static bool Owns(string skinId)
    {
        return !string.IsNullOrEmpty(skinId) && Data.ownedSkins.Contains(skinId);
    }

    public static int OwnedOfKnife(string knife)
    {
        int n = 0;
        var arr = SkinCatalog.SkinsOfKnife(knife);
        for (int i = 0; i < arr.Length; i++) if (Owns(arr[i].id)) n++;
        return n;
    }

    // Индекс кейса, из которого выпадает скин (первый по списку кейсов). -1 — нигде не выпадает.
    public static int CaseIndexOfSkin(int skinIdx)
    {
        if (skinIdx < 0 || skinIdx >= SkinCatalog.Skins.Length) return -1;
        var s = SkinCatalog.Skins[skinIdx];
        for (int i = 0; i < SkinCatalog.Cases.Length; i++)
        {
            var pool = SkinCatalog.CasePools(SkinCatalog.Cases[i]);
            for (int j = 0; j < pool.Length; j++)
                if (pool[j].id == s.id) return i;
        }
        return -1;
    }

    // ---- курс и цены ----
    public static int RublesToMc(int rubles) { return rubles * McPerRuble; }
    public static string FormatMc(int mc) { return mc.ToString("N0") + " MC"; }
    public static string FormatMcRub(int mc) { return Mathf.RoundToInt(mc / (float)McPerRuble).ToString("N0") + " ₽"; }

    public static int PriceMc(SkinCatalog.Skin s)
    {
        return s != null ? s.priceRub * McPerRuble : 0;
    }

    // ---- выбранный кейс ----
    public static SkinCatalog.CaseDef SelectedCase()
    {
        int i = SkinCatalog.FindCase(Data.selectedCase);
        return SkinCatalog.Cases[i < 0 ? 0 : i];
    }

    // Цена выбранного кейса в MCoin (для кнопки открытия/статуса).
    public static int CasePrice { get { return SelectedCase().priceMc; } }

    // Случайный скин из пула выбранного кейса (для ленты рулетки рядом с выигрышем).
    public static string RandomSkinId()
    {
        var r = SkinCatalog.RollCase(SelectedCase());
        return r != null ? r.id : "";
    }

    public static void SetSelectedCase(string caseId)
    {
        if (SkinCatalog.FindCase(caseId) < 0) return;
        Data.selectedCase = caseId;
        Save();
    }

    // ---- выбор скина ----
    public static void SetSelection(string skinId)
    {
        if (!Owns(skinId)) return;
        Data.selectedSkin = skinId;
        GameState.SelectedKnife = skinId;
        Save();
    }

    // Гарантирует, что выбранный скин есть в коллекции (иначе — первый полученный или "").
    public static void EnsureSelection()
    {
        string cur = GameState.SelectedKnife;
        if (!string.IsNullOrEmpty(cur) && Owns(cur))
        {
            if (Data.selectedSkin != cur) { Data.selectedSkin = cur; Save(); }
            return;
        }
        cur = Data.selectedSkin;
        if (!string.IsNullOrEmpty(cur) && Owns(cur))
        {
            GameState.SelectedKnife = cur;
            return;
        }
        string first = "";
        for (int i = 0; i < SkinCatalog.Skins.Length; i++)
            if (Owns(SkinCatalog.Skins[i].id)) { first = SkinCatalog.Skins[i].id; break; }
        GameState.SelectedKnife = first;
        if (Data.selectedSkin != first) { Data.selectedSkin = first; Save(); }
    }

    // ---- пополнение MCoin за рубли из последнего сохранения ----
    public static bool ExchangeFromLatestSave(int rubles)
    {
        if (rubles <= 0) return false;
        var s = SaveSystem.Latest();
        if (s == null || s.money < rubles) return false;
        s.money -= rubles;
        SaveSystem.Update(s);
        Data.mcoins += RublesToMc(rubles);
        Save();
        Debug.Log("[CASE] exchange rub=" + rubles + " +mc=" + RublesToMc(rubles) + " balance=" + Data.mcoins);
        return true;
    }

    // ---- открытие кейса ----
    // Списывает цену кейса в MCoin и роняет один скин из пула кейса.
    // Дубликат не возвращает MCoin: просто остаётся в коллекции.
    public static bool OpenCase(string caseId, out string skinId, out bool isNew, out int refundMc)
    {
        skinId = null; isNew = false; refundMc = 0;
        int ci = SkinCatalog.FindCase(caseId);
        if (ci < 0) return false;
        var c = SkinCatalog.Cases[ci];
        if (Data.mcoins < c.priceMc) return false;
        Data.mcoins -= c.priceMc;
        var rolled = SkinCatalog.RollCase(c);
        if (rolled == null) return false;
        skinId = rolled.id;
        isNew = !Data.ownedSkins.Contains(skinId);
        if (isNew) Data.ownedSkins.Add(skinId);
        Data.casesOpened++;
        Data.selectedSkin = skinId;
        GameState.SelectedKnife = skinId;
        Save();
        Debug.Log("[CASE] open case=" + c.id + " price=" + c.priceMc + " skin=" + skinId + " rainbow=" + rolled.rainbow + " new=" + isNew + " refund=" + refundMc + " balance=" + Data.mcoins + " owned=" + string.Join(",", Data.ownedSkins));
        return true;
    }

    // Прямая выдача для отладочных скриншотов (-own=...): id скина или имя ножа (базовый скин).
    public static void Grant(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        key = key.Trim();
        if (SkinCatalog.FindSkin(key) < 0)
        {
            // имя ножа → базовый скин
            string[] baseIdx = { "ultraviolet", "carbon", "bluesteel", "damascus" };
            int ki = KnifeModels.KnifeIndex(key);
            if (ki < 0) return;
            key = key + ":" + baseIdx[ki];
        }
        if (!Data.ownedSkins.Contains(key)) { Data.ownedSkins.Add(key); Save(); }
    }

    // ---- костюмы (инструменты и персонаж) ----
    public static int OwnedCostumeCount { get { return Data.ownedCostumes.Count; } }
    public static int TotalCostumeCount { get { return CostumeCatalog.Costumes.Length; } }

    public static bool OwnsCostume(string id)
    {
        return !string.IsNullOrEmpty(id) && Data.ownedCostumes.Contains(id);
    }

    public static string EquippedCostumeId(string target)
    {
        for (int i = 0; i < Data.equippedCostumes.Count; i++)
        {
            var c = CostumeCatalog.FindCostume(Data.equippedCostumes[i]);
            if (c != null && c.target == target) return c.id;
        }
        return "";
    }

    public static bool IsCostumeEquipped(string id)
    {
        return !string.IsNullOrEmpty(id) && Data.equippedCostumes.Contains(id);
    }

    // Надеть/снять костюм. На каждую цель (инструмент или "suit") — один надетый костюм.
    public static void EquipCostume(string id, bool equip)
    {
        var c = CostumeCatalog.FindCostume(id);
        if (c == null || !OwnsCostume(id)) return;
        Data.equippedCostumes.Remove(id);
        if (equip)
        {
            Data.equippedCostumes.RemoveAll(x => { var e = CostumeCatalog.FindCostume(x); return e != null && e.target == c.target; });
            Data.equippedCostumes.Add(id);
        }
        Save();
        Debug.Log("[COSTUME] equip=" + equip + " id=" + id + " equipped=" + string.Join(",", Data.equippedCostumes));
    }

    // Открытие кейса костюмов: списывает MCoin, роняет костюм; дубликат не возвращает MC.
    public static bool OpenCostumeCase(string caseId, out string costumeId, out bool isNew, out int refundMc)
    {
        costumeId = null; isNew = false; refundMc = 0;
        int ci = CostumeCatalog.FindCase(caseId);
        if (ci < 0) return false;
        var c = CostumeCatalog.Cases[ci];
        if (Data.mcoins < c.priceMc) return false;
        Data.mcoins -= c.priceMc;
        var rolled = CostumeCatalog.RollCase(c);
        if (rolled == null) return false;
        costumeId = rolled.id;
        isNew = !Data.ownedCostumes.Contains(costumeId);
        if (isNew) { Data.ownedCostumes.Add(costumeId); EquipCostume(costumeId, true); }
        Data.casesOpened++;
        Save();
        Debug.Log("[COSTUME] open case=" + c.id + " price=" + c.priceMc + " costume=" + costumeId + " rare=" + rolled.rare + " new=" + isNew + " refund=" + refundMc + " balance=" + Data.mcoins + " owned=" + string.Join(",", Data.ownedCostumes));
        return true;
    }

    // Отладочная выдача: -costume=cost:flashlight:gold
    public static void GrantCostume(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        key = key.Trim();
        if (CostumeCatalog.Find(key) < 0) return;
        if (!Data.ownedCostumes.Contains(key)) { Data.ownedCostumes.Add(key); Save(); }
    }

    // ---- промокоды ----
    public static int UsedPromoCount { get { return Data.usedPromos.Count; } }
    public static int TotalPromoCount { get { return PromoCodes.All.Length; } }

    public struct PromoResult
    {
        public bool ok;
        public int rubles;
        public string code;
        public string message;
    }

    // Активация промокода. Код нормализуется (регистр, кириллица-двойники, префикс TG: обязателен).
    // Рубли зачисляются в последнее сохранение, а если сохранений нет — в bonusRubles (попадут в первую смену).
    public static PromoResult RedeemPromo(string raw)
    {
        var res = new PromoResult();
        string code = PromoCodes.Normalize(raw);
        if (string.IsNullOrEmpty(code)) { res.message = "Введите промокод"; return res; }
        if (!code.StartsWith(PromoCodes.Prefix)) { res.message = "Промокод должен начинаться с TG: — например, TG:SNT10KRUB"; return res; }
        int idx = PromoCodes.Find(code);
        if (idx < 0) { res.message = "Такого промокода нет. Проверьте код из Telegram-канала"; return res; }
        var p = PromoCodes.All[idx];
        res.code = p.code;
        res.rubles = p.rubles;
        if (Data.usedPromos.Contains(p.code))
        {
            res.message = "Промокод " + p.code + " уже использован";
            Debug.Log("[PROMO] already used code=" + p.code);
            return res;
        }
        Data.usedPromos.Add(p.code);
        var sv = SaveSystem.Latest();
        if (sv != null)
        {
            sv.money += p.rubles;
            SaveSystem.Update(sv);
            res.message = "Промокод принят: +" + p.rubles.ToString("N0") + " ₽ на счёт последнего сохранения";
        }
        else
        {
            Data.bonusRubles += p.rubles;
            res.message = "Промокод принят: +" + p.rubles.ToString("N0") + " ₽ · попадёт в первое сохранение (сохранений пока нет)";
        }
        res.ok = true;
        Save();
        Debug.Log("[PROMO] redeem code=" + p.code + " +rub=" + p.rubles + " bonus=" + Data.bonusRubles + " used=" + Data.usedPromos.Count + " save=" + (sv != null ? sv.file : "none"));
        return res;
    }
}
