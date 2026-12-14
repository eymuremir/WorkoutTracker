using System;
using System.Text.Json.Serialization;

namespace WorkoutTracker.Models;

/// <summary>
/// Tek bir antrenman kaydını temsil eden veri modeli.
/// JSON dosyasına bu sınıfın özellikleri olduğu gibi yazılır.
/// </summary>
public class WorkoutRecord
{
    // Her kayıt için benzersiz kimlik; güncelleme ve silme daima bu değer üzerinden yapılır.
    public Guid Id { get; set; } = Guid.NewGuid();

    // Hareket Adı (zorunlu)
    public string ExerciseName { get; set; } = "";

    // Kas Grubu (zorunlu): Göğüs, Sırt, Bacak, Omuz, Kol, Karın
    public string MuscleGroup { get; set; } = "";

    // Set Sayısı (1-20)
    public int Sets { get; set; }

    // Tekrar Sayısı (1-100)
    public int Reps { get; set; }

    // Ağırlık kg (0-500; 0 = vücut ağırlığı hareketi)
    public double WeightKg { get; set; }

    // Opsiyonel not
    public string Notes { get; set; } = "";

    // Son işlem (ekleme/güncelleme) tarihi
    public DateTime LastUpdated { get; set; } = DateTime.Now;

    // Aşağıdakiler yalnızca ekranda göstermek içindir, JSON'a yazılmaz.

    // Toplam hacim = set x tekrar x ağırlık
    [JsonIgnore]
    public double TotalVolume => Sets * Reps * WeightKg;

    // Listede hareket adının altında görünen kısa özet
    [JsonIgnore]
    public string ListSubtitle => $"{MuscleGroup}  •  {Sets} x {Reps}  •  {WeightKg:0.##} kg";
}
