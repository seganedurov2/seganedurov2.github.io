using System.Collections.Generic;
using Emporium.Core.Data;
using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// R5: мета-прогресс гонки — lifetime-статистика и достижения
    /// «Первый круг» / «Дерби» (порт `registerRaceWin` + `first_race`/`derby`).
    /// </summary>
    public class RaceMetaEngineTests
    {
        [Fact]
        public void First_win_unlocks_first_race()
        {
            var meta = new MetaProgressState();
            RaceMetaEngine.RegisterRaceWin(meta, 4000);

            Assert.Equal(1, meta.stats.racesWon);
            Assert.Equal(4000, meta.stats.raceEarnings);
            Assert.Equal(4000, meta.stats.raceBestPurse);

            var unlocked = RaceMetaEngine.EvaluateRaceAchievements(meta);
            Assert.Contains("first_race", unlocked);
            Assert.True(meta.achievements.ContainsKey("first_race"));
            Assert.False(meta.achievements.ContainsKey("derby"));
        }

        [Fact]
        public void Big_purse_win_unlocks_derby()
        {
            var meta = new MetaProgressState();
            RaceMetaEngine.RegisterRaceWin(meta, 12000);

            var unlocked = RaceMetaEngine.EvaluateRaceAchievements(meta);
            Assert.Contains("first_race", unlocked);
            Assert.Contains("derby", unlocked);
            Assert.Equal(12000, meta.stats.raceBestPurse);
        }

        [Fact]
        public void Achievements_unlock_once()
        {
            var meta = new MetaProgressState();
            RaceMetaEngine.RegisterRaceWin(meta, 20000);
            RaceMetaEngine.EvaluateRaceAchievements(meta);

            // Повторная неделя с победой не дублирует достижения.
            RaceMetaEngine.RegisterRaceWin(meta, 5000);
            var unlocked = RaceMetaEngine.EvaluateRaceAchievements(meta);
            Assert.Empty(unlocked);
            Assert.Equal(2, meta.stats.racesWon);
            Assert.Equal(25000, meta.stats.raceEarnings);
            Assert.Equal(20000, meta.stats.raceBestPurse);
        }

        [Fact]
        public void Fold_weekly_stats_keeps_best_purse()
        {
            var meta = new MetaProgressState();
            RaceMetaEngine.FoldWeeklyRaceStats(meta, 2, 8000);
            Assert.Equal(2, meta.stats.racesWon);
            Assert.Equal(8000, meta.stats.raceBestPurse);

            // Меньший приз не перетирает лучший.
            RaceMetaEngine.FoldWeeklyRaceStats(meta, 1, 3000);
            Assert.Equal(3, meta.stats.racesWon);
            Assert.Equal(8000, meta.stats.raceBestPurse);
        }

        [Fact]
        public void No_race_keeps_meta_untouched()
        {
            var meta = new MetaProgressState();
            var unlocked = RaceMetaEngine.EvaluateRaceAchievements(meta);
            Assert.Empty(unlocked);
            Assert.Equal(0, meta.stats.racesWon);
            Assert.Empty(meta.achievements);
        }

        [Fact]
        public void Achievement_payload_has_russian_title()
        {
            var meta = new MetaProgressState();
            RaceMetaEngine.RegisterRaceWin(meta, 15000);
            RaceMetaEngine.EvaluateRaceAchievements(meta);

            var derby = meta.achievements["derby"];
            Assert.Equal("Дерби", derby.GetProperty("title").GetString());
            Assert.Equal("derby", derby.GetProperty("id").GetString());
        }
    }
}