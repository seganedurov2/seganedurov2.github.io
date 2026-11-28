using System;
using System.IO;
using Emporium.Core.Data;

namespace Emporium.Core.Runtime
{
    /// <summary>
    /// Файловое хранилище кампании для Unity. Пишет JSON в
    /// <see cref="UnityEngine.Application.persistentDataPath"/> по одному файлу
    /// на слот. Формат JSON совместим с Web-версией (SaveJson.Options).
    ///
    /// Используется CoreBridge через CampaignFileController или напрямую из UI.
    /// </summary>
    public static class FileStorage
    {
        private const string SaveExtension = ".json";

        /// <summary>Полный путь к файлу слота.</summary>
        public static string SlotPath(int slot)
            => Path.Combine(UnityEngine.Application.persistentDataPath, $"campaign_slot_{slot}{SaveExtension}");

        /// <summary>Путь к текущему (быстрому) сейву.</summary>
        public static string QuickSavePath
            => Path.Combine(UnityEngine.Application.persistentDataPath, $"campaign_quicksave{SaveExtension}");

        /// <summary>Сохраняет состояние кампании в слот.</summary>
        public static void Save(int slot, CampaignState state)
        {
            var json = SaveSystem.Save(state);
            var path = SlotPath(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
            UnityEngine.Debug.Log($"[FileStorage] Saved slot {slot} to {path} ({json.Length} bytes)");
        }

        /// <summary>Загружает состояние кампании из слота с миграцией.</summary>
        public static bool TryLoad(int slot, out CampaignState? state, out string? error)
        {
            state = null;
            error = null;
            var path = SlotPath(slot);
            if (!File.Exists(path))
            {
                error = $"slot {slot} not found";
                return false;
            }

            try
            {
                var json = File.ReadAllText(path);
                return SaveMigration.TryMigrate(json, out state, out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Удаляет файл слота.</summary>
        public static bool Delete(int slot)
        {
            var path = SlotPath(slot);
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }

        /// <summary>Проверяет, существует ли слот.</summary>
        public static bool Exists(int slot) => File.Exists(SlotPath(slot));

        /// <summary>Сохраняет быстрый сейв.</summary>
        public static void SaveQuick(CampaignState state)
        {
            var json = SaveSystem.Save(state);
            var path = QuickSavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
            UnityEngine.Debug.Log($"[FileStorage] Quicksave to {path} ({json.Length} bytes)");
        }

        /// <summary>Загружает быстрый сейв.</summary>
        public static bool TryLoadQuick(out CampaignState? state, out string? error)
        {
            state = null;
            error = null;
            var path = QuickSavePath;
            if (!File.Exists(path))
            {
                error = "quicksave not found";
                return false;
            }

            try
            {
                var json = File.ReadAllText(path);
                return SaveMigration.TryMigrate(json, out state, out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
