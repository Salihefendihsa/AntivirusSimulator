using System;

namespace AntivirusSimulator.Models
{
    /// <summary>
    /// İmza tanımı modeli.
    /// Zararlı yazılımları tespit etmek için kullanılan imza bilgilerini içerir.
    /// </summary>
    public class SignatureDefinition
    {
        // Benzersiz imza kimliği
        public string Id { get; set; } = string.Empty;

        // İmza adı (örn: "EICAR Test Signature")
        public string Name { get; set; } = string.Empty;

        // Aranacak metin deseni
        public string Pattern { get; set; } = string.Empty;

        // İmza açıklaması
        public string Description { get; set; } = string.Empty;

        // Tehdit seviyesi (1-10 arası)
        public int ThreatLevel { get; set; }

        // İmza kategorisi (örn: "Test", "Trojan", "Worm")
        public string Category { get; set; } = string.Empty;

        // Eklenme tarihi
        public DateTime DateAdded { get; set; }

        // Aktif mi?
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// İmzanın geçerli olup olmadığını kontrol eder
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Id) &&
                   !string.IsNullOrWhiteSpace(Name) &&
                   !string.IsNullOrWhiteSpace(Pattern);
        }

        public override string ToString()
        {
            return $"{Name} (Tehdit Seviyesi: {ThreatLevel})";
        }
    }
}
