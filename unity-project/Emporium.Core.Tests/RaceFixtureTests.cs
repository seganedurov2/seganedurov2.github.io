using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Emporium.Core.Abstractions;
using Emporium.Core.Data;
using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// R2: битовая сверка C# <see cref="RaceEngine"/> с веб-фикстурой
    /// (`unity-project/Fixtures/race/&lt;name&gt;/`). Тот же seed → тот же победитель,
    /// те же выплаты и то же состояние. Пересобрать фикстуры:
    /// `FIXTURES_UPDATE=1 npx vitest run src/raceFixtures.test.ts`.
    /// </summary>
    public class RaceFixtureTests
    {
        private static readonly JsonSerializerOptions Options = SaveJson.Options;

        public sealed class Fixture
        {
            public string Name { get; init; } = string.Empty;
            public int Seed { get; init; }
            public int Week { get; init; }
            public string InputJson { get; init; } = string.Empty;
            public JsonElement Expected { get; init; }
        }

        public static IEnumerable<object[]> Load()
        {
            var root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "unity-project", "Fixtures", "race");
            // AppContext.BaseDirectory дублирует путь вверх; берём рабочий каталог.
            var dir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "unity-project", "Fixtures", "race"));
            if (!Directory.Exists(dir)) dir = root;
            foreach (var name in new[] { "clean_race", "doping_scandal", "future_event" })
            {
                var input = File.ReadAllText(Path.Combine(dir, name, "input.json"));
                var output = File.ReadAllText(Path.Combine(dir, name, "output.json"));
                var meta = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(input)!;
                var fixture = new Fixture
                {
                    Name = name,
                    Seed = meta["seed"].GetInt32(),
                    Week = meta["week"].GetInt32(),
                    InputJson = JsonSerializer.Serialize(meta["state"], Options),
                    Expected = JsonDocument.Parse(output).RootElement
                };
                yield return new object[] { fixture };
            }
        }

        [Theory]
        [MemberData(nameof(Load))]
        public void Race_matches_golden_fixture(Fixture fixture)
        {
            var state = JsonSerializer.Deserialize<RaceState>(fixture.InputJson, Options)!;
            var result = RaceEngine.AdvanceRaceWeek(state, fixture.Week, new SeededRandomSource((ulong)fixture.Seed));

            var e = fixture.Expected;
            Assert.Equal(e.GetProperty("revenue").GetInt32(), result.revenue);
            Assert.Equal(e.GetProperty("expenses").GetInt32(), result.expenses);
            Assert.Equal(e.GetProperty("racesWon").GetInt32(), result.racesWon);
            Assert.Equal(e.GetProperty("bestPurse").GetInt32(), result.bestPurse);

            var st = e.GetProperty("state");
            var horses = st.GetProperty("horses");
            Assert.Equal(horses.GetArrayLength(), result.state.horses.Count);
            for (var i = 0; i < horses.GetArrayLength(); i++)
            {
                var h = horses[i];
                var a = result.state.horses[i];
                Assert.Equal(h.GetProperty("id").GetString(), a.id);
                Assert.Equal(h.GetProperty("racesRun").GetInt32(), a.racesRun);
                Assert.Equal(h.GetProperty("racesWon").GetInt32(), a.racesWon);
                Assert.Equal(h.GetProperty("fatigue").GetInt32(), a.fatigue);
                Assert.Equal(h.GetProperty("doping").GetInt32(), a.doping);
                Assert.Equal(h.GetProperty("lifetimeEarnings").GetInt32(), a.lifetimeEarnings);
                Assert.Equal(h.GetProperty("status").GetString(), a.status);
            }

            var events = st.GetProperty("events");
            Assert.Equal(events.GetArrayLength(), result.state.events.Count);
            for (var i = 0; i < events.GetArrayLength(); i++)
            {
                var ev = events[i];
                var a = result.state.events[i];
                Assert.Equal(ev.GetProperty("id").GetString(), a.id);
                Assert.Equal(ev.GetProperty("status").GetString(), a.status);
                Assert.Equal(ev.GetProperty("winnerId").GetString(), a.winnerId);
                Assert.Equal(ev.GetProperty("dopingScandal").GetBoolean(), a.dopingScandal);

                var results = ev.GetProperty("results");
                // TS-фингерпринт нормализует null results в {}; для незавершённого
                // заезда C# держит null — это эквивалентно пустому набору.
                if (a.results == null)
                {
                    Assert.Empty(results.EnumerateObject());
                    continue;
                }

                Assert.Equal(results.EnumerateObject().Count(), a.results.Count);
                foreach (var prop in results.EnumerateObject())
                {
                    Assert.True(a.results.ContainsKey(prop.Name));
                    var entry = a.results[prop.Name];
                    Assert.Equal(prop.Value.GetProperty("placed").GetBoolean(), entry.placed);
                    Assert.Equal(prop.Value.GetProperty("odds").GetDouble(), entry.odds, 9);
                }
            }

            if (st.TryGetProperty("activeBet", out var bet) && bet.ValueKind != JsonValueKind.Null)
            {
                Assert.NotNull(result.state.activeBet);
                Assert.Equal(bet.GetProperty("eventId").GetString(), result.state.activeBet!.eventId);
                Assert.Equal(bet.GetProperty("horseId").GetString(), result.state.activeBet.horseId);
                Assert.Equal(bet.GetProperty("amount").GetInt32(), result.state.activeBet.amount);
            }
            else
            {
                Assert.Null(result.state.activeBet);
            }

            var stats = st.GetProperty("stats");
            Assert.Equal(stats.GetProperty("racesTotal").GetInt32(), result.state.stats.racesTotal);
            Assert.Equal(stats.GetProperty("racesWon").GetInt32(), result.state.stats.racesWon);
            Assert.Equal(stats.GetProperty("earnings").GetInt32(), result.state.stats.earnings);
            Assert.Equal(stats.GetProperty("spent").GetInt32(), result.state.stats.spent);
            Assert.Equal(stats.GetProperty("raceBestPurse").GetInt32(), result.state.stats.raceBestPurse);

            var report = st.GetProperty("lastWeeklyReport");
            Assert.NotNull(result.state.lastWeeklyReport);
            Assert.Equal(report.GetProperty("revenue").GetInt32(), result.state.lastWeeklyReport!.revenue);
            Assert.Equal(report.GetProperty("expenses").GetInt32(), result.state.lastWeeklyReport.expenses);
        }
    }
}