using System;
using System.Collections.Generic;
using Emporium.Core.Abstractions;
using Emporium.Core.Data;

namespace Emporium.Core.Campaign
{
    /// <summary>
    /// Порт app/src/shooter/career.ts — чистая математика карьеры арены.
    ///
    /// Все функции здесь детерминированы, кроме тех, которым нужны время и id:
    /// они получают <see cref="IClock"/> и <see cref="IIdSource"/> параметрами,
    /// потому что в TS там были `Date.now()` и `Math.random()`.
    /// </summary>
    public static class Career
    {
        /// <summary>Недель в одном сезоне арены (порт `SEASON_LENGTH_WEEKS`).</summary>
        public const int SeasonLengthWeeks = 8;

        /// <summary>Максимальный ранг, доступный за сезон (порт `SEASON_MAX_REACHABLE_RANK`).</summary>
        public const int SeasonMaxReachableRank = 15;

        public static readonly int[] XpPerRank =
        {
            0, 1000, 2500, 5000, 9000, 14000, 20000, 27000, 35000, 44000, 54000,
            65000, 77000, 90000, 104000, 119000, 135000, 152000, 170000, 189000,
            209000, 230000, 252000, 275000, 299000, 324000, 350000, 377000, 405000,
            434000, 464000,
        };

        /// <summary>Ранг по общему XP: последний порог, который уже набран.</summary>
        public static int CalculateRank(int xp)
        {
            for (var i = XpPerRank.Length - 1; i >= 0; i--)
            {
                if (xp >= XpPerRank[i]) return i;
            }
            return 0;
        }

        public static int CalculateXpForNextRank(int rank)
        {
            if (rank >= XpPerRank.Length - 1) return 0;
            return XpPerRank[rank + 1];
        }

        private static readonly Dictionary<MatchMode, double> ModeMultipliers = new Dictionary<MatchMode, double>
        {
            [MatchMode.team_deathmatch] = 1.0,
            [MatchMode.battle_royale] = 1.5,
            [MatchMode.capture_flag] = 1.2,
            [MatchMode.control_points] = 1.1,
            [MatchMode.hostage_rescue] = 1.3,
            [MatchMode.one_vs_all] = 1.4,
            [MatchMode.custom] = 0.8,
        };

        /// <summary>
        /// Награда за матч (порт `calculateMatchRewards`). Округление — `Math.Round`
        /// с MidpointRounding.AwayFromZero, как `Math.round` в JS: при Banker's
        /// rounding числа разъехались бы ровно на 0.5 и золотые фикстуры не сошлись.
        /// Сами множители целочисленные (см. ниже): плавающая точка здесь — только
        /// для длительности матча и бонуса за спешку.
        /// </summary>
        public static (int Xp, int Currency) CalculateMatchRewards(MatchOutcome outcome, int currentRank)
        {
            double xp = 0;
            double currency = 0;

            const double baseXp = 100;
            const double baseCurrency = 50;

            xp += baseXp;
            currency += baseCurrency;

            switch (outcome.result)
            {
                case MatchResult.win:
                    xp += 200;
                    currency += 150;
                    break;
                case MatchResult.draw:
                    xp += 100;
                    currency += 75;
                    break;
                default:
                    xp += 50;
                    currency += 25;
                    break;
            }

            xp += outcome.score * 2;
            xp += outcome.kills * 25;
            xp += outcome.binds * 30;
            xp += outcome.revives * 40;
            xp += outcome.captures * 50;

            if (outcome.mvp)
            {
                xp += 100;
                currency += 100;
            }

            var durationBonus = Math.Min(outcome.duration / 60, 10) * 10;
            xp += durationBonus;

            // `currentRank * 0.02` даёт двоичный хвост (6 * 0.02 = 0.12000000000000001),
            // и округление уезжает в зависимости от истории вычислений. Поэтому
            // ранговый и режимный множители считаются целыми сотыми — ровно как
            // в `career.ts` 0.9.5. Всё, что было дробным, стало целочисленным.
            var rankScale = 100 + currentRank * 2; // 100 = 1.00, 2 = 0.02 на ранг
            xp = RoundJs(xp * rankScale / 100);
            currency = RoundJs(currency * rankScale / 100);

            // Множители режима — десятые доли, тоже в целых сотых.
            var modeMultiplier = ModeMultipliers.TryGetValue(outcome.mode, out var value) ? value : 1;
            var modeScale = (int)RoundJs(modeMultiplier * 100);
            xp = RoundJs(xp * modeScale / 100);
            currency = RoundJs(currency * modeScale / 100);

            return ((int)xp, (int)currency);
        }

        /// <summary>`Math.round(x)` из JS: половина — вверх, а не к чётному.</summary>
        internal static double RoundJs(double value) => Math.Floor(value + 0.5);

        public static readonly (ChallengeObjectiveType type, int target, int xp, int currency)[] DailyChallengeTemplates =
        {
            (ChallengeObjectiveType.binds, 10, 500, 200),
            (ChallengeObjectiveType.kills, 5, 400, 150),
            (ChallengeObjectiveType.wins, 2, 600, 300),
            (ChallengeObjectiveType.revives, 3, 500, 250),
            (ChallengeObjectiveType.matches, 3, 300, 100),
        };

        /// <summary>
        /// Порт `generateDailyChallenges`. В TS id и `expiresAt` брались из
        /// `Date.now()`, поэтому здесь они приходят параметрами.
        /// </summary>
        public static List<Challenge> GenerateDailyChallenges(IIdSource ids, IClock clock)
        {
            var now = clock.NowMs;
            var result = new List<Challenge>(DailyChallengeTemplates.Length);
            for (var i = 0; i < DailyChallengeTemplates.Length; i++)
            {
                var (type, target, xp, currency) = DailyChallengeTemplates[i];
                result.Add(new Challenge
                {
                    id = ids.Next("daily"),
                    name = "Daily: " + TitleCase(type.ToString()),
                    description = $"Achieve {target} {type} in matches today",
                    type = ChallengeKind.daily,
                    objective = new ChallengeObjective { type = type },
                    progress = 0,
                    target = target,
                    rewardType = ChallengeRewardType.xp,
                    rewardValue = xp,
                    expiresAt = now + 24L * 60 * 60 * 1000,
                    completed = false,
                    claimed = false,
                    currencyReward = currency,
                });
            }
            return result;
        }

        public static readonly (ChallengeObjectiveType type, MatchMode? mode, int target, int xp, int currency)[] WeeklyChallengeTemplates =
        {
            (ChallengeObjectiveType.binds, null, 50, 2000, 1000),
            (ChallengeObjectiveType.wins, null, 10, 2500, 1500),
            (ChallengeObjectiveType.weapon_binds, null, 30, 2000, 1000),
            (ChallengeObjectiveType.mode_wins, MatchMode.battle_royale, 3, 3000, 2000),
            (ChallengeObjectiveType.captures, null, 10, 2500, 1500),
        };

        /// <summary>
        /// Порт `generateWeeklyChallenges`: в TS брались только первые три
        /// шаблона (`slice(0, 3)`), это сохранено намеренно.
        /// </summary>
        public static List<Challenge> GenerateWeeklyChallenges(IIdSource ids, IClock clock)
        {
            var now = clock.NowMs;
            var result = new List<Challenge>(3);
            for (var i = 0; i < 3 && i < WeeklyChallengeTemplates.Length; i++)
            {
                var (type, mode, target, xp, currency) = WeeklyChallengeTemplates[i];
                result.Add(new Challenge
                {
                    id = ids.Next("weekly"),
                    name = "Weekly: " + TitleCase(ReplaceFirst(type.ToString(), '_', ' ')),
                    description = $"Achieve {target} {ReplaceFirst(type.ToString(), '_', ' ')} this week",
                    type = ChallengeKind.weekly,
                    objective = new ChallengeObjective { type = type, mode = mode },
                    progress = 0,
                    target = target,
                    rewardType = ChallengeRewardType.xp,
                    rewardValue = xp,
                    expiresAt = now + 7L * 24 * 60 * 60 * 1000,
                    completed = false,
                    claimed = false,
                    currencyReward = currency,
                });
            }
            return result;
        }

        /// <summary>
        /// Порт `applyMatchToChallenges`: каждый матч двигает все челленджи, для
        /// которых он подходит. Завершённые и уже забранные строки не меняются.
        /// </summary>
        public static List<Challenge> ApplyMatchToChallenges(IReadOnlyList<Challenge> challenges, MatchOutcome outcome)
        {
            var result = new List<Challenge>(challenges.Count);
            foreach (var challenge in challenges)
            {
                if (challenge.claimed)
                {
                    result.Add(challenge);
                    continue;
                }

                var increment = ProgressFor(challenge.objective, outcome);
                if (increment <= 0)
                {
                    result.Add(challenge);
                    continue;
                }

                var progress = Math.Min(challenge.target, challenge.progress + increment);
                result.Add(new Challenge
                {
                    id = challenge.id,
                    name = challenge.name,
                    description = challenge.description,
                    type = challenge.type,
                    objective = challenge.objective,
                    progress = progress,
                    target = challenge.target,
                    rewardType = challenge.rewardType,
                    rewardValue = challenge.rewardValue,
                    expiresAt = challenge.expiresAt,
                    completed = progress >= challenge.target,
                    claimed = challenge.claimed,
                    currencyReward = challenge.currencyReward,
                });
            }
            return result;
        }

        private static int ProgressFor(ChallengeObjective objective, MatchOutcome outcome)
        {
            switch (objective.type)
            {
                case ChallengeObjectiveType.matches:
                    return 1;
                case ChallengeObjectiveType.wins:
                    return outcome.result == MatchResult.win ? 1 : 0;
                case ChallengeObjectiveType.binds:
                    return outcome.binds;
                case ChallengeObjectiveType.kills:
                    return outcome.kills;
                case ChallengeObjectiveType.revives:
                    return outcome.revives;
                case ChallengeObjectiveType.captures:
                    return outcome.captures;
                case ChallengeObjectiveType.mode_wins:
                    return outcome.result == MatchResult.win && objective.mode.HasValue && objective.mode.Value == outcome.mode ? 1 : 0;
                case ChallengeObjectiveType.weapon_binds:
                    // Категория оружия за связку пока не хранится (как и в TS):
                    // челлендж засчитывается без фильтра по оружию.
                    return outcome.binds > 0 ? outcome.binds : 0;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Порт `claimChallengeReward`. Возвращает обновлённый профиль и выплату;
        /// профиль не мутируется — вызывающий решает, куда положить кредиты.
        /// </summary>
        public static (CareerProfile profile, int xp, int credits) ClaimChallengeReward(CareerProfile profile, Challenge challenge)
        {
            if (!challenge.completed || challenge.claimed) return (profile, 0, 0);
            var xp = challenge.rewardType == ChallengeRewardType.xp ? challenge.rewardValue : 0;
            var credits = Math.Max(0, challenge.currencyReward);
            if (xp <= 0 && credits <= 0) return (profile, 0, 0);

            var xpTotal = profile.xp + xp;
            return (new CareerProfile
            {
                playerId = profile.playerId,
                rank = CalculateRank(xpTotal),
                xp = xpTotal,
                currency = profile.currency + credits,
                unlockedWeapons = profile.unlockedWeapons,
                unlockedAttachments = profile.unlockedAttachments,
                unlockedSkins = profile.unlockedSkins,
                unlockedMaps = profile.unlockedMaps,
                unlockedModes = profile.unlockedModes,
                statistics = profile.statistics,
                loadoutPresets = profile.loadoutPresets,
                matchHistory = profile.matchHistory,
                activeLoadoutId = profile.activeLoadoutId,
            }, xp, credits);
        }

        internal static string TitleCase(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }

        internal static string ReplaceFirst(string value, char find, char replace)
        {
            var index = value.IndexOf(find);
            if (index < 0) return value;
            var chars = value.ToCharArray();
            chars[index] = replace;
            return new string(chars);
        }
    }
}

namespace Emporium.Core.Campaign.Season
{
    using Emporium.Core.Data;

    /// <summary>Шаг лестницы наград сезона (порт `SEASON_REWARD_LADDER`).</summary>
    public sealed class SeasonRewardStep
    {
        public int rankThreshold;
        public ChallengeRewardType type;
        /// <summary>Валюта — сумма, звание — текст.</summary>
        public object? value;
    }

    public sealed class ArenaSeasonState
    {
        public int season = 1;
        public int seasonXp;
        /// <summary>Наивысший достигнутый ранг сезона — так ловятся новые ступени.</summary>
        public int seasonRank;
        /// <summary>Неделя сезона, с 1; после последней переходит в новый сезон.</summary>
        public int week = 1;
        /// <summary>Индексы уже выплаченных ступеней лестницы этого сезона.</summary>
        public List<int> paidRewards = new List<int>();
        public int matches;
        public int wins;
        /// <summary>Итоги только что закончившегося сезона; null, пока нечего показывать.</summary>
        public SeasonFinale? lastFinale;
    }

    public sealed class SeasonFinale
    {
        public int season;
        public int rank;
        public int xp;
        public int matches;
        public int wins;
        public string tier = string.Empty;
        public int currency;
    }

    public sealed class SeasonFinaleTier
    {
        public int minRank;
        public string label = string.Empty;
        public int currency;
    }

    /// <summary>Сезонные вычисления (порт второй половины `career.ts`).</summary>
    public static class ArenaSeason
    {
        public static readonly SeasonRewardStep[] RewardLadder =
        {
            new SeasonRewardStep { rankThreshold = 1, type = ChallengeRewardType.currency, value = 1000 },
            new SeasonRewardStep { rankThreshold = 2, type = ChallengeRewardType.currency, value = 2000 },
            new SeasonRewardStep { rankThreshold = 4, type = ChallengeRewardType.currency, value = 5000 },
            new SeasonRewardStep { rankThreshold = 6, type = ChallengeRewardType.currency, value = "Кандидат сезона" },
            new SeasonRewardStep { rankThreshold = 9, type = ChallengeRewardType.currency, value = 12000 },
            new SeasonRewardStep { rankThreshold = 12, type = ChallengeRewardType.currency, value = "Чемпион арены" },
            new SeasonRewardStep { rankThreshold = 15, type = ChallengeRewardType.currency, value = 30000 },
        };

        /*
         * Ловушка из TS: в `SEASON_REWARD_LADDER` шаги 6 и 12 ошибочно записаны как
         * `type: 'currency'` со строковым значением, поэтому `campaignWeek` считает
         * их валютными, но проверка `typeof value === 'number'` их пропускает —
         * звания фактически не выдаются и деньги не платятся. Здесь сохранено
         * поведение TS один-в-один (перенос, а не исправление); это отдельный тикет.
         */

        public static readonly SeasonFinaleTier[] FinaleTiers =
        {
            new SeasonFinaleTier { minRank = 12, label = "Чемпион арены", currency = 50000 },
            new SeasonFinaleTier { minRank = 9, label = "Призёр сезона", currency = 25000 },
            new SeasonFinaleTier { minRank = 6, label = "Участник финала", currency = 10000 },
            new SeasonFinaleTier { minRank = 3, label = "Начинающий боец", currency = 4000 },
            new SeasonFinaleTier { minRank = 0, label = "Новичок сезона", currency = 1000 },
        };

        public static ArenaSeasonState Create(int season = 1) => new ArenaSeasonState
        {
            season = season,
            seasonXp = 0,
            seasonRank = 0,
            week = 1,
            paidRewards = new List<int>(),
            matches = 0,
            wins = 0,
            lastFinale = null,
        };

        public static (string tier, int currency) FinalePrize(int rank)
        {
            foreach (var tier in FinaleTiers)
            {
                if (rank >= tier.minRank) return (tier.label, tier.currency);
            }
            var last = FinaleTiers[FinaleTiers.Length - 1];
            return (last.label, last.currency);
        }

        /// <summary>Закрывает сезон и начинает следующий; вызывающий начисляет призовые.</summary>
        public static (ArenaSeasonState season, SeasonFinale finale) FinishSeason(ArenaSeasonState season)
        {
            var prize = FinalePrize(season.seasonRank);
            var finale = new SeasonFinale
            {
                season = season.season,
                rank = season.seasonRank,
                xp = season.seasonXp,
                matches = season.matches,
                wins = season.wins,
                tier = prize.tier,
                currency = prize.currency,
            };
            var next = Create(season.season + 1);
            next.lastFinale = finale;
            return (next, finale);
        }

        public static ArenaSeasonState AcknowledgeFinale(ArenaSeasonState season) => new ArenaSeasonState
        {
            season = season.season,
            seasonXp = season.seasonXp,
            seasonRank = season.seasonRank,
            week = season.week,
            paidRewards = season.paidRewards,
            matches = season.matches,
            wins = season.wins,
            lastFinale = null,
        };

        /// <summary>Ранг сезона по XP сезона, ограниченный достижимым максимумом.</summary>
        public static int RankForSeasonXp(int seasonXp) =>
            Math.Min(Career.SeasonMaxReachableRank, Career.CalculateRank(Math.Max(0, seasonXp)));

        /// <summary>Ступени лестницы, пересечённые рангом сезона и ещё не выплаченные.</summary>
        public static List<(int index, SeasonRewardStep reward)> PendingRewards(ArenaSeasonState season)
        {
            var result = new List<(int, SeasonRewardStep)>();
            for (var i = 0; i < RewardLadder.Length; i++)
            {
                var step = RewardLadder[i];
                if (season.seasonRank >= step.rankThreshold && !season.paidRewards.Contains(i))
                {
                    result.Add((i, step));
                }
            }
            return result;
        }

        public static ArenaSeasonState MarkRewardsPaid(ArenaSeasonState season, IEnumerable<int> indices)
        {
            var set = new SortedSet<int>(season.paidRewards);
            foreach (var index in indices) set.Add(index);
            return new ArenaSeasonState
            {
                season = season.season,
                seasonXp = season.seasonXp,
                seasonRank = season.seasonRank,
                week = season.week,
                paidRewards = new List<int>(set),
                matches = season.matches,
                wins = season.wins,
                lastFinale = season.lastFinale,
            };
        }

        /// <summary>
        /// Порт `advanceSeasonWeek`: после последней недели сезон переходит в новый,
        /// XP, ранг и выплаченные ступени обнуляются.
        /// </summary>
        public static (ArenaSeasonState season, bool rolledOver) AdvanceWeek(ArenaSeasonState season)
        {
            var nextWeek = season.week + 1;
            if (nextWeek > Career.SeasonLengthWeeks)
            {
                return (FinishSeason(season).season, true);
            }

            return (new ArenaSeasonState
            {
                season = season.season,
                seasonXp = season.seasonXp,
                seasonRank = season.seasonRank,
                week = nextWeek,
                paidRewards = season.paidRewards,
                matches = season.matches,
                wins = season.wins,
                lastFinale = season.lastFinale,
            }, false);
        }

        /// <summary>Сумма валюты, уже заработанной ступенями этого сезона.</summary>
        public static int RewardCurrency(ArenaSeasonState season)
        {
            var sum = 0;
            foreach (var (_, step) in PendingRewards(season))
            {
                if (step.value is int amount) sum += amount;
            }
            return sum;
        }

        /// <summary>
        /// Порт `advanceCareerAfterMatch`: начисляет матч в профиль и сезон.
        /// Бусты и множители приходят параметрами, как в TS `options`.
        /// </summary>
        public static (
            CareerProfile profile,
            ArenaSeasonState season,
            int xp,
            int currency,
            int rankBefore,
            int rankAfter) AdvanceAfterMatch(
            CareerProfile profile,
            MatchOutcome outcome,
            IClock clock,
            IIdSource ids,
            ArenaSeasonState? season = null,
            double xpBoost = 1,
            double currencyBoost = 1)
        {
            var effectiveXpBoost = xpBoost > 0 ? xpBoost : 1;
            var effectiveCurrencyBoost = currencyBoost > 0 ? currencyBoost : 1;
            var rankBefore = profile.rank;

            var (baseXp, baseCurrency) = Career.CalculateMatchRewards(outcome, rankBefore);
            var xp = Math.Max(0, (int)Career.RoundJs(baseXp * effectiveXpBoost));
            var currency = Math.Max(0, (int)Career.RoundJs(baseCurrency * effectiveCurrencyBoost));

            var xpTotal = profile.xp + xp;
            var rankAfter = Career.CalculateRank(xpTotal);

            var withHistory = AddMatchHistory(
                profile,
                xpTotal,
                rankAfter,
                currency,
                outcome,
                xp,
                currency,
                clock,
                ids);

            var currentSeason = season ?? Create();
            var seasonXp = currentSeason.seasonXp + xp;
            var seasonRank = RankForSeasonXp(seasonXp);

            return (
                withHistory,
                new ArenaSeasonState
                {
                    season = currentSeason.season,
                    seasonXp = seasonXp,
                    seasonRank = Math.Max(currentSeason.seasonRank, seasonRank),
                    week = currentSeason.week,
                    paidRewards = currentSeason.paidRewards,
                    matches = currentSeason.matches + 1,
                    wins = currentSeason.wins + (outcome.result == MatchResult.win ? 1 : 0),
                    lastFinale = currentSeason.lastFinale,
                },
                xp,
                currency,
                rankBefore,
                rankAfter);
        }

        /// <summary>
        /// Порт `addMatchHistory`: новая запись сверху, список обрезан до 100,
        /// агрегаты статистики обновляются на месте.
        /// </summary>
        public static CareerProfile AddMatchHistory(
            CareerProfile profile,
            int xpTotal,
            int rankAfter,
            int currencyEarned,
            MatchOutcome outcome,
            int xpEarned,
            int currency,
            IClock clock,
            IIdSource ids)
        {
            var now = clock.NowMs;
            var entry = new MatchHistoryEntry
            {
                matchId = ids.Next("match") + "_" + now,
                timestamp = now,
                mode = outcome.mode,
                mapId = outcome.mapId,
                team = "alpha",
                result = outcome.result,
                score = outcome.score,
                kills = outcome.kills,
                binds = outcome.binds,
                revives = outcome.revives,
                captures = outcome.captures,
                xpEarned = xpEarned,
                currencyEarned = currencyEarned,
                mvp = outcome.mvp,
                duration = outcome.duration,
                loadoutUsed = outcome.loadoutUsed ?? profile.activeLoadoutId,
            };

            var history = new List<MatchHistoryEntry>(profile.matchHistory.Count + 1) { entry };
            var limit = Math.Min(profile.matchHistory.Count, 99);
            for (var i = 0; i < limit; i++) history.Add(profile.matchHistory[i]);

            var stats = profile.statistics.Clone();
            stats.matchesPlayed += 1;
            if (outcome.result == MatchResult.win) stats.matchesWon += 1;
            stats.totalBinds += outcome.binds;
            stats.totalRevives += outcome.revives;
            stats.totalCaptures += outcome.captures;
            stats.winRate = stats.matchesPlayed > 0 ? (double)stats.matchesWon / stats.matchesPlayed : 0;
            stats.kdRatio = stats.totalBinds > 0
                ? (double)(outcome.kills + outcome.binds) / Math.Max(1, stats.matchesPlayed)
                : 0;

            return new CareerProfile
            {
                playerId = profile.playerId,
                rank = rankAfter,
                xp = xpTotal,
                currency = profile.currency + currency,
                unlockedWeapons = profile.unlockedWeapons,
                unlockedAttachments = profile.unlockedAttachments,
                unlockedSkins = profile.unlockedSkins,
                unlockedMaps = profile.unlockedMaps,
                unlockedModes = profile.unlockedModes,
                statistics = stats,
                loadoutPresets = profile.loadoutPresets,
                matchHistory = history,
                activeLoadoutId = profile.activeLoadoutId,
            };
        }
    }
}
