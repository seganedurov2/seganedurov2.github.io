using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>
    /// Порт «казны»: чистый доход недели и переход в банкротство.
    /// Формула совпадает с `campaignWeek.ts` (строка netIncome) и вынесена
    /// из `CampaignWeek.AdvanceCampaignWeekCore`, чтобы её можно было
    /// протестировать без полного недельного цикла.
    /// </summary>
    public static class TreasuryEngine
    {
        /// <summary>Компоненты чистого дохода недели (доходы минус расходы).</summary>
        public sealed class NetIncomeInput
        {
            public int venueRevenue;
            public int caravanEarnings;
            public int captureFundsDelta;
            public int contractEarnings;
            public int salonTreatmentRevenue;
            public int wagesPaid;
            public int hospitalUpkeep;
            public int restZoneUpkeep;
            public int staffSlotUpkeep;
            public int buildingsUpkeep;
        }

        public static int ComputeNetIncome(NetIncomeInput input)
        {
            return input.venueRevenue
                + input.caravanEarnings
                + input.captureFundsDelta
                + input.contractEarnings
                + input.salonTreatmentRevenue
                - input.wagesPaid
                - input.hospitalUpkeep
                - input.restZoneUpkeep
                - input.staffSlotUpkeep
                - input.buildingsUpkeep;
        }

        /// <summary>
        /// Банкротство наступает, когда казна уходит в минус и оно ещё не
        /// объявлено. Возвращает новые флаги (isBankrupt, isReceivership).
        /// </summary>
        public static (bool isBankrupt, bool isReceivership) EvaluateBankruptcy(int funds, bool isBankrupt, bool isReceivership)
        {
            if (funds < 0 && !isBankrupt)
            {
                return (true, true);
            }

            return (isBankrupt, isReceivership);
        }
    }
}