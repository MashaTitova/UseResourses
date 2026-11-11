using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Lab1
{
    public class ColorItem
    {
        public string Color { get; set; }
        public string Rgb { get; set; }
        public string Name { get; set; }
    }
    public class DataGridDemoItem
    {
        public string Id { get; set; }
        public string Value { get; set; }
    }
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            ThemeComboBox.SelectedIndex = 0;

            var dataMain = new List<DataGridDemoItem>
            {
               new DataGridDemoItem {Id = "1", Value = "3,14"},
               new DataGridDemoItem {Id = "2", Value = "14"},
               new DataGridDemoItem {Id = "3", Value = "3"}

            };
            MainData.ItemsSource = dataMain;

            var dataAccentual = new List<DataGridDemoItem>
            {
               new DataGridDemoItem {Id = "1", Value = "Абрикос"},
               new DataGridDemoItem {Id = "2", Value = "Ананас"},
               new DataGridDemoItem {Id = "3", Value = "Арбуз"}

            };
            AccentualData.ItemsSource = dataAccentual;

            var dataSuccess = new List<DataGridDemoItem>
            {
               new DataGridDemoItem {Id = "1", Value = "Помыть кота"},
               new DataGridDemoItem {Id = "2", Value = "Выучить английский"},
               new DataGridDemoItem {Id = "3", Value = "Приготовить обед"}

            };
            SuccessData.ItemsSource = dataSuccess;

            var dataMistake = new List<DataGridDemoItem>
            {
               new DataGridDemoItem {Id = "1", Value = "Синтаксическая"},
               new DataGridDemoItem {Id = "2", Value = "Логическая"},
               new DataGridDemoItem {Id = "3", Value = "Пунктуационная"}

            };
            MistakeData.ItemsSource = dataMistake;

            var dataInfo = new List<DataGridDemoItem>
            {
               new DataGridDemoItem {Id = "1", Value = "Начало в 19.20"},
               new DataGridDemoItem {Id = "2", Value = "Нельзя курить"},
               new DataGridDemoItem {Id = "3", Value = "Окончание в 19.30"}

            };
            InfoData.ItemsSource = dataInfo;

            var itemsMainColor = new List<ColorItem>
            {
                new ColorItem { Color = "#ff1493", Rgb = "255, 20, 147", Name = "Глубокий розовый" },
                new ColorItem { Color = "#ff43a4", Rgb = "225, 67, 164", Name = "Дикая клубника Крайола" },
                new ColorItem { Color = "#f664af", Rgb = "246, 100, 175", Name = "Маджента Крайола" },
                new ColorItem { Color = "#dd4492", Rgb = "221, 68, 146", Name = "Светло-вишнёвый Крайола" },
                new ColorItem { Color = "#cd2682", Rgb = "205, 38, 130", Name = "Амарантовый светло-вишнёвый" },
                new ColorItem { Color = "#c71585", Rgb = "199, 21, 133", Name = "Умеренный фиолетово-красный" },
                new ColorItem { Color = "#fe28a2", Rgb = "254, 40, 162", Name = "Персидский розовый" },
                new ColorItem { Color = "#ef0097", Rgb = "239, 0, 151", Name = "Мовеин, анилиновый пурпур" },
                new ColorItem { Color = "#f400a1", Rgb = "244, 0, 161", Name = "Модная фуксия" },
                new ColorItem { Color = "#ff47ca", Rgb = "255, 71, 202", Name = "Звезды в шоке" },
                new ColorItem { Color = "#ff33cc", Rgb = "255, 51, 204", Name = "Экстравагантный розовый Крайола" }

            };
            MainColorGrid.ItemsSource = itemsMainColor;

            var itemsAccentualColor = new List<ColorItem>
            {
                new ColorItem { Color = "#122faa", Rgb = "18, 47, 170", Name = "Синий экран смерти" },
                new ColorItem { Color = "#003399", Rgb = "0, 51, 153", Name = "Синяя пыль" },
                new ColorItem { Color = "#423189", Rgb = "66, 49, 137", Name = "Глубокий фиолетовый" },
                new ColorItem { Color = "#483d8b", Rgb = "72, 61, 139", Name = "Тёмный аспидно-синий" },
                new ColorItem { Color = "#474389", Rgb = "71, 67, 137", Name = "Насыщенный пурпурно-синий" },
                new ColorItem { Color = "#53377a", Rgb = "83, 55, 121", Name = "Насыщенный фиолетовый" },
                new ColorItem { Color = "#0047ab", Rgb = "0, 71, 171", Name = "Кобальт синий" },
                new ColorItem { Color = "#324ab2", Rgb = "50, 74, 178", Name = "Фиолетово-синий Крайола" },
                new ColorItem { Color = "#2a52be", Rgb = "42, 82, 190", Name = "Синяя лазурь" },
                new ColorItem { Color = "#4169e1", Rgb = "65, 105, 225", Name = "Королевский синий" },
                new ColorItem { Color = "#1f75fe", Rgb = "31, 117, 254", Name = "Синий Крайола" }

            };
            AccentualColorGrid.ItemsSource = itemsAccentualColor;

            var itemsSuccessColor = new List<ColorItem>
            {
                new ColorItem { Color = "#34c924", Rgb = "52, 201, 36", Name = "Вердепомовый" },
                new ColorItem { Color = "#32cd32", Rgb = "50, 205, 50", Name = "Лаймово-зелёный" },
                new ColorItem { Color = "#00ff00", Rgb = "0, 255, 0", Name = "Лайм" },
                new ColorItem { Color = "#66ff00", Rgb = "102, 255, 0", Name = "Ярко-зелёный" },
                new ColorItem { Color = "#7cfc00", Rgb = "124, 252, 0", Name = "Зелёная лужайка" },
                new ColorItem { Color = "#7fff00", Rgb = "127, 255, 0", Name = "Шартрёз" },
                new ColorItem { Color = "#4cbb17", Rgb = "76, 187, 23", Name = "Ирландский зелёный" },
                new ColorItem { Color = "#03c03c", Rgb = "3, 192, 60", Name = "Тёмный пастельно-зелёный" },
                new ColorItem { Color = "#0bda51", Rgb = "11, 218, 81", Name = "Малахитовый" },
                new ColorItem { Color = "#76ff7a", Rgb = "118, 255, 122", Name = "Кричащий зелёный" },
                new ColorItem { Color = "#00ff7f", Rgb = "0, 255, 127", Name = "Весенне-зелёный" }

            };
            SuccessColorGrid.ItemsSource = itemsSuccessColor;

            var itemsMistakeColor = new List<ColorItem>
            {
                new ColorItem { Color = "#a5260a", Rgb = "165, 38, 10", Name = "Бисмарк-фуриозо" },
                new ColorItem { Color = "#a91d11", Rgb = "169, 29, 17", Name = "Глубокий красно-оранжевый" },
                new ColorItem { Color = "#b00000", Rgb = "176, 0, 0", Name = "Бордо" },
                new ColorItem { Color = "#cc0605", Rgb = "204, 6, 5", Name = "Транспортный красный" },
                new ColorItem { Color = "#f13a13", Rgb = "241, 58, 19", Name = "Яркий красно-оранжевый" },
                new ColorItem { Color = "#f54021", Rgb = "245, 64, 33", Name = "Транспортный оранжевый" },
                new ColorItem { Color = "#a12312", Rgb = "161, 35, 18", Name = "Томатно-красный" },
                new ColorItem { Color = "#a52019", Rgb = "165, 32, 25", Name = "Сигнальный красный" },
                new ColorItem { Color = "#a2231d", Rgb = "162, 35, 29", Name = "Карминно-красный" },
                new ColorItem { Color = "#af2b1e", Rgb = "175, 43, 30", Name = "Огненно-красный" },
                new ColorItem { Color = "#b32821", Rgb = "179, 40, 33", Name = "Кораллово-красный" }

            };
            MistakeColorGrid.ItemsSource = itemsMistakeColor;

            var itemsInfoColor = new List<ColorItem>
            {
                new ColorItem { Color = "#e5be01", Rgb = "229, 190, 1", Name = "Сигнальный жёлтый" },
                new ColorItem { Color = "#f4c800", Rgb = "244, 200, 0", Name = "Яркий зеленовато-жёлтый" },
                new ColorItem { Color = "#ffcc00", Rgb = "255, 204, 0", Name = "Цвет Яндекса" },
                new ColorItem { Color = "#ffbf00", Rgb = "255, 191, 0", Name = "Янтарный" },
                new ColorItem { Color = "#ffba00", Rgb = "255, 186, 0", Name = "Отборный жёлтый" },
                new ColorItem { Color = "#ffb300", Rgb = "255, 179, 0", Name = "Ярко-жёлтый" },
                new ColorItem { Color = "#f4c430", Rgb = "244, 196, 48", Name = "Шафрановый" },
                new ColorItem { Color = "#ffcf40", Rgb = "255, 207, 64", Name = "Блестящий жёлтый" },
                new ColorItem { Color = "#ffcf48", Rgb = "255, 205, 72", Name = "Восход солнца" },
                new ColorItem { Color = "#f5d033", Rgb = "245, 208, 51", Name = "Шафраново-жёлтый" },
                new ColorItem { Color = "#efd334", Rgb = "239, 211, 52", Name = "Грушевый" }

            };
            InfoColorGrid.ItemsSource = itemsInfoColor;
        }
        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ThemeComboBox.SelectedItem is ComboBoxItem item && item.Content is string themeName)
            {
                CurrentThemeLabel.Text = themeName;
            }
        }
    }
}