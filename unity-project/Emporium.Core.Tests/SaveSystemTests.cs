using System.Collections.Generic;
using Emporium.Core.Data;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// M1.6: round-trip всех полей сейва и терпимость к битым сохранениям.
    /// </summary>
    public class SaveSystemTests
    {
        private static CampaignState RichState()
        {
            return new CampaignState
            {
                version = 1,
                slot = 2,
                campaignName = "Тестовая кампания",
                week = 12,
                funds = 5000000,
                reputation = 74,
                isBankrupt = false,
                isReceivership = false,
                roster = new List<Character>
                {
                    new Character { id = "c1", name = "Аня", skill = 43, loyalty = 87, assignedVenue = "trade", exactHealth = 100, exactExhaustion = 0 },
                    new Character { id = "c2", name = "Бэлла", skill = 89, loyalty = 92, assignedVenue = "trade", exactHealth = 100, exactExhaustion = 0 },
                },
                hiringSlots = 12,
            };
        }

        [Fact]
        public void Round_trip_preserves_core_fields()
        {
            var original = RichState();
            var json = SaveSystem.Save(original);

            Assert.True(SaveSystem.TryLoad(json, out var loaded, out var error));
            Assert.Null(error);
            Assert.NotNull(loaded);
            Assert.Equal(original.version, loaded!.version);
            Assert.Equal(original.slot, loaded.slot);
            Assert.Equal(original.campaignName, loaded.campaignName);
            Assert.Equal(original.week, loaded.week);
            Assert.Equal(original.funds, loaded.funds);
            Assert.Equal(original.reputation, loaded.reputation);
            Assert.Equal(original.hiringSlots, loaded.hiringSlots);
            Assert.Equal(original.roster.Count, loaded.roster.Count);
            Assert.Equal("c1", loaded.roster[0].id);
            Assert.Equal(43, loaded.roster[0].skill);
            Assert.Equal("trade", loaded.roster[0].assignedVenue);
        }

        [Fact]
        public void Round_trip_is_stable_across_two_passes()
        {
            var first = SaveSystem.Save(RichState());
            Assert.True(SaveSystem.TryLoad(first, out var loaded, out _));
            var second = SaveSystem.Save(loaded!);
            Assert.Equal(first, second);
        }

        [Fact]
        public void Empty_string_is_rejected()
        {
            Assert.False(SaveSystem.TryLoad("", out var state, out var error));
            Assert.Null(state);
            Assert.Equal("empty", error);
        }

        [Fact]
        public void Truncated_json_is_rejected_without_throwing()
        {
            Assert.False(SaveSystem.TryLoad("{\"funds\": 100", out var state, out var error));
            Assert.Null(state);
            Assert.NotNull(error);
        }

        [Fact]
        public void Wrong_type_is_rejected_without_throwing()
        {
            // funds ожидается int, а пришла строка — JsonException, но не падение.
            Assert.False(SaveSystem.TryLoad("{\"funds\": \"not-a-number\"}", out var state, out _));
            Assert.Null(state);
        }

        [Fact]
        public void Missing_fields_fall_back_to_defaults()
        {
            // Частичный сейв (старый слот) не должен ронять загрузку: поля
            // добираются значениями по умолчанию.
            Assert.True(SaveSystem.TryLoad("{}", out var state, out _));
            Assert.NotNull(state);
            Assert.Equal(0, state!.funds);
            Assert.Equal(0, state.week);
            Assert.Empty(state.roster);
        }
    }
}