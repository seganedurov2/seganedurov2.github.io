using System;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>Порт `exhaustionEngine.ts` — износ здоровья от смены и апгрейды усталости.</summary>
    public static class ExhaustionEngine
    {
        /// <summary>Сколько HP стоит неделя работы на площадке с учётом усталости.</summary>
        public static int WeeklyHealthWear(string? venue, int exhaustion)
        {
            if (venue == "unassigned")
            {
                var clamped = Math.Max(0, Math.Min(100, exhaustion));
                return -Math.Min(2, clamped / 25);
            }
            var shiftCost = !string.IsNullOrEmpty(venue) && venue != "trade" ? 2 : 1;
            var fatigueCost = Math.Max(0, Math.Min(100, exhaustion)) / 25;
            return shiftCost + fatigueCost;
        }

        public sealed class ExhaustionUpgrade
        {
            public string venueId = string.Empty;
            public string venueName = string.Empty;
            public int level;
            public int maxLevel;
            public int[] costs = Array.Empty<int>();
            public string[] effectDescriptions = Array.Empty<string>();
        }

        public static readonly ExhaustionUpgrade PleasureHouse = new ExhaustionUpgrade
        {
            venueId = "pleasure_house",
            venueName = "Дом удовольствия",
            level = 0,
            maxLevel = 3,
            costs = new[] { 0, 20000, 50000, 100000 },
            effectDescriptions = new[]
            {
                "Стандартное восстановление усталости.",
                "Уровень 1: -15% к накоплению усталости персонала.",
                "Уровень 2: -30% усталости и +15% к восстановлению за смену.",
                "Уровень 3: полный иммунитет к усталости и автоматические смены оздоровления."
            }
        };

        public static readonly ExhaustionUpgrade StripClub = new ExhaustionUpgrade
        {
            venueId = "strip_club",
            venueName = "Стрип-клуб",
            level = 0,
            maxLevel = 3,
            costs = new[] { 0, 25000, 60000, 120000 },
            effectDescriptions = new[]
            {
                "Стандартное восстановление усталости.",
                "Уровень 1: -15% к накоплению усталости танцовщиц.",
                "Уровень 2: -30% усталости и VIP-зона отдыха для гостей.",
                "Уровень 3: полноценная зона отдыха за сценой и нулевое выгорание."
            }
        };

        public static readonly ExhaustionUpgrade BeautySalon = new ExhaustionUpgrade
        {
            venueId = "beauty_salon",
            venueName = "Салон красоты",
            level = 0,
            maxLevel = 3,
            costs = new[] { 0, 15000, 40000, 90000 },
            effectDescriptions = new[]
            {
                "Стандартное управление временем персонала и клиентов.",
                "Уровень 1: оптимизированное расписание (-10% времени на процедуру).",
                "Уровень 2: улучшенная эргономика (-25% времени и расходников).",
                "Уровень 3: мастерское управление спа-комплексом (нулевые затраты времени персонала)."
            }
        };
    }
}
