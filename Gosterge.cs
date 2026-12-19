using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Kenar;

/// Ekranın üstünde beliren hap biçimli gösterge. Tıklamayı geçirir, odağı almaz.
sealed class Gosterge : Form
{
    /// Windows 10'da Segoe Fluent Icons yok; aynı kodları taşıyan MDL2'ye düş.
    public static readonly string SimgeYazisi = new Font("Segoe Fluent Icons", 10).Name == "Segoe Fluent Icons" ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    public static readonly Color Yesil = Color.FromArgb(70, 230, 170), Kehribar = Color.FromArgb(255, 170, 60);

    readonly System.Windows.Forms.Timer zaman = new() { Interval = 30 };
    string simge = "", yazi = "";
    double deger;
    Color renk;
    long bitis;

    public Gosterge()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        zaman.Tick += (_, _) =>
        {
            long kalan = bitis - Environment.TickCount64;
            if (kalan <= 0) { zaman.Stop(); Hide(); }
            else if (kalan < 250) Ciz((byte)(kalan * 255 / 250));
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x80000 /* LAYERED */ | 0x80 /* TOOLWINDOW */ | 0x8 /* TOPMOST */ | 0x20 /* TRANSPARENT */ | 0x08000000 /* NOACTIVATE */;
            return p;
        }
    }

    /// deger 0..1 ise çubuk ve yüzde, negatifse yalnızca yazı gösterilir.
    public void Goster(string simge, double deger, string yazi, Color renk)
    {
        (this.simge, this.deger, this.yazi, this.renk) = (simge, deger, yazi, renk);
        bitis = Environment.TickCount64 + 1400;
        if (!Visible) Show();
        Ciz(255);
        zaman.Start();
    }

    void Ciz(byte alfa)
    {
        var ekran = Screen.FromPoint(Cursor.Position).Bounds;
        using var bmp = Resim(DeviceDpi / 96f, simge, deger, yazi, renk);
        var hedef = new Point(ekran.Left + (ekran.Width - bmp.Width) / 2, ekran.Top + bmp.Height);
        var boyut = bmp.Size; var kaynak = Point.Empty;
        var karisim = new BLENDFUNCTION { SabitAlfa = alfa, AlfaBicimi = 1 };
        IntPtr ekranDC = GetDC(0), bellek = CreateCompatibleDC(ekranDC), hbmp = bmp.GetHbitmap(Color.FromArgb(0)), eski = SelectObject(bellek, hbmp);
        UpdateLayeredWindow(Handle, ekranDC, ref hedef, ref boyut, bellek, ref kaynak, 0, ref karisim, 2);
        SelectObject(bellek, eski); DeleteObject(hbmp); DeleteDC(bellek); ReleaseDC(0, ekranDC);
    }

    public static Bitmap Resim(float o, string simge, double deger, string yazi, Color renk)
    {
        int g = (int)(340 * o), y = (int)(56 * o);
        var bmp = new Bitmap(g, y);
        using var c = Graphics.FromImage(bmp);
        c.SmoothingMode = SmoothingMode.AntiAlias;
        c.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;   // saydam zeminde ClearType saçak yapar

        using (var hap = Yuvarlak(new RectangleF(.5f, .5f, g - 1, y - 1)))
        using (var zemin = new LinearGradientBrush(new Point(0, 0), new Point(0, y), Color.FromArgb(240, 30, 36, 34), Color.FromArgb(240, 14, 17, 16)))
        using (var cerceve = new Pen(Color.FromArgb(70, 255, 255, 255), o))
        {
            c.FillPath(zemin, hap);
            c.DrawPath(cerceve, hap);
        }

        using var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var simgeYazi = new Font(SimgeYazisi, 20 * o, GraphicsUnit.Pixel);
        using var metin = new Font("Segoe UI Semibold", 15 * o, GraphicsUnit.Pixel);
        using var boya = new SolidBrush(renk);
        c.DrawString(simge, simgeYazi, boya, new RectangleF(10 * o, 1 * o, 40 * o, y), orta);

        if (deger < 0)
        {
            using var sol = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            c.DrawString(yazi, metin, Brushes.White, new RectangleF(54 * o, 0, g - 74 * o, y), sol);
            return bmp;
        }

        var ray = new RectangleF(56 * o, y / 2f - 5 * o, g - 56 * o - 72 * o, 10 * o);
        using (var rayYolu = Yuvarlak(ray))
        using (var rayBoya = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
        {
            c.FillPath(rayBoya, rayYolu);
            c.SetClip(rayYolu);
            c.FillRectangle(boya, ray.X, ray.Y, (float)(ray.Width * deger), ray.Height);
            c.ResetClip();
        }
        c.DrawString($"{Math.Round(deger * 100)}%", metin, Brushes.White, new RectangleF(g - 68 * o, 0, 56 * o, y), orta);
        return bmp;
    }

    static GraphicsPath Yuvarlak(RectangleF r)
    {
        var p = new GraphicsPath();
        float d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 90, 180);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
        p.CloseFigure();
        return p;
    }

    [StructLayout(LayoutKind.Sequential)] struct BLENDFUNCTION { public byte Islem, Bayrak, SabitAlfa, AlfaBicimi; }

    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr hedefDC, ref Point hedef, ref Size boyut, IntPtr kaynakDC, ref Point kaynak, int anahtar, ref BLENDFUNCTION k, int bayrak);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr nesne);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr nesne);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
}
