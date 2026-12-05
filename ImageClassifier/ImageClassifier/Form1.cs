using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ImageClassifier
{
    public partial class Form1 : Form
    {
        private readonly string kok = Path.Combine(AppContext.BaseDirectory, "veri");
        private readonly VeriUretici uretici = new VeriUretici();
        private readonly Siniflandirici siniflandirici;

        private readonly Button btnVeri = Dugme("1) Veri Seti Oluştur");
        private readonly Button btnEgit = Dugme("2) Modeli Eğit");
        private readonly Button btnSec = Dugme("3) Görüntü Seç ve Tahmin Et");
        private readonly PictureBox resimKutusu = new PictureBox
        { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        private readonly Label lblSonuc = new Label
        { Text = "Tahmin: -", Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8), Font = new Font("Segoe UI", 14, FontStyle.Bold) };
        private readonly TextBox txtGunluk = new TextBox
        { Dock = DockStyle.Bottom, Height = 120, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        private readonly Label lblDurum = new Label
        { Text = "Hazır", Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };

        public Form1()
        {
            InitializeComponent();
            Text = "ML.NET Görüntü Sınıflandırıcı";
            ClientSize = new Size(850, 650);
            siniflandirici = new Siniflandirici(kok);

            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            panel.Controls.AddRange(new Control[] { btnVeri, btnEgit, btnSec });

            Controls.Add(resimKutusu);
            Controls.Add(txtGunluk);
            Controls.Add(lblSonuc);
            Controls.Add(lblDurum);
            Controls.Add(panel);

            btnVeri.Click += btnVeri_Click;
            btnEgit.Click += btnEgit_Click;
            btnSec.Click += btnSec_Click;

            try
            {
                siniflandirici.ModeliYukle();
                lblDurum.Text = "Kayıtlı model yüklendi";
            }
            catch (FileNotFoundException)
            {
                lblDurum.Text = "Model yok. Önce veri seti oluşturup modeli eğitin.";
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Model yüklenemedi: " + ex.Message;
            }
        }

        private static Button Dugme(string yazi) => new Button { Text = yazi, AutoSize = true };

        private void Arayuzde(Action islem)
        {
            if (!IsDisposed && IsHandleCreated)
                BeginInvoke(islem);
        }

        private void Yaz(string mesaj) =>
            Arayuzde(() => txtGunluk.AppendText($"[{DateTime.Now:HH:mm:ss}] {mesaj}{Environment.NewLine}"));

        private void Mesgul(bool mesgul)
        {
            btnVeri.Enabled = !mesgul;
            btnEgit.Enabled = !mesgul;
            btnSec.Enabled = !mesgul;
        }

        private async void btnVeri_Click(object? sender, EventArgs e)
        {
            Mesgul(true);
            lblDurum.Text = "● Veri seti oluşturuluyor...";
            try
            {
                await Task.Run(() => uretici.Uret(kok, 40, 3));
                Yaz("Veri seti oluşturuldu: 3 kategori (daire, kare, ucgen), kategori başına 40 görüntü.");
                Yaz("Test görüntüleri: " + Path.Combine(kok, "test"));
                lblDurum.Text = "Veri seti hazır";
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Veri seti oluşturulamadı";
                MessageBox.Show("Veri seti oluşturulamadı: " + ex.Message);
            }
            finally
            {
                Mesgul(false);
            }
        }

        private async void btnEgit_Click(object? sender, EventArgs e)
        {
            if (!Directory.Exists(Path.Combine(kok, "veriseti")))
            {
                MessageBox.Show("Önce veri setini oluşturun.");
                return;
            }

            Mesgul(true);
            lblDurum.Text = "● Model eğitiliyor, birkaç dakika sürebilir (ilk seferde internet gerekir)...";
            try
            {
                string ozet = await Task.Run(() =>
                    siniflandirici.Egit(m => Arayuzde(() => lblDurum.Text = "● " + m)));

                Yaz(ozet);
                lblDurum.Text = "Model hazır";
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Eğitim başarısız";
                MessageBox.Show("Eğitim başarısız: " + ex.Message);
            }
            finally
            {
                Mesgul(false);
            }
        }

        private void btnSec_Click(object? sender, EventArgs e)
        {
            string testKlasoru = Path.Combine(kok, "test");

            using var pencere = new OpenFileDialog { Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp" };
            if (Directory.Exists(testKlasoru))
                pencere.InitialDirectory = testKlasoru;

            if (pencere.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                using Image ham = Image.FromFile(pencere.FileName);
                Image? eski = resimKutusu.Image;
                resimKutusu.Image = new Bitmap(ham);
                eski?.Dispose();

                TahminSonucu sonuc = siniflandirici.Tahmin(pencere.FileName);
                lblSonuc.Text = $"Tahmin: {sonuc.Etiket} (güven %{sonuc.Guven * 100:F1})";
                Yaz($"{Path.GetFileName(pencere.FileName)} -> {sonuc.Ayrinti}");
                lblDurum.Text = "Tahmin tamamlandı";
            }
            catch (FileNotFoundException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message);
            }
            catch (OutOfMemoryException)
            {
                MessageBox.Show("Seçilen dosya geçerli bir resim değil.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Tahmin yapılamadı: " + ex.Message);
            }
        }
    }
}