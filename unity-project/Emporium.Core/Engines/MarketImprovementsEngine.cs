using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class MarketImprovementEffects
    {
        // Placeholder — filled in when marketImprovementsEngine is ported
    }

    public sealed class MarketImprovementRequest
    {
        public string? id;
        public string? title;
        public string? description;
    }

    public static class MarketImprovementsEngine
    {
        public static MarketImprovementEffects MarketImprovementEffects(Dictionary<string, int> improvements)
        {
            return new MarketImprovementEffects();
        }

        public static MarketImprovementRequest? GenerateMarketImprovementRequest(MarketImprovementRequestInput input)
        {
            return null;
        }
    }

    public sealed class MarketImprovementRequestInput
    {
        public int week;
        public int funds;
        public Dictionary<string, int> marketImprovements = new Dictionary<string, int>();
        public Data.WeeklyFinanceReport? lastWeeklyReport;
    }
}
