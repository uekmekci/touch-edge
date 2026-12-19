using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

namespace Kenar;

/// Ayarlar penceresi: solda touchpad çizimi (bölgeye tıkla), sağda seçili bölgenin eylemi.
/// Her değişiklik anında kaydedilir; "Tamam" düğmesi yok.
sealed class Ayarlar : Form
{
    const string CalistirAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string[] Adlar = ["Sol kenar", "Sağ kenar", "Üst kenar", "Alt kenar", "Sol üst köşe", "Sağ üst köşe", "Sol alt köşe", "Sağ alt köşe"];
    static readonly Color Zemin = Color.FromArgb(20, 24, 23), Soluk = Color.FromArgb(150, 162, 157);

    sealed record Secenek<T>(T Deger, string Ad) { public override string ToString() => Ad; }
    sealed class Tuval : Panel { public Tuval() { DoubleBuffered = true; } }

    readonly Ayar ayar;
    readonly Action degisti;
    readonly Tuval pad = new() { Location = new(12, 12), Size = new(440, 316) };
    readonly Label baslik = new() { Location = new(468, 16), AutoSize = true, Font = new Font("Segoe UI Variable Display", 15, FontStyle.Bold) };
    readonly Label ipucu = new() { Location = new(471, 50), AutoSize = true, ForeColor = Soluk };
    readonly ComboBox eylem = new() { Location = new(470, 82), Width = 270, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly Label hedefEtiket = new() { Location = new(471, 122), AutoSize = true, ForeColor = Soluk, Text = "Program, dosya ya da bağlantı" };
    readonly TextBox hedef = new() { Location = new(470, 144), Width = 186, PlaceholderText = "C:\\...\\program.exe ya da https://..." };
    readonly Button gozat = new() { Location = new(662, 143), Size = new(78, 27), Text = "Gözat…" };
    int secili = 1, uzerinde = -1;
    bool dolduruluyor;

    Atama Atanan(int i) => i < 4 ? ayar.Kenarlar[i] : ayar.Koseler[i - 4];
    float Olcek => DeviceDpi / 96f;

    public Ayarlar(Ayar ayar, Action degisti)
    {
        this.ayar = ayar; this.degisti = degisti;
        Text = "Kenar"; Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        ClientSize = new Size(756, 340);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Zemin; ForeColor = Color.White; Font = new Font("Segoe UI", 9.5f);

        var cizgi = new Label { Location = new(470, 190), Size = new(270, 1), BackColor = Color.FromArgb(52, 60, 57) };
        var hassasiyet = Liste(206, "Hassasiyet", [(1.0, "Düşük"), (1.5, "Orta"), (2.0, "Yüksek"), (3.0, "Çok yüksek")], ayar.Hassasiyet, v => ayar.Hassasiyet = v);
        var genislik = Liste(240, "Kenar genişliği", [(0.05, "Dar"), (0.08, "Orta"), (0.12, "Geniş")], ayar.KenarGenisligi, v => ayar.KenarGenisligi = v);

        var etkin = new CheckBox { Location = new(472, 280), AutoSize = true, Text = "Hareketler etkin", Checked = ayar.Etkin };
        etkin.CheckedChanged += (_, _) => { ayar.Etkin = etkin.Checked; degisti(); };
        var baslat = new CheckBox { Location = new(472, 306), AutoSize = true, Text = "Windows ile başlat" };
        using (var a = Registry.CurrentUser.OpenSubKey(CalistirAnahtari)) baslat.Checked = a?.GetValue("Kenar") != null;
        baslat.CheckedChanged += (_, _) =>
        {
            using var a = Registry.CurrentUser.CreateSubKey(CalistirAnahtari);
            if (baslat.Checked) a.SetValue("Kenar", $"\"{Environment.ProcessPath}\" --arka"); else a.DeleteValue("Kenar", false);
        };

        eylem.SelectedIndexChanged += (_, _) =>
        {
            if (dolduruluyor || eylem.SelectedItem is not Secenek<string> s) return;
            Atanan(secili).Eylem = s.Deger;
            HedefiGoster(); degisti(); pad.Invalidate();
        };
        hedef.TextChanged += (_, _) => { if (!dolduruluyor) { Atanan(secili).Hedef = hedef.Text; degisti(); pad.Invalidate(); } };
        gozat.Click += (_, _) =>
        {
            using var d = new OpenFileDialog { Title = "Açılacak programı ya da dosyayı seç", Filter = "Programlar ve kısayollar|*.exe;*.lnk;*.bat;*.cmd|Tüm dosyalar|*.*", DereferenceLinks = false };
            if (d.ShowDialog(this) == DialogResult.OK) hedef.Text = d.FileName;
        };

        pad.Paint += (_, e) => Ciz(e.Graphics);
        pad.MouseMove += (_, e) => { int i = Bul(e.Location); if (i != uzerinde) { uzerinde = i; pad.Cursor = i < 0 ? Cursors.Default : Cursors.Hand; pad.Invalidate(); } };
        pad.MouseLeave += (_, _) => { uzerinde = -1; pad.Invalidate(); };
        pad.MouseDown += (_, e) => { int i = Bul(e.Location); if (i >= 0) Sec(i); };

        Controls.AddRange([pad, baslik, ipucu, eylem, hedefEtiket, hedef, gozat, cizgi, .. hassasiyet, .. genislik, etkin, baslat]);
        // Denetimler eklendikten sonra: konumlar 96 dpi için yazıldı, WinForms ekran ölçeğine göre büyütsün.
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        Sec(secili);
    }

    Control[] Liste<T>(int y, string ad, (T, string)[] secenekler, T simdiki, Action<T> koy)
    {
        var etiket = new Label { Location = new(471, y + 4), AutoSize = true, Text = ad, ForeColor = Soluk };
        var kutu = new ComboBox { Location = new(590, y), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var (deger, metin) in secenekler) kutu.Items.Add(new Secenek<T>(deger, metin));
        kutu.SelectedIndex = Math.Max(0, Array.FindIndex(secenekler, s => Equals(s.Item1, simdiki)));
        kutu.SelectedIndexChanged += (_, _) => { koy(((Secenek<T>)kutu.SelectedItem!).Deger); degisti(); };
        return [etiket, kutu];
    }

    public void Sec(int i)
    {
        secili = i; dolduruluyor = true;
        baslik.Text = Adlar[i];
        ipucu.Text = i < 4 ? "Kenar boyunca tek parmakla kaydır" : "Köşeye iki kez dokun";
        eylem.Items.Clear();
        foreach (var e in Eylem.Hepsi) if (i < 4 || !e.Surekli) eylem.Items.Add(new Secenek<string>(e.Kod, e.Ad));
        eylem.SelectedItem = eylem.Items.Cast<Secenek<string>>().FirstOrDefault(s => s.Deger == Atanan(i).Eylem) ?? eylem.Items[0];
        hedef.Text = Atanan(i).Hedef;
        dolduruluyor = false;
        HedefiGoster(); pad.Invalidate();
    }

    void HedefiGoster() => hedefEtiket.Visible = hedef.Visible = gozat.Visible = Atanan(secili).Eylem == "Ac";

    // Çizim ölçüleri 96 dpi içindir; Olcek ile çarpılır.
    static readonly RectangleF Govde = new(70, 58, 300, 200);

    static RectangleF Bolge(int i)
    {
        var p = Govde;
        return i switch
        {
            0 => new(p.X + 9, p.Y + 54, 12, p.Height - 108),
            1 => new(p.Right - 21, p.Y + 54, 12, p.Height - 108),
            2 => new(p.X + 54, p.Y + 9, p.Width - 108, 12),
            3 => new(p.X + 54, p.Bottom - 21, p.Width - 108, 12),
            _ => new(i % 2 == 0 ? p.X + 9 : p.Right - 41, i < 6 ? p.Y + 9 : p.Bottom - 41, 32, 32),
        };
    }

    int Bul(Point fare)
    {
        var n = new PointF(fare.X / Olcek, fare.Y / Olcek);
        for (int i = 7; i >= 0; i--) { var r = Bolge(i); r.Inflate(9, 9); if (r.Contains(n)) return i; }
        return -1;
    }

    void Ciz(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Zemin);
        g.ScaleTransform(Olcek, Olcek);

        using (var govde = Yuvarlak(Govde, 22))
        using (var dolgu = new LinearGradientBrush(new PointF(0, Govde.Y), new PointF(0, Govde.Bottom), Color.FromArgb(46, 54, 51), Color.FromArgb(27, 32, 30)))
        using (var kenar = new Pen(Color.FromArgb(70, 255, 255, 255)))
        {
            g.FillPath(dolgu, govde); g.DrawPath(kenar, govde);
        }

        using var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var sol = new StringFormat(orta) { Alignment = StringAlignment.Near };
        using var sag = new StringFormat(orta) { Alignment = StringAlignment.Far };
        using var yazi = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel);
        using var kucuk = new Font("Segoe UI", 11, GraphicsUnit.Pixel);
        using (var b = new SolidBrush(Color.FromArgb(90, 100, 96)))
            g.DrawString("Ayarlamak için bir kenara\nya da köşeye tıkla", kucuk, b, Govde, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });

        for (int i = 0; i < 8; i++)
        {
            var a = Atanan(i);
            bool bos = a.Eylem == "Yok";
            Color renk = i == secili ? Gosterge.Yesil : i == uzerinde ? Color.FromArgb(170, 182, 177) : bos ? Color.FromArgb(62, 71, 68) : Color.FromArgb(105, 118, 113);
            using var boya = new SolidBrush(renk);
            using var sekil = Yuvarlak(Bolge(i), i < 4 ? 6 : 10);
            g.FillPath(boya, sekil);

            using var metin = new SolidBrush(i == secili ? Gosterge.Yesil : bos ? Color.FromArgb(110, 120, 116) : Color.FromArgb(215, 224, 220));
            string ad = bos ? "boş" : a.Kisa();
            var p = Govde; float yarim = p.Width / 2 - 50;
            switch (i)
            {
                case 0: Dondur(g, p.X - 20, p.Y + p.Height / 2, -90, () => g.DrawString(ad, yazi, metin, new RectangleF(-p.Height / 2, -11, p.Height, 22), orta)); break;
                case 1: Dondur(g, p.Right + 20, p.Y + p.Height / 2, 90, () => g.DrawString(ad, yazi, metin, new RectangleF(-p.Height / 2, -11, p.Height, 22), orta)); break;
                case 2: g.DrawString(ad, yazi, metin, new RectangleF(p.X, p.Y - 31, p.Width, 22), orta); break;
                case 3: g.DrawString(ad, yazi, metin, new RectangleF(p.X, p.Bottom + 9, p.Width, 22), orta); break;
                default:
                    var r = new RectangleF(i % 2 == 0 ? p.X + 48 : p.X + p.Width / 2 + 2, i < 6 ? p.Y + 25 : p.Bottom - 43, yarim, 18);
                    g.DrawString(ad, kucuk, metin, r, i % 2 == 0 ? sol : sag);
                    break;
            }
        }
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
}
