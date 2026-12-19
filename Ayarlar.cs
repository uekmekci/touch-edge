using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Kenar;

/// Ayarlar penceresi. Tek yüzeye çizilir: solda touchpad (bölge seç), sağda o bölgenin eylem listesi.
/// Her değişiklik anında kaydedilir. Ölçüler 96 dpi içindir; çizimde ve tıklamada Olcek uygulanır.
sealed class Ayarlar : Form
{
    const string CalistirAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const float Genislik = 800, Yukseklik = 468, SatirY = 104, SatirAdim = 38;
    static readonly string[] Adlar = ["Sol kenar", "Sağ kenar", "Üst kenar", "Alt kenar", "Sol üst köşe", "Sağ üst köşe", "Sol alt köşe", "Sağ alt köşe"];
    static readonly Color Zemin = Color.FromArgb(15, 18, 17), Kutu = Color.FromArgb(32, 37, 35), Soluk = Color.FromArgb(128, 139, 135), Acik = Color.FromArgb(196, 204, 200);
    static readonly RectangleF Govde = new(86, 64, 300, 190), Liste = new(476, 0, 288, 34);
    static readonly Font Baslik = new("Segoe UI Semibold", 22, GraphicsUnit.Pixel), Metin = new("Segoe UI", 13.5f, GraphicsUnit.Pixel),
        Kalin = new("Segoe UI Semibold", 12.5f, GraphicsUnit.Pixel), Kucuk = new("Segoe UI", 11.5f, GraphicsUnit.Pixel), Simge = new(Gosterge.SimgeYazisi, 16, GraphicsUnit.Pixel);
    static readonly StringFormat Sol = new() { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap },
        Orta = new(Sol) { Alignment = StringAlignment.Center }, Sag = new(Sol) { Alignment = StringAlignment.Far };

    readonly Ayar ayar;
    readonly Action degisti;
    readonly TextBox hedef = new() { BorderStyle = BorderStyle.None, BackColor = Kutu, ForeColor = Color.White, PlaceholderText = "Program yolu ya da https://…" };
    readonly List<(RectangleF Alan, Action Tikla)> alanlar = new();     // her çizimde yeniden kurulur
    PointF fare = new(-1, -1);
    int secili = 1, ustundeki = -1;
    bool baslat, dolduruluyor;

    float Olcek => DeviceDpi / 96f;
    Atama Atanan(int i) => i < 4 ? ayar.Kenarlar[i] : ayar.Koseler[i - 4];
    (string Kod, string Ad, string Simge, char Yer)[] Secenekler => Array.FindAll(Eylem.Hepsi, e => e.Yer == 'H' || e.Yer == (secili < 4 ? 'K' : 'O'));

    public Ayarlar(Ayar ayar, Action degisti)
    {
        this.ayar = ayar; this.degisti = degisti;
        Text = "Kenar"; Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.Manual;
        BackColor = Zemin; Font = new Font("Segoe UI", 9.5f); DoubleBuffered = true;
        using (var a = Registry.CurrentUser.OpenSubKey(CalistirAnahtari)) baslat = a?.GetValue("Kenar") != null;
        hedef.TextChanged += (_, _) => { if (!dolduruluyor) { Atanan(secili).Hedef = hedef.Text; degisti(); Invalidate(); } };
        Controls.Add(hedef);
        Sec(secili);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int renk = Zemin.R | Zemin.G << 8 | Zemin.B << 16;      // başlık çubuğu zeminle aynı renk: tek parça yüzey
        DwmSetWindowAttribute(Handle, 35 /* DWMWA_CAPTION_COLOR */, ref renk, 4);
    }

    protected override void OnLoad(EventArgs e) { base.OnLoad(e); Boyutla(); CenterToScreen(); }
    protected override void OnDpiChanged(DpiChangedEventArgs e) { base.OnDpiChanged(e); Boyutla(); }
    void Boyutla() { ClientSize = new Size((int)(Genislik * Olcek), (int)(Yukseklik * Olcek)); Yerlestir(); Invalidate(); }

    public void Sec(int i)
    {
        secili = i; dolduruluyor = true;
        hedef.Text = Atanan(i).Hedef;
        dolduruluyor = false;
        Yerlestir(); Invalidate();
    }

    RectangleF HedefKutusu => Liste with { Y = SatirY + Secenekler.Length * SatirAdim + 2, Height = 36 };

    /// Metin kutusu tek gerçek denetim: listenin altındaki çizilmiş kutunun içine oturtulur.
    void Yerlestir()
    {
        hedef.Visible = Atanan(secili).Eylem == "Ac";
        var k = HedefKutusu; float o = Olcek;
        hedef.SetBounds((int)((k.X + 12) * o), (int)(k.Y * o + (k.Height * o - hedef.PreferredHeight) / 2), (int)((k.Width - 52) * o), hedef.PreferredHeight);
    }

    void Gozat()
    {
        using var d = new OpenFileDialog { Title = "Açılacak programı ya da dosyayı seç", Filter = "Programlar ve kısayollar|*.exe;*.lnk;*.bat;*.cmd|Tüm dosyalar|*.*", DereferenceLinks = false };
        if (d.ShowDialog(this) == DialogResult.OK) hedef.Text = d.FileName;
    }

    void BaslatDegistir()
    {
        baslat = !baslat;
        using var a = Registry.CurrentUser.CreateSubKey(CalistirAnahtari);
        if (baslat) a.SetValue("Kenar", $"\"{Environment.ProcessPath}\" --arka"); else a.DeleteValue("Kenar", false);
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
        ActiveControl = null;
        int i = alanlar.FindLastIndex(a => a.Alan.Contains(fare));
        if (i >= 0) { alanlar[i].Tikla(); Invalidate(); }
    }

    /// Sol/sağ ok: bölge değiştir. Yukarı/aşağı ok: eylem değiştir. Metin kutusundayken oklar yazıya aittir.
    protected override bool ProcessCmdKey(ref Message msg, Keys tus)
    {
        if (hedef.Focused && tus != Keys.Escape) return base.ProcessCmdKey(ref msg, tus);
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

    void EylemSec(string kod) { Atanan(secili).Eylem = kod; degisti(); Yerlestir(); Invalidate(); }

    // ---- çizim ----

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.ScaleTransform(Olcek, Olcek);
        alanlar.Clear();
        PedCiz(g); GenelCiz(g); ListeCiz(g);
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
        Bolme(g, "Hassasiyet", 324, [(1.0, "Düşük"), (1.5, "Orta"), (2.0, "Yüksek"), (3.0, "Çok yüksek")], ayar.Hassasiyet, v => ayar.Hassasiyet = v);
        Bolme(g, "Kenar genişliği", 360, [(0.05, "Dar"), (0.08, "Orta"), (0.12, "Geniş")], ayar.KenarGenisligi, v => ayar.KenarGenisligi = v);
        Anahtar(g, 36, 412, "Hareketler etkin", ayar.Etkin, () => { ayar.Etkin = !ayar.Etkin; degisti(); });
        Anahtar(g, 226, 412, "Windows ile başlat", baslat, BaslatDegistir);
    }

    /// Yan yana seçenekler; seçili olan hap içinde.
    void Bolme<T>(Graphics g, string ad, float y, (T Deger, string Ad)[] secenekler, T simdiki, Action<T> koy)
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

    void ListeCiz(Graphics g)
    {
        using var beyaz = new SolidBrush(Color.White); using var soluk = new SolidBrush(Soluk); using var acik = new SolidBrush(Acik); using var yesil = new SolidBrush(Gosterge.Yesil);
        g.DrawString(Adlar[secili], Baslik, beyaz, new RectangleF(Liste.X - 2, 30, Liste.Width, 34), Sol);
        g.DrawString(secili < 4 ? "Kenar boyunca kaydırınca" : "İki kez dokununca", Metin, soluk, new RectangleF(Liste.X, 64, Liste.Width, 22), Sol);

        var s = Secenekler;
        for (int k = 0; k < s.Length; k++)
        {
            string kod = s[k].Kod;
            var r = Liste with { Y = SatirY + k * SatirAdim };
            bool sec = Atanan(secili).Eylem == kod;
            if (sec) Dolgu(g, r, 9, Beyaz(22)); else if (r.Contains(fare)) Dolgu(g, r, 9, Beyaz(11));
            g.DrawString(s[k].Simge, Simge, sec ? yesil : soluk, new RectangleF(r.X + 6, r.Y + 1, 32, r.Height), Orta);
            g.DrawString(s[k].Ad, Metin, sec ? beyaz : acik, new RectangleF(r.X + 44, r.Y, r.Width - 80, r.Height), Sol);
            if (sec) g.DrawString("\uE73E", Simge, yesil, new RectangleF(r.Right - 36, r.Y + 1, 30, r.Height), Orta);
            alanlar.Add((r, () => EylemSec(kod)));
        }

        if (Atanan(secili).Eylem != "Ac") return;
        var kutu = HedefKutusu;
        Dolgu(g, kutu, 9, Kutu);
        var dugme = new RectangleF(kutu.Right - 38, kutu.Y, 38, kutu.Height);
        g.DrawString("\uE8E5", Simge, dugme.Contains(fare) ? beyaz : soluk, dugme, Orta);     // dosya seç
        alanlar.Add((dugme, Gozat));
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
