using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Services
{
    /// <summary>
    /// Log servisi implementasyonu.
    /// ILogService arayüzünü uygular.
    /// Hem bellek içi hem de dosya tabanlı loglama yapar.
    /// </summary>
    public class LogService : ILogService
    {
        // Log kayıtlarını tutan liste - thread-safe için lock kullanılır
        private readonly List<LogEntry> _logs = new List<LogEntry>();
        private readonly object _lock = new object();

        // Ayarlar referansı
        private readonly AppSettings _settings;

        // Yeni log eklendiğinde tetiklenen olay
        public event EventHandler<LogEntry>? OnLogAdded;

        /// <summary>
        /// Constructor
        /// </summary>
        public LogService()
        {
            _settings = AppSettings.Instance;
            _settings.EnsureDirectoriesExist();
        }

        /// <summary>
        /// Genel log ekleme metodu
        /// </summary>
        public void Log(LogLevel level, string category, string message, string? filePath = null, string? details = null)
        {
            var entry = LogEntry.Create(level, category, message, filePath, details);

            lock (_lock)
            {
                _logs.Add(entry);

                // Dosyaya da yaz (eğer etkinse)
                if (_settings.EnableFileLogging)
                {
                    WriteToFile(entry);
                }
            }

            // Olayı tetikle (UI güncellemesi için)
            OnLogAdded?.Invoke(this, entry);
        }

        /// <summary>
        /// Bilgi logu
        /// </summary>
        public void Info(string category, string message, string? filePath = null)
        {
            Log(LogLevel.Info, category, message, filePath);
        }

        /// <summary>
        /// Uyarı logu
        /// </summary>
        public void Warning(string category, string message, string? filePath = null)
        {
            Log(LogLevel.Warning, category, message, filePath);
        }

        /// <summary>
        /// Hata logu
        /// </summary>
        public void Error(string category, string message, string? filePath = null, string? details = null)
        {
            Log(LogLevel.Error, category, message, filePath, details);
        }

        /// <summary>
        /// Tüm logları getirir
        /// </summary>
        public IReadOnlyList<LogEntry> GetAllLogs()
        {
            lock (_lock)
            {
                return _logs.ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Kategoriye göre logları filtreler
        /// </summary>
        public IReadOnlyList<LogEntry> GetLogsByCategory(string category)
        {
            lock (_lock)
            {
                return _logs
                    .Where(l => l.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                    .ToList()
                    .AsReadOnly();
            }
        }

        /// <summary>
        /// Logları temizler
        /// </summary>
        public void ClearLogs()
        {
            lock (_lock)
            {
                _logs.Clear();
            }
        }

        /// <summary>
        /// Logları belirtilen dosyaya kaydeder
        /// </summary>
        public void SaveToFile(string filePath)
        {
            lock (_lock)
            {
                var sb = new StringBuilder();
                
                // CSV başlığı
                sb.AppendLine("\"Zaman\",\"Seviye\",\"Kategori\",\"Mesaj\",\"DosyaYolu\",\"Detaylar\"");
                
                foreach (var log in _logs)
                {
                    sb.AppendLine(log.ToCsvLine());
                }

                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
        }

        /// <summary>
        /// Log'u günlük dosyasına yazar
        /// </summary>
        private void WriteToFile(LogEntry entry)
        {
            try
            {
                string fileName = $"log_{DateTime.Now:yyyy-MM-dd}.csv";
                string fullPath = Path.Combine(_settings.LogPath, fileName);

                // Dosya yoksa başlık ekle
                bool isNewFile = !File.Exists(fullPath);

                using (var writer = new StreamWriter(fullPath, append: true, encoding: Encoding.UTF8))
                {
                    if (isNewFile)
                    {
                        writer.WriteLine("\"Zaman\",\"Seviye\",\"Kategori\",\"Mesaj\",\"DosyaYolu\",\"Detaylar\"");
                    }
                    writer.WriteLine(entry.ToCsvLine());
                }
            }
            catch
            {
                // Log yazma hatası - sessizce devam et
            }
        }
    }
}
