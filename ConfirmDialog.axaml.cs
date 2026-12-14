using Avalonia.Controls;
using Avalonia.Interactivity;

namespace WorkoutTracker;

/// <summary>
/// Silme işlemi için küçük onay penceresi.
/// ShowDialog&lt;bool&gt; ile açılır: "Evet, Sil" -> true, "Vazgeç" veya pencereyi kapatma -> false.
/// </summary>
public partial class ConfirmDialog : Window
{
    // XAML yükleyicisi için parametresiz kurucu
    public ConfirmDialog()
    {
        InitializeComponent();
    }

    // Silinecek hareketin adını göstererek açar
    public ConfirmDialog(string exerciseName) : this()
    {
        NameText.Text = "Silinecek hareket: " + exerciseName;
    }

    private void OnYesClick(object? sender, RoutedEventArgs e) => Close(true);

    private void OnNoClick(object? sender, RoutedEventArgs e) => Close(false);
}
