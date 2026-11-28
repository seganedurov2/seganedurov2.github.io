using System.Collections.Generic;
using Emporium.Core.Abstractions;
using Emporium.Core.Campaign;
using Emporium.Core.Campaign.Season;
using Emporium.Core.Data;

namespace Emporium.Core.Tests
{
    /// <summary>Фикстуры, общие для тестов карьеры и сезона.</summary>
    internal static class TestSupport
    {
        public const long FixedNow = 1763337600000L; // 2025-11-17T00:00:00Z — любая постоянная дата

        public static CareerProfile DefaultProfile()
        {
            var ids = new DeterministicIdSource();
            var clock = new FixedClock(FixedNow);
            return new CareerProfile
            {
                playerId = "p",
                rank = 1,
                xp = 0,
                currency = 10000,
                unlockedWeapons = new List<string>
                {
                    "binder_ar_standard", "binder_pistol_standard", "binder_grenade_standard",
                    "binder_mine_standard", "binder_trap_pressure", "binder_melee_whip",
                },
                unlockedSkins = new List<string> { "skin_digital_camo" },
                unlockedMaps = new List<string> { "arena_classic", "maze_complex" },
                unlockedModes = new List<MatchMode> { MatchMode.team_deathmatch, MatchMode.battle_royale },
                statistics = new CareerStats
                {
                    favoriteWeapon = "binder_ar_standard",
                    favoriteMode = MatchMode.team_deathmatch,
                },
                loadoutPresets = new List<LoadoutPreset>
                {
                    new LoadoutPreset { id = "preset_assault", name = "Assault", primary = "binder_ar_standard" },
                },
                matchHistory = new List<MatchHistoryEntry>(),
                activeLoadoutId = "preset_assault",
            };
        }

        /// <summary>Матч по умолчанию: TDM, победа, 300 секунд — как `outcome()` в TS.</summary>
        public static MatchOutcome Outcome(
            MatchMode mode = MatchMode.team_deathmatch,
            MatchResult result = MatchResult.win,
            int binds = 4,
            int kills = 6,
            int revives = 1,
            int captures = 0,
            int score = 12,
            bool mvp = false,
            double duration = 300)
        {
            return new MatchOutcome
            {
                mode = mode,
                mapId = "arena_classic",
                result = result,
                score = score,
                kills = kills,
                binds = binds,
                revives = revives,
                captures = captures,
                duration = duration,
                mvp = mvp,
            };
        }

        public static Challenge Challenge(
            string id = "c1",
            ChallengeObjectiveType type = ChallengeObjectiveType.wins,
            int target = 2,
            int progress = 0,
            bool completed = false,
            bool claimed = false,
            int xp = 500,
            int currency = 0,
            MatchMode? mode = null)
        {
            return new Challenge
            {
                id = id,
                name = "Test",
                description = string.Empty,
                type = ChallengeKind.daily,
                objective = new ChallengeObjective { type = type, mode = mode },
                progress = progress,
                target = target,
                rewardType = ChallengeRewardType.xp,
                rewardValue = xp,
                expiresAt = 0,
                completed = completed,
                claimed = claimed,
                currencyReward = currency,
            };
        }

        public static ArenaSeasonState Season(int number = 1) => ArenaSeason.Create(number);
    }
}
