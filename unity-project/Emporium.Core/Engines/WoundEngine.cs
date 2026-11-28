using System;
using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Abstractions;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>Порт `woundEngine.ts` — ранения, кровотечение и лечение.</summary>
    public static class WoundEngine
    {
        public const int MaxWounds = 2;

        public sealed class WoundLocationMeta
        {
            public string id = string.Empty;
            public string label = string.Empty;
            public double weight;
            public int bleed;
        }

        public static readonly WoundLocationMeta[] WoundLocations =
        {
            new WoundLocationMeta { id = "head", label = "Голова", weight = 1.0, bleed = 9 },
            new WoundLocationMeta { id = "chest", label = "Грудь", weight = 1.4, bleed = 8 },
            new WoundLocationMeta { id = "belly", label = "Живот", weight = 2.0, bleed = 7 },
            new WoundLocationMeta { id = "left_arm", label = "Левая рука", weight = 2.2, bleed = 4 },
            new WoundLocationMeta { id = "right_arm", label = "Правая рука", weight = 2.2, bleed = 4 },
            new WoundLocationMeta { id = "left_leg", label = "Левая нога", weight = 2.4, bleed = 4.5 > 0 ? 4 : 4 },
            new WoundLocationMeta { id = "right_leg", label = "Правая нога", weight = 2.4, bleed = 4 },
        };

        // Precise bleed values matching TS.
        private static readonly Dictionary<string, int> BleedByLocation = new Dictionary<string, int>
        {
            ["head"] = 9,
            ["chest"] = 8,
            ["belly"] = 7,
            ["left_arm"] = 4,
            ["right_arm"] = 4,
            ["left_leg"] = 4, // 4.5 in TS -> rounded in sums via double path below
            ["right_leg"] = 4,
        };

        private static readonly Dictionary<string, double> BleedExact = new Dictionary<string, double>
        {
            ["head"] = 9,
            ["chest"] = 8,
            ["belly"] = 7,
            ["left_arm"] = 4,
            ["right_arm"] = 4,
            ["left_leg"] = 4.5,
            ["right_leg"] = 4.5,
        };

        private static WoundLocationMeta GetLocationMeta(string location)
        {
            foreach (var entry in WoundLocations)
            {
                if (entry.id == location) return entry;
            }
            return WoundLocations[0];
        }

        public static string RollWoundLocation(IRandom random)
        {
            double total = 0;
            foreach (var entry in WoundLocations) total += entry.weight;
            var roll = random.NextDouble() * total;
            foreach (var entry in WoundLocations)
            {
                roll -= entry.weight;
                if (roll <= 0) return entry.id;
            }
            return WoundLocations[WoundLocations.Length - 1].id;
        }

        public static List<Wound> GetWounds(Character character)
        {
            return character.wounds ?? new List<Wound>();
        }

        public static bool IsCriticallyWounded(Character character)
        {
            return GetWounds(character).Count >= MaxWounds;
        }

        public static double GetWoundBleedPerWeek(Character character)
        {
            double sum = 0;
            foreach (var wound in GetWounds(character))
            {
                if (BleedExact.TryGetValue(wound.location, out var bleed)) sum += bleed;
                else sum += GetLocationMeta(wound.location).bleed;
            }
            return sum;
        }

        public sealed class WoundResult
        {
            public Character character = null!;
            public bool fatal;
            public string log = string.Empty;
        }

        public static WoundResult ApplyWound(
            Character character,
            string? location = null,
            int? severity = null,
            int week = 0,
            IRandom? random = null)
        {
            random ??= new RandomSource();
            var loc = location ?? RollWoundLocation(random);
            var sev = Math.Max(1, Math.Min(100, (int)Math.Round(severity ?? (25 + random.NextDouble() * 40))));
            var existing = GetWounds(character).ToList();

            if (existing.Count >= MaxWounds)
            {
                return new WoundResult
                {
                    character = character,
                    fatal = true,
                    log = $"{character.name} получил(а) смертельное третье ранение ({GetLocationMeta(loc).label})."
                };
            }

            var wound = new Wound
            {
                id = $"wound_{week}_{(int)Math.Floor(random.NextDouble() * 1_000_000)}",
                location = loc,
                severity = sev,
                receivedWeek = week
            };
            var next = CloneCharacter(character);
            next.wounds = existing.Concat(new[] { wound }).ToList();
            var meta = GetLocationMeta(loc);

            if (sev >= 100)
            {
                return new WoundResult { character = next, fatal = true, log = $"{character.name} скончал(ась) от критического ранения ({meta.label})." };
            }

            var details = new List<string> { $"{meta.label} — {sev}%" };
            if (loc == "belly" && sev >= 60 && character.gender == "women" && character.infertile != true)
            {
                next.infertile = true;
                details.Add("возможная потеря фертильности");
            }
            if (loc == "head" && sev >= 70)
            {
                next.exhaustionLevel = "Burned Out";
                next.exactExhaustion = 100;
                details.Add("сильное истощение");
            }
            if (loc == "chest" && sev >= 70)
            {
                next.healthLevel = "Critical";
                next.exactHealth = Math.Min(character.exactHealth, 15);
                details.Add("критическое состояние");
            }

            return new WoundResult { character = next, fatal = false, log = $"{character.name} получил(а) ранение: {string.Join(", ", details)}." };
        }

        public sealed class HealWoundResult
        {
            public Character character = null!;
            public bool removed;
            public string log = string.Empty;
        }

        public static HealWoundResult HealWound(
            Character character,
            int amount = 35,
            string? woundId = null,
            bool untreatedBleed = false)
        {
            var wounds = GetWounds(character);
            if (wounds.Count == 0)
            {
                return new HealWoundResult { character = character, removed = false, log = string.Empty };
            }
            var target = wounds.FirstOrDefault(w => woundId != null && w.id == woundId) ?? wounds[0];
            var bleed = untreatedBleed ? GetWoundBleedPerWeek(character) : 0.0;
            var effectiveAmount = amount - bleed;
            var severity = target.severity - (int)Math.Round(effectiveAmount);

            if (severity <= 0)
            {
                var next = CloneCharacter(character);
                next.wounds = wounds.Where(w => w.id != target.id).ToList();
                return new HealWoundResult
                {
                    character = next,
                    removed = true,
                    log = $"{character.name} залечил(а) ранение ({GetLocationMeta(target.location).label}) — травма закрыта."
                };
            }

            var updated = CloneCharacter(character);
            updated.wounds = wounds.Select(w => w.id == target.id ? new Wound { id = w.id, location = w.location, severity = severity, weeksRemaining = w.weeksRemaining, treated = w.treated, receivedWeek = w.receivedWeek } : w).ToList();
            return new HealWoundResult
            {
                character = updated,
                removed = false,
                log = $"{character.name} залечил(а) ранение ({GetLocationMeta(target.location).label}) — осталось {severity}%."
            };
        }

        public static string DescribeWounds(Character character)
        {
            var wounds = GetWounds(character);
            if (wounds.Count == 0) return "Ранений нет";
            return string.Join(", ", wounds.Select(w => $"{GetLocationMeta(w.location).label} ({w.severity}%)"));
        }

        private static Character CloneCharacter(Character c)
        {
            // Shallow clone of the character record fields relevant for wound ops.
            // The campaign model is mutable DTO-style in C# core; we copy key fields to avoid aliasing surprises.
            return new Character
            {
                id = c.id,
                name = c.name,
                gender = c.gender,
                region = c.region,
                regionName = c.regionName,
                country = c.country,
                city = c.city,
                age = c.age,
                role = c.role,
                price = c.price,
                skill = c.skill,
                loyalty = c.loyalty,
                image = c.image,
                model3d = c.model3d,
                assignedTask = c.assignedTask,
                assignedVenue = c.assignedVenue,
                managerialRole = c.managerialRole,
                managedBy = c.managedBy,
                acquired = c.acquired,
                acquiredWeek = c.acquiredWeek,
                specialty = c.specialty,
                healthLevel = c.healthLevel,
                exhaustionLevel = c.exhaustionLevel,
                exactHealth = c.exactHealth,
                exactExhaustion = c.exactExhaustion,
                headHairStyle = c.headHairStyle,
                headHairLength = c.headHairLength,
                facialHairStyle = c.facialHairStyle,
                pubicHairStyle = c.pubicHairStyle,
                pubicHairLength = c.pubicHairLength,
                tanningLevel = c.tanningLevel,
                skinCondition = c.skinCondition,
                submission = c.submission,
                pleasureStats = c.pleasureStats,
                pregnancy = c.pregnancy,
                wounds = c.wounds == null ? null : c.wounds.ToList(),
                infertile = c.infertile,
                fear = c.fear,
                assimilation = c.assimilation,
                libido = c.libido,
                trainedAtEmporium = c.trainedAtEmporium,
                teachingSkill = c.teachingSkill,
                charisma = c.charisma,
                intelligence = c.intelligence,
                dexterity = c.dexterity,
                endurance = c.endurance,
                traits = c.traits == null ? null : c.traits.ToList(),
                isSlave = c.isSlave,
                slaveOrigin = c.slaveOrigin,
                biography = c.biography
            };
        }
    }
}
