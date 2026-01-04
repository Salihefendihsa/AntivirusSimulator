using System;

namespace AntivirusSimulator.Models
{
    /// <summary>
    /// Uygulama ayarları modeli.
    /// Singleton pattern - uygulama genelinde tek bir ayar örneği kullanılır.
    /// </summary>
    public class AppSettings
    {
        // Singleton instance
        private static AppSettings? _instance;
        private static readonly object _lock = new object();

        // Singleton erişimi (thread-safe)
        public static AppSettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new AppSettings();
                    }
                }
                return _instance;
            }
        }

        // Private constructor - Singleton pattern
        private AppSettings()
        {
            // Varsayılan değerleri ayarla
            QuarantinePath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AntivirusSimulator", "Quarantine");
            
            LogPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AntivirusSimulator", "Logs");
            
            SignaturesPath = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "Data", "signatures.json");
            
            HashBlacklistPath = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "Data", "hash_blacklist.json");
        }

        // Karantina klasörü yolu
        public string QuarantinePath { get; set; }

        // Log klasörü yolu
        public string LogPath { get; set; }

        // İmza dosyası yolu
        public string SignaturesPath { get; set; }

        // Hash kara listesi dosyası yolu
        public string HashBlacklistPath { get; set; }

        // Maksimum dosya boyutu (tarama için, MB cinsinden)
        public int MaxFileSizeMB { get; set; } = 100;

        // Eşzamanlı tarama thread sayısı
        public int MaxParallelScans { get; set; } = 4;

        // Log dosyasına yazılsın mı?
        public bool EnableFileLogging { get; set; } = true;

        // Debug modu aktif mi?
        public bool DebugMode { get; set; } = false;

        // Otomatik karantina (şüpheli dosyalar otomatik karantinaya alınsın mı?)
        public bool AutoQuarantine { get; set; } = false;

        // Tarama sırasında atlanacak uzantılar
        public string[] ExcludedExtensions { get; set; } = { ".dll", ".sys", ".exe" };

        /// <summary>
        /// Klasörlerin var olduğundan emin olur
        /// </summary>
        public void EnsureDirectoriesExist()
        {
            if (!System.IO.Directory.Exists(QuarantinePath))
                System.IO.Directory.CreateDirectory(QuarantinePath);
            
            if (!System.IO.Directory.Exists(LogPath))
                System.IO.Directory.CreateDirectory(LogPath);
        }

        /// <summary>
        /// Ayarları varsayılana sıfırlar
        /// </summary>
        public void ResetToDefaults()
        {
            MaxFileSizeMB = 100;
            MaxParallelScans = 4;
            EnableFileLogging = true;
            DebugMode = false;
            AutoQuarantine = false;
            ExcludedExtensions = new[] { ".dll", ".sys", ".exe" };
        }
    }
}
