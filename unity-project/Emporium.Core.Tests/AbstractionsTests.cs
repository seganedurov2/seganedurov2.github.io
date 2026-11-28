using System.Linq;
using Emporium.Core.Abstractions;
using Xunit;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// Абстракции — фундамент воспроизводимости (W0): если seed не даёт ту же
    /// последовательность, золотые фикстуры недели бессмысленны.
    /// </summary>
    public class AbstractionsTests
    {
        [Fact]
        public void Seeded_random_repeats_the_same_sequence_for_the_same_seed()
        {
            var first = new SeededRandomSource(42);
            var second = new SeededRandomSource(42);

            for (var i = 0; i < 100; i++)
            {
                Assert.Equal(first.NextDouble(), second.NextDouble());
            }
        }

        [Fact]
        public void Seeded_random_differs_between_seeds()
        {
            var a = new SeededRandomSource(1);
            var b = new SeededRandomSource(2);

            Assert.NotEqual(a.NextDouble(), b.NextDouble());
        }

        [Fact]
        public void Seeded_random_stays_inside_unit_interval()
        {
            var random = new SeededRandomSource(7);
            for (var i = 0; i < 10_000; i++)
            {
                var value = random.NextDouble();
                Assert.InRange(value, 0.0, 0.9999999999999999);
            }
        }

        [Fact]
        public void Zero_seed_does_not_degenerate()
        {
            var zero = new SeededRandomSource(0);
            var values = Enumerable.Range(0, 10).Select(_ => zero.NextDouble()).ToList();

            Assert.Equal(10, values.Distinct().Count());
        }

        [Fact]
        public void Sequential_ids_are_unique_and_prefixed()
        {
            var ids = new SequentialIdSource();
            var a = ids.Next("match");
            var b = ids.Next("match");

            Assert.NotEqual(a, b);
            Assert.StartsWith("match_", a);
        }

        [Fact]
        public void Deterministic_ids_are_identical_between_runs()
        {
            var first = Enumerable.Range(0, 5).Select(_ => new DeterministicIdSource().Next("x")).ToList();
            foreach (var id in first)
            {
                Assert.Equal("x_1", id);
            }

            var run = new DeterministicIdSource();
            Assert.Equal(new[] { "daily_1", "daily_2", "daily_3" }, Enumerable.Range(0, 3).Select(_ => run.Next("daily")));
        }

        [Fact]
        public void Fixed_clock_returns_the_same_millisecond()
        {
            var clock = new FixedClock(1763337600000L);
            Assert.Equal(1763337600000L, clock.NowMs);
            Assert.Equal(clock.NowMs, clock.NowMs);
        }

        [Fact]
        public void System_clock_moves_forward_and_is_unix_milliseconds()
        {
            var clock = new SystemClock();
            var start = clock.NowMs;

            Assert.True(start > 1_700_000_000_000L);
            Assert.True(clock.NowMs >= start);
        }
    }
}
