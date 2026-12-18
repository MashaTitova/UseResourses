using CodingSeb.Localization;
using Lab1.Models;
using Lab1.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;

namespace Lab1.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public ObservableCollection<DataGridItem> MainData { get; }
        public ObservableCollection<DataGridItem> AccentualData { get; }
        public ObservableCollection<DataGridItem> SuccessData { get; }
        public ObservableCollection<DataGridItem> MistakeData { get; }
        public ObservableCollection<DataGridItem> InfoData { get; }

        public ObservableCollection<ColorItem> MainColorGrid { get; }
        public ObservableCollection<ColorItem> AccentualColorGrid { get; }
        public ObservableCollection<ColorItem> SuccessColorGrid { get; }
        public ObservableCollection<ColorItem> MistakeColorGrid { get; }
        public ObservableCollection<ColorItem> InfoColorGrid { get; }

        // ---------- Язык ----------

        // Список поддерживаемых языков — добавишь новый язык = допишешь код сюда
        private static readonly string[] LanguageCodes = { "ru", "en", "fr" };

        private string _currentLanguageCode = "ru";

        // Название текущего языка (локализованное)
        public string CurrentLanguageLabel => Loc.Tr("language." + _currentLanguageCode);

        public ObservableCollection<string> Languages { get; } = new ObservableCollection<string>();

        private string _selectedLanguage = "Русский";
        public string SelectedLanguage
        {
            get => _selectedLanguage;
            set
            {
                if (!SetProperty(ref _selectedLanguage, value)) return;

                var code = LanguageCodeFromLabel(value);
                if (code == null || code == _currentLanguageCode) return;

                _currentLanguageCode = code;
                _ = SwitchLanguageAsync(code); // async void в сеттере нельзя — через задачу
            }
        }

        private async Task SwitchLanguageAsync(string code)
        {
            try
            {
                int onlineCount = 0;

                if (code == "en")
                    OnlineTranslationService.EnsureEnglishFromCache(LocalizationService.AppKeys.Keys);

                Loc.Instance.CurrentLanguage = code;
                RefreshTranslations();

                if (code == "en")
                {
                    try
                    {
                        onlineCount = await OnlineTranslationService.LoadMissingFromNetworkAsync(
                            LocalizationService.AppKeys.Keys);

                        System.Diagnostics.Debug.WriteLine(
                            onlineCount > 0
                                ? $"[LOC] English: из сети получено {onlineCount} переводов"
                                : "[LOC] English: сеть не дала переводов");
                    }
                    finally
                    {
                        // Запас — строго последним: только то, чего нет ни в кэше, ни в сети
                        bool fallbackUsed = OnlineTranslationService.ApplyFallback(
                            LocalizationService.EnglishFallback);

                        if (fallbackUsed)
                            RefreshTranslations();

                        // Переводы могли добавиться уже ПОСЛЕ смены CurrentLanguage —
                        // {Tr}-привязки об этом не узнают. Переустанавливаем язык,
                        // чтобы все {Tr}-выражения пересчитались с новыми словарями.
                        if (onlineCount > 0 || fallbackUsed)
                        {
                            Loc.Instance.CurrentLanguage = "ru";
                            Loc.Instance.CurrentLanguage = code;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[LOC] ОШИБКА SwitchLanguageAsync: {ex.GetType().Name}: {ex.Message}");
            }
        }



        private string LanguageCodeFromLabel(string label) =>
            LanguageCodes.FirstOrDefault(c => Loc.Tr("language." + c) == label);

        // Перезаполняет комбобокс локализованными названиями языков
        private void RefreshLanguages()
        {
            string selectedCode = _currentLanguageCode;

            Languages.Clear();
            foreach (var code in LanguageCodes)
                Languages.Add(Loc.Tr("language." + code));

            // Меняем поле напрямую, а не свойство — чтобы не зациклить сеттер
            _selectedLanguage = Loc.Tr("language." + selectedCode);

            OnPropertyChanged(nameof(Languages));
            OnPropertyChanged(nameof(SelectedLanguage));
            OnPropertyChanged(nameof(CurrentLanguageLabel));
        }

        // ---------- Тема ----------

        public ObservableCollection<string> Themes { get; } = new ObservableCollection<string>();

        private string _currentThemeCode = "light";

        public string CurrentThemeLabel
        {
            get => Loc.Tr("theme." + _currentThemeCode);
            set
            {
                if (string.IsNullOrEmpty(value)) return;
                var code = ThemeCodeFromLabel(value);
                if (code == _currentThemeCode) return;
                _currentThemeCode = code;
                ApplyTheme(code);
                OnPropertyChanged();
            }
        }

        private string ThemeCodeFromLabel(string label)
        {
            if (label == Loc.Tr("theme.light")) return "light";
            if (label == Loc.Tr("theme.dark")) return "dark";
            return "system";
        }

        private void ApplyTheme(string code)
        {
            if (code == "system")
                code = GetSystemThemeCode();

            (string primary, string accent, string success, string error, string info,
             string background, string panel) palette = code switch
             {
                 "dark" => ("#ff5fa2", "#6b9aff", "#4dd05a", "#ff6b5e", "#ffd84d", "#1a1a1a", "#2d2d30"),
                 _ => ("#ff1493", "#122faa", "#34c924", "#a5260a", "#e5be01", "#ecc0d0", "#fff5f8")
             };

            var r = Application.Current.Resources;
            r["PrimaryBrush"] = MakeBrush(palette.primary);
            r["AccentBrush"] = MakeBrush(palette.accent);
            r["SuccessBrush"] = MakeBrush(palette.success);
            r["ErrorBrush"] = MakeBrush(palette.error);
            r["InfoBrush"] = MakeBrush(palette.info);
            r["AppBackgroundBrush"] = MakeBrush(palette.background);
            r["PanelBrush"] = MakeBrush(palette.panel);
            r["TextBrush"] = code == "dark" ? MakeBrush("#ffffff") : MakeBrush("#000000");
            r["ControlBackgroundBrush"] = code == "dark" ? MakeBrush("#252526") : MakeBrush("#ffffff");
            r["BorderBrush"] = code == "dark" ? MakeBrush("#555555") : MakeBrush("#999999");
        }

        private static SolidColorBrush MakeBrush(string hex) =>
            new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

        private void RebuildThemes()
        {
            Themes.Clear();
            Themes.Add(Loc.Tr("theme.light"));
            Themes.Add(Loc.Tr("theme.dark"));
            Themes.Add(Loc.Tr("theme.system"));
            OnPropertyChanged(nameof(CurrentThemeLabel));
        }

        // ---------- Шрифт ----------

        public string[] Fonts { get; } = new string[] { "Times New Roman", "Courier New", "Bahnschrift Light Condensed" };

        private FontFamily _appFontFamily = new FontFamily("Times New Roman");
        public FontFamily AppFontFamily
        {
            get => _appFontFamily;
            set => SetProperty(ref _appFontFamily, value);
        }

        private string _selectedFont = "Times New Roman";
        public string SelectedFont
        {
            get => _selectedFont;
            set
            {
                if (SetProperty(ref _selectedFont, value))
                    AppFontFamily = new FontFamily(value);
            }
        }

        private double _appFontSize = 12;
        public double AppFontSize
        {
            get => _appFontSize;
            set => SetProperty(ref _appFontSize, value);
        }

        // ---------- Выделенная строка таблицы ----------

        private DataGridItem _selectedMainItem;
        public DataGridItem SelectedMainItem
        {
            get => _selectedMainItem;
            set { if (SetProperty(ref _selectedMainItem, value)) CommandManager.InvalidateRequerySuggested(); }
        }

        // ---------- Привязки ----------

        private string _oneWayText = Loc.Tr("binds.onewayText");
        public string OneWayText { get => _oneWayText; set => SetProperty(ref _oneWayText, value); }

        private string _twoWayText = Loc.Tr("binds.twoWayText");
        public string TwoWayText
        {
            get => _twoWayText;
            set
            {
                if (SetProperty(ref _twoWayText, value))
                    UpdateTwoWayLiveText();
            }
        }

        private string _oneWayToSourceText;
        public string OneWayToSourceText { get => _oneWayToSourceText; set => SetProperty(ref _oneWayToSourceText, value); }

        private string _explicitText = Loc.Tr("binds.explicitText");
        public string ExplicitText { get => _explicitText; set => SetProperty(ref _explicitText, value); }

        private string _twoWayLiveText;
        public string TwoWayLiveText { get => _twoWayLiveText; set => SetProperty(ref _twoWayLiveText, value); }

        private void UpdateTwoWayLiveText() =>
            TwoWayLiveText = string.Format(Loc.Tr("binds.twoWayLive"), TwoWayText);

        private string _rtbTitle = Loc.Tr("palette.success");
        public string RtbTitle { get => _rtbTitle; set => SetProperty(ref _rtbTitle, value); }

        private string _rtbDefinedBy = Loc.Tr("rich.definedBy");
        public string RtbDefinedBy { get => _rtbDefinedBy; set => SetProperty(ref _rtbDefinedBy, value); }

        private string _rtbColorName = Loc.Tr("palette.successName");
        public string RtbColorName { get => _rtbColorName; set => SetProperty(ref _rtbColorName, value); }

        private string _ctxHintText = Loc.Tr("menus.ctxClick");
        public string CtxHintText { get => _ctxHintText; set => SetProperty(ref _ctxHintText, value); }

        private string _demoTextPrimary = Loc.Tr("controls.importantText");
        public string DemoTextPrimary { get => _demoTextPrimary; set => SetProperty(ref _demoTextPrimary, value); }

        private string _demoInfoText = Loc.Tr("controls.infoText");
        public string DemoInfoText { get => _demoInfoText; set => SetProperty(ref _demoInfoText, value); }

        // ---------- Команды ----------

        public RelayCommand AddCommand { get; }
        public RelayCommand DeleteCommand { get; }
        public RelayCommand UpdateCommand { get; }
        public RelayCommand ChangeOneWayCommand { get; }
        public RelayCommand UpdateExplicitCommand { get; }

        public MainViewModel()
        {
            RefreshLanguages();   // заполнить список языков названиями на текущем языке
            RebuildThemes();
            ApplyTheme(_currentThemeCode);

            MainData = new ObservableCollection<DataGridItem> {
                new DataGridItem { Id = "1", Value = "3,14" },
                new DataGridItem { Id = "2", Value = "14" },
                new DataGridItem { Id = "3", Value = "3" }
            };
            AccentualData = new ObservableCollection<DataGridItem> {
                new DataGridItem { Id = "1", ValueKey = "data.accent.1" },
                new DataGridItem { Id = "2", ValueKey = "data.accent.2" },
                new DataGridItem { Id = "3", ValueKey = "data.accent.3" }
            };
            SuccessData = new ObservableCollection<DataGridItem> {
                new DataGridItem { Id = "1", ValueKey = "data.success.1" },
                new DataGridItem { Id = "2", ValueKey = "data.success.2" },
                new DataGridItem { Id = "3", ValueKey = "data.success.3" }
            };
            MistakeData = new ObservableCollection<DataGridItem> {
                new DataGridItem { Id = "1", ValueKey = "data.mistake.1" },
                new DataGridItem { Id = "2", ValueKey = "data.mistake.2" },
                new DataGridItem { Id = "3", ValueKey = "data.mistake.3" }
            };
            InfoData = new ObservableCollection<DataGridItem> {
                new DataGridItem { Id = "1", ValueKey = "data.info.1" },
                new DataGridItem { Id = "2", ValueKey = "data.info.2" },
                new DataGridItem { Id = "3", ValueKey = "data.info.3" }
            };

            MainColorGrid = MakeColorPalette(new[] {
                ("#ff1493", "color.p1"), ("#ff43a4", "color.p2"), ("#f664af", "color.p3"),
                ("#dd4492", "color.p4"), ("#cd2682", "color.p5"), ("#c71585", "color.p6"),
                ("#fe28a2", "color.p7"), ("#ef0097", "color.p8"), ("#f400a1", "color.p9"),
                ("#ff47ca", "color.p10"), ("#ff33cc", "color.p11")
            });
            AccentualColorGrid = MakeColorPalette(new[] {
                ("#122faa", "color.a1"), ("#003399", "color.a2"), ("#423189", "color.a3"),
                ("#483d8b", "color.a4"), ("#474389", "color.a5"), ("#53377a", "color.a6"),
                ("#0047ab", "color.a7"), ("#324ab2", "color.a8"), ("#2a52be", "color.a9"),
                ("#4169e1", "color.a10"), ("#1f75fe", "color.a11")
            });
            SuccessColorGrid = MakeColorPalette(new[] {
                ("#34c924", "color.s1"), ("#32cd32", "color.s2"), ("#00ff00", "color.s3"),
                ("#66ff00", "color.s4"), ("#7cfc00", "color.s5"), ("#7fff00", "color.s6"),
                ("#4cbb17", "color.s7"), ("#03c03c", "color.s8"), ("#0bda51", "color.s9"),
                ("#76ff7a", "color.s10"), ("#00ff7f", "color.s11")
            });
            MistakeColorGrid = MakeColorPalette(new[] {
                ("#a5260a", "color.e1"), ("#a91d11", "color.e2"), ("#b00000", "color.e3"),
                ("#cc0605", "color.e4"), ("#f13a13", "color.e5"), ("#f54021", "color.e6"),
                ("#a12312", "color.e7"), ("#a52019", "color.e8"), ("#a2231d", "color.e9"),
                ("#af2b1e", "color.e10"), ("#b32821", "color.e11")
            });
            InfoColorGrid = MakeColorPalette(new[] {
                ("#e5be01", "color.i1"), ("#f4c800", "color.i2"), ("#ffcc00", "color.i3"),
                ("#ffbf00", "color.i4"), ("#ffba00", "color.i5"), ("#ffb300", "color.i6"),
                ("#f4c430", "color.i7"), ("#ffcf40", "color.i8"), ("#ffcf48", "color.i9"),
                ("#f5d033", "color.i10"), ("#efd334", "color.i11")
            });

            UpdateTwoWayLiveText();

            AddCommand = new RelayCommand(_ =>
                MainData.Add(new DataGridItem { Id = (MainData.Count + 1).ToString(), Value = Loc.Tr("misc.newValue") }));

            DeleteCommand = new RelayCommand(
                _ => MainData.Remove(SelectedMainItem),
                _ => SelectedMainItem != null);

            UpdateCommand = new RelayCommand(
                _ => { if (SelectedMainItem != null) SelectedMainItem.Value = Loc.Tr("misc.changed") + SelectedMainItem.Value; },
                _ => SelectedMainItem != null);

            ChangeOneWayCommand = new RelayCommand(_ =>
                OneWayText = Loc.Tr("binds.onewayUpdated") + " " + DateTime.Now.ToString("HH:mm:ss"));


            UpdateExplicitCommand = new RelayCommand(param =>
            {
                if (param is TextBox tb)
                {
                    var binding = tb.GetBindingExpression(TextBox.TextProperty);
                    binding?.UpdateSource();
                    MessageBox.Show(
                        Loc.Tr("binds.explicitUpdatedMsg") + " " + ExplicitText,
                        Loc.Tr("misc.success"));
                }
            });
        }

        private static ObservableCollection<ColorItem> MakeColorPalette((string hex, string key)[] items)
        {
            var result = new ObservableCollection<ColorItem>();
            foreach (var (hex, key) in items)
                result.Add(new ColorItem { Color = hex, Rgb = RgbFromHex(hex), NameKey = key });
            return result;
        }

        private static string RgbFromHex(string hex) =>
            $"{Convert.ToInt32(hex.Substring(1, 2), 16)}, " +
            $"{Convert.ToInt32(hex.Substring(3, 2), 16)}, " +
            $"{Convert.ToInt32(hex.Substring(5, 2), 16)}";

        // Перевод всех строк, которые не работают через {Tr}
        private void RefreshTranslations()
        {
            RefreshLanguages();   // переименовать пункты комбобокса языков
            RebuildThemes();

            OneWayText = Loc.Tr("binds.onewayText");
            TwoWayText = Loc.Tr("binds.twoWayText");
            ExplicitText = Loc.Tr("binds.explicitText");
            RtbTitle = Loc.Tr("palette.success");
            RtbDefinedBy = Loc.Tr("rich.definedBy");
            RtbColorName = Loc.Tr("palette.successName");
            CtxHintText = Loc.Tr("menus.ctxClick");
            DemoTextPrimary = Loc.Tr("controls.importantText");
            DemoInfoText = Loc.Tr("controls.infoText");

            foreach (var item in MainColorGrid) item.Refresh();
            foreach (var item in AccentualColorGrid) item.Refresh();
            foreach (var item in SuccessColorGrid) item.Refresh();
            foreach (var item in MistakeColorGrid) item.Refresh();
            foreach (var item in InfoColorGrid) item.Refresh();

            foreach (var item in MainData) item.Refresh();
            foreach (var item in AccentualData) item.Refresh();
            foreach (var item in SuccessData) item.Refresh();
            foreach (var item in MistakeData) item.Refresh();
            foreach (var item in InfoData) item.Refresh();
        }

        private string GetSystemThemeCode()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                // 0 = тёмная тема приложений, 1 = светлая
                var value = key?.GetValue("AppsUseLightTheme");
                return (value is int i && i == 0) ? "dark" : "light";
            }
            catch
            {
                return "light"; // если реестр недоступен — светлая по умолчанию
            }
        }
    }
}
