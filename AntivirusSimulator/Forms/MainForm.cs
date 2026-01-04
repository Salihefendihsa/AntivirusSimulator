using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;
using AntivirusSimulator.Rules;
using AntivirusSimulator.Services;

namespace AntivirusSimulator.Forms
{
    /// <summary>
    /// Ana uygulama formu.
    /// Tarama işlemlerini yönetir ve sonuçları gösterir.
    /// </summary>
    public partial class MainForm : Form
    {
        // Servisler
        private readonly ILogService _logService;
        private readonly ISignatureService _signatureService;
        private readonly IQuarantineService _quarantineService;
        private readonly ScanEngine _scanEngine;

        // İptal token kaynağı
        private CancellationTokenSource? _cancellationTokenSource;

        // UI bileşenleri
        private TextBox txtFolderPath = null!;
        private Button btnBrowse = null!;
        private Button btnScan = null!;
        private Button btnStop = null!;
        private ProgressBar progressBar = null!;
        private Label lblStatus = null!;
        private Label lblProgress = null!;
        private ListView listViewResults = null!;
        private RichTextBox txtLog = null!;
        private TabControl tabControl = null!;
        private Button btnQuarantine = null!;
        private Button btnQuarantineManager = null!;
        private Button btnSignatures = null!;
        private Button btnUpdateSignatures = null!;
        private Button btnClearLog = null!;
        private Button btnExportLog = null!;
        private Panel panelHeader = null!;
        private Label lblTitle = null!;
        private Label lblSignatureInfo = null!;

        /// <summary>
        /// Constructor
        /// </summary>
        public MainForm()
        {
            // Servisleri oluştur (Dependency Injection elle yapılıyor)
            _logService = new LogService();
            _signatureService = new SignatureService(_logService);
            _quarantineService = new QuarantineService(_logService);
            _scanEngine = new ScanEngine(_logService);

            // Tarama kurallarını ekle
            _scanEngine.AddRule(new SignatureRule(_signatureService));
            _scanEngine.AddRule(new HashRule(_signatureService));

            // Form'u başlat
            InitializeComponent();
            SetupEventHandlers();
            
            // Async başlatma
            _ = InitializeAsync();
        }

        /// <summary>
        /// Form bileşenlerini oluşturur
        /// </summary>
        private void InitializeComponent()
        {
            this.SuspendLayout();

            // Form ayarları
            this.Text = "Antivirüs Simülatörü - NTP Ödevi";
            this.Size = new Size(1200, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(900, 600);
            this.BackColor = Color.FromArgb(30, 30, 35);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 9F);

            // Header Panel
            panelHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.FromArgb(45, 45, 50)
            };

            // Başlık
            lblTitle = new Label
            {
                Text = "🛡️ Antivirüs Simülatörü",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 200, 255),
                AutoSize = true,
                Location = new Point(20, 15)
            };

            // İmza bilgisi
            lblSignatureInfo = new Label
            {
                Text = "İmzalar yükleniyor...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(25, 50)
            };

            panelHeader.Controls.AddRange(new Control[] { lblTitle, lblSignatureInfo });

            // Ana içerik paneli
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(15)
            };

            // Tarama kontrol paneli
            var scanPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(40, 40, 45),
                Padding = new Padding(15)
            };

            // Klasör yolu
            var lblFolder = new Label
            {
                Text = "Taranacak Klasör:",
                Location = new Point(15, 15),
                AutoSize = true,
                ForeColor = Color.LightGray
            };

            txtFolderPath = new TextBox
            {
                Location = new Point(130, 12),
                Size = new Size(500, 25),
                BackColor = Color.FromArgb(50, 50, 55),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            btnBrowse = new Button
            {
                Text = "📁 Gözat",
                Location = new Point(640, 10),
                Size = new Size(80, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White
            };

            btnScan = new Button
            {
                Text = "▶ Taramayı Başlat",
                Location = new Point(730, 10),
                Size = new Size(130, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(50, 150, 80),
                ForeColor = Color.White
            };

            btnStop = new Button
            {
                Text = "⏹ Durdur",
                Location = new Point(870, 10),
                Size = new Size(90, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 60, 60),
                ForeColor = Color.White,
                Enabled = false
            };

            // Progress bar
            progressBar = new ProgressBar
            {
                Location = new Point(15, 55),
                Size = new Size(700, 25),
                Style = ProgressBarStyle.Continuous
            };

            lblProgress = new Label
            {
                Text = "Hazır",
                Location = new Point(725, 58),
                AutoSize = true,
                ForeColor = Color.LightGray
            };

            lblStatus = new Label
            {
                Text = "",
                Location = new Point(15, 80),
                Size = new Size(900, 20),
                ForeColor = Color.Gray
            };

            scanPanel.Controls.AddRange(new Control[] 
            { 
                lblFolder, txtFolderPath, btnBrowse, btnScan, btnStop, 
                progressBar, lblProgress, lblStatus 
            });

            // Tab Control
            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F)
            };

            // Sonuçlar sekmesi
            var tabResults = new TabPage("📋 Tarama Sonuçları");
            tabResults.BackColor = Color.FromArgb(35, 35, 40);

            listViewResults = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                BackColor = Color.FromArgb(35, 35, 40),
                ForeColor = Color.White,
                Font = new Font("Consolas", 9F)
            };

            listViewResults.Columns.AddRange(new ColumnHeader[]
            {
                new ColumnHeader { Text = "Durum", Width = 100 },
                new ColumnHeader { Text = "Dosya Adı", Width = 250 },
                new ColumnHeader { Text = "Yol", Width = 350 },
                new ColumnHeader { Text = "Tehdit", Width = 150 },
                new ColumnHeader { Text = "Hash (SHA-256)", Width = 200 },
                new ColumnHeader { Text = "Boyut", Width = 80 },
                new ColumnHeader { Text = "Tarih", Width = 120 }
            });

            // Sağ tık menüsü
            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Karantinaya Al", null, (s, e) => QuarantineSelectedFile());
            contextMenu.Items.Add("Dosya Konumunu Aç", null, (s, e) => OpenFileLocation());
            listViewResults.ContextMenuStrip = contextMenu;

            tabResults.Controls.Add(listViewResults);

            // Karantina butonu paneli
            var resultButtonPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = Color.FromArgb(40, 40, 45)
            };

            btnQuarantine = new Button
            {
                Text = "🔒 Seçili Dosyayı Karantinaya Al",
                Location = new Point(10, 10),
                Size = new Size(200, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 100, 50),
                ForeColor = Color.White
            };

            btnQuarantineManager = new Button
            {
                Text = "📦 Karantina Yöneticisi",
                Location = new Point(220, 10),
                Size = new Size(170, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(70, 70, 120),
                ForeColor = Color.White
            };

            btnSignatures = new Button
            {
                Text = "🔧 İmza Ayarları",
                Location = new Point(400, 10),
                Size = new Size(130, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 100, 120),
                ForeColor = Color.White
            };

            btnUpdateSignatures = new Button
            {
                Text = "🔄 İmzaları Güncelle",
                Location = new Point(540, 10),
                Size = new Size(140, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(50, 120, 80),
                ForeColor = Color.White
            };

            resultButtonPanel.Controls.AddRange(new Control[] 
            { 
                btnQuarantine, btnQuarantineManager, btnSignatures, btnUpdateSignatures 
            });

            tabResults.Controls.Add(resultButtonPanel);

            // Log sekmesi
            var tabLog = new TabPage("📝 Uygulama Logları");
            tabLog.BackColor = Color.FromArgb(35, 35, 40);

            txtLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(25, 25, 30),
                ForeColor = Color.LightGreen,
                Font = new Font("Consolas", 9F),
                ReadOnly = true,
                BorderStyle = BorderStyle.None
            };

            var logButtonPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = Color.FromArgb(40, 40, 45)
            };

            btnClearLog = new Button
            {
                Text = "🗑️ Logları Temizle",
                Location = new Point(10, 10),
                Size = new Size(130, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 60, 60),
                ForeColor = Color.White
            };

            btnExportLog = new Button
            {
                Text = "💾 Dışa Aktar",
                Location = new Point(150, 10),
                Size = new Size(110, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 100, 80),
                ForeColor = Color.White
            };

            logButtonPanel.Controls.AddRange(new Control[] { btnClearLog, btnExportLog });
            tabLog.Controls.Add(txtLog);
            tabLog.Controls.Add(logButtonPanel);

            tabControl.TabPages.Add(tabResults);
            tabControl.TabPages.Add(tabLog);

            mainPanel.Controls.Add(tabControl);
            mainPanel.Controls.Add(scanPanel);

            this.Controls.Add(mainPanel);
            this.Controls.Add(panelHeader);

            this.ResumeLayout(false);
        }

        /// <summary>
        /// Olay işleyicilerini bağlar
        /// </summary>
        private void SetupEventHandlers()
        {
            // Buton olayları
            btnBrowse.Click += BtnBrowse_Click;
            btnScan.Click += BtnScan_Click;
            btnStop.Click += BtnStop_Click;
            btnQuarantine.Click += BtnQuarantine_Click;
            btnQuarantineManager.Click += BtnQuarantineManager_Click;
            btnSignatures.Click += BtnSignatures_Click;
            btnUpdateSignatures.Click += BtnUpdateSignatures_Click;
            btnClearLog.Click += BtnClearLog_Click;
            btnExportLog.Click += BtnExportLog_Click;

            // Tarama motoru olayları
            _scanEngine.OnProgressChanged += ScanEngine_OnProgressChanged;
            _scanEngine.OnFileScanned += ScanEngine_OnFileScanned;
            _scanEngine.OnScanCompleted += ScanEngine_OnScanCompleted;

            // Log servisi olayları
            _logService.OnLogAdded += LogService_OnLogAdded;

            // Form olayları
            this.FormClosing += MainForm_FormClosing;
        }

        /// <summary>
        /// Async başlatma
        /// </summary>
        private async Task InitializeAsync()
        {
            try
            {
                // İmzaları yükle
                await _signatureService.LoadSignaturesAsync();
                await _signatureService.LoadHashBlacklistAsync();

                // Karantina verilerini yükle
                await _quarantineService.LoadAsync();

                // UI'ı güncelle
                UpdateSignatureInfo();

                _logService.Info("Sistem", "Uygulama başlatıldı");
            }
            catch (Exception ex)
            {
                _logService.Error("Sistem", "Başlatma hatası", null, ex.Message);
            }
        }

        /// <summary>
        /// İmza bilgisini günceller
        /// </summary>
        private void UpdateSignatureInfo()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateSignatureInfo));
                return;
            }

            var signatures = _signatureService.GetSignatures();
            var hashes = _signatureService.GetHashBlacklist();
            lblSignatureInfo.Text = $"📊 {signatures.Count} İmza | 🔐 {hashes.Count} Hash | " +
                                   $"📅 Son Güncelleme: {_signatureService.LastUpdateTime:HH:mm:ss}";
        }

        #region Olay İşleyicileri

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Taranacak klasörü seçin",
                ShowNewFolderButton = false
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                txtFolderPath.Text = dialog.SelectedPath;
            }
        }

        private async void BtnScan_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFolderPath.Text))
            {
                MessageBox.Show("Lütfen taranacak klasörü seçin.", "Uyarı", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!System.IO.Directory.Exists(txtFolderPath.Text))
            {
                MessageBox.Show("Seçilen klasör bulunamadı.", "Hata", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // UI durumunu güncelle
            SetScanningState(true);
            listViewResults.Items.Clear();
            progressBar.Value = 0;

            // İptal token'ı oluştur
            _cancellationTokenSource = new CancellationTokenSource();

            try
            {
                // Taramayı başlat
                await _scanEngine.ScanFolderAsync(txtFolderPath.Text, _cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                lblStatus.Text = "Tarama iptal edildi.";
            }
            finally
            {
                SetScanningState(false);
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        private void BtnStop_Click(object? sender, EventArgs e)
        {
            _cancellationTokenSource?.Cancel();
            lblStatus.Text = "Tarama durduruluyor...";
        }

        private async void BtnQuarantine_Click(object? sender, EventArgs e)
        {
            await QuarantineSelectedFile();
        }

        private void BtnQuarantineManager_Click(object? sender, EventArgs e)
        {
            using var form = new QuarantineForm(_quarantineService, _logService);
            form.ShowDialog(this);
        }

        private void BtnSignatures_Click(object? sender, EventArgs e)
        {
            using var form = new SignaturesForm(_signatureService, _logService);
            form.ShowDialog(this);
            UpdateSignatureInfo();
        }

        private async void BtnUpdateSignatures_Click(object? sender, EventArgs e)
        {
            btnUpdateSignatures.Enabled = false;
            btnUpdateSignatures.Text = "Güncelleniyor...";

            try
            {
                await _signatureService.LoadSignaturesAsync();
                await _signatureService.LoadHashBlacklistAsync();
                await _scanEngine.ReloadAllRulesAsync();
                
                UpdateSignatureInfo();
                
                MessageBox.Show("İmzalar başarıyla güncellendi!", "Başarılı", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Güncelleme hatası: {ex.Message}", "Hata", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnUpdateSignatures.Enabled = true;
                btnUpdateSignatures.Text = "🔄 İmzaları Güncelle";
            }
        }

        private void BtnClearLog_Click(object? sender, EventArgs e)
        {
            if (MessageBox.Show("Tüm logları temizlemek istediğinize emin misiniz?", 
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _logService.ClearLogs();
                txtLog.Clear();
            }
        }

        private void BtnExportLog_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "CSV Dosyası (*.csv)|*.csv",
                FileName = $"antivirus_log_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                _logService.SaveToFile(dialog.FileName);
                MessageBox.Show("Loglar dışa aktarıldı.", "Başarılı", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ScanEngine_OnProgressChanged(object? sender, ScanProgress progress)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => ScanEngine_OnProgressChanged(sender, progress)));
                return;
            }

            progressBar.Value = Math.Min(100, (int)progress.PercentComplete);
            lblProgress.Text = $"{progress.ScannedFiles}/{progress.TotalFiles} ({progress.PercentComplete:F1}%)";
            lblStatus.Text = $"Taranıyor: {System.IO.Path.GetFileName(progress.CurrentFile)}";
        }

        private void ScanEngine_OnFileScanned(object? sender, ScanResult result)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => ScanEngine_OnFileScanned(sender, result)));
                return;
            }

            AddResultToListView(result);
        }

        private void ScanEngine_OnScanCompleted(object? sender, ScanCompletedEventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => ScanEngine_OnScanCompleted(sender, e)));
                return;
            }

            string status = e.WasCancelled ? "Tarama iptal edildi" : "Tarama tamamlandı";
            int threats = e.Results.Count(r => r.Status == ScanStatus.Suspicious);
            int clean = e.Results.Count(r => r.Status == ScanStatus.Clean);
            int errors = e.Results.Count(r => r.Status == ScanStatus.Error);

            lblStatus.Text = $"{status}. Süre: {e.Duration.TotalSeconds:F1}s | " +
                            $"✓ Temiz: {clean} | ⚠ Tehdit: {threats} | ❌ Hata: {errors}";

            if (threats > 0)
            {
                MessageBox.Show($"Tarama tamamlandı.\n\n⚠ {threats} adet şüpheli dosya tespit edildi!\n\n" +
                               "Şüpheli dosyaları karantinaya almak için sağ tık menüsünü kullanabilirsiniz.",
                    "Tarama Sonucu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LogService_OnLogAdded(object? sender, LogEntry entry)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => LogService_OnLogAdded(sender, entry)));
                return;
            }

            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.SelectionColor = entry.GetLevelColor();
            txtLog.AppendText(entry.ToString() + Environment.NewLine);
            txtLog.ScrollToCaret();
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_scanEngine.IsScanning)
            {
                var result = MessageBox.Show("Tarama devam ediyor. Çıkmak istediğinize emin misiniz?",
                    "Uyarı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result == DialogResult.No)
                {
                    e.Cancel = true;
                    return;
                }

                _cancellationTokenSource?.Cancel();
            }

            _logService.Info("Sistem", "Uygulama kapatıldı");
        }

        #endregion

        #region Yardımcı Metodlar

        private void SetScanningState(bool isScanning)
        {
            btnScan.Enabled = !isScanning;
            btnStop.Enabled = isScanning;
            btnBrowse.Enabled = !isScanning;
            txtFolderPath.Enabled = !isScanning;
            btnUpdateSignatures.Enabled = !isScanning;
        }

        private void AddResultToListView(ScanResult result)
        {
            var item = new ListViewItem(result.GetStatusText());
            item.SubItems.Add(result.FileName);
            item.SubItems.Add(result.FilePath);
            item.SubItems.Add(result.DetectedThreatName ?? "-");
            item.SubItems.Add(result.FileHash?.Substring(0, Math.Min(32, result.FileHash?.Length ?? 0)) + "..." ?? "-");
            item.SubItems.Add(FormatFileSize(result.FileSize));
            item.SubItems.Add(result.ScanTime.ToString("HH:mm:ss"));

            item.ForeColor = result.GetStatusColor();
            item.Tag = result;

            listViewResults.Items.Add(item);

            // Şüpheli dosyaları en üste taşı
            if (result.Status == ScanStatus.Suspicious)
            {
                listViewResults.Items.Remove(item);
                listViewResults.Items.Insert(0, item);
            }
        }

        private async Task QuarantineSelectedFile()
        {
            if (listViewResults.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen karantinaya alınacak dosyayı seçin.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = listViewResults.SelectedItems[0];
            var result = selectedItem.Tag as ScanResult;

            if (result == null)
                return;

            if (result.Status != ScanStatus.Suspicious)
            {
                var confirm = MessageBox.Show(
                    "Bu dosya şüpheli olarak işaretlenmemiş. Yine de karantinaya almak istiyor musunuz?",
                    "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes)
                    return;
            }

            var entry = await _quarantineService.QuarantineFileAsync(result);

            if (entry != null)
            {
                selectedItem.SubItems[0].Text = "🔒 Karantinada";
                selectedItem.ForeColor = Color.DarkOrange;
                
                MessageBox.Show($"Dosya karantinaya alındı:\n{result.FileName}", "Başarılı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Dosya karantinaya alınamadı.", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenFileLocation()
        {
            if (listViewResults.SelectedItems.Count == 0)
                return;

            var result = listViewResults.SelectedItems[0].Tag as ScanResult;
            if (result == null)
                return;

            string? folder = System.IO.Path.GetDirectoryName(result.FilePath);
            if (!string.IsNullOrEmpty(folder) && System.IO.Directory.Exists(folder))
            {
                System.Diagnostics.Process.Start("explorer.exe", folder);
            }
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.#} {sizes[order]}";
        }

        #endregion
    }
}
