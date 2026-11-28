using System;
using Emporium.Core.Abstractions;

namespace Emporium.Core.Runtime
{
    /// <summary>Unity-реализация IIdSource: монотонный счётчик с префиксом.</summary>
    public sealed class UnityIdSource : IIdSource
    {
        private long _counter;

        public string Next(string prefix)
        {
            _counter += 1;
            return prefix + "_" + _counter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
