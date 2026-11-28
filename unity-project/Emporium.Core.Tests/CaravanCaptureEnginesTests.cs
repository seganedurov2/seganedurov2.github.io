using Emporium.Core.Data;
using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    public class CaravanEngineTests
    {
        [Fact]
        public void Traveling_caravan_decrements_remaining()
        {
            var caravan = new Caravan { weeksRemaining = 3, status = "traveling", investment = 5000 };
            var adv = CaravanEngine.AdvanceCaravan(caravan);
            Assert.Equal(2, adv.Remaining);
            Assert.False(adv.Arrived);
        }

        [Fact]
        public void Last_week_marks_arrival()
        {
            var caravan = new Caravan { weeksRemaining = 1, status = "traveling", investment = 5000 };
            var adv = CaravanEngine.AdvanceCaravan(caravan);
            Assert.Equal(0, adv.Remaining);
            Assert.True(adv.Arrived);
        }

        [Fact]
        public void Arrival_returns_investment()
        {
            var caravan = new Caravan { investment = 12345 };
            Assert.Equal(12345, CaravanEngine.ArrivalFundsDelta(caravan));
        }

        [Fact]
        public void IsTraveling_only_for_traveling_status()
        {
            Assert.True(CaravanEngine.IsTraveling(new Caravan { status = "traveling" }));
            Assert.False(CaravanEngine.IsTraveling(new Caravan { status = "completed" }));
            Assert.False(CaravanEngine.IsTraveling(new Caravan { status = "lost" }));
        }
    }

    public class CaptureOpsEngineTests
    {
        [Fact]
        public void Outbound_op_decrements_remaining()
        {
            var op = new CaptureOperation { weeksRemaining = 2, status = "outbound" };
            var adv = CaptureOpsEngine.AdvanceCaptureOp(op);
            Assert.Equal(1, adv.Remaining);
            Assert.False(adv.Completed);
        }

        [Fact]
        public void Final_week_completes_operation()
        {
            var op = new CaptureOperation { weeksRemaining = 1, status = "outbound" };
            var adv = CaptureOpsEngine.AdvanceCaptureOp(op);
            Assert.Equal(0, adv.Remaining);
            Assert.True(adv.Completed);
        }

        [Fact]
        public void IsOutbound_only_for_outbound_status()
        {
            Assert.True(CaptureOpsEngine.IsOutbound(new CaptureOperation { status = "outbound" }));
            Assert.False(CaptureOpsEngine.IsOutbound(new CaptureOperation { status = "completed" }));
        }
    }
}