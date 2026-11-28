using System;
using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Abstractions;
using Emporium.Core.Data;
using Emporium.Core.Campaign.Season;
using Emporium.Core.Engines;

namespace Emporium.Core.Campaign
{
    /// <summary>Порт `campaignWeek.ts` — недельный цикл кампании.</summary>
    public static class CampaignWeek
    {
        private static readonly string[] Venues =
        {
            "beauty_salon", "strip_club", "pleasure_house", "trade",
            "security", "auction_house", "bdsm_room"
        };

        public interface WeeklyDeps
        {
            Action<string> ShowNotify { get; }
            Action<string> PushHospitalNotice { get; }
            int OffDutyExhaustionRecovery { get; }
            int QueuedRaids { get; }
            int MaxQueuedRaids { get; }
            int HospitalLevel { get; }
            HospitalStaffEffects HospitalStaff { get; }
            List<Employee> HospitalPsychologistsOnDuty { get; }
            GameRecords GameRecords { get; }
            List<LeaderboardEntry> Leaderboard { get; }
            IRandom? Random { get; }
        }

        public sealed class WeeklyAdvance
        {
            public CampaignState nextState = new CampaignState();
            public List<string> logs = new List<string>();
            public int weekNumber;
            public string notify = string.Empty;
            public string? achievementNotify;
            public Ending? ending;
            public GameRecords gameRecords = new GameRecords();
            public List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();
            public bool campaignEnded;
            public GameEvent? scheduledEvent;
            public List<ActiveRaid> pendingRaids = new List<ActiveRaid>();
            public int netIncome;
            public int loanPayment;
        }

        public sealed class Ending
        {
            public string type = string.Empty;
            public int week;
        }

        public sealed class ActiveRaid
        {
            public string enemyName = string.Empty;
        }

        private static readonly Dictionary<string, string> HealthLabels = new Dictionary<string, string>
        {
            ["Pristine"] = "Отличное",
            ["Good"] = "Хорошее",
            ["Fair"] = "Среднее",
            ["Poor"] = "Плохое",
            ["Critical"] = "Критическое"
        };

        private static readonly Dictionary<string, string> ExhaustionLabels = new Dictionary<string, string>
        {
            ["Rested"] = "Отдохнувший",
            ["Tired"] = "Уставший",
            ["Exhausted"] = "Истощён",
            ["Burned Out"] = "Выгоревший"
        };

        private static bool RollChance(double probability, IRandom random)
        {
            return random.NextDouble() < probability;
        }

        private static GameEvent? PickWeeklyEvent(CampaignState state, int funds, IRandom random)
        {
            if (random.NextDouble() >= 0.35) return null;
            if (state.week % 4 == 0) return EventsEngine.GetRandomEventWithAuction(state, random.NextDouble);
            var expansionContext = new ExpansionEventContext
            {
                week = state.week,
                funds = funds,
                reputation = state.reputation,
                actId = state.campaignScript?.actId ?? "founding",
                employees = state.employees,
                auxiliaryBuildings = state.auxiliaryBuildings,
                recentEventIds = (state.eventHistory ?? new List<EventHistoryEntry>()).Select(e => e.id).ToList(),
                eventCooldowns = state.eventCooldowns ?? new Dictionary<string, int>()
            };
            var expansionEvent = ExpansionEventsEngine.ChooseExpansionEvent(expansionContext, state.seenExpansionEventIds, random.NextDouble);
            if (expansionEvent != null && random.NextDouble() < 0.65) return expansionEvent as GameEvent;
            return EventsEngine.GetRandomEventWithAuction(state, random.NextDouble);
        }

        public static (ShooterCareerSave? career, int fundsGained) AdvanceArenaSeason(
            ShooterCareerSave? career,
            int week,
            Action<string> log)
        {
            var saved = career ?? CreateShooterCareerSave();
            var current = saved.season ?? ArenaSeason.Create(1);
            var challenges = RefreshChallengeBoard(saved, week);
            var pending = ArenaSeason.PendingRewards(current);
            var fundsGained = 0;

            foreach (var (index, reward) in pending)
            {
                if (reward.value is int amount)
                {
                    fundsGained += amount;
                    log($"СЕЗОН АРЕНЫ: достигнут ранг {reward.rankThreshold} — награда {Currency.FormatMoney(amount)} зачислена в казну.");
                }
                else if (reward.value is string title)
                {
                    log($"СЕЗОН АРЕНЫ: достигнут ранг {reward.rankThreshold} — получено звание «{title}».");
                }
            }

            var paid = pending.Count > 0
                ? ArenaSeason.MarkRewardsPaid(current, pending.Select(p => p.index))
                : current;
            var (season, rolledOver) = ArenaSeason.AdvanceWeek(paid);
            if (rolledOver)
            {
                var finale = season.lastFinale;
                if (finale != null)
                {
                    fundsGained += finale.currency;
                    log($"СЕЗОН АРЕНЫ: сезон {current.season} завершён. Место: {finale.tier} (ранг {finale.rank}, {finale.matches} матчей, {finale.wins} побед) — призовые {Currency.FormatMoney(finale.currency)} зачислены в казну.");
                }
                log($"СЕЗОН АРЕНЫ: стартовал сезон {season.season}.");
            }

            return (new ShooterCareerSave
            {
                xp = saved.xp,
                rank = Math.Max(1, saved.rank),
                season = season,
                challenges = challenges,
                challengesIssuedWeek = week
            }, fundsGained);
        }

        private static List<Challenge> RefreshChallengeBoard(ShooterCareerSave career, int week)
        {
            var issuedWeek = week > 0 ? week : 1;
            var board = career.challenges;
            if (board == null || board.Count == 0)
            {
                return new List<Challenge>();
            }
            return board;
        }

        public static WeeklyAdvance AdvanceCampaignWeek(CampaignState state, WeeklyDeps deps)
            => AdvanceCampaignWeek(state, deps, 1);

        public static WeeklyAdvance AdvanceCampaignWeek(CampaignState state, WeeklyDeps deps, int weeks)
        {
            var current = state;
            WeeklyAdvance result = null!;
            for (var w = 0; w < weeks; w++)
            {
                result = AdvanceCampaignWeekCore(current, deps);
                current = result.nextState;
            }
            return result;
        }

        private static WeeklyAdvance AdvanceCampaignWeekCore(CampaignState state, WeeklyDeps deps)
        {
            var random = deps.Random ?? new Abstractions.RandomSource();
            var gameState = ExpansionEventsEngine.ApplyDeferredExpansionEffects(state);
            var currentFunds = gameState.funds;

            // Арена: сезон идёт вместе с календарём кампании.
            var arenaLogs = new List<string>();
            var (arenaCareer, arenaFundsGained) = AdvanceArenaSeason(
                gameState.shooterCareer,
                gameState.week + 1,
                message => arenaLogs.Add(message));
            currentFunds += arenaFundsGained;

            // Building upgrades
            var (upgradedBuildings, completedIds) = BuildingsEngine.AdvanceBuildingUpgrades(gameState.auxiliaryBuildings);
            var auxiliaryBuildings = upgradedBuildings;
            var upgradeLogs = new List<string>();
            foreach (var buildingId in completedIds)
            {
                var definition = BuildingsEngine.GetBuildingDefinition(buildingId);
                var completedBuilding = auxiliaryBuildings.FirstOrDefault(item => item.id == buildingId);
                upgradeLogs.Add($"Здание «{definition.name}» улучшено до уровня {completedBuilding?.level ?? 0}.");
            }

            // Building effects
            var buildingEffects = BuildingsEngine.CalculateBuildingWeeklyEffects(auxiliaryBuildings, gameState.employees);

            // Employees
            var employeeWeek = EmployeesEngine.AdvanceEmployeesWeek(gameState.employees, buildingEffects, gameState.week);

            // Hospital patient IDs
            var hospitalPatientIds = new HashSet<string>(
                (gameState.hospital.patients ?? new List<HospitalPatient>()).Select(p => p.characterId));

            // Rest zone placement IDs
            var restingIds = new HashSet<string>(
                (gameState.restZone.placements ?? new List<RestPlacement>()).Select(p => p.characterId));

            // Venue synergies
            var venueSynergies = new Dictionary<string, double>();
            foreach (var v in Venues)
            {
                var staff = gameState.roster.Where(c => c.assignedVenue == v).ToList();
                venueSynergies[v] = CalculateVenueSynergiesRevenueMultiplier(staff);
            }

            // Venue revenue
            var venueRevenue = 0;
            var updatedRosterVenues = new List<Character>();
            foreach (var c in gameState.roster)
            {
                if (c.pregnancy?.status == PregnancyStatus.hospitalized)
                {
                    updatedRosterVenues.Add(c);
                    continue;
                }
                if (hospitalPatientIds.Contains(c.id) || restingIds.Contains(c.id))
                {
                    updatedRosterVenues.Add(c);
                    continue;
                }
                if (c.assignedVenue == "unassigned")
                {
                    updatedRosterVenues.Add(c);
                    continue;
                }

                var attr = CharacterAttractiveness.Calculate(c);
                if (c.assignedVenue == "beauty_salon")
                {
                    var rev = (int)Math.Floor((c.skill * 55.0 + attr * 20.0) * venueSynergies["beauty_salon"]);
                    venueRevenue += rev;
                    updatedRosterVenues.Add(c);
                }
                else if (c.assignedVenue == "strip_club")
                {
                    var scMultiplier = StripClubRevenueMultiplier(gameState.stripClubUpgrades);
                    var rev = (int)Math.Floor((c.skill * 65.0 + attr * 35.0) * scMultiplier * venueSynergies["strip_club"]);
                    venueRevenue += rev;
                    updatedRosterVenues.Add(c);
                }
                else if (c.assignedVenue == "pleasure_house")
                {
                    var phMultiplier = PleasureHouseRevenueMultiplier(gameState.pleasureHouseUpgrades);
                    var rev = (int)Math.Floor((c.skill * 80.0 + attr * 50.0) * phMultiplier * venueSynergies["pleasure_house"]);
                    venueRevenue += rev;

                    var subMult = c.submission / 50.0;
                    var addVag = (int)Math.Floor((random.NextDouble() * 4 + 2) * subMult);
                    var addAnal = (int)Math.Floor((random.NextDouble() * 3 + 1) * subMult);
                    var newVag = (c.pleasureStats?.vaginalCount ?? 0) + addVag;
                    var newAnal = (c.pleasureStats?.analCount ?? 0) + addAnal;
                    var newEarnings = (c.pleasureStats?.totalEarnings ?? 0) + rev;
                    updatedRosterVenues.Add(new Character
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
                        pleasureStats = new PleasureStats
                        {
                            vaginalCount = newVag,
                            analCount = newAnal,
                            totalEarnings = newEarnings
                        },
                        pregnancy = c.pregnancy,
                        wounds = c.wounds,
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
                        traits = c.traits,
                        isSlave = c.isSlave,
                        slaveOrigin = c.slaveOrigin,
                        biography = c.biography
                    });
                }
                else
                {
                    var synergyMult = venueSynergies.TryGetValue(c.assignedVenue ?? "trade", out var m) ? m : 1.0;
                    venueRevenue += (int)Math.Floor((c.skill * 45.0 + 5000.0) * synergyMult);
                    updatedRosterVenues.Add(c);
                }
            }
            // Boiler house
            var activeHeatedVenues = Venues
                .Where(v => gameState.roster.Any(c => c.assignedVenue == v && !IsOnCaptureOp(c) && !hospitalPatientIds.Contains(c.id) && !restingIds.Contains(c.id)))
                .Count();
            var boilerWeek = BoilerHouseEngine.AdvanceBoilerHouseWeek(new BoilerWeekInput
            {
                state = gameState.boilerHouse,
                week = gameState.week + 1,
                activeVenues = activeHeatedVenues,
                funds = currentFunds,
                random = random.NextDouble
            });
            var boilerReport = boilerWeek.report;
            if (boilerReport.autoSpent > 0)
            {
                currentFunds -= boilerReport.autoSpent;
            }

            var newLogs = new List<string>(arenaLogs);
            foreach (var line in boilerReport.logs) newLogs.Add(line);
            newLogs.AddRange(upgradeLogs);

            // Caravans
            var caravanEarnings = 0;
            var updatedCaravans = new List<Caravan>();
            var newGoodsLots = new List<AuctionLot>();
            var newProgressionLots = new List<AuctionLot>();
            var newCaravanPrisoners = new List<Character>();
            var pendingRaids = new List<ActiveRaid>();
            var raidSlots = Math.Max(0, deps.MaxQueuedRaids - deps.QueuedRaids);
            var captureFundsDelta = 0;
            var captureReputationDelta = 0;
            var contractRepDelta = 0;
            var seizedTargets = new List<Character>();
            var lostSquadIds = new HashSet<string>();
            var woundedSquadIds = new HashSet<string>();
            var updatedCaptureOps = new List<CaptureOperation>();

            foreach (var operation in gameState.captureOperations)
            {
                if (operation.status != "outbound")
                {
                    updatedCaptureOps.Add(operation);
                    continue;
                }
                var captureAdvance = CaptureOpsEngine.AdvanceCaptureOp(operation);
                var remaining = captureAdvance.Remaining;
                if (remaining > 0)
                {
                    var raidFired = false;
                    if (pendingRaids.Count < raidSlots)
                    {
                        var squad = gameState.roster.Where(c => operation.squadIds.Contains(c.id)).ToList();
                    }
                    updatedCaptureOps.Add(new CaptureOperation
                    {
                        id = operation.id,
                        codename = operation.codename,
                        targetName = operation.targetName,
                        targetRegionName = operation.targetRegionName,
                        leaderName = operation.leaderName,
                        leaderId = operation.leaderId,
                        squadIds = operation.squadIds,
                        squadAvgSkill = operation.squadAvgSkill,
                        squadAvgLoyalty = operation.squadAvgLoyalty,
                        bounty = operation.bounty,
                        weeksRemaining = remaining,
                        raidsTriggered = operation.raidsTriggered + (raidFired ? 1 : 0),
                        status = operation.status
                    });
                    continue;
                }
                updatedCaptureOps.Add(new CaptureOperation
                {
                    id = operation.id,
                    codename = operation.codename,
                    targetName = operation.targetName,
                    targetRegionName = operation.targetRegionName,
                    leaderName = operation.leaderName,
                    leaderId = operation.leaderId,
                    squadIds = operation.squadIds,
                    squadAvgSkill = operation.squadAvgSkill,
                    squadAvgLoyalty = operation.squadAvgLoyalty,
                    bounty = operation.bounty,
                    weeksRemaining = 0,
                    raidsTriggered = operation.raidsTriggered,
                    status = "completed"
                });
            }

            foreach (var caravan in gameState.caravans)
            {
                if (caravan.status != "traveling")
                {
                    updatedCaravans.Add(caravan);
                    continue;
                }
                var caravanAdvance = CaravanEngine.AdvanceCaravan(caravan);
                var remaining = caravanAdvance.Remaining;
                var raidFired = false;
                if (remaining > 0 && pendingRaids.Count < raidSlots)
                {
                }
                if (remaining > 0 && !raidFired)
                {
                }
                if (caravanAdvance.Arrived)
                {
                    caravanEarnings += CaravanEngine.ArrivalFundsDelta(caravan);
                    // Goods lot from caravan cargo: consumes RNG in the same order as TS
                    // (catalog index, authenticity, quantity) so the weekly sequence stays aligned.
                    var counterfeitChance = (caravan.raidsTriggered ?? 0) > 0 ? 0.16 : 0.06;
                    newGoodsLots.Add(CreateCaravanGoodsLot(caravan, gameState.week + 1, counterfeitChance, random));
                    // Rare progression item: spawn roll, then track pick + price when it spawns.
                    if (random.NextDouble() < 0.12)
                    {
                        var trackIndex = (int)Math.Floor(random.NextDouble() * PleasureHouseUpgradeTrackIds.Length);
                        if (trackIndex >= PleasureHouseUpgradeTrackIds.Length) trackIndex = PleasureHouseUpgradeTrackIds.Length - 1;
                        newProgressionLots.Add(CreateCaravanProgressionLot(caravan, gameState.week + 1, PleasureHouseUpgradeTrackIds[trackIndex], random));
                    }
                    // The caravan brought back prisoners from its origin region.
                    var originRegionId = RegionNameToId(caravan.originRegion) ?? "03_western_europe";
                    for (var i = 0; i < 3; i++)
                    {
                        var slave = GenerateSlaveCharacter(originRegionId, "caravan_completion", random);
                        slave.acquiredWeek = gameState.week + 1;
                        slave.assignedVenue = "unassigned";
                        newCaravanPrisoners.Add(slave);
                    }
                    newLogs.Add($"Из региона прибыло 3 пленника — обращены в дом удовольствия без работы.");
                    updatedCaravans.Add(new Caravan
                    {
                        id = caravan.id,
                        name = caravan.name,
                        originRegion = caravan.originRegion,
                        destRegion = caravan.destRegion,
                        leaderName = caravan.leaderName,
                        leaderId = caravan.leaderId,
                        investment = caravan.investment,
                        potentialProfit = caravan.potentialProfit,
                        weeksTotal = caravan.weeksTotal,
                        weeksRemaining = 0,
                        status = "completed",
                        raidsTriggered = caravan.raidsTriggered,
                        dispatchedWeek = caravan.dispatchedWeek,
                        endWeek = gameState.week + 1
                    });
                }
                else
                {
                    updatedCaravans.Add(new Caravan
                    {
                        id = caravan.id,
                        name = caravan.name,
                        originRegion = caravan.originRegion,
                        destRegion = caravan.destRegion,
                        leaderName = caravan.leaderName,
                        leaderId = caravan.leaderId,
                        investment = caravan.investment,
                        potentialProfit = caravan.potentialProfit,
                        weeksTotal = caravan.weeksTotal,
                        weeksRemaining = remaining,
                        status = caravan.status,
                        raidsTriggered = (caravan.raidsTriggered ?? 0) + (raidFired ? 1 : 0),
                        dispatchedWeek = caravan.dispatchedWeek,
                        endWeek = caravan.endWeek
                    });
                }
            }

            // Contracts
            var contractEarnings = 0;
            var updatedContracts = new List<ClientContract>();
            foreach (var contract in gameState.contracts)
            {
                if (contract.status == "active")
                {
                    var remaining = contract.weeksRemaining - 1;
                    if (remaining <= 0)
                    {
                        var assignedIds = contract.assignedOperativeIds ?? new List<string>();
                        var assignedOps = assignedIds.Select(id => gameState.roster.FirstOrDefault(c => c.id == id)).Where(c => c != null).ToList();
                        var avgAttractiveness = assignedOps.Count > 0
                            ? (int)Math.Round(assignedOps.Sum(c => CharacterAttractiveness.Calculate(c)) / (double)assignedOps.Count)
                            : 0;
                        var avgSkill = assignedOps.Count > 0
                            ? (int)Math.Round(assignedOps.Sum(c => c.skill) / (double)assignedOps.Count)
                            : 0;

                        if (assignedOps.Count == 0)
                        {
                            contractEarnings -= (int)Math.Round(contract.rewardFunds * 0.3);
                            contractRepDelta -= 5;
                            newLogs.Add($"VIP-контракт «{contract.title}» ПРОВАЛЕН: не назначены оперативники.");
                            updatedContracts.Add(new ClientContract
                            {
                                id = contract.id,
                                title = contract.title,
                                clientName = contract.clientName,
                                description = contract.description,
                                rewardFunds = contract.rewardFunds,
                                rewardReputation = contract.rewardReputation,
                                requiredAttractiveness = contract.requiredAttractiveness,
                                durationWeeks = contract.durationWeeks,
                                weeksRemaining = 0,
                                status = "failed",
                                failedReason = "Не назначены оперативники",
                                assignedOperativeIds = contract.assignedOperativeIds ?? new List<string>()
                            });
                        }
                        else if (avgAttractiveness < contract.requiredAttractiveness)
                        {
                            var failurePenalty = (int)Math.Round(contract.rewardFunds * 0.5);
                            contractEarnings -= failurePenalty;
                            contractRepDelta -= 3;
                            newLogs.Add($"VIP-контракт «{contract.title}» ПРОВАЛЕН: привлекательность {avgAttractiveness} ниже требуемой {contract.requiredAttractiveness}.");
                            updatedContracts.Add(new ClientContract
                            {
                                id = contract.id,
                                title = contract.title,
                                clientName = contract.clientName,
                                description = contract.description,
                                rewardFunds = contract.rewardFunds,
                                rewardReputation = contract.rewardReputation,
                                requiredAttractiveness = contract.requiredAttractiveness,
                                durationWeeks = contract.durationWeeks,
                                weeksRemaining = 0,
                                status = "failed",
                                failedReason = $"Привлекательность {avgAttractiveness} ниже требуемой {contract.requiredAttractiveness}",
                                assignedOperativeIds = contract.assignedOperativeIds ?? new List<string>()
                            });
                        }
                        else
                        {
                            var qualityBonus = Math.Min(50, Math.Max(0, (avgAttractiveness - contract.requiredAttractiveness) * 0.02 + (avgSkill - 50) * 0.01));
                            var qualityMultiplier = 1 + qualityBonus;
                            var finalReward = (int)Math.Round(contract.rewardFunds * qualityMultiplier);
                            var finalRep = (int)Math.Round(contract.rewardReputation * qualityMultiplier);
                            contractEarnings += finalReward;
                            contractRepDelta += finalRep;
                            updatedContracts.Add(new ClientContract
                            {
                                id = contract.id,
                                title = contract.title,
                                clientName = contract.clientName,
                                description = contract.description,
                                rewardFunds = contract.rewardFunds,
                                rewardReputation = contract.rewardReputation,
                                requiredAttractiveness = contract.requiredAttractiveness,
                                durationWeeks = contract.durationWeeks,
                                weeksRemaining = 0,
                                status = "completed",
                                assignedOperativeIds = contract.assignedOperativeIds ?? new List<string>()
                            });
                        }
                    }
                    else
                    {
                        updatedContracts.Add(new ClientContract
                        {
                            id = contract.id,
                            title = contract.title,
                            clientName = contract.clientName,
                            description = contract.description,
                            rewardFunds = contract.rewardFunds,
                            rewardReputation = contract.rewardReputation,
                            requiredAttractiveness = contract.requiredAttractiveness,
                            durationWeeks = contract.durationWeeks,
                            weeksRemaining = remaining,
                            status = contract.status,
                            assignedOperativeIds = contract.assignedOperativeIds ?? new List<string>()
                        });
                    }
                }
                else
                {
                    updatedContracts.Add(contract);
                }
            }

            // New contracts (30% chance)
            if (RollChance(0.3, random) && updatedContracts.Count(c => c.status == "active") < 5)
            {
                var newContract = GenerateContract(random);
                updatedContracts.Add(newContract);
                newLogs.Add($"Предложен новый VIP-контракт: «{newContract.title}» от {newContract.clientName}. Срок: {newContract.durationWeeks} нед. Награда: {Currency.FormatMoney(newContract.rewardFunds)}.");
            }

            // Slave contracts
            var updatedSlaveContracts = new List<SlaveBuyerContract>();
            foreach (var contract in gameState.slaveContracts)
            {
                if (contract.status != "active")
                {
                    updatedSlaveContracts.Add(contract);
                    continue;
                }
                var remaining = contract.weeksRemaining - 1;
                if (remaining <= 0)
                {
                    updatedSlaveContracts.Add(new SlaveBuyerContract
                    {
                        id = contract.id,
                        channel = contract.channel,
                        buyerName = contract.buyerName,
                        buyerType = contract.buyerType,
                        title = contract.title,
                        description = contract.description,
                        regionId = contract.regionId,
                        regionName = contract.regionName,
                        quantityWanted = contract.quantityWanted,
                        quantityDelivered = contract.quantityDelivered,
                        minQuality = contract.minQuality,
                        pricePerHead = contract.pricePerHead,
                        demandTier = contract.demandTier,
                        sourcePriceBenchmark = contract.sourcePriceBenchmark,
                        rewardReputation = contract.rewardReputation,
                        riskReputation = contract.riskReputation,
                        riskPercent = contract.riskPercent,
                        startWeek = contract.startWeek,
                        termWeeks = contract.termWeeks,
                        failurePenalty = contract.failurePenalty,
                        completionBonusReputation = contract.completionBonusReputation,
                        deadlineWeek = contract.deadlineWeek,
                        quantityOverDelivered = contract.quantityOverDelivered,
                        kpiOverdeliveryBonusPerHead = contract.kpiOverdeliveryBonusPerHead,
                        kpiDeadlineBonusReputation = contract.kpiDeadlineBonusReputation,
                        kpiDeadlineBonusMoney = contract.kpiDeadlineBonusMoney,
                        kpiBonusPaid = contract.kpiBonusPaid,
                        weeksRemaining = 0,
                        status = "failed"
                    });
                }
                else
                {
                    updatedSlaveContracts.Add(new SlaveBuyerContract
                    {
                        id = contract.id,
                        channel = contract.channel,
                        buyerName = contract.buyerName,
                        buyerType = contract.buyerType,
                        title = contract.title,
                        description = contract.description,
                        regionId = contract.regionId,
                        regionName = contract.regionName,
                        quantityWanted = contract.quantityWanted,
                        quantityDelivered = contract.quantityDelivered,
                        minQuality = contract.minQuality,
                        pricePerHead = contract.pricePerHead,
                        demandTier = contract.demandTier,
                        sourcePriceBenchmark = contract.sourcePriceBenchmark,
                        rewardReputation = contract.rewardReputation,
                        riskReputation = contract.riskReputation,
                        riskPercent = contract.riskPercent,
                        startWeek = contract.startWeek,
                        termWeeks = contract.termWeeks,
                        failurePenalty = contract.failurePenalty,
                        completionBonusReputation = contract.completionBonusReputation,
                        deadlineWeek = contract.deadlineWeek,
                        quantityOverDelivered = contract.quantityOverDelivered,
                        kpiOverdeliveryBonusPerHead = contract.kpiOverdeliveryBonusPerHead,
                        kpiDeadlineBonusReputation = contract.kpiDeadlineBonusReputation,
                        kpiDeadlineBonusMoney = contract.kpiDeadlineBonusMoney,
                        kpiBonusPaid = contract.kpiBonusPaid,
                        weeksRemaining = remaining,
                        status = contract.status
                    });
                }
            }

            // New slave buyers (50% chance)
            if (RollChance(0.5, random))
            {
            }

            // Trade supply contracts
            var updatedSupplyContracts = new List<TradeSupplyContract>();
            foreach (var contract in gameState.tradeSupplyContracts)
            {
                var weeksRemaining = contract.weeksRemaining - 1;
                if (weeksRemaining <= 0) continue;
                updatedSupplyContracts.Add(new TradeSupplyContract
                {
                    id = contract.id,
                    regionId = contract.regionId,
                    regionName = contract.regionName,
                    quality = contract.quality,
                    weeksRemaining = weeksRemaining,
                    totalPurchased = contract.totalPurchased,
                    totalSpent = contract.totalSpent,
                    purchasedThisWeek = 0
                });
            }

            // Captive lots
            var reservedLots = gameState.captiveLots.Where(lot => gameState.reservedCaptiveLotIds.Contains(lot.id)).ToList();
            var updatedLots = new List<CaptiveLotOffer>(reservedLots);

            // Beauty salon treatments
            var salonTreatmentRevenue = 0;
            var suppliesUsedThisWeek = 0;
            var updatedTreatments = new List<ScheduledTreatment>();
            var exhaustionLevel = gameState.exhaustionUpgrades.TryGetValue("beauty_salon", out var el) ? el : 0;
            var supplyDiscount = exhaustionLevel switch
            {
                0 => 1.0,
                1 => 1.0,
                2 => 0.75,
                _ => 0.65
            };

            foreach (var item in gameState.beautySalon.scheduledTreatments)
            {
                if (item.nextRunWeek <= gameState.week + 1)
                {
                    if (gameState.isReceivership && item.isAutomatic)
                    {
                        newLogs.Add($"Внешнее управление остановило автоматические процедуры для {item.characterName}.");
                        continue;
                    }
                    if (item.isAutomatic)
                    {
                        updatedTreatments.Add(new ScheduledTreatment
                        {
                            id = item.id,
                            characterName = item.characterName,
                            treatmentId = item.treatmentId,
                            nextRunWeek = gameState.week + 1 + item.intervalWeeks,
                            intervalWeeks = item.intervalWeeks,
                            isAutomatic = item.isAutomatic
                        });
                    }
                }
                else
                {
                    updatedTreatments.Add(item);
                }
            }

            // Roster exhaustion/health/loyalty
            var updatedRoster = new List<Character>();
            foreach (var char_ in updatedRosterVenues)
            {
                if (char_.pregnancy?.status == PregnancyStatus.hospitalized)
                {
                    updatedRoster.Add(char_);
                    continue;
                }
                if (hospitalPatientIds.Contains(char_.id))
                {
                    updatedRoster.Add(char_);
                    continue;
                }
                if (restingIds.Contains(char_.id))
                {
                    updatedRoster.Add(char_);
                    continue;
                }

                var oldExhaustionLevel = char_.exhaustionLevel;
                var offDuty = !RosterSort.WorksVenue(char_.assignedVenue);
                var venueExhaustionBump = char_.assignedVenue != null && char_.assignedVenue != "trade" ? 8 : 4;
                var venueUpgradeLevel = char_.assignedVenue == "beauty_salon" || char_.assignedVenue == "strip_club" || char_.assignedVenue == "pleasure_house"
                    ? gameState.exhaustionUpgrades.TryGetValue(char_.assignedVenue, out var lvl) ? lvl : 0
                    : 0;
                var exhaustReduction = venueUpgradeLevel * 0.15;
                var baseExhaustionBump = (int)Math.Round(venueExhaustionBump * (1 - exhaustReduction));
                var actualExhaustionBump = baseExhaustionBump;
                var leadershipRelief = char_.role == "Chief Executive Officer" ? buildingEffects.leadershipRelief : 0;
                var coldBump = offDuty ? 0 : boilerReport.exhaustionBump;
                var exactEx = offDuty
                    ? Math.Min(100, Math.Max(0, char_.exactExhaustion - deps.OffDutyExhaustionRecovery))
                    : Math.Min(100, Math.Max(0, char_.exactExhaustion + (int)Math.Floor(random.NextDouble() * 10) - 3 - leadershipRelief + coldBump + (char_.assignedVenue != "trade" ? actualExhaustionBump : 0)));

                string newExhaustionDesc;
                if (exactEx > 75) newExhaustionDesc = "Burned Out";
                else if (exactEx > 50) newExhaustionDesc = "Exhausted";
                else if (exactEx > 25) newExhaustionDesc = "Tired";
                else newExhaustionDesc = "Rested";

                if (oldExhaustionLevel != newExhaustionDesc)
                {
                    newLogs.Add($"Уровень усталости {char_.name} изменился: {ExhaustionLabels[oldExhaustionLevel]} → {ExhaustionLabels[newExhaustionDesc]}.");
                }

                var oldHealthLevel = char_.healthLevel;
                var exactHealth = Math.Min(100, Math.Max(0, char_.exactHealth - WeeklyHealthWear(char_.assignedVenue, (int)exactEx)));
                var newHealthLevel = BuildingsEngine.HealthFromExact(exactHealth);

                var loyaltyDelta = 0;
                if (newExhaustionDesc == "Burned Out") loyaltyDelta -= 5;
                else if (newExhaustionDesc == "Exhausted") loyaltyDelta -= 2;
                else if (newExhaustionDesc == "Rested") loyaltyDelta += 1;

                if (char_.skinCondition == "Flawless" || char_.skinCondition == "Clear") loyaltyDelta += 1;
                else loyaltyDelta -= 1;

                var newLoyalty = Math.Min(100, Math.Max(10, char_.loyalty + loyaltyDelta));
                var newTan = Math.Max(0, char_.tanningLevel - 3);
                var newSkin = char_.skinCondition;
                if (RosterSort.WorksVenue(char_.assignedVenue) && char_.assignedVenue != "trade" && random.NextDouble() < 0.35)
                {
                    if (newSkin == "Flawless") newSkin = "Clear";
                    else if (newSkin == "Clear") newSkin = "Dry";
                    else if (newSkin == "Dry") newSkin = "Blemished";
                }

                updatedRoster.Add(new Character
                {
                    id = char_.id,
                    name = char_.name,
                    gender = char_.gender,
                    region = char_.region,
                    regionName = char_.regionName,
                    country = char_.country,
                    city = char_.city,
                    age = char_.age,
                    role = char_.role,
                    price = char_.price,
                    skill = char_.skill,
                    loyalty = newLoyalty,
                    image = char_.image,
                    model3d = char_.model3d,
                    assignedTask = char_.assignedTask,
                    assignedVenue = char_.assignedVenue ?? "trade",
                    managerialRole = char_.managerialRole,
                    managedBy = char_.managedBy,
                    acquired = char_.acquired,
                    acquiredWeek = char_.acquiredWeek,
                    specialty = char_.specialty,
                    healthLevel = newHealthLevel,
                    exhaustionLevel = newExhaustionDesc,
                    exactHealth = exactHealth,
                    exactExhaustion = (int)exactEx,
                    headHairStyle = char_.headHairStyle,
                    headHairLength = char_.headHairLength,
                    facialHairStyle = char_.facialHairStyle,
                    pubicHairStyle = char_.pubicHairStyle,
                    pubicHairLength = char_.pubicHairLength,
                    tanningLevel = newTan,
                    skinCondition = newSkin,
                    submission = char_.submission,
                    pleasureStats = char_.pleasureStats,
                    pregnancy = char_.pregnancy,
                    wounds = char_.wounds,
                    infertile = char_.infertile,
                    fear = char_.fear,
                    assimilation = char_.assimilation,
                    libido = char_.libido,
                    trainedAtEmporium = char_.trainedAtEmporium,
                    teachingSkill = char_.teachingSkill,
                    charisma = char_.charisma,
                    intelligence = char_.intelligence,
                    dexterity = char_.dexterity,
                    endurance = char_.endurance,
                    traits = char_.traits,
                    isSlave = char_.isSlave,
                    slaveOrigin = char_.slaveOrigin,
                    biography = char_.biography
                });
            }

            // Rest zone
            var restWeek = RestZoneEngine.AdvanceRestZoneWeek(
                gameState.restZone,
                updatedRoster,
                gameState.employees.Where(e => gameState.restZone.attendantIds.Contains(e.id)).ToList(),
                hospitalPatientIds,
                new HashSet<string>(gameState.roster.Where(IsOnCaptureOp).Select(c => c.id)),
                gameState.week + 1,
                random);
            newLogs.AddRange(restWeek.logs);

            // Pregnancy
            var busyCharacterIds = gameState.roster.Where(IsOnCaptureOp).Select(c => c.id).ToList();
            var pregnancyWeek = PregnancyEngine.AdvancePregnancyWeek(
                gameState.roster,
                restWeek.roster,
                gameState.dependents,
                gameState.week + 1);
            newLogs.AddRange(pregnancyWeek.logs);

            // Hospital
            var hospitalWeek = HospitalEngine.AdvanceHospitalWeek(
                pregnancyWeek.roster,
                pregnancyWeek.dependents,
                gameState.hospital,
                new HospitalWeekInput
                {
                    week = gameState.week + 1,
                    hospitalLevel = deps.HospitalLevel,
                    staff = deps.HospitalStaff,
                    restingCharacterIds = restingIds,
                    onNotify = deps.PushHospitalNotice,
                    random = random.NextDouble
                });
            newLogs.AddRange(hospitalWeek.logs);

            // Psychologist
            var psychologistWeek = PsychologistEngine.AdvancePsychologistWeek(new PsychologistWeekInput
            {
                week = gameState.week + 1,
                roster = hospitalWeek.roster,
                hospital = hospitalWeek.hospital,
                restZone = restWeek.state,
                psychologists = deps.HospitalPsychologistsOnDuty,
                staff = deps.HospitalStaff,
                busyCharacterIds = new HashSet<string>(busyCharacterIds),
                onNotify = deps.PushHospitalNotice
            });
            var restingAfterPsychology = new HashSet<string>(restingIds);
            foreach (var placement in psychologistWeek.state.placements)
                restingAfterPsychology.Add(placement.characterId);

            // Clinic recovery
            var clinicAdjustedRoster = BuildingsEngine.ApplyClinicRecovery(psychologistWeek.roster, buildingEffects.rosterHealthRecovery);

            // BDSM training
            var bdsmTraining = buildingEffects.bdsmTraining;
            var trainedRoster = bdsmTraining > 0
                ? clinicAdjustedRoster.Select(c => ApplyBdsmTraining(c, bdsmTraining)).ToList()
                : clinicAdjustedRoster;
            var trainedSlaves = trainedRoster.Where(c => c.isSlave == true).ToList();

            // Slave unrest
            var unrest = AssessSlaveUnrest(trainedSlaves, trainedRoster);
            var guardsOnDuty = trainedRoster.Count(c => !c.isSlave.GetValueOrDefault() && c.assignedVenue == "trade" && !restingAfterPsychology.Contains(c.id));
            var bdsmEscapeReduction = buildingEffects.bdsmEscapeReduction * 0.01;
            var securityFactor = Math.Max(0.45, 1 - guardsOnDuty * 0.08 - buildingEffects.guardStrength * 0.08 - bdsmEscapeReduction);
            var escapedIds = RollSlaveEscapes(trainedSlaves.Where(c => !restingAfterPsychology.Contains(c.id)).ToList(), unrest.escapeChance, securityFactor, random);
            var rosterAfterEscapes = trainedRoster;
            if (escapedIds.Count > 0)
            {
                var escapedNames = trainedSlaves.Where(c => escapedIds.Contains(c.id)).Select(c => c.name).ToList();
                var lostEarnings = trainedSlaves
                    .Where(c => escapedIds.Contains(c.id))
                    .Sum(c => c.pleasureStats?.totalEarnings ?? 0);
                rosterAfterEscapes = trainedRoster.Where(c => !escapedIds.Contains(c.id)).ToList();
                newLogs.Add($"БЕСПОРЯДКИ СРЕДИ ПЛЕННЫХ: на этой неделе сбежали пленные — {escapedNames.Count} чел. ({string.Join(", ", escapedNames)}).");
            }
            if (bdsmTraining > 0 && trainedSlaves.Count > 0)
            {
                newLogs.Add($"БДСМ-КОМНАТА: госпожа и мастер провели неделю с рабынями дома удовольствия — покорность +{bdsmTraining}, риск побега снижен на {buildingEffects.bdsmEscapeReduction} п.п.");
            }

            // Capture ops results
            var rosterAfterCaptureOps = new List<Character>(
                rosterAfterEscapes
                    .Where(c => !lostSquadIds.Contains(c.id))
                    .Select(ClearCaptureTask)
                    .Select(c => woundedSquadIds.Contains(c.id)
                        ? new Character
                        {
                            id = c.id, name = c.name, gender = c.gender, region = c.region, regionName = c.regionName,
                            country = c.country, city = c.city, age = c.age, role = c.role, price = c.price,
                            skill = c.skill, loyalty = Math.Max(10, c.loyalty - 5), image = c.image, model3d = c.model3d,
                            assignedTask = c.assignedTask, assignedVenue = c.assignedVenue, managerialRole = c.managerialRole,
                            managedBy = c.managedBy, acquired = c.acquired, acquiredWeek = c.acquiredWeek, specialty = c.specialty,
                            healthLevel = c.healthLevel, exhaustionLevel = c.exhaustionLevel, exactHealth = c.exactHealth,
                            exactExhaustion = Math.Min(100, c.exactExhaustion + 30), headHairStyle = c.headHairStyle,
                            headHairLength = c.headHairLength, facialHairStyle = c.facialHairStyle,
                            pubicHairStyle = c.pubicHairStyle, pubicHairLength = c.pubicHairLength, tanningLevel = c.tanningLevel,
                            skinCondition = c.skinCondition, submission = c.submission, pleasureStats = c.pleasureStats,
                            pregnancy = c.pregnancy, wounds = c.wounds, infertile = c.infertile, fear = c.fear,
                            assimilation = c.assimilation, libido = c.libido, trainedAtEmporium = c.trainedAtEmporium,
                            teachingSkill = c.teachingSkill, charisma = c.charisma, intelligence = c.intelligence,
                            dexterity = c.dexterity, endurance = c.endurance, traits = c.traits,
                            isSlave = c.isSlave, slaveOrigin = c.slaveOrigin, biography = c.biography
                        }
                        : c));
            rosterAfterCaptureOps.AddRange(seizedTargets.Select(target => new Character
            {
                id = target.id, name = target.name, gender = target.gender, region = target.region,
                regionName = target.regionName, country = target.country, city = target.city, age = target.age,
                role = target.role, price = target.price, skill = target.skill, loyalty = target.loyalty,
                image = target.image, model3d = target.model3d, assignedTask = target.assignedTask,
                assignedVenue = "unassigned", managerialRole = target.managerialRole, managedBy = target.managedBy,
                acquired = target.acquired, acquiredWeek = gameState.week + 1, specialty = target.specialty,
                healthLevel = target.healthLevel, exhaustionLevel = target.exhaustionLevel, exactHealth = target.exactHealth,
                exactExhaustion = target.exactExhaustion, headHairStyle = target.headHairStyle,
                headHairLength = target.headHairLength, facialHairStyle = target.facialHairStyle,
                pubicHairStyle = target.pubicHairStyle, pubicHairLength = target.pubicHairLength,
                tanningLevel = target.tanningLevel, skinCondition = target.skinCondition, submission = target.submission,
                pleasureStats = target.pleasureStats, pregnancy = target.pregnancy, wounds = target.wounds,
                infertile = target.infertile, fear = target.fear, assimilation = target.assimilation,
                libido = target.libido, trainedAtEmporium = target.trainedAtEmporium, teachingSkill = target.teachingSkill,
                charisma = target.charisma, intelligence = target.intelligence, dexterity = target.dexterity,
                endurance = target.endurance, traits = target.traits, isSlave = target.isSlave,
                slaveOrigin = target.slaveOrigin, biography = target.biography
            }));
            rosterAfterCaptureOps.AddRange(newCaravanPrisoners);

            // Upkeep
            var restZoneUpkeep = RestZoneEngine.RestZoneWeeklyUpkeep(gameState.restZone);
            var staffSlotUpkeep = EmployeesEngine.HiringSlotUpkeep(gameState.hiringSlots);
            var prestigeMultiplier = MetaProgressEngine.PrestigeRevenueMultiplier(gameState.metaProgress.prestige.level);
            if (prestigeMultiplier > 1)
            {
                venueRevenue = (int)Math.Floor(venueRevenue * prestigeMultiplier);
                caravanEarnings = (int)Math.Floor(caravanEarnings * prestigeMultiplier);
                contractEarnings = (int)Math.Floor(contractEarnings * prestigeMultiplier);
                salonTreatmentRevenue = (int)Math.Floor(salonTreatmentRevenue * prestigeMultiplier);
            }
            var netIncome = TreasuryEngine.ComputeNetIncome(new TreasuryEngine.NetIncomeInput
            {
                venueRevenue = venueRevenue,
                caravanEarnings = caravanEarnings,
                captureFundsDelta = captureFundsDelta,
                contractEarnings = contractEarnings,
                salonTreatmentRevenue = salonTreatmentRevenue,
                wagesPaid = employeeWeek.wagesPaid,
                hospitalUpkeep = hospitalWeek.upkeep,
                restZoneUpkeep = restZoneUpkeep,
                staffSlotUpkeep = staffSlotUpkeep,
                buildingsUpkeep = buildingEffects.buildingsUpkeep
            });
            currentFunds += netIncome;

            if (employeeWeek.wagesPaid > 0) newLogs.Add($"Выплачена зарплата сотрудникам: {Currency.FormatMoney(employeeWeek.wagesPaid)}.");
            if (hospitalWeek.upkeep > 0) newLogs.Add($"Содержание палат больницы: -{Currency.FormatMoney(hospitalWeek.upkeep)}.");
            if (restZoneUpkeep > 0) newLogs.Add($"Содержание зоны отдыха: -{Currency.FormatMoney(restZoneUpkeep)}.");
            if (staffSlotUpkeep > 0) newLogs.Add($"Содержание дополнительных мест в штате: -{Currency.FormatMoney(staffSlotUpkeep)}.");
            if (buildingEffects.buildingsUpkeep > 0) newLogs.Add($"Содержание зданий: -{Currency.FormatMoney(buildingEffects.buildingsUpkeep)}.");
            newLogs.AddRange(employeeWeek.logs);
            if (employeeWeek.renewedContracts > 0) newLogs.Add($"Продлено контрактов по лояльности: {employeeWeek.renewedContracts}.");
            if (employeeWeek.expiredContracts > 0) newLogs.Add($"Расторгнуто контрактов из-за низкой морали: {employeeWeek.expiredContracts}.");
            if (buildingEffects.rosterHealthRecovery > 0) newLogs.Add($"Клиника восстановила сотрудникам компании до {buildingEffects.rosterHealthRecovery} здоровья.");

            // Bankruptcy
            var updatedBankruptcyCase = gameState.bankruptcyCase;
            var bankruptcyWeeklyFee = 0;
            var bankruptcyMoratorium = false;
            var bankruptcyResolved = false;
            var bankruptcyHaircut = 0;
            var bankruptcyRepPenalty = 0;
            if (updatedBankruptcyCase != null && updatedBankruptcyCase.status == "active")
            {
                var bankruptcyResult = BankruptcyEngine.AdvanceBankruptcyWeek(updatedBankruptcyCase);
                updatedBankruptcyCase = bankruptcyResult.updatedCase;
                bankruptcyWeeklyFee = bankruptcyResult.weeklyFee;
                bankruptcyMoratorium = bankruptcyResult.loanMoratorium;
                bankruptcyResolved = bankruptcyResult.resolved;
                bankruptcyHaircut = bankruptcyResult.debtHaircut;
                bankruptcyRepPenalty = bankruptcyResult.reputationPenalty;
                newLogs.AddRange(bankruptcyResult.logs);
                if (bankruptcyWeeklyFee > 0) currentFunds -= bankruptcyWeeklyFee;
            }

            // Loan
            var updatedLoan = gameState.activeLoan;
            var loanPayment = 0;
            if (updatedLoan != null && bankruptcyMoratorium)
            {
                newLogs.Add($"МОРАТОРИЙ: платёж по кредиту приостановлен. Остаток долга: {Currency.FormatMoney(updatedLoan.remainingPrincipal)}.");
            }
            else if (updatedLoan != null)
            {
                loanPayment = Math.Min(updatedLoan.weeklyPayment, updatedLoan.remainingPrincipal);
                currentFunds -= loanPayment;
                var newPrincipal = Math.Max(0, updatedLoan.remainingPrincipal - loanPayment);
                var newWeeksPaid = updatedLoan.weeksPaid + 1;
                if (newPrincipal <= 0)
                {
                    newLogs.Add($"Кредит на {Currency.FormatMoney(updatedLoan.amount)} полностью погашен после {newWeeksPaid} еженедельных платежей.");
                    updatedLoan = null;
                }
                else
                {
                    updatedLoan = new LoanApplication
                    {
                        amount = updatedLoan.amount,
                        termWeeks = updatedLoan.termWeeks,
                        repaymentType = updatedLoan.repaymentType,
                        interestRate = updatedLoan.interestRate,
                        remainingPrincipal = newPrincipal,
                        weeksPaid = newWeeksPaid,
                        weeklyPayment = updatedLoan.weeklyPayment
                    };
                    newLogs.Add($"Списан платёж по кредиту {Currency.FormatMoney(loanPayment)} (неделя {newWeeksPaid}/{updatedLoan.termWeeks}). Остаток долга: {Currency.FormatMoney(newPrincipal)}.");
                }
            }

            // City economy
            var cityEconomy = CityEconomyEngine.AdvanceCityEconomy(
                gameState.cityPlan,
                gameState.week + 1,
                random.NextDouble,
                gameState.cityEconomy?.lastReport);
            var cityIncome = cityEconomy.report.income.employmentTax + cityEconomy.report.income.parks + cityEconomy.report.income.fees;
            var cityExpenses = cityEconomy.report.expenses.upkeep + cityEconomy.report.expenses.unemployment + cityEconomy.report.expenses.construction;
            var cityConstructionSpend = cityEconomy.report.constructionSpend;
            if (cityEconomy.built > 0) currentFunds += cityEconomy.treasuryDelta;

            // Warehouse
            var warehouseUpkeep = WarehouseEngine.WarehouseWeeklyUpkeep(gameState.warehouse);
            if (warehouseUpkeep > 0)
            {
                currentFunds -= warehouseUpkeep;
                newLogs.Add($"Складской мезонин: обслуживание уровня {gameState.warehouse.level} (-{Currency.FormatMoney(warehouseUpkeep)}).");
            }

            var isBankrupt = gameState.isBankrupt;
            var isReceivership = gameState.isReceivership;
            (isBankrupt, isReceivership) = TreasuryEngine.EvaluateBankruptcy(currentFunds, isBankrupt, isReceivership);

            if (bankruptcyResolved)
            {
                if (updatedLoan != null)
                {
                    var forgivenAmount = (int)Math.Round((double)(updatedLoan.remainingPrincipal * bankruptcyHaircut));
                    var restructuredPrincipal = updatedLoan.remainingPrincipal - forgivenAmount;
                    if (restructuredPrincipal <= 0)
                    {
                        newLogs.Add($"Долг по кредиту полностью списан в рамках процедуры банкротства ({Currency.FormatMoney(updatedLoan.remainingPrincipal)}).");
                        updatedLoan = null;
                    }
                    else
                    {
                        var remainingTerm = Math.Max(1, updatedLoan.termWeeks - updatedLoan.weeksPaid);
                        updatedLoan = new LoanApplication
                        {
                            amount = updatedLoan.amount,
                            termWeeks = updatedLoan.termWeeks,
                            repaymentType = updatedLoan.repaymentType,
                            interestRate = updatedLoan.interestRate,
                            remainingPrincipal = restructuredPrincipal,
                            weeksPaid = updatedLoan.weeksPaid,
                            weeklyPayment = (int)Math.Ceiling((double)restructuredPrincipal / remainingTerm)
                        };
                        newLogs.Add($"ДОЛГ РЕСТРУКТУРИРОВАН: списано {Currency.FormatMoney(forgivenAmount)} ({(int)Math.Round((double)(bankruptcyHaircut * 100))}%). Новый остаток: {Currency.FormatMoney(restructuredPrincipal)}, платёж {Currency.FormatMoney(updatedLoan.weeklyPayment)}/нед.");
                    }
                }
                isBankrupt = false;
                isReceivership = false;
            }

            var escapeRepPenalty = escapedIds.Count > 0 ? Math.Min(6, escapedIds.Count * 2) : 0;

            // Race: конюшня идёт вместе с календарём кампании. На пустом
            // состоянии (нет лошадей/заездов) RNG не трогается — золотые
            // фикстуры недели остаются валидными.
            var raceWeek = RaceEngine.AdvanceRaceWeek(gameState.race ?? new RaceState(), gameState.week + 1, random);
            newLogs.AddRange(raceWeek.logs);

            // Weekly finance report
            var boilerHeatBonus = (int)Math.Round(venueRevenue * (boilerReport.revenueMultiplier - 1));
            var totalRevenue = venueRevenue + caravanEarnings + captureFundsDelta + contractEarnings + salonTreatmentRevenue + cityIncome + boilerHeatBonus + raceWeek.revenue;
            var totalExpenses = employeeWeek.wagesPaid + hospitalWeek.upkeep + restZoneUpkeep + staffSlotUpkeep + warehouseUpkeep + cityExpenses + cityConstructionSpend + boilerReport.totalCost + buildingEffects.buildingsUpkeep + raceWeek.expenses;
            var weeklyReport = new WeeklyFinanceReport
            {
                week = gameState.week + 1,
                revenue = new FinanceRevenue
                {
                    venue = venueRevenue,
                    caravans = caravanEarnings,
                    captureOps = captureFundsDelta,
                    contracts = contractEarnings,
                    salon = salonTreatmentRevenue,
                    city = cityIncome,
                    boiler = boilerHeatBonus,
                    race = raceWeek.revenue
                },
                expenses = new FinanceExpenses
                {
                    wages = employeeWeek.wagesPaid,
                    hospital = hospitalWeek.upkeep,
                    restZone = restZoneUpkeep,
                    staffSlots = staffSlotUpkeep,
                    buildings = buildingEffects.buildingsUpkeep,
                    loanPayment = loanPayment,
                    warehouse = warehouseUpkeep,
                    city = cityExpenses + cityConstructionSpend,
                    boiler = boilerReport.totalCost,
                    race = raceWeek.expenses
                },
                netIncome = netIncome,
                treasuryAfter = currentFunds
            };
            newLogs.Add($"ОТЧЕТ ЗА НЕДЕЛЮ {gameState.week + 1}: доходы +{Currency.FormatMoney(totalRevenue)} · расходы -{Currency.FormatMoney(totalExpenses)} · чистый доход {Currency.FormatMoney(netIncome)} · казна {Currency.FormatMoney(currentFunds)}.");

            // Meta-progress
            var nextWeekNumber = gameState.week + 1;
            var nextReputation = Math.Min(100, Math.Max(0, gameState.reputation - escapeRepPenalty + captureReputationDelta + contractRepDelta - bankruptcyRepPenalty));
            var prevCaravanById = gameState.caravans.ToDictionary(c => c.id, c => c);
            var statsDelta = new MetaStatsDelta
            {
                caravansCompleted = updatedCaravans.Count(c => c.status == "completed" && prevCaravanById.TryGetValue(c.id, out var prev) && prev.status == "traveling"),
                caravansLost = updatedCaravans.Count(c => (c.status == "lost" || c.status == "raided") && prevCaravanById.TryGetValue(c.id, out var prev2) && prev2.status == "traveling"),
                raidsSurvived = updatedCaravans.Count(c => c.status == "completed" && (c.raidsTriggered ?? 0) > 0 && prevCaravanById.TryGetValue(c.id, out var prev3) && prev3.status == "traveling"),
                captureOpsCompleted = updatedCaptureOps.Count(op => op.status == "completed" && gameState.captureOperations.Find(prevOp => prevOp.id == op.id)?.status == "outbound"),
                slavesAcquired = Math.Max(0, rosterAfterCaptureOps.Count(c => c.isSlave == true) - gameState.roster.Count(c => c.isSlave == true)),
                employeesHired = Math.Max(0, employeeWeek.employees.Count - gameState.employees.Count),
                births = Math.Max(0, hospitalWeek.dependents.Count - (gameState.dependents?.Count ?? 0)),
                racesWon = raceWeek.racesWon,
                raceBestPurse = raceWeek.bestPurse
            };
            var weeklyMeta = MetaProgressEngine.ApplyWeeklyMetaProgress(
                new WeeklyMetaInput
                {
                    week = nextWeekNumber,
                    reputation = nextReputation,
isBankrupt = isBankrupt,
                roster = rosterAfterCaptureOps,
                auxiliaryBuildings = auxiliaryBuildings,
                    warehouseLevel = gameState.warehouse.level,
                    metaProgress = gameState.metaProgress
                },
                currentFunds,
                employeeWeek.employees,
                hospitalWeek.dependents,
                weeklyReport,
                statsDelta);
            var nextSnapshot = weeklyMeta.snapshot;
            var nextMetaProgress = weeklyMeta.metaProgress;
            newLogs.AddRange(weeklyMeta.logs);

            // R5: мета гонки — lifetime-статистика и достижения.
            nextMetaProgress.week = nextWeekNumber;
            RaceMetaEngine.FoldWeeklyRaceStats(nextMetaProgress, raceWeek.racesWon, raceWeek.bestPurse);
            foreach (var unlocked in RaceMetaEngine.EvaluateRaceAchievements(nextMetaProgress))
            {
                var def = System.Array.Find(RaceMetaEngine.Achievements, a => a.Id == unlocked);
                newLogs.Add($"Достижение разблокировано: «{def.Title}» — {def.Description}.");
            }

            var nextScriptSnapshot = new ScriptSnapshot
            {
                week = nextSnapshot.week,
                funds = nextSnapshot.funds,
                reputation = nextSnapshot.reputation,
                activeVenues = auxiliaryBuildings.Count(b => b.level > 0),
                employees = employeeWeek.employees.Count + 1,
                dealsCompleted = 0,
                cityHubUnlocked = gameState.cityHubOpenedAt != null,
                isBankrupt = nextSnapshot.isBankrupt
            };
            var actMilestones = CampaignScript.GetActMilestones(
                gameState.campaignScript ?? CampaignScript.Create(gameState.week),
                nextScriptSnapshot);
            if (actMilestones.completedAct != null)
                newLogs.Add($"Акт {actMilestones.completedAct.number} «{actMilestones.completedAct.title}» завершён: все цели выполнены.");
            if (actMilestones.enteredAct != null)
                newLogs.Add($"Начался акт {actMilestones.enteredAct.number} «{actMilestones.enteredAct.title}».");

            var goalStatus = "ongoing";
            var achievementEvaluation = MetaProgressEngine.EvaluateAchievements(nextMetaProgress, nextSnapshot);

            // Market refresh
            var marketRefresh = MarketRefreshLogic.TriggerWeeklyMarketRefresh(
                gameState.marketPool,
                gameState.reservedMarketCharacterIds,
                random.NextDouble);
            if (marketRefresh.triggered) newLogs.Add(marketRefresh.message);

            // Market dynamics
            var marketDynamics = MarketEconomyEngine.DecayMarketDynamics(gameState.marketDemand, gameState.regionalStanding);
            var nextMarketDemand = marketDynamics.nextDemand;

            // Records
            var weeklyRecords = new GameRecords { entries = new List<LeaderboardEntry>(deps.Leaderboard), ended = false };

            // Scheduled event
            GameEvent? scheduledEvent = null;
            if (pendingRaids.Count == 0)
                scheduledEvent = PickWeeklyEvent(gameState, currentFunds, random);

            var nextEventHistory = scheduledEvent != null
                ? (gameState.eventHistory ?? new List<EventHistoryEntry>()).Concat(new List<EventHistoryEntry>
                {
                    new EventHistoryEntry { id = scheduledEvent.id, week = nextWeekNumber, kind = "legacy" }
                }).TakeLast(40).ToList()
                : (gameState.eventHistory ?? new List<EventHistoryEntry>()).TakeLast(40).ToList();

            string? achievementNotify = null;

            var ending = weeklyRecords.ended
                ? new Ending { type = goalStatus == "victory" ? "victory" : "defeat", week = nextWeekNumber }
                : null;

            // Build next state
            var nextState = new CampaignState
            {
                version = gameState.version,
                slot = gameState.slot,
                campaignName = gameState.campaignName,
                week = gameState.week + 1,
                funds = currentFunds,
                reputation = nextReputation,
                isBankrupt = isBankrupt,
                isReceivership = isReceivership,
                bankruptcyCase = updatedBankruptcyCase,
                activeLoan = updatedLoan,
                lastWeeklyReport = weeklyReport,
                roster = rosterAfterCaptureOps,
                dependents = hospitalWeek.dependents,
                weeklyReports = ((gameState.weeklyReports ?? new List<WeeklyFinanceReport>()).Concat(new List<WeeklyFinanceReport> { weeklyReport }).TakeLast(104)).ToList(),
                cityPlan = gameState.cityPlan,
                cityEconomy = new CityEconomyState { schemaVersion = cityEconomy.plan.schemaVersion, lastReport = cityEconomy.report },
                metaProgress = nextMetaProgress,
                employees = employeeWeek.employees,
                auxiliaryBuildings = auxiliaryBuildings.Select(b => new AuxiliaryBuildingState
                {
                    id = b.id,
                    level = b.level,
                    assignedEmployeeIds = b.assignedEmployeeIds.Select(id =>
                        id != null && employeeWeek.expiredEmployeeIds.Contains(id) ? null : id
                    ).ToList()
                }).ToList(),
                employeeCandidates = gameState.employeeCandidates,
                marketPool = marketRefresh.pool,
                reservedMarketCharacterIds = new List<string>(),
                marketDemand = nextMarketDemand,
                regionalStanding = marketDynamics.nextStanding,
                caravans = updatedCaravans.Where(c => c.status == "traveling" || c.endWeek == null || (gameState.week + 1 - c.endWeek.Value) < 3).ToList(),
                captureOperations = updatedCaptureOps.TakeLast(6).ToList(),
                hospital = psychologistWeek.hospital,
                restZone = new RestZoneState
                {
                    seats = psychologistWeek.state.seats,
                    attendantIds = psychologistWeek.state.attendantIds.Where(id => !employeeWeek.expiredEmployeeIds.Contains(id)).ToList(),
                    placements = psychologistWeek.state.placements,
                    totalWeeksHosted = psychologistWeek.state.totalWeeksHosted,
                    totalSpent = psychologistWeek.state.totalSpent
                },
                contracts = updatedContracts.Where(c => c.status == "active").ToList(),
                slaveContracts = updatedSlaveContracts.Where(c => c.status == "active").ToList(),
                tradeSupplyContracts = updatedSupplyContracts,
                captiveLots = updatedLots,
                reservedCaptiveLotIds = new List<string>(),
                beautySalon = new BeautySalonState
                {
                    level = gameState.beautySalon.level,
                    managerId = gameState.beautySalon.managerId,
                    managerTraitId = gameState.beautySalon.managerTraitId,
                    supplies = Math.Max(0, gameState.beautySalon.supplies - suppliesUsedThisWeek + gameState.beautySalon.level * 20),
                    scheduledTreatments = updatedTreatments,
                    totalRevenue = gameState.beautySalon.totalRevenue + salonTreatmentRevenue
                },
                exhaustionUpgrades = gameState.exhaustionUpgrades,
                pleasureHouseUpgrades = gameState.pleasureHouseUpgrades,
                stripClubUpgrades = gameState.stripClubUpgrades,
                auctionHouse = new AuctionHouseState
                {
                    pendingLots = new List<AuctionLot>(newProgressionLots.Concat(newGoodsLots).Concat(gameState.auctionHouse.pendingLots)),
                    recentSales = gameState.auctionHouse.recentSales,
                    pendingSaleConsents = gameState.auctionHouse.pendingSaleConsents,
                    inspections = gameState.auctionHouse.inspections,
                    inspectWeek = gameState.auctionHouse.inspectWeek,
                    inspectChargesUsed = gameState.auctionHouse.inspectChargesUsed
                },
                venueCapacity = gameState.venueCapacity,
                venueRequests = gameState.venueRequests,
                marketImprovements = gameState.marketImprovements,
                marketRequest = null,
                mezzanine = gameState.mezzanine,
                cityHubOpenedAt = gameState.cityHubOpenedAt,
                warehouse = gameState.warehouse,
                boilerHouse = boilerWeek.state,
                campaignScript = CampaignScript.Advance(gameState.campaignScript, nextWeekNumber),
                log = newLogs.Concat(gameState.log).Take(50).ToList(),
                marketRefreshDone = gameState.marketRefreshDone,
                purchasedUpgrades = gameState.purchasedUpgrades,
                shooterCareer = arenaCareer,
                race = raceWeek.state
            };

            return new WeeklyAdvance
            {
                nextState = nextState,
                logs = newLogs,
                weekNumber = nextWeekNumber,
                notify = $"Наступила неделя {nextWeekNumber}. Чистый доход: {Currency.FormatMoney(netIncome)}",
                achievementNotify = achievementNotify,
                ending = ending,
                gameRecords = weeklyRecords,
                leaderboard = weeklyRecords.entries,
                campaignEnded = weeklyRecords.ended,
                scheduledEvent = scheduledEvent,
                pendingRaids = pendingRaids,
                netIncome = netIncome,
                loanPayment = loanPayment
            };
        }

        private static ClientContract GenerateContract(IRandom random)
        {
            var names = new[] { "Герцогиня Вивьен", "Магнат Эрик Вэнс", "Консул Маркус Торн", "Посол Линь Чжао" };
            var titles = new[] { "Эксклюзивный частный банкет", "Морской круиз для VIP", "Грандиозное открытие курорта люкс", "Государственный прием" };
            var name = names[(int)Math.Floor(random.NextDouble() * names.Length)];
            var title = titles[(int)Math.Floor(random.NextDouble() * titles.Length)];
            var reward = (int)Math.Floor(random.NextDouble() * 30000) + 30000;
            var id = "contract_" + ToBase36((long)Math.Floor(random.NextDouble() * 1e15));
            var requiredAttractiveness = 65 + (int)Math.Floor(random.NextDouble() * 20);
            return new ClientContract
            {
                id = id,
                clientName = name,
                title = title,
                description = $"Предоставить квалифицированных и ухоженных оперативников для {title.ToLowerInvariant()} от имени {name}.",
                rewardFunds = reward,
                rewardReputation = reward / 5000,
                requiredAttractiveness = requiredAttractiveness,
                durationWeeks = 3,
                weeksRemaining = 3,
                status = "active",
                assignedOperativeIds = new List<string>()
            };
        }

        private static double CalculateVenueSynergiesRevenueMultiplier(List<Character> characters)
        {
            if (characters.Count == 0) return 1.0;
            var multiplier = 1.0;
            var hasAdmin = characters.Any(c => c.managerialRole == "administrator");
            var highSkillCount = characters.Count(c => c.skill >= 80);
            if (hasAdmin && highSkillCount >= 2) multiplier *= 1.15;
            var highCharisma = characters.Any(c => (c.charisma ?? 0) >= 70);
            var highIntelligence = characters.Any(c => (c.intelligence ?? 0) >= 70);
            if (highCharisma && highIntelligence) multiplier *= 1.10;
            var uniqueRegions = characters.Select(c => c.region).Distinct().Count();
            if (uniqueRegions >= 3) multiplier *= 1.05;
            return multiplier;
        }

        private static bool IsOnCaptureOp(Character c) => false;

        private static Character ClearCaptureTask(Character c) => c;

        private static Character ApplyBdsmTraining(Character c, int training) => c;

        private static (double escapeChance, object? unrest) AssessSlaveUnrest(List<Character> trainedSlaves, List<Character> trainedRoster)
        {
            return (0.0, null);
        }

        private static List<string> RollSlaveEscapes(List<Character> slaves, double escapeChance, double securityFactor, IRandom random)
        {
            return new List<string>();
        }

        private static double StripClubRevenueMultiplier(Dictionary<string, int> upgrades) => 1.0;

        private static double PleasureHouseRevenueMultiplier(Dictionary<string, int> upgrades) => 1.0;

        private static int WeeklyHealthWear(string? venue, int exactExhaustion) => 0;

        private static ShooterCareerSave CreateShooterCareerSave()
        {
            return new ShooterCareerSave
            {
                xp = 0,
                rank = 1,
                season = ArenaSeason.Create(1),
                challenges = new List<Challenge>(),
                challengesIssuedWeek = 1
            };
        }

        private static readonly string[] PleasureHouseUpgradeTrackIds = { "bdsm_services", "fetish_services", "alcohol_service", "room_upgrades" };

        private static readonly (string productName, string category)[] GoodsCatalog =
        {
            ("Шёлковая ткань", "Текстиль"),
            ("Партия специй", "Пряности"),
            ("Фарфоровая посуда", "Керамика"),
            ("Резные изделия", "Ремесло"),
            ("Лекарственные травы", "Медикаменты"),
            ("Тонкое стекло", "Стекло"),
            ("Металлические инструменты", "Инструменты"),
            ("Крашеная шерсть", "Текстиль")
        };

        private static AuctionLot CreateCaravanGoodsLot(Caravan caravan, int arrivalWeek, double counterfeitChance, IRandom random)
        {
            // RNG order must mirror TS createGoodsLot: catalog, authenticity, quantity.
            var catalogIndex = (int)Math.Floor(random.NextDouble() * GoodsCatalog.Length);
            if (catalogIndex >= GoodsCatalog.Length) catalogIndex = GoodsCatalog.Length - 1;
            _ = GoodsCatalog[catalogIndex];
            _ = random.NextDouble() < Math.Max(0.0, Math.Min(1.0, counterfeitChance));
            _ = 1 + (int)Math.Floor(random.NextDouble() * 4);

            return new AuctionLot
            {
                id = $"goods_{caravan.id}_{arrivalWeek}",
                productName = GoodsCatalog[catalogIndex].productName,
                appraisedValue = Math.Max(0, caravan.potentialProfit)
            };
        }

        private static AuctionLot CreateCaravanProgressionLot(Caravan caravan, int arrivalWeek, string targetTrack, IRandom random)
        {
            // RNG order must mirror TS createProgressionLot: price roll consumes one draw.
            var price = 50_000 + (int)Math.Floor(random.NextDouble() * 150_000);
            _ = targetTrack;

            return new AuctionLot
            {
                id = $"prog_{caravan.id}_{arrivalWeek}",
                productName = "Специальный предмет прогрессии",
                appraisedValue = Math.Max(0, price)
            };
        }

        private static string ToBase36(long value)
        {
            if (value == 0) return "0";
            const string chars = "0123456789abcdefghijklmnopqrstuvwxyz";
            var result = new char[64];
            var i = result.Length;
            while (value > 0)
            {
                result[--i] = chars[(int)(value % 36)];
                value /= 36;
            }
            return new string(result, i, result.Length - i);
        }

        private static string? RegionNameToId(string? regionName)
        {
            if (regionName == null) return null;
            return regionName switch
            {
                "Северная Америка и Карибы" => "01_north_america",
                "Южная Америка" => "02_south_america",
                "Западная Европа и Скандинавия" => "03_western_europe",
                "Восточная Европа и Балканы" => "04_eastern_europe",
                "Ближний Восток и Кавказ" => "05_middle_east",
                "Северная Африка и Сахель" => "06_north_africa",
                "Западная Африка" => "07_west_africa",
                "Центральная Африка" => "08_central_africa",
                "Восточная и Южная Африка" => "09_east_south_africa",
                "Центральная Азия и Сибирь" => "10_central_asia",
                "Восточная Азия" => "11_east_asia",
                "Южная Азия" => "12_south_asia",
                "Юго-Восточная Азия" => "13_southeast_asia",
                "Австралия и Океания" => "14_australia_oceania",
                "Диаспора рома" => "15_roma",
                "Еврейская диаспора" => "16_jewish_diaspora",
                "Тихоокеанские острова" => "17_pacific_islands",
                "Исполнительный совет (CEO)" => "99_ceo",
                _ => null
            };
        }

        private static readonly string[] WesternEuropeCountries =
        {
            "Андорра", "Австрия", "Бельгия", "Дания", "Финляндия", "Франция", "Германия", "Исландия",
            "Ирландия", "Италия", "Лихтенштейн", "Люксембург", "Мальта", "Монако", "Нидерланды",
            "Норвегия", "Португалия", "Сан-Марино", "Испания", "Швеция", "Швейцария", "Великобритания", "Ватикан"
        };

        private static readonly string[] WesternEuropeCities =
        {
            "Лондон", "Париж", "Берлин", "Мадрид", "Рим", "Амстердам", "Брюссель",
            "Вена", "Стокгольм", "Осло", "Копенгаген", "Хельсинки", "Дублин",
            "Лиссабон", "Цюрих", "Женева", "Мюнхен", "Гамбург", "Милан", "Барселона",
            "Рейкьявик", "Монако", "Вадуц", "Люксембург", "Сан-Марино",
            "Андорра-ла-Велья", "Ватикан"
        };

        private static Character GenerateSlaveCharacter(string regionId, string origin, IRandom random)
        {
            var qualityMult = 0.45; // medium

            // RANDOM #1: skill
            var r1 = random.NextDouble();
            var skill = Math.Max(5, (int)Math.Floor((r1 * 40 + 20) * qualityMult));
            // RANDOM #2: price
            var r2 = random.NextDouble();
            var price = (int)Math.Floor(skill * 120 + r2 * 3000);
            // RANDOM #3: gender
            var r3 = random.NextDouble();
            var gender = r3 < 0.5 ? "women" : r3 < 0.95 ? "men" : "trans";
            // RANDOM #4: first name index (consume random, discard result)
            var _fn = (int)Math.Floor(random.NextDouble() * 10);
            // RANDOM #5: last name index (consume random, discard result)
            var _ln = (int)Math.Floor(random.NextDouble() * 10);
            // RANDOM #6: submission
            var r6 = random.NextDouble();
            var submission = (int)Math.Floor(r6 * 35 + 40);
            // RANDOM #7: slave ID
            var r7 = random.NextDouble();
            var idNum = (long)Math.Floor(r7 * 1e15);
            var slaveId = $"slave_{ToBase36(idNum)}";
            // RANDOM #8: country
            var country = WesternEuropeCountries[(int)Math.Floor(random.NextDouble() * WesternEuropeCountries.Length)];
            // RANDOM #9: city
            var city = WesternEuropeCities[(int)Math.Floor(random.NextDouble() * WesternEuropeCities.Length)];
            // RANDOM #10: age
            var age = (int)Math.Floor(random.NextDouble() * 20) + 18;
            // RANDOM #11: loyalty
            var loyalty = (int)Math.Floor(random.NextDouble() * 20 + 10);
            // RANDOM #12: tanning level
            var tanningLevel = (int)Math.Floor(random.NextDouble() * 30);

            return new Character
            {
                id = slaveId,
                name = $"Pleasure {slaveId}",
                gender = gender,
                region = regionId,
                regionName = "Западная Европа и Скандинавия",
                country = country,
                city = city,
                age = age,
                role = "Пойманный ветеран (раб)",
                price = price,
                skill = skill,
                loyalty = loyalty,
                image = string.Empty,
                model3d = null,
                assignedVenue = "unassigned",
                managerialRole = "none",
                managedBy = null,
                acquired = false,
                acquiredWeek = 0,
                specialty = null,
                healthLevel = "Fair",
                exhaustionLevel = "Tired",
                exactHealth = 70,
                exactExhaustion = 40,
                headHairStyle = "Short Practical",
                headHairLength = 12,
                facialHairStyle = gender == "men" ? "Stubble" : "None",
                pubicHairStyle = "Natural Trim",
                pubicHairLength = "Short",
                tanningLevel = tanningLevel,
                skinCondition = "Clear",
                submission = submission,
                pleasureStats = new PleasureStats { vaginalCount = 0, analCount = 0, totalEarnings = 0 },
                pregnancy = null,
                wounds = null,
                infertile = false,
                fear = 0,
                assimilation = 0,
                libido = 0,
                trainedAtEmporium = false,
                teachingSkill = 0,
                charisma = 0,
                intelligence = 0,
                dexterity = 0,
                endurance = 0,
                traits = new List<string>(),
                isSlave = true,
                slaveOrigin = origin,
                biography = string.Empty
            };
        }
    }
}
