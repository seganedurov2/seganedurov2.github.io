using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class PsychologistWeekResult
    {
        public List<Data.Character> roster = new List<Data.Character>();
        public Data.HospitalState hospital = new Data.HospitalState();
        public Data.RestZoneState state = new Data.RestZoneState();
    }

    public static class PsychologistEngine
    {
        public static PsychologistWeekResult AdvancePsychologistWeek(PsychologistWeekInput input)
        {
            return new PsychologistWeekResult
            {
                roster = input.roster,
                hospital = input.hospital,
                state = input.restZone
            };
        }
    }

    public sealed class PsychologistWeekInput
    {
        public int week;
        public List<Data.Character> roster = new List<Data.Character>();
        public Data.HospitalState hospital = new Data.HospitalState();
        public Data.RestZoneState restZone = new Data.RestZoneState();
        public List<Data.Employee> psychologists = new List<Data.Employee>();
        public Data.HospitalStaffEffects staff = new Data.HospitalStaffEffects();
        public HashSet<string> busyCharacterIds = new HashSet<string>();
        public Action<string>? onNotify;
    }
}
