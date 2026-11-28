using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>
    /// Порт захватных операций: детерминированное продвижение недели.
    /// Набеги и разведка потребляют RNG и остаются в `CampaignWeek`; здесь —
    /// чистая арифметика недель и статуса.
    /// </summary>
    public static class CaptureOpsEngine
    {
        public readonly struct Advance
        {
            public readonly int Remaining;
            public readonly bool Completed;

            public Advance(int remaining, bool completed)
            {
                Remaining = remaining;
                Completed = completed;
            }
        }

        /// <summary>Остаток недель после одного тика и признак завершения.</summary>
        public static Advance AdvanceCaptureOp(CaptureOperation operation)
        {
            var remaining = operation.weeksRemaining - 1;
            return new Advance(remaining, remaining <= 0);
        }

        /// <summary>Операция ещё активна (статус outbound).</summary>
        public static bool IsOutbound(CaptureOperation operation) => operation.status == "outbound";
    }
}