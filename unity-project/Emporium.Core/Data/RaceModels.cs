using System.Collections.Generic;

namespace Emporium.Core.Data
{
    /// <summary>
    /// Порт моделей гонки из `raceEngine.ts`. Строковые поля (weather/status/owner)
    /// хранятся как в TS-литералах (нижний регистр), чтобы JSON совпадал с веб-сейвом.
    /// </summary>
    public sealed class RaceHorse
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public int form;
        public int fatigue;
        public int doping;
        public string owner = "npc";
        public bool playerOwned;
        public int acquiredWeek;
        public int racesRun;
        public int racesWon;
        public int lifetimeEarnings;
        public string status = "active";
    }

    public sealed class RaceResultEntry
    {
        public double odds;
        public bool placed;
    }

    public sealed class RaceEvent
    {
        public string id = string.Empty;
        public int week;
        public string name = string.Empty;
        public int purse;
        public int entryFee;
        public string weather = "clear";
        public string status = "scheduled";
        public string? winnerId;
        public Dictionary<string, RaceResultEntry>? results;
        public bool dopingScandal;
    }

    public sealed class RaceBet
    {
        public string eventId = string.Empty;
        public string horseId = string.Empty;
        public int amount;
    }

    public sealed class RaceStats
    {
        public int racesTotal;
        public int racesWon;
        public int earnings;
        public int spent;
        public int raceBestPurse;
    }

    public sealed class RaceWeeklyReport
    {
        public int revenue;
        public int expenses;
    }

    public sealed class RaceState
    {
        public List<RaceHorse> horses = new List<RaceHorse>();
        public List<RaceEvent> events = new List<RaceEvent>();
        public RaceBet? activeBet;
        public RaceStats stats = new RaceStats();
        public RaceWeeklyReport? lastWeeklyReport;
    }
}