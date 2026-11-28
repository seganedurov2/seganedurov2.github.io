using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    public class TreasuryEngineTests
    {
        [Fact]
        public void NetIncome_sums_revenue_and_subtracts_expenses()
        {
            var net = TreasuryEngine.ComputeNetIncome(new TreasuryEngine.NetIncomeInput
            {
                venueRevenue = 15940,
                caravanEarnings = 5000,
                captureFundsDelta = 0,
                contractEarnings = -13500,
                salonTreatmentRevenue = 2000,
                wagesPaid = 3000,
                hospitalUpkeep = 500,
                restZoneUpkeep = 450,
                staffSlotUpkeep = 0,
                buildingsUpkeep = 0
            });

            Assert.Equal(15940 + 5000 - 13500 + 2000 - 3000 - 500 - 450, net);
        }

        [Fact]
        public void NetIncome_is_zero_for_an_empty_week()
        {
            Assert.Equal(0, TreasuryEngine.ComputeNetIncome(new TreasuryEngine.NetIncomeInput()));
        }

        [Fact]
        public void Bankruptcy_triggers_when_funds_go_negative()
        {
            var (isBankrupt, isReceivership) = TreasuryEngine.EvaluateBankruptcy(-1, false, false);
            Assert.True(isBankrupt);
            Assert.True(isReceivership);
        }

        [Fact]
        public void Bankruptcy_does_not_retrigger_when_already_bankrupt()
        {
            var (isBankrupt, isReceivership) = TreasuryEngine.EvaluateBankruptcy(-100, true, true);
            Assert.True(isBankrupt);
            Assert.True(isReceivership);
        }

        [Fact]
        public void Solvent_campaign_stays_solvent()
        {
            var (isBankrupt, isReceivership) = TreasuryEngine.EvaluateBankruptcy(5000000, false, false);
            Assert.False(isBankrupt);
            Assert.False(isReceivership);
        }
    }
}