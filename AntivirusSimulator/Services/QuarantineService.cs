using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Services
{
    /// <summary>
    /// Karantina servisi implementasyonu.
    /// Şüpheli dosyaları güvenli bir klasöre taşır ve yönetir.
    /// </summary>
    public class QuarantineService : IQuarantineService
    {
        // Karantina girişleri listesi
        private readonly List<QuarantineEntry> _entries = new List<QuarantineEntry>();
        private readonly object _lock = new object();

        // Bağımlılıklar
        private readonly ILogService _logService;
        private readonly AppSettings _settings;

        // Karantina veri dosyası yolu
        private string QuarantineDataFile => Path.Combine(_settings.QuarantinePath, "quarantine_data.json");

        // Karantina değiştiğinde tetiklenen olay
        public event EventHandler? OnQuarantineChanged;

        /// <summary>
        /// Constructor
        /// </summary>
        public QuarantineService(ILogService logService)
        {
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
            _settings = AppSettings.Instance;
            _settings.EnsureDirectoriesExist();
        }

        /// <summary>
        /// Dosyayı karantinaya alır
        /// </summary>
        public async Task<QuarantineEntry?> QuarantineFileAsync(ScanResult scanResult)
        {
            try
            {
                // Dosya mevcut mu?
                if (!File.Exists(scanResult.FilePath))
                {
                    _logService.Error("Karantina", "Dosya bulunamadı", scanResult.FilePath);
                    return null;
                }

                // Benzersiz karantina dosya adı oluştur
                string quarantineFileName = GenerateQuarantineFileName(scanResult.FileName);
                string quarantinePath = Path.Combine(_settings.QuarantinePath, quarantineFileName);

                // Dosyayı karantinaya taşı
                File.Move(scanResult.FilePath, quarantinePath);

                // Karantina girişi oluştur
                var entry = QuarantineEntry.FromScanResult(scanResult, quarantinePath);

                lock (_lock)
                {
                    _entries.Add(entry);
                }

                // Değişiklikleri kaydet
                await SaveAsync();

                // Scan result'ı güncelle
                scanResult.IsQuarantined = true;
                scanResult.QuarantinePath = quarantinePath;

                _logService.Info("Karantina", $"Dosya karantinaya alındı: {scanResult.FileName}", scanResult.FilePath);

                OnQuarantineChanged?.Invoke(this, EventArgs.Empty);

                return entry;
            }
            catch (Exception ex)
            {
                _logService.Error("Karantina", "Karantinaya alma hatası", scanResult.FilePath, ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Dosyayı orijinal konumuna geri yükler
        /// </summary>
        public async Task<bool> RestoreFileAsync(QuarantineEntry entry)
        {
            try
            {
                // Karantina dosyası mevcut mu?
                if (!File.Exists(entry.QuarantinePath))
                {
                    _logService.Error("Karantina", "Karantina dosyası bulunamadı", entry.QuarantinePath);
                    return false;
                }

                // Orijinal klasör mevcut mu?
                string? originalDir = Path.GetDirectoryName(entry.OriginalPath);
                if (!string.IsNullOrEmpty(originalDir) && !Directory.Exists(originalDir))
                {
                    Directory.CreateDirectory(originalDir);
                }

                // Orijinal konumda aynı isimde dosya var mı?
                string restorePath = entry.OriginalPath;
                if (File.Exists(restorePath))
                {
                    // Yeni isim oluştur
                    string dir = Path.GetDirectoryName(restorePath)!;
                    string name = Path.GetFileNameWithoutExtension(restorePath);
                    string ext = Path.GetExtension(restorePath);
                    restorePath = Path.Combine(dir, $"{name}_restored_{DateTime.Now:yyyyMMddHHmmss}{ext}");
                }

                // Dosyayı geri taşı
                File.Move(entry.QuarantinePath, restorePath);

                // Karantina listesinden kaldır
                lock (_lock)
                {
                    _entries.Remove(entry);
                }

                await SaveAsync();

                _logService.Warning("Karantina", $"Dosya geri yüklendi: {entry.OriginalFileName} -> {restorePath}");

                OnQuarantineChanged?.Invoke(this, EventArgs.Empty);

                return true;
            }
            catch (Exception ex)
            {
                _logService.Error("Karantina", "Geri yükleme hatası", entry.OriginalPath, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Karantinadaki dosyayı kalıcı olarak siler
        /// </summary>
        public async Task<bool> DeleteFileAsync(QuarantineEntry entry)
        {
            try
            {
                // Karantina dosyasını sil
                if (File.Exists(entry.QuarantinePath))
                {
                    File.Delete(entry.QuarantinePath);
                }

                // Listeden kaldır
                lock (_lock)
                {
                    _entries.Remove(entry);
                }

                await SaveAsync();

                _logService.Info("Karantina", $"Dosya kalıcı olarak silindi: {entry.OriginalFileName}");

                OnQuarantineChanged?.Invoke(this, EventArgs.Empty);

                return true;
            }
            catch (Exception ex)
            {
                _logService.Error("Karantina", "Silme hatası", entry.OriginalPath, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Tüm karantina girişlerini getirir
        /// </summary>
        public IReadOnlyList<QuarantineEntry> GetAllEntries()
        {
            lock (_lock)
            {
                return _entries.ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Karantina verilerini dosyadan yükler
        /// </summary>
        public async Task LoadAsync()
        {
            try
            {
                if (!File.Exists(QuarantineDataFile))
                {
                    _logService.Info("Karantina", "Karantina veri dosyası bulunamadı, yeni oluşturulacak");
                    return;
                }

                string json = await File.ReadAllTextAsync(QuarantineDataFile);
                var entries = JsonConvert.DeserializeObject<List<QuarantineEntry>>(json);

                if (entries != null)
                {
                    lock (_lock)
                    {
                        _entries.Clear();
                        
                        // Sadece dosyası hala mevcut olan girişleri ekle
                        foreach (var entry in entries)
                        {
                            if (File.Exists(entry.QuarantinePath))
                            {
                                _entries.Add(entry);
                            }
                        }
                    }

                    _logService.Info("Karantina", $"{_entries.Count} karantina girişi yüklendi");
                }
            }
            catch (Exception ex)
            {
                _logService.Error("Karantina", "Veri yükleme hatası", null, ex.Message);
            }
        }

        /// <summary>
        /// Karantina verilerini dosyaya kaydeder
        /// </summary>
        public async Task SaveAsync()
        {
            try
            {
                List<QuarantineEntry> entriesToSave;
                lock (_lock)
                {
                    entriesToSave = _entries.ToList();
                }

                string json = JsonConvert.SerializeObject(entriesToSave, Formatting.Indented);
                await File.WriteAllTextAsync(QuarantineDataFile, json);
            }
            catch (Exception ex)
            {
                _logService.Error("Karantina", "Veri kaydetme hatası", null, ex.Message);
            }
        }

        /// <summary>
        /// Karantina klasörünün toplam boyutunu hesaplar
        /// </summary>
        public long GetTotalQuarantineSize()
        {
            try
            {
                if (!Directory.Exists(_settings.QuarantinePath))
                    return 0;

                var dir = new DirectoryInfo(_settings.QuarantinePath);
                return dir.GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Benzersiz karantina dosya adı oluşturur
        /// </summary>
        private string GenerateQuarantineFileName(string originalFileName)
        {
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string guid = Guid.NewGuid().ToString("N").Substring(0, 8);
            string safeName = SanitizeFileName(originalFileName);
            
            return $"{timestamp}_{guid}_{safeName}.quarantine";
        }

        /// <summary>
        /// Dosya adından geçersiz karakterleri temizler
        /// </summary>
        private string SanitizeFileName(string fileName)
        {
            char[] invalidChars = Path.GetInvalidFileNameChars();
            string result = new string(fileName.Where(c => !invalidChars.Contains(c)).ToArray());
            
            // Maksimum uzunluk kontrolü
            if (result.Length > 50)
                result = result.Substring(0, 50);
            
            return result;
        }
    }
}
