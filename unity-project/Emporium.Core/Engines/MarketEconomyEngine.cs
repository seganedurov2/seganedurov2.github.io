using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class MarketDynamicsResult
    {
        public Dictionary<string, double> nextDemand = new Dictionary<string, double>();
        public Dictionary<string, int> nextStanding = new Dictionary<string, int>();
    }

    public static class MarketEconomyEngine
    {
        public static MarketDynamicsResult DecayMarketDynamics(
            Dictionary<string, double> demand,
            Dictionary<string, int> standing)
        {
            return new MarketDynamicsResult
            {
                nextDemand = new Dictionary<string, double>(demand),
                nextStanding = new Dictionary<string, int>(standing)
            };
        }
    }
}
