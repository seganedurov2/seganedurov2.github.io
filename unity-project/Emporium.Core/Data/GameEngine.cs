using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Emporium.Core.Campaign.Season;

namespace Emporium.Core.Data
{
    public enum PregnancyStatus
    {
        pregnant,
        hospitalized,
    }

    public sealed class PregnancyState
    {
        public PregnancyStatus status;
        public int daysPregnant;
        public int? hospitalWeeksRemaining;
        public string? wardId;
        public string? hospitalAdmission;
    }

    public enum DependentGender
    {
        female,
        male,
    }

    public sealed class Dependent
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public DependentGender gender;
        public string guardianCharacterId = string.Empty;
        public string guardianName = string.Empty;
        public string regionId = string.Empty;
        public int ageDays;
        public int bornWeek;
    }

    public sealed class Character
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string gender = "women";
        public string region = string.Empty;
        public string regionName = string.Empty;
        public string? country;
        public string? city;
        public int age;
        public string role = string.Empty;
        public int price;
        public int skill;
        public int loyalty;
        public string image = string.Empty;
        public string? model3d;
        public string? assignedTask;
        public string assignedVenue = "trade";
        public string managerialRole = "none";
        public string? managedBy;
        public bool acquired;
        public int? acquiredWeek;
        public string? specialty;
        public string healthLevel = "Pristine";
        public string exhaustionLevel = "Rested";
        public int exactHealth;
        public int exactExhaustion;
        public string headHairStyle = "Straight Layered";
        public int headHairLength;
        public string facialHairStyle = "None";
        public string pubicHairStyle = "Natural Trim";
        public string pubicHairLength = "Medium";
        public int tanningLevel;
        public string skinCondition = "Clear";
        public int submission;
        public PleasureStats pleasureStats = new PleasureStats();
        public PregnancyState? pregnancy;
        public List<Wound>? wounds;
        public bool? infertile;
        public int? fear;
        public int? assimilation;
        public int? libido;
        public bool? trainedAtEmporium;
        public int? teachingSkill;
        public int? charisma;
        public int? intelligence;
        public int? dexterity;
        public int? endurance;
        public List<string>? traits;
        public bool? isSlave;
        public string? slaveOrigin;
        public string? biography;
    }

    public sealed class PleasureStats
    {
        public int vaginalCount;
        public int analCount;
        public int totalEarnings;
    }

    public sealed class Wound
    {
        public string id = string.Empty;
        public string location = string.Empty;
        public int severity;
        public int weeksRemaining;
        public bool treated;
        public int receivedWeek;
    }

    public sealed class Caravan
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string originRegion = string.Empty;
        public string destRegion = string.Empty;
        public string leaderName = string.Empty;
        public string? leaderId;
        public int investment;
        public int potentialProfit;
        public int weeksTotal;
        public int weeksRemaining;
        public string status = "traveling";
        public int? raidsTriggered;
        public int? dispatchedWeek;
        public int? endWeek;
        public string? insurancePlan;
        public int? insurancePremium;
        public List<CaravanIncident>? incidentHistory;
    }

    public sealed class CaravanIncident
    {
        public int week;
        public string kind = string.Empty;
        public string summary = string.Empty;
        public int? fundsDelta;
        public int? insurancePayout;
    }

    public sealed class LoanApplication
    {
        public int amount;
        public int termWeeks;
        public string repaymentType = "fixed";
        public int interestRate;
        public int remainingPrincipal;
        public int weeksPaid;
        public int weeklyPayment;
    }

    public sealed class WeeklyFinanceReport
    {
        public int week;
        public FinanceRevenue revenue = new FinanceRevenue();
        public FinanceExpenses expenses = new FinanceExpenses();
        public int netIncome;
        public int treasuryAfter;
    }

    public sealed class FinanceRevenue
    {
        public int venue;
        public int caravans;
        public int captureOps;
        public int contracts;
        public int salon;
        public int? city;
        public int? boiler;
        public int? arena;
        public int? sponsorships;
        public int? arenaSeason;
        public int race;
    }

    public sealed class FinanceExpenses
    {
        public int wages;
        public int hospital;
        public int restZone;
        public int staffSlots;
        public int loanPayment;
        public int warehouse;
        public int? city;
        public int? boiler;
        public int? buildings;
        public int? arena;
        public int race;
    }

    public sealed class CampaignState
    {
        public int version;
        public int slot;
        public string campaignName = string.Empty;
        public int week;
        public int funds;
        public int reputation;
        public bool isBankrupt;
        public bool isReceivership;
        public BankruptcyCase? bankruptcyCase;
        public LoanApplication? activeLoan;
        public WeeklyFinanceReport? lastWeeklyReport;
        public List<Character> roster = new List<Character>();
        public List<Character> marketPool = new List<Character>();
        public List<string> reservedMarketCharacterIds = new List<string>();
        public List<Dependent> dependents = new List<Dependent>();
        public List<Caravan> caravans = new List<Caravan>();
        public List<CaptureOperation> captureOperations = new List<CaptureOperation>();
        public HospitalState hospital = new HospitalState();
        public List<Employee> employees = new List<Employee>();
        public List<EmployeeCandidate> employeeCandidates = new List<EmployeeCandidate>();
        public int hiringSlots;
        public List<AuxiliaryBuildingState> auxiliaryBuildings = new List<AuxiliaryBuildingState>();
        public List<string> seenExpansionEventIds = new List<string>();
        public List<EventHistoryEntry> eventHistory = new List<EventHistoryEntry>();
        public Dictionary<string, int> eventCooldowns = new Dictionary<string, int>();
        public List<JsonElement> deferredEventEffects = new List<JsonElement>();
        public MetaProgressState metaProgress = new MetaProgressState();
        public List<WeeklyFinanceReport> weeklyReports = new List<WeeklyFinanceReport>();
        public bool marketRefreshDone;
        public List<string> purchasedUpgrades = new List<string>();
        public List<Character>? shooterCareerRoster;
        public BeautySalonState beautySalon = new BeautySalonState();
        public Dictionary<string, int> exhaustionUpgrades = new Dictionary<string, int>();
        public Dictionary<string, int> pleasureHouseUpgrades = new Dictionary<string, int>();
        public Dictionary<string, int> stripClubUpgrades = new Dictionary<string, int>();
        public RestZoneState restZone = new RestZoneState();
        public List<ClientContract> contracts = new List<ClientContract>();
        public List<SlaveBuyerContract> slaveContracts = new List<SlaveBuyerContract>();
        public Dictionary<string, StandingRecord> buyerStandings = new Dictionary<string, StandingRecord>();
        public List<TradeSupplyContract> tradeSupplyContracts = new List<TradeSupplyContract>();
        public List<CaptiveLotOffer> captiveLots = new List<CaptiveLotOffer>();
        public List<string> reservedCaptiveLotIds = new List<string>();
        public AuctionHouseState auctionHouse = new AuctionHouseState();
        public Dictionary<string, int> venueCapacity = new Dictionary<string, int>();
        public Dictionary<string, JsonElement> venueRequests = new Dictionary<string, JsonElement>();
        public Dictionary<string, int> marketImprovements = new Dictionary<string, int>();
        public JsonElement? marketRequest;
        public MezzanineState mezzanine = new MezzanineState();
        public JsonElement? cityPlan;
        public CityEconomyState cityEconomy = new CityEconomyState();
        public int? cityHubOpenedAt;
        public WarehouseState warehouse = new WarehouseState();
        public BoilerHouseState boilerHouse = new BoilerHouseState();
        public CampaignScriptState campaignScript = new CampaignScriptState();
        public List<string> log = new List<string>();
        public Dictionary<string, double> marketDemand = new Dictionary<string, double>();
        public Dictionary<string, int> regionalStanding = new Dictionary<string, int>();
        public ShooterCareerSave? shooterCareer;
        public RaceState? race;
    }

    public enum EmployeeSpecialty
    {
        teacher,
        coach,
        clinician,
        nurse,
        midwife,
        psychologist,
        escort,
        guard,
        secretary,
        lawyer,
        attendant,
        mistress,
        master,
        janitor,
        auctioneer,
        appraiser,
        dj,
        administrator,
        financier,
        trainer,
    }

    public enum EmployeeGender
    {
        women,
        men,
    }

    public enum EmployeeStatus
    {
        active,
        leave,
    }

    public enum BuildingOperationalStatus
    {
        unbuilt,
        unstaffed,
        operating,
    }

    public sealed class AuxiliaryBuildingState
    {
        public string id = string.Empty;
        public int level;
        public List<string?> assignedEmployeeIds = new List<string?>();
        public int? upgradeWeeksRemaining;
        public int? upgradeTargetLevel;
    }

    public sealed class Employee
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string specialty = string.Empty;
        public EmployeeGender gender;
        public int skill;
        public int experience;
        public int morale;
        public int weeklyWage;
        public string image = string.Empty;
        public string? model3d;
        public EmployeeStatus status = EmployeeStatus.active;
        public string? assignedBuildingId;
        public int hiredWeek;
        public int? contractEndWeek;
        public int? goodWeeksStreak;
    }

    public sealed class EmployeeCandidate
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string specialty = string.Empty;
        public EmployeeGender gender;
        public int skill;
        public int experience;
        public int morale;
        public int weeklyWage;
        public string image = string.Empty;
        public string? model3d;
    }

    public sealed class BuildingWeeklyEffects
    {
        public int employeeTrainingBonus;
        public int employeeMoraleBonus;
        public int rosterHealthRecovery;
        public int guardStrength;
        public List<EscortContribution> escortCrew = new List<EscortContribution>();
        public int leadershipRelief;
        public int scandalRiskReduction;
        public int auctioneerSaleBonus;
        public int raidRiskReduction;
        public int raidVictoryBonus;
        public int nurseBonus;
        public int midwifeBonus;
        public int bdsmEscapeReduction;
        public int bdsmTraining;
        public int buildingsUpkeep;
        public int venueRevenueBonusPercent;
        public int qualityBonusPercent;
        public int speedBonusPercent;
        public int riskReductionBonusPercent;
        public List<string> operationalBuildingIds = new List<string>();
    }

    public sealed class EscortContribution
    {
        public string name = string.Empty;
        public int skill;
        public int loyalty;
    }

    public sealed class BankruptcyCase
    {
        public string id = string.Empty;
        public string status = string.Empty;
        public int weekFiled;
        public int termWeeks;
        public int weeksRemaining;
        public int weeklyFee;
        public bool loanMoratorium;
        public bool resolved;
        public int debtHaircut;
        public int reputationPenalty;
        public List<string> logs = new List<string>();
    }

    public enum BuildingId
    {
        school,
        self_development_center,
        clinic,
        hospital,
        caravan_depot,
        guard_post,
        bdsm_room,
        ceo_office,
        auction_house,
        legal_dept,
        training_grounds,
    }

    /// <summary>Порт `calculateAttractiveness` из gameEngine.ts.</summary>
    public static class CharacterAttractiveness
    {
        public static int Calculate(Character char_)
        {
            var score = 50;
            score += char_.headHairLength > 10 ? 15 : 5;
            score += (char_.headHairStyle.Contains("Layered") || char_.headHairStyle.Contains("Designer")) ? 10 : 0;
            score += string.IsNullOrEmpty(char_.pubicHairStyle) ? 0 : 8;
            score += (char_.facialHairStyle != "None" && char_.facialHairStyle != "Clean Shaven") ? 5 : 2;
            score += char_.tanningLevel > 20 ? 10 : 0;
            score += (char_.skinCondition == "Flawless" || char_.skinCondition == "Clear") ? 12 : -5;
            score += (int)Math.Floor(char_.skill * 0.1);
            return Math.Min(100, Math.Max(10, score));
        }
    }

    // --- Types added for CampaignWeek port (stubs, filled in as engines are ported) ---

    public sealed class CaptureOperation
    {
        public string id = string.Empty;
        public string codename = string.Empty;
        public string targetName = string.Empty;
        public string targetRegionName = string.Empty;
        public string leaderName = string.Empty;
        public string? leaderId;
        public List<string> squadIds = new List<string>();
        public int squadAvgSkill;
        public int squadAvgLoyalty;
        public int bounty;
        public int weeksRemaining;
        public int raidsTriggered;
        public string status = "outbound";
    }

    public sealed class HospitalState
    {
        public WardCounts wardCounts = new WardCounts();
        public HospitalEquipment equipment = new HospitalEquipment();
        public List<HospitalPatient> patients = new List<HospitalPatient>();
        public List<string> ledger = new List<string>();
    }

    public sealed class WardCounts
    {
        public int ward_standard;
        public int ward_comfort;
        public int ward_surgical;
        public int ward_icu;
    }

    public sealed class HospitalEquipment
    {
        public int eq_sterile;
        public int eq_analgesia;
        public int eq_infant;
        public int eq_emergency;
    }

    public sealed class HospitalPatient
    {
        public string characterId = string.Empty;
        public string characterName = string.Empty;
        public int weeksRemaining;
        public string? wardId;
    }

    public sealed class EventHistoryEntry
    {
        public string id = string.Empty;
        public int week;
        public string kind = "legacy";
    }

    public sealed class MetaProgressState
    {
        public int week;
        public int funds;
        public int reputation;
        public bool isBankrupt;
        public Dictionary<string, JsonElement> achievements = new Dictionary<string, JsonElement>();
        public MetaProgressStats stats = new MetaProgressStats();
        public MetaProgressPrestige prestige = new MetaProgressPrestige();
        public string goalStatus = "ongoing";
        public int? endingWeek;
    }

    public sealed class MetaProgressStats
    {
        public int totalRevenue;
        public int totalExpenses;
        public int totalNetIncome;
        public int peakFunds;
        public int peakWeek;
        public int auctionsCompleted;
        public int auctionBestSale;
        public int caravansDispatched;
        public int caravansCompleted;
        public int caravansLost;
        public int raidsSurvived;
        public int captureOpsCompleted;
        public int slavesAcquired;
        public int employeesHired;
        public int buildingsConstructed;
        public int loansTaken;
        public int loansRepaid;
        public int births;
        public int warehouseLevel;
        public int progressionItemsSold;
        public int racesWon;
        public int raceBestPurse;
        public int raceEarnings;
    }

    public sealed class MetaProgressPrestige
    {
        public int level;
        public int victories;
        public int progressionPoints;
    }

    public sealed class BeautySalonState
    {
        public int level;
        public string? managerId;
        public string managerTraitId = string.Empty;
        public int supplies;
        public List<ScheduledTreatment> scheduledTreatments = new List<ScheduledTreatment>();
        public int totalRevenue;
    }

    public sealed class ScheduledTreatment
    {
        public string id = string.Empty;
        public string characterName = string.Empty;
        public string treatmentId = string.Empty;
        public int nextRunWeek;
        public int intervalWeeks;
        public bool isAutomatic;
    }

    public sealed class RestZoneState
    {
        public int seats;
        public List<string> attendantIds = new List<string>();
        public List<RestPlacement> placements = new List<RestPlacement>();
        public int totalWeeksHosted;
        public int totalSpent;
    }

    public sealed class RestPlacement
    {
        public string id = string.Empty;
        public string characterId = string.Empty;
        public string characterName = string.Empty;
        public string programName = string.Empty;
        public int weeksTotal;
        public int weeksRemaining;
        public string returnVenue = "trade";
        public int admittedWeek;
    }

    public sealed class ClientContract
    {
        public string id = string.Empty;
        public string title = string.Empty;
        public string clientName = string.Empty;
        public string description = string.Empty;
        public int rewardFunds;
        public int rewardReputation;
        public int requiredAttractiveness;
        public int durationWeeks;
        public int weeksRemaining;
        public string status = "active";
        public List<string> assignedOperativeIds = new List<string>();
        public string? failedReason;
    }

    public sealed class SlaveBuyerContract
    {
        public string id = string.Empty;
        public string channel = string.Empty;
        public string buyerName = string.Empty;
        public string buyerType = string.Empty;
        public string title = string.Empty;
        public string description = string.Empty;
        public string regionId = string.Empty;
        public string regionName = string.Empty;
        public int quantityWanted;
        public int quantityDelivered;
        public string minQuality = "any";
        public int pricePerHead;
        public string demandTier = string.Empty;
        public int sourcePriceBenchmark;
        public int rewardReputation;
        public int riskReputation;
        public int riskPercent;
        public int startWeek;
        public int termWeeks;
        public int failurePenalty;
        public int completionBonusReputation;
        public int deadlineWeek;
        public int quantityOverDelivered;
        public int kpiOverdeliveryBonusPerHead;
        public int kpiDeadlineBonusReputation;
        public int kpiDeadlineBonusMoney;
        public bool kpiBonusPaid;
        public int weeksRemaining;
        public string status = "active";
    }

    public sealed class StandingRecord
    {
        public int reputation;
    }

    public sealed class TradeSupplyContract
    {
        public string id = string.Empty;
        public string regionId = string.Empty;
        public string regionName = string.Empty;
        public string quality = string.Empty;
        public int weeksRemaining;
        public int totalPurchased;
        public int totalSpent;
        public int purchasedThisWeek;
    }

    public sealed class CaptiveLotOffer
    {
        public string id = string.Empty;
        public string regionId = string.Empty;
        public string regionName = string.Empty;
        public string quality = string.Empty;
        public int quantity;
        public int cost;
        public int pricePerHead;
    }

    public sealed class AuctionHouseState
    {
        public List<AuctionLot> pendingLots = new List<AuctionLot>();
        public List<AuctionSale> recentSales = new List<AuctionSale>();
        public List<string> pendingSaleConsents = new List<string>();
        public List<AuctionInspection> inspections = new List<AuctionInspection>();
        public int inspectWeek;
        public int inspectChargesUsed;
    }

    public sealed class AuctionLot
    {
        public string id = string.Empty;
        public string productName = string.Empty;
        public int appraisedValue;
    }

    public sealed class AuctionSale
    {
        public string lotId = string.Empty;
        public int price;
    }

    public sealed class AuctionInspection
    {
        public string lotId = string.Empty;
        public bool isCounterfeit;
    }

    public sealed class MezzanineState
    {
        public string? selectedRegionId;
        public string? selectedCity;
        public string viewMode = "region";
        public int gridSize;
        public MezOffset offset = new MezOffset();
        public int citySeed;
    }

    public sealed class MezOffset
    {
        public int x;
        public int y;
    }

    public sealed class CityEconomyState
    {
        public int schemaVersion;
        public CityEconomyReport? lastReport;
    }

    public sealed class CityEconomyReport
    {
        public CityEconomyIncome income = new CityEconomyIncome();
        public CityEconomyExpenses expenses = new CityEconomyExpenses();
        public int constructionSpend;
        public int built;
        public int treasuryDelta;
    }

    public sealed class CityEconomyIncome
    {
        public int employmentTax;
        public int parks;
        public int fees;
    }

    public sealed class CityEconomyExpenses
    {
        public int upkeep;
        public int unemployment;
        public int construction;
    }

    public sealed class WarehouseState
    {
        public int level;
        public int capacity;
        public int occupancy;
        public WarehouseAutomation automation = new WarehouseAutomation();
        public int autoOpsPerWeek;
        public int lastCalculatedWeek;
    }

    public sealed class WarehouseAutomation
    {
        public bool conveyor;
        public bool lift;
        public bool asrs;
        public bool wms;
    }

    public sealed class BoilerHouseState
    {
        public List<BoilerState> boilers = new List<BoilerState>();
        public BoilerAutomation automation = new BoilerAutomation();
        public BoilerFuelStock fuelStock = new BoilerFuelStock();
        public int temperature;
        public int lastCalculatedWeek;
        public int coldWeeks;
        public int breakdowns;
    }

    public sealed class BoilerState
    {
        public string id = string.Empty;
        public string status = "running";
        public int wear;
        public int hoursPerWeek;
        public string fuel = "coal";
        public int? brokenSinceWeek;
    }

    public sealed class BoilerAutomation
    {
        public bool enabled;
        public int reserveWeeks;
        public int weeklyBudget;
        public bool autoRepair;
        public bool autoStart;
        public bool autoStop;
        public string preferredFuel = "coal";
    }

    public sealed class BoilerFuelStock
    {
        public int coal;
        public int gas;
        public int bio;
    }

    public sealed class CampaignScriptState
    {
        public string actId = string.Empty;
        public int enteredWeek;
    }

    public sealed class ShooterCareerSave
    {
        public int xp;
        public int rank;
        public ArenaSeasonState? season;
        [JsonIgnore]
        public List<Challenge> challenges = new List<Challenge>();
        public int challengesIssuedWeek;
    }

    public sealed class HospitalStaffEffects
    {
        public int rosterHealthRecovery;
        public int nurseBonus;
        public int midwifeBonus;
    }
}
