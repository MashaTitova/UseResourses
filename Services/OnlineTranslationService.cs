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
using System.Windows.Input;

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

            Register(toRegister);
            return toRegister.Count;
        }

        // Этап 2 (фоновый): в сеть уходят ТОЛЬКО ключи, которых нет в кэше.
        // Возвращает число реально полученных из сети переводов.
        public static async Task<int> LoadMissingFromNetworkAsync(IEnumerable<string> keys)
        {
            var missing = keys.Distinct().Where(k => !Cache.ContainsKey(k)).ToList();
            if (missing.Count == 0) return 0;

            int onlineCount = 0;
            const int batch = 3;
            bool firstBatchHadSuccess = false;

            for (int i = 0; i < missing.Count; i += batch)
            {
                var chunk = missing.Skip(i).Take(batch).ToList();
                var translations = await Task.WhenAll(chunk.Select(async key =>
                    (Key: key,
                     Text: LocalizationService.AppKeys.TryGetValue(key, out var src)
                         ? await TranslateToEnglishAsync(src)
                         : null)));

                int batchOk = translations.Count(t => t.Text != null);
                if (i == 0)
                    firstBatchHadSuccess = batchOk > 0;

                var fresh = new Dictionary<string, string>();
                foreach (var (key, text) in translations)
                {
                    if (text == null) continue;
                    Cache[key] = text;
                    fresh[key] = text;
                    onlineCount++;
                }

                Register(fresh);

                // Первая партия пустая — сеть не работает, дальше не ждём
                if (batchOk == 0 && i == 0)
                {
                    System.Diagnostics.Debug.WriteLine("[LOC] Сеть недоступна, перевод из сети пропущен");
                    break;
                }
            }

            // Вторая попытка — только если сеть в принципе жива
            if (firstBatchHadSuccess)
            {
                var failed = missing.Where(k => !Cache.ContainsKey(k)).ToList();
                foreach (var key in failed)
                {
                    if (!LocalizationService.AppKeys.TryGetValue(key, out var src)) continue;
                    var text = await TranslateToEnglishAsync(src);
                    if (text == null) continue;
                    Cache[key] = text;
                    Register(new Dictionary<string, string> { [key] = text });
                    onlineCount++;
                }
            }

            if (onlineCount > 0)
                SaveDiskCache();

            return onlineCount;
        }


        // Запас: регистрируем только то, чего нет в кэше — без дублей
        // Сети нет и кэша нет — английский из JSON-словаря
        public static bool ApplyFallback(IReadOnlyDictionary<string, string> fallback)
        {
            var missing = fallback.Where(p => !Cache.ContainsKey(p.Key))
                                  .ToDictionary(p => p.Key, p => p.Value);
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
                             Uri.EscapeDataString(source) + "&langpair=ru|en";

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
            catch { }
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
