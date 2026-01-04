using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text;
using System.Security.Cryptography;
using AntivirusSimulator.Services;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Tests
{
    /// <summary>
    /// Antivirüs simülatörü birim testleri.
    /// MSTest framework kullanılmaktadır.
    /// </summary>
    [TestClass]
    public class ScanEngineTests
    {
        /// <summary>
        /// SHA-256 hash hesaplama testleri
        /// </summary>
        [TestMethod]
        public void ComputeSha256_EmptyData_ReturnsCorrectHash()
        {
            // Arrange - Boş veri için beklenen hash
            byte[] emptyData = Array.Empty<byte>();
            string expectedHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

            // Act
            string actualHash = ScanEngine.ComputeSha256(emptyData);

            // Assert
            Assert.AreEqual(expectedHash, actualHash, "Boş veri hash'i beklenen değerle eşleşmiyor");
        }

        [TestMethod]
        public void ComputeSha256_KnownData_ReturnsCorrectHash()
        {
            // Arrange - "hello" için SHA-256
            byte[] data = Encoding.UTF8.GetBytes("hello");
            string expectedHash = "2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824";

            // Act
            string actualHash = ScanEngine.ComputeSha256(data);

            // Assert
            Assert.AreEqual(expectedHash, actualHash, "Bilinen veri hash'i beklenen değerle eşleşmiyor");
        }

        [TestMethod]
        public void ComputeSha256_EICAR_ReturnsCorrectHash()
        {
            // Arrange - EICAR test string hash
            string eicar = "X5O!P%@AP[4\\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*";
            byte[] data = Encoding.UTF8.GetBytes(eicar);
            string expectedHash = "275a021bbfb6489e54d471899f7db9d1663fc695ec2fe2a2c4538aabf651fd0f";

            // Act
            string actualHash = ScanEngine.ComputeSha256(data);

            // Assert
            Assert.AreEqual(expectedHash, actualHash, "EICAR hash'i beklenen değerle eşleşmiyor");
        }

        [TestMethod]
        public void ComputeSha256_HashLength_Is64Characters()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes("test data");

            // Act
            string hash = ScanEngine.ComputeSha256(data);

            // Assert
            Assert.AreEqual(64, hash.Length, "SHA-256 hash 64 karakter olmalı");
        }

        [TestMethod]
        public void ComputeSha256_IsLowerCase()
        {
            // Arrange
            byte[] data = Encoding.UTF8.GetBytes("test");

            // Act
            string hash = ScanEngine.ComputeSha256(data);

            // Assert
            Assert.AreEqual(hash.ToLower(), hash, "Hash küçük harf olmalı");
        }
    }

    /// <summary>
    /// İmza eşleştirme testleri
    /// </summary>
    [TestClass]
    public class SignatureMatchingTests
    {
        [TestMethod]
        public void SignatureDefinition_IsValid_WithValidData_ReturnsTrue()
        {
            // Arrange
            var signature = new SignatureDefinition
            {
                Id = "TEST001",
                Name = "Test Signature",
                Pattern = "TEST_PATTERN"
            };

            // Act
            bool isValid = signature.IsValid();

            // Assert
            Assert.IsTrue(isValid, "Geçerli imza true döndürmeli");
        }

        [TestMethod]
        public void SignatureDefinition_IsValid_WithEmptyId_ReturnsFalse()
        {
            // Arrange
            var signature = new SignatureDefinition
            {
                Id = "",
                Name = "Test",
                Pattern = "TEST"
            };

            // Act
            bool isValid = signature.IsValid();

            // Assert
            Assert.IsFalse(isValid, "Boş ID ile imza geçersiz olmalı");
        }

        [TestMethod]
        public void SignatureDefinition_IsValid_WithEmptyPattern_ReturnsFalse()
        {
            // Arrange
            var signature = new SignatureDefinition
            {
                Id = "TEST001",
                Name = "Test",
                Pattern = ""
            };

            // Act
            bool isValid = signature.IsValid();

            // Assert
            Assert.IsFalse(isValid, "Boş pattern ile imza geçersiz olmalı");
        }

        [TestMethod]
        public void HashDefinition_IsValid_WithValidHash_ReturnsTrue()
        {
            // Arrange
            var hash = new HashDefinition
            {
                Hash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                MalwareName = "Test Malware"
            };

            // Act
            bool isValid = hash.IsValid();

            // Assert
            Assert.IsTrue(isValid, "Geçerli hash true döndürmeli");
        }

        [TestMethod]
        public void HashDefinition_IsValid_WithInvalidHashLength_ReturnsFalse()
        {
            // Arrange - 64 karakterden kısa hash
            var hash = new HashDefinition
            {
                Hash = "e3b0c44298fc1c149afbf4c8996fb924",
                MalwareName = "Test"
            };

            // Act
            bool isValid = hash.IsValid();

            // Assert
            Assert.IsFalse(isValid, "Geçersiz uzunlukta hash false döndürmeli");
        }

        [TestMethod]
        public void ScanResult_CreateClean_SetsCorrectStatus()
        {
            // Arrange & Act
            var result = ScanResult.CreateClean("/test/file.txt", "abc123", 100);

            // Assert
            Assert.AreEqual(ScanStatus.Clean, result.Status);
            Assert.AreEqual(DetectionType.None, result.DetectionType);
            Assert.IsNull(result.DetectedThreatName);
        }

        [TestMethod]
        public void ScanResult_CreateSuspicious_SetsCorrectData()
        {
            // Arrange & Act
            var result = ScanResult.CreateSuspicious(
                "/test/file.txt", 
                "abc123", 
                100, 
                "TestThreat", 
                DetectionType.Signature, 
                8);

            // Assert
            Assert.AreEqual(ScanStatus.Suspicious, result.Status);
            Assert.AreEqual(DetectionType.Signature, result.DetectionType);
            Assert.AreEqual("TestThreat", result.DetectedThreatName);
            Assert.AreEqual(8, result.ThreatLevel);
        }

        [TestMethod]
        public void ScanResult_CreateError_SetsErrorMessage()
        {
            // Arrange & Act
            var result = ScanResult.CreateError("/test/file.txt", "Access denied");

            // Assert
            Assert.AreEqual(ScanStatus.Error, result.Status);
            Assert.AreEqual("Access denied", result.ErrorMessage);
        }
    }

    /// <summary>
    /// Karantina giriş testleri
    /// </summary>
    [TestClass]
    public class QuarantineEntryTests
    {
        [TestMethod]
        public void QuarantineEntry_FromScanResult_CopiesData()
        {
            // Arrange
            var scanResult = ScanResult.CreateSuspicious(
                "C:\\test\\malware.txt",
                "hash123",
                1024,
                "TestVirus",
                DetectionType.Signature,
                7);

            // Act
            var entry = QuarantineEntry.FromScanResult(scanResult, "C:\\quarantine\\file.q");

            // Assert
            Assert.AreEqual("C:\\test\\malware.txt", entry.OriginalPath);
            Assert.AreEqual("TestVirus", entry.ThreatName);
            Assert.AreEqual("C:\\quarantine\\file.q", entry.QuarantinePath);
            Assert.AreEqual(7, entry.ThreatLevel);
        }

        [TestMethod]
        public void QuarantineEntry_GetFormattedSize_ReturnsReadableFormat()
        {
            // Arrange
            var entry = new QuarantineEntry { FileSize = 1536 }; // 1.5 KB

            // Act
            string formatted = entry.GetFormattedSize();

            // Assert
            Assert.IsTrue(formatted.Contains("KB"), "1536 byte KB olarak gösterilmeli");
        }
    }
}
