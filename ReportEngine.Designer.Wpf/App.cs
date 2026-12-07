using System;
using System.Windows;

namespace ReportEngine.Designer.Wpf
{
    public class App : Application
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new App();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var window = new MainWindow();
            if (args.Length > 0 && System.IO.File.Exists(args[0]))
            {
                var path = args[0];
                window.Loaded += (_, __) => window.OpenTemplateFile(path);
            }
            app.Run(window);
        }
    }
}
