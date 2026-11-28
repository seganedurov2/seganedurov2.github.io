using System.Collections.Generic;
using Emporium.Core.Data;
using Emporium.Core.Engines;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// R1: round-trip сейва гонки и терпимость к битым данным (паритет с
    /// `normalizeRaceState` из `raceEngine.ts`).
    /// </summary>
    public class RaceSaveTests
    {
        private static RaceState RichState()
        {
            var state = RaceEngine.CreateInitialState(4);
            state.events.Add(new RaceEvent
            {
                id = "race_4_1",
                week = 4,
                name = "Большой заезд",
                purse = 10000,
                entryFee = 500,
                weather = "rain",
                status = "scheduled"
            });
            state.activeBet = new RaceBet { eventId = "race_4_1", horseId = "horse_4_0", amount = 1000 };
            state.stats.racesTotal = 3;
            state.stats.earnings = 5000;
            return state;
        }

        [Fact]
        public void Round_trip_preserves_core_fields()
        {
            var original = RichState();
            var json = RaceSave.Save(original);

            Assert.True(RaceSave.TryLoad(json, out var loaded, out var error));
            Assert.Null(error);
            Assert.NotNull(loaded);
            Assert.Equal(original.horses.Count, loaded!.horses.Count);
            Assert.Equal("horse_4_0", loaded.horses[0].id);
            Assert.Equal(65, loaded.horses[0].form);
            Assert.Equal("player", loaded.horses[0].owner);
            Assert.Single(loaded.events);
            Assert.Equal("race_4_1", loaded.events[0].id);
            Assert.Equal("rain", loaded.events[0].weather);
            Assert.Equal(10000, loaded.events[0].purse);
            Assert.NotNull(loaded.activeBet);
            Assert.Equal("horse_4_0", loaded.activeBet!.horseId);
            Assert.Equal(1000, loaded.activeBet.amount);
            Assert.Equal(3, loaded.stats.racesTotal);
        }

        [Fact]
        public void Empty_string_is_rejected()
        {
            Assert.False(RaceSave.TryLoad("", out var state, out var error));
            Assert.Null(state);
            Assert.Equal("empty", error);
        }

        [Fact]
        public void Truncated_json_is_rejected_without_throwing()
        {
            Assert.False(RaceSave.TryLoad("{\"horses\": [", out var state, out _));
            Assert.Null(state);
        }

        [Fact]
        public void Missing_fields_fall_back_to_initial_state()
        {
            Assert.True(RaceSave.TryLoad("{}", out var state, out _));
            Assert.NotNull(state);
            // Нет поля horses → начальные лошади недели 1.
            Assert.Equal(3, state!.horses.Count);
            Assert.Equal("horse_1_0", state.horses[0].id);
            Assert.Empty(state.events);
            Assert.Null(state.activeBet);
        }

        [Fact]
        public void Broken_horse_gets_defaults()
        {
            // Лошадь без полей — дефолты, но с заданным fallbackId.
            Assert.True(RaceSave.TryLoad("{\"horses\": [{}]}", out var state, out _));
            Assert.NotNull(state);
            Assert.Equal("horse_0", state!.horses[0].id);
            Assert.Equal("Безымянная", state.horses[0].name);
            Assert.Equal(RaceEngine.BaseForm, state.horses[0].form);
            Assert.Equal("npc", state.horses[0].owner);
            Assert.Equal("active", state.horses[0].status);
        }

        [Fact]
        public void Wrong_type_in_horse_falls_back_to_defaults()
        {
            // form строкой, не числом — num() вернул бы fallback.
            Assert.True(RaceSave.TryLoad("{\"horses\": [{\"id\": \"h1\", \"form\": \"oops\"}]}", out var state, out _));
            Assert.NotNull(state);
            Assert.Equal(RaceEngine.BaseForm, state!.horses[0].form);
            Assert.Equal("h1", state.horses[0].id);
        }

        [Fact]
        public void Events_are_capped_to_history_limit()
        {
            var list = new List<string>();
            for (var i = 0; i < 45; i++)
            {
                list.Add($"{{\"id\": \"e{i}\"}}");
            }

            var json = "{\"events\": [" + string.Join(",", list) + "]}";
            Assert.True(RaceSave.TryLoad(json, out var state, out _));
            Assert.NotNull(state);
            Assert.Equal(40, state!.events.Count);
            // Оставлены последние 40: e5..e44.
            Assert.Equal("e5", state.events[0].id);
            Assert.Equal("e44", state.events[39].id);
        }
    }
}