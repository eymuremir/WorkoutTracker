using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using WorkoutTracker.Models;
using WorkoutTracker.Services;

namespace WorkoutTracker;

public partial class MainWindow : Window
{
    private readonly JsonStorageService _storage = new();

    // Tüm kayıtların tutulduğu ANA liste. Ekleme/güncelleme/silme hep bunun üzerinde yapılır.
    private List<WorkoutRecord> _allRecords = new();

    // Ekranda (ListBox'ta) görünen FİLTRELENMİŞ liste. Sadece gösterim içindir.
    private readonly ObservableCollection<WorkoutRecord> _visibleRecords = new();

    // Pencere tamamen hazır olmadan olayların çalışmasını engeller.
    private bool _ready;

    // Listeyi program yeniden kurarken SelectionChanged olayını yok saymak için.
    private bool _suppressSelection;

    public MainWindow()
    {
        InitializeComponent();

        RecordList.ItemsSource = _visibleRecords;

        // Uygulama açılırken dosyadan son hâli yükle
        _allRecords = _storage.Load();

        ApplyFilter();
        ShowDetail(null);
        UpdateButtons();
        _ready = true;

        if (_storage.LastError != "")
            ShowError(_storage.LastError);
        else
            ShowSuccess($"{_allRecords.Count} kayıt yüklendi. Dosya: {_storage.FilePath}");
    }

    // ---------------------------------------------------------------
    // FİLTRELEME
    // ---------------------------------------------------------------

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_ready) ApplyFilter();
    }

    private void OnFilterSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready) ApplyFilter();
    }

    private void OnClearFilterClick(object? sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        FilterCombo.SelectedIndex = 0; // "Tümü"
        ApplyFilter();
        ShowSuccess("Filtre temizlendi, tüm kayıtlar gösteriliyor.");
    }

    // _allRecords listesini arama metni ve kas grubuna göre süzüp _visibleRecords'a doldurur.
    private void ApplyFilter()
    {
        Guid? selectedId = (RecordList.SelectedItem as WorkoutRecord)?.Id;

        string text = (SearchBox.Text ?? "").Trim();
        string group = (FilterCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tümü";

        var result = _allRecords.Where(r =>
            (text == "" || r.ExerciseName.Contains(text, StringComparison.InvariantCultureIgnoreCase)) &&
            (group == "Tümü" || r.MuscleGroup == group));

        _suppressSelection = true;
        _visibleRecords.Clear();
        foreach (var r in result)
            _visibleRecords.Add(r);

        // Seçili kayıt hâlâ görünüyorsa seçimi Id ile geri kur
        if (selectedId != null)
            RecordList.SelectedItem = _visibleRecords.FirstOrDefault(r => r.Id == selectedId);
        _suppressSelection = false;

        CountText.Text = $"Gösterilen: {_visibleRecords.Count} / Toplam: {_allRecords.Count}";

        // Seçili kayıt filtre yüzünden kaybolduysa formu da sıfırla
        if (selectedId != null && RecordList.SelectedItem == null)
            ResetForm();
        else
        {
            ShowDetail(RecordList.SelectedItem as WorkoutRecord);
            UpdateButtons();
        }
    }

    // ---------------------------------------------------------------
    // LİSTEDEN SEÇİM
    // ---------------------------------------------------------------

    private void OnRecordSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _suppressSelection) return;

        var rec = RecordList.SelectedItem as WorkoutRecord;
        if (rec != null) FillForm(rec);
        ShowDetail(rec);
        UpdateButtons();
    }

    private void FillForm(WorkoutRecord rec)
    {
        ExerciseBox.Text = rec.ExerciseName;
        MuscleCombo.SelectedItem = MuscleCombo.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(i => i.Content?.ToString() == rec.MuscleGroup);
        SetsBox.Text = rec.Sets.ToString();
        RepsBox.Text = rec.Reps.ToString();
        WeightBox.Text = rec.WeightKg.ToString("0.##", CultureInfo.CurrentCulture);
        NotesBox.Text = rec.Notes;
    }

    private void ShowDetail(WorkoutRecord? rec)
    {
        if (rec == null)
        {
            DetailText.Text = "Henüz bir kayıt seçilmedi. Soldaki listeden bir kayda tıklayın.";
            return;
        }

        string notes = string.IsNullOrWhiteSpace(rec.Notes) ? "(not yok)" : rec.Notes;
        DetailText.Text =
            $"Hareket: {rec.ExerciseName}\n" +
            $"Kas Grubu: {rec.MuscleGroup}\n" +
            $"Set x Tekrar: {rec.Sets} x {rec.Reps}\n" +
            $"Ağırlık: {rec.WeightKg:0.##} kg\n" +
            $"Toplam Hacim: {rec.TotalVolume:0.##} kg (set x tekrar x ağırlık)\n" +
            $"Son İşlem Tarihi: {rec.LastUpdated:dd.MM.yyyy HH:mm}\n" +
            $"Notlar: {notes}";
    }

    // Güncelle ve Sil butonları yalnızca bir kayıt seçiliyken açık olsun
    private void UpdateButtons()
    {
        bool hasSelection = RecordList.SelectedItem != null;
        UpdateButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
    }

    // Formu ve seçimi temizler
    private void ResetForm()
    {
        _suppressSelection = true;
        RecordList.SelectedItem = null;
        _suppressSelection = false;

        ExerciseBox.Text = "";
        MuscleCombo.SelectedItem = null;
        SetsBox.Text = "";
        RepsBox.Text = "";
        WeightBox.Text = "";
        NotesBox.Text = "";

        ShowDetail(null);
        UpdateButtons();
    }

    private void OnNewClick(object? sender, RoutedEventArgs e)
    {
        ResetForm();
        ShowSuccess("Form temizlendi, yeni kayıt girebilirsiniz.");
    }

    // ---------------------------------------------------------------
    // DOĞRULAMA
    // ---------------------------------------------------------------

    // Formdaki değerleri okur ve denetler. Hata varsa false döner, error içinde Türkçe açıklama olur.
    private bool TryReadForm(out WorkoutRecord data, out string error)
    {
        data = new WorkoutRecord();
        var errors = new List<string>();

        // Hareket adı: boş veya sadece boşluk olamaz
        string name = (ExerciseBox.Text ?? "").Trim();
        if (name == "")
            errors.Add("Hareket Adı boş olamaz.");

        // Kas grubu seçili olmalı
        string group = (MuscleCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
        if (group == "")
            errors.Add("Kas Grubu seçilmelidir.");

        // Set: tam sayı, 1-20
        int sets = 0;
        if (!int.TryParse((SetsBox.Text ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out sets)
            || sets < 1 || sets > 20)
            errors.Add("Set Sayısı 1 ile 20 arasında bir tam sayı olmalıdır.");

        // Tekrar: tam sayı, 1-100
        int reps = 0;
        if (!int.TryParse((RepsBox.Text ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out reps)
            || reps < 1 || reps > 100)
            errors.Add("Tekrar Sayısı 1 ile 100 arasında bir tam sayı olmalıdır.");

        // Ağırlık: virgül de nokta da kabul edilir (virgül noktaya çevrilir), 0-500
        double weight = 0;
        string weightText = (WeightBox.Text ?? "").Trim().Replace(',', '.');
        if (!double.TryParse(weightText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out weight)
            || !(weight >= 0 && weight <= 500))
            errors.Add("Ağırlık 0 ile 500 arasında bir sayı olmalıdır (ondalık için virgül veya nokta kullanın).");

        error = string.Join("  |  ", errors);
        if (errors.Count > 0) return false;

        data.ExerciseName = name;
        data.MuscleGroup = group;
        data.Sets = sets;
        data.Reps = reps;
        data.WeightKg = weight;
        data.Notes = (NotesBox.Text ?? "").Trim();
        return true;
    }

    // ---------------------------------------------------------------
    // EKLE / GÜNCELLE / SİL
    // ---------------------------------------------------------------

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        if (!TryReadForm(out var data, out var error))
        {
            ShowError(error);
            return;
        }

        data.LastUpdated = DateTime.Now;
        _allRecords.Add(data);

        bool saved = _storage.Save(_allRecords); // her işlemden hemen sonra dosyaya yaz
        ApplyFilter();
        ResetForm();

        bool visible = _visibleRecords.Any(r => r.Id == data.Id);
        string hiddenNote = visible ? "" : " (Aktif filtre nedeniyle listede görünmüyor, filtreyi temizleyin.)";
        if (saved) ShowSuccess($"\"{data.ExerciseName}\" eklendi.{hiddenNote}");
        else ShowError(_storage.LastError);
    }

    private void OnUpdateClick(object? sender, RoutedEventArgs e)
    {
        var selected = RecordList.SelectedItem as WorkoutRecord;
        if (selected == null)
        {
            ShowError("Güncellemek için önce listeden bir kayıt seçin.");
            return;
        }

        if (!TryReadForm(out var data, out var error))
        {
            ShowError(error);
            return;
        }

        // Kaydı indekse veya ada göre DEĞİL, benzersiz Id ile ana listede buluyoruz.
        var target = _allRecords.FirstOrDefault(r => r.Id == selected.Id);
        if (target == null)
        {
            ShowError("Seçili kayıt bulunamadı.");
            return;
        }

        target.ExerciseName = data.ExerciseName;
        target.MuscleGroup = data.MuscleGroup;
        target.Sets = data.Sets;
        target.Reps = data.Reps;
        target.WeightKg = data.WeightKg;
        target.Notes = data.Notes;
        target.LastUpdated = DateTime.Now;

        bool saved = _storage.Save(_allRecords);
        ApplyFilter(); // listeyi yeniler, seçimi Id ile geri kurar

        if (saved) ShowSuccess($"\"{target.ExerciseName}\" güncellendi.");
        else ShowError(_storage.LastError);
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        var selected = RecordList.SelectedItem as WorkoutRecord;
        if (selected == null)
        {
            ShowError("Silmek için önce listeden bir kayıt seçin.");
            return;
        }

        Guid id = selected.Id;
        string name = selected.ExerciseName;

        // Kullanıcı "Evet, Sil" demeden silme yapılmaz
        var dialog = new ConfirmDialog(name);
        bool confirmed = await dialog.ShowDialog<bool>(this);
        if (!confirmed)
        {
            ShowSuccess("Silme işlemi iptal edildi.");
            return;
        }

        // Yine Id üzerinden ana listeden sil
        _allRecords.RemoveAll(r => r.Id == id);

        bool saved = _storage.Save(_allRecords);
        ApplyFilter();
        ResetForm();

        if (saved) ShowSuccess($"\"{name}\" silindi.");
        else ShowError(_storage.LastError);
    }

    // ---------------------------------------------------------------
    // DURUM MESAJI ÇUBUĞU
    // ---------------------------------------------------------------

    private void ShowSuccess(string message)
    {
        StatusBorder.Background = Brush.Parse("#D8F0DC");
        StatusText.Foreground = Brush.Parse("#1B5E20");
        StatusText.Text = message;
    }

    private void ShowError(string message)
    {
        StatusBorder.Background = Brush.Parse("#F9D9D9");
        StatusText.Foreground = Brush.Parse("#B00020");
        StatusText.Text = message;
    }
}
