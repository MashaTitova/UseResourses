using CodingSeb.Localization;
using CodingSeb.Localization.Loaders;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Lab1.Services
{
    public static class OnlineTranslationService
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
        private static readonly ConcurrentDictionary<string, string> Cache = new();

        private static readonly string CachePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lab1", "en_cache.json");

        public static async Task EnsureEnglishLoadedAsync(IEnumerable<string> keys)
        {
            LoadDiskCache();

            var all = keys.Distinct().ToList();

            // 1. Всё, что уже в кэше, регистрируем сразу — без сети
            foreach (var key in all)
                if (Cache.TryGetValue(key, out var text))
                    LocalizationLoader.Instance.AddTranslation(key, text, "en");

            // 2. Остальное — партиями по 8 параллельных запросов
            var missing = all.Where(k => !Cache.ContainsKey(k)).ToList();
            if (missing.Count == 0) return;

            const int batch = 8;
            for (int i = 0; i < missing.Count; i += batch)
            {
                var chunk = missing.Skip(i).Take(batch).ToList();
                var translations = await Task.WhenAll(chunk.Select(async key =>
                    (Key: key, Text: await TranslateToEnglishAsync(LocalizationService.AppKeys[key]))));

                foreach (var (key, text) in translations)
                {
                    if (text == null) continue;   // этот ключ вставится в fallback-варианте
                    Cache[key] = text;
                    LocalizationLoader.Instance.AddTranslation(key, text, "en");
                }
            }

            SaveDiskCache();
        }

        // Если сеть недоступна — английский из JSON-словаря
        public static void ApplyFallback(IReadOnlyDictionary<string, string> fallback)
        {
            foreach (var (key, text) in fallback)
                if (!Cache.ContainsKey(key))
                    LocalizationLoader.Instance.AddTranslation(key, text, "en");
        }

        private static async Task<string> TranslateToEnglishAsync(string text)
        {
            try
            {
                const string open = "QQQBRAQQQ", close = "QQQKETQQQ";
                string source = text.Replace("{0}", open + "0" + close);

                string url = "https://api.mymemory.translated.net/get?q=" +
                             Uri.EscapeDataString(source) + "&langpair=ru|en";

                string json = await Http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);

                string result = doc.RootElement
                    .GetProperty("responseData")
                    .GetProperty("translatedText")
                    .GetString();

                if (string.IsNullOrWhiteSpace(result) || result.Contains("MYMEMORY WARNING"))
                    return null;

                result = result.Replace(open + "0" + close, "{0}");
                if (text.Contains("{0}") && !result.Contains("{0}"))
                    return null; // сервис испортил плейсхолдер — берём запасной вариант

                return result;
            }
            catch
            {
                return null;
            }
        }

        private static void LoadDiskCache()
        {
            try
            {
                if (!File.Exists(CachePath)) return;
                var data = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(CachePath));
                if (data == null) return;
                foreach (var (key, text) in data) Cache.TryAdd(key, text);
            }
            catch { }
        }

        private static void SaveDiskCache()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
                File.WriteAllText(CachePath, JsonSerializer.Serialize(Cache));
            }
            catch {}
        }
    }
}
