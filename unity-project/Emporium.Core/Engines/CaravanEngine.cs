using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>
    /// Порт караванов: детерминированное продвижение недели. Полный цикл
    /// (добыча, пленники, логи) остаётся в `CampaignWeek` и потребляет RNG;
    /// здесь — чистая арифметика недель, чтобы её можно было тестировать
    /// без генератора случайностей и ростера.
    /// </summary>
    public static class CaravanEngine
    {
        public readonly struct Advance
        {
            public readonly int Remaining;
            public readonly bool Arrived;

            public Advance(int remaining, bool arrived)
            {
                Remaining = remaining;
                Arrived = arrived;
            }
        }

        /// <summary>Остаток недель после одного тика и признак прибытия.</summary>
        public static Advance AdvanceCaravan(Caravan caravan)
        {
            var remaining = caravan.weeksRemaining - 1;
            return new Advance(remaining, remaining <= 0);
        }

        /// <summary>
        /// Детерминированная часть выручки при прибытии: возврат вложения.
        /// Прибыль/убыток сверх этого зависит от RNG и считается в недельном цикле.
        /// </summary>
        public static int ArrivalFundsDelta(Caravan caravan) => caravan.investment;

        /// <summary>Караван ещё в пути (не завершён и не потерян).</summary>
        public static bool IsTraveling(Caravan caravan) => caravan.status == "traveling";
    }
}