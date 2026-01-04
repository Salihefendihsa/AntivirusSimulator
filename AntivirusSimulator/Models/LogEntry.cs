using System;

namespace AntivirusSimulator.Models
{
    /// <summary>
    /// Log seviyesi
    /// </summary>
    public enum LogLevel
    {
        Debug,      // Hata ayıklama bilgisi
        Info,       // Genel bilgi
        Warning,    // Uyarı
        Error,      // Hata
        Critical    // Kritik hata
    }

    /// <summary>
    /// Log giriş modeli.
    /// Uygulama olaylarını kaydetmek için kullanılır.
    /// </summary>
    public class LogEntry
    {
        // Zaman damgası
        public DateTime Timestamp { get; set; }

        // Log seviyesi
        public LogLevel Level { get; set; }

        // Log kategorisi (örn: "Scan", "Quarantine", "System")
        public string Category { get; set; } = string.Empty;

        // Log mesajı
        public string Message { get; set; } = string.Empty;

        // İlişkili dosya yolu (varsa)
        public string? FilePath { get; set; }

        // Ek detaylar (varsa)
        public string? Details { get; set; }

        /// <summary>
        /// Yeni bir log girişi oluşturur
        /// </summary>
        public static LogEntry Create(LogLevel level, string category, string message, 
            string? filePath = null, string? details = null)
        {
            return new LogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Category = category,
                Message = message,
                FilePath = filePath,
                Details = details
            };
        }

        /// <summary>
        /// Log seviyesi rengini döndürür
        /// </summary>
        public System.Drawing.Color GetLevelColor()
        {
            return Level switch
            {
                LogLevel.Debug => System.Drawing.Color.Gray,
                LogLevel.Info => System.Drawing.Color.Blue,
                LogLevel.Warning => System.Drawing.Color.Orange,
                LogLevel.Error => System.Drawing.Color.Red,
                LogLevel.Critical => System.Drawing.Color.DarkRed,
                _ => System.Drawing.Color.Black
            };
        }

        /// <summary>
        /// CSV formatında satır döndürür
        /// </summary>
        public string ToCsvLine()
        {
            string safeMessage = Message.Replace("\"", "\"\"");
            string safeDetails = (Details ?? "").Replace("\"", "\"\"");
            return $"\"{Timestamp:yyyy-MM-dd HH:mm:ss}\",\"{Level}\",\"{Category}\",\"{safeMessage}\",\"{FilePath ?? ""}\",\"{safeDetails}\"";
        }

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] [{Level}] [{Category}] {Message}";
        }
    }
}
