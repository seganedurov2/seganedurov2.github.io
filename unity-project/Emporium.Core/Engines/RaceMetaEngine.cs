using System.Collections.Generic;
using System.Text.Json;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>
    /// R5: мета-прогресс гонки — lifetime-статистика (победы, лучший приз,
    /// заработок) и достижения «Первый круг» / «Дерби». Порт `registerRaceWin`
    /// и `first_race`/`derby` из `metaProgressEngine.ts`.
    /// </summary>
    public static class RaceMetaEngine
    {
        /// <summary>Призовой фонд, начиная с которого открывается «Дерби».</summary>
        public const int DerbyPurse = 10000;

        public static readonly (string Id, string Title, string Description)[] Achievements =
        {
            ("first_race", "Первый круг", "Выиграть первый заезд на ипподроме"),
            ("derby", "Дерби", "Выиграть заезд с призовым фондом 10 000 БИН+"),
        };

        /// <summary>Сворачивает недельный вклад гонки в lifetime-статистику.</summary>
        public static void FoldWeeklyRaceStats(MetaProgressState meta, int racesWon, int bestPurse)
        {
            if (racesWon > 0) meta.stats.racesWon += racesWon;
            if (bestPurse > meta.stats.raceBestPurse) meta.stats.raceBestPurse = bestPurse;
        }

        /// <summary>Регистрирует победу в заезде (аналог registerRaceWin).</summary>
        public static void RegisterRaceWin(MetaProgressState meta, int purse)
        {
            meta.stats.racesWon += 1;
            if (purse > 0) meta.stats.raceEarnings += purse;
            if (purse > meta.stats.raceBestPurse) meta.stats.raceBestPurse = purse;
        }

        /// <summary>
        /// Проверяет и разблокирует достижения гонки. Возвращает id новых
        /// достижений (для лога недели).
        /// </summary>
        public static List<string> EvaluateRaceAchievements(MetaProgressState meta)
        {
            var unlocked = new List<string>();
            if (meta.stats.racesWon >= 1 && !meta.achievements.ContainsKey("first_race"))
            {
                meta.achievements["first_race"] = MakeAchievement("first_race", meta.week);
                unlocked.Add("first_race");
            }

            if (meta.stats.raceBestPurse >= DerbyPurse && !meta.achievements.ContainsKey("derby"))
            {
                meta.achievements["derby"] = MakeAchievement("derby", meta.week);
                unlocked.Add("derby");
            }

            return unlocked;
        }

        private static JsonElement MakeAchievement(string id, int week)
        {
            var def = System.Array.Find(Achievements, a => a.Id == id);
            return JsonSerializer.SerializeToElement(new
            {
                id,
                title = def.Title,
                description = def.Description,
                unlockedAtWeek = week
            });
        }
    }
}