using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>Порт `synergyEngine.ts` — синергии состава площадки.</summary>
    public static class SynergyEngine
    {
        public sealed class SynergyBonus
        {
            public string id = string.Empty;
            public string name = string.Empty;
            public string description = string.Empty;
            public double multiplier;
            public string type = "revenue";
        }

        public sealed class SynergyResult
        {
            public List<SynergyBonus> activeSynergies = new List<SynergyBonus>();
            public double totalRevenueMultiplier = 1.0;
            public double totalEfficiencyMultiplier = 1.0;
        }

        public static SynergyResult CalculateVenueSynergies(IEnumerable<Character> characters)
        {
            var list = characters.ToList();
            var result = new SynergyResult();
            if (list.Count == 0) return result;

            var hasAdmin = list.Any(c => c.managerialRole == "administrator");
            var highSkillCount = list.Count(c => c.skill >= 80);
            if (hasAdmin && highSkillCount >= 2)
            {
                var bonus = new SynergyBonus
                {
                    id = "prof_synergy",
                    name = "Professional Management",
                    description = "An administrator leading high-skill operatives increases efficiency.",
                    multiplier = 1.15,
                    type = "revenue"
                };
                result.activeSynergies.Add(bonus);
                result.totalRevenueMultiplier *= bonus.multiplier;
            }

            var highCharisma = list.Any(c => (c.charisma ?? 0) >= 70);
            var highIntelligence = list.Any(c => (c.intelligence ?? 0) >= 70);
            if (highCharisma && highIntelligence)
            {
                var bonus = new SynergyBonus
                {
                    id = "intel_char_synergy",
                    name = "Perfect Balance",
                    description = "A mix of raw intelligence and high charisma attracts premium clients.",
                    multiplier = 1.10,
                    type = "revenue"
                };
                result.activeSynergies.Add(bonus);
                result.totalRevenueMultiplier *= bonus.multiplier;
            }

            var uniqueRegions = new HashSet<string>(list.Select(c => c.region)).Count;
            if (uniqueRegions >= 3)
            {
                var bonus = new SynergyBonus
                {
                    id = "diversity_synergy",
                    name = "Global Appeal",
                    description = "Diverse origins attract a wider range of international clientele.",
                    multiplier = 1.05,
                    type = "revenue"
                };
                result.activeSynergies.Add(bonus);
                result.totalRevenueMultiplier *= bonus.multiplier;
            }

            var avgLoyalty = list.Average(c => c.loyalty);
            if (avgLoyalty >= 85)
            {
                var bonus = new SynergyBonus
                {
                    id = "loyalty_synergy",
                    name = "Unshakable Trust",
                    description = "High team loyalty reduces operational friction.",
                    multiplier = 1.10,
                    type = "efficiency"
                };
                result.activeSynergies.Add(bonus);
                result.totalEfficiencyMultiplier *= bonus.multiplier;
            }

            return result;
        }
    }
}
