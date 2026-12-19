# Kenar

Dizüstü bilgisayarının touchpad'inin kenarlarını ve köşelerini kısayola çeviren, ücretsiz ve açık kaynaklı bir Windows aracı.

Parmağını touchpad'in sağ kenarında yukarı kaydır, ses açılsın. Sol kenarda kaydır, ekran parlaklığı değişsin. Bir köşeye iki kez dokun, en sevdiğin program açılsın. Hangi kenarın ne yapacağına sen karar verirsin.

![Ayarlar penceresi](docs/ayarlar.png)

*English summary is [at the bottom](#english).*

## İndir

**[Kenar.exe'yi indir](https://github.com/uekmekci/kenar/releases/latest/download/Kenar.exe)** (yaklaşık 56 MB)

Kurulum yok. İndirdiğin dosyayı istediğin bir klasöre koy ve çift tıkla. Ayrıca .NET ya da başka bir şey kurman gerekmez.

> **İlk açılışta mavi "Windows kişisel bilgisayarınızı korudu" uyarısı çıkabilir.** Program dijital olarak imzalı olmadığı için Windows tanımıyor. "Ek bilgi"ye, sonra "Yine de çalıştır"a tıkla. Kaynak kodun tamamı bu sayfada; istersen kendin derleyebilirsin.

## Gerekenler

- Windows 10 (sürüm 2004 ve sonrası) ya da Windows 11, 64 bit
- **Precision Touchpad** (hassas dokunmatik yüzey). Son yıllarda üretilen dizüstülerin neredeyse hepsinde var. Emin değilsen: Ayarlar > Bluetooth ve cihazlar > Dokunmatik yüzey sayfasında hareket ayarları görünüyorsa seninki de öyledir.

Harici fareyle ya da masaüstü bilgisayarda bir işe yaramaz; yalnızca touchpad içindir.

## Ne yapar

Touchpad'in dört kenarı ve dört köşesi vardır. Her birine ayrı bir eylem atanır.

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

![Ekran göstergesi](docs/gosterge.png)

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

Program açıldığında ayarlar penceresi gelir. Sonradan açmak için saatin yanındaki Kenar simgesine tıkla ya da Kenar.exe'yi yeniden çalıştır.

1. Soldaki touchpad çiziminde bir kenara ya da köşeye tıkla.
2. Sağdaki listeden o bölgenin yapacağı işi seç.
3. "Program veya bağlantı aç"ı seçtiysen alttaki kutuya program yolunu ya da adresi yaz (örneğin `https://youtube.com`). Kutunun sağındaki simgeyle programı dosyalardan da seçebilirsin.

Değişiklikler anında kaydedilir; "Tamam" düğmesi yoktur.

Pencerenin altındaki ayarlar:

- **Hassasiyet:** Aynı kaydırma mesafesinin sesi ya da parlaklığı ne kadar değiştireceği.
- **Kenar genişliği:** Touchpad'in kenarından ne kadar içerisi "kenar" sayılsın. Yanlışlıkla tetikleniyorsa "Dar", zor tutturuyorsan "Geniş" seç.
- **Hareketler etkin:** Programı kapatmadan hareketleri geçici olarak durdurur.
- **Windows ile başlat:** Bilgisayar açıldığında Kenar sessizce arka planda başlar.

Klavyeyle: sol/sağ ok bölge değiştirir, yukarı/aşağı ok eylem değiştirir, Esc pencereyi kapatır.

Pencereyi kapatmak programı kapatmaz. Tamamen kapatmak için saatin yanındaki simgeye sağ tıklayıp "Çıkış"ı seç.

## Bilinmesi gerekenler

- Kenarda kaydırırken fare imleci yerinde durur. Parmağını kenardan içeri doğru çekersen birkaç milimetre sonra imleç yeniden hareket eder; yani kenardan başlayan normal fare hareketlerin bozulmaz.
- Touchpad'e iki parmakla dokunmak ya da basarak tıklamak hareketi iptal eder.
- Yönetici olarak çalışan bir pencere (örneğin Görev Yöneticisi) öndeyken hareketler algılanmayabilir. Bu bir Windows kısıtlamasıdır.
- Harici monitör parlaklığı için monitörün DDC/CI desteklemesi ve bu özelliğin monitör menüsünde açık olması gerekir. Parlaklık, fare imlecinin bulunduğu ekrana uygulanır.
- Klavye ışığı ayarı yoktur; Windows'ta bunun tüm markalarda çalışan ortak bir yolu bulunmuyor.

## Kaldırma

1. Ayarlar penceresinde "Windows ile başlat"ı kapat.
2. Saatin yanındaki simgeye sağ tıklayıp "Çıkış" de.
3. Kenar.exe'yi sil. Ayarların da silinsin istersen `%APPDATA%\Kenar` klasörünü sil.

## Gizlilik

Kenar internete bağlanmaz, hiçbir veri toplamaz ve göndermez. Touchpad verisi yalnızca hareketi tanımak için o an bellekte işlenir. Diske yazılan tek şey kendi ayar dosyasıdır.

## Kaynaktan derleme

[.NET 11 SDK](https://dotnet.microsoft.com/download) gerekir. Başka bağımlılık yoktur.

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o yayin
```

Çıktı `yayin\Kenar.exe` olur. Geliştirirken işe yarayan iki denetim:

```powershell
dotnet build -c Release
dotnet bin\Release\net11.0-windows10.0.19041.0\Kenar.dll --test   # hareket tanıma mantığı
dotnet bin\Release\net11.0-windows10.0.19041.0\Kenar.dll --tani   # touchpad, ses ve parlaklık erişimini yoklar
```

| Dosya | İçerik |
|---|---|
| `Dokunmatik.cs` | Touchpad'in ham HID verisini okur |
| `Hareket.cs` | Kenar kaydırma ve köşe dokunuşlarını tanır |
| `Eylemler.cs` | Ses, parlaklık ve medya denetimi |
| `Gosterge.cs` | Ekran göstergesi |
| `Ayarlar.cs`, `Ayar.cs` | Ayarlar penceresi ve ayar dosyası |
| `Program.cs` | Başlangıç, tepsi simgesi, hareketleri eylemlere bağlama |

## Katkı ve sorun bildirme

Bir hata bulduysan ya da önerin varsa [Issues](https://github.com/uekmekci/kenar/issues) sayfasından yaz. Touchpad'in tanınmıyorsa dizüstünün marka ve modelini eklersen yardımcı olur.

Fikir, Mac için yapılmış Brink adlı araçtan esinlenmiştir; Kenar ondan bağımsız, sıfırdan yazılmış bir Windows uygulamasıdır.

## Lisans

[MIT](LICENSE). Dilediğin gibi kullanabilir, değiştirebilir ve dağıtabilirsin.

---

## English

**Kenar** ("edge" in Turkish) is a free, open-source Windows tray app that turns the edges and corners of your laptop's touchpad into shortcuts.

- Slide one finger along an edge: volume, screen brightness, next/previous track, or window switching.
- Double-tap a corner: mute, play/pause, next/previous track, or open any program, file or link.
- Every edge and corner is configurable from a single settings window.

**[Download Kenar.exe](https://github.com/uekmekci/kenar/releases/latest/download/Kenar.exe)**, put it anywhere and run it. No installer, nothing else to install. Windows SmartScreen may warn on first launch because the file is not code-signed: choose "More info", then "Run anyway".

Requires 64-bit Windows 10 (2004+) or Windows 11 and a Precision Touchpad. The interface is in Turkish. Kenar makes no network connections and collects no data. Licensed under [MIT](LICENSE).
