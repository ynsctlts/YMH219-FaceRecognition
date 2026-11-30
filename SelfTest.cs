using FaceRecognition.Services;
using OpenCvSharp;
using System.Text.Json;

namespace FaceRecognition;

internal static class SelfTest
{
    public static int Run()
    {
        Directory.CreateDirectory("artifacts");
        var log = new List<string>();
        var temp = Path.Combine(Path.GetTempPath(), "YMH219-Test-" + Guid.NewGuid().ToString("N"));
        void Check(bool condition, string name) { if (!condition) throw new Exception(name); log.Add("PASS: " + name); }
        void Throws<T>(Action action, string name) where T : Exception
        {
            try { action(); } catch (T) { log.Add("PASS: " + name); return; }
            throw new Exception("Expected error: " + name);
        }
        try
        {
            var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
            Throws<FileNotFoundException>(() => { using var missing = new FaceEngine(Path.Combine(temp, "missing.xml")); }, "Missing model handled");
            using var engine = new FaceEngine(Path.Combine(assets, "haarcascade_frontalface_default.xml"));
            using var blank = new Mat(300, 300, MatType.CV_8UC3, Scalar.Black);
            Check(engine.Detect(blank).Length == 0, "No face in blank image");
            using var sheet = Cv2.ImRead(Path.Combine(assets, "demo-faces.png"));
            Check(!sheet.Empty(), "Bundled demo image loads");
            var detections = engine.Analyze(sheet);
            Check(detections.Count == 4, "Four faces detected in demo sheet");
            Check(detections.All(x => x.Distance is null && x.Label == "Eğitim yok"), "Untrained results explicit");
            var store = new SampleStore(temp);
            var normalized = new List<Mat>();
            try
            {
                for (var row = 0; row < 2; row++)
                for (var col = 0; col < 2; col++)
                {
                    using var cell = new Mat(sheet, new Rect(col * sheet.Width / 2, row * sheet.Height / 2, sheet.Width / 2, sheet.Height / 2));
                    var faces = engine.Detect(cell);
                    Check(faces.Length == 1, $"One face in cell {row},{col}");
                    var face = FaceEngine.Normalize(cell, faces[0]);
                    normalized.Add(face);
                    store.Add(col == 0 ? "Demo A (sentetik)" : "Demo B (sentetik)", face);
                }
                Throws<ArgumentException>(() => store.Add("  ", normalized[0]), "Empty label rejected");
                Check(store.Entries.Count == 4, "Four persisted samples");
                var reloaded = new SampleStore(temp);
                Check(reloaded.Entries.Count == 4, "Manifest reload preserves samples");
                Throws<InvalidOperationException>(() => engine.Train(store.GetTrainingSamples().Where(s => s.Label.StartsWith("Demo A"))), "Single label training rejected");
                engine.Train(store.GetTrainingSamples());
                Check(engine.IsTrained, "Two label LBPH training succeeds");
                var predictions = engine.Analyze(sheet);
                foreach (var match in predictions)
                {
                    var expected = match.Bounds.X < sheet.Width / 2 ? "Demo A (sentetik)" : "Demo B (sentetik)";
                    log.Add($"INFO: {expected}: predicted {match.Label}, distance {match.Distance:F2}");
                    Check(match.Label == expected, "Demo face classified as " + expected);
                }
                engine.Threshold = .001;
                Check(engine.Analyze(sheet).Any(x => x.Label == "Bilinmeyen"), "Strict threshold rejects unfamiliar crop");
                store.Clear();
                Check(new SampleStore(temp).Entries.Count == 0, "Clear persists empty sample list");
                Check(!Directory.EnumerateFiles(temp, "*.png").Any(), "Clear deletes local face crops");
                File.WriteAllText(Path.Combine(temp, "samples.json"), JsonSerializer.Serialize(new[] { new SampleEntry("bad", "../outside.png") }));
                Throws<InvalidDataException>(() => _ = new SampleStore(temp), "Unsafe manifest path rejected");
            }
            finally { foreach (var image in normalized) image.Dispose(); }
            File.WriteAllLines("artifacts/self-test.txt", log);
            return 0;
        }
        catch (Exception ex) { log.Add("FAIL: " + ex); File.WriteAllLines("artifacts/self-test.txt", log); return 1; }
        finally
        {
            // Delete only the unique test folder created by this invocation.
            if (Path.GetFullPath(temp).StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase) && Directory.Exists(temp))
                Directory.Delete(temp, true);
        }
    }
}
