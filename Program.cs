using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Kenar;

static class Program
{
    [STAThread]
    static int Main(string[] arg)
    {
        Application.SetColorMode(SystemColorMode.Dark);
        if (arg.Contains("--test")) return Hareket.Sina();
        if (arg.Contains("--tani")) return Tani(arg.LastOrDefault(a => a.EndsWith(".png")));

        // İkinci kez açılırsa yeni kopya başlamaz, çalışan kopyanın ayarlar penceresi öne gelir.
        using var ac = new EventWaitHandle(false, EventResetMode.AutoReset, "Kenar.AyarlariAc");
        using var tek = new Mutex(true, "Kenar.TekKopya", out bool ilk);
        if (!ilk) { AllowSetForegroundWindow(-1); ac.Set(); return 0; }

        ApplicationConfiguration.Initialize();
        var uygulama = new Uygulama(pencereAc: !arg.Contains("--arka"));   // --arka: Windows açılışında sessiz başla
        var arayuz = SynchronizationContext.Current!;
        ThreadPool.RegisterWaitForSingleObject(ac, (_, _) => arayuz.Post(_ => uygulama.AyarlariAc(), null), null, -1, false);
        Application.Run(uygulama);
        return 0;
    }

    /// Donanımı dokunmadan yoklar: `dotnet Kenar.dll --tani [gosterge.png]` (yanına ayarlar penceresinin görüntüsünü de yazar)
    static int Tani(string? png)
    {
        foreach (var s in Dokunmatik.Tani()) Console.WriteLine(s);
        try { Console.WriteLine($"ses: %{Ses.Duzey * 100:0}, sessiz: {Ses.Sessiz}"); } catch (Exception e) { Console.WriteLine("ses okunamadı: " + e.Message); }
        int p = Parlaklik.Oku();
        Console.WriteLine(p < 0 ? "parlaklık: desteklenmiyor" : $"parlaklık: %{p}");
        if (p >= 0) { Parlaklik.Yaz(p); Thread.Sleep(300); Parlaklik.Yaz(p); Thread.Sleep(300); Console.WriteLine($"parlaklık iki kez aynı değere yazıldı, şimdi: %{Parlaklik.Oku()}"); }
        Console.WriteLine("çalan: " + (Medya.Calan().Result ?? "yok"));
        if (png == null) return 0;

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

        ApplicationConfiguration.Initialize();
        var ornek = new Ayar();
        ornek.Kenarlar[0] = new Atama("Ac") { Hedef = @"C:\Windows\notepad.exe" };
        ornek.Koseler[2] = new Atama("Ac") { Hedef = "https://github.com/uekmekci" };
        using var pencere = new Ayarlar(ornek, () => { }) { TopMost = true };
        pencere.Show(); pencere.Sec(0);
        for (int i = 0; i < 20; i++) { Application.DoEvents(); Thread.Sleep(30); }
        using var goruntu = new Bitmap(pencere.ClientSize.Width, pencere.ClientSize.Height);
        using (var c = Graphics.FromImage(goruntu)) c.CopyFromScreen(pencere.PointToScreen(Point.Empty), Point.Empty, goruntu.Size);
        goruntu.Save(Path.ChangeExtension(png, null) + "-ayarlar.png", ImageFormat.Png);
        return 0;
    }

    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int islem);
}

sealed class Uygulama : ApplicationContext
{
    readonly Ayar ayar = Ayar.Yukle();
    readonly Hareket hareket = new();
    readonly Gosterge gosterge = new();
    readonly Girdi girdi;
    readonly NotifyIcon tepsi;
    readonly KancaIslevi kanca;     // alan: GC temsilciyi toplamasın
    readonly IntPtr kancaKol;
    readonly System.Windows.Forms.Timer altZamani = new() { Interval = 80 };   // pencere geçişinde Alt'ı bırakmak için
    Ayarlar? pencere;
    long sonRapor, tikYut;
    bool yutulan, altBasili;
    double ses, parlak, adimYol;

    public Uygulama(bool pencereAc)
    {
        hareket.KenarGenisligi = ayar.KenarGenisligi;
        hareket.Basladi += Basladi;
        hareket.Kaydi += Kaydi;
        hareket.KoseCiftDokunus += k => Yap(ayar.Koseler[k]);
        // Parmak kalkınca (ya da raporlar kesilince) Alt bırakılır: seçilen pencere öne gelir, Alt asla basılı kalmaz.
        altZamani.Tick += (_, _) =>
        {
            if (hareket.Kilit && Environment.TickCount64 - sonRapor < 200) return;
            Medya.Bas(Medya.Alt, birak: true); altBasili = false; altZamani.Stop();
        };

        girdi = new Girdi(Rapor);
        kanca = Kanca;
        kancaKol = SetWindowsHookEx(14 /* WH_MOUSE_LL */, kanca, GetModuleHandle(null), 0);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Ayarlar…", null, (_, _) => AyarlariAc());
        var etkin = new ToolStripMenuItem("Hareketler etkin") { CheckOnClick = true };
        etkin.Click += (_, _) => { ayar.Etkin = etkin.Checked; ayar.Kaydet(); };
        menu.Opening += (_, _) => etkin.Checked = ayar.Etkin;
        menu.Items.Add(etkin);
        menu.Items.Add("Çıkış", null, (_, _) => { tepsi!.Visible = false; UnhookWindowsHookEx(kancaKol); ExitThread(); });

        tepsi = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "Kenar", ContextMenuStrip = menu, Visible = true };
        tepsi.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) AyarlariAc(); };
        if (pencereAc) AyarlariAc();
    }

    public void AyarlariAc()
    {
        if (pencere == null || pencere.IsDisposed)
            pencere = new Ayarlar(ayar, () => { hareket.KenarGenisligi = ayar.KenarGenisligi; ayar.Kaydet(); });
        pencere.Show();
        if (pencere.WindowState == FormWindowState.Minimized) pencere.WindowState = FormWindowState.Normal;
        pencere.Activate();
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

    void Basladi(Yan yan)
    {
        adimYol = 0;
        var a = ayar.Kenarlar[(int)yan - 1];
        switch (a.Eylem)
        {
            case "Ses": ses = Ses.Duzey; break;
            case "Parlaklik": parlak = Parlaklik.Oku() / 100.0; break;
            case "Parca" or "Pencere": break;
            default: Yap(a); break;         // tek seferlik eylem: kaydırma başlarken bir kez
        }
    }

    /// yol: kenar boyunca, yukarı ya da sağa artı.
    void Kaydi(Yan yan, double yol)
    {
        yol *= ayar.Hassasiyet;
        switch (ayar.Kenarlar[(int)yan - 1].Eylem)
        {
            case "Ses":
                ses = Math.Clamp(ses + yol, 0, 1);
                Ses.Duzey = (float)ses;
                gosterge.Goster(ses == 0 ? "\uE74F" : "\uE767", ses, "", Gosterge.Yesil);
                break;
            case "Parlaklik" when parlak >= 0:
                parlak = Math.Clamp(parlak + yol, 0, 1);
                Parlaklik.Yaz((int)Math.Round(parlak * 100));
                gosterge.Goster("\uE706", parlak, "", Gosterge.Kehribar);
                break;
            case "Parca":
                adimYol += yol;
                if (Math.Abs(adimYol) < 0.3) break;
                Yap(new Atama(adimYol > 0 ? "Sonraki" : "Onceki"));
                adimYol = 0;
                break;
            case "Pencere":     // Alt+Tab'ı parmakla sür: ileri sonraki, geri önceki pencere
                adimYol += yol;
                if (Math.Abs(adimYol) < 0.15) break;
                if (!altBasili) { altBasili = true; Medya.Bas(Medya.Alt); altZamani.Start(); }
                if (adimYol < 0) Medya.Bas(Medya.Shift);
                Medya.Tus(Medya.Tab);
                if (adimYol < 0) Medya.Bas(Medya.Shift, birak: true);
                adimYol = 0;
                break;
        }
    }

    void Yap(Atama a)
    {
        switch (a.Eylem)
        {
            case "SesiKapat":
                bool s = Ses.Sessiz = !Ses.Sessiz;
                gosterge.Goster(s ? "\uE74F" : "\uE767", -1, s ? "Sessiz" : "Ses açık", s ? Color.Silver : Gosterge.Yesil);
                break;
            case "OynatDuraklat": Medya.Tus(Medya.OynatDuraklat); gosterge.Goster("\uE768", -1, "Oynat / Duraklat", Gosterge.Yesil); break;
            case "Sonraki": Medya.Tus(Medya.Sonraki); CalaniGoster("\uE893", "Sonraki parça"); break;
            case "Onceki": Medya.Tus(Medya.Onceki); CalaniGoster("\uE892", "Önceki parça"); break;
            case "Ac":
                // Kabuk açar: exe, kısayol, belge ya da bağlantı fark etmez.
                try
                {
                    Process.Start(new ProcessStartInfo(a.Hedef.Trim().Trim('"')) { UseShellExecute = true });
                    gosterge.Goster("\uE8A7", -1, a.Kisa(), Gosterge.Yesil);
                }
                catch { gosterge.Goster("\uE783", -1, "Açılamadı: " + a.Kisa(), Gosterge.Kehribar); }
                break;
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
