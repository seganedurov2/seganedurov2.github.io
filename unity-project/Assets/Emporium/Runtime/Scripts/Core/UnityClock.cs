using System;
using Emporium.Core.Abstractions;

namespace Emporium.Core.Runtime
{
    /// <summary>Unity-реализация IClock: unix-миллисекунды через DateTime.UtcNow.</summary>
    public sealed class UnityClock : IClock
    {
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public long NowMs => (long)(DateTime.UtcNow - Epoch).TotalMilliseconds;
    }
}
