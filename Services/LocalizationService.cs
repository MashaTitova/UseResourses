using CodingSeb.Localization;
using CodingSeb.Localization.Loaders;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text.Json;

namespace Lab1.Services
{
    public static class LocalizationService
    {
        // ключ -> русский текст: источник для онлайн-перевода на английский
        public static Dictionary<string, string> AppKeys { get; } = new();

        // ключ -> английский текст из JSON: запасной вариант, если сети нет
        public static Dictionary<string, string> EnglishFallback { get; } = new();

        public static void Initialize()
        {
            var jsonLoader = new JsonFileLoader();
            LocalizationLoader.Instance.FileLanguageLoaders.Add(jsonLoader);

            // Файл лежит рядом с exe благодаря CopyToOutputDirectory="Always"
            string jsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Langs", "main.loc.json");
            if (File.Exists(jsonPath))
            {
                string content = File.ReadAllText(jsonPath);

                using var doc = JsonDocument.Parse(content);
                var cleaned = new Dictionary<string, Dictionary<string, string>>();

                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    var langs = new Dictionary<string, string>();
                    foreach (var lang in prop.Value.EnumerateObject())
                    {
                        string code = lang.Name;
                        string text = lang.Value.GetString();

                        if (code == "ru") AppKeys[prop.Name] = text;
                        if (code == "en") EnglishFallback[prop.Name] = text;

                        // en в основной загрузчик не отдаём — ниже идёт отдельный офлайн-словарь
                        if (code != "en")
                            langs[code] = text;
                    }
                    cleaned[prop.Name] = langs;
                }

                string filtered = JsonSerializer.Serialize(cleaned);
                jsonLoader.LoadFromString(filtered, LocalizationLoader.Instance, "translate.loc.json");
            }

            // Английский офлайн-запас — тем же механизмом, что и русский.
            // Онлайн-API потом перекроет эти ключи поверх, когда появится сеть.
            if (EnglishFallback.Count > 0)
            {
                var enJson = JsonSerializer.Serialize(EnglishFallback.ToDictionary(
                    p => p.Key,
                    p => new Dictionary<string, string> { ["en"] = p.Value }));
                jsonLoader.LoadFromString(enJson, LocalizationLoader.Instance, "en-fallback.loc.json");
            }

            RegisterFrenchFromResx(jsonLoader);

            Loc.Instance.CurrentLanguage = "ru";
        }

        private static void RegisterFrenchFromResx(JsonFileLoader jsonLoader)
        {
            Assembly asm;
            try
            {
                asm = Assembly.Load("AppResources");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[LOC] Сборка AppResources не загрузилась: " + ex.Message);
                return;
            }

            var allResources = asm.GetManifestResourceNames();

            Assembly sourceAsm = asm;
            string resourceName = allResources.FirstOrDefault(n => n.EndsWith("FrStrings.fr.resources"));

            // Сателлит fr\AppResources.resources.dll — SDK кладёт resx с суффиксом культуры туда
            if (resourceName == null)
            {
                var satPath = Path.Combine(
                    Path.GetDirectoryName(asm.Location) ?? ".",
                    "fr", "AppResources.resources.dll");

                if (File.Exists(satPath))
                {
                    sourceAsm = Assembly.LoadFrom(satPath);
                    resourceName = sourceAsm.GetManifestResourceNames()
                        .FirstOrDefault(n => n.EndsWith("FrStrings.fr.resources"));
                }
            }

            if (resourceName == null)
            {
                System.Diagnostics.Debug.WriteLine("[LOC] FrStrings.fr.resources НЕ найден");
                return;
            }

            var frDict = new Dictionary<string, string>();
            using (var stream = sourceAsm.GetManifestResourceStream(resourceName))
            using (var reader = new ResourceReader(stream))
            {
                foreach (System.Collections.DictionaryEntry entry in reader)
                {
                    if (entry.Key is string key && entry.Value is string text)
                        frDict[key] = text;
                }
            }

            // Отдаём французский через тот же JsonFileLoader, что работает для русского
            var frJson = JsonSerializer.Serialize(frDict.ToDictionary(
                p => p.Key,
                p => new Dictionary<string, string> { ["fr"] = p.Value }));
            jsonLoader.LoadFromString(frJson, LocalizationLoader.Instance, "fr-resx.loc.json");

            System.Diagnostics.Debug.WriteLine($"[LOC] Французский из resx: {frDict.Count} строк");
        }
    }
}
