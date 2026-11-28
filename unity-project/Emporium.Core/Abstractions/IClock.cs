using System;

namespace Emporium.Core.Abstractions
{
    /// <summary>
    /// Источник времени. Порт `Date.now()` из TypeScript.
    ///
    /// В сейве время по-прежнему хранится числом миллисекунд, поэтому интерфейс
    /// отдаёт unix-миллисекунды: формат данных не меняется при переносе.
    /// </summary>
    public interface IClock
    {
        /// <summary>Unix-время в миллисекундах — как `Date.now()`.</summary>
        long NowMs { get; }
    }

    /// <summary>Системные часы для живой игры.</summary>
    public sealed class SystemClock : IClock
    {
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public long NowMs => (long)(DateTime.UtcNow - Epoch).TotalMilliseconds;
    }

    /// <summary>Часы, которые стоят на месте — для тестов, которым нужна стабильная дата.</summary>
    public sealed class FixedClock : IClock
    {
        public FixedClock(long nowMs)
        {
            NowMs = nowMs;
        }

        public long NowMs { get; }
    }
}
