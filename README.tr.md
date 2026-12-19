# Touch Edge

[English](README.md) | **Türkçe**

Dizüstü bilgisayarının dokunmatik yüzeyinin (touchpad) kenarlarını ve köşelerini kısayola çeviren, ücretsiz ve açık kaynaklı bir Windows uygulaması.

Parmağını dokunmatik yüzeyin sağ kenarında yukarı kaydır, ses açılsın. Sol kenarda kaydır, ekran parlaklığı değişsin. Bir köşeye iki kez dokun, en sevdiğin program açılsın. Hangi kenarın ve köşenin ne yapacağına sen karar verirsin.

![Ayarlar penceresi](docs/settings-tr.png)

## İndir

**[TouchEdge.exe'yi indir](https://github.com/uekmekci/touch-edge/releases/latest/download/TouchEdge.exe)** (yaklaşık 56 MB)

Kurulum yok. İndirdiğin dosyayı istediğin bir klasöre koy ve çift tıkla. Ayrıca .NET ya da başka bir şey kurman gerekmez.

> **İlk açılışta mavi "Windows kişisel bilgisayarınızı korudu" uyarısı çıkabilir.** Program dijital olarak imzalı olmadığı için Windows tanımıyor. "Ek bilgi"ye, sonra "Yine de çalıştır"a tıkla. Kaynak kodun tamamı bu sayfada; istersen kendin derleyebilirsin.

## Gerekenler

- Windows 10 (sürüm 2004 ve sonrası) ya da Windows 11, 64 bit
- **Precision Touchpad** (hassas dokunmatik yüzey). Son yıllarda üretilen dizüstülerin neredeyse hepsinde var. Emin değilsen: Ayarlar > Bluetooth ve cihazlar > Dokunmatik yüzey sayfasında hareket ayarları görünüyorsa seninki de öyledir.

Touch Edge harici farede ya da masaüstü bilgisayarda bir işe yaramaz; yalnızca dokunmatik yüzey içindir.

## Ne yapar

Dokunmatik yüzeyin dört kenarı ve dört köşesi vardır. Her birine ayrı bir eylem atanır.

**Kenarlar** tek parmakla, kenar boyunca kaydırılır:

| Eylem | Ne olur |
|---|---|
| Ses düzeyi | Kaydırdıkça ses açılır ya da kısılır |
| Ekran parlaklığı | Dizüstü ekranının, destekliyorsa harici monitörün parlaklığı değişir |
| Parça değiştir | İleri kaydır: sonraki şarkı. Geri kaydır: önceki şarkı |
| Pencere değiştir | Açık pencereler arasında gezinirsin (Alt+Tab gibi); parmağını kaldırınca seçili pencere öne gelir |

**Köşeler** iki kez dokunularak tetiklenir. Köşelere ve istersen kenarlara şunlar atanabilir:

| Eylem | Ne olur |
|---|---|
| Sesi kapat / aç | Ses kapanır, yeniden yapınca açılır |
| Oynat / Duraklat | Çalan müzik ya da video durur, devam eder |
| Sonraki / Önceki parça | Şarkı değişir |
| Program veya bağlantı aç | Seçtiğin program, dosya ya da internet adresi açılır |

Her eylemde ekranın üstünde kısa bir gösterge belirir:

![Ekran göstergesi](docs/osd.png)

### Varsayılan düzen

| Bölge | Eylem |
|---|---|
| Sağ kenar | Ses düzeyi |
| Sol kenar | Ekran parlaklığı |
| Üst kenar | Pencere değiştir |
| Alt kenar | Parça değiştir |
| Sağ üst köşe | Sesi kapat / aç |
| Diğer köşeler | Boş |

## Nasıl ayarlanır

Program açıldığında ayarlar penceresi gelir. Sonradan açmak için saatin yanındaki Touch Edge simgesine tıkla ya da TouchEdge.exe'yi yeniden çalıştır.

1. Soldaki dokunmatik yüzey çiziminde bir kenara ya da köşeye tıkla.
2. Sağdaki listeden o bölgenin yapacağı işi seç.

Değişiklikler anında kaydedilir; "Tamam" düğmesi yoktur.

### Program ya da bağlantı açtırmak

"Program veya bağlantı aç"ı seçtiğinde Touch Edge bilgisayarında kurulu bütün programları listeler. Bu, Başlat menüsündeki "Tüm uygulamalar" ile aynı listedir.

![Program seçici](docs/picker-tr.png)

- **Kurulu bir program:** listeyi daraltmak için birkaç harf yaz, sonra programa tıkla.
- **Bir bağlantı:** adresi yaz ya da yapıştır (örneğin `https://youtube.com`) ve en üstte beliren "Aç:" satırına tıkla.
- **Listede olmayan bir program** (kurulum gerektirmeyen taşınabilir bir program, bir betik, bir belge): en alttaki "Listede yok mu? Dosyadan seç…" satırına tıkla ve dosyayı göster.

### Diğer ayarlar

- **Hassasiyet:** Aynı kaydırma mesafesinin sesi ya da parlaklığı ne kadar değiştireceği.
- **Kenar genişliği:** Kenardan ne kadar içerisi "kenar" sayılsın. Yanlışlıkla tetikleniyorsa "Dar", zor tutturuyorsan "Geniş" seç.
- **Dil:** Türkçe ya da İngilizce. Program ilk açılışta Windows'un diliyle başlar.
- **Hareketler etkin:** Programı kapatmadan hareketleri geçici olarak durdurur.
- **Windows ile başlat:** Oturum açtığında Touch Edge sessizce arka planda başlar.

Klavyeyle: sol/sağ ok bölge değiştirir, yukarı/aşağı ok eylem değiştirir, Esc pencereyi kapatır.

Pencereyi kapatmak programı kapatmaz. Tamamen kapatmak için saatin yanındaki simgeye sağ tıklayıp "Çıkış"ı seç.

## Bilinmesi gerekenler

- Kenarda kaydırırken fare imleci yerinde durur. Parmağını kenardan içeri doğru çekersen birkaç milimetre sonra imleç yeniden hareket eder; yani kenardan başlayan normal fare hareketlerin bozulmaz.
- İki parmakla dokunmak ya da yüzeye basarak tıklamak hareketi iptal eder.
- Yönetici olarak çalışan bir pencere (örneğin Görev Yöneticisi) öndeyken hareketler algılanmayabilir. Bu bir Windows kısıtlamasıdır.
- Harici monitör parlaklığı için monitörün DDC/CI desteklemesi ve bu özelliğin monitör menüsünde açık olması gerekir. Parlaklık, fare imlecinin bulunduğu ekrana uygulanır.
- Klavye ışığı ayarı yoktur; Windows'ta bunun tüm markalarda çalışan ortak bir yolu bulunmuyor.

## Kaldırma

1. Ayarlar penceresinde "Windows ile başlat"ı kapat.
2. Saatin yanındaki simgeye sağ tıklayıp "Çıkış" de.
3. TouchEdge.exe'yi sil. Ayarların da silinsin istersen `%APPDATA%\TouchEdge` klasörünü sil.

## Gizlilik

Touch Edge internete bağlanmaz, hiçbir veri toplamaz ve göndermez. Dokunmatik yüzey verisi yalnızca hareketi tanımak için o an bellekte işlenir. Diske yazılan tek şey kendi ayar dosyasıdır.

## Kaynaktan derleme

[.NET 11 SDK](https://dotnet.microsoft.com/download) gerekir. Başka bağımlılık yoktur.

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o yayin
```

Çıktı `yayin\TouchEdge.exe` olur. Geliştirirken işe yarayan iki denetim:

```powershell
dotnet build -c Release
dotnet bin\Release\net11.0-windows10.0.19041.0\TouchEdge.dll --test   # hareket tanıma mantığı
dotnet bin\Release\net11.0-windows10.0.19041.0\TouchEdge.dll --tani   # dokunmatik yüzey, ses ve parlaklık erişimini yoklar
```

| Dosya | İçerik |
|---|---|
| `Dokunmatik.cs` | Dokunmatik yüzeyin ham HID verisini okur |
| `Hareket.cs` | Kenar kaydırma ve köşe dokunuşlarını tanır |
| `Eylemler.cs` | Ses, parlaklık ve medya denetimi |
| `Uygulamalar.cs` | Kurulu program listesi ve program simgeleri |
| `Gosterge.cs` | Ekran göstergesi |
| `Ayarlar.cs`, `Ayar.cs` | Ayarlar penceresi, ayar dosyası, iki dil |
| `Program.cs` | Başlangıç, tepsi simgesi, hareketleri eylemlere bağlama |

## Katkı ve sorun bildirme

Bir hata bulduysan ya da önerin varsa [Issues](https://github.com/uekmekci/touch-edge/issues) sayfasından yaz. Dokunmatik yüzeyin tanınmıyorsa dizüstünün marka ve modelini eklersen yardımcı olur.

Fikir, Mac için yapılmış Brink adlı araçtan esinlenmiştir; Touch Edge ondan bağımsız, sıfırdan yazılmış bir Windows uygulamasıdır.

## Geliştiricinin diğer işleri

Aynı geliştiricinin diğer uygulama ve oyunları: **[uekmekci.github.io](https://uekmekci.github.io)**

## Lisans

[MIT](LICENSE). Dilediğin gibi kullanabilir, değiştirebilir ve dağıtabilirsin.
