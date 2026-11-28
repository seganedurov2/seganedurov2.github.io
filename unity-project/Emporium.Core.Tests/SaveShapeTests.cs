using System.Text.Json;
using Emporium.Core.Data;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// Защита формата сейва: имена полей — публичный контракт с Web-версией.
    /// Если кто-то переименует поле в C#, старые кампании перестанут открываться —
    /// этот тест должен упасть раньше.
    /// </summary>
    public class SaveShapeTests
    {
        // Тот же конвертер, что у живого сейва: тест обязан проверять настоящий
        // формат, а не умолчания System.Text.Json.
        private static readonly JsonSerializerOptions Options = Emporium.Core.Data.SaveJson.Options;

        [Fact]
        public void Career_profile_serialises_with_the_same_field_names_as_the_typescript_save()
        {
            var profile = TestSupport.DefaultProfile();
            using var document = JsonDocument.Parse(JsonSerializer.Serialize(profile, Options));
            var root = document.RootElement;

            foreach (var field in new[]
            {
                "playerId", "rank", "xp", "currency", "unlockedWeapons", "unlockedAttachments",
                "unlockedSkins", "unlockedMaps", "unlockedModes", "statistics", "loadoutPresets",
                "matchHistory", "activeLoadoutId",
            })
            {
                Assert.True(root.TryGetProperty(field, out _), "В сейве нет поля " + field);
            }

            var stats = root.GetProperty("statistics");
            foreach (var field in new[]
            {
                "matchesPlayed", "matchesWon", "totalBinds", "totalRevives", "totalCaptures",
                "favoriteWeapon", "favoriteMode", "kdRatio", "winRate", "longestBindStreak",
            })
            {
                Assert.True(stats.TryGetProperty(field, out _), "В statistics нет поля " + field);
            }
        }

        [Fact]
        public void Match_history_entry_keeps_every_field_the_web_ui_reads()
        {
            var profile = TestSupport.DefaultProfile();
            var result = Emporium.Core.Campaign.Season.ArenaSeason.AdvanceAfterMatch(
                profile,
                TestSupport.Outcome(),
                new Emporium.Core.Abstractions.FixedClock(TestSupport.FixedNow),
                new Emporium.Core.Abstractions.DeterministicIdSource());

            using var document = JsonDocument.Parse(JsonSerializer.Serialize(result.profile.matchHistory[0], Options));
            var root = document.RootElement;

            foreach (var field in new[]
            {
                "matchId", "timestamp", "mode", "mapId", "team", "result", "score", "kills",
                "binds", "revives", "captures", "xpEarned", "currencyEarned", "mvp", "duration", "loadoutUsed",
            })
            {
                Assert.True(root.TryGetProperty(field, out _), "В записи истории нет поля " + field);
            }

            // Режим и результат — enum'ы; в JSON они должны быть строками, как в TS.
            Assert.Equal("team_deathmatch", root.GetProperty("mode").GetString());
            Assert.Equal("win", root.GetProperty("result").GetString());
        }

        [Fact]
        public void Season_state_keeps_the_field_names_the_week_tick_expects()
        {
            var season = TestSupport.Season();
            season.paidRewards.Add(1);

            using var document = JsonDocument.Parse(JsonSerializer.Serialize(season, Options));
            var root = document.RootElement;

            foreach (var field in new[]
            {
                "season", "seasonXp", "seasonRank", "week", "paidRewards", "matches", "wins", "lastFinale",
            })
            {
                Assert.True(root.TryGetProperty(field, out _), "В сезоне нет поля " + field);
            }
        }
    }
}
