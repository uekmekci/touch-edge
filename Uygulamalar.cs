using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Kenar;

/// Bilgisayarda kurulu programlar: Başlat menüsünün "Tüm uygulamalar" listesiyle aynı kaynak (shell:AppsFolder).
static class Uygulamalar
{
    public const string Onek = @"shell:AppsFolder\";
    static List<(string Ad, string Hedef)>? liste;
    static readonly Dictionary<string, Bitmap?> simgeler = new();

    /// Ada göre sıralı; Hedef kabuğun doğrudan açabildiği adrestir.
    public static List<(string Ad, string Hedef)> Liste()
    {
        if (liste != null) return liste;
        var l = new List<(string, string)>();
        try
        {
            dynamic kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            foreach (dynamic o in kabuk.NameSpace("shell:AppsFolder").Items()) l.Add(((string)o.Name, Onek + (string)o.Path));
        }
        catch { /* kabuk yanıt vermediyse liste boş kalır; "dosyadan seç" hâlâ çalışır */ }
        return liste = l.OrderBy(a => a.Item1, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// Ayarlar penceresi kapanınca listeyi ve simgeleri bırakır; yeniden açılınca baştan okunur.
    public static void Bosalt()
    {
        liste = null;
        foreach (var b in simgeler.Values) b?.Dispose();
        simgeler.Clear();
    }

    /// Bir uygulamanın ya da dosyanın 48 piksellik simgesi; bağlantılar ve bulunamayanlar için null.
    public static Bitmap? Simge(string hedef)
    {
        if (simgeler.TryGetValue(hedef, out var b)) return b;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(hedef, 0, ref iid, out var fabrika);
            if (fabrika.GetImage(new Size(48, 48), 0, out IntPtr hbm) == 0)
                try
                {
                    // FromHbitmap saydamlığı atar; aynı pikselleri alfa kanalıyla yeniden yorumla.
                    using var ham = Image.FromHbitmap(hbm);
                    var veri = ham.LockBits(new Rectangle(Point.Empty, ham.Size), ImageLockMode.ReadOnly, ham.PixelFormat);
                    using (var alfali = new Bitmap(veri.Width, veri.Height, veri.Stride, PixelFormat.Format32bppPArgb, veri.Scan0)) b = new Bitmap(alfali);
                    ham.UnlockBits(veri);
                }
                finally { DeleteObject(hbm); }
        }
        catch { }
        return simgeler[hedef] = b;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(Size boyut, int bayrak, out IntPtr hbm); }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string ad, IntPtr baglam, ref Guid iid, out IShellItemImageFactory nesne);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr nesne);
}
