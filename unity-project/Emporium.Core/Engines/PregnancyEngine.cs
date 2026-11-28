using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class PregnancyWeekResult
    {
        public List<Data.Character> roster = new List<Data.Character>();
        public List<Data.Dependent> dependents = new List<Data.Dependent>();
        public List<string> logs = new List<string>();
    }

    public static class PregnancyEngine
    {
        public static PregnancyWeekResult AdvancePregnancyWeek(
            List<Data.Character> roster,
            List<Data.Character> restRoster,
            List<Data.Dependent> dependents,
            int week)
        {
            return new PregnancyWeekResult
            {
                roster = roster,
                dependents = dependents,
                logs = new List<string>()
            };
        }
    }
}
