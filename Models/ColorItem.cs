using CodingSeb.Localization;
using Lab1.ViewModels;

namespace Lab1.Models
{
    public class ColorItem : ViewModelBase
    {
        public string Color { get; set; }
        public string Rgb { get; set; }
        public string NameKey { get; set; }

        public string Name => Loc.Tr(NameKey);

        public void Refresh() => OnPropertyChanged(nameof(Name));
    }
}
