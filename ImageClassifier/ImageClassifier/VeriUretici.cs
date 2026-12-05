using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace ImageClassifier
{
    // Daire, kare ve üçgen çizerek etiketli görüntü veri seti üretir
    public class VeriUretici
    {
        public static readonly string[] Kategoriler = { "daire", "kare", "ucgen" };
        private const int Boyut = 224;
        private readonly Random rastgele = new Random();

        public void Uret(string kok, int egitimAdedi, int testAdedi)
        {
            Uret(Path.Combine(kok, "veriseti"), egitimAdedi, "egitim", true);
            Uret(Path.Combine(kok, "test"), testAdedi, "test", false);
        }

        private void Uret(string hedefKlasor, int adet, string onEk, bool kategoriKlasoru)
        {
            if (Directory.Exists(hedefKlasor))
                Directory.Delete(hedefKlasor, true);

            foreach (string kategori in Kategoriler)
            {
                string klasor = kategoriKlasoru ? Path.Combine(hedefKlasor, kategori) : hedefKlasor;
                Directory.CreateDirectory(klasor);

                for (int i = 0; i < adet; i++)
                {
                    using Bitmap resim = Ciz(kategori);
                    resim.Save(Path.Combine(klasor, $"{onEk}_{kategori}_{i:000}.png"), ImageFormat.Png);
                }
            }
        }

        private Bitmap Ciz(string kategori)
        {
            var resim = new Bitmap(Boyut, Boyut);
            using Graphics g = Graphics.FromImage(resim);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(RastgeleRenk(190, 256));

            int boyut = rastgele.Next(80, 140);
            int merkezX = rastgele.Next(boyut / 2 + 20, Boyut - boyut / 2 - 20);
            int merkezY = rastgele.Next(boyut / 2 + 20, Boyut - boyut / 2 - 20);
            float yari = boyut / 2f;

            g.TranslateTransform(merkezX, merkezY);
            g.RotateTransform(rastgele.Next(0, 360));

            using var firca = new SolidBrush(RastgeleRenk(0, 150));
            switch (kategori)
            {
                case "daire":
                    g.FillEllipse(firca, -yari, -yari, boyut, boyut);
                    break;
                case "kare":
                    g.FillRectangle(firca, -yari, -yari, boyut, boyut);
                    break;
                default:
                    g.FillPolygon(firca, new[]
                    {
                        new PointF(0, -yari),
                        new PointF(-yari, yari),
                        new PointF(yari, yari)
                    });
                    break;
            }

            return resim;
        }

        private Color RastgeleRenk(int en, int fazla) =>
            Color.FromArgb(rastgele.Next(en, fazla), rastgele.Next(en, fazla), rastgele.Next(en, fazla));
    }
}