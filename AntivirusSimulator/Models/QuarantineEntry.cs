using System;

namespace AntivirusSimulator.Models
{
    /// <summary>
    /// Karantina girişi modeli.
    /// Karantinaya alınan dosyaların bilgilerini saklar.
    /// </summary>
    public class QuarantineEntry
    {
        // Benzersiz karantina kimliği
        public string Id { get; set; } = Guid.NewGuid().ToString();

        // Orijinal dosya yolu
        public string OriginalPath { get; set; } = string.Empty;

        // Orijinal dosya adı
        public string OriginalFileName { get; set; } = string.Empty;

        // Karantinadaki dosya yolu
        public string QuarantinePath { get; set; } = string.Empty;

        // Tespit edilen tehdit adı
        public string ThreatName { get; set; } = string.Empty;

        // Dosyanın SHA-256 hash değeri
        public string FileHash { get; set; } = string.Empty;

        // Dosya boyutu
        public long FileSize { get; set; }

        // Karantinaya alınma tarihi
        public DateTime QuarantineDate { get; set; }

        // Tehdit seviyesi
        public int ThreatLevel { get; set; }

        // Notlar
        public string? Notes { get; set; }

        /// <summary>
        /// ScanResult'tan QuarantineEntry oluşturur
        /// </summary>
        public static QuarantineEntry FromScanResult(ScanResult result, string quarantinePath)
        {
            return new QuarantineEntry
            {
                OriginalPath = result.FilePath,
                OriginalFileName = result.FileName,
                QuarantinePath = quarantinePath,
                ThreatName = result.DetectedThreatName ?? "Bilinmeyen Tehdit",
                FileHash = result.FileHash ?? string.Empty,
                FileSize = result.FileSize,
                QuarantineDate = DateTime.Now,
                ThreatLevel = result.ThreatLevel
            };
        }

        /// <summary>
        /// Boyutu okunabilir formatta döndürür
        /// </summary>
        public string GetFormattedSize()
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = FileSize;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        public override string ToString()
        {
            return $"{OriginalFileName} - {ThreatName} ({QuarantineDate:dd.MM.yyyy HH:mm})";
        }
    }
}
