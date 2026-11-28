using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class ExpansionEventContext
    {
        public int week;
        public int funds;
        public int reputation;
        public string actId = string.Empty;
        public List<Data.Employee> employees = new List<Data.Employee>();
        public List<Data.AuxiliaryBuildingState> auxiliaryBuildings = new List<Data.AuxiliaryBuildingState>();
        public List<string> recentEventIds = new List<string>();
        public Dictionary<string, int> eventCooldowns = new Dictionary<string, int>();
    }

    public static class ExpansionEventsEngine
    {
        public static object? ChooseExpansionEvent(ExpansionEventContext context, List<string> seenIds, Func<double> random)
        {
            return null;
        }

        public static Data.CampaignState ApplyDeferredExpansionEffects(Data.CampaignState state)
        {
            return state;
        }
    }
}
