using System.Text.Json;
using OpenCvSharp;

namespace FaceRecognition.Services;

public sealed record SampleEntry(string Label, string FileName);

/// <summary>Stores consented face crops locally; never uploads images.</summary>
public sealed class SampleStore
{
    private readonly string directory;
    private readonly List<SampleEntry> entries;
    public IReadOnlyList<SampleEntry> Entries => entries.AsReadOnly();
    public SampleStore(string directory)
    {
        this.directory = directory;
        Directory.CreateDirectory(directory);
        var manifest = Path.Combine(directory, "samples.json");
        entries = File.Exists(manifest)
            ? JsonSerializer.Deserialize<List<SampleEntry>>(File.ReadAllText(manifest)) ?? [] : [];
        if (entries.Any(e => string.IsNullOrWhiteSpace(e.Label) || e.FileName != Path.GetFileName(e.FileName) || !File.Exists(Path.Combine(directory, e.FileName))))
            throw new InvalidDataException("Yerel örnek listesi geçersiz veya bir örnek eksik. Veri klasörünü kontrol edin.");
    }

    public void Add(string label, Mat normalizedFace)
    {
        label = label.Trim();
        if (label.Length is < 1 or > 40 || label.Any(char.IsControl)) throw new ArgumentException("Etiket 1–40 karakter olmalı ve kontrol karakteri içermemeli.");
        var name = Guid.NewGuid().ToString("N") + ".png";
        var path = Path.Combine(directory, name);
        if (!Cv2.ImWrite(path, normalizedFace)) throw new IOException("Yüz örneği kaydedilemedi.");
        entries.Add(new SampleEntry(label, name));
        try { Save(); }
        catch { entries.RemoveAt(entries.Count - 1); File.Delete(path); throw; }
    }

    public IEnumerable<(string Label, string Path)> GetTrainingSamples() => entries.Select(e => (e.Label, Path.Combine(directory, e.FileName)));
    public void Clear()
    {
        var old = entries.ToArray();
        entries.Clear();
        try { Save(); } catch { entries.AddRange(old); throw; }
        foreach (var entry in old) File.Delete(Path.Combine(directory, entry.FileName));
    }
    private void Save()
    {
        var temp = Path.Combine(directory, "samples.json.tmp");
        File.WriteAllText(temp, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, Path.Combine(directory, "samples.json"), true);
    }
}
