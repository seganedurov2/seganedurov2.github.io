using System;
using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Data;
using Emporium.Core.Abstractions;

namespace Emporium.Core.Engines
{
    public sealed class RestZoneWeekResult
    {
        public Data.RestZoneState state = new Data.RestZoneState();
        public List<Data.Character> roster = new List<Data.Character>();
        public List<string> logs = new List<string>();
        public List<string> discharged = new List<string>();
    }

    public static class RestZoneEngine
    {
        public const int RestSeatUpkeep = 150;

        public static int RestZoneWeeklyUpkeep(Data.RestZoneState state)
        {
            return state.seats * RestSeatUpkeep;
        }

        public static RestZoneWeekResult AdvanceRestZoneWeek(
            Data.RestZoneState state,
            List<Data.Character> roster,
            List<Data.Employee> attendants,
            HashSet<string> hospitalPatientIds,
            HashSet<string> busyCharacterIds,
            int week,
            IRandom random)
        {
            return new RestZoneWeekResult
            {
                state = state,
                roster = roster,
                logs = new List<string>(),
                discharged = new List<string>()
            };
        }
    }
}
