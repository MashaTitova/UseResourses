using CodingSeb.Localization;
using Lab1.ViewModels;

namespace Lab1.Models
{
    public class DataGridItem : ViewModelBase
    {
        private string _id;
        private string _value;

        public string Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        // Ключ перевода; как только пользователь отредактирует значение — станет null
        public string ValueKey { get; set; }

        public string Value
        {
            get => ValueKey != null ? Loc.Tr(ValueKey) : _value;
            set
            {
                ValueKey = null;
                SetProperty(ref _value, value);
            }
        }

        public void Refresh()
        {
            if (ValueKey != null) OnPropertyChanged(nameof(Value));
        }
    }
}
