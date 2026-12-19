using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using static Kenar.Dil;

namespace Kenar;

/// Ayarlar penceresi. Tek yüzeye çizilir: solda touchpad (bölge seç), sağda o bölgenin eylem listesi
/// ya da "ne açılsın" program seçicisi. Her değişiklik anında kaydedilir.
/// Ölçüler 96 dpi içindir; çizimde ve tıklamada Olcek uygulanır.
sealed class Ayarlar : Form
{
    const string CalistirAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const float Genislik = 800, Yukseklik = 496, SatirY = 104, SatirAdim = 38, SeciciY = 122;
    const int SeciciSatir = 8;
    static readonly Color Zemin = Color.FromArgb(15, 18, 17), Kutu = Color.FromArgb(32, 37, 35), Soluk = Color.FromArgb(128, 139, 135), Acik = Color.FromArgb(196, 204, 200);
    static readonly RectangleF Govde = new(86, 64, 300, 190), Liste = new(476, 0, 288, 34);
    static readonly Font Baslik = new("Segoe UI Semibold", 22, GraphicsUnit.Pixel), Metin = new("Segoe UI", 13.5f, GraphicsUnit.Pixel),
        Kalin = new("Segoe UI Semibold", 12.5f, GraphicsUnit.Pixel), Kucuk = new("Segoe UI", 11.5f, GraphicsUnit.Pixel), Simge = new(Gosterge.SimgeYazisi, 16, GraphicsUnit.Pixel);
    static readonly StringFormat Sol = new() { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap },
        Orta = new(Sol) { Alignment = StringAlignment.Center }, Sag = new(Sol) { Alignment = StringAlignment.Far };

    readonly Ayar ayar;
    readonly Action degisti;
    readonly TextBox arama = new() { BorderStyle = BorderStyle.None, BackColor = Kutu, ForeColor = Color.White, Visible = false };
    readonly List<(RectangleF Alan, Action Tikla)> alanlar = new();     // her çizimde yeniden kurulur
    PointF fare = new(-1, -1);
    int secili = 1, ustundeki = -1, kaydirma;
    bool baslat, secici;

    float Olcek => DeviceDpi / 96f;
    Atama Atanan(int i) => i < 4 ? ayar.Kenarlar[i] : ayar.Koseler[i - 4];
    (string Kod, string Tr, string En, string Simge, char Yer)[] Secenekler => Array.FindAll(Eylem.Hepsi, e => e.Yer == 'H' || e.Yer == (secili < 4 ? 'K' : 'O'));

    public Ayarlar(Ayar ayar, Action degisti)
    {
        this.ayar = ayar; this.degisti = degisti;
        Text = "Touch Edge"; Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.Manual;
        BackColor = Zemin; Font = new Font("Segoe UI", 9.5f); DoubleBuffered = true;
        using (var a = Registry.CurrentUser.OpenSubKey(CalistirAnahtari)) baslat = a?.GetValue("TouchEdge") != null;
        arama.TextChanged += (_, _) => { kaydirma = 0; Invalidate(); };
        Controls.Add(arama);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int renk = Zemin.R | Zemin.G << 8 | Zemin.B << 16;      // başlık çubuğu zeminle aynı renk: tek parça yüzey
        DwmSetWindowAttribute(Handle, 35 /* DWMWA_CAPTION_COLOR */, ref renk, 4);
    }

    protected override void OnLoad(EventArgs e) { base.OnLoad(e); Boyutla(); CenterToScreen(); }
    protected override void OnDpiChanged(DpiChangedEventArgs e) { base.OnDpiChanged(e); Boyutla(); }
    void Boyutla() { ClientSize = new Size((int)(Genislik * Olcek), (int)(Yukseklik * Olcek)); Yerlestir(); }

    public void Sec(int i) { secili = i; secici = false; Yerlestir(); }

    void EylemSec(string kod)
    {
        Atanan(secili).Eylem = kod; degisti();
        if (kod == "Ac" && Atanan(secili).Hedef == "") SeciciAc(); else Yerlestir();
    }

    // ---- program seçici ----

    public void SeciciAc() { secici = true; kaydirma = 0; arama.Text = ""; Yerlestir(); arama.Focus(); }

    static RectangleF AramaKutusu => Liste with { Y = 74, Height = 36 };
    RectangleF HedefKutusu => Liste with { Y = SatirY + Secenekler.Length * SatirAdim + 2, Height = 36 };

    /// Arama kutusu tek gerçek denetim: seçicideki çizilmiş kutunun içine oturtulur.
    void Yerlestir()
    {
        arama.Visible = secici;
        arama.PlaceholderText = T("Program ara ya da bağlantı yaz", "Search apps or type a link");
        var k = AramaKutusu; float o = Olcek;
        arama.SetBounds((int)((k.X + 42) * o), (int)(k.Y * o + (k.Height * o - arama.PreferredHeight) / 2), (int)((k.Width - 56) * o), arama.PreferredHeight);
        Invalidate();
    }

    /// Aramaya uyan satırlar. Yazılan şey bir bağlantı ya da dosya yoluysa ilk satır onu açmayı önerir.
    List<(string Ad, string Hedef)> Sonuclar()
    {
        string q = arama.Text.Trim().Trim('"');
        var l = new List<(string, string)>();
        if (q.Contains("://") || q.StartsWith("www.", StringComparison.OrdinalIgnoreCase) || (q.Length > 2 && Path.IsPathRooted(q)))
            l.Add(("", q.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "https://" + q : q));
        l.AddRange(Uygulamalar.Liste().Where(u => u.Ad.Contains(q, StringComparison.CurrentCultureIgnoreCase)));
        return l;
    }

    void HedefSec(string ad, string hedef)
    {
        var a = Atanan(secili);
        (a.Eylem, a.Ad, a.Hedef) = ("Ac", ad, hedef);
        degisti(); secici = false; Yerlestir();
    }

    void Gozat()
    {
        using var d = new OpenFileDialog
        {
            Title = T("Açılacak programı ya da dosyayı seç", "Choose the app or file to open"),
            Filter = T("Programlar ve kısayollar|*.exe;*.lnk;*.bat;*.cmd|Tüm dosyalar|*.*", "Apps and shortcuts|*.exe;*.lnk;*.bat;*.cmd|All files|*.*"),
            DereferenceLinks = false,
        };
        if (d.ShowDialog(this) == DialogResult.OK) HedefSec(Path.GetFileNameWithoutExtension(d.FileName), d.FileName);
    }

    void BaslatDegistir()
    {
        baslat = !baslat;
        using var a = Registry.CurrentUser.CreateSubKey(CalistirAnahtari);
        if (baslat) a.SetValue("TouchEdge", $"\"{Environment.ProcessPath}\" --arka"); else a.DeleteValue("TouchEdge", false);
    }

    // ---- fare ve klavye ----

    protected override void OnMouseMove(MouseEventArgs e)
    {
        fare = new PointF(e.X / Olcek, e.Y / Olcek);
        int i = alanlar.FindLastIndex(a => a.Alan.Contains(fare));
        if (i == ustundeki) return;
        ustundeki = i; Cursor = i < 0 ? Cursors.Default : Cursors.Hand; Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { fare = new(-1, -1); ustundeki = -1; Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        int i = alanlar.FindLastIndex(a => a.Alan.Contains(fare));
        if (i >= 0) { alanlar[i].Tikla(); Invalidate(); }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (!secici) return;
        kaydirma = Math.Clamp(kaydirma - Math.Sign(e.Delta) * 2, 0, Math.Max(0, Sonuclar().Count - SeciciSatir));
        Invalidate();
    }

    /// Liste: sol/sağ ok bölge, yukarı/aşağı ok eylem değiştirir. Seçici: Enter ilk sonucu seçer, Esc geri döner.
    protected override bool ProcessCmdKey(ref Message msg, Keys tus)
    {
        if (secici)
        {
            if (tus == Keys.Escape) { Sec(secili); return true; }
            if (tus == Keys.Enter && Sonuclar() is [var ilk, ..]) { HedefSec(ilk.Ad, ilk.Hedef); return true; }
            return base.ProcessCmdKey(ref msg, tus);
        }
        var s = Secenekler; int k = Array.FindIndex(s, e => e.Kod == Atanan(secili).Eylem);
        switch (tus)
        {
            case Keys.Left: Sec((secili + 7) % 8); return true;
            case Keys.Right: Sec((secili + 1) % 8); return true;
            case Keys.Up or Keys.Down: EylemSec(s[Math.Clamp(k + (tus == Keys.Down ? 1 : -1), 0, s.Length - 1)].Kod); return true;
            case Keys.Escape: Close(); return true;
        }
        return base.ProcessCmdKey(ref msg, tus);
    }

    // ---- çizim ----

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.ScaleTransform(Olcek, Olcek);
        alanlar.Clear();
        PedCiz(g); GenelCiz(g);
        if (secici) SeciciCiz(g); else ListeCiz(g);
    }

    static RectangleF Bolge(int i)
    {
        var p = Govde;
        return i switch
        {
            0 => new(p.X + 12, p.Y + 46, 4, p.Height - 92),
            1 => new(p.Right - 16, p.Y + 46, 4, p.Height - 92),
            2 => new(p.X + 46, p.Y + 12, p.Width - 92, 4),
            3 => new(p.X + 46, p.Bottom - 16, p.Width - 92, 4),
            _ => new(i % 2 == 0 ? p.X + 9 : p.Right - 19, i < 6 ? p.Y + 9 : p.Bottom - 19, 10, 10),
        };
    }

    void PedCiz(Graphics g)
    {
        using (var yol = Yuvarlak(Govde, 24))
        using (var ic = new SolidBrush(Beyaz(8)))
        using (var cizgi = new Pen(Beyaz(44), 1.2f))
        {
            g.FillPath(ic, yol); g.DrawPath(cizgi, yol);
        }

        var p = Govde;
        for (int i = 0; i < 8; i++)
        {
            int bolge = i;
            var a = Atanan(i); bool bos = a.Eylem == "Yok", sec = i == secili;
            var r = Bolge(i); var dokun = r; dokun.Inflate(13, 13);
            if (sec) { var hale = r; hale.Inflate(3, 3); Dolgu(g, hale, 99, Color.FromArgb(46, Gosterge.Yesil)); }
            Dolgu(g, r, 99, sec ? Gosterge.Yesil : dokun.Contains(fare) ? Beyaz(210) : bos ? Beyaz(34) : Beyaz(112));
            alanlar.Add((dokun, () => Sec(bolge)));
            if (bos) continue;      // boş bölgeye etiket yok: ekranda yalnızca atanmış olanlar yazar

            using var boya = new SolidBrush(sec ? Gosterge.Yesil : Acik);
            string ad = a.Kisa();
            switch (i)
            {
                case 0: Dondur(g, p.X - 22, p.Y + p.Height / 2, -90, () => g.DrawString(ad, Kalin, boya, new RectangleF(-p.Height / 2, -11, p.Height, 22), Orta)); break;
                case 1: Dondur(g, p.Right + 22, p.Y + p.Height / 2, 90, () => g.DrawString(ad, Kalin, boya, new RectangleF(-p.Height / 2, -11, p.Height, 22), Orta)); break;
                case 2: g.DrawString(ad, Kalin, boya, new RectangleF(p.X, p.Y - 32, p.Width, 22), Orta); break;
                case 3: g.DrawString(ad, Kalin, boya, new RectangleF(p.X, p.Bottom + 10, p.Width, 22), Orta); break;
                default:
                    var etiket = new RectangleF(i % 2 == 0 ? p.X + 28 : p.X + p.Width / 2, i < 6 ? p.Y + 22 : p.Bottom - 40, p.Width / 2 - 28, 18);
                    g.DrawString(ad, Kucuk, boya, etiket, i % 2 == 0 ? Sol : Sag);
                    break;
            }
        }
    }

    void GenelCiz(Graphics g)
    {
        Dolgu(g, new RectangleF(36, 304, 400, 1), 0, Beyaz(18));
        Bolme(g, T("Hassasiyet", "Sensitivity"), 322, [(1.0, T("Düşük", "Low")), (1.5, T("Orta", "Medium")), (2.0, T("Yüksek", "High")), (3.0, T("Çok yüksek", "Very high"))], ayar.Hassasiyet, v => ayar.Hassasiyet = v);
        Bolme(g, T("Kenar genişliği", "Edge width"), 356, [(0.05, T("Dar", "Narrow")), (0.08, T("Orta", "Medium")), (0.12, T("Geniş", "Wide"))], ayar.KenarGenisligi, v => ayar.KenarGenisligi = v);
        Bolme(g, T("Dil", "Language"), 390, [("tr", "Türkçe"), ("en", "English")], Ingilizce ? "en" : "tr", v => { ayar.Dil = v; Kur(v); Yerlestir(); });
        Anahtar(g, 36, 442, T("Hareketler etkin", "Gestures on"), ayar.Etkin, () => { ayar.Etkin = !ayar.Etkin; degisti(); });
        Anahtar(g, 226, 442, T("Windows ile başlat", "Start with Windows"), baslat, BaslatDegistir);
    }

    /// Yan yana seçenekler; seçili olan hap içinde.
    void Bolme<TDeger>(Graphics g, string ad, float y, (TDeger Deger, string Ad)[] secenekler, TDeger simdiki, Action<TDeger> koy)
    {
        using var soluk = new SolidBrush(Soluk);
        g.DrawString(ad, Metin, soluk, new RectangleF(36, y, 112, 26), Sol);
        float x = 148;
        foreach (var (deger, metin) in secenekler)
        {
            var r = new RectangleF(x, y, g.MeasureString(metin, Metin).Width + 18, 26);
            bool sec = Equals(deger, simdiki);
            if (sec) Dolgu(g, r, 13, Beyaz(30));
            using var boya = new SolidBrush(sec ? Color.White : r.Contains(fare) ? Acik : Soluk);
            g.DrawString(metin, Metin, boya, r, Orta);
            alanlar.Add((r, () => { koy(deger); degisti(); }));
            x += r.Width + 2;
        }
    }

    void Anahtar(Graphics g, float x, float y, string ad, bool acik, Action degistir)
    {
        var ray = new RectangleF(x, y, 34, 20);
        Dolgu(g, ray, 10, acik ? Gosterge.Yesil : Beyaz(46));
        Dolgu(g, new RectangleF(acik ? ray.Right - 17 : ray.X + 3, y + 3, 14, 14), 7, acik ? Zemin : Beyaz(210));
        var yazi = new RectangleF(x + 44, y - 3, g.MeasureString(ad, Metin).Width + 4, 26);
        using var boya = new SolidBrush(acik ? Acik : Soluk);
        g.DrawString(ad, Metin, boya, yazi, Sol);
        alanlar.Add((RectangleF.Union(ray, yazi), degistir));
    }

    static readonly string[] AdlarTr = ["Sol kenar", "Sağ kenar", "Üst kenar", "Alt kenar", "Sol üst köşe", "Sağ üst köşe", "Sol alt köşe", "Sağ alt köşe"],
        AdlarEn = ["Left edge", "Right edge", "Top edge", "Bottom edge", "Top-left corner", "Top-right corner", "Bottom-left corner", "Bottom-right corner"];

    void ListeCiz(Graphics g)
    {
        using var beyaz = new SolidBrush(Color.White); using var soluk = new SolidBrush(Soluk); using var acik = new SolidBrush(Acik); using var yesil = new SolidBrush(Gosterge.Yesil);
        g.DrawString(T(AdlarTr[secili], AdlarEn[secili]), Baslik, beyaz, new RectangleF(Liste.X - 2, 30, Liste.Width, 34), Sol);
        g.DrawString(secili < 4 ? T("Kenar boyunca kaydırınca", "When you slide along it") : T("İki kez dokununca", "When you double-tap it"), Metin, soluk, new RectangleF(Liste.X, 64, Liste.Width, 22), Sol);

        var s = Secenekler; var a = Atanan(secili);
        for (int k = 0; k < s.Length; k++)
        {
            string kod = s[k].Kod;
            var r = Liste with { Y = SatirY + k * SatirAdim };
            bool sec = a.Eylem == kod;
            if (sec) Dolgu(g, r, 9, Beyaz(22)); else if (r.Contains(fare)) Dolgu(g, r, 9, Beyaz(11));
            g.DrawString(s[k].Simge, Simge, sec ? yesil : soluk, new RectangleF(r.X + 6, r.Y + 1, 32, r.Height), Orta);
            g.DrawString(T(s[k].Tr, s[k].En), Metin, sec ? beyaz : acik, new RectangleF(r.X + 44, r.Y, r.Width - 80, r.Height), Sol);
            if (sec) g.DrawString("\uE73E", Simge, yesil, new RectangleF(r.Right - 36, r.Y + 1, 30, r.Height), Orta);
            alanlar.Add((r, () => EylemSec(kod)));
        }

        if (a.Eylem != "Ac") return;
        // Seçili hedef: tıklayınca seçici yeniden açılır.
        var kutu = HedefKutusu;
        Dolgu(g, kutu, 9, kutu.Contains(fare) ? Color.FromArgb(40, 46, 44) : Kutu);
        HedefSimgesi(g, a.Hedef, kutu, soluk);
        string degistir = a.Hedef == "" ? T("Seç", "Choose") : T("Değiştir", "Change");
        float en = g.MeasureString(degistir, Metin).Width + 14;
        g.DrawString(a.Kisa(), Metin, a.Hedef == "" ? soluk : beyaz, new RectangleF(kutu.X + 44, kutu.Y, kutu.Width - 48 - en, kutu.Height), Sol);
        g.DrawString(degistir, Metin, yesil, new RectangleF(kutu.Right - en, kutu.Y, en - 8, kutu.Height), Sag);
        alanlar.Add((kutu, SeciciAc));
    }

    /// Satırın soluna program simgesini, simgesi yoksa (bağlantı) ok işaretini çizer.
    static void HedefSimgesi(Graphics g, string hedef, RectangleF satir, Brush yedek)
    {
        bool baglanti = hedef == "" || (hedef.Contains("://") && !hedef.StartsWith("shell:", StringComparison.OrdinalIgnoreCase));
        if (!baglanti && Uygulamalar.Simge(hedef) is { } resim) g.DrawImage(resim, satir.X + 10, satir.Y + (satir.Height - 24) / 2, 24, 24);
        else g.DrawString(baglanti ? "\uE71B" : "\uE7C3", Simge, yedek, new RectangleF(satir.X + 6, satir.Y + 1, 32, satir.Height), Orta);
    }

    void SeciciCiz(Graphics g)
    {
        using var beyaz = new SolidBrush(Color.White); using var soluk = new SolidBrush(Soluk); using var acik = new SolidBrush(Acik);
        var geri = new RectangleF(Liste.X - 6, 32, 32, 32);
        if (geri.Contains(fare)) Dolgu(g, geri, 9, Beyaz(16));
        g.DrawString("\uE72B", Simge, acik, geri, Orta);
        alanlar.Add((geri, () => Sec(secili)));
        g.DrawString(T("Ne açılsın?", "Open what?"), Baslik, beyaz, new RectangleF(Liste.X + 32, 30, Liste.Width - 32, 34), Sol);
        Dolgu(g, AramaKutusu, 9, Kutu);
        g.DrawString("\uE721", Simge, soluk, new RectangleF(AramaKutusu.X + 6, AramaKutusu.Y + 1, 32, AramaKutusu.Height), Orta);

        var sonuc = Sonuclar();
        kaydirma = Math.Clamp(kaydirma, 0, Math.Max(0, sonuc.Count - SeciciSatir));
        for (int k = 0; k < SeciciSatir && k + kaydirma < sonuc.Count; k++)
        {
            var (ad, hedef) = sonuc[k + kaydirma];
            var r = Liste with { Y = SeciciY + k * SatirAdim };
            if (r.Contains(fare)) Dolgu(g, r, 9, Beyaz(16));
            HedefSimgesi(g, hedef, r, soluk);
            // Adı boş satır, yazılan bağlantıyı ya da dosya yolunu açma önerisidir.
            g.DrawString(ad == "" ? T("Aç: ", "Open: ") + hedef : ad, Metin, acik, new RectangleF(r.X + 44, r.Y, r.Width - 56, r.Height), Sol);
            alanlar.Add((r, () => HedefSec(ad, hedef)));
        }
        if (sonuc.Count == 0)
            g.DrawString(T("Eşleşen program yok", "No matching apps"), Metin, soluk, Liste with { Y = SeciciY, X = Liste.X + 12 }, Sol);
        if (sonuc.Count > SeciciSatir)      // kaydırma çubuğu: yalnızca gösterge
        {
            float yol = SeciciSatir * SatirAdim - 4, boy = Math.Max(24, yol * SeciciSatir / sonuc.Count);
            Dolgu(g, new RectangleF(Liste.Right + 6, SeciciY + (yol - boy) * kaydirma / (sonuc.Count - SeciciSatir), 3, boy), 2, Beyaz(60));
        }

        // Listede olmayan (kurulumsuz, taşınabilir) programlar için.
        var gozat = Liste with { Y = SeciciY + SeciciSatir * SatirAdim + 6 };
        Dolgu(g, new RectangleF(Liste.X, gozat.Y - 4, Liste.Width, 1), 0, Beyaz(18));
        if (gozat.Contains(fare)) Dolgu(g, gozat, 9, Beyaz(16));
        g.DrawString("\uE8E5", Simge, soluk, new RectangleF(gozat.X + 6, gozat.Y + 1, 32, gozat.Height), Orta);
        g.DrawString(T("Listede yok mu? Dosyadan seç…", "Not listed? Browse for a file…"), Metin, acik, new RectangleF(gozat.X + 44, gozat.Y, gozat.Width - 48, gozat.Height), Sol);
        alanlar.Add((gozat, Gozat));
    }

    static Color Beyaz(int alfa) => Color.FromArgb(alfa, 255, 255, 255);

    static void Dolgu(Graphics g, RectangleF r, float yaricap, Color renk)
    {
        using var boya = new SolidBrush(renk);
        if (yaricap <= 0) { g.FillRectangle(boya, r); return; }
        using var yol = Yuvarlak(r, yaricap);
        g.FillPath(boya, yol);
    }

    static void Dondur(Graphics g, float x, float y, float aci, Action ciz)
    {
        var onceki = g.Save();
        g.TranslateTransform(x, y); g.RotateTransform(aci);
        ciz();
        g.Restore(onceki);
    }

    static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
    {
        var p = new GraphicsPath(); float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int ozellik, ref int deger, int boy);
}
