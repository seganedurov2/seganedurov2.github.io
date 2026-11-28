using System;
using System.Collections.Generic;
using System.Linq;

namespace Emporium.Core.Engines
{
    public sealed class BuildingDefinition
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string shortDescription = string.Empty;
        public List<string> compatibleSpecialties = new List<string>();
        public List<string>? optionalSpecialties;
        public int requiredEmployees;
        public int constructionCost;
        public List<int> upgradeCosts = new List<int>();
        public int? constructionWeeks;
        public int? upgradeWeeks;
        public int maxLevel;
        public List<string> effectDescriptions = new List<string>();
        public Dictionary<int, BuildingWeeklyEffect> weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>();
    }

    public sealed class BuildingWeeklyEffect
    {
        public int? employeeTrainingBonus;
        public int? employeeMoraleBonus;
        public int? rosterHealthRecovery;
        public int? escortSlots;
        public int? raidRiskReduction;
        public int? raidVictoryBonus;
        public int? guardPosts;
        public int? leadershipRelief;
        public int? scandalRiskReduction;
        public int? auctioneerSaleBonus;
        public int? nurseBonus;
        public int? midwifeBonus;
        public int? bdsmEscapeReduction;
        public int? bdsmTraining;
        public int? upkeep;
        public int? venueRevenueBonusPercent;
        public int? qualityBonusPercent;
        public int? speedBonusPercent;
        public int? riskReductionBonusPercent;
    }

    public static class BuildingsEngine
    {
        public static readonly List<BuildingDefinition> BUILDING_DEFINITIONS = new List<BuildingDefinition>
        {
            new BuildingDefinition
            {
                id = "school",
                name = "Школа",
                shortDescription = "Повышает скорость профессионального обучения сотрудников.",
                compatibleSpecialties = new List<string> { "teacher" },
                requiredEmployees = 1,
                constructionCost = 18000,
                upgradeCosts = new List<int> { 0, 12000, 22000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построена.",
                    "+3 опыта в неделю сотрудникам компании.",
                    "+5 опыта в неделю сотрудникам компании.",
                    "+7 опыта в неделю сотрудникам компании."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { employeeTrainingBonus = 3, speedBonusPercent = 5, upkeep = 100 },
                    [2] = new BuildingWeeklyEffect { employeeTrainingBonus = 5, speedBonusPercent = 10, upkeep = 200 },
                    [3] = new BuildingWeeklyEffect { employeeTrainingBonus = 7, speedBonusPercent = 15, upkeep = 300 }
                }
            },
            new BuildingDefinition
            {
                id = "self_development_center",
                name = "Центр саморазвития",
                shortDescription = "Поддерживает мораль сотрудников и их профессиональный рост.",
                compatibleSpecialties = new List<string> { "coach" },
                requiredEmployees = 1,
                constructionCost = 24000,
                upgradeCosts = new List<int> { 0, 15000, 26000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построен.",
                    "+1 к недельному изменению морали сотрудников.",
                    "+2 к недельному изменению морали сотрудников.",
                    "+3 к недельному изменению морали сотрудникам компании."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { employeeMoraleBonus = 1, speedBonusPercent = 5, upkeep = 150 },
                    [2] = new BuildingWeeklyEffect { employeeMoraleBonus = 2, speedBonusPercent = 10, upkeep = 250 },
                    [3] = new BuildingWeeklyEffect { employeeMoraleBonus = 3, speedBonusPercent = 15, upkeep = 350 }
                }
            },
            new BuildingDefinition
            {
                id = "clinic",
                name = "Клиника",
                shortDescription = "Восстанавливает здоровье персонажей компании.",
                compatibleSpecialties = new List<string> { "clinician" },
                requiredEmployees = 1,
                constructionCost = 28000,
                upgradeCosts = new List<int> { 0, 18000, 30000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построена.",
                    "+2 здоровья в неделю персонажам компании.",
                    "+4 здоровья в неделю персонажам компании.",
                    "+6 здоровья в неделю персонажам компании."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { rosterHealthRecovery = 2, qualityBonusPercent = 5, upkeep = 200 },
                    [2] = new BuildingWeeklyEffect { rosterHealthRecovery = 4, qualityBonusPercent = 10, upkeep = 300 },
                    [3] = new BuildingWeeklyEffect { rosterHealthRecovery = 6, qualityBonusPercent = 15, upkeep = 400 }
                }
            },
            new BuildingDefinition
            {
                id = "hospital",
                name = "Больница",
                shortDescription = "Медсёстры и акушерки принимают роды и лечат пациенток, психолог разбирается с персоналом.",
                compatibleSpecialties = new List<string> { "nurse", "midwife" },
                optionalSpecialties = new List<string> { "psychologist" },
                requiredEmployees = 2,
                constructionCost = 45000,
                upgradeCosts = new List<int> { 0, 30000, 52000 },
                constructionWeeks = 3,
                upgradeWeeks = 3,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построена.",
                    "Уход +10 очков качества, восстановление после родов 2 недели.",
                    "Уход +20 очков качества, открыта операционная палата, восстановление 2–3 недели.",
                    "Уход +32 очка качества, открыта реанимационная палата, восстановление 2–4 недели."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { nurseBonus = 4, midwifeBonus = 6, qualityBonusPercent = 10, upkeep = 300 },
                    [2] = new BuildingWeeklyEffect { nurseBonus = 8, midwifeBonus = 12, qualityBonusPercent = 20, upkeep = 500 },
                    [3] = new BuildingWeeklyEffect { nurseBonus = 12, midwifeBonus = 20, qualityBonusPercent = 32, upkeep = 700 }
                }
            },
            new BuildingDefinition
            {
                id = "caravan_depot",
                name = "Караванная станция",
                shortDescription = "Сопровождающие выходят на маршруты и усиливают экипаж караванов и отрядов при нападениях.",
                compatibleSpecialties = new List<string> { "escort" },
                requiredEmployees = 1,
                constructionCost = 22000,
                upgradeCosts = new List<int> { 0, 16000, 28000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построена.",
                    "1 сопровождающий в экипаже каждой поездки.",
                    "2 сопровождающих в экипаже каждой поездки; риск нападения −12 п.п., шанс победы в бою +6 п.п.",
                    "3 сопровождающих в экипаже каждой поездки; риск нападения −25 п.п., шанс победы в бою +12 п.п."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { escortSlots = 1, riskReductionBonusPercent = 4, upkeep = 150 },
                    [2] = new BuildingWeeklyEffect { escortSlots = 2, raidRiskReduction = 12, raidVictoryBonus = 6, riskReductionBonusPercent = 8, upkeep = 250 },
                    [3] = new BuildingWeeklyEffect { escortSlots = 3, raidRiskReduction = 25, raidVictoryBonus = 12, riskReductionBonusPercent = 12, upkeep = 350 }
                }
            },
            new BuildingDefinition
            {
                id = "guard_post",
                name = "Охранный пост",
                shortDescription = "Охранники усиливают режим содержания и снижают вероятность побега пленных.",
                compatibleSpecialties = new List<string> { "guard" },
                requiredEmployees = 1,
                constructionCost = 20000,
                upgradeCosts = new List<int> { 0, 14000, 26000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построен.",
                    "1 охранник на смене: шанс побега −8 п.п.",
                    "2 охранника на смене: шанс побега −16 п.п.",
                    "3 охранника на смене: шанс побега −24 п.п."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { guardPosts = 1, riskReductionBonusPercent = 4, upkeep = 120 },
                    [2] = new BuildingWeeklyEffect { guardPosts = 2, riskReductionBonusPercent = 8, upkeep = 240 },
                    [3] = new BuildingWeeklyEffect { guardPosts = 3, riskReductionBonusPercent = 12, upkeep = 360 }
                }
            },
            new BuildingDefinition
            {
                id = "bdsm_room",
                name = "БДСМ-комната",
                shortDescription = "Госпожа и мастер работают с рабынями дома удовольствия: воспитывают покорность и исключают побег.",
                compatibleSpecialties = new List<string> { "mistress", "master" },
                optionalSpecialties = new List<string> { "janitor" },
                requiredEmployees = 2,
                constructionCost = 34000,
                upgradeCosts = new List<int> { 0, 20000, 36000 },
                constructionWeeks = 3,
                upgradeWeeks = 3,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построена.",
                    "Воспитание рабынь: +2 покорности в неделю, риск побега −8 п.п.",
                    "Углублённое воспитание: +4 покорности в неделю, риск побега −15 п.п.",
                    "Полный режим: +6 покорности в неделю, риск побега −22 п.п."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { bdsmEscapeReduction = 8, bdsmTraining = 2, riskReductionBonusPercent = 6, upkeep = 180 },
                    [2] = new BuildingWeeklyEffect { bdsmEscapeReduction = 15, bdsmTraining = 4, riskReductionBonusPercent = 12, upkeep = 320 },
                    [3] = new BuildingWeeklyEffect { bdsmEscapeReduction = 22, bdsmTraining = 6, riskReductionBonusPercent = 18, upkeep = 460 }
                }
            },
            new BuildingDefinition
            {
                id = "ceo_office",
                name = "Канцелярия CEO",
                shortDescription = "Секретарь разгружает главного героя, отводя часть накопленного истощения.",
                compatibleSpecialties = new List<string> { "secretary" },
                requiredEmployees = 1,
                constructionCost = 26000,
                upgradeCosts = new List<int> { 0, 17000, 30000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построена.",
                    "Главный герой теряет на 3 очка истощения меньше в неделю.",
                    "Главный герой теряет на 6 очков истощения меньше в неделю.",
                    "Главный герой теряет на 10 очков истощения меньше в неделю."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { leadershipRelief = 3, speedBonusPercent = 5, upkeep = 140 },
                    [2] = new BuildingWeeklyEffect { leadershipRelief = 6, speedBonusPercent = 10, upkeep = 260 },
                    [3] = new BuildingWeeklyEffect { leadershipRelief = 10, speedBonusPercent = 15, upkeep = 380 }
                }
            },
            new BuildingDefinition
            {
                id = "auction_house",
                name = "Аукционный дом",
                shortDescription = "Аукционист повышает выручку с продажи товаров; оценщик — дополнительный пост. Автооценка работает всегда.",
                compatibleSpecialties = new List<string> { "auctioneer" },
                optionalSpecialties = new List<string> { "appraiser" },
                requiredEmployees = 1,
                constructionCost = 32000,
                upgradeCosts = new List<int> { 0, 21000, 36000 },
                constructionWeeks = 3,
                upgradeWeeks = 3,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построен.",
                    "Аукционист: +5% к выручке от продажи товаров.",
                    "Аукционист: +10% к выручке от продажи товаров.",
                    "Аукционист: +15% к выручке от продажи товаров."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { auctioneerSaleBonus = 5, venueRevenueBonusPercent = 5, upkeep = 200 },
                    [2] = new BuildingWeeklyEffect { auctioneerSaleBonus = 10, venueRevenueBonusPercent = 10, upkeep = 350 },
                    [3] = new BuildingWeeklyEffect { auctioneerSaleBonus = 15, venueRevenueBonusPercent = 15, upkeep = 500 }
                }
            },
            new BuildingDefinition
            {
                id = "legal_dept",
                name = "Юридический отдел",
                shortDescription = "Юрист готовит сделки так, чтобы они реже заканчивались скандалом.",
                compatibleSpecialties = new List<string> { "lawyer" },
                requiredEmployees = 1,
                constructionCost = 30000,
                upgradeCosts = new List<int> { 0, 19000, 34000 },
                constructionWeeks = 2,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построен.",
                    "Риск скандала по сделкам с пленными −5 п.п.",
                    "Риск скандала по сделкам с пленными −10 п.п.",
                    "Риск скандала по сделкам с пленными −18 п.п."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { scandalRiskReduction = 5, riskReductionBonusPercent = 6, upkeep = 160 },
                    [2] = new BuildingWeeklyEffect { scandalRiskReduction = 10, riskReductionBonusPercent = 12, upkeep = 280 },
                    [3] = new BuildingWeeklyEffect { scandalRiskReduction = 18, riskReductionBonusPercent = 18, upkeep = 400 }
                }
            },
            new BuildingDefinition
            {
                id = "training_grounds",
                name = "Тренировочные площадки",
                shortDescription = "Тренеры готовят оперативников к аренным боям: снижают истощение, повышают успех связывания, открывают тактики.",
                compatibleSpecialties = new List<string> { "trainer" },
                requiredEmployees = 1,
                constructionCost = 40000,
                upgradeCosts = new List<int> { 0, 25000, 45000 },
                constructionWeeks = 3,
                upgradeWeeks = 2,
                maxLevel = 3,
                effectDescriptions = new List<string>
                {
                    "Не построены.",
                    "Тренер на посту: аренное истощение −15%, успех связывания +10%, доступна тактика «Удерживающий огонь».",
                    "Два тренера: истощение −25%, успех связывания +20%, открыта тактика «Тактический переброс».",
                    "Штаб-квартира тренеров: истощение −35%, успех связывания +30%, открыта тактика «Командирский вызов», бонус к спонсорским контрактам +15%."
                },
                weeklyEffectsByLevel = new Dictionary<int, BuildingWeeklyEffect>
                {
                    [1] = new BuildingWeeklyEffect { qualityBonusPercent = 5, riskReductionBonusPercent = 5, speedBonusPercent = 3, upkeep = 300 },
                    [2] = new BuildingWeeklyEffect { qualityBonusPercent = 10, riskReductionBonusPercent = 10, speedBonusPercent = 6, upkeep = 500 },
                    [3] = new BuildingWeeklyEffect { qualityBonusPercent = 15, riskReductionBonusPercent = 15, speedBonusPercent = 10, venueRevenueBonusPercent = 5, upkeep = 700 }
                }
            }
        };

        public static List<Data.AuxiliaryBuildingState> CreateInitialBuildings()
        {
            return BUILDING_DEFINITIONS.Select(b => new Data.AuxiliaryBuildingState
            {
                id = b.id,
                level = 0,
                assignedEmployeeIds = new List<string?>()
            }).ToList();
        }

        public static BuildingDefinition GetBuildingDefinition(string id)
        {
            var definition = BUILDING_DEFINITIONS.FirstOrDefault(b => b.id == id);
            if (definition == null) throw new Exception($"Unknown building id: {id}");
            return definition;
        }

        public static string GetBuildingStatus(Data.AuxiliaryBuildingState building, List<Data.Employee> employees)
        {
            if (building.level <= 0) return "unbuilt";
            var definition = GetBuildingDefinition(building.id);
            var assigned = building.assignedEmployeeIds
                .Select(id => employees.FirstOrDefault(e => e.id == id))
                .Where(e => e != null && e.status == Data.EmployeeStatus.active && e.assignedBuildingId == building.id && definition.compatibleSpecialties.Contains(e.specialty))
                .ToList();
            return assigned.Count < definition.requiredEmployees ? "unstaffed" : "operating";
        }

        public static (List<Data.AuxiliaryBuildingState> buildings, List<string> completedIds) AdvanceBuildingUpgrades(List<Data.AuxiliaryBuildingState> buildings)
        {
            var completedIds = new List<string>();
            var next = new List<Data.AuxiliaryBuildingState>();
            foreach (var item in buildings)
            {
                var remaining = Math.Max(0, item.upgradeWeeksRemaining ?? 0);
                if (remaining <= 0)
                {
                    if (item.upgradeWeeksRemaining.HasValue)
                    {
                        next.Add(new Data.AuxiliaryBuildingState
                        {
                            id = item.id,
                            level = item.level,
                            assignedEmployeeIds = item.assignedEmployeeIds,
                            upgradeWeeksRemaining = 0,
                            upgradeTargetLevel = null
                        });
                    }
                    else
                    {
                        next.Add(item);
                    }
                    continue;
                }

                if (remaining <= 1)
                {
                    var definition = GetBuildingDefinition(item.id);
                    var targetLevel = Math.Min(definition.maxLevel, Math.Max(item.level + 1, item.upgradeTargetLevel ?? item.level + 1));
                    completedIds.Add(item.id);
                    next.Add(new Data.AuxiliaryBuildingState
                    {
                        id = item.id,
                        level = targetLevel,
                        assignedEmployeeIds = item.assignedEmployeeIds,
                        upgradeWeeksRemaining = 0,
                        upgradeTargetLevel = null
                    });
                }
                else
                {
                    next.Add(new Data.AuxiliaryBuildingState
                    {
                        id = item.id,
                        level = item.level,
                        assignedEmployeeIds = item.assignedEmployeeIds,
                        upgradeWeeksRemaining = remaining - 1,
                        upgradeTargetLevel = item.upgradeTargetLevel
                    });
                }
            }
            return (next, completedIds);
        }

        public static Data.BuildingWeeklyEffects CalculateBuildingWeeklyEffects(List<Data.AuxiliaryBuildingState> buildings, List<Data.Employee> employees)
        {
            var effects = new Data.BuildingWeeklyEffects();

            foreach (var building in buildings)
            {
                if (GetBuildingStatus(building, employees) != "operating") continue;
                var definition = GetBuildingDefinition(building.id);
                var levelEffects = definition.weeklyEffectsByLevel.TryGetValue(building.level, out var eff) ? eff : new BuildingWeeklyEffect();
                effects.operationalBuildingIds.Add(building.id);
                effects.employeeTrainingBonus += levelEffects.employeeTrainingBonus ?? 0;
                effects.employeeMoraleBonus += levelEffects.employeeMoraleBonus ?? 0;
                effects.rosterHealthRecovery += levelEffects.rosterHealthRecovery ?? 0;
                effects.guardStrength += levelEffects.guardPosts ?? 0;
                effects.leadershipRelief += levelEffects.leadershipRelief ?? 0;
                effects.scandalRiskReduction += levelEffects.scandalRiskReduction ?? 0;
                effects.auctioneerSaleBonus += levelEffects.auctioneerSaleBonus ?? 0;
                effects.raidRiskReduction += levelEffects.raidRiskReduction ?? 0;
                effects.raidVictoryBonus += levelEffects.raidVictoryBonus ?? 0;
                effects.nurseBonus += levelEffects.nurseBonus ?? 0;
                effects.midwifeBonus += levelEffects.midwifeBonus ?? 0;
                effects.bdsmEscapeReduction += levelEffects.bdsmEscapeReduction ?? 0;
                effects.bdsmTraining += levelEffects.bdsmTraining ?? 0;
                effects.buildingsUpkeep += levelEffects.upkeep ?? 0;
                effects.venueRevenueBonusPercent += levelEffects.venueRevenueBonusPercent ?? 0;
                effects.qualityBonusPercent += levelEffects.qualityBonusPercent ?? 0;
                effects.speedBonusPercent += levelEffects.speedBonusPercent ?? 0;
                effects.riskReductionBonusPercent += levelEffects.riskReductionBonusPercent ?? 0;
            }

            return effects;
        }

        public static string HealthFromExact(int health)
        {
            if (health > 90) return "Pristine";
            if (health > 75) return "Good";
            if (health > 55) return "Fair";
            if (health > 30) return "Poor";
            return "Critical";
        }

        public static List<Data.Character> ApplyClinicRecovery(List<Data.Character> roster, int recovery)
        {
            if (recovery <= 0) return roster;
            return roster.Select(character =>
            {
                var exactHealth = Math.Min(100, character.exactHealth + recovery);
                return new Data.Character
                {
                    id = character.id,
                    name = character.name,
                    gender = character.gender,
                    region = character.region,
                    regionName = character.regionName,
                    country = character.country,
                    city = character.city,
                    age = character.age,
                    role = character.role,
                    price = character.price,
                    skill = character.skill,
                    loyalty = character.loyalty,
                    image = character.image,
                    model3d = character.model3d,
                    assignedTask = character.assignedTask,
                    assignedVenue = character.assignedVenue,
                    managerialRole = character.managerialRole,
                    managedBy = character.managedBy,
                    acquired = character.acquired,
                    acquiredWeek = character.acquiredWeek,
                    specialty = character.specialty,
                    healthLevel = HealthFromExact(exactHealth),
                    exhaustionLevel = character.exhaustionLevel,
                    exactHealth = exactHealth,
                    exactExhaustion = character.exactExhaustion,
                    headHairStyle = character.headHairStyle,
                    headHairLength = character.headHairLength,
                    facialHairStyle = character.facialHairStyle,
                    pubicHairStyle = character.pubicHairStyle,
                    pubicHairLength = character.pubicHairLength,
                    tanningLevel = character.tanningLevel,
                    skinCondition = character.skinCondition,
                    submission = character.submission,
                    pleasureStats = character.pleasureStats,
                    pregnancy = character.pregnancy,
                    wounds = character.wounds,
                    infertile = character.infertile,
                    fear = character.fear,
                    assimilation = character.assimilation,
                    libido = character.libido,
                    trainedAtEmporium = character.trainedAtEmporium,
                    teachingSkill = character.teachingSkill,
                    charisma = character.charisma,
                    intelligence = character.intelligence,
                    dexterity = character.dexterity,
                    endurance = character.endurance,
                    traits = character.traits,
                    isSlave = character.isSlave,
                    slaveOrigin = character.slaveOrigin,
                    biography = character.biography,
                };
            }).ToList();
        }
    }
}
