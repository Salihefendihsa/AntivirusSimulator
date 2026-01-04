using System.Threading.Tasks;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Rules
{
    /// <summary>
    /// Hash tabanlı tarama kuralı.
    /// KALITIM (Inheritance) örneği: BaseScannerRule'dan türetilmiştir.
    /// ÇOK BİÇİMLİLİK (Polymorphism): ExecuteScanAsync metodunu kendi şekilde uygular.
    /// 
    /// Bu kural, dosyanın SHA-256 hash değerini hesaplayıp,
    /// bilinen zararlı yazılım hash'leriyle karşılaştırır.
    /// </summary>
    public class HashRule : BaseScannerRule
    {
        // İmza servisi referansı
        private readonly ISignatureService _signatureService;

        public override string RuleName => "Hash Taraması";
        public override string Description => "Dosya hash değerini kara liste ile karşılaştırır";

        /// <summary>
        /// Constructor - Dependency Injection
        /// </summary>
        public HashRule(ISignatureService signatureService)
        {
            _signatureService = signatureService ?? throw new ArgumentNullException(nameof(signatureService));
        }

        /// <summary>
        /// Hash tabanlı tarama işlemini gerçekleştirir.
        /// Dosyanın hash değerini kara listedeki değerlerle karşılaştırır.
        /// </summary>
        protected override async Task<RuleMatchResult?> ExecuteScanAsync(string filePath, byte[] fileContent, string fileHash)
        {
            // Hash değeri yoksa tarama yapılamaz
            if (string.IsNullOrEmpty(fileHash))
                return null;

            // Kara listeyi al
            var blacklist = _signatureService.GetHashBlacklist();

            // Her hash'i kontrol et
            foreach (var hashDef in blacklist)
            {
                // Hash karşılaştırması (case-insensitive)
                if (string.Equals(fileHash, hashDef.Hash, StringComparison.OrdinalIgnoreCase))
                {
                    return new RuleMatchResult
                    {
                        ThreatName = hashDef.MalwareName,
                        ThreatLevel = hashDef.ThreatLevel,
                        DetectionType = DetectionType.Hash,
                        AdditionalInfo = $"Hash eşleşmesi: {hashDef.Description}"
                    };
                }
            }

            // Eşleşme bulunamadı
            return null;
        }

        /// <summary>
        /// Hash kara listesini yeniden yükler
        /// </summary>
        public override async Task ReloadAsync()
        {
            await _signatureService.LoadHashBlacklistAsync();
        }
    }
}
