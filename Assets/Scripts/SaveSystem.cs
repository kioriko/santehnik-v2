using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public string name;
    public string file;
    public string savedAt;
    public float x, y, z, yaw, pitch;
    public float consciousness = 100f;

    // прогресс смены
    public int money = 0;
    public int ordersDone = 0;
    public float shiftTime = 0f;
    public bool allOrdersDone = false;
    public int orderFlat = 1;
    public int orderSeed = 0;
    public int foundAnomalies = 0;
    public List<int> orderQueue = new List<int>();
    public List<bool> anomalyFound = new List<bool>();
    public List<bool> pickupTaken = new List<bool>();
    public bool npcGone = false;
    public List<bool> slotOwned = new List<bool>();
    public List<string> diary = new List<string>();
    public bool inPod = false;

    // поручения к заказу
    public int orderExtra = 0;
    public bool orderTaskDone = false;
    public int orderBagsDelivered = 0;
    public List<bool> orderBagsTaken = new List<bool>();
    public bool carryingBag = false;
    public string knife = "";   // выбранный в инвентаре нож (karambit / butterfly / m9 / hunter)

    // G22 / ящик GUNFIRE
    public bool boxOpened = false;
    public bool[] lettersFound = new bool[7];
    public int pistolMag = 15;
    public int pistolAmmo = 15;
    public bool pistolChambered = true;
    public bool gunFound = false;
}

public static class GameState
{
    // null => «Новая игра», иначе — загружаемое сохранение
    public static SaveData PendingSave;
    // нож, выбранный в инвентаре меню (в руке модели и в хотбаре слота «Нож»)
    public static string SelectedKnife = "";

    // --- лобби (задел под будущий онлайн) ---
    public static bool LobbyCreated = false;
    public static string LobbyCode = "";
    public static List<string> LobbyMembers = new List<string> { "САНТЕХНИК" };
    public static List<string> LobbyLaunchMembers = null; // снимок состава на момент запуска в игру
    public static bool SkipIntro = false; // отладка: не запускать катсцену после загрузки
}

public static class SaveSystem
{
    static string Dir => Path.Combine(Application.persistentDataPath, "saves");
    public const string AutoFileName = "save_auto.json";

    public static List<SaveData> List()
    {
        var res = new List<SaveData>();
        if (!Directory.Exists(Dir)) return res;
        foreach (var f in Directory.GetFiles(Dir, "*.json"))
        {
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(f));
                if (d == null) continue;
                d.file = Path.GetFileName(f);
                res.Add(d);
            }
            catch { }
        }
        res.Sort((a, b) => string.CompareOrdinal(b.savedAt ?? "", a.savedAt ?? ""));
        return res;
    }

    public static SaveData Latest()
    {
        var l = List();
        return l.Count > 0 ? l[0] : null;
    }

    // Сохраняет прогресс. auto=true — перезаписывает один слот автосохранения.
    public static SaveData Save(SaveData d, Vector3 pos, float yaw, float pitch, bool auto = false)
    {
        if (d == null) d = new SaveData();
        Directory.CreateDirectory(Dir);
        d.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        d.x = pos.x; d.y = pos.y; d.z = pos.z;
        d.yaw = yaw; d.pitch = pitch;
        if (auto)
        {
            d.name = "Автосохранение";
            d.file = AutoFileName;
        }
        else
        {
            if (string.IsNullOrEmpty(d.name)) d.name = "Сохранение " + DateTime.Now.ToString("dd.MM HH:mm");
            string safe = d.savedAt.Replace("-", "").Replace(":", "").Replace(" ", "_");
            d.file = "save_" + safe + ".json";
            int k = 1;
            while (File.Exists(Path.Combine(Dir, d.file)))
            {
                k++;
                d.file = "save_" + safe + "_" + k + ".json";
            }
        }
        File.WriteAllText(Path.Combine(Dir, d.file), JsonUtility.ToJson(d, true));
        return d;
    }

    // Перезаписывает уже существующий файл сохранения (например, после списания рублей в меню).
    public static void Update(SaveData d)
    {
        if (d == null || string.IsNullOrEmpty(d.file)) return;
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, d.file), JsonUtility.ToJson(d, true));
        }
        catch (Exception e) { Debug.LogWarning("[SAVE] update failed: " + e.Message); }
    }

    public static void Delete(SaveData d)
    {
        if (d == null || string.IsNullOrEmpty(d.file)) return;
        string p = Path.Combine(Dir, d.file);
        if (File.Exists(p)) File.Delete(p);
    }
}
