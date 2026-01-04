using System;
using System.Drawing;
using System.Windows.Forms;
using AntivirusSimulator.Interfaces;
using AntivirusSimulator.Models;

namespace AntivirusSimulator.Forms
{
    public partial class QuarantineForm : Form
    {
        private readonly IQuarantineService _quarantineService;
        private readonly ILogService _logService;
        private ListView listViewQuarantine = null!;
        private Button btnRestore = null!;
        private Button btnDelete = null!;
        private Label lblInfo = null!;

        public QuarantineForm(IQuarantineService quarantineService, ILogService logService)
        {
            _quarantineService = quarantineService;
            _logService = logService;
            InitializeComponent();
            LoadEntries();
        }

        private void InitializeComponent()
        {
            this.Text = "Karantina Yöneticisi";
            this.Size = new Size(800, 500);
            this.BackColor = Color.FromArgb(30, 30, 35);
            this.ForeColor = Color.White;
            this.StartPosition = FormStartPosition.CenterParent;

            lblInfo = new Label { Text = "Karantina", Dock = DockStyle.Top, Height = 30, ForeColor = Color.Orange };
            listViewQuarantine = new ListView
            {
                Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
                BackColor = Color.FromArgb(35, 35, 40), ForeColor = Color.White
            };
            listViewQuarantine.Columns.Add("Dosya", 200);
            listViewQuarantine.Columns.Add("Tehdit", 150);
            listViewQuarantine.Columns.Add("Tarih", 150);

            var panel = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            btnRestore = new Button { Text = "Geri Yükle", Location = new Point(10, 10), Size = new Size(100, 30) };
            btnDelete = new Button { Text = "Sil", Location = new Point(120, 10), Size = new Size(100, 30) };
            btnRestore.Click += async (s, e) => await RestoreAsync();
            btnDelete.Click += async (s, e) => await DeleteAsync();
            panel.Controls.AddRange(new Control[] { btnRestore, btnDelete });

            this.Controls.Add(listViewQuarantine);
            this.Controls.Add(panel);
            this.Controls.Add(lblInfo);
        }

        private void LoadEntries()
        {
            listViewQuarantine.Items.Clear();
            foreach (var e in _quarantineService.GetAllEntries())
            {
                var item = new ListViewItem(e.OriginalFileName);
                item.SubItems.Add(e.ThreatName);
                item.SubItems.Add(e.QuarantineDate.ToString("g"));
                item.Tag = e;
                listViewQuarantine.Items.Add(item);
            }
            lblInfo.Text = $"Karantinada {listViewQuarantine.Items.Count} dosya";
        }

        private async System.Threading.Tasks.Task RestoreAsync()
        {
            if (listViewQuarantine.SelectedItems.Count == 0) return;
            var entry = listViewQuarantine.SelectedItems[0].Tag as QuarantineEntry;
            if (entry != null && await _quarantineService.RestoreFileAsync(entry))
            {
                MessageBox.Show("Geri yüklendi");
                LoadEntries();
            }
        }

        private async System.Threading.Tasks.Task DeleteAsync()
        {
            if (listViewQuarantine.SelectedItems.Count == 0) return;
            var entry = listViewQuarantine.SelectedItems[0].Tag as QuarantineEntry;
            if (entry != null && await _quarantineService.DeleteFileAsync(entry))
            {
                MessageBox.Show("Silindi");
                LoadEntries();
            }
        }
    }
}
