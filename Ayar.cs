using System.Text.Json;

namespace Kenar;

static class Eylem
{
    /// Yer: 'K' yalnızca kenar (kaydırmalı), 'O' yalnızca köşe, 'H' her ikisi (bir kez tetiklenir). Simge: Segoe Fluent Icons.
    public static readonly (string Kod, string Ad, string Simge, char Yer)[] Hepsi =
    [
        ("Yok", "Hiçbiri", "\uE738", 'H'),
        ("Ses", "Ses düzeyi", "\uE767", 'K'),
        ("Parlaklik", "Ekran parlaklığı", "\uE706", 'K'),
        ("Parca", "Parça değiştir", "\uE8D6", 'K'),
        ("Pencere", "Pencere değiştir", "\uE7C4", 'K'),
        ("SesiKapat", "Sesi kapat / aç", "\uE74F", 'H'),
        ("OynatDuraklat", "Oynat / Duraklat", "\uE768", 'H'),
        ("Sonraki", "Sonraki parça", "\uE893", 'O'),
        ("Onceki", "Önceki parça", "\uE892", 'O'),
        ("Ac", "Program veya bağlantı aç", "\uE8A7", 'H'),
    ];
}

sealed class Atama
{
    public string Eylem { get; set; } = "Yok";
    public string Hedef { get; set; } = "";     // yalnızca "Ac": exe/dosya yolu ya da bağlantı

    public Atama() { }
    public Atama(string eylem) => Eylem = eylem;

    /// Ekranda gösterilecek kısa ad.
    public string Kisa()
    {
        if (Eylem != "Ac") return Array.Find(Kenar.Eylem.Hepsi, e => e.Kod == Eylem).Ad ?? "Hiçbiri";
        string h = Hedef.Trim().Trim('"');
        if (h == "") return "Aç: seçilmedi";
        return Uri.TryCreate(h, UriKind.Absolute, out var u) && !u.IsFile ? u.Host : Path.GetFileNameWithoutExtension(h);
    }
}

sealed class Ayar
{
    public bool Etkin { get; set; } = true;
    public double KenarGenisligi { get; set; } = 0.08;
    public double Hassasiyet { get; set; } = 1.5;
    public Atama[] Kenarlar { get; set; } = [new("Parlaklik"), new("Ses"), new("Pencere"), new("Parca")];   // sol, sağ, üst, alt
    public Atama[] Koseler { get; set; } = [new(), new("SesiKapat"), new(), new()];                          // sol üst, sağ üst, sol alt, sağ alt

    static string Yol => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Kenar", "ayar.json");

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
