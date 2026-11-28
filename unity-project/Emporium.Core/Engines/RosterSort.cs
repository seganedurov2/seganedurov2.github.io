using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>Порт `rosterSort.ts` — единая сортировка ростера.</summary>
    public static class RosterSort
    {
        public enum RosterSortId
        {
            none,
            name,
            age,
            gender,
            health,
            exhaustion,
            earnings,
            pregnancy,
            idle,
            purchase,
            value
        }

        public sealed class RosterSortOption
        {
            public RosterSortId id;
            public string label = string.Empty;
            public bool descending;
        }

        public static readonly string[] GenderSortOrder = { "women", "men", "trans" };

        public static readonly RosterSortOption[] Options =
        {
            new RosterSortOption { id = RosterSortId.none, label = "Без сортировки", descending = false },
            new RosterSortOption { id = RosterSortId.value, label = "Стоимость на рынке", descending = true },
            new RosterSortOption { id = RosterSortId.pregnancy, label = "Беременность", descending = true },
            new RosterSortOption { id = RosterSortId.health, label = "Здоровье", descending = true },
            new RosterSortOption { id = RosterSortId.earnings, label = "Заработок", descending = true },
            new RosterSortOption { id = RosterSortId.purchase, label = "Неделя покупки", descending = true },
            new RosterSortOption { id = RosterSortId.name, label = "Имя по алфавиту", descending = false },
            new RosterSortOption { id = RosterSortId.gender, label = "Пол", descending = false },
            new RosterSortOption { id = RosterSortId.age, label = "Возраст", descending = false },
            new RosterSortOption { id = RosterSortId.exhaustion, label = "Усталость", descending = true },
            new RosterSortOption { id = RosterSortId.idle, label = "Без работы", descending = true },
        };

        private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

        public static RosterSortOption ById(RosterSortId id)
        {
            return Options.FirstOrDefault(o => o.id == id) ?? Options[0];
        }

        /// <summary>true, если персонал занят на площадке (не «unassigned»).</summary>
        public static bool WorksVenue(string? venue) => !string.IsNullOrEmpty(venue) && venue != "unassigned";

        private static int GenderSortRank(string gender)
        {
            for (var i = 0; i < GenderSortOrder.Length; i++)
            {
                if (GenderSortOrder[i] == gender) return i;
            }
            return GenderSortOrder.Length;
        }

        /// <summary>Приблизительная рыночная стоимость (порт essentials из slaveContractsEngine.marketValueOf).</summary>
        public static int MarketValueOf(Character c)
        {
            // Mirrors TS: quality tier by weighted submission/skill, premium-market base by tier, 0.85..1.15 band.
            var score = (c.submission) * 0.6 + c.skill * 0.4;
            string quality;
            double floor;
            if (score >= 90) { quality = "legendary"; floor = 90; }
            else if (score >= 70) { quality = "high"; floor = 70; }
            else if (score >= 45) { quality = "medium"; floor = 45; }
            else { quality = "low"; floor = 0; }
            var withinTier = Math.Min(1.0, Math.Max(0.0, (score - floor) / (100.0 - floor)));
            var tierPrice = RegionalSlavePricePremium(quality);
            return (int)Math.Round(tierPrice * (0.85 + withinTier * 0.3));
        }

        private static int RegionalSlavePricePremium(string quality)
        {
            // Premium market region 06_north_africa demand 1.0; base + demand*range scaled by quality.
            // TS regionalSlavePrice uses base/quality multipliers; approximate with common tier bands.
            return quality switch
            {
                "legendary" => 12000,
                "high" => 8000,
                "medium" => 5000,
                _ => 2500,
            };
        }

        public static int CharacterSortValue(Character c, RosterSortId mode)
        {
            switch (mode)
            {
                case RosterSortId.age: return c.age;
                case RosterSortId.gender: return GenderSortRank(c.gender);
                case RosterSortId.health: return c.exactHealth;
                case RosterSortId.exhaustion: return c.exactExhaustion;
                case RosterSortId.earnings: return c.pleasureStats?.totalEarnings ?? 0;
                case RosterSortId.pregnancy: return c.pregnancy != null ? c.pregnancy.daysPregnant : -1;
                case RosterSortId.idle: return WorksVenue(c.assignedVenue) ? 0 : 1;
                case RosterSortId.purchase: return c.acquiredWeek ?? 0;
                case RosterSortId.value: return MarketValueOf(c);
                default: return 0;
            }
        }

        public static List<T> SortRoster<T>(IEnumerable<T> roster, RosterSortId mode, bool descending, Func<T, RosterSortId, int> getSortValue, Func<T, string> getName)
        {
            var list = roster.ToList();
            if (mode == RosterSortId.none) return list;
            var dir = descending ? -1 : 1;
            Comparison<T> byName = (a, b) => string.Compare(getName(a), getName(b), true, RuCulture);
            if (mode == RosterSortId.name)
            {
                list.Sort((a, b) => dir * byName(a, b));
                return list;
            }
            list.Sort((a, b) =>
            {
                var cmp = dir * (getSortValue(a, mode).CompareTo(getSortValue(b, mode)));
                return cmp != 0 ? cmp : byName(a, b);
            });
            return list;
        }

        public static List<Character> SortCharacters(IEnumerable<Character> roster, RosterSortId mode, bool descending)
        {
            return SortRoster(roster, mode, descending, CharacterSortValue, c => c.name ?? string.Empty);
        }

        public const string SortControlLabel = "Сменить направление сортировки";
    }
}

