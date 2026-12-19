using System;
using System.Collections.Generic;
using System.Text;

// Промокоды в стиле Telegram-каналов: TG:<имя><сумма>RUB.
// Префикс TG: обязателен. Сумма зашита в код: 10KRUB = 10 000 ₽, 100KRUB = 100 000 ₽, 1MKRUB = 1 000 000 ₽.
public static class PromoCodes
{
    public struct Promo { public string code; public int rubles; }

    public const string Prefix = "TG:";
    public const int Rub10K = 10000;
    public const int Rub100K = 100000;
    public const int Rub1M = 1000000;

    public static readonly Promo[] All = BuildAll();

    static Promo[] BuildAll()
    {
        var list = new List<Promo>();

        // --- 12 промокодов на 10 000 ₽ ---
        Add(list, "TG:SNT10KRUB", Rub10K);
        Add(list, "TG:SANTEHNIK10KRUB", Rub10K);
        Add(list, "TG:VYG10KRUB", Rub10K);
        Add(list, "TG:TRUBA10KRUB", Rub10K);
        Add(list, "TG:KRAN10KRUB", Rub10K);
        Add(list, "TG:VENTIL10KRUB", Rub10K);
        Add(list, "TG:SIFON10KRUB", Rub10K);
        Add(list, "TG:VALVE10KRUB", Rub10K);
        Add(list, "TG:SMENA10KRUB", Rub10K);
        Add(list, "TG:NIGHT10KRUB", Rub10K);
        Add(list, "TG:VYCH10KRUB", Rub10K);
        Add(list, "TG:ZIMA10KRUB", Rub10K);

        // --- 8 промокодов на 100 000 ₽ ---
        Add(list, "TG:SNT100KRUB", Rub100K);
        Add(list, "TG:SANTEHNIK100KRUB", Rub100K);
        Add(list, "TG:VYG100KRUB", Rub100K);
        Add(list, "TG:MASTER100KRUB", Rub100K);
        Add(list, "TG:PROF100KRUB", Rub100K);
        Add(list, "TG:SMENA100KRUB", Rub100K);
        Add(list, "TG:KF100KRUB", Rub100K);
        Add(list, "TG:VYCH100KRUB", Rub100K);

        // --- 5 промокодов на 1 000 000 ₽ ---
        Add(list, "TG:SNT1MKRUB", Rub1M);
        Add(list, "TG:SANTEHNIK1MKRUB", Rub1M);
        Add(list, "TG:VYG1MKRUB", Rub1M);
        Add(list, "TG:MEGA1MKRUB", Rub1M);
        Add(list, "TG:BOSS1MKRUB", Rub1M);

        return list.ToArray();
    }

    static void Add(List<Promo> list, string code, int rubles)
    {
        list.Add(new Promo { code = code, rubles = rubles });
    }

    // Нормализация ввода: верхний регистр, убираем пробелы/дефисы/подчёркивания,
    // заменяем кириллические буквы-двойники и полноширинное двоеточие.
    public static string Normalize(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string s = raw.Trim().ToUpperInvariant();
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            switch (ch)
            {
                case 'А': sb.Append('A'); break;
                case 'В': sb.Append('B'); break;
                case 'Г': sb.Append('G'); break; // «ТГ:» → «TG:»
                case 'Е': sb.Append('E'); break;
                case 'К': sb.Append('K'); break;
                case 'М': sb.Append('M'); break;
                case 'Н': sb.Append('H'); break;
                case 'О': sb.Append('O'); break;
                case 'Р': sb.Append('P'); break;
                case 'С': sb.Append('C'); break;
                case 'Т': sb.Append('T'); break;
                case 'У': sb.Append('Y'); break;
                case 'Х': sb.Append('X'); break;
                case '：': sb.Append(':'); break;
                case ' ': case '_': case '-': break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    // Индекс промокода в All по нормализованному коду или -1.
    public static int Find(string normalizedCode)
    {
        if (string.IsNullOrEmpty(normalizedCode)) return -1;
        for (int i = 0; i < All.Length; i++)
            if (All[i].code == normalizedCode) return i;
        return -1;
    }

    public static int CountFor(int rubles)
    {
        int n = 0;
        for (int i = 0; i < All.Length; i++) if (All[i].rubles == rubles) n++;
        return n;
    }
}
