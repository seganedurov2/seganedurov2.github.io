using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Emporium.Core.Engines;

namespace Emporium.Core.Data
{
    /// <summary>
    /// Нормализация и загрузка сейва гонки — порт `normalizeRaceState` из
    /// `raceEngine.ts`. Новые поля несут дефолты, старые сейвы без `race`
    /// грузятся в начальное состояние без потери данных. Битый JSON не роняет
    /// загрузку: <see cref="TryLoad"/> возвращает false и причину.
    /// </summary>
    public static class RaceSave
    {
        private const int EventHistoryLimit = 40;

        public static string Save(RaceState state) => JsonSerializer.Serialize(state, SaveJson.Options);

        public static bool TryLoad(string? json, out RaceState? state, out string? error)
        {
            state = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "empty";
                return false;
            }

            try
            {
                using var doc = JsonDocument.Parse(json);
                state = Normalize(doc.RootElement);
                return true;
            }
            catch (JsonException ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static RaceState Normalize(JsonElement raw)
        {
            var baseState = RaceEngine.CreateInitialState(1);
            if (raw.ValueKind != JsonValueKind.Object) return baseState;

            var horses = new List<RaceHorse>();
            if (raw.TryGetProperty("horses", out var horsesEl) && horsesEl.ValueKind == JsonValueKind.Array)
            {
                var i = 0;
                foreach (var horseEl in horsesEl.EnumerateArray())
                {
                    horses.Add(NormalizeHorse(horseEl, $"horse_{i}"));
                    i++;
                }
            }
            else
            {
                horses = baseState.horses;
            }

            var events = new List<RaceEvent>();
            if (raw.TryGetProperty("events", out var eventsEl) && eventsEl.ValueKind == JsonValueKind.Array)
            {
                var i = 0;
                foreach (var evEl in eventsEl.EnumerateArray())
                {
                    events.Add(NormalizeEvent(evEl, $"race_{i}"));
                    i++;
                }
            }
            else
            {
                events = baseState.events;
            }

            RaceBet? activeBet = null;
            if (raw.TryGetProperty("activeBet", out var betEl) && betEl.ValueKind == JsonValueKind.Object
                && betEl.TryGetProperty("eventId", out var betEvent) && betEvent.ValueKind == JsonValueKind.String
                && betEl.TryGetProperty("horseId", out var betHorse) && betHorse.ValueKind == JsonValueKind.String)
            {
                activeBet = new RaceBet
                {
                    eventId = betEvent.GetString()!,
                    horseId = betHorse.GetString()!,
                    amount = Math.Max(0, ReadInt(betEl, "amount", 0))
                };
            }

            RaceWeeklyReport? lastWeeklyReport = null;
            if (raw.TryGetProperty("lastWeeklyReport", out var repEl) && repEl.ValueKind == JsonValueKind.Object)
            {
                lastWeeklyReport = new RaceWeeklyReport
                {
                    revenue = Math.Max(0, ReadInt(repEl, "revenue", 0)),
                    expenses = Math.Max(0, ReadInt(repEl, "expenses", 0))
                };
            }

            var stats = NormalizeStats(raw.TryGetProperty("stats", out var statsEl) ? statsEl : default);

            var keptEvents = events.Count > EventHistoryLimit ? events.GetRange(events.Count - EventHistoryLimit, EventHistoryLimit) : events;

            return new RaceState
            {
                horses = horses,
                events = keptEvents,
                activeBet = activeBet,
                stats = stats,
                lastWeeklyReport = lastWeeklyReport
            };
        }

        private static RaceHorse NormalizeHorse(JsonElement raw, string fallbackId)
        {
            if (raw.ValueKind != JsonValueKind.Object)
            {
                return new RaceHorse
                {
                    id = fallbackId,
                    name = "Безымянная",
                    form = RaceEngine.BaseForm,
                    fatigue = 0,
                    doping = 0,
                    owner = "npc",
                    playerOwned = false,
                    acquiredWeek = 1,
                    racesRun = 0,
                    racesWon = 0,
                    lifetimeEarnings = 0,
                    status = "active"
                };
            }

            var owner = ReadString(raw, "owner") == "player" ? "player" : "npc";
            var status = ReadString(raw, "status");
            if (status != "active" && status != "resting" && status != "injured" && status != "retired") status = "active";

            return new RaceHorse
            {
                id = ReadNonEmptyString(raw, "id") ?? fallbackId,
                name = ReadNonEmptyString(raw, "name") ?? "Безымянная",
                form = Clamp01(ReadInt(raw, "form", RaceEngine.BaseForm)),
                fatigue = Clamp01(ReadInt(raw, "fatigue", 0)),
                doping = Clamp01(ReadInt(raw, "doping", 0)),
                owner = owner,
                playerOwned = ReadBool(raw, "playerOwned") && owner == "player",
                acquiredWeek = Math.Max(1, ReadInt(raw, "acquiredWeek", 1)),
                racesRun = Math.Max(0, ReadInt(raw, "racesRun", 0)),
                racesWon = Math.Max(0, ReadInt(raw, "racesWon", 0)),
                lifetimeEarnings = Math.Max(0, ReadInt(raw, "lifetimeEarnings", 0)),
                status = status
            };
        }

        private static RaceEvent NormalizeEvent(JsonElement raw, string fallbackId)
        {
            if (raw.ValueKind != JsonValueKind.Object)
            {
                return new RaceEvent
                {
                    id = fallbackId,
                    week = 1,
                    name = "Заезд",
                    purse = 0,
                    entryFee = 0,
                    weather = "clear",
                    status = "cancelled",
                    winnerId = null,
                    results = new Dictionary<string, RaceResultEntry>(),
                    dopingScandal = false
                };
            }

            var weather = ReadString(raw, "weather");
            if (weather != "clear" && weather != "rain" && weather != "heat") weather = "clear";
            var status = ReadString(raw, "status");
            if (status != "scheduled" && status != "completed" && status != "cancelled") status = "cancelled";

            var results = new Dictionary<string, RaceResultEntry>();
            if (raw.TryGetProperty("results", out var resEl) && resEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in resEl.EnumerateObject())
                {
                    var odds = 0;
                    var placed = false;
                    if (prop.Value.ValueKind == JsonValueKind.Object)
                    {
                        odds = Math.Max(0, ReadInt(prop.Value, "odds", 0));
                        placed = ReadBool(prop.Value, "placed");
                    }

                    results[prop.Name] = new RaceResultEntry { odds = odds, placed = placed };
                }
            }

            return new RaceEvent
            {
                id = ReadNonEmptyString(raw, "id") ?? fallbackId,
                week = Math.Max(1, ReadInt(raw, "week", 1)),
                name = ReadNonEmptyString(raw, "name") ?? "Заезд",
                purse = Math.Max(0, ReadInt(raw, "purse", 0)),
                entryFee = Math.Max(0, ReadInt(raw, "entryFee", 0)),
                weather = weather,
                status = status,
                winnerId = ReadString(raw, "winnerId"),
                results = results,
                dopingScandal = ReadBool(raw, "dopingScandal")
            };
        }

        private static RaceStats NormalizeStats(JsonElement raw)
        {
            if (raw.ValueKind != JsonValueKind.Object)
            {
                return new RaceStats();
            }

            return new RaceStats
            {
                racesTotal = Math.Max(0, ReadInt(raw, "racesTotal", 0)),
                racesWon = Math.Max(0, ReadInt(raw, "racesWon", 0)),
                earnings = Math.Max(0, ReadInt(raw, "earnings", 0)),
                spent = Math.Max(0, ReadInt(raw, "spent", 0)),
                raceBestPurse = Math.Max(0, ReadInt(raw, "raceBestPurse", 0))
            };
        }

        private static int Clamp01(int value) => Math.Max(0, Math.Min(100, value));

        private static string? ReadString(JsonElement el, string name)
            => el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        private static string? ReadNonEmptyString(JsonElement el, string name)
        {
            var s = ReadString(el, name);
            return string.IsNullOrEmpty(s) ? null : s;
        }

        private static bool ReadBool(JsonElement el, string name)
            => el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

        private static int ReadInt(JsonElement el, string name, int fallback)
        {
            if (!el.TryGetProperty(name, out var v)) return fallback;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)) return n;
            if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) return parsed;
            return fallback;
        }
    }
}