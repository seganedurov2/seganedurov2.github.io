using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class GameEvent
    {
        public string id = string.Empty;
        public string? kind;
        public int? cooldownWeeks;
    }

    public static class EventsEngine
    {
        public static GameEvent? GetRandomEventWithAuction(Data.CampaignState state, Func<double> random)
        {
            return null;
        }
    }
}
