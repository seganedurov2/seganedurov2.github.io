using System;
using Emporium.Core.Abstractions;

namespace Emporium.Core.Runtime
{
    /// <summary>Unity-реализация IRandom: System.Random с семя из времени запуска.</summary>
    public sealed class UnityRandom : IRandom
    {
        private readonly System.Random _random;

        public UnityRandom() : this(Environment.TickCount) { }

        public UnityRandom(int seed)
        {
            _random = new System.Random(seed);
        }

        public double NextDouble() => _random.NextDouble();
    }
}
