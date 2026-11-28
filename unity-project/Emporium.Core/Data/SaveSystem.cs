using System;
using System.Text.Json;

namespace Emporium.Core.Data
{
    /// <summary>
    /// Загрузка сейва кампании: терпимая к битым данным. Веб-версия открывает
    /// слоты, записанные старыми релизами, поэтому невалидный JSON не должен
    /// ронять приложение — load возвращает false и причину, а вызывающий
    /// оставляет прежний слот нетронутым.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>
        /// Пытается разобрать JSON кампании. Возвращает true при успехе.
        /// При невалидном/пустом/битом JSON — false и <paramref name="error"/>.
        /// </summary>
        public static bool TryLoad(string? json, out CampaignState? state, out string? error)
        {
            state = null;
            error = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "empty";
                return false;
            }

            try
            {
                state = JsonSerializer.Deserialize<CampaignState>(json, SaveJson.Options);
                if (state == null)
                {
                    error = "null";
                    return false;
                }

                return true;
            }
            catch (JsonException ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Сериализует состояние кампании в тот же формат, что читает Web.</summary>
        public static string Save(CampaignState state)
            => JsonSerializer.Serialize(state, SaveJson.Options);
    }
}