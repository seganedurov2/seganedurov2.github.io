using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class VenueRequestsResult
    {
        public Dictionary<string, object?> requests = new Dictionary<string, object?>();
    }

    public static class AdministratorEngine
    {
        public static VenueRequestsResult GenerateVenueRequests(VenueRequestInput input)
        {
            return new VenueRequestsResult
            {
                requests = new Dictionary<string, object?>()
            };
        }
    }

    public sealed class VenueRequestInput
    {
        public int week;
        public int funds;
        public Dictionary<string, int> venueCapacity = new Dictionary<string, int>();
        public Data.WeeklyFinanceReport? lastWeeklyReport;
        public Dictionary<string, int> pleasureHouseUpgrades = new Dictionary<string, int>();
        public Dictionary<string, int> stripClubUpgrades = new Dictionary<string, int>();
        public Data.BeautySalonState beautySalon = new Data.BeautySalonState();
        public List<Data.Employee> employees = new List<Data.Employee>();
        public List<Data.AuxiliaryBuildingState> auxiliaryBuildings = new List<Data.AuxiliaryBuildingState>();
        public List<Data.Character> roster = new List<Data.Character>();
        public Data.RestZoneState restZone = new Data.RestZoneState();
    }
}
