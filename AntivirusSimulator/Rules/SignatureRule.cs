using System.Text;
using System.Threading.Tasks;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Rules
{
    /// <summary>
    /// İmza tabanlı tarama kuralı.
    /// KALITIM (Inheritance) örneği: BaseScannerRule'dan türetilmiştir.
    /// ÇOK BİÇİMLİLİK (Polymorphism): ExecuteScanAsync metodunu kendi şekilde uygular.
    /// </summary>
    public class SignatureRule : BaseScannerRule
    {
        // İmza servisi referansı - Dependency Injection
        private readonly Interfaces.ISignatureService _signatureService;

        // EICAR test string'i - Standart antivirüs test deseni
        // Bu string zararlı değildir, sadece antivirüs test amaçlıdır.
        private const string EICAR_TEST_STRING = "X5O!P%@AP[4\\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*";

        /// <summary>
        /// Kapsülleme: Özellikler readonly veya private set ile korunur
        /// </summary>
        public override string RuleName => "İmza Taraması";
        public override string Description => "Dosya içeriğinde bilinen zararlı yazılım imzalarını arar";

        /// <summary>
        /// Constructor - Dependency Injection ile servis alır
        /// </summary>
        public SignatureRule(Interfaces.ISignatureService signatureService)
        {
            _signatureService = signatureService ?? throw new ArgumentNullException(nameof(signatureService));
        }

        /// <summary>
        /// İmza tabanlı tarama işlemini gerçekleştirir.
        /// Dosya içeriğinde tanımlı imzaları arar.
        /// </summary>
        protected override async Task<RuleMatchResult?> ExecuteScanAsync(string filePath, byte[] fileContent, string fileHash)
        {
            // İçeriği string'e dönüştür
            string content = BytesToString(fileContent);

            // Önce EICAR test string'ini kontrol et (case-insensitive değil, tam eşleşme)
            if (content.Contains(EICAR_TEST_STRING))
            {
                return new RuleMatchResult
                {
                    ThreatName = "EICAR-Test-File",
                    ThreatLevel = 1, // Test dosyası, düşük tehdit seviyesi
                    DetectionType = DetectionType.Signature,
                    AdditionalInfo = "EICAR standart antivirüs test dosyası tespit edildi"
                };
            }

            // İmza listesini al ve her birini kontrol et
            var signatures = _signatureService.GetSignatures();
            
            foreach (var signature in signatures)
            {
                // Aktif olmayan imzaları atla
                if (!signature.IsActive)
                    continue;

                // İmza desenini dosya içeriğinde ara
                if (ContainsPattern(content, signature.Pattern))
                {
                    return new RuleMatchResult
                    {
                        ThreatName = signature.Name,
                        ThreatLevel = signature.ThreatLevel,
                        DetectionType = DetectionType.Signature,
                        AdditionalInfo = $"Kategori: {signature.Category} - {signature.Description}"
                    };
                }
            }

            // Eşleşme bulunamadı
            return null;
        }

        /// <summary>
        /// İmza verilerini yeniden yükler
        /// </summary>
        public override async Task ReloadAsync()
        {
            await _signatureService.LoadSignaturesAsync();
        }

        /// <summary>
        /// Belirtilen deseni içerikte arar.
        /// Büyük/küçük harf duyarsız arama yapar.
        /// </summary>
        private bool ContainsPattern(string content, string pattern)
        {
            if (string.IsNullOrEmpty(pattern))
                return false;

            return content.Contains(pattern, StringComparison.OrdinalIgnoreCase);
        }
    }
}
