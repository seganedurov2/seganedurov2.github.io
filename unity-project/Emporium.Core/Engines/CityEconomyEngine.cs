using System;
using System.Collections.Generic;
using System.Text.Json;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class CityEconomyResult
    {
        public Data.CityEconomyState plan = new Data.CityEconomyState();
        public Data.CityEconomyReport report = new Data.CityEconomyReport();
        public int treasuryDelta;
        public int built;
        public int constructionSpend;
    }

    public static class CityEconomyEngine
    {
        public static CityEconomyResult AdvanceCityEconomy(
            JsonElement? plan,
            int week,
            Func<double> random,
            Data.CityEconomyReport? previousReport)
        {
            return new CityEconomyResult
            {
                plan = new Data.CityEconomyState(),
                report = new Data.CityEconomyReport(),
                treasuryDelta = 0,
                built = 0,
                constructionSpend = 0
            };
        }
    }
}
