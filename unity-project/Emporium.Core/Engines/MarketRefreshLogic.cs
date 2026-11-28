using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class MarketRefreshResult
    {
        public bool triggered;
        public string message = string.Empty;
        public List<Data.Character> pool = new List<Data.Character>();
    }

    public static class MarketRefreshLogic
    {
        public static MarketRefreshResult TriggerWeeklyMarketRefresh(
            List<Data.Character> marketPool,
            List<string> reservedIds,
            Func<double> random)
        {
            return new MarketRefreshResult
            {
                triggered = false,
                message = string.Empty,
                pool = marketPool
            };
        }
    }
}
