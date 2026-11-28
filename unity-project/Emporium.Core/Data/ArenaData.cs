using System;
using System.Collections.Generic;

namespace Emporium.Core.Data
{
    // Порт app/src/shooter/types.ts (профиль карьеры и история матчей).
    // Поля и имена — 1:1 с JSON сейва: Unity пишет и читает тот же формат.

    public enum MatchMode
    {
        team_deathmatch,
        battle_royale,
        capture_flag,
        control_points,
        hostage_rescue,
        one_vs_all,
        custom,
    }

    public enum MatchResult
    {
        win,
        loss,
        draw,
    }

    public sealed class CareerStats
    {
        public int matchesPlayed;
        public int matchesWon;
        public int totalBinds;
        public int totalRevives;
        public int totalCaptures;
        public string favoriteWeapon = string.Empty;
        public MatchMode favoriteMode;
        public double kdRatio;
        public double winRate;
        public int longestBindStreak;

        public CareerStats Clone() => (CareerStats)MemberwiseClone();
    }

    /// <summary>
    /// Оружие в сборке на C# хранится идентификатором: полные конфиги оружия
    /// (WEAPON_DATABASE) переносятся вместе с боевой частью (этап W6), а карьере
    /// от них нужен только id.
    /// </summary>
    public sealed class LoadoutPreset
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string mode = "all";
        public string? primary;
        public string? secondary;
        public string? grenade;
        public string? mine;
        public string? trap;
        public string? melee;
    }

    public sealed class MatchHistoryEntry
    {
        public string matchId = string.Empty;
        public long timestamp;
        public MatchMode mode;
        public string mapId = string.Empty;
        public string team = "alpha";
        public MatchResult result;
        public int score;
        public int kills;
        public int binds;
        public int revives;
        public int captures;
        public int xpEarned;
        public int currencyEarned;
        public bool mvp;
        public double duration;
        public string loadoutUsed = string.Empty;
    }

    public sealed class CareerProfile
    {
        public string playerId = "player_1";
        public int rank = 1;
        public int xp;
        public int currency;
        public List<string> unlockedWeapons = new List<string>();
        public List<string> unlockedAttachments = new List<string>();
        public List<string> unlockedSkins = new List<string>();
        public List<string> unlockedMaps = new List<string>();
        public List<MatchMode> unlockedModes = new List<MatchMode>();
        public CareerStats statistics = new CareerStats();
        public List<LoadoutPreset> loadoutPresets = new List<LoadoutPreset>();
        public List<MatchHistoryEntry> matchHistory = new List<MatchHistoryEntry>();
        public string activeLoadoutId = string.Empty;
    }

    /// <summary>Сводка матча, независимая от 3D-движка (порт `MatchOutcome`).</summary>
    public sealed class MatchOutcome
    {
        public MatchMode mode;
        public string mapId = string.Empty;
        public MatchResult result;
        public int score;
        public int kills;
        public int binds;
        public int revives;
        public int captures;
        /// <summary>Длительность матча в секундах.</summary>
        public double duration;
        public bool mvp;
        public string? loadoutUsed;
    }

    public enum ChallengeKind
    {
        daily,
        weekly,
    }

    public enum ChallengeObjectiveType
    {
        binds,
        kills,
        wins,
        revives,
        captures,
        matches,
        weapon_binds,
        mode_wins,
    }

    public sealed class ChallengeObjective
    {
        public ChallengeObjectiveType type;
        /// <summary>Для `mode_wins` — требуемый режим матча.</summary>
        public MatchMode? mode;
    }

    public enum ChallengeRewardType
    {
        xp,
        currency,
        weapon,
        skin,
    }

    public sealed class Challenge
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string description = string.Empty;
        public ChallengeKind type;
        public ChallengeObjective objective = new ChallengeObjective();
        public int progress;
        public int target;
        public ChallengeRewardType rewardType;
        public int rewardValue;
        public long expiresAt;
        public bool completed;
        public bool claimed;
        /// <summary>Кредиты, выдаваемые вместе с XP (0.9.5+).</summary>
        public int currencyReward;
    }
}
