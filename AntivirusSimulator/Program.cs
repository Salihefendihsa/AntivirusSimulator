using System;
using System.Windows.Forms;

namespace AntivirusSimulator
{
    /// <summary>
    /// Uygulama giriş noktası.
    /// Program sınıfı, uygulamanın başlatılmasından sorumludur.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Uygulama yapılandırması
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            // Yüksek DPI desteği
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            // Hata yakalama - Exception Handling
            Application.ThreadException += (sender, e) =>
            {
                MessageBox.Show(
                    $"Beklenmeyen bir hata oluştu:\n\n{e.Exception.Message}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show(
                    $"Kritik hata:\n\n{ex?.Message}",
                    "Kritik Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            // Ana formu başlat
            Application.Run(new Forms.MainForm());
        }
    }
}
