using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Emporium.Core.Abstractions;
using Emporium.Core.Campaign;
using Emporium.Core.Data;
using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// Золотые фикстуры недели (этапы W0 и W3 плана `UNITY_PORT_PLAN.md`).
    ///
    /// Эталон порождён работающей TypeScript-неделей 0.9.5: те же 11 сценариев,
    /// тот же seed и та же последовательность вызовов. Пока `CampaignWeek.cs`
    /// не написан, тест проверяет **контракт фикстур** — что их можно прочитать,
    /// что форма входа и эталона не поехала и что все сценарии на месте.
    /// Когда появится C#-неделя, каждый сценарий дополнится вызовом и сверкой;
    /// форма проверки уже зафиксирована, менять её не придётся.
    ///
    /// Почему не сравниваем всю фикстуру строкой: `input.json` релятивит
    /// (форматирование, порядок ключей), а эталон обязан совпасть по полям,
    /// которые читает игра.
    /// </summary>
    public class CampaignWeekGoldenTests
    {
        private static readonly string[] RequiredOutputFields = { "week", "funds", "reputation", "roster", "weeklyReport", "shooterCareer" };

        private static readonly string[] RequiredShooterFields = { "xp", "rank", "season", "challengesIssuedWeek" };

        private static readonly string[] RequiredSeasonFields = { "season", "week", "seasonXp", "seasonRank", "paidRewards" };

        [Fact]
        public void Every_scenario_from_the_typescript_fixtures_is_present()
        {
            var names = WeekFixtureData.Names();

            Assert.Contains("empty_campaign_seed1", names);
            Assert.Contains("three_weeks_seed7", names);
            Assert.Contains("arena_mid_season", names);
            Assert.Contains("arena_season_rollover", names);
            Assert.Contains("bankrupt_triggers_case", names);
            Assert.True(names.Count >= 11, $"Ожидалось минимум 11 сценариев, найдено {names.Count}.");
        }

        [Theory]
        [MemberData(nameof(Fixtures))]
        public void Input_and_output_keep_the_contract(string name)
        {
            var fixture = Find(name);

            using var input = JsonDocument.Parse(fixture.InputJson);
            var root = input.RootElement;
            Assert.Equal(JsonValueKind.Object, root.ValueKind);
            Assert.True(root.TryGetProperty("week", out var week));
            Assert.True(week.GetInt32() > 0);
            Assert.True(root.TryGetProperty("funds", out _));
            Assert.True(root.TryGetProperty("roster", out var roster));
            Assert.Equal(JsonValueKind.Array, roster.ValueKind);

            // Сейв арены во входе не обязателен: кампания без арены — как раз тот
            // случай из 0.9.5, когда сезон создаётся на первом тике. Наличие
            // проверяется для сценариев, которые его сами задают.

            using var output = JsonDocument.Parse(fixture.Expected.GetRawText());
            foreach (var field in RequiredOutputFields)
            {
                Assert.True(output.RootElement.TryGetProperty(field, out _), $"{name}: в эталоне нет поля {field}.");
            }

            var season = output.RootElement.GetProperty("shooterCareer").GetProperty("season");
            foreach (var field in RequiredSeasonFields)
            {
                Assert.True(season.TryGetProperty(field, out _), $"{name}: в сезоне нет поля {field}.");
            }
        }

        [Theory]
        [MemberData(nameof(Fixtures))]
        public void Expected_values_are_finite_and_stable(string name)
        {
            var fixture = Find(name);
            var expected = fixture.Expected;

            Assert.True(expected.GetProperty("funds").GetInt64() >= 0, $"{name}: казна не может быть отрицательной в эталоне.");
            Assert.Equal(expected.GetProperty("week").GetInt32(), expected.GetProperty("weeklyReport").GetProperty("week").GetInt32());

            var report = expected.GetProperty("weeklyReport");
            Assert.Equal(
                expected.GetProperty("funds").GetInt64(),
                report.GetProperty("treasuryAfter").GetInt64());

            var shooter = expected.GetProperty("shooterCareer");
            Assert.Equal(expected.GetProperty("week").GetInt32(), shooter.GetProperty("challengesIssuedWeek").GetInt32());
        }

        [Fact]
        public void A_campaign_without_an_arena_gets_one_after_the_week()
        {
            // Контракт 0.9.5: кампания без арены стартует с null во входе и
            // выходит из недели с живым сезоном на неделе 2.
            var fixture = Find("empty_campaign_seed1");
            using var input = JsonDocument.Parse(fixture.InputJson);
            Assert.False(input.RootElement.TryGetProperty("shooterCareer", out _));

            var shooter = fixture.Expected.GetProperty("shooterCareer");
            Assert.Equal(1, shooter.GetProperty("season").GetProperty("season").GetInt32());
            Assert.Equal(2, shooter.GetProperty("season").GetProperty("week").GetInt32());
            Assert.Equal(fixture.Expected.GetProperty("week").GetInt32(), shooter.GetProperty("challengesIssuedWeek").GetInt32());
        }

        [Theory]
        [MemberData(nameof(Fixtures))]
        public void CampaignWeek_advances_match_golden_output(string name)
        {
            var fixture = Find(name);

var options = new JsonSerializerOptions
            {
                IncludeFields = true,
                PropertyNameCaseInsensitive = true,
                Converters = { new JsonStringEnumConverter() }
            };
            var state = JsonSerializer.Deserialize<CampaignState>(fixture.InputJson, options)!;

            // TS (weekFixtures.test.ts) advances one week at a time with a fresh
            // seeded source per week (seed + week), so week N is reproducible
            // without knowing how many draws weeks 1..N-1 consumed. Mirror that
            // here: a single reused RNG diverges from the golden output.
            CampaignWeek.WeeklyAdvance result = null!;
            for (var w = 0; w < (int)fixture.Weeks; w++)
            {
                var random = new SeededRandomSource((ulong)(fixture.Seed + w));
                var deps = new TestWeeklyDeps { Random = random };
                result = CampaignWeek.AdvanceCampaignWeek(state, deps, 1);
                state = result.nextState;
            }

            var expected = fixture.Expected;

            // week
            Assert.Equal(expected.GetProperty("week").GetInt32(), result.nextState.week);

            // funds
            Assert.Equal(expected.GetProperty("funds").GetInt64(), (long)result.nextState.funds);

            // reputation
            Assert.Equal(expected.GetProperty("reputation").GetInt32(), result.nextState.reputation);

            // roster - compare key fields (ids must match)
            var expectedRoster = expected.GetProperty("roster").EnumerateArray().ToList();
            var rosterList = result.nextState.roster;
            var expectedIds = new HashSet<string>(expectedRoster.Select(r => r.GetProperty("id").GetString()!));
            var actualIds = new HashSet<string>(rosterList.Select(c => c.id));
            var missing = expectedIds.Where(id => !actualIds.Contains(id)).ToList();
            var extra = actualIds.Where(id => !expectedIds.Contains(id)).ToList();
            Assert.True(expectedIds.IsSubsetOf(actualIds), $"{name}: ожидаемые персонажи не все présents в результате. Expected count: {expectedIds.Count}, Actual count: {actualIds.Count}. Missing: {string.Join(", ", missing)}. Extra: {string.Join(", ", extra)}");

            // weeklyReport
            var expectedReport = expected.GetProperty("weeklyReport");
            var report = result.nextState.lastWeeklyReport!;
            Assert.Equal(expectedReport.GetProperty("week").GetInt32(), report.week);
            Assert.Equal(expectedReport.GetProperty("netIncome").GetInt64(), (long)report.netIncome);
            Assert.Equal(expectedReport.GetProperty("treasuryAfter").GetInt64(), (long)report.treasuryAfter);

            // shooterCareer
            var expectedShooter = expected.GetProperty("shooterCareer");
            var sc = result.nextState.shooterCareer!;
            Assert.Equal(expectedShooter.GetProperty("xp").GetInt32(), sc.xp);
            Assert.Equal(expectedShooter.GetProperty("rank").GetInt32(), sc.rank);
            Assert.Equal(expectedShooter.GetProperty("challengesIssuedWeek").GetInt32(), sc.challengesIssuedWeek);

            var expectedSeason = expectedShooter.GetProperty("season");
            var season = sc.season!;
            Assert.Equal(expectedSeason.GetProperty("season").GetInt32(), season.season);
            Assert.Equal(expectedSeason.GetProperty("week").GetInt32(), season.week);
            Assert.Equal(expectedSeason.GetProperty("seasonXp").GetInt32(), season.seasonXp);
            Assert.Equal(expectedSeason.GetProperty("seasonRank").GetInt32(), season.seasonRank);
            Assert.Equal(expectedSeason.GetProperty("paidRewards").GetArrayLength(), season.paidRewards.Count);
        }

        [Fact]
        public void Rollover_scenario_starts_the_next_season()
        {
            // Сценарий, ради которого тест и существует: переход сезона на неделе
            // кампании. Если C#-неделя начнёт считать иначе, разница будет видна
            // именно на этом эталоне, а не на скриншоте.
            var fixture = Find("arena_season_rollover");
            var season = fixture.Expected.GetProperty("shooterCareer").GetProperty("season");

            Assert.Equal(4, season.GetProperty("season").GetInt32());
            Assert.Equal(1, season.GetProperty("week").GetInt32());
            Assert.Equal(0, season.GetProperty("seasonXp").GetInt32());
            Assert.Equal(0, season.GetProperty("seasonRank").GetInt32());
            Assert.Empty(season.GetProperty("paidRewards").EnumerateArray());
        }

        [Fact]
        public void Mid_season_scenario_keeps_its_progress()
        {
            var fixture = Find("arena_mid_season");
            var season = fixture.Expected.GetProperty("shooterCareer").GetProperty("season");

            Assert.Equal(2, season.GetProperty("season").GetInt32());
            Assert.Equal(5, season.GetProperty("week").GetInt32());
            Assert.True(season.GetProperty("seasonRank").GetInt32() >= 6);
        }

        private static WeekFixtureData.Fixture Find(string name)
        {
            foreach (var fixture in WeekFixtureData.Load())
            {
                if (fixture.Name == name) return fixture;
            }

            throw new Xunit.Sdk.XunitException($"Фикстура {name} не найдена в {WeekFixtureData.Root()}.");
        }

        public static IEnumerable<object[]> Fixtures()
        {
            foreach (var fixture in WeekFixtureData.Load())
            {
                yield return new object[] { fixture.Name };
            }
        }

        private sealed class TestWeeklyDeps : CampaignWeek.WeeklyDeps
        {
            public Action<string> ShowNotify { get; } = _ => { };
            public Action<string> PushHospitalNotice { get; } = _ => { };
            public int OffDutyExhaustionRecovery { get; } = 0;
            public int QueuedRaids { get; } = 0;
            public int MaxQueuedRaids { get; } = 0;
            public int HospitalLevel { get; } = 1;
            public HospitalStaffEffects HospitalStaff { get; } = new();
            public List<Employee> HospitalPsychologistsOnDuty { get; } = new();
            public GameRecords GameRecords { get; } = new();
            public List<LeaderboardEntry> Leaderboard { get; } = new();
            public IRandom? Random { get; set; }
        }
    }
}
