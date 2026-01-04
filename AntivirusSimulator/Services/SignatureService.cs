using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Services
{
    /// <summary>
    /// İmza yönetim servisi implementasyonu.
    /// JSON dosyalarından imza ve hash verilerini yükler ve yönetir.
    /// </summary>
    public class SignatureService : ISignatureService
    {
        // İmza listesi
        private readonly List<SignatureDefinition> _signatures = new List<SignatureDefinition>();
        
        // Hash kara listesi
        private readonly List<HashDefinition> _hashBlacklist = new List<HashDefinition>();

        // Thread-safe erişim için lock nesneleri
        private readonly object _sigLock = new object();
        private readonly object _hashLock = new object();

        // Ayarlar
        private readonly AppSettings _settings;

        // Log servisi
        private readonly ILogService _logService;

        // Son güncelleme zamanı
        public DateTime LastUpdateTime { get; private set; }

        // Versiyon
        public string Version { get; private set; } = "1.0.0";

        /// <summary>
        /// Constructor - Dependency Injection
        /// </summary>
        public SignatureService(ILogService logService)
        {
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
            _settings = AppSettings.Instance;
        }

        /// <summary>
        /// İmza tanımlarını JSON dosyasından yükler
        /// </summary>
        public async Task<bool> LoadSignaturesAsync()
        {
            try
            {
                string filePath = _settings.SignaturesPath;

                if (!File.Exists(filePath))
                {
                    _logService.Warning("İmza", $"İmza dosyası bulunamadı: {filePath}");
                    CreateDefaultSignaturesFile(filePath);
                }

                string json = await File.ReadAllTextAsync(filePath);
                var container = JsonConvert.DeserializeObject<SignatureContainer>(json);

                if (container?.Signatures != null)
                {
                    lock (_sigLock)
                    {
                        _signatures.Clear();
                        _signatures.AddRange(container.Signatures.Where(s => s.IsValid()));
                    }

                    Version = container.Version ?? "1.0.0";
                    LastUpdateTime = DateTime.Now;

                    _logService.Info("İmza", $"{_signatures.Count} imza yüklendi (Versiyon: {Version})");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logService.Error("İmza", "İmza yükleme hatası", null, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Hash kara listesini JSON dosyasından yükler
        /// </summary>
        public async Task<bool> LoadHashBlacklistAsync()
        {
            try
            {
                string filePath = _settings.HashBlacklistPath;

                if (!File.Exists(filePath))
                {
                    _logService.Warning("Hash", $"Hash kara liste dosyası bulunamadı: {filePath}");
                    CreateDefaultHashBlacklistFile(filePath);
                }

                string json = await File.ReadAllTextAsync(filePath);
                var container = JsonConvert.DeserializeObject<HashContainer>(json);

                if (container?.Hashes != null)
                {
                    lock (_hashLock)
                    {
                        _hashBlacklist.Clear();
                        _hashBlacklist.AddRange(container.Hashes.Where(h => h.IsValid()));
                    }

                    LastUpdateTime = DateTime.Now;

                    _logService.Info("Hash", $"{_hashBlacklist.Count} hash yüklendi");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logService.Error("Hash", "Hash yükleme hatası", null, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Tüm imzaları getirir
        /// </summary>
        public IReadOnlyList<SignatureDefinition> GetSignatures()
        {
            lock (_sigLock)
            {
                return _signatures.ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Tüm kara liste hashlerini getirir
        /// </summary>
        public IReadOnlyList<HashDefinition> GetHashBlacklist()
        {
            lock (_hashLock)
            {
                return _hashBlacklist.ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Yeni imza ekler
        /// </summary>
        public void AddSignature(SignatureDefinition signature)
        {
            if (signature?.IsValid() == true)
            {
                lock (_sigLock)
                {
                    _signatures.Add(signature);
                }
                _logService.Info("İmza", $"Yeni imza eklendi: {signature.Name}");
            }
        }

        /// <summary>
        /// Yeni hash ekler
        /// </summary>
        public void AddHash(HashDefinition hash)
        {
            if (hash?.IsValid() == true)
            {
                lock (_hashLock)
                {
                    _hashBlacklist.Add(hash);
                }
                _logService.Info("Hash", $"Yeni hash eklendi: {hash.MalwareName}");
            }
        }

        /// <summary>
        /// İmza siler
        /// </summary>
        public void RemoveSignature(string id)
        {
            lock (_sigLock)
            {
                var sig = _signatures.FirstOrDefault(s => s.Id == id);
                if (sig != null)
                {
                    _signatures.Remove(sig);
                    _logService.Info("İmza", $"İmza silindi: {sig.Name}");
                }
            }
        }

        /// <summary>
        /// Hash siler
        /// </summary>
        public void RemoveHash(string hash)
        {
            lock (_hashLock)
            {
                var hashDef = _hashBlacklist.FirstOrDefault(h => h.Hash == hash);
                if (hashDef != null)
                {
                    _hashBlacklist.Remove(hashDef);
                    _logService.Info("Hash", $"Hash silindi: {hashDef.MalwareName}");
                }
            }
        }

        /// <summary>
        /// Verileri dosyalara kaydeder
        /// </summary>
        public async Task SaveAsync()
        {
            try
            {
                // İmzaları kaydet
                var sigContainer = new SignatureContainer
                {
                    Version = Version,
                    LastUpdate = DateTime.Now,
                    Signatures = _signatures.ToList()
                };
                string sigJson = JsonConvert.SerializeObject(sigContainer, Formatting.Indented);
                await File.WriteAllTextAsync(_settings.SignaturesPath, sigJson);

                // Hashleri kaydet
                var hashContainer = new HashContainer
                {
                    LastUpdate = DateTime.Now,
                    Hashes = _hashBlacklist.ToList()
                };
                string hashJson = JsonConvert.SerializeObject(hashContainer, Formatting.Indented);
                await File.WriteAllTextAsync(_settings.HashBlacklistPath, hashJson);

                _logService.Info("Kayıt", "İmza ve hash verileri kaydedildi");
            }
            catch (Exception ex)
            {
                _logService.Error("Kayıt", "Veri kaydetme hatası", null, ex.Message);
            }
        }

        /// <summary>
        /// Varsayılan imza dosyasını oluşturur
        /// </summary>
        private void CreateDefaultSignaturesFile(string filePath)
        {
            var container = new SignatureContainer
            {
                Version = "1.0.0",
                LastUpdate = DateTime.Now,
                Signatures = GetDefaultSignatures()
            };

            string dir = Path.GetDirectoryName(filePath)!;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = JsonConvert.SerializeObject(container, Formatting.Indented);
            File.WriteAllText(filePath, json);
        }

        /// <summary>
        /// Varsayılan imzaları döndürür
        /// </summary>
        private List<SignatureDefinition> GetDefaultSignatures()
        {
            return new List<SignatureDefinition>
            {
                new SignatureDefinition
                {
                    Id = "SIG001",
                    Name = "MALWARE_TEST_STRING",
                    Pattern = "MALWARE_TEST",
                    Description = "Test amaçlı zararlı yazılım imzası",
                    ThreatLevel = 5,
                    Category = "Test",
                    DateAdded = DateTime.Now,
                    IsActive = true
                },
                new SignatureDefinition
                {
                    Id = "SIG002",
                    Name = "TROJAN_SIMULATOR",
                    Pattern = "TROJAN_SIM_PAYLOAD",
                    Description = "Simüle edilmiş Trojan imzası",
                    ThreatLevel = 8,
                    Category = "Trojan",
                    DateAdded = DateTime.Now,
                    IsActive = true
                },
                new SignatureDefinition
                {
                    Id = "SIG003",
                    Name = "VIRUS_TEST_PATTERN",
                    Pattern = "VIRUS_EDUCATION_SAMPLE",
                    Description = "Eğitim amaçlı virüs imzası",
                    ThreatLevel = 6,
                    Category = "Virus",
                    DateAdded = DateTime.Now,
                    IsActive = true
                },
                new SignatureDefinition
                {
                    Id = "SIG004",
                    Name = "WORM_SIMULATOR",
                    Pattern = "WORM_TEST_SPREAD",
                    Description = "Simüle edilmiş solucan imzası",
                    ThreatLevel = 7,
                    Category = "Worm",
                    DateAdded = DateTime.Now,
                    IsActive = true
                },
                new SignatureDefinition
                {
                    Id = "SIG005",
                    Name = "ADWARE_PATTERN",
                    Pattern = "ADWARE_POPUP_SCRIPT",
                    Description = "Reklam yazılımı imzası",
                    ThreatLevel = 3,
                    Category = "Adware",
                    DateAdded = DateTime.Now,
                    IsActive = true
                }
            };
        }

        /// <summary>
        /// Varsayılan hash kara listesi dosyasını oluşturur
        /// </summary>
        private void CreateDefaultHashBlacklistFile(string filePath)
        {
            var container = new HashContainer
            {
                LastUpdate = DateTime.Now,
                Hashes = GetDefaultHashes()
            };

            string dir = Path.GetDirectoryName(filePath)!;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = JsonConvert.SerializeObject(container, Formatting.Indented);
            File.WriteAllText(filePath, json);
        }

        /// <summary>
        /// Varsayılan hash değerlerini döndürür
        /// </summary>
        private List<HashDefinition> GetDefaultHashes()
        {
            return new List<HashDefinition>
            {
                new HashDefinition
                {
                    // EICAR test dosyasının gerçek SHA-256 hash değeri
                    Hash = "275a021bbfb6489e54d471899f7db9d1663fc695ec2fe2a2c4538aabf651fd0f",
                    MalwareName = "EICAR-Test-File-Hash",
                    Description = "EICAR standart antivirüs test dosyası hash'i",
                    ThreatLevel = 1,
                    DateAdded = DateTime.Now
                },
                new HashDefinition
                {
                    Hash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                    MalwareName = "Empty-File-Test",
                    Description = "Boş dosya hash'i (test amaçlı)",
                    ThreatLevel = 1,
                    DateAdded = DateTime.Now
                },
                new HashDefinition
                {
                    Hash = "a1b2c3d4e5f6789012345678901234567890123456789012345678901234abcd",
                    MalwareName = "Test-Malware-Hash",
                    Description = "Test amaçlı örnek zararlı hash",
                    ThreatLevel = 7,
                    DateAdded = DateTime.Now
                }
            };
        }

        // JSON deserialization için yardımcı sınıflar
        private class SignatureContainer
        {
            public string Version { get; set; } = "1.0.0";
            public DateTime LastUpdate { get; set; }
            public List<SignatureDefinition> Signatures { get; set; } = new List<SignatureDefinition>();
        }

        private class HashContainer
        {
            public DateTime LastUpdate { get; set; }
            public List<HashDefinition> Hashes { get; set; } = new List<HashDefinition>();
        }
    }
}
