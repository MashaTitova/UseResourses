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
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };
        private static readonly ConcurrentDictionary<string, string> Cache = new();

        private static readonly string CachePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lab1", "en_cache.json");

        // Этап 1 (мгновенный): поднять кэш и зарегистрировать его. Без сети.
        public static int EnsureEnglishFromCache(IEnumerable<string> keys)
        {
            LoadDiskCache();

            var toRegister = new Dictionary<string, string>();
            foreach (var key in keys.Distinct())
                if (Cache.TryGetValue(key, out var text))
                    toRegister[key] = text;

            System.Diagnostics.Debug.WriteLine(
                $"[LOC] EnsureEnglishFromCache: из кэша зарегистрировано {toRegister.Count} записей");

            Register(toRegister);
            return toRegister.Count;
        }

        // Этап 2 (фоновый): в сеть уходят ТОЛЬКО ключи, которых нет в кэше.
        // Ограничена общим лимитом времени и числом подряд идущих отказов.
        // Возвращает число реально полученных из сети переводов.
        public static async Task<int> LoadMissingFromNetworkAsync(IEnumerable<string> keys)
        {
            var missing = keys.Distinct().Where(k => !Cache.ContainsKey(k)).ToList();
            if (missing.Count == 0) return 0;

            int onlineCount = 0;
            const int batch = 3;
            const int maxConsecutiveFailures = 2;      // две подряд пустые партии — сеть мертва
            var deadline = DateTime.UtcNow.AddSeconds(10); // общий бюджет всей сетевой фазы
            int consecutiveFailures = 0;

            for (int i = 0; i < missing.Count && DateTime.UtcNow < deadline; i += batch)
            {
                var chunk = missing.Skip(i).Take(batch).ToList();
                var translations = await Task.WhenAll(chunk.Select(async key =>
                    (Key: key,
                     Text: LocalizationService.AppKeys.TryGetValue(key, out var src)
                         ? await TranslateToEnglishAsync(src)
                         : null)));

                int batchOk = translations.Count(t => t.Text != null);
                consecutiveFailures = batchOk == 0 ? consecutiveFailures + 1 : 0;

                var fresh = new Dictionary<string, string>();
                foreach (var (key, text) in translations)
                {
                    if (text == null) continue;
                    Cache[key] = text;
                    fresh[key] = text;
                    onlineCount++;
                }

                Register(fresh);

                if (consecutiveFailures >= maxConsecutiveFailures)
                {
                    System.Diagnostics.Debug.WriteLine("[LOC] Сеть недоступна, перевод из сети остановлен");
                    break;
                }
            }

            if (onlineCount > 0)
                SaveDiskCache();

            return onlineCount;
        }


        // Запас: регистрируем только то, чего нет в кэше — без дублей.
        // Сети нет и кэша нет — английский из JSON-словаря.
        public static bool ApplyFallback(IReadOnlyDictionary<string, string> fallback)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[LOC] ApplyFallback: в запасе {fallback?.Count ?? -1} записей");

            if (fallback == null || fallback.Count == 0) return false;

            var missing = fallback.Where(p => !Cache.ContainsKey(p.Key))
                                  .ToDictionary(p => p.Key, p => p.Value);

            System.Diagnostics.Debug.WriteLine(
                $"[LOC] ApplyFallback: регистрирую {missing.Count} записей");

            if (missing.Count == 0) return false;
            Register(missing);
            return true;
        }

        private static void Register(IReadOnlyDictionary<string, string> dict)
        {
            if (dict.Count == 0) return;

            var json = JsonSerializer.Serialize(dict.ToDictionary(
                p => p.Key,
                p => new Dictionary<string, string> { ["en"] = p.Value }));

            new JsonFileLoader().LoadFromString(json, LocalizationLoader.Instance, "en-online.loc.json");
        }

        private static async Task<string> TranslateToEnglishAsync(string text)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(text))
                    return null; // пустую строку переводить нечего

                const string open = "QQQBRAQQQ", close = "QQQKETQQQ";
                string source = text.Replace("{0}", open + "0" + close);

                string url = "https://api.mymemory.translated.net/get?q=" +
                             Uri.EscapeDataString(source) +
                             "&langpair=ru|en&de=lab1.translation@example.com";

                string json = await Http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);

                // Сервис отдаёт ошибки со статусом 200 — реальный код смотрим в теле
                var statusEl = doc.RootElement.GetProperty("responseStatus");
                string status = statusEl.ValueKind == JsonValueKind.Number
                    ? statusEl.GetInt32().ToString()
                    : statusEl.GetString();
                if (status != "200")
                    return null;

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
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[NET] ошибка запроса: {ex.GetType().Name}: {ex.Message}");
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
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[LOC] ОШИБКА чтения кэша: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static void SaveDiskCache()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CachePath)!);
                string json = JsonSerializer.Serialize(Cache,
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(CachePath, json);
                System.Diagnostics.Debug.WriteLine(
                    $"[LOC] кэш сохранён: {Cache.Count} записей → {CachePath}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[LOC] ОШИБКА сохранения кэша: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
