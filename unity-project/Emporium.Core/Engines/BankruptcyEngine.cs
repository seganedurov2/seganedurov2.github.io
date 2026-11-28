using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class BankruptcyWeekResult
    {
        public Data.BankruptcyCase? updatedCase;
        public int weeklyFee;
        public bool loanMoratorium;
        public bool resolved;
        public int debtHaircut;
        public int reputationPenalty;
        public List<string> logs = new List<string>();
    }

    public static class BankruptcyEngine
    {
        public static BankruptcyWeekResult AdvanceBankruptcyWeek(Data.BankruptcyCase? case_)
        {
            return new BankruptcyWeekResult
            {
                updatedCase = case_,
                weeklyFee = 0,
                loanMoratorium = false,
                resolved = false,
                debtHaircut = 0,
                reputationPenalty = 0,
                logs = new List<string>()
            };
        }
    }
}
