using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.ML;
using Microsoft.ML.Transforms;
using Microsoft.ML.Vision;

namespace ImageClassifier
{
    public class ModelInput
    {
        public byte[] Image { get; set; } = Array.Empty<byte>();
        public uint LabelAsKey { get; set; }
        public string ImagePath { get; set; } = "";
        public string Label { get; set; } = "";
    }

    public class ModelOutput
    {
        public string ImagePath { get; set; } = "";
        public string Label { get; set; } = "";
        public string PredictedLabel { get; set; } = "";
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    public class TahminSonucu
    {
        public string Etiket { get; set; } = "";
        public float Guven { get; set; }
        public string Ayrinti { get; set; } = "";
    }

    // Modeli eğiten, kaydeden, yükleyen ve tahmin yapan sınıf
    public class Siniflandirici
    {
        private readonly MLContext ml = new MLContext(seed: 1);
        private readonly string kok;
        private PredictionEngine<ModelInput, ModelOutput>? motor;
        private string[] etiketler = Array.Empty<string>();

        public Siniflandirici(string kok) => this.kok = kok;

        private string VeriKlasoru => Path.Combine(kok, "veriseti");
        private string ModelYolu => Path.Combine(kok, "model.zip");
        private string EtiketYolu => Path.Combine(kok, "etiketler.txt");

        public bool ModelHazir => motor != null;

        public string Egit(Action<string> durum)
        {
            if (!Directory.Exists(VeriKlasoru))
                throw new DirectoryNotFoundException("Veri seti bulunamadı. Önce veri setini oluşturun.");

            string[] kategoriler = Directory.GetDirectories(VeriKlasoru)
                .Select(d => Path.GetFileName(d))
                .OrderBy(a => a, StringComparer.Ordinal)
                .ToArray();

            if (kategoriler.Length < 2)
                throw new InvalidOperationException("En az iki kategori gerekli.");

            var girdiler = new List<ModelInput>();
            foreach (string kategori in kategoriler)
            {
                foreach (string dosya in Directory.GetFiles(Path.Combine(VeriKlasoru, kategori), "*.png"))
                {
                    girdiler.Add(new ModelInput
                    {
                        ImagePath = Path.Combine(kategori, Path.GetFileName(dosya)),
                        Label = kategori
                    });
                }
            }

            if (girdiler.Count < 10)
                throw new InvalidOperationException("Veri seti çok küçük.");

            IDataView ham = ml.Data.LoadFromEnumerable(girdiler);
            IDataView karisik = ml.Data.ShuffleRows(ham);

            var onIsleme = ml.Transforms.Conversion.MapValueToKey(
                    "LabelAsKey",
                    "Label",
                    1000000,
                    ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
                .Append(ml.Transforms.LoadRawImageBytes("Image", VeriKlasoru, "ImagePath"));

            IDataView islenmis = onIsleme.Fit(karisik).Transform(karisik);
            var bolme = ml.Data.TrainTestSplit(islenmis, testFraction: 0.2);

            string calisma = Path.Combine(kok, "calisma");
            Directory.CreateDirectory(calisma);

            var secenekler = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = "Image",
                LabelColumnName = "LabelAsKey",
                ValidationSet = bolme.TestSet,
                Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
                Epoch = 20,
                BatchSize = 10,
                MetricsCallback = m => durum(m.ToString()),
                TestOnTrainSet = false,
                ReuseTrainSetBottleneckCachedValues = true,
                ReuseValidationSetBottleneckCachedValues = true,
                WorkspacePath = calisma
            };

            var boru = ml.MulticlassClassification.Trainers.ImageClassification(secenekler)
                .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

            ITransformer model = boru.Fit(bolme.TrainSet);
            ml.Model.Save(model, bolme.TrainSet.Schema, ModelYolu);
            File.WriteAllLines(EtiketYolu, kategoriler);
            ModeliYukle();

            // Doğrulama kümesinde doğruluk hesapla
            var testler = ml.Data.CreateEnumerable<ModelInput>(bolme.TestSet, reuseRowObject: false).ToList();
            int dogru = testler.Count(t => motor!.Predict(t).PredictedLabel == t.Label);

            return $"Eğitim bitti. Kategoriler: {string.Join(", ", kategoriler)} | " +
                   $"Eğitim: {girdiler.Count - testler.Count}, doğrulama: {testler.Count} görüntü | " +
                   $"Doğrulama doğruluğu: %{100.0 * dogru / Math.Max(1, testler.Count):F1}";
        }

        public void ModeliYukle()
        {
            if (!File.Exists(ModelYolu) || !File.Exists(EtiketYolu))
                throw new FileNotFoundException("Eğitilmiş model bulunamadı. Önce modeli eğitin.");

            ITransformer model = ml.Model.Load(ModelYolu, out _);
            etiketler = File.ReadAllLines(EtiketYolu);
            motor = ml.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
        }

        public TahminSonucu Tahmin(string dosya)
        {
            if (motor == null)
                throw new InvalidOperationException("Model hazır değil. Önce modeli eğitin.");

            if (!File.Exists(dosya))
                throw new FileNotFoundException("Görüntü dosyası bulunamadı.");

            var girdi = new ModelInput { Image = File.ReadAllBytes(dosya), ImagePath = dosya };
            ModelOutput cikti = motor.Predict(girdi);

            var satirlar = cikti.Score.Select((p, i) =>
                $"{(i < etiketler.Length ? etiketler[i] : i.ToString())}: %{p * 100:F1}");

            return new TahminSonucu
            {
                Etiket = cikti.PredictedLabel,
                Guven = cikti.Score.Length > 0 ? cikti.Score.Max() : 0,
                Ayrinti = string.Join(" | ", satirlar)
            };
        }
    }
}