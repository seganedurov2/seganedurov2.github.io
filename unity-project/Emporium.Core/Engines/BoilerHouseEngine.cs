using System;
using System.Collections.Generic;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    public sealed class BoilerHouseWeekResult
    {
        public Data.BoilerHouseState state = new Data.BoilerHouseState();
        public BoilerHouseReport report = new BoilerHouseReport();
    }

    public sealed class BoilerHouseReport
    {
        public int heatProduced;
        public int heatDemand;
        public double coverage;
        public double revenueMultiplier = 1.0;
        public int exhaustionBump;
        public int fuelSpent;
        public int upkeep;
        public int repairCost;
        public int totalCost;
        public double temperature;
        public List<string> brokenBoilers = new List<string>();
        public List<string> repairedBoilers = new List<string>();
        public int autoFuelBought;
        public int autoSpent;
        public List<string> autoStarted = new List<string>();
        public List<string> autoStopped = new List<string>();
        public List<string> logs = new List<string>();
    }

    public sealed class BoilerWeekInput
    {
        public Data.BoilerHouseState state = new Data.BoilerHouseState();
        public int week;
        public int activeVenues;
        public int? funds;
        public Func<double>? random;
    }

    public static class BoilerHouseEngine
    {
        public static readonly List<string> HeatedVenues = new List<string>
        {
            "pleasure_house", "strip_club", "beauty_salon", "bdsm_room", "auction_house"
        };

        public static BoilerHouseWeekResult AdvanceBoilerHouseWeek(BoilerWeekInput input)
        {
            var random = input.random ?? (() => new Random().NextDouble());
            var state = input.state;
            var logs = new List<string>();

            // Heat output from running boilers
            var heatProduced = 0;
            var fuelSpent = 0;
            var upkeep = 0;
            var repairCost = 0;
            var breakdowns = state.breakdowns;

            foreach (var boiler in state.boilers)
            {
                var definition = GetBoilerDefinition(boiler.id);
                upkeep += definition.upkeep;

                if (boiler.status != "running") continue;

                var fuel = GetBoilerFuel(boiler.fuel);
                var wearPenalty = 1.0 - boiler.wear / 200.0;
                var output = (int)Math.Round(
                    definition.power *
                    (boiler.hoursPerWeek / 84.0) *
                    fuel.heatMultiplier *
                    wearPenalty);
                heatProduced += output;

                var fuelDemand = (int)Math.Ceiling((double)fuel.burnPerHour * boiler.hoursPerWeek);
                fuelSpent += fuelDemand * fuel.unitCost;

                // Wear
                var wear = Math.Min(100, boiler.wear + (int)(0.06 * boiler.hoursPerWeek));

                // Breakdown risk
                var risk = fuel.breakdownRisk + wear / 2000.0;
                if (random() < risk)
                {
                    breakdowns += 1;
                    logs.Add($"{definition.name}: АВАРИЯ! Котёл встал на неделю.");
                }
            }

            var heatDemand = input.activeVenues * 20 + 3 * 20;
            var coverage = heatDemand > 0 ? Math.Min(1.0, heatProduced / (double)heatDemand) : 1.0;
            var revenueMultiplier = Math.Round((0.75 + coverage * 0.4) * 100) / 100.0;
            var exhaustionBump = (int)Math.Round((1.0 - coverage) * 8);

            var totalCost = fuelSpent + upkeep + repairCost;

            return new BoilerHouseWeekResult
            {
                state = state,
                report = new BoilerHouseReport
                {
                    heatProduced = heatProduced,
                    heatDemand = heatDemand,
                    coverage = Math.Round(coverage * 100) / 100.0,
                    revenueMultiplier = revenueMultiplier,
                    exhaustionBump = exhaustionBump,
                    fuelSpent = fuelSpent,
                    upkeep = upkeep,
                    repairCost = repairCost,
                    totalCost = totalCost,
                    temperature = state.temperature,
                    autoSpent = 0,
                    logs = logs
                }
            };
        }

        private static BoilerDefinition GetBoilerDefinition(string id) => id switch
        {
            "main" => new BoilerDefinition { id = "main", name = "Главный котёл", power = 60, upkeep = 1200 },
            "reserve" => new BoilerDefinition { id = "reserve", name = "Резервный котёл", power = 45, upkeep = 900 },
            "workshop" => new BoilerDefinition { id = "workshop", name = "Промышленный котёл", power = 80, upkeep = 1800 },
            _ => new BoilerDefinition { id = id, name = id, power = 0, upkeep = 0 }
        };

        private static BoilerFuel GetBoilerFuel(string id) => id switch
        {
            "gas" => new BoilerFuel { id = "gas", unitCost = 90, burnPerHour = 1, heatMultiplier = 1.25, breakdownRisk = 0.01 },
            "bio" => new BoilerFuel { id = "bio", unitCost = 150, burnPerHour = 1, heatMultiplier = 1.4, breakdownRisk = 0.005 },
            _ => new BoilerFuel { id = "coal", unitCost = 40, burnPerHour = 2, heatMultiplier = 1.0, breakdownRisk = 0.02 }
        };
    }

    public sealed class BoilerDefinition
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public int power;
        public int upkeep;
    }

    public sealed class BoilerFuel
    {
        public string id = string.Empty;
        public int unitCost;
        public int burnPerHour;
        public double heatMultiplier;
        public double breakdownRisk;
    }
}
