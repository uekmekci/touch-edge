using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace Kenar;

static class Program
{
    [STAThread]
    static int Main(string[] arg)
    {
        if (arg.Contains("--test")) return Hareket.Sina();
        if (arg.Contains("--tani")) return Tani(arg.LastOrDefault(a => a.EndsWith(".png")));
        using var tek = new Mutex(true, "Kenar.TekKopya", out bool ilk);
        if (!ilk) return 0;
        ApplicationConfiguration.Initialize();
        Application.Run(new Uygulama());
        return 0;
    }

    /// Donanımı dokunmadan yoklar: `dotnet Kenar.dll --tani [gosterge.png]`
    static int Tani(string? png)
    {
        foreach (var s in Dokunmatik.Tani()) Console.WriteLine(s);
        try { Console.WriteLine($"ses: %{Ses.Duzey * 100:0}, sessiz: {Ses.Sessiz}"); } catch (Exception e) { Console.WriteLine("ses okunamadı: " + e.Message); }
        int p = Parlaklik.Oku();
        Console.WriteLine(p < 0 ? "parlaklık: desteklenmiyor" : $"parlaklık: %{p}");
        if (p >= 0) { Parlaklik.Yaz(p); Thread.Sleep(300); Parlaklik.Yaz(p); Thread.Sleep(300); Console.WriteLine($"parlaklık iki kez aynı değere yazıldı, şimdi: %{Parlaklik.Oku()}"); }
        Console.WriteLine("çalan: " + (Medya.Calan().Result ?? "yok"));
        if (png != null)
        {
            using var b1 = Gosterge.Resim(2, "\uE767", .51, "", Gosterge.Yesil);
            using var b2 = Gosterge.Resim(2, "\uE706", .17, "", Gosterge.Kehribar);
            using var b3 = Gosterge.Resim(2, "\uE893", -1, "Uzun bir şarkı adı burada kesilmeli · Sanatçı", Gosterge.Yesil);
            using var hepsi = new Bitmap(b1.Width + 40, b1.Height * 3 + 80);
            using (var c = Graphics.FromImage(hepsi))
            {
                c.Clear(Color.FromArgb(40, 90, 80));
                c.DrawImage(b1, 20, 20); c.DrawImage(b2, 20, 40 + b1.Height); c.DrawImage(b3, 20, 60 + b1.Height * 2);
            }
            hepsi.Save(png, ImageFormat.Png);
        }
        return 0;
    }
}

sealed class Ayar
{
    public bool Etkin { get; set; } = true;
    public double KenarGenisligi { get; set; } = 0.08;
    public double Hassasiyet { get; set; } = 1.5;
    public string[] Koseler { get; set; } = ["Yok", "SesiKapat", "Yok", "Yok"];   // sol üst, sağ üst, sol alt, sağ alt

    static string Yol => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Kenar", "ayar.json");

    public static Ayar Yukle()
    {
        try { return JsonSerializer.Deserialize<Ayar>(File.ReadAllText(Yol)) is { Koseler.Length: 4 } a ? a : new(); }
        catch { return new(); }
    }

    public void Kaydet()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Yol)!);
        File.WriteAllText(Yol, JsonSerializer.Serialize(this));
    }
}

sealed class Uygulama : ApplicationContext
{
    const string CalistirAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";

    readonly Ayar ayar = Ayar.Yukle();
    readonly Hareket hareket = new();
    readonly Gosterge gosterge = new();
    readonly Girdi girdi;
    readonly NotifyIcon tepsi;
    readonly KancaIslevi kanca;     // alan: GC temsilciyi toplamasın
    readonly IntPtr kancaKol;
    long sonRapor, tikYut;
    bool yutulan;
    double ses, parlak, adimYol;
    readonly System.Windows.Forms.Timer altZamani = new() { Interval = 80 };   // pencere geçişinde Alt'ı bırakmak için
    bool altBasili;

    public Uygulama()
    {
        hareket.KenarGenisligi = ayar.KenarGenisligi;
        hareket.Basladi += yan =>
        {
            adimYol = 0;
            if (yan == Yan.Sag) ses = Ses.Duzey;
            else if (yan == Yan.Sol) parlak = Parlaklik.Oku() / 100.0;
        };
        hareket.Kaydi += Kaydi;
        // Parmak kalkınca (ya da raporlar kesilince) Alt bırakılır: seçilen pencere öne gelir, Alt asla basılı kalmaz.
        altZamani.Tick += (_, _) =>
        {
            if (hareket.Kilit && Environment.TickCount64 - sonRapor < 200) return;
            Medya.Bas(Medya.Alt, birak: true); altBasili = false; altZamani.Stop();
        };
        hareket.KoseCiftDokunus += k => Yap(ayar.Koseler[k]);

        girdi = new Girdi(Rapor);
        kanca = Kanca;
        kancaKol = SetWindowsHookEx(14 /* WH_MOUSE_LL */, kanca, GetModuleHandle(null), 0);

        var menu = new ContextMenuStrip();
        var etkin = new ToolStripMenuItem("Etkin") { Checked = ayar.Etkin, CheckOnClick = true };
        etkin.Click += (_, _) => { ayar.Etkin = etkin.Checked; ayar.Kaydet(); };
        menu.Items.Add(etkin);
        menu.Items.Add(new ToolStripSeparator());

        (string, string)[] eylemler = [("Yok", "Hiçbiri"), ("SesiKapat", "Sesi kapat / aç"), ("OynatDuraklat", "Oynat / Duraklat"), ("Sonraki", "Sonraki parça"), ("Onceki", "Önceki parça")];
        var koseler = new ToolStripMenuItem("Köşeye çift dokunma");
        string[] koseAdlari = ["Sol üst", "Sağ üst", "Sol alt", "Sağ alt"];
        for (int i = 0; i < 4; i++) { int k = i; koseler.DropDownItems.Add(Secim(koseAdlari[k], eylemler, () => ayar.Koseler[k], v => ayar.Koseler[k] = v)); }
        menu.Items.Add(koseler);
        menu.Items.Add(Secim("Kenar genişliği", [(0.05, "Dar"), (0.08, "Orta"), (0.12, "Geniş")], () => ayar.KenarGenisligi, v => hareket.KenarGenisligi = ayar.KenarGenisligi = v));
        menu.Items.Add(Secim("Hassasiyet", [(1.0, "1×"), (1.5, "1,5×"), (2.0, "2×"), (3.0, "3×")], () => ayar.Hassasiyet, v => ayar.Hassasiyet = v));
        menu.Items.Add(new ToolStripSeparator());

        var baslat = new ToolStripMenuItem("Windows ile başlat") { CheckOnClick = true };
        using (var a = Registry.CurrentUser.OpenSubKey(CalistirAnahtari)) baslat.Checked = a?.GetValue("Kenar") != null;
        baslat.Click += (_, _) =>
        {
            using var a = Registry.CurrentUser.CreateSubKey(CalistirAnahtari);
            if (baslat.Checked) a.SetValue("Kenar", $"\"{Environment.ProcessPath}\""); else a.DeleteValue("Kenar", false);
        };
        menu.Items.Add(baslat);
        menu.Items.Add("Çıkış", null, (_, _) => { tepsi!.Visible = false; UnhookWindowsHookEx(kancaKol); ExitThread(); });

        tepsi = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "Kenar", ContextMenuStrip = menu, Visible = true };
        tepsi.ShowBalloonTip(4000, "Kenar çalışıyor", "Sağ kenar: ses · Sol kenar: parlaklık · Alt kenar: parça değiştir · Üst kenar: pencere değiştir. Ayarlar için bu simgeye sağ tıkla.", ToolTipIcon.None);
    }

    ToolStripMenuItem Secim<T>(string baslik, (T Deger, string Ad)[] secenekler, Func<T> al, Action<T> koy)
    {
        var ust = new ToolStripMenuItem(baslik);
        foreach (var (deger, ad) in secenekler)
            ust.DropDownItems.Add(new ToolStripMenuItem(ad, null, (_, _) => { koy(deger); ayar.Kaydet(); }) { Tag = deger });
        ust.DropDownOpening += (_, _) => { foreach (ToolStripMenuItem m in ust.DropDownItems) m.Checked = Equals(m.Tag, al()); };
        return ust;
    }

    void Rapor(IntPtr lParam)
    {
        if (!ayar.Etkin || Dokunmatik.Oku(lParam) is not { } t) return;
        long ms = Environment.TickCount64;
        bool kilitliydi = hareket.Kilit;
        // Pede basarak tıklama bir hareket değildir: iki parmak gibi iptal ettir.
        try { hareket.Besle(t.Var, t.X, t.Y, t.Basili ? 2 : t.Parmak, ms); }
        catch { /* ses aygıtı yok vb.: hareketi yut, uygulama ayakta kalsın */ }
        sonRapor = ms;
        if (kilitliydi && !t.Var) tikYut = ms + 300;    // kenardaki dokunuşun ürettiği "dokun-tıkla" imlecin altına gitmesin
    }

    void Kaydi(Yan yan, double yol)
    {
        yol *= ayar.Hassasiyet;
        switch (yan)
        {
            case Yan.Sag:
                ses = Math.Clamp(ses + yol, 0, 1);
                Ses.Duzey = (float)ses;
                gosterge.Goster(ses == 0 ? "\uE74F" : "\uE767", ses, "", Gosterge.Yesil);
                break;
            case Yan.Sol when parlak >= 0:
                parlak = Math.Clamp(parlak + yol, 0, 1);
                Parlaklik.Yaz((int)Math.Round(parlak * 100));
                gosterge.Goster("\uE706", parlak, "", Gosterge.Kehribar);
                break;
            case Yan.Ust:       // Alt+Tab'ı parmakla sür: sağa sonraki, sola önceki pencere
                adimYol += yol;
                if (Math.Abs(adimYol) < 0.15) break;
                if (!altBasili) { altBasili = true; Medya.Bas(Medya.Alt); altZamani.Start(); }
                if (adimYol < 0) Medya.Bas(Medya.Shift);
                Medya.Tus(Medya.Tab);
                if (adimYol < 0) Medya.Bas(Medya.Shift, birak: true);
                adimYol = 0;
                break;
            case Yan.Alt:
                adimYol += yol;
                if (Math.Abs(adimYol) < 0.3) break;
                Yap(adimYol > 0 ? "Sonraki" : "Onceki");
                adimYol = 0;
                break;
        }
    }

    void Yap(string eylem)
    {
        switch (eylem)
        {
            case "SesiKapat":
                bool s = Ses.Sessiz = !Ses.Sessiz;
                gosterge.Goster(s ? "\uE74F" : "\uE767", -1, s ? "Sessiz" : "Ses açık", s ? Color.Silver : Gosterge.Yesil);
                break;
            case "OynatDuraklat": Medya.Tus(Medya.OynatDuraklat); gosterge.Goster("\uE768", -1, "Oynat / Duraklat", Gosterge.Yesil); break;
            case "Sonraki": Medya.Tus(Medya.Sonraki); CalaniGoster("\uE893", "Sonraki parça"); break;
            case "Onceki": Medya.Tus(Medya.Onceki); CalaniGoster("\uE892", "Önceki parça"); break;
        }
    }

    async void CalaniGoster(string simge, string yedek)
    {
        gosterge.Goster(simge, -1, yedek, Gosterge.Yesil);
        await Task.Delay(600);      // oynatıcı yeni parçayı bildirene kadar
        if (await Medya.Calan() is { } ad) gosterge.Goster(simge, -1, ad, Gosterge.Yesil);
    }

    IntPtr Kanca(int kod, IntPtr w, IntPtr l)
    {
        if (kod >= 0)
        {
            long ms = Environment.TickCount64; int m = (int)w;
            if (m == 0x202 && yutulan) { yutulan = false; return 1; }               // yutulan basışın bırakışı
            if (m == 0x201 && ms < tikYut) { yutulan = true; return 1; }
            // 200 ms rapor gelmediyse kilide güvenme: fare asla kalıcı donmasın.
            if (m is 0x200 or 0x20A or 0x20E && hareket.Kilit && ms - sonRapor < 200) return 1;
        }
        return CallNextHookEx(0, kod, w, l);
    }

    sealed class Girdi : NativeWindow
    {
        readonly Action<IntPtr> rapor;
        public Girdi(Action<IntPtr> rapor) { this.rapor = rapor; CreateHandle(new CreateParams()); Dokunmatik.Kaydol(Handle); }
        protected override void WndProc(ref Message m) { if (m.Msg == 0xFF /* WM_INPUT */) rapor(m.LParam); base.WndProc(ref m); }
    }

    delegate IntPtr KancaIslevi(int kod, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int tur, KancaIslevi f, IntPtr modul, int is_);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int kod, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? ad);
}
