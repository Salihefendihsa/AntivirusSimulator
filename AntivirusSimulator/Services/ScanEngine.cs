using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Services
{
    /// <summary>
    /// Tarama ilerleme bilgisi
    /// </summary>
    public class ScanProgress
    {
        public int TotalFiles { get; set; }
        public int ScannedFiles { get; set; }
        public int ThreatsFound { get; set; }
        public int ErrorCount { get; set; }
        public string CurrentFile { get; set; } = string.Empty;
        public double PercentComplete => TotalFiles > 0 ? (double)ScannedFiles / TotalFiles * 100 : 0;
    }

    /// <summary>
    /// Tarama tamamlandı olay argümanları
    /// </summary>
    public class ScanCompletedEventArgs : EventArgs
    {
        public List<ScanResult> Results { get; set; } = new List<ScanResult>();
        public TimeSpan Duration { get; set; }
        public bool WasCancelled { get; set; }
    }

    /// <summary>
    /// Tarama motoru.
    /// Tüm tarama kurallarını çalıştırır ve sonuçları toplar.
    /// Async/await ve CancellationToken desteği ile iptal edilebilir tarama.
    /// </summary>
    public class ScanEngine
    {
        // Kayıtlı tarama kuralları
        private readonly List<IScannerRule> _rules = new List<IScannerRule>();

        // Servisler
        private readonly ILogService _logService;
        private readonly AppSettings _settings;

        // Tarama durumu
        public bool IsScanning { get; private set; }

        // Olaylar
        public event EventHandler<ScanProgress>? OnProgressChanged;
        public event EventHandler<ScanResult>? OnFileScanned;
        public event EventHandler<ScanCompletedEventArgs>? OnScanCompleted;

        /// <summary>
        /// Constructor
        /// </summary>
        public ScanEngine(ILogService logService)
        {
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
            _settings = AppSettings.Instance;
        }

        /// <summary>
        /// Yeni tarama kuralı ekler
        /// </summary>
        public void AddRule(IScannerRule rule)
        {
            if (rule != null && !_rules.Contains(rule))
            {
                _rules.Add(rule);
                _logService.Info("Tarama Motoru", $"Kural eklendi: {rule.RuleName}");
            }
        }

        /// <summary>
        /// Kural kaldırır
        /// </summary>
        public void RemoveRule(IScannerRule rule)
        {
            if (_rules.Remove(rule))
            {
                _logService.Info("Tarama Motoru", $"Kural kaldırıldı: {rule.RuleName}");
            }
        }

        /// <summary>
        /// Kayıtlı kuralları getirir
        /// </summary>
        public IReadOnlyList<IScannerRule> GetRules()
        {
            return _rules.AsReadOnly();
        }

        /// <summary>
        /// Belirtilen klasörü tarar
        /// </summary>
        /// <param name="folderPath">Taranacak klasör yolu</param>
        /// <param name="cancellationToken">İptal token'ı</param>
        /// <param name="progress">İlerleme raporlayıcı</param>
        /// <returns>Tarama sonuçları listesi</returns>
        public async Task<List<ScanResult>> ScanFolderAsync(
            string folderPath,
            CancellationToken cancellationToken = default,
            IProgress<ScanProgress>? progress = null)
        {
            var results = new List<ScanResult>();
            var startTime = DateTime.Now;

            try
            {
                IsScanning = true;
                _logService.Info("Tarama", $"Tarama başlatıldı: {folderPath}");

                // Klasör kontrolü
                if (!Directory.Exists(folderPath))
                {
                    _logService.Error("Tarama", "Klasör bulunamadı", folderPath);
                    return results;
                }

                // Tüm dosyaları al (alt klasörler dahil)
                var files = GetFilesToScan(folderPath);
                
                if (files.Count == 0)
                {
                    _logService.Warning("Tarama", "Taranacak dosya bulunamadı", folderPath);
                    return results;
                }

                _logService.Info("Tarama", $"Toplam {files.Count} dosya taranacak");

                // İlerleme durumu
                var scanProgress = new ScanProgress
                {
                    TotalFiles = files.Count
                };

                // Her dosyayı tara
                foreach (var filePath in files)
                {
                    // İptal kontrolü
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logService.Warning("Tarama", "Tarama kullanıcı tarafından iptal edildi");
                        break;
                    }

                    // Dosyayı tara
                    var result = await ScanFileAsync(filePath, cancellationToken);
                    results.Add(result);

                    // İlerlemeyi güncelle
                    scanProgress.ScannedFiles++;
                    scanProgress.CurrentFile = filePath;
                    
                    if (result.Status == ScanStatus.Suspicious)
                        scanProgress.ThreatsFound++;
                    else if (result.Status == ScanStatus.Error)
                        scanProgress.ErrorCount++;

                    // İlerleme bildirimi
                    progress?.Report(scanProgress);
                    OnProgressChanged?.Invoke(this, scanProgress);
                    OnFileScanned?.Invoke(this, result);
                }

                var duration = DateTime.Now - startTime;
                _logService.Info("Tarama", 
                    $"Tarama tamamlandı. Süre: {duration.TotalSeconds:F1}s, " +
                    $"Dosya: {scanProgress.ScannedFiles}, Tehdit: {scanProgress.ThreatsFound}");

                // Tarama tamamlandı olayı
                OnScanCompleted?.Invoke(this, new ScanCompletedEventArgs
                {
                    Results = results,
                    Duration = duration,
                    WasCancelled = cancellationToken.IsCancellationRequested
                });

                return results;
            }
            catch (Exception ex)
            {
                _logService.Error("Tarama", "Tarama hatası", folderPath, ex.Message);
                return results;
            }
            finally
            {
                IsScanning = false;
            }
        }

        /// <summary>
        /// Tek bir dosyayı tarar
        /// </summary>
        public async Task<ScanResult> ScanFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                // Dosya kontrolü
                if (!File.Exists(filePath))
                {
                    return ScanResult.CreateError(filePath, "Dosya bulunamadı");
                }

                var fileInfo = new FileInfo(filePath);

                // Boyut kontrolü
                long maxSize = (long)_settings.MaxFileSizeMB * 1024 * 1024;
                if (fileInfo.Length > maxSize)
                {
                    return ScanResult.CreateError(filePath, $"Dosya çok büyük ({fileInfo.Length / (1024 * 1024)} MB)");
                }

                // Dosyayı oku (stream ile)
                byte[] fileContent;
                string fileHash;

                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    // Hash hesapla
                    fileHash = await ComputeSha256Async(stream, cancellationToken);
                    
                    // İçeriği oku
                    stream.Position = 0;
                    fileContent = new byte[stream.Length];
                    await stream.ReadAsync(fileContent, 0, (int)stream.Length, cancellationToken);
                }

                // Tüm kuralları çalıştır
                RuleMatchResult? matchResult = null;
                DetectionType finalDetectionType = DetectionType.None;

                foreach (var rule in _rules.Where(r => r.IsEnabled))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var result = await rule.ScanAsync(filePath, fileContent, fileHash);
                    
                    if (result != null)
                    {
                        // İlk eşleşmeyi veya daha yüksek tehdit seviyesini al
                        if (matchResult == null || result.ThreatLevel > matchResult.ThreatLevel)
                        {
                            matchResult = result;
                        }

                        // Tespit türünü birleştir
                        if (finalDetectionType == DetectionType.None)
                            finalDetectionType = result.DetectionType;
                        else if (finalDetectionType != result.DetectionType)
                            finalDetectionType = DetectionType.Both;
                    }
                }

                // Sonuç oluştur
                if (matchResult != null)
                {
                    return ScanResult.CreateSuspicious(
                        filePath, 
                        fileHash, 
                        fileInfo.Length,
                        matchResult.ThreatName,
                        finalDetectionType,
                        matchResult.ThreatLevel);
                }

                return ScanResult.CreateClean(filePath, fileHash, fileInfo.Length);
            }
            catch (UnauthorizedAccessException)
            {
                return ScanResult.CreateError(filePath, "Erişim reddedildi");
            }
            catch (IOException ex)
            {
                return ScanResult.CreateError(filePath, $"IO hatası: {ex.Message}");
            }
            catch (OperationCanceledException)
            {
                return ScanResult.CreateError(filePath, "Tarama iptal edildi");
            }
            catch (Exception ex)
            {
                return ScanResult.CreateError(filePath, ex.Message);
            }
        }

        /// <summary>
        /// Tüm kuralları yeniden yükler
        /// </summary>
        public async Task ReloadAllRulesAsync()
        {
            foreach (var rule in _rules)
            {
                await rule.ReloadAsync();
            }
            _logService.Info("Tarama Motoru", "Tüm kurallar yeniden yüklendi");
        }

        /// <summary>
        /// Taranacak dosyaların listesini oluşturur
        /// </summary>
        private List<string> GetFilesToScan(string folderPath)
        {
            var files = new List<string>();

            try
            {
                // Alt klasörler dahil tüm dosyaları al
                var allFiles = Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories);

                foreach (var file in allFiles)
                {
                    try
                    {
                        // Uzantı kontrolü
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        
                        // Hariç tutulan uzantıları atla
                        if (_settings.ExcludedExtensions.Contains(ext))
                            continue;

                        // Sistem/gizli dosyaları atla
                        var attr = File.GetAttributes(file);
                        if ((attr & FileAttributes.System) != 0)
                            continue;

                        files.Add(file);
                    }
                    catch
                    {
                        // Erişilemeyen dosyaları atla
                    }
                }
            }
            catch (Exception ex)
            {
                _logService.Error("Tarama", "Dosya listesi oluşturma hatası", folderPath, ex.Message);
            }

            return files;
        }

        /// <summary>
        /// SHA-256 hash hesaplar (async, stream tabanlı)
        /// </summary>
        public static async Task<string> ComputeSha256Async(Stream stream, CancellationToken cancellationToken = default)
        {
            using (var sha256 = SHA256.Create())
            {
                // Buffer ile oku - bellek taşmasını önle
                const int bufferSize = 8192;
                byte[] buffer = new byte[bufferSize];
                int bytesRead;

                while ((bytesRead = await stream.ReadAsync(buffer, 0, bufferSize, cancellationToken)) > 0)
                {
                    sha256.TransformBlock(buffer, 0, bytesRead, buffer, 0);
                }

                sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);

                // Hash'i hex string'e dönüştür
                return BitConverter.ToString(sha256.Hash!).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <summary>
        /// Byte dizisinden SHA-256 hesaplar
        /// </summary>
        public static string ComputeSha256(byte[] data)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(data);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
