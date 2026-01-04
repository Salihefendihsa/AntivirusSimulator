using System.Text;
using System.Threading.Tasks;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Rules
{
    /// <summary>
    /// Temel tarayıcı kuralı soyut sınıfı.
    /// KALITIM (Inheritance) ve SOYUTLAMA (Abstraction) örneği.
    /// Bu sınıf, tüm tarama kuralları için ortak davranışları tanımlar.
    /// Alt sınıflar sadece özgün tarama mantığını uygular.
    /// </summary>
    public abstract class BaseScannerRule : IScannerRule
    {
        // Kural adı - alt sınıflar tarafından belirlenir
        public abstract string RuleName { get; }

        // Kural açıklaması - alt sınıflar tarafından belirlenir
        public abstract string Description { get; }

        // Kuralın aktif durumu - kapsülleme ile korunur
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// Ana tarama metodu - Template Method Pattern.
        /// Ortak işlemleri burada yapar, özgün taramayı alt sınıflara bırakır.
        /// </summary>
        public async Task<RuleMatchResult?> ScanAsync(string filePath, byte[] fileContent, string fileHash)
        {
            // Kural devre dışıysa tarama yapma
            if (!IsEnabled)
                return null;

            // İçerik kontrolü
            if (fileContent == null || fileContent.Length == 0)
                return null;

            // Alt sınıfın özgün tarama mantığını çağır
            return await ExecuteScanAsync(filePath, fileContent, fileHash);
        }

        /// <summary>
        /// Alt sınıfların uygulaması gereken özgün tarama metodu.
        /// Bu soyut metod, çok biçimliliği (polymorphism) sağlar.
        /// </summary>
        protected abstract Task<RuleMatchResult?> ExecuteScanAsync(string filePath, byte[] fileContent, string fileHash);

        /// <summary>
        /// Kural verilerini yeniden yükle - varsayılan olarak boş
        /// </summary>
        public virtual Task ReloadAsync()
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Byte dizisini string'e dönüştürür (UTF-8)
        /// </summary>
        protected string BytesToString(byte[] bytes)
        {
            try
            {
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                // UTF-8 başarısız olursa ASCII dene
                return Encoding.ASCII.GetString(bytes);
            }
        }

        public override string ToString()
        {
            return $"{RuleName} - {(IsEnabled ? "Aktif" : "Devre Dışı")}";
        }
    }
}
