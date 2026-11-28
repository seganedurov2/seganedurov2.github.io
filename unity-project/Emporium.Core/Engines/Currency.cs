using System;

namespace Emporium.Core.Engines
{
    /// <summary>Порт `currency.ts` — форматирование денег (BTC display).</summary>
    public static class Currency
    {
        public const int BtcFallbackRate = 100000;

        /// <summary>`formatMoney(usd)` — USD → BTC строка для отображения.</summary>
        public static string FormatMoney(decimal usd)
        {
            var btc = usd / BtcFallbackRate;
            var abs = Math.Abs(btc);
            var digits = abs >= 1m ? 2 : abs >= 0.01m ? 4 : 6;
            var sign = btc < 0 ? "-" : "";
            return $"₿{sign}{abs.ToString($"F{digits}")}";
        }

        /// <summary>`formatSignedMoney(usd)` — со знаком + или -.</summary>
        public static string FormatSignedMoney(decimal usd)
        {
            var sign = usd > 0 ? "+" : usd < 0 ? "-" : "";
            return $"{sign}{FormatMoney(Math.Abs(usd))}";
        }
    }
}
