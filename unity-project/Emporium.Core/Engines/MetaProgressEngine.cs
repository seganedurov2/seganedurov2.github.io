using System;
using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class GameRecords
    {
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
        public bool ended;
    }

    public sealed class LeaderboardEntry
    {
        public string campaignName = string.Empty;
        public int week;
        public int funds;
        public int reputation;
    }

    public sealed class WeeklyMetaResult
    {
        public Data.MetaProgressState snapshot = new Data.MetaProgressState();
        public Data.MetaProgressState metaProgress = new Data.MetaProgressState();
        public List<string> logs = new List<string>();
        public object goalStatus = "ongoing";
    }

    public static class MetaProgressEngine
    {
        public static readonly Dictionary<string, object> AchievementById = new Dictionary<string, object>();

        public static double PrestigeRevenueMultiplier(int prestigeLevel)
        {
            return 1.0;
        }

        public static WeeklyMetaResult ApplyWeeklyMetaProgress(
            WeeklyMetaInput input,
            int funds,
            List<Data.Employee> employees,
            List<Data.Dependent> dependents,
            Data.WeeklyFinanceReport report,
            MetaStatsDelta statsDelta)
        {
            return new WeeklyMetaResult
            {
                snapshot = new Data.MetaProgressState(),
                metaProgress = input.metaProgress,
                logs = new List<string>(),
                goalStatus = "ongoing"
            };
        }

        public static AchievementEvaluation EvaluateAchievements(
            Data.MetaProgressState metaProgress,
            Data.MetaProgressState snapshot)
        {
            return new AchievementEvaluation
            {
                newlyUnlocked = new List<string>()
            };
        }
    }

    public sealed class WeeklyMetaInput
    {
        public int week;
        public int reputation;
        public bool isBankrupt;
        public List<Data.Character> roster = new List<Data.Character>();
        public List<Data.AuxiliaryBuildingState> auxiliaryBuildings = new List<Data.AuxiliaryBuildingState>();
        public int warehouseLevel;
        public Data.MetaProgressState metaProgress = new Data.MetaProgressState();
    }

    public sealed class MetaStatsDelta
    {
        public int caravansCompleted;
        public int caravansLost;
        public int raidsSurvived;
        public int captureOpsCompleted;
        public int slavesAcquired;
        public int employeesHired;
        public int births;
        public int racesWon;
        public int raceBestPurse;
    }

    public sealed class AchievementEvaluation
    {
        public List<string> newlyUnlocked = new List<string>();
    }
}
