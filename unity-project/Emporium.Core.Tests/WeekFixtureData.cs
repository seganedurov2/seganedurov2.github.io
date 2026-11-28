using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Emporium.Core.Tests
{
    /// <summary>
    /// Чтение золотых фикстур недели, которые пишет `src/weekFixtures.test.ts`.
    ///
    /// Фикстура — это два файла: `input.json` (состояние кампании в формате
    /// сейва + seed + число недель) и `output.json` (эталон: только те поля,
    /// которые C#-тест обязан воспроизвести). Файлы лежат вне `bin/`, поэтому
    /// путь поднимается от каталога сборки.
    /// </summary>
    internal static class WeekFixtureData
    {
        internal sealed class Fixture
        {
            public string Name = string.Empty;
            public long Seed;
            public int Weeks;
            public string InputJson = string.Empty;
            public JsonElement Expected;
        }

        /// <summary>`unity-project/Fixtures/week` — от каталога сборки поднимаемся до `unity-project`.</summary>
        internal static string Root()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Fixtures", "week", "empty_campaign_seed1", "input.json")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                throw new DirectoryNotFoundException(
                    "Не найдены фикстуры недели: ожидался unity-project/Fixtures/week рядом со сборкой.");
            }

            return Path.Combine(dir.FullName, "Fixtures", "week");
        }

        internal static IEnumerable<Fixture> Load()
        {
            var root = Root();
            foreach (var dir in Directory.GetDirectories(root).OrderBy(path => path, StringComparer.Ordinal))
            {
                var inputPath = Path.Combine(dir, "input.json");
                var outputPath = Path.Combine(dir, "output.json");
                if (!File.Exists(inputPath) || !File.Exists(outputPath)) continue;

                var inputJson = File.ReadAllText(inputPath);
                using var input = JsonDocument.Parse(inputJson);
                using var output = JsonDocument.Parse(File.ReadAllText(outputPath));

                yield return new Fixture
                {
                    Name = Path.GetFileName(dir),
                    Seed = input.RootElement.GetProperty("seed").GetInt64(),
                    Weeks = input.RootElement.GetProperty("weeks").GetInt32(),
                    // Состояние отдаётся как есть: тест C#-недели десериализует
                    // его в свою схему, а не пересобирает кампанию с нуля.
                    InputJson = input.RootElement.GetProperty("state").GetRawText(),
                    Expected = output.RootElement.Clone(),
                };
            }
        }

        internal static IReadOnlyList<string> Names() => Load().Select(fixture => fixture.Name).ToList();
    }
}
