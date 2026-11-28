using System;
using System.Linq;
using Emporium.Core.Abstractions;
using Emporium.Core.Campaign;
using Emporium.Core.Campaign.Season;
using Emporium.Core.Data;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// Порт app/src/shooter/career.test.ts. Кейсы повторяют TS-тесты один в один:
    /// если формула разошлась при переносе, падает именно здесь.
    /// </summary>
    public class CareerTests
    {
        private static readonly IClock Clock = new FixedClock(TestSupport.FixedNow);

        private static IIdSource Ids() => new DeterministicIdSource();

        // --- settlement -----------------------------------------------------

        [Fact]
        public void Credits_xp_and_currency_appends_history_and_raises_rank()
        {
            var profile = TestSupport.DefaultProfile();
            var before = profile.xp;
            var result = ArenaSeason.AdvanceAfterMatch(profile, TestSupport.Outcome(), Clock, Ids());

            Assert.True(result.xp > 0);
            Assert.True(result.currency > 0);
            Assert.Equal(before + result.xp, result.profile.xp);
            Assert.Equal(profile.currency + result.currency, result.profile.currency);
            Assert.Single(result.profile.matchHistory);
            Assert.Equal(1, result.profile.statistics.matchesPlayed);
            Assert.Equal(1, result.profile.statistics.matchesWon);
            Assert.Equal(result.rankAfter, result.profile.rank);
        }

        [Fact]
        public void Boosters_scale_both_xp_and_currency()
        {
            var profile = TestSupport.DefaultProfile();
            var plain = ArenaSeason.AdvanceAfterMatch(profile, TestSupport.Outcome(), Clock, Ids());
            var boosted = ArenaSeason.AdvanceAfterMatch(
                profile, TestSupport.Outcome(), Clock, Ids(), null, xpBoost: 1.5, currencyBoost: 2);

            Assert.Equal((int)Math.Floor(plain.xp * 1.5 + 0.5), boosted.xp);
            Assert.Equal(plain.currency * 2, boosted.currency);
        }

        [Fact]
        public void A_win_awards_more_xp_than_a_loss()
        {
            var profile = TestSupport.DefaultProfile();
            var win = ArenaSeason.AdvanceAfterMatch(profile, TestSupport.Outcome(result: MatchResult.win), Clock, Ids());
            var loss = ArenaSeason.AdvanceAfterMatch(profile, TestSupport.Outcome(result: MatchResult.loss), Clock, Ids());

            Assert.True(win.xp > loss.xp);
        }

        [Fact]
        public void Season_xp_accumulates_without_touching_the_previous_season()
        {
            var profile = TestSupport.DefaultProfile();
            var season = ArenaSeason.Create(3);

            var first = ArenaSeason.AdvanceAfterMatch(profile, TestSupport.Outcome(), Clock, Ids(), season);
            var second = ArenaSeason.AdvanceAfterMatch(first.profile, TestSupport.Outcome(), Clock, Ids(), first.season);

            Assert.Equal(3, first.season.season);
            Assert.Equal(first.season.seasonXp + second.xp, second.season.seasonXp);
            Assert.Equal(ArenaSeason.RankForSeasonXp(second.season.seasonXp), second.season.seasonRank);
        }

        [Fact]
        public void Recorded_season_rank_never_lowers()
        {
            var season = ArenaSeason.Create();
            season.seasonRank = 7;
            season.seasonXp = Career.XpPerRank[7];

            var result = ArenaSeason.AdvanceAfterMatch(
                TestSupport.DefaultProfile(), TestSupport.Outcome(result: MatchResult.loss), Clock, Ids(), season);

            Assert.Equal(7, result.season.seasonRank);
        }

        // --- ladder ---------------------------------------------------------

        [Fact]
        public void Each_crossed_ladder_step_pays_exactly_once()
        {
            var season = ArenaSeason.Create();
            season.seasonRank = ArenaSeason.RewardLadder[1].rankThreshold;

            var pending = ArenaSeason.PendingRewards(season);
            Assert.NotEmpty(pending);

            var paid = ArenaSeason.MarkRewardsPaid(season, pending.Select(entry => entry.index));
            Assert.Empty(ArenaSeason.PendingRewards(paid));
            Assert.Equal(pending.Count, paid.paidRewards.Count);
        }

        [Fact]
        public void Only_currency_rewards_that_are_still_pending_are_summed()
        {
            var season = ArenaSeason.Create();
            season.seasonRank = ArenaSeason.RewardLadder[0].rankThreshold;

            var expected = ArenaSeason.RewardLadder
                .Where(step => step.rankThreshold <= season.seasonRank && step.value is int)
                .Sum(step => (int)step.value!);

            Assert.Equal(expected, ArenaSeason.RewardCurrency(season));
        }

        [Fact]
        public void Season_rolls_over_after_the_last_week()
        {
            var season = ArenaSeason.Create();
            for (var i = 1; i < Career.SeasonLengthWeeks; i++)
            {
                var step = ArenaSeason.AdvanceWeek(season);
                Assert.False(step.rolledOver);
                season = step.season;
            }
            Assert.Equal(Career.SeasonLengthWeeks, season.week);

            var rollover = ArenaSeason.AdvanceWeek(season);
            Assert.True(rollover.rolledOver);
            Assert.Equal(2, rollover.season.season);
            Assert.Equal(1, rollover.season.week);
            Assert.Equal(0, rollover.season.seasonXp);
            Assert.Empty(rollover.season.paidRewards);
        }

        [Fact]
        public void Finale_tier_is_picked_by_rank()
        {
            Assert.Equal("Новичок сезона", ArenaSeason.FinalePrize(0).tier);
            Assert.Equal("Начинающий боец", ArenaSeason.FinalePrize(3).tier);
            Assert.Equal("Участник финала", ArenaSeason.FinalePrize(6).tier);
            Assert.Equal("Призёр сезона", ArenaSeason.FinalePrize(9).tier);
            Assert.Equal("Чемпион арены", ArenaSeason.FinalePrize(12).tier);
            Assert.Equal("Чемпион арены", ArenaSeason.FinalePrize(99).tier);
        }

        [Fact]
        public void Higher_rank_pays_a_higher_finale_prize()
        {
            int[] ranks = { 0, 3, 6, 9, 12 };
            var prizes = ranks.Select(rank => ArenaSeason.FinalePrize(rank).currency).ToArray();
            for (var i = 1; i < prizes.Length; i++)
            {
                Assert.True(prizes[i] > prizes[i - 1]);
            }
        }

        [Fact]
        public void Finish_season_summarises_the_old_one_and_starts_the_next()
        {
            var season = ArenaSeason.Create(4);
            season.seasonXp = 20000;
            season.seasonRank = 9;
            season.matches = 20;
            season.wins = 12;

            var (next, finale) = ArenaSeason.FinishSeason(season);

            Assert.Equal(4, finale.season);
            Assert.Equal(9, finale.rank);
            Assert.Equal(20, finale.matches);
            Assert.Equal(12, finale.wins);
            Assert.Equal(ArenaSeason.FinalePrize(9).currency, finale.currency);

            Assert.Equal(5, next.season);
            Assert.Equal(1, next.week);
            Assert.Equal(0, next.seasonXp);
            Assert.Equal(0, next.seasonRank);
            Assert.Equal(0, next.matches);
            Assert.Equal(0, next.wins);
            Assert.NotNull(next.lastFinale);
            Assert.Equal(finale.currency, next.lastFinale!.currency);
        }

        // --- challenges -----------------------------------------------------

        [Fact]
        public void Only_objectives_the_match_can_satisfy_advance()
        {
            var wins = TestSupport.Challenge("w", ChallengeObjectiveType.wins, target: 2);
            var matches = TestSupport.Challenge("m", ChallengeObjectiveType.matches, target: 5);
            var modeWins = TestSupport.Challenge(
                "mw", ChallengeObjectiveType.mode_wins, target: 1, mode: MatchMode.battle_royale);

            var after = Career.ApplyMatchToChallenges(
                new[] { wins, matches, modeWins },
                TestSupport.Outcome(mode: MatchMode.team_deathmatch)).ToDictionary(entry => entry.id);

            Assert.Equal(1, after["w"].progress);
            Assert.False(after["w"].completed);
            Assert.Equal(1, after["m"].progress);
            Assert.Equal(0, after["mw"].progress);
        }

        [Fact]
        public void Challenge_completes_and_progress_caps_at_target()
        {
            var binds = TestSupport.Challenge("b", ChallengeObjectiveType.binds, target: 3, progress: 2);
            var after = Career.ApplyMatchToChallenges(new[] { binds }, TestSupport.Outcome(binds: 10)).Single();

            Assert.Equal(3, after.progress);
            Assert.True(after.completed);
        }

        [Fact]
        public void Claimed_challenges_stay_untouched()
        {
            var claimed = TestSupport.Challenge("c", claimed: true, progress: 1);
            var after = Career.ApplyMatchToChallenges(new[] { claimed }, TestSupport.Outcome()).Single();

            Assert.Same(claimed, after);
        }

        [Fact]
        public void Claim_pays_credits_as_well_as_xp()
        {
            var profile = TestSupport.DefaultProfile();
            var done = TestSupport.Challenge(completed: true, currency: 300);
            var result = Career.ClaimChallengeReward(profile, done);

            Assert.Equal(300, result.credits);
            Assert.Equal(profile.currency + 300, result.profile.currency);
        }

        [Fact]
        public void Claim_grants_xp_once_and_only_when_completed()
        {
            var profile = TestSupport.DefaultProfile();
            var done = TestSupport.Challenge(completed: true);

            var first = Career.ClaimChallengeReward(profile, done);
            Assert.Equal(500, first.xp);
            Assert.Equal(profile.xp + 500, first.profile.xp);

            var again = Career.ClaimChallengeReward(profile, TestSupport.Challenge(completed: true, claimed: true));
            Assert.Equal(0, again.xp);

            var incomplete = Career.ClaimChallengeReward(profile, TestSupport.Challenge(completed: false));
            Assert.Equal(0, incomplete.xp);
            Assert.Same(profile, incomplete.profile);
        }

        [Fact]
        public void Generated_boards_start_empty_and_unfinished()
        {
            var ids = Ids();
            var boards = new[]
            {
                Career.GenerateDailyChallenges(ids, Clock),
                Career.GenerateWeeklyChallenges(ids, Clock),
            };

            foreach (var board in boards)
            {
                Assert.NotEmpty(board);
                Assert.All(board, entry =>
                {
                    Assert.Equal(0, entry.progress);
                    Assert.False(entry.completed);
                    Assert.False(entry.claimed);
                });
            }
        }

        [Fact]
        public void Weekly_board_has_three_rows_like_the_typescript_version()
        {
            // В TS стоял `challengeTemplates.slice(0, 3)` — переносим поведение, а не намерение.
            Assert.Equal(3, Career.GenerateWeeklyChallenges(Ids(), Clock).Count);
        }

        // --- rewards math ---------------------------------------------------

        [Fact]
        public void Match_rewards_follow_the_typescript_formula()
        {
            // Победа TDM, 12 очков, 6 убийств, 4 связывания, 1 ревив, 300 c, ранг 1.
            // Эталон снят с TypeScript 0.9.5 (calculateMatchRewards), а не посчитан руками:
            // WIN_R1 {"xp":698,"currency":204}.
            var (xp, currency) = Career.CalculateMatchRewards(TestSupport.Outcome(), currentRank: 1);

            Assert.Equal(698, xp);
            Assert.Equal(204, currency);
        }

        [Fact]
        public void Currency_reward_is_rounded_half_up_like_the_typescript_version()
        {
            // Эталон TS: WIN_LOSS_MVP {"xp":255,"currency":179}. Валюта 175 × 1.02 = 178.5,
            // в JS → 179. Math.Round по умолчанию дал бы 178 (к чётному) — именно эту
            // ошибку повторять нельзя, поэтому и держим этот кейс.
            var (xp, currency) = Career.CalculateMatchRewards(
                TestSupport.Outcome(result: MatchResult.loss, mvp: true, binds: 0, kills: 0, revives: 0, score: 0, duration: 0),
                currentRank: 1);

            Assert.Equal(255, xp);
            Assert.Equal(179, currency);
        }

        /// <summary>
        /// Матрица «7 режимов × 5 рангов» целиком снята с TypeScript 0.9.5
        /// (`calculateMatchRewards`): для каждой пары — один и тот же матч
        /// (победа, 7 очков, 3 убийства, 5 связываний, 2 ревива, 1 захват,
        /// 245 с, MVP). Единственный кейс с ровно .5 уже покрыт выше, но вся
        /// матрица ловит и накопленную дробную ошибку: именно из-за неё
        /// фикстуры недели расходились от прогона к прогону.
        /// </summary>
        [Theory]
        [InlineData(MatchMode.team_deathmatch, 0, 810, 300)]
        [InlineData(MatchMode.team_deathmatch, 1, 826, 306)]
        [InlineData(MatchMode.team_deathmatch, 6, 907, 336)]
        [InlineData(MatchMode.team_deathmatch, 17, 1085, 402)]
        [InlineData(MatchMode.team_deathmatch, 29, 1280, 474)]
        [InlineData(MatchMode.battle_royale, 0, 1215, 450)]
        [InlineData(MatchMode.battle_royale, 1, 1239, 459)]
        [InlineData(MatchMode.battle_royale, 6, 1361, 504)]
        [InlineData(MatchMode.battle_royale, 17, 1628, 603)]
        [InlineData(MatchMode.battle_royale, 29, 1920, 711)]
        [InlineData(MatchMode.capture_flag, 0, 972, 360)]
        [InlineData(MatchMode.capture_flag, 1, 991, 367)]
        [InlineData(MatchMode.capture_flag, 6, 1088, 403)]
        [InlineData(MatchMode.capture_flag, 17, 1302, 482)]
        [InlineData(MatchMode.capture_flag, 29, 1536, 569)]
        [InlineData(MatchMode.control_points, 0, 891, 330)]
        [InlineData(MatchMode.control_points, 1, 909, 337)]
        [InlineData(MatchMode.control_points, 6, 998, 370)]
        [InlineData(MatchMode.control_points, 17, 1194, 442)]
        [InlineData(MatchMode.control_points, 29, 1408, 521)]
        [InlineData(MatchMode.hostage_rescue, 0, 1053, 390)]
        [InlineData(MatchMode.hostage_rescue, 1, 1074, 398)]
        [InlineData(MatchMode.hostage_rescue, 6, 1179, 437)]
        [InlineData(MatchMode.hostage_rescue, 17, 1411, 523)]
        [InlineData(MatchMode.hostage_rescue, 29, 1664, 616)]
        [InlineData(MatchMode.one_vs_all, 0, 1134, 420)]
        [InlineData(MatchMode.one_vs_all, 1, 1156, 428)]
        [InlineData(MatchMode.one_vs_all, 6, 1270, 470)]
        [InlineData(MatchMode.one_vs_all, 17, 1519, 563)]
        [InlineData(MatchMode.one_vs_all, 29, 1792, 664)]
        [InlineData(MatchMode.custom, 0, 648, 240)]
        [InlineData(MatchMode.custom, 1, 661, 245)]
        [InlineData(MatchMode.custom, 6, 726, 269)]
        [InlineData(MatchMode.custom, 17, 868, 322)]
        [InlineData(MatchMode.custom, 29, 1024, 379)]
        public void Reward_matrix_matches_the_typescript_version(MatchMode mode, int rank, int expectedXp, int expectedCurrency)
        {
            var outcome = TestSupport.Outcome(
                mode: mode, score: 7, kills: 3, binds: 5, revives: 2, captures: 1, duration: 245, mvp: true);

            var (xp, currency) = Career.CalculateMatchRewards(outcome, rank);

            Assert.Equal(expectedXp, xp);
            Assert.Equal(expectedCurrency, currency);
        }
    }
}
