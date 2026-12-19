using System.Collections;
using System.Runtime.InteropServices;
using Windows.Media.Control;

namespace Kenar;

static class Ses
{
    static IAudioEndpointVolume? uc; static long ucZamani;

    static IAudioEndpointVolume Uc()
    {
        // Varsayılan çıkış değişebilir (kulaklık takıldı): 2 saniyede bir yeniden sor.
        if (uc != null && Environment.TickCount64 - ucZamani < 2000) return uc;
        var sayici = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        sayici.GetDefaultAudioEndpoint(0 /* çıkış */, 1 /* multimedya */, out var aygit);
        var iid = typeof(IAudioEndpointVolume).GUID;
        aygit.Activate(ref iid, 23, 0, out var o);
        ucZamani = Environment.TickCount64;
        return uc = (IAudioEndpointVolume)o;
    }

    public static float Duzey
    {
        get { Uc().GetMasterVolumeLevelScalar(out var v); return v; }
        set { var g = Guid.Empty; Uc().SetMasterVolumeLevelScalar(Math.Clamp(value, 0, 1), ref g); if (value > 0) Uc().SetMute(false, ref g); }
    }

    public static bool Sessiz
    {
        get { Uc().GetMute(out var m); return m; }
        set { var g = Guid.Empty; Uc().SetMute(value, ref g); }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int akis, int maske, out IntPtr liste);
        void GetDefaultAudioEndpoint(int akis, int rol, out IMMDevice aygit);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        void Activate(ref Guid iid, int baglam, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object arayuz);
    }

    // Sıra vtable sırasıdır; kullanılmayanlar da yerinde durmalı.
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(IntPtr p);
        void UnregisterControlChangeNotify(IntPtr p);
        void GetChannelCount(out int n);
        void SetMasterVolumeLevel(float db, ref Guid baglam);
        void SetMasterVolumeLevelScalar(float v, ref Guid baglam);
        void GetMasterVolumeLevel(out float db);
        void GetMasterVolumeLevelScalar(out float v);
        void SetChannelVolumeLevel(int kanal, float db, ref Guid baglam);
        void SetChannelVolumeLevelScalar(int kanal, float v, ref Guid baglam);
        void GetChannelVolumeLevel(int kanal, out float db);
        void GetChannelVolumeLevelScalar(int kanal, out float v);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid baglam);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
}

/// İmlecin bulunduğu ekranın parlaklığı: harici monitörde DDC/CI, dizüstü panelinde WMI.
static class Parlaklik
{
    static IntPtr fiziksel;         // DDC kolu; sıfırsa dahili panel
    static uint min, max;
    static int hedef, calisiyor;

    /// Kaydırma başında çağrılır; 0..100, desteklenmiyorsa -1.
    public static int Oku()
    {
        if (fiziksel != 0) { DestroyPhysicalMonitor(fiziksel); fiziksel = 0; }
        var pm = new PHYSICAL_MONITOR[1];
        if (GetPhysicalMonitorsFromHMONITOR(MonitorFromPoint(Cursor.Position, 2), 1, pm))
        {
            if (GetMonitorBrightness(pm[0].Kol, out min, out uint simdi, out max) && max > min)
            {
                fiziksel = pm[0].Kol;
                return (int)((simdi - min) * 100 / (max - min));
            }
            DestroyPhysicalMonitor(pm[0].Kol);
        }
        // Properties_ ile eriş: WMI nesnelerinin dinamik üyeleri nesneye özeldir, C# bunları önbelleğe alınca ikinci çağrı patlar.
        try { foreach (dynamic o in Wmi("WmiMonitorBrightness")) return (int)o.Properties_.Item("CurrentBrightness").Value; } catch { }
        return -1;
    }

    /// DDC ve WMI yavaş (onlarca ms): arka planda, yalnızca en son değer uygulanır.
    public static void Yaz(int yuzde)
    {
        hedef = yuzde;
        if (Interlocked.Exchange(ref calisiyor, 1) != 0) return;
        Task.Run(() =>
        {
            int son = -1;
            try { while (son != hedef) Uygula(son = hedef); }
            catch { }
            finally { calisiyor = 0; }
            if (son != hedef) Yaz(hedef);   // döngü biterken gelen değer kaybolmasın
        });
    }

    static void Uygula(int v)
    {
        if (fiziksel != 0) SetMonitorBrightness(fiziksel, (uint)(min + v * (max - min) / 100));
        else foreach (dynamic o in Wmi("WmiMonitorBrightnessMethods"))
        {
            dynamic girdi = o.Methods_.Item("WmiSetBrightness").InParameters.SpawnInstance_();
            girdi.Properties_.Item("Timeout").Value = 1;
            girdi.Properties_.Item("Brightness").Value = v;
            o.ExecMethod_("WmiSetBrightness", girdi);
        }
    }

    static IEnumerable Wmi(string sinif)
    {
        dynamic bulucu = Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator")!)!;
        return (IEnumerable)bulucu.ConnectServer(".", @"root\wmi").ExecQuery("SELECT * FROM " + sinif);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PHYSICAL_MONITOR { public IntPtr Kol; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Ad; }

    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, int bayrak);
    [DllImport("dxva2.dll")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m, int n, [Out] PHYSICAL_MONITOR[] pm);
    [DllImport("dxva2.dll")] static extern bool GetMonitorBrightness(IntPtr h, out uint min, out uint simdi, out uint max);
    [DllImport("dxva2.dll")] static extern bool SetMonitorBrightness(IntPtr h, uint v);
    [DllImport("dxva2.dll")] static extern bool DestroyPhysicalMonitor(IntPtr h);
}

static class Medya
{
    public const byte Sonraki = 0xB0, Onceki = 0xB1, OynatDuraklat = 0xB3, Alt = 0x12, Shift = 0x10, Tab = 0x09;

    public static void Bas(byte vk, bool birak = false) => keybd_event(vk, 0, birak ? 2 : 0, 0);
    public static void Tus(byte vk) { Bas(vk); Bas(vk, true); }

    public static async Task<string?> Calan()
    {
        try
        {
            var oturum = (await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetCurrentSession();
            if (oturum == null) return null;
            var p = await oturum.TryGetMediaPropertiesAsync();
            return string.IsNullOrEmpty(p.Title) ? null : string.IsNullOrEmpty(p.Artist) ? p.Title : $"{p.Title} · {p.Artist}";
        }
        catch { return null; }
    }

    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte tarama, int bayrak, IntPtr ek);
}
