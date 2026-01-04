using AntivirusSimulator.Models;

namespace AntivirusSimulator.Interfaces
{
    /// <summary>
    /// İmza yönetim servisi arayüzü.
    /// Open/Closed Principle (OCP): Genişletmeye açık, değişikliğe kapalı.
    /// </summary>
    public interface ISignatureService
    {
        /// <summary>
        /// İmza tanımlarını yükler
        /// </summary>
        Task<bool> LoadSignaturesAsync();

        /// <summary>
        /// Hash kara listesini yükler
        /// </summary>
        Task<bool> LoadHashBlacklistAsync();

        /// <summary>
        /// Tüm imzaları getirir
        /// </summary>
        IReadOnlyList<SignatureDefinition> GetSignatures();

        /// <summary>
        /// Tüm kara liste hashlerini getirir
        /// </summary>
        IReadOnlyList<HashDefinition> GetHashBlacklist();

        /// <summary>
        /// Yeni imza ekler
        /// </summary>
        void AddSignature(SignatureDefinition signature);

        /// <summary>
        /// Yeni hash ekler
        /// </summary>
        void AddHash(HashDefinition hash);

        /// <summary>
        /// İmza siler
        /// </summary>
        void RemoveSignature(string id);

        /// <summary>
        /// Hash siler
        /// </summary>
        void RemoveHash(string hash);

        /// <summary>
        /// Verileri kaydet
        /// </summary>
        Task SaveAsync();

        /// <summary>
        /// Son güncelleme zamanı
        /// </summary>
        DateTime LastUpdateTime { get; }

        /// <summary>
        /// Versiyon bilgisi
        /// </summary>
        string Version { get; }
    }
}
