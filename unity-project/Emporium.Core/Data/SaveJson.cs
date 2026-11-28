using System.Text.Json;
using System.Text.Json.Serialization;

namespace Emporium.Core.Data
{
    /// <summary>
    /// Настройки JSON для сейва. Формат — контракт с Web-версией, поэтому он
    /// задан здесь один раз и не переопределяется в отдельных местах.
    ///
    /// - имена полей как есть (`playerId`, `seasonXp`) — ровно как в TS;
    /// - enum'ы строками (`team_deathmatch`, `win`) — как TS-строковые литералы;
    /// - null-поля пишутся, чтобы старые слоты не разъезжались по форме.
    /// </summary>
    public static class SaveJson
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = null,
            DictionaryKeyPolicy = null,
            IncludeFields = true,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            Converters = { new JsonStringEnumConverter() },
        };
    }
}
