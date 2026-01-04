# 🛡️ Antivirüs Simülatörü - NTP (Nesne Tabanlı Programlama) Ödevi

## 📋 Proje Hakkında

Bu proje, **eğitim amaçlı** bir antivirüs simülasyonudur. C# ve WinForms kullanılarak geliştirilmiştir. Proje, virüs ve antivirüs yazılımlarının temel çalışma mantığını anlamak için tasarlanmıştır.

⚠️ **ÖNEMLİ GÜVENLİK NOTU**: Bu proje **kesinlikle gerçek zararlı yazılım içermez**. Sadece zararsız test imzaları (EICAR gibi) kullanılmaktadır.

## 🎯 Proje Amacı

1. Antivirüs yazılımlarının temel çalışma prensiplerini anlamak
2. Nesne Tabanlı Programlama (OOP) kavramlarını uygulamak
3. C# ile masaüstü uygulama geliştirme deneyimi kazanmak
4. Async/await, CancellationToken gibi modern C# özelliklerini kullanmak

## 🔬 Virüs/Antivirüs Temel Mantığı

### İmza Tabanlı Tarama
Antivirüs yazılımları, bilinen zararlı yazılımların "imzalarını" (signature) bir veritabanında saklar. Tarama sırasında dosya içeriği bu imzalarla karşılaştırılır.

```
Dosya İçeriği: "...MALWARE_TEST..."
İmza Veritabanı: ["MALWARE_TEST", "VIRUS_CODE", ...]
Sonuç: MALWARE_TEST imzası bulundu! → Şüpheli
```

### Hash Tabanlı Tarama
Dosyanın SHA-256 hash değeri hesaplanır ve bilinen zararlı dosyaların hash listesiyle karşılaştırılır.

```
Dosya Hash: abc123...
Kara Liste: [abc123..., def456..., ...]
Sonuç: Hash eşleşti! → Şüpheli
```

### Karantina
Şüpheli dosyalar güvenli bir klasöre taşınarak sistemden izole edilir. Böylece zararlı kod çalıştırılamaz.

## 🏗️ Mimari ve Sınıf Diyagramı

```
┌─────────────────────────────────────────────────────────────────┐
│                         PRESENTATION LAYER                       │
│  ┌──────────────┐  ┌────────────────┐  ┌──────────────────┐    │
│  │  MainForm    │  │ QuarantineForm │  │ SignaturesForm   │    │
│  └──────────────┘  └────────────────┘  └──────────────────┘    │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                         SERVICE LAYER                            │
│  ┌──────────────┐  ┌────────────────┐  ┌──────────────────┐    │
│  │  ScanEngine  │  │ LogService     │  │ SignatureService │    │
│  │              │  │ (ILogService)  │  │ (ISignatureServ) │    │
│  └──────────────┘  └────────────────┘  └──────────────────┘    │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │              QuarantineService (IQuarantineService)       │  │
│  └──────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                          RULES LAYER                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │                    IScannerRule (Interface)              │   │
│  └─────────────────────────────────────────────────────────┘   │
│                    ▲                    ▲                       │
│  ┌────────────────┴─────┐  ┌──────────┴──────────┐             │
│  │   BaseScannerRule    │  │   (Abstract Class)   │             │
│  │        (abstract)    │  │                      │             │
│  └──────────────────────┘  └─────────────────────┘             │
│         ▲           ▲                                           │
│  ┌──────┴───┐ ┌────┴─────┐                                     │
│  │Signature │ │ HashRule │                                     │
│  │  Rule    │ │          │                                     │
│  └──────────┘ └──────────┘                                     │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                          MODEL LAYER                             │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────────────────┐   │
│  │ ScanResult  │ │ LogEntry    │ │ SignatureDefinition     │   │
│  └─────────────┘ └─────────────┘ └─────────────────────────┘   │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────────────────┐   │
│  │AppSettings  │ │HashDefinit. │ │ QuarantineEntry         │   │
│  │ (Singleton) │ │             │ │                         │   │
│  └─────────────┘ └─────────────┘ └─────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
```

## 🔧 OOP Kavramları Kullanımı

| Kavram | Kullanım Yeri |
|--------|---------------|
| **Sınıf (Class)** | Tüm modeller ve servisler |
| **Kapsülleme (Encapsulation)** | ScanResult, AppSettings (private alanlar, public property'ler) |
| **Kalıtım (Inheritance)** | BaseScannerRule → SignatureRule, HashRule |
| **Arayüz (Interface)** | IScannerRule, ILogService, IQuarantineService, ISignatureService |
| **Çok Biçimlilik (Polymorphism)** | IScannerRule.ScanAsync() her kuralda farklı çalışır |
| **Soyutlama (Abstraction)** | BaseScannerRule abstract sınıfı |
| **Singleton Pattern** | AppSettings.Instance |
| **Factory Pattern** | ScanResult.CreateClean(), CreateSuspicious(), CreateError() |
| **Template Method** | BaseScannerRule.ScanAsync() → ExecuteScanAsync() |

## 📁 Proje Yapısı

```
AntivirusSimulator/
├── AntivirusSimulator.sln           # Solution dosyası
├── AntivirusSimulator/              # Ana proje
│   ├── Program.cs                   # Giriş noktası
│   ├── Data/
│   │   ├── signatures.json          # İmza veritabanı
│   │   └── hash_blacklist.json      # Hash kara listesi
│   ├── Forms/
│   │   ├── MainForm.cs              # Ana ekran
│   │   ├── QuarantineForm.cs        # Karantina yönetimi
│   │   └── SignaturesForm.cs        # İmza ayarları
│   ├── Interfaces/
│   │   ├── IScannerRule.cs          # Tarama kuralı arayüzü
│   │   ├── ILogService.cs           # Log servisi arayüzü
│   │   ├── IQuarantineService.cs    # Karantina servisi arayüzü
│   │   └── ISignatureService.cs     # İmza servisi arayüzü
│   ├── Models/
│   │   ├── AppSettings.cs           # Uygulama ayarları
│   │   ├── HashDefinition.cs        # Hash tanımı
│   │   ├── LogEntry.cs              # Log girişi
│   │   ├── QuarantineEntry.cs       # Karantina girişi
│   │   ├── ScanResult.cs            # Tarama sonucu
│   │   └── SignatureDefinition.cs   # İmza tanımı
│   ├── Rules/
│   │   ├── BaseScannerRule.cs       # Temel tarama kuralı
│   │   ├── SignatureRule.cs         # İmza taraması
│   │   └── HashRule.cs              # Hash taraması
│   └── Services/
│       ├── LogService.cs            # Loglama servisi
│       ├── QuarantineService.cs     # Karantina servisi
│       ├── ScanEngine.cs            # Tarama motoru
│       └── SignatureService.cs      # İmza yönetimi
└── AntivirusSimulator.Tests/        # Test projesi
    └── ScannerTests.cs              # Birim testleri
```

## 🚀 Nasıl Çalıştırılır

### Gereksinimler
- Windows 10/11
- .NET 8.0 SDK
- Visual Studio 2022 (önerilen) veya VS Code

### Adımlar

1. **Solution'ı açın:**
   ```
   Visual Studio'da AntivirusSimulator.sln dosyasını açın
   ```

2. **NuGet paketlerini yükleyin:**
   ```
   Solution'a sağ tıklayın → "Restore NuGet Packages"
   ```

3. **Derleyin ve çalıştırın:**
   ```
   F5 tuşuna basın veya Debug → Start Debugging
   ```

### Komut satırından çalıştırma:
```bash
cd AntivirusSimulator
dotnet restore
dotnet build
dotnet run --project AntivirusSimulator
```

## 🧪 EICAR Test Dosyası ile Test

EICAR, antivirüs yazılımlarını test etmek için kullanılan standart bir test string'idir. **ZARARSIZDIR**.

### Test Adımları:

1. **Test dosyası oluşturun:**
   - Yeni bir metin dosyası oluşturun (örn: `test_virus.txt`)
   - İçine aşağıdaki EICAR string'ini yapıştırın:
   ```
   X5O!P%@AP[4\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*
   ```
   - Dosyayı kaydedin

2. **Tarama yapın:**
   - Uygulamayı başlatın
   - "Gözat" butonuyla test dosyasının bulunduğu klasörü seçin
   - "Taramayı Başlat" butonuna tıklayın

3. **Sonuçları kontrol edin:**
   - Dosya "Şüpheli" olarak işaretlenmeli
   - "EICAR-Test-File" tehdidi tespit edilmeli

### Diğer Test İmzaları

Aşağıdaki string'leri içeren dosyalar da tespit edilecektir:
- `MALWARE_TEST`
- `TROJAN_SIM_PAYLOAD`
- `VIRUS_EDUCATION_SAMPLE`
- `WORM_TEST_SPREAD`

## 🧪 Birim Testlerini Çalıştırma

```bash
cd AntivirusSimulator.Tests
dotnet test
```

Veya Visual Studio'da:
- Test → Run All Tests

## 📊 Özellikler

| Özellik | Açıklama |
|---------|----------|
| 📂 Klasör Tarama | Alt klasörler dahil tüm dosyaları tarar |
| 🔍 İmza Taraması | Dosya içeriğinde tehdit imzaları arar |
| 🔐 Hash Taraması | SHA-256 hash ile kara liste karşılaştırması |
| 🔒 Karantina | Şüpheli dosyaları güvenli klasöre taşır |
| ↩️ Geri Yükleme | Karantinadaki dosyaları geri yükler |
| 📝 Loglama | Tüm işlemleri CSV formatında kaydeder |
| 🔄 İmza Güncelleme | JSON dosyasından imzaları yeniden yükler |
| ⏸️ İptal | Taramayı istediğiniz zaman durdurabilirsiniz |
| 📊 İlerleme | Gerçek zamanlı ilerleme göstergesi |
| 🎨 Modern UI | Koyu tema, modern görünüm |

## 🔐 Güvenlik

Bu uygulama:
- ❌ Gerçek zararlı yazılım içermez
- ❌ Sistem ayarlarını değiştirmez
- ❌ Registry'ye erişmez
- ❌ Yönetici yetkisi gerektirmez
- ❌ İnternet bağlantısı gerektirmez
- ✅ Sadece seçilen klasörde çalışır
- ✅ Eğitim amaçlıdır

## 👨‍💻 Geliştirici

Bu proje, NTP (Nesne Tabanlı Programlama) dersi için hazırlanmış eğitsel bir ödevdir.

## 📄 Lisans

Bu proje eğitim amaçlıdır ve serbestçe kullanılabilir.
