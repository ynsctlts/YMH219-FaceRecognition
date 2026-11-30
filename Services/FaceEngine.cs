using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition.Services;

public sealed record FaceMatch(Rect Bounds, string Label, double? Distance);

/// <summary>Owns the native detector and recognizer. Called only on the UI thread.</summary>
public sealed class FaceEngine : IDisposable
{
    private readonly CascadeClassifier detector;
    private LBPHFaceRecognizer? recognizer;
    private Dictionary<int, string> labels = new();
    public double Threshold { get; set; } = 70;
    public bool IsTrained => recognizer is not null;

    public FaceEngine(string modelPath)
    {
        if (!File.Exists(modelPath)) throw new FileNotFoundException("Yüz algılama modeli bulunamadı. Assets klasörünü kontrol edin.", modelPath);
        detector = new CascadeClassifier(modelPath);
        if (detector.Empty()) throw new InvalidDataException("Yüz algılama modeli okunamadı.");
    }

    public Rect[] Detect(Mat image)
    {
        using var gray = Gray(image);
        return detector.DetectMultiScale(gray, 1.1, 5, HaarDetectionTypes.ScaleImage, new OpenCvSharp.Size(60, 60));
    }

    public static Mat Normalize(Mat image, Rect face)
    {
        using var crop = new Mat(image, face);
        using var gray = Gray(crop);
        var normalized = new Mat();
        Cv2.Resize(gray, normalized, new OpenCvSharp.Size(160, 160));
        return normalized;
    }

    private static Mat Gray(Mat image)
    {
        var gray = new Mat();
        if (image.Channels() == 1) image.CopyTo(gray);
        else Cv2.CvtColor(image, gray, image.Channels() == 4 ? ColorConversionCodes.BGRA2GRAY : ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);
        return gray;
    }

    public void Train(IEnumerable<(string Label, string Path)> samples)
    {
        var images = new List<Mat>();
        var ids = new List<int>();
        var names = new Dictionary<int, string>();
        LBPHFaceRecognizer? next = null;
        try
        {
            foreach (var sample in samples)
            {
                using var source = Cv2.ImRead(sample.Path, ImreadModes.Grayscale);
                if (source.Empty()) throw new InvalidDataException($"Örnek okunamadı: {sample.Path}");
                var image = new Mat();
                Cv2.Resize(source, image, new OpenCvSharp.Size(160, 160));
                images.Add(image);
                var id = names.FirstOrDefault(x => x.Value == sample.Label).Key;
                if (!names.ContainsValue(sample.Label)) { id = names.Count; names.Add(id, sample.Label); }
                ids.Add(id);
            }
            if (names.Count < 2) throw new InvalidOperationException("Eğitim için en az iki farklı etiket ekleyin.");
            next = LBPHFaceRecognizer.Create(1, 8, 8, 8);
            next.Train(images, ids);
            recognizer?.Dispose();
            recognizer = next;
            next = null;
            labels = names;
        }
        finally { next?.Dispose(); foreach (var image in images) image.Dispose(); }
    }

    public IReadOnlyList<FaceMatch> Analyze(Mat image)
    {
        return Detect(image).Select(rect =>
        {
            if (recognizer is null) return new FaceMatch(rect, "Eğitim yok", null);
            using var face = Normalize(image, rect);
            recognizer.Predict(face, out var id, out var distance);
            var label = distance <= Threshold && labels.TryGetValue(id, out var name) ? name : "Bilinmeyen";
            return new FaceMatch(rect, label, distance);
        }).ToArray();
    }

    public void Dispose() { recognizer?.Dispose(); detector.Dispose(); }
}
