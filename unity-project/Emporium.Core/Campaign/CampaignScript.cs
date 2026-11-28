using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Campaign
{
    public sealed class ScriptSnapshot
    {
        public int week;
        public int funds;
        public int reputation;
        public int activeVenues;
        public int employees;
        public int dealsCompleted;
        public bool cityHubUnlocked;
        public bool isBankrupt;
    }

    public sealed class ActMilestone
    {
        public int number;
        public string title = string.Empty;
    }

    public sealed class ActMilestones
    {
        public ActMilestone? completedAct;
        public ActMilestone? enteredAct;
    }

    public static class CampaignScript
    {
        public static Data.CampaignScriptState Create(int week = 1) => new Data.CampaignScriptState
        {
            actId = "founding",
            enteredWeek = week
        };

        public static Data.CampaignScriptState Advance(Data.CampaignScriptState? script, int week)
        {
            if (script == null) return Create(week);
            return new Data.CampaignScriptState
            {
                actId = script.actId,
                enteredWeek = script.enteredWeek
            };
        }

        public static ActMilestones GetActMilestones(Data.CampaignScriptState? script, ScriptSnapshot snapshot)
        {
            return new ActMilestones
            {
                completedAct = null,
                enteredAct = null
            };
        }
    }
}
