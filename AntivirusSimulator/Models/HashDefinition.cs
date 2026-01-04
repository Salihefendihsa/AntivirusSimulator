using System;

namespace AntivirusSimulator.Models
{
    /// <summary>
    /// Hash tanımı modeli.
    /// Bilinen zararlı dosyaların SHA-256 hash değerlerini içerir.
    /// </summary>
    public class HashDefinition
    {
        // SHA-256 hash değeri (64 karakter hex string)
        public string Hash { get; set; } = string.Empty;

        // Zararlı yazılım adı
        public string MalwareName { get; set; } = string.Empty;

        // Açıklama
        public string Description { get; set; } = string.Empty;

        // Tehdit seviyesi (1-10)
        public int ThreatLevel { get; set; }

        // Ekleme tarihi
        public DateTime DateAdded { get; set; }

        // Hash'in geçerli olup olmadığını kontrol eder
        public bool IsValid()
        {
            // SHA-256 hash 64 karakter uzunluğunda olmalı
            return !string.IsNullOrWhiteSpace(Hash) &&
                   Hash.Length == 64 &&
                   !string.IsNullOrWhiteSpace(MalwareName);
        }

        public override string ToString()
        {
            return $"{MalwareName} - {Hash.Substring(0, 16)}...";
        }
    }
}
