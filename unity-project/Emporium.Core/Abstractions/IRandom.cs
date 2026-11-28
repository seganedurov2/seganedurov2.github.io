using System;

namespace Emporium.Core.Abstractions
{
    /// <summary>
    /// Источник случайности. Порт `Math.random` из TypeScript.
    ///
    /// В TS движки вызывали глобальный `Math.random` напрямую, поэтому неделю
    /// нельзя было воспроизвести. Здесь случайность всегда приходит снаружи:
    /// в игре — <see cref="RandomSource"/>, в тестах — <see cref="SeededRandomSource"/>.
    /// </summary>
    public interface IRandom
    {
        /// <summary>Число в диапазоне [0, 1) — как `Math.random()`.</summary>
        double NextDouble();
    }

    /// <summary>Обычный источник случайности для живой игры.</summary>
    public sealed class RandomSource : IRandom
    {
        private readonly System.Random _random;

        public RandomSource() : this(Environment.TickCount) { }

        public RandomSource(int seed)
        {
            _random = new System.Random(seed);
        }

        public double NextDouble() => _random.NextDouble();
    }

    /// <summary>
    /// Воспроизводимый источник для тестов и золотых фикстур недели: тот же seed —
    /// та же последовательность. Не использует System.Random (его алгоритм не
    /// обязан совпадать между версиями .NET), а считает линейно-конгруэнтно:
    /// так фикстуры остаются валидными при смене рантайма.
    /// </summary>
    public sealed class SeededRandomSource : IRandom
    {
        // Параметры из Numerical Recipes; младшие биты LCG плохие, но нам нужны
        // только старшие 32 бита нормализованного числа.
        private const ulong Multiplier = 6364136223846793005UL;
        private const ulong Increment = 1442695040888963407UL;
        private ulong _state;

        public SeededRandomSource(ulong seed)
        {
            // seed = 0 дал бы вырожденную последовательность, поэтому сдвигаем.
            _state = seed == 0 ? Increment : seed;
        }

        public double NextDouble()
        {
            _state = unchecked(_state * Multiplier + Increment);
            // Старшие 53 бита — ровно мантисса double, как в стандартном генераторе.
            return (_state >> 11) * (1.0 / 9007199254740992.0);
        }
    }
}
