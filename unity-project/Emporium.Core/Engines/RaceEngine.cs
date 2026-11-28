using System;
using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Abstractions;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>
    /// Порт `raceEngine.ts` — чистая логика гонки без React. Вся случайность
    /// идёт через <see cref="IRandom"/>, поэтому веб-тест и C#-порт считают
    /// одинаковый результат из одного seed (битовая сверка с фикстурой).
    /// </summary>
    public static class RaceEngine
    {
        public const int BaseForm = 50;
        public const int MaxForm = 100;
        public const int MaxFatigue = 100;
        public const int FatiguePerRace = 15;
        public const double DopingChancePerRace = 0.08;
        public const double DopingDetectionChance = 0.6;
        public const int DopingFineMultiplier = 3;
        public const int StableUpkeepPerHorse = 500;
        public const int EventHistoryLimit = 40;

        private static int Clamp01(double value) => (int)Math.Max(0, Math.Min(100, Math.Floor(value)));

        public static List<RaceHorse> DefaultHorses()
        {
            return new List<RaceHorse>
            {
                new RaceHorse { id = "horse_starter_1", name = "Гроза", form = 65, fatigue = 10, doping = 0, owner = "player", playerOwned = true, acquiredWeek = 1, racesRun = 0, racesWon = 0, lifetimeEarnings = 0, status = "active" },
                new RaceHorse { id = "horse_starter_2", name = "Молния", form = 55, fatigue = 20, doping = 0, owner = "player", playerOwned = true, acquiredWeek = 1, racesRun = 0, racesWon = 0, lifetimeEarnings = 0, status = "active" },
                new RaceHorse { id = "horse_starter_3", name = "Тень", form = 45, fatigue = 5, doping = 0, owner = "player", playerOwned = true, acquiredWeek = 1, racesRun = 0, racesWon = 0, lifetimeEarnings = 0, status = "active" },
            };
        }

        public static RaceState CreateInitialState(int week)
        {
            var horses = DefaultHorses().Select((horse, index) => new RaceHorse
            {
                id = $"horse_{week}_{index}",
                name = horse.name,
                form = horse.form,
                fatigue = horse.fatigue,
                doping = horse.doping,
                owner = horse.owner,
                playerOwned = horse.playerOwned,
                acquiredWeek = week,
                racesRun = horse.racesRun,
                racesWon = horse.racesWon,
                lifetimeEarnings = horse.lifetimeEarnings,
                status = horse.status
            }).ToList();

            return new RaceState
            {
                horses = horses,
                events = new List<RaceEvent>(),
                activeBet = null,
                stats = new RaceStats(),
                lastWeeklyReport = null
            };
        }

        /// <summary>Шанс победы лошади в заезде с учётом формы, усталости, допинга и погоды.</summary>
        public static double HorseWinChance(RaceHorse horse, string weather)
        {
            var chance = horse.form / (double)MaxForm;
            chance *= 1 - horse.fatigue / (double)(MaxFatigue * 2);
            chance *= 1 + horse.doping / (double)MaxForm * 0.3;
            if (weather == "rain") chance *= 0.9;
            if (weather == "heat") chance *= 0.95;
            return Math.Max(0.01, Math.Min(0.99, chance));
        }

        public static bool RollDopingDetected(IRandom random) => random.NextDouble() < DopingDetectionChance;

        public sealed class BetResult
        {
            public RaceState state = new RaceState();
            public bool accepted;
            public int fundsDelta;
            public string? log;
        }

        /// <summary>Принимает ставку на лошадь в запланированном заезде.</summary>
        public static BetResult PlaceBet(RaceState state, int funds, string eventId, string horseId, int amount)
        {
            var ev = state.events.FirstOrDefault(e => e.id == eventId);
            if (ev == null || ev.status != "scheduled")
                return new BetResult { state = state, accepted = false, fundsDelta = 0, log = "Заезд не найден или уже завершён." };

            var horse = state.horses.FirstOrDefault(h => h.id == horseId);
            if (horse == null || horse.status != "active")
                return new BetResult { state = state, accepted = false, fundsDelta = 0, log = "Лошадь не найдена или не готова к заезду." };

            var betAmount = Math.Max(0, amount);
            if (betAmount == 0 || betAmount > funds)
                return new BetResult { state = state, accepted = false, fundsDelta = 0, log = "Неверная сумма ставки или недостаточно средств." };

            if (state.activeBet != null)
                return new BetResult { state = state, accepted = false, fundsDelta = 0, log = "Уже сделана ставка на этот заезд." };

            var next = CloneState(state);
            next.activeBet = new RaceBet { eventId = eventId, horseId = horseId, amount = betAmount };
            return new BetResult { state = next, accepted = true, fundsDelta = -betAmount, log = $"Ставка {betAmount} на {horse.name} принята." };
        }

        public sealed class ResolveResult
        {
            public RaceEvent event_ = new RaceEvent();
            public List<RaceHorse> horses = new List<RaceHorse>();
            public string? winnerId;
            public bool scandal;
            public Dictionary<string, int> payouts = new Dictionary<string, int>();
            public List<string> logs = new List<string>();
        }

        /// <summary>
        /// Разрешает один заезд: взвешенный розыгрыш победителя, допинг-скандал
        /// (победа аннулируется + штраф, ставки возвращаются), обновление лошадей.
        /// </summary>
        public static ResolveResult ResolveRace(RaceEvent event_, List<RaceHorse> horses, IRandom random)
        {
            var logs = new List<string>();
            var active = horses.Where(h => h.status == "active").ToList();
            if (active.Count == 0)
            {
                return new ResolveResult
                {
                    event_ = CopyEvent(event_, "cancelled", null, false),
                    horses = horses,
                    winnerId = null,
                    scandal = false,
                    payouts = new Dictionary<string, int>(),
                    logs = new List<string> { "Заезд отменён: нет активных лошадей." }
                };
            }

            var chances = active.Select(h => HorseWinChance(h, event_.weather)).ToList();
            var totalChance = chances.Sum();
            var roll = random.NextDouble() * totalChance;
            var winnerIndex = -1;
            for (var i = 0; i < active.Count; i++)
            {
                roll -= chances[i];
                if (roll <= 0) { winnerIndex = i; break; }
            }

            if (winnerIndex < 0) winnerIndex = active.Count - 1;
            var winner = active[winnerIndex];

            // ВНИМАНИЕ: как в TS, isWinner сравнивает индекс в ПОЛНОМ массиве с
            // индексом в массиве активных — при наличии неактивных лошадей это
            // может разойтись. Повторяем один в один ради битовой сверки.
            var updatedHorses = new List<RaceHorse>();
            for (var index = 0; index < horses.Count; index++)
            {
                var h = horses[index];
                var isWinner = index == winnerIndex;
                var next = CopyHorse(h);
                next.racesRun = h.racesRun + 1;
                next.fatigue = Clamp01(h.fatigue + FatiguePerRace);
                if (isWinner)
                {
                    next.racesWon += 1;
                    next.lifetimeEarnings += (int)Math.Floor(event_.purse * 0.5);
                }

                if (h.doping > 0 && random.NextDouble() < DopingChancePerRace)
                {
                    next.doping = Clamp01(h.doping + 10);
                }

                updatedHorses.Add(next);
            }

            var winnerUpdated = updatedHorses.FirstOrDefault(h => h.id == winner.id);
            var scandal = false;
            var payouts = new Dictionary<string, int>();

            if (winnerUpdated != null && winnerUpdated.doping > 0 && RollDopingDetected(random))
            {
                scandal = true;
                logs.Add($"ДОПИНГ-СКАНДАЛ: {winnerUpdated.name} disqualified — заезд отменён, ставки возвращены, штраф {event_.purse * DopingFineMultiplier}.");
            }
            else
            {
                var placed = updatedHorses.Where(h => h.id == winner.id || h.racesWon > 0).ToList();
                var share = (int)Math.Floor(event_.purse / (double)Math.Max(1, placed.Count));
                foreach (var h in placed)
                {
                    payouts[h.id] = share;
                }

                logs.Add($"{winner.name} wins {event_.name} ({event_.weather}) — purse {event_.purse}.");
            }

            var results = new Dictionary<string, RaceResultEntry>();
            foreach (var h in updatedHorses)
            {
                results[h.id] = new RaceResultEntry
                {
                    odds = 1 / Math.Max(0.01, HorseWinChance(h, event_.weather)),
                    placed = payouts.TryGetValue(h.id, out var pv) && pv > 0
                };
            }

            var finishedEvent = CopyEvent(event_, "completed", winner.id, scandal);
            finishedEvent.results = results;

            return new ResolveResult
            {
                event_ = finishedEvent,
                horses = updatedHorses,
                winnerId = winner.id,
                scandal = scandal,
                payouts = payouts,
                logs = logs
            };
        }

        public sealed class WeekResult
        {
            public RaceState state = new RaceState();
            public int revenue;
            public int expenses;
            public int racesWon;
            public int bestPurse;
            public List<string> logs = new List<string>();
        }

        /// <summary>
        /// Продвигает конюшню на одну неделю кампании: разрешает пришедшие заезды,
        /// берёт содержание за активных лошадей, начисляет выигрыши и ставки.
        /// </summary>
        public static WeekResult AdvanceRaceWeek(RaceState state, int week, IRandom random)
        {
            var revenue = 0;
            var expenses = 0;
            var racesWon = 0;
            var bestPurse = 0;
            var logs = new List<string>();
            var horses = state.horses;
            var nextEvents = new List<RaceEvent>();
            var activeBet = state.activeBet;

            foreach (var ev in state.events)
            {
                if (ev.status == "scheduled" && ev.week <= week && horses.Count > 0)
                {
                    var result = ResolveRace(ev, horses, random);
                    horses = result.horses;
                    nextEvents.Add(result.event_);

                    foreach (var kv in result.payouts)
                    {
                        var horse = horses.FirstOrDefault(h => h.id == kv.Key);
                        if (horse != null && horse.playerOwned && kv.Value > 0)
                        {
                            revenue += kv.Value;
                            logs.Add($"{horse.name} won {ev.name} — prize {kv.Value} to the treasury.");
                        }
                    }

                    if (activeBet != null && activeBet.eventId == ev.id)
                    {
                        var betHorse = horses.FirstOrDefault(h => h.id == activeBet.horseId);
                        var won = betHorse != null && betHorse.id == result.winnerId;
                        var odds = result.event_.results != null && result.event_.results.TryGetValue(activeBet.horseId, out var re) ? re.odds : 1;
                        var payout = won ? (int)Math.Floor(activeBet.amount * Math.Max(1, odds)) : 0;
                        revenue += payout;
                        var horseName = betHorse != null ? betHorse.name : activeBet.horseId;
                        if (won)
                        {
                            logs.Add($"Ставка на {horseName} выиграла — выплата {payout}.");
                        }
                        else
                        {
                            logs.Add($"Ставка на {horseName} проиграла.");
                        }
                    }

                    if (result.scandal)
                    {
                        expenses += result.event_.purse * DopingFineMultiplier;
                    }
                    else if (result.winnerId != null)
                    {
                        racesWon += 1;
                        bestPurse = Math.Max(bestPurse, result.event_.purse);
                    }
                }
                else
                {
                    nextEvents.Add(ev);
                }
            }

            var activeCount = horses.Count(h => h.status == "active");
            expenses += activeCount * StableUpkeepPerHorse;
            if (activeCount > 0)
            {
                logs.Add($"Содержание конюшни: {activeCount} лошадей · -{activeCount * StableUpkeepPerHorse}.");
            }

            var nextState = new RaceState
            {
                horses = horses,
                events = nextEvents.TakeLast(EventHistoryLimit).ToList(),
                activeBet = null,
                stats = new RaceStats
                {
                    racesTotal = state.stats.racesTotal + nextEvents.Count(e => e.status == "completed" && e.week == week),
                    racesWon = state.stats.racesWon,
                    earnings = state.stats.earnings + revenue,
                    spent = state.stats.spent + expenses,
                    raceBestPurse = Math.Max(state.stats.raceBestPurse, bestPurse)
                },
                lastWeeklyReport = new RaceWeeklyReport { revenue = revenue, expenses = expenses }
            };

            return new WeekResult
            {
                state = nextState,
                revenue = revenue,
                expenses = expenses,
                racesWon = racesWon,
                bestPurse = bestPurse,
                logs = logs
            };
        }

        private static RaceHorse CopyHorse(RaceHorse h) => new RaceHorse
        {
            id = h.id,
            name = h.name,
            form = h.form,
            fatigue = h.fatigue,
            doping = h.doping,
            owner = h.owner,
            playerOwned = h.playerOwned,
            acquiredWeek = h.acquiredWeek,
            racesRun = h.racesRun,
            racesWon = h.racesWon,
            lifetimeEarnings = h.lifetimeEarnings,
            status = h.status
        };

        private static RaceEvent CopyEvent(RaceEvent e, string status, string? winnerId, bool scandal)
        {
            var copy = new RaceEvent
            {
                id = e.id,
                week = e.week,
                name = e.name,
                purse = e.purse,
                entryFee = e.entryFee,
                weather = e.weather,
                status = status,
                winnerId = winnerId,
                dopingScandal = scandal
            };
            if (e.results != null)
            {
                copy.results = e.results.ToDictionary(kv => kv.Key, kv => new RaceResultEntry { odds = kv.Value.odds, placed = kv.Value.placed });
            }

            return copy;
        }

        private static RaceState CloneState(RaceState s) => new RaceState
        {
            horses = s.horses.Select(CopyHorse).ToList(),
            events = s.events.Select(e => CopyEvent(e, e.status, e.winnerId, e.dopingScandal)).ToList(),
            activeBet = s.activeBet != null ? new RaceBet { eventId = s.activeBet.eventId, horseId = s.activeBet.horseId, amount = s.activeBet.amount } : null,
            stats = new RaceStats { racesTotal = s.stats.racesTotal, racesWon = s.stats.racesWon, earnings = s.stats.earnings, spent = s.stats.spent, raceBestPurse = s.stats.raceBestPurse },
            lastWeeklyReport = s.lastWeeklyReport != null ? new RaceWeeklyReport { revenue = s.lastWeeklyReport.revenue, expenses = s.lastWeeklyReport.expenses } : null
        };
    }
}