namespace Emporium.Core.Abstractions
{
    /// <summary>
    /// Источник идентификаторов. Порт `'emp_' + Math.random().toString(36).slice(2, 10)`
    /// и подобных вызовов из TypeScript.
    ///
    /// В live-режиме id должны быть уникальны между запусками; в тестах — наоборот,
    /// предсказуемы, иначе золотые фикстуры недели никогда не совпадут.
    /// </summary>
    public interface IIdSource
    {
        /// <summary>Новый id с заданным префиксом. Формат свободный, префикс обязателен.</summary>
        string Next(string prefix);
    }

    /// <summary>Уникальные id для живой игры: монотонный счётчик только внутри запуска.</summary>
    public sealed class SequentialIdSource : IIdSource
    {
        private long _counter;

        public string Next(string prefix)
        {
            _counter += 1;
            return prefix + "_" + _counter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Предсказуемые id для тестов и фикстур: вызов n даёт `{prefix}_{n}`.</summary>
    public sealed class DeterministicIdSource : IIdSource
    {
        private long _counter;

        public DeterministicIdSource(long start = 0)
        {
            _counter = start;
        }

        public string Next(string prefix)
        {
            _counter += 1;
            return prefix + "_" + _counter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
