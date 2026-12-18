using CodingSeb.Localization;
using CodingSeb.Localization.Loaders;
using Lab1.Services;
using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Lab1
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += (s, args) =>
            {
                MessageBox.Show(args.Exception.ToString(), "Ошибка при запуске");
                args.Handled = true;
            };

            try
            {
                LocalizationService.Initialize();
                LocalizationLoader.Instance.AddTranslation("app.title", "Lab 1-3", "en");

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Ошибка инициализации локализации");
            }

            base.OnStartup(e);
        }

    }
}
