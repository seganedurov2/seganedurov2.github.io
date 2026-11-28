using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Emporium.Core.Abstractions;
using Emporium.Core.Campaign;

namespace Emporium.Core.Data
{
    /// <summary>
    /// Миграция сейва кампании: порт `migrateCampaignState` из `saveState.ts`.
    /// Приводит старые слоты (0.1.0 → 0.9.5) к текущей схеме версии 5.
    ///
    /// Стратегия: CampaignState уже инициализирует все поля дефолтами, поэтому
    /// отсутствующие поля остаются при дефолте. Миграция нормализует только
    /// верхнеуровневые скалярные поля и гарантирует, что коллекции не null.
    /// Глубокая нормализация вложенных объектов (roster, hospital, buildings)
    /// добавляется по мере переноса normalize-функций из TS.
    /// </summary>
    public static class SaveMigration
    {
        private const int CurrentVersion = 5;
        private const string DefaultCampaignName = "Emporium";
        private static readonly string[] LegacyCampaignNames = { "Калинковичи ЗБХ", "Калинковичи" };

        /// <summary>
        /// Приводит десериализованное состояние к актуальной схеме.
        /// Возвращает новое CampaignState с нормализованными скалярами и версиями.
        /// </summary>
        public static CampaignState Migrate(CampaignState? state)
        {
            if (state == null)
                return CreateInitial(1);

            var week = ClampWeek(state.week);
            var funds = ClampNonNegative(state.funds);
            var reputation = ClampNonNegative(state.reputation);
            var campaignName = NormalizeCampaignName(state.campaignName);

            return new CampaignState
            {
                version = CurrentVersion,
                slot = state.slot,
                campaignName = campaignName,
                week = week,
                funds = funds,
                reputation = reputation,
                isBankrupt = state.isBankrupt,
                isReceivership = state.isReceivership,
                bankruptcyCase = state.bankruptcyCase,
                activeLoan = state.activeLoan,
                lastWeeklyReport = state.lastWeeklyReport,
                roster = state.roster ?? new List<Character>(),
                marketPool = state.marketPool ?? new List<Character>(),
                reservedMarketCharacterIds = state.reservedMarketCharacterIds ?? new List<string>(),
                dependents = state.dependents ?? new List<Dependent>(),
                caravans = state.caravans ?? new List<Caravan>(),
                captureOperations = state.captureOperations ?? new List<CaptureOperation>(),
                hospital = state.hospital ?? new HospitalState(),
                employees = state.employees ?? new List<Employee>(),
                employeeCandidates = state.employeeCandidates ?? new List<EmployeeCandidate>(),
                hiringSlots = Math.Max(12, state.hiringSlots),
                auxiliaryBuildings = state.auxiliaryBuildings ?? new List<AuxiliaryBuildingState>(),
                seenExpansionEventIds = state.seenExpansionEventIds ?? new List<string>(),
                eventHistory = state.eventHistory ?? new List<EventHistoryEntry>(),
                eventCooldowns = state.eventCooldowns ?? new Dictionary<string, int>(),
                deferredEventEffects = state.deferredEventEffects ?? new List<JsonElement>(),
                metaProgress = state.metaProgress ?? new MetaProgressState(),
                weeklyReports = state.weeklyReports ?? new List<WeeklyFinanceReport>(),
                marketRefreshDone = state.marketRefreshDone,
                purchasedUpgrades = state.purchasedUpgrades ?? new List<string>(),
                shooterCareerRoster = state.shooterCareerRoster ?? new List<Character>(),
                beautySalon = state.beautySalon ?? new BeautySalonState(),
                exhaustionUpgrades = state.exhaustionUpgrades ?? new Dictionary<string, int>(),
                pleasureHouseUpgrades = state.pleasureHouseUpgrades ?? new Dictionary<string, int>(),
                stripClubUpgrades = state.stripClubUpgrades ?? new Dictionary<string, int>(),
                restZone = state.restZone ?? new RestZoneState(),
                contracts = state.contracts ?? new List<ClientContract>(),
                slaveContracts = state.slaveContracts ?? new List<SlaveBuyerContract>(),
                buyerStandings = state.buyerStandings ?? new Dictionary<string, StandingRecord>(),
                tradeSupplyContracts = state.tradeSupplyContracts ?? new List<TradeSupplyContract>(),
                captiveLots = state.captiveLots ?? new List<CaptiveLotOffer>(),
                reservedCaptiveLotIds = state.reservedCaptiveLotIds ?? new List<string>(),
                auctionHouse = state.auctionHouse ?? new AuctionHouseState(),
                venueCapacity = state.venueCapacity ?? new Dictionary<string, int>(),
                venueRequests = state.venueRequests ?? new Dictionary<string, JsonElement>(),
                marketImprovements = state.marketImprovements ?? new Dictionary<string, int>(),
                marketRequest = state.marketRequest,
                mezzanine = state.mezzanine ?? new MezzanineState(),
                cityPlan = state.cityPlan,
                cityEconomy = state.cityEconomy ?? new CityEconomyState(),
                cityHubOpenedAt = state.cityHubOpenedAt,
                warehouse = state.warehouse ?? new WarehouseState(),
                boilerHouse = state.boilerHouse ?? new BoilerHouseState(),
                campaignScript = state.campaignScript ?? CampaignScript.Create(week),
                log = state.log ?? new List<string>(),
                marketDemand = state.marketDemand ?? new Dictionary<string, double>(),
                regionalStanding = state.regionalStanding ?? new Dictionary<string, int>(),
                shooterCareer = state.shooterCareer,
                race = state.race,
            };
        }

        /// <summary>
        /// Запускает миграцию на уже десериализованном объекте (например, после
        /// <see cref="SaveSystem.TryLoad"/>). Возвращает нормализованное состояние.
        /// </summary>
        public static bool TryMigrate(string? json, out CampaignState? state, out string? error)
        {
            if (!SaveSystem.TryLoad(json, out var loaded, out error))
            {
                state = null;
                return false;
            }

            state = Migrate(loaded);
            return true;
        }

        private static CampaignState CreateInitial(int week)
            => new CampaignState
            {
                version = CurrentVersion,
                campaignName = DefaultCampaignName,
                week = Math.Max(1, week),
                funds = 0,
                reputation = 0,
                campaignScript = CampaignScript.Create(week),
            };

        private static int ClampWeek(int week) => Math.Max(1, week);

        private static int ClampNonNegative(int value) => Math.Max(0, value);

        private static string NormalizeCampaignName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return DefaultCampaignName;

            var trimmed = name.Trim();
            if (trimmed.Length == 0)
                return DefaultCampaignName;

            foreach (var legacy in LegacyCampaignNames)
                if (trimmed == legacy)
                    return DefaultCampaignName;

            return trimmed;
        }
    }
}
