using AntivirusSimulator.Models;

namespace AntivirusSimulator.Interfaces
{
    /// <summary>
    /// Karantina servisi arayüzü.
    /// Single Responsibility Principle (SRP): Sadece karantina işlemlerinden sorumlu.
    /// </summary>
    public interface IQuarantineService
    {
        /// <summary>
        /// Dosyayı karantinaya alır
        /// </summary>
        /// <param name="scanResult">Tarama sonucu</param>
        /// <returns>Karantina girişi</returns>
        Task<QuarantineEntry?> QuarantineFileAsync(ScanResult scanResult);

        /// <summary>
        /// Dosyayı orijinal konumuna geri yükler
        /// </summary>
        /// <param name="entry">Karantina girişi</param>
        /// <returns>Başarılı mı?</returns>
        Task<bool> RestoreFileAsync(QuarantineEntry entry);

        /// <summary>
        /// Karantinadaki dosyayı kalıcı olarak siler
        /// </summary>
        /// <param name="entry">Karantina girişi</param>
        /// <returns>Başarılı mı?</returns>
        Task<bool> DeleteFileAsync(QuarantineEntry entry);

        /// <summary>
        /// Tüm karantina girişlerini getirir
        /// </summary>
        IReadOnlyList<QuarantineEntry> GetAllEntries();

        /// <summary>
        /// Karantina verilerini yükler
        /// </summary>
        Task LoadAsync();

        /// <summary>
        /// Karantina verilerini kaydeder
        /// </summary>
        Task SaveAsync();

        /// <summary>
        /// Karantina klasörünün boyutunu hesaplar
        /// </summary>
        long GetTotalQuarantineSize();

        /// <summary>
        /// Karantina değiştiğinde tetiklenen olay
        /// </summary>
        event EventHandler? OnQuarantineChanged;
    }
}
