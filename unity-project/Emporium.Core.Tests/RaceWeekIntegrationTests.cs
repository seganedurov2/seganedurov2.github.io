using System;
using System.Collections.Generic;
using Emporium.Core.Abstractions;
using Emporium.Core.Campaign;
using Emporium.Core.Data;
using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// R4: гонка идёт в недельном цикле кампании и попадает в фин. отчёт
    /// (revenue.race / expenses.race), не трогая казну (как в вебе).
    /// </summary>
    public class RaceWeekIntegrationTests
    {
        private sealed class Deps : CampaignWeek.WeeklyDeps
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

        [Fact]
        public void Scheduled_race_resolves_and_lands_in_the_report()
        {
            var race = new RaceState
            {
                horses = new List<RaceHorse>
                {
                    new RaceHorse { id = "horse_1_0", name = "Гроза", form = 65, fatigue = 10, owner = "player", playerOwned = true, acquiredWeek = 1, status = "active" }
                },
                events = new List<RaceEvent>
                {
                    new RaceEvent { id = "race_1_1", week = 1, name = "Большой заезд", purse = 10000, entryFee = 500, weather = "clear", status = "scheduled" }
                }
            };

            var state = new CampaignState { week = 0, funds = 100000, race = race };
            var result = CampaignWeek.AdvanceCampaignWeek(state, new Deps { Random = new SeededRandomSource(42) }, 1);

            // Заезд разрешён.
            Assert.NotNull(result.nextState.race);
            Assert.Single(result.nextState.race!.events);
            Assert.Equal("completed", result.nextState.race.events[0].status);
            Assert.Equal("horse_1_0", result.nextState.race.events[0].winnerId);

            // Фин. отчёт: приз игроку + содержание одной лошади.
            Assert.Equal(10000, result.nextState.lastWeeklyReport!.revenue.race);
            Assert.Equal(500, result.nextState.lastWeeklyReport.expenses.race);

            // Казна не тронута гонкой (race не входит в netIncome).
            Assert.Equal(100000, result.nextState.funds);
        }

        [Fact]
        public void Empty_race_state_is_a_noop_for_the_report()
        {
            var state = new CampaignState { week = 0, funds = 100000 };
            var result = CampaignWeek.AdvanceCampaignWeek(state, new Deps { Random = new SeededRandomSource(1) }, 1);

            Assert.NotNull(result.nextState.race);
            Assert.Empty(result.nextState.race!.horses);
            Assert.Equal(0, result.nextState.lastWeeklyReport!.revenue.race);
            Assert.Equal(0, result.nextState.lastWeeklyReport.expenses.race);
            Assert.Equal(100000, result.nextState.funds);
        }
    }
}