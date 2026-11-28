using System;
using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class EmployeeWeekResult
    {
        public List<Data.Employee> employees = new List<Data.Employee>();
        public int wagesPaid;
        public List<string> logs = new List<string>();
        public List<string> expiredEmployeeIds = new List<string>();
        public int renewedContracts;
        public int expiredContracts;
    }

    public static class EmployeesEngine
    {
        public const int BaseEmployeeSlots = 12;
        public const int HiringSlotUpkeepConst = 150;

        public static int HiringSlotUpkeep(int hiringSlots)
        {
            return Math.Max(0, hiringSlots - BaseEmployeeSlots) * HiringSlotUpkeepConst;
        }

        public static EmployeeWeekResult AdvanceEmployeesWeek(
            List<Data.Employee> employees,
            Data.BuildingWeeklyEffects effects,
            int week = 0)
        {
            var wagesPaid = employees.Where(e => e.status == Data.EmployeeStatus.active).Sum(e => e.weeklyWage);
            return new EmployeeWeekResult
            {
                employees = employees,
                wagesPaid = wagesPaid,
                logs = new List<string>(),
                expiredEmployeeIds = new List<string>(),
                renewedContracts = 0,
                expiredContracts = 0
            };
        }
    }
}
