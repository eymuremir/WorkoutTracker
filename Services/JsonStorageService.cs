using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using WorkoutTracker.Models;

namespace WorkoutTracker.Services;

/// <summary>
/// Kayıtları workouts.json dosyasına yazar ve dosyadan okur.
/// Load ve Save ayrı, sade metotlardır.
/// </summary>
public class JsonStorageService
{
    // Dosya, uygulamanın çalıştığı dizinde tutulur.
    private readonly string _filePath = Path.Combine(AppContext.BaseDirectory, "workouts.json");

    // WriteIndented: dosya okunabilir olsun. UnsafeRelaxedJsonEscaping: Türkçe karakterler ı gibi bozulmasın.
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string FilePath => _filePath;

    // Son hatanın mesajı (arayüzde göstermek için). Hata yoksa boş.
    public string LastError { get; private set; } = "";

    /// <summary>Dosyadan kayıtları okur. Dosya yoksa veya bozuksa boş liste döner, uygulama çökmez.</summary>
    public List<WorkoutRecord> Load()
    {
        LastError = "";
        try
        {
            if (!File.Exists(_filePath))
                return new List<WorkoutRecord>();

            string json = File.ReadAllText(_filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
                return new List<WorkoutRecord>();

            return JsonSerializer.Deserialize<List<WorkoutRecord>>(json, Options) ?? new List<WorkoutRecord>();
        }
        catch (Exception ex)
        {
            LastError = "Dosya okunamadı: " + ex.Message;
            Debug.WriteLine("[Load] " + ex);
            return new List<WorkoutRecord>();
        }
    }

    /// <summary>Verilen tüm kayıtları dosyaya yazar. Başarılıysa true döner.</summary>
    public bool Save(IEnumerable<WorkoutRecord> records)
    {
        LastError = "";
        try
        {
            string json = JsonSerializer.Serialize(records, Options);
            File.WriteAllText(_filePath, json, new UTF8Encoding(false));
            return true;
        }
        catch (Exception ex)
        {
            LastError = "Dosyaya yazılamadı: " + ex.Message;
            Debug.WriteLine("[Save] " + ex);
            return false;
        }
    }
}
