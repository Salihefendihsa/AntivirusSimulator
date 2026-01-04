using System;
using System.Drawing;
using System.Windows.Forms;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Forms
{
    public partial class SignaturesForm : Form
    {
        private readonly ISignatureService _signatureService;
        private readonly ILogService _logService;
        private TabControl tabControl = null!;
        private ListView listSignatures = null!;
        private ListView listHashes = null!;

        public SignaturesForm(ISignatureService signatureService, ILogService logService)
        {
            _signatureService = signatureService;
            _logService = logService;
            InitializeComponent();
            LoadData();
        }

        private void InitializeComponent()
        {
            this.Text = "İmza ve Hash Ayarları";
            this.Size = new Size(900, 600);
            this.BackColor = Color.FromArgb(30, 30, 35);
            this.ForeColor = Color.White;
            this.StartPosition = FormStartPosition.CenterParent;

            var header = new Label
            {
                Text = "🔧 İmza Veritabanı Yönetimi",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 200, 255),
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(10)
            };

            tabControl = new TabControl { Dock = DockStyle.Fill };

            // İmzalar sekmesi
            var tabSig = new TabPage("📝 İmzalar") { BackColor = Color.FromArgb(35, 35, 40) };
            listSignatures = new ListView
            {
                Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true,
                BackColor = Color.FromArgb(35, 35, 40), ForeColor = Color.White
            };
            listSignatures.Columns.Add("ID", 80);
            listSignatures.Columns.Add("Ad", 180);
            listSignatures.Columns.Add("Desen", 200);
            listSignatures.Columns.Add("Kategori", 100);
            listSignatures.Columns.Add("Seviye", 60);
            listSignatures.Columns.Add("Aktif", 60);
            tabSig.Controls.Add(listSignatures);

            // Hashler sekmesi
            var tabHash = new TabPage("🔐 Hash Kara Listesi") { BackColor = Color.FromArgb(35, 35, 40) };
            listHashes = new ListView
            {
                Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true,
                BackColor = Color.FromArgb(35, 35, 40), ForeColor = Color.White
            };
            listHashes.Columns.Add("Hash (SHA-256)", 450);
            listHashes.Columns.Add("Zararlı Adı", 180);
            listHashes.Columns.Add("Seviye", 60);
            tabHash.Controls.Add(listHashes);

            tabControl.TabPages.Add(tabSig);
            tabControl.TabPages.Add(tabHash);

            var btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.FromArgb(40, 40, 45) };
            var btnRefresh = new Button
            {
                Text = "🔄 Yenile",
                Location = new Point(10, 10),
                Size = new Size(100, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 100, 120),
                ForeColor = Color.White
            };
            btnRefresh.Click += async (s, e) =>
            {
                await _signatureService.LoadSignaturesAsync();
                await _signatureService.LoadHashBlacklistAsync();
                LoadData();
            };

            var lblInfo = new Label
            {
                Text = $"Versiyon: {_signatureService.Version} | Son Güncelleme: {_signatureService.LastUpdateTime:g}",
                Location = new Point(120, 15),
                AutoSize = true,
                ForeColor = Color.Gray
            };

            btnPanel.Controls.Add(btnRefresh);
            btnPanel.Controls.Add(lblInfo);

            this.Controls.Add(tabControl);
            this.Controls.Add(btnPanel);
            this.Controls.Add(header);
        }

        private void LoadData()
        {
            // İmzaları yükle
            listSignatures.Items.Clear();
            foreach (var sig in _signatureService.GetSignatures())
            {
                var item = new ListViewItem(sig.Id);
                item.SubItems.Add(sig.Name);
                item.SubItems.Add(sig.Pattern);
                item.SubItems.Add(sig.Category);
                item.SubItems.Add(sig.ThreatLevel.ToString());
                item.SubItems.Add(sig.IsActive ? "✓" : "✗");
                item.ForeColor = sig.ThreatLevel >= 7 ? Color.Red : sig.ThreatLevel >= 4 ? Color.Orange : Color.Yellow;
                listSignatures.Items.Add(item);
            }

            // Hashleri yükle
            listHashes.Items.Clear();
            foreach (var hash in _signatureService.GetHashBlacklist())
            {
                var item = new ListViewItem(hash.Hash);
                item.SubItems.Add(hash.MalwareName);
                item.SubItems.Add(hash.ThreatLevel.ToString());
                item.ForeColor = hash.ThreatLevel >= 7 ? Color.Red : hash.ThreatLevel >= 4 ? Color.Orange : Color.Yellow;
                listHashes.Items.Add(item);
            }
        }
    }
}
