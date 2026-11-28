using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class HospitalWeekResult
    {
        public List<Data.Character> roster = new List<Data.Character>();
        public List<Data.Dependent> dependents = new List<Data.Dependent>();
        public Data.HospitalState hospital = new Data.HospitalState();
        public int upkeep;
        public List<string> logs = new List<string>();
    }

    public static class HospitalEngine
    {
        public static HospitalWeekResult AdvanceHospitalWeek(
            List<Data.Character> roster,
            List<Data.Dependent> dependents,
            Data.HospitalState hospital,
            HospitalWeekInput input)
        {
            return new HospitalWeekResult
            {
                roster = roster,
                dependents = dependents,
                hospital = hospital,
                upkeep = 0,
                logs = new List<string>()
            };
        }
    }

    public sealed class HospitalWeekInput
    {
        public int week;
        public int hospitalLevel;
        public Data.HospitalStaffEffects staff = new Data.HospitalStaffEffects();
        public HashSet<string> restingCharacterIds = new HashSet<string>();
        public Action<string>? onNotify;
        public Func<double>? random;
    }
}
