using System.Text.Json;

namespace Kenar;

static class Eylem
{
    /// Surekli: parmak kaydıkça değişir, yalnızca kenarlara atanır. Diğerleri bir kez tetiklenir.
    public static readonly (string Kod, string Ad, bool Surekli)[] Hepsi =
    [
        ("Yok", "Hiçbiri", false),
        ("Ses", "Ses düzeyi", true),
        ("Parlaklik", "Ekran parlaklığı", true),
        ("Parca", "Parça değiştir", true),
        ("Pencere", "Pencere değiştir", true),
        ("SesiKapat", "Sesi kapat / aç", false),
        ("OynatDuraklat", "Oynat / Duraklat", false),
        ("Sonraki", "Sonraki parça", false),
        ("Onceki", "Önceki parça", false),
        ("Ac", "Program veya bağlantı aç", false),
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
