using AntivirusSimulator.Models;

namespace AntivirusSimulator.Interfaces
{
    /// <summary>
    /// Log servisi arayüzü.
    /// Dependency Inversion Principle (DIP) uygulaması:
    /// Yüksek seviyeli modüller düşük seviyeli modüllere değil, soyutlamalara bağlıdır.
    /// </summary>
    public interface ILogService
    {
        /// <summary>
        /// Log kaydı ekler
        /// </summary>
        void Log(LogLevel level, string category, string message, string? filePath = null, string? details = null);

        /// <summary>
        /// Bilgi logu
        /// </summary>
        void Info(string category, string message, string? filePath = null);

        /// <summary>
        /// Uyarı logu
        /// </summary>
        void Warning(string category, string message, string? filePath = null);

        /// <summary>
        /// Hata logu
        /// </summary>
        void Error(string category, string message, string? filePath = null, string? details = null);

        /// <summary>
        /// Tüm logları getirir
        /// </summary>
        IReadOnlyList<LogEntry> GetAllLogs();

        /// <summary>
        /// Kategoriye göre logları filtreler
        /// </summary>
        IReadOnlyList<LogEntry> GetLogsByCategory(string category);

        /// <summary>
        /// Logları temizler
        /// </summary>
        void ClearLogs();

        /// <summary>
        /// Logları dosyaya kaydet
        /// </summary>
        void SaveToFile(string filePath);

        /// <summary>
        /// Yeni log eklendiğinde tetiklenen olay
        /// </summary>
        event EventHandler<LogEntry>? OnLogAdded;
    }
}
