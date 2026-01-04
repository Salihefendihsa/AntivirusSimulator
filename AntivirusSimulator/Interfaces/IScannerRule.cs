using System.Threading.Tasks;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Interfaces
{
    /// <summary>
    /// Tarayıcı kuralı arayüzü (Interface).
    /// Bu arayüz, farklı tarama stratejilerinin uygulanmasını sağlar.
    /// Çok biçimlilik (Polymorphism) prensibi: Her kural sınıfı bu arayüzü kendi şekilde uygular.
    /// </summary>
    public interface IScannerRule
    {
        /// <summary>
        /// Kuralın adı
        /// </summary>
        string RuleName { get; }

        /// <summary>
        /// Kuralın açıklaması
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Kuralın aktif olup olmadığı
        /// </summary>
        bool IsEnabled { get; set; }

        /// <summary>
        /// Dosya içeriğini tarar ve eşleşme varsa tehdit adını döndürür.
        /// Eşleşme yoksa null döner.
        /// </summary>
        /// <param name="filePath">Dosya yolu</param>
        /// <param name="fileContent">Dosya içeriği (stream ile okunmuş)</param>
        /// <param name="fileHash">Dosyanın SHA-256 hash değeri</param>
        /// <returns>Tarama sonucu (eşleşme varsa tehdit bilgisi, yoksa null)</returns>
        Task<RuleMatchResult?> ScanAsync(string filePath, byte[] fileContent, string fileHash);

        /// <summary>
        /// Kural verilerini yeniden yükler (örn: imza güncellemesi)
        /// </summary>
        Task ReloadAsync();
    }

    /// <summary>
    /// Kural eşleşme sonucu
    /// </summary>
    public class RuleMatchResult
    {
        // Tespit edilen tehdit adı
        public string ThreatName { get; set; } = string.Empty;

        // Tehdit seviyesi (1-10)
        public int ThreatLevel { get; set; }

        // Tespit türü
        public DetectionType DetectionType { get; set; }

        // Ek bilgi
        public string? AdditionalInfo { get; set; }
    }
}
