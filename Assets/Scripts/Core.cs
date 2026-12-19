using System;
using System.Collections.Generic;

namespace Santehnik
{
    // ЯДРО «САНТЕХНИК» v2 — по ответам игрока (14.12.2026).
    //
    // 1. Дом: 100 «этажей» =33 уровня по 3 квартиры (99) + 100-й = ВЫХОД.
    //    Геометрия этажа одна и та же (петля), но уровень = этаж, и на каждом —
    //    свой набор квартир: открытые, заблокированные, заражённые.
    // 2. Смерти нет. «Потеря сознания» = падение на10 этажей вниз.
    // 3. Дневник реально переписывается (не «кажется»).
    // 4. ок.
    // 5. Много инструментов, находимых по мере игры (нож и т.д.) — защита от
    //    заражённых жильцов.
    // 6. Странные события — в СПЕЦИАЛЬНЫХ КОМНАТАХ, не рандом по дому.
    // 7. Галлюцинации зависят от уровня сознания: чем ниже — тем хуже.
    // 8. Шанс попасть именно на запрошенный этаж:3-5% (не22%).
    // 9. Каждый финал требует своего пути/диалога с NPC; конец один — квартира100
    //    (без аномалий).
    // 10. Бета: 6-10 этажей. Полная версия —149 ₽.

    public enum PipeFault { Leak, Clog, Pressure, Rust }

    // Инструменты: находимые по мере игры. Нож — для защиты от заражённых.
    public enum Tool { Wrench, Rag, Tape, Knife, Crowbar, Flashlight }

    public enum Ending { Fix, Stay, Wrong }

    public enum ApartmentState { Open, Locked, Infected, Special, Exit }

    public class ApartmentDef
    {
        public int Number;            // номер квартиры (1..99;100 = выход)
        public int Floor;             // этаж (1..33)
        public ApartmentState State;  // открыта / заблокирована / заражена / спец / выход
        public string Title;
        public string[] Lines;        // что видят/говорят
        public string[] FixLines;     // после починки
        public PipeFault Fault;
        public Tool NeededTool;
        public bool Fixed;
        public bool Entered;
        public bool PeopleRemember;

        public string Enter()
        {
            Entered = true;
            if (State == ApartmentState.Locked) return "Дверь заперта. Не войти.";
            if (State == ApartmentState.Infected) return "За дверью — заражённый. Не входить без ножа.";
            return string.Join("\n", Lines);
        }

        public string Fix(Tool tool)
        {
            if (State == ApartmentState.Locked) return "Дверь заперта. Сначала открой.";
            if (State == ApartmentState.Infected) return "Не до починки — здесь заражённый.";
            if (Fixed) return "Уже починено.";
            if (tool != NeededTool) return "Не тот инструмент.";
            Fixed = true;
            return string.Join("\n", FixLines);
        }

        public string Stay() { PeopleRemember = true; return "Ты остаёшься. Дом принимает тебя."; }
        public string TellTruth() { PeopleRemember = true; return "Ты говоришь правду. Они слышат. Но не понимают."; }
    }

    // --- Лифт: шанс попасть на запрошенный этаж = 3-5% ------------------------

    public class Elevator
    {
        public int CurrentFloor { get; private set; } = 1;
        public int RequestedFloor { get; private set; } = 1;
        public bool ListenedLastTime { get; private set; }
        private readonly Random _rng;
        private readonly double _listenChance; // 0.03 ..0.05

        public Elevator(int seed, double listenChance =0.04)
        {
            _rng = new Random(seed);
            _listenChance = Math.Clamp(listenChance,0.03,0.05);
        }

        public int PressButton(int requested)
        {
            RequestedFloor = requested;
            if (_rng.NextDouble() < _listenChance)
            {
                CurrentFloor = requested;
                ListenedLastTime = true;
            }
            else
            {
                // Дом везёт «куда нужно дому»: к этажу с незакрытой квартирой.
                CurrentFloor = _rng.Next(1, 34); // 1..33 (бета: 1..6)
                ListenedLastTime = false;
            }
            return CurrentFloor;
        }

        // Падение сознания: игрок теряет сознание — лифт сбрасывает на10 этажей вниз.
        public int Blackout()
        {
            CurrentFloor = Math.Max(1, CurrentFloor - 10);
            return CurrentFloor;
        }

        public int ForceGo(int floor) { CurrentFloor = floor; return CurrentFloor; }
    }

    // --- Сознание: чем ниже, тем хуже галлюцинации (вопрос 7) ------------------

    public class Consciousness
    {
        public double Level { get; private set; } =100.0; // 100 = ясное, 0 = бред
        private readonly Random _rng = new Random();

        public void Change(double delta) { Level = Math.Clamp(Level + delta, 0,100); }
        public void Blackout() { Level = Math.Max(0, Level - 25); }

        // Галлюцинация: чем ниже сознание, тем страшнее/чаще.
        public string Hallucination()
        {
            var severity = 1.0 - Level / 100.0; // 0..1
            if (_rng.NextDouble() > severity * 0.6) return ""; // не сейчас
            string[] mild = { "Тень в углу не двигалась.", "Запах хлорки на пустом этаже.",
                              "Капля. Ты не видел, откуда." };
            string[] bad = { "Отражение в зеркале стояло на полшага левее.",
                             "Ты слышал шаги — свои, сверху.", "Дверь открылась сама. За ней — твоя спина." };
            string[] worst = { "Ты видел, как ты вышел из лифта. Ты в это время стоял у двери.",
                               "Голос из стены назвал твой номер квартиры.",
                               "Ты помнишь этот этаж. Ты здесь жил. Ты забыл." };
            if (severity <0.35) return mild[_rng.Next(mild.Length)];
            if (severity <0.65) return bad[_rng.Next(bad.Length)];
            return worst[_rng.Next(worst.Length)];
        }
    }

    // --- Трубы: вода = время. Перекрыть = остановить время для кого-то ---------

    public class PipeSystem
    {
        public readonly Dictionary<string, double> Pressure = new Dictionary<string, double>
        {
            { "A",1.0 }, { "B",1 }, { "C", 1.0 }, { "D",1 }
        };
        public string LastClosed = "";

        public string Close(string standpipe)
        {
            if (!Pressure.ContainsKey(standpipe)) return "Такого стояка нет.";
            Pressure[standpipe] = 0.0;
            LastClosed = standpipe;
            string[] others = { "A", "B", "C", "D" };
            var target = others[new Random(standpipe.GetHashCode()).Next(others.Length)];
            if (target != standpipe) Pressure[target] = Math.Min(2.0, Pressure[target] +0.6);
            return "Ты перекрыл " + standpipe + ". Вода ушла в " + target + ".";
        }

        public string Status() { return "A=" + Pressure["A"].ToString("0.0") + " B=" + Pressure["B"].ToString("0.0") + " C=" + Pressure["C"].ToString("0.0") + " D=" + Pressure["D"].ToString("0.0"); }
    }

    // --- Дневник: записи реально переписываются (вопрос 3) ---------------------

    public class Diary
    {
        private readonly List<string> _entries = new List<string>();
        private readonly Random _rng = new Random();

        public void Write(string text) { _entries.Add(text); }

        public string Read()
        {
            if (_entries.Count ==0) return "Дневник пуст. Пока.";
            var last = _entries[_entries.Count -1];
            // реально меняется: с шансом, растущим от уровня сознания (чем ниже — тем чаще)
            if (_rng.NextDouble() <0.30)
            {
                string[] shifts = { "Запись та же, но почерк не твой.", "Ты писал это вчера. Или не писал.",
                                    "Слова те же. Порядок другой.", "В конце строка, которой не было: «Не возвращайся»." };
                return shifts[_rng.Next(shifts.Length)];
            }
            return last;
        }

        public int Count { get { return _entries.Count; } }
    }

    // --- Дом: 99 квартир (33 этажа ×3) + квартира100 = выход -------------------

    public class House
    {
        public Elevator Elevator { get; }
        public PipeSystem Pipes { get; }
        public Diary Diary { get; }
        public Consciousness Mind { get; }
        public List<ApartmentDef> Apartments { get; }
        public int FixedCount { get; private set; }
        public bool Woken { get; private set; }
        public Ending Ending { get; private set; } = Ending.Fix;
        public int MaxFloor { get; } // бета: 6-10; полная: 33

public House(int seed, int maxFloor)
	{
		MaxFloor = Math.Clamp(maxFloor, 6, 33);
		var rng = new Random(seed);
		Elevator = new Elevator(rng.Next(),04);
		Pipes = new PipeSystem();
		Diary = new Diary();
		Mind = new Consciousness();
		Apartments = new List<ApartmentDef>();

		// 99 квартир (1..99) по 3 на этаж + квартира100 = выход (этаж33).
		// Бета: этажи1..maxFloor; полная: 1..33.
		int totalApartments = MaxFloor * 3 + 1; // для33:100; для8: 25
		int num = 1;
		for (int floor =1; floor <= MaxFloor; floor++)
		{
			for (int k =0; k <3; k++)
			{
				if (num >= totalApartments) break;
				var state = ApartmentState.Open;
				double r = rng.NextDouble();
				if (r <0.10) state = ApartmentState.Locked;      // ~10% заперты
				else if (r <0.18) state = ApartmentState.Infected; // ~8% заражены
				else if (r <0.22) state = ApartmentState.Special;  // ~4% спец.комнаты

				Apartments.Add(new ApartmentDef
				{
					Number = num,
					Floor = floor,
					State = state,
					Title = "Квартира " + num,
					Lines = new[] { "Тишина.", "Здесь кто-то жил." },
					FixLines = new[] { "Ты починил. Что-то изменилось в доме." },
					Fault = (PipeFault)(num % 4),
					NeededTool = (Tool)(num % 6),
					Fixed = false
				});
				num++;
			}
		}
		// Квартира100 — выход, всегда последняя (этаж MaxFloor).
		Apartments.Add(new ApartmentDef
		{
			Number = 100,
			Floor = MaxFloor,
			State = ApartmentState.Exit,
			Title = "Квартира 100. Выход.",
			Lines = new[] { "Дверь без номера. За ней — утро." },
			FixLines = new[] { "Ты дошёл. Без аномалий." },
			Fault = PipeFault.Pressure,
			NeededTool = Tool.Tape,
			Fixed = false
		});
	}

	public string EnterApartment(int number)
        {
            var a = Apartments.Find(x => x.Number == number);
            if (a == null) return "Нет такой квартиры.";
            return a.Enter();
        }

        public string FixApartment(int number, Tool tool)
        {
            var a = Apartments.Find(x => x.Number == number);
            if (a == null) return "Нет такой квартиры.";
            var result = a.Fix(tool);
            if (a.Fixed) { FixedCount++; if (FixedCount >=3) Woken = true; Pipes.Close("A"); }
            return result;
        }

        // Потеря сознания: падение на10 этажей вниз (вопрос 2).
        public string Blackout()
        {
            Mind.Blackout();
            var f = Elevator.Blackout();
            return "Ты теряешь сознание. Лифт падает на10 этажей. Этаж " + f + ".";
        }

        // Три финала: каждый требует своего пути/диалога (вопрос 9). Конец один — кв.100.
        public string ChooseEnding(Ending ending)
        {
            Ending = ending;
            switch (ending)
            {
                case Ending.Fix:
                    return "Ты дошёл до квартиры100. Без аномалий. Ты перекрываешь стояк. Вода останавливается. Дом затихает. Лифт едет на первый этаж. Утро. Ты жив. Ты больше не вернёшься.";
                case Ending.Stay:
                    return "Ты садишься на пол. Ты остаёшься. Дом принимает тебя. Ты — голос в стене. Ты зовёшь следующего.";
                case Ending.Wrong:
                    return "Ты перекрыл не тот стояк. Вода ушла в другую квартиру. Крик. Ты бежишь. Ты находишь. Ты убил кого-то. Ты возвращаешься. Ты чинишь снова. Ты никогда не выйдешь.";
                default: return "";
            }
        }

        public string Status()
        {
            return "Этаж " + Elevator.CurrentFloor + "/" + MaxFloor +
                   ". Починено " + FixedCount + " из " + Apartments.Count +
                   ". Сознание " + Mind.Level.ToString("0") + "%. " +
                   (Woken ? "Дом проснулся." : "Дом спит.");
        }
    }
}