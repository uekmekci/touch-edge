using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Kenar;

/// Precision Touchpad'in ham HID raporlarını okur: imleçten bağımsız, mutlak parmak konumu.
static class Dokunmatik
{
    public record struct Temas(bool Var, double X, double Y, int Parmak, bool Basili);
    sealed record Aygit(byte[] On, (ushort Kol, int MaxX, int MaxY)[] Parmaklar);

    const int Tamam = 0x00110000;       // HIDP_STATUS_SUCCESS
    const ushort Sayisal = 0x0D, Genel = 0x01, Dugme = 0x09;
    static readonly Dictionary<IntPtr, Aygit?> aygitlar = new();
    static readonly ushort[] kullanimlar = new ushort[16];
    static byte[] tampon = new byte[256];

    public static void Kaydol(IntPtr hwnd)
    {
        var d = new RAWINPUTDEVICE { Sayfa = Sayisal, Kullanim = 0x05, Bayrak = 0x100 /* INPUTSINK: arka planda da al */, Hedef = hwnd };
        if (!RegisterRawInputDevices([d], 1, Marshal.SizeOf<RAWINPUTDEVICE>())) throw new Win32Exception();
    }

    /// WM_INPUT'un lParam'ından ilk parmağı çıkarır. Touchpad raporu değilse null.
    public static Temas? Oku(IntPtr lParam)
    {
        int baslik = 8 + 2 * IntPtr.Size, boy = 0;
        GetRawInputData(lParam, 0x10000003, null, ref boy, baslik);
        if (boy > tampon.Length) tampon = new byte[boy];
        if (GetRawInputData(lParam, 0x10000003, tampon, ref boy, baslik) <= 0 || BitConverter.ToInt32(tampon, 0) != 2) return null;
        var a = AygitAl((IntPtr)BitConverter.ToInt64(tampon, 8));
        int raporBoy = BitConverter.ToInt32(tampon, baslik), adet = BitConverter.ToInt32(tampon, baslik + 4);
        if (a == null || adet < 1) return null;

        ref byte rapor = ref tampon[baslik + 8];
        var t = new Temas();
        foreach (var p in a.Parmaklar)
        {
            if (!Kullanim(a, Sayisal, p.Kol, 0x42 /* uç değiyor */, ref rapor, raporBoy)) continue;
            t.Parmak++;
            if (t.Var) continue;
            if (HidP_GetUsageValue(0, Genel, p.Kol, 0x30, out uint x, a.On, ref rapor, raporBoy) != Tamam) continue;
            if (HidP_GetUsageValue(0, Genel, p.Kol, 0x31, out uint y, a.On, ref rapor, raporBoy) != Tamam) continue;
            t.Var = true; t.X = (double)x / p.MaxX; t.Y = (double)y / p.MaxY;
        }
        if (HidP_GetUsageValue(0, Sayisal, 0, 0x54 /* temas sayısı */, out uint sayi, a.On, ref rapor, raporBoy) == Tamam)
            t.Parmak = Math.Max(t.Parmak, (int)sayi);
        t.Basili = Kullanim(a, Dugme, 0, 1, ref rapor, raporBoy);
        return t;
    }

    static bool Kullanim(Aygit a, ushort sayfa, ushort kol, ushort aranan, ref byte rapor, int boy)
    {
        uint n = (uint)kullanimlar.Length;
        return HidP_GetUsages(0, sayfa, kol, kullanimlar, ref n, a.On, ref rapor, boy) == Tamam
            && Array.IndexOf(kullanimlar, aranan, 0, (int)n) >= 0;
    }

    static Aygit? AygitAl(IntPtr h)
    {
        if (aygitlar.TryGetValue(h, out var a)) return a;
        int n = 0;
        GetRawInputDeviceInfo(h, 0x20000005, null, ref n);
        var on = new byte[n];
        var caps = new byte[64];
        if (GetRawInputDeviceInfo(h, 0x20000005, on, ref n) > 0 && HidP_GetCaps(on, caps) == Tamam)
        {
            ushort adet = BitConverter.ToUInt16(caps, 48);          // NumberInputValueCaps
            var vc = new byte[72 * adet];                           // HIDP_VALUE_CAPS[adet]
            HidP_GetValueCaps(0, vc, ref adet, on);
            var xs = new Dictionary<ushort, int>(); var ys = new Dictionary<ushort, int>();
            for (int i = 0; i < adet * 72; i += 72)
            {
                if (BitConverter.ToUInt16(vc, i) != Genel) continue;
                ushort kol = BitConverter.ToUInt16(vc, i + 6), kullanim = BitConverter.ToUInt16(vc, i + 56);
                int max = BitConverter.ToInt32(vc, i + 44);
                if (kullanim == 0x30) xs[kol] = max; else if (kullanim == 0x31) ys[kol] = max;
            }
            var parmaklar = xs.Keys.Where(k => ys.ContainsKey(k) && xs[k] > 0 && ys[k] > 0).Order().Select(k => (k, xs[k], ys[k])).ToArray();
            if (parmaklar.Length > 0) a = new Aygit(on, parmaklar);
        }
        return aygitlar[h] = a;
    }

    public static IEnumerable<string> Tani()
    {
        int n = 0, boy = Marshal.SizeOf<RAWINPUTDEVICELIST>();
        GetRawInputDeviceList(null, ref n, boy);
        var liste = new RAWINPUTDEVICELIST[n];
        GetRawInputDeviceList(liste, ref n, boy);
        foreach (var d in liste.Where(d => d.Tur == 2))
        {
            var bilgi = new byte[32]; int b = 32;
            BitConverter.TryWriteBytes(bilgi, 32);
            GetRawInputDeviceInfo(d.Kol, 0x2000000b, bilgi, ref b);
            if (BitConverter.ToUInt16(bilgi, 20) != Sayisal || BitConverter.ToUInt16(bilgi, 22) != 0x05) continue;
            var a = AygitAl(d.Kol);
            yield return a == null ? "touchpad bulundu ama X/Y alanları okunamadı"
                : $"touchpad: {a.Parmaklar.Length} parmak yuvası, çözünürlük {a.Parmaklar[0].MaxX}x{a.Parmaklar[0].MaxY}";
        }
    }

    [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICE { public ushort Sayfa, Kullanim; public int Bayrak; public IntPtr Hedef; }
    [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICELIST { public IntPtr Kol; public int Tur; }

    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] d, int n, int boy);
    [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h, uint komut, byte[]? veri, ref int boy, int baslik);
    [DllImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW")] static extern int GetRawInputDeviceInfo(IntPtr h, uint komut, byte[]? veri, ref int boy);
    [DllImport("user32.dll")] static extern int GetRawInputDeviceList([Out] RAWINPUTDEVICELIST[]? l, ref int n, int boy);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(byte[] on, byte[] caps);
    [DllImport("hid.dll")] static extern int HidP_GetValueCaps(int tur, byte[] vc, ref ushort adet, byte[] on);
    [DllImport("hid.dll")] static extern int HidP_GetUsageValue(int tur, ushort sayfa, ushort kol, ushort kullanim, out uint deger, byte[] on, ref byte rapor, int boy);
    [DllImport("hid.dll")] static extern int HidP_GetUsages(int tur, ushort sayfa, ushort kol, [Out] ushort[] liste, ref uint adet, byte[] on, ref byte rapor, int boy);
}
