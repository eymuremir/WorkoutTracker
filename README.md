# Antrenman ve Gelişim Günlüğü (WorkoutTracker)

C# ve Avalonia UI ile geliştirilmiş, üniversite dönem projesi olarak hazırlanan bir masaüstü antrenman kayıt uygulamasıdır.

---

## 1. Projenin Konusu ve Özeti

### Ne işe yarar?
Spor yapan kişilerin yaptıkları hareketleri (hareket adı, kas grubu, set, tekrar, ağırlık, not) kaydedip daha sonra listeleyebildiği, arayabildiği, düzenleyebildiği ve silebildiği basit bir antrenman günlüğüdür. Kayıtlar bir JSON dosyasında saklandığı için uygulama kapatılıp açıldığında veriler kaybolmaz.

### Kimin için?
Antrenmanlarını kâğıt veya not defteri yerine düzenli bir şekilde takip etmek isteyen bireysel sporcular ve spor salonuna yeni başlayanlar içindir.

### Hangi ihtiyacı karşılar?
- Hangi hareketi kaç set, kaç tekrar, kaç kg ile yaptığını unutmamak,
- Zaman içinde ağırlık ve hacim gelişimini görebilmek (toplam hacim = set x tekrar x ağırlık),
- Kayıtlar arasında hızlıca arama yapmak ve kas grubuna göre filtrelemek.

### Temel özellikler
- **Kayıt ekleme, listeleme, güncelleme ve silme (CRUD)**. Silmeden önce onay penceresi açılır.
- **Seçili Kayıt Ayrıntısı** kartı: tarih, notlar ve toplam hacim gibi bilgiler gösterilir.
- **Girdi doğrulama**: zorunlu alanlar, sayı türü ve aralık kontrolü, Türkçe hata mesajları. Ağırlıkta virgül ve nokta ikisi de kabul edilir.
- **Arama ve filtreleme**: hareket adına göre anlık arama (büyük/küçük harf duyarsız) ve kas grubuna göre filtre. "Filtreyi Temizle" butonu ile tüm kayıtlar geri gelir.
- **Güvenli güncelleme/silme**: işlemler liste sırasına veya hareket adına göre değil, her kayda ait benzersiz `Id` (Guid) değerine göre yapılır. Filtre açıkken veya aynı adlı iki kayıt varken bile doğru kayıt etkilenir.
- **JSON ile kalıcı saklama**: her ekleme, güncelleme ve silmeden sonra dosyaya yazılır.
- Başarılı işlemlerde yeşil, hatalarda kırmızı durum mesajı çubuğu.

### Adım adım kısa kullanım örneği
1. Uygulamayı açın. Daha önce kayıt varsa sol listede görünür.
2. Sağ taraftaki forma **Hareket Adı**: `Bench Press`, **Kas Grubu**: `Göğüs`, **Set**: `4`, **Tekrar**: `10`, **Ağırlık**: `62,5` yazın ve **Ekle** butonuna basın. Alt çubukta yeşil onay mesajı çıkar.
3. Soldaki listeden kaydı seçin. Form dolar ve "Seçili Kayıt Ayrıntısı" kartında toplam hacim (4 x 10 x 62,5 = 2500 kg) görünür.
4. Ağırlığı `65` yapıp **Güncelle** butonuna basın.
5. Arama kutusuna `bench` yazarak veya kas grubundan `Göğüs` seçerek listeyi daraltın; **Filtreyi Temizle** ile hepsini geri getirin.
6. Kaydı seçip **Sil** butonuna basın, açılan pencerede **Evet, Sil** deyin.
7. Boş bir forma dönmek için **Seçimi Temizle / Yeni Kayıt** butonunu kullanın.

---

## 2. Teknik Bilgiler

### Kullanılan sürümler
| Bileşen | Sürüm |
|---|---|
| .NET SDK | 8.0.428 (hedef çerçeve: `net8.0`) |
| Avalonia | 11.3.23 |
| Avalonia.Desktop | 11.3.23 |
| Avalonia.Themes.Fluent | 11.3.23 |

Ek paket yoktur: ReactiveUI, CommunityToolkit veya bağımlılık enjeksiyonu kullanılmamıştır. JSON işlemleri için .NET ile gelen `System.Text.Json` yeterlidir.

### Mimari
Sade bir **Model + JsonStorageService + Code-Behind** yapısı kullanılmıştır. Arayüz `MainWindow.axaml` içinde tanımlanır, olaylar (buton tıklaması, seçim değişimi vb.) doğrudan `MainWindow.axaml.cs` içindeki metotlara bağlanır.

### Önemli dosyalar
| Dosya | Görevi |
|---|---|
| `MainWindow.axaml` | Ana pencerenin arayüzü: sol panelde arama, filtre ve liste; sağ panelde form, butonlar, ayrıntı kartı; altta durum çubuğu. |
| `MainWindow.axaml.cs` | Tüm uygulama mantığı: ekleme, güncelleme, silme, doğrulama, arama/filtreleme, durum mesajları. Ana liste `_allRecords`, ekranda görünen liste `_visibleRecords` olarak ayrı tutulur. |
| `Models/WorkoutRecord.cs` | Bir antrenman kaydının veri modeli (`Id`, `ExerciseName`, `MuscleGroup`, `Sets`, `Reps`, `WeightKg`, `Notes`, `LastUpdated`). |
| `Services/JsonStorageService.cs` | `Load()` ile dosyadan okuma, `Save()` ile dosyaya yazma. Hatalar yakalanır, uygulama çökmez. |
| `ConfirmDialog.axaml` / `.axaml.cs` | Silme öncesi "Bu kaydı silmek istediğinize emin misiniz?" onay penceresi (harici kütüphane yok). |
| `App.axaml` / `App.axaml.cs` | Uygulama teması (Fluent) ve ana pencerenin oluşturulması. |
| `Program.cs` | Uygulamanın giriş noktası. |

### Veri saklama
- Kayıtlar, uygulamanın çalıştığı dizindeki **`workouts.json`** dosyasına yazılır (`Path.Combine(AppContext.BaseDirectory, "workouts.json")`). `dotnet run` ile çalıştırıldığında bu dizin `bin/Debug/net8.0/` klasörüdür.
- Dosya `WriteIndented = true` ile okunabilir biçimde ve Türkçe karakterler bozulmadan kaydedilir.
- **İlk açılış:** uygulama başlarken `Load()` çağrılır. `workouts.json` yoksa veya boşsa uygulama çökmeden boş bir listeyle başlar. Dosya varsa kayıtlar yüklenir ve sol listede görünür.
- Ekleme, güncelleme ve silme işlemlerinin her birinden hemen sonra `Save()` çağrılır.

---

## 3. Çalıştırma Adımları

### Gerekenler
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Visual Studio gerekmez).
- Git (projeyi GitHub'dan indirmek için).

Kurulumu kontrol etmek için:
```
dotnet --list-sdks
```
Çıktıda `8.x` ile başlayan bir satır görünmelidir.

### Adımlar
1. Projeyi indirin:
   ```
   git clone https://github.com/eymuremir/WorkoutTracker.git
   ```
2. Proje klasörüne girin. `WorkoutTracker.csproj` dosyasının bulunduğu klasördür:
   ```
   cd WorkoutTracker
   ```
3. Paketleri indirin:
   ```
   dotnet restore
   ```
4. Uygulamayı derleyip çalıştırın:
   ```
   dotnet run
   ```

İsterseniz önce yalnızca derleme denemesi için `dotnet build` komutunu kullanabilirsiniz. Visual Studio veya Rider ile açmak isterseniz `WorkoutTracker.csproj` dosyasını açmanız yeterlidir.
