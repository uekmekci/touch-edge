using System.Globalization;
using System.Text.Json;

namespace Kenar;

/// İki dil: Türkçe ve İngilizce. Metinler kullanıldıkları yerde yan yana yazılır: Dil.T("Türkçe", "English").
static class Dil
{
    public static bool Ingilizce { get; private set; }
    public static string T(string tr, string en) => Ingilizce ? en : tr;

    /// secim: "tr", "en" ya da "" (Windows'un dili; Türkçe değilse İngilizce).
    public static void Kur(string secim) =>
        Ingilizce = secim == "en" || (secim != "tr" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr");
}

static class Eylem
{
    /// Yer: 'K' yalnızca kenar (kaydırmalı), 'O' yalnızca köşe, 'H' her ikisi (bir kez tetiklenir). Simge: Segoe Fluent Icons.
    public static readonly (string Kod, string Tr, string En, string Simge, char Yer)[] Hepsi =
    [
        ("Yok", "Hiçbiri", "None", "\uE738", 'H'),
        ("Ses", "Ses düzeyi", "Volume", "\uE767", 'K'),
        ("Parlaklik", "Ekran parlaklığı", "Screen brightness", "\uE706", 'K'),
        ("Parca", "Parça değiştir", "Change track", "\uE8D6", 'K'),
        ("Pencere", "Pencere değiştir", "Switch windows", "\uE7C4", 'K'),
        ("SesiKapat", "Sesi kapat / aç", "Mute / unmute", "\uE74F", 'H'),
        ("OynatDuraklat", "Oynat / Duraklat", "Play / Pause", "\uE768", 'H'),
        ("Sonraki", "Sonraki parça", "Next track", "\uE893", 'O'),
        ("Onceki", "Önceki parça", "Previous track", "\uE892", 'O'),
        ("Ac", "Program veya bağlantı aç", "Open app or link", "\uE8A7", 'H'),
    ];
}

sealed class Atama
{
    public string Eylem { get; set; } = "Yok";
    public string Hedef { get; set; } = "";     // yalnızca "Ac": shell:AppsFolder\..., dosya yolu ya da bağlantı
    public string Ad { get; set; } = "";        // yalnızca "Ac": seçilen programın görünen adı

    public Atama() { }
    public Atama(string eylem) => Eylem = eylem;

    /// Ekranda gösterilecek kısa ad.
    public string Kisa()
    {
        if (Eylem != "Ac") { var e = Array.Find(Kenar.Eylem.Hepsi, e => e.Kod == Eylem); return Dil.T(e.Tr ?? "Hiçbiri", e.En ?? "None"); }
        if (Ad != "") return Ad;
        string h = Hedef.Trim().Trim('"');
        if (h == "") return Dil.T("Seçilmedi", "Not chosen");
        return Uri.TryCreate(h, UriKind.Absolute, out var u) && !u.IsFile ? u.Host : Path.GetFileNameWithoutExtension(h);
    }
}

sealed class Ayar
{
    public bool Etkin { get; set; } = true;
    public string Dil { get; set; } = "";       // "": Windows'un dili
    public double KenarGenisligi { get; set; } = 0.08;
    public double Hassasiyet { get; set; } = 1.5;
    public Atama[] Kenarlar { get; set; } = [new("Parlaklik"), new("Ses"), new("Pencere"), new("Parca")];   // sol, sağ, üst, alt
    public Atama[] Koseler { get; set; } = [new(), new("SesiKapat"), new(), new()];                          // sol üst, sağ üst, sol alt, sağ alt

    static string Yol
    {
        get
        {
            string kok = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), yeni = Path.Combine(kok, "TouchEdge"), eski = Path.Combine(kok, "Kenar");
            // Programın eski adı Kenar'dı: ayarları bir kez taşı.
            if (!Directory.Exists(yeni) && Directory.Exists(eski)) try { Directory.Move(eski, yeni); } catch { }
            return Path.Combine(yeni, "ayar.json");
        }
    }

    public static Ayar Yukle()
    {
        // Eski ya da bozuk dosya: varsayılanlara dön.
        try { return JsonSerializer.Deserialize<Ayar>(File.ReadAllText(Yol)) is { Kenarlar.Length: 4, Koseler.Length: 4 } a ? a : new(); }
        catch { return new(); }
    }

    public void Kaydet()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Yol)!);
        File.WriteAllText(Yol, JsonSerializer.Serialize(this));
    }
}
