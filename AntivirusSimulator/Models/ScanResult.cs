using System;

namespace AntivirusSimulator.Models
{
    /// <summary>
    /// Tarama sonucu durumları
    /// </summary>
    public enum ScanStatus
    {
        // Dosya temiz, tehdit bulunamadı
        Clean,
        
        // Şüpheli içerik tespit edildi
        Suspicious,
        
        // Dosya okunamadı (erişim hatası vb.)
        Error,
        
        // Tarama atlandı
        Skipped
    }

    /// <summary>
    /// Tespit türü
    /// </summary>
    public enum DetectionType
    {
        None,           // Tespit yok
        Signature,      // İmza tabanlı tespit
        Hash,           // Hash tabanlı tespit
        Both            // Her iki yöntemle de tespit
    }

    /// <summary>
    /// Tek bir dosyanın tarama sonucunu temsil eder.
    /// Kapsülleme (Encapsulation) prensibi: Tüm veriler property'ler ile korunmuştur.
    /// </summary>
    public class ScanResult
    {
        // Taranan dosyanın tam yolu
        public string FilePath { get; set; } = string.Empty;

        // Dosya adı
        public string FileName => System.IO.Path.GetFileName(FilePath);

        // Tarama durumu
        public ScanStatus Status { get; set; }

        // Tespit türü
        public DetectionType DetectionType { get; set; }

        // Tespit edilen imza/tehdit adı
        public string? DetectedThreatName { get; set; }

        // Dosyanın SHA-256 hash değeri
        public string? FileHash { get; set; }

        // Dosya boyutu (byte)
        public long FileSize { get; set; }

        // Tarama zamanı
        public DateTime ScanTime { get; set; }

        // Hata mesajı (varsa)
        public string? ErrorMessage { get; set; }

        // Tehdit seviyesi (1-10)
        public int ThreatLevel { get; set; }

        // Karantinaya alındı mı?
        public bool IsQuarantined { get; set; }

        // Karantina yolu (karantinaya alındıysa)
        public string? QuarantinePath { get; set; }

        /// <summary>
        /// Temiz bir tarama sonucu oluşturur
        /// </summary>
        public static ScanResult CreateClean(string filePath, string hash, long size)
        {
            return new ScanResult
            {
                FilePath = filePath,
                Status = ScanStatus.Clean,
                DetectionType = DetectionType.None,
                FileHash = hash,
                FileSize = size,
                ScanTime = DateTime.Now
            };
        }

        /// <summary>
        /// Şüpheli dosya sonucu oluşturur
        /// </summary>
        public static ScanResult CreateSuspicious(string filePath, string hash, long size, 
            string threatName, DetectionType detectionType, int threatLevel)
        {
            return new ScanResult
            {
                FilePath = filePath,
                Status = ScanStatus.Suspicious,
                DetectionType = detectionType,
                DetectedThreatName = threatName,
                FileHash = hash,
                FileSize = size,
                ScanTime = DateTime.Now,
                ThreatLevel = threatLevel
            };
        }

        /// <summary>
        /// Hatalı tarama sonucu oluşturur
        /// </summary>
        public static ScanResult CreateError(string filePath, string errorMessage)
        {
            return new ScanResult
            {
                FilePath = filePath,
                Status = ScanStatus.Error,
                DetectionType = DetectionType.None,
                ErrorMessage = errorMessage,
                ScanTime = DateTime.Now
            };
        }

        /// <summary>
        /// Durum rengini döndürür (UI için)
        /// </summary>
        public System.Drawing.Color GetStatusColor()
        {
            return Status switch
            {
                ScanStatus.Clean => System.Drawing.Color.Green,
                ScanStatus.Suspicious => System.Drawing.Color.Red,
                ScanStatus.Error => System.Drawing.Color.Orange,
                ScanStatus.Skipped => System.Drawing.Color.Gray,
                _ => System.Drawing.Color.Black
            };
        }

        /// <summary>
        /// Durum metnini döndürür
        /// </summary>
        public string GetStatusText()
        {
            return Status switch
            {
                ScanStatus.Clean => "Temiz ✓",
                ScanStatus.Suspicious => $"Şüpheli ⚠ ({DetectedThreatName})",
                ScanStatus.Error => $"Hata: {ErrorMessage}",
                ScanStatus.Skipped => "Atlandı",
                _ => "Bilinmiyor"
            };
        }

        public override string ToString()
        {
            return $"[{Status}] {FileName} - {GetStatusText()}";
        }
    }
}
