namespace Kenar;

enum Yan { Yok, Sol, Sag, Ust, Alt }

/// Tek parmağın touchpad kenarındaki/köşesindeki hareketini yorumlar.
/// Saf mantık, donanım yok: `dotnet Kenar.dll --test` ile denenir.
sealed class Hareket
{
    public double KenarGenisligi = 0.08;
    const double KoseBoyu = 0.15, Esik = 0.03;
    const int DokunmaMs = 250, CiftMs = 500, KopmaMs = 300;

    public event Action<Yan>? Basladi;          // kaydırma kesinleşti
    public event Action<Yan, double>? Kaydi;    // kenar boyunca yol, pedin oranı (yukarı/sağ artı)
    public event Action<int>? KoseCiftDokunus;  // 0 sol üst, 1 sağ üst, 2 sol alt, 3 sağ alt
    public bool Kilit { get; private set; }     // imleç dondurulsun mu

    bool dokunuyor, kaydiriyor;
    Yan yan;
    int kose, sonKose = -1;
    double x0, y0, son;
    long t0, sonMs, sonDokunus;

    /// x,y: 0..1, sol üst köşe (0,0). parmak > 1 ise hareket iptal edilir.
    public void Besle(bool temas, double x, double y, int parmak, long ms)
    {
        // Kalkış raporu kaçtıysa eski dokunuş yeni dokunuşa yapışmasın.
        if (dokunuyor && ms - sonMs > KopmaMs) { dokunuyor = Kilit = false; sonKose = -1; }
        sonMs = ms;

        if (temas && !dokunuyor)
        {
            dokunuyor = true; kaydiriyor = false; x0 = x; y0 = y; t0 = ms;
            double w = KenarGenisligi, k = KoseBoyu;
            yan = x > 1 - w ? Yan.Sag : x < w ? Yan.Sol : y > 1 - w ? Yan.Alt : y < w ? Yan.Ust : Yan.Yok;
            kose = (x < k || x > 1 - k) && (y < k || y > 1 - k) ? (x > .5 ? 1 : 0) + (y > .5 ? 2 : 0) : -1;
            Kilit = parmak <= 1 && (yan != Yan.Yok || kose >= 0);
        }
        else if (temas && Kilit)
        {
            if (parmak > 1) { Kilit = false; return; }
            double dx = x - x0, dy = y0 - y;
            bool dikey = yan is Yan.Sol or Yan.Sag;
            double boyunca = dikey ? dy : dx, capraz = dikey ? dx : dy;
            if (!kaydiriyor)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) < Esik) return;
                // Kenardan içeri doğru giden parmak imleci oynatmak istiyordur: bırak.
                if (yan == Yan.Yok || Math.Abs(capraz) > Math.Abs(boyunca)) { Kilit = false; return; }
                kaydiriyor = true; son = boyunca;
                Basladi?.Invoke(yan);
                return;
            }
            Kaydi?.Invoke(yan, boyunca - son);
            son = boyunca;
        }
        else if (!temas && dokunuyor)
        {
            dokunuyor = false;
            bool dokunus = Kilit && !kaydiriyor && kose >= 0 && ms - t0 < DokunmaMs;
            Kilit = false;
            if (!dokunus) sonKose = -1;
            else if (kose == sonKose && ms - sonDokunus < CiftMs) { sonKose = -1; KoseCiftDokunus?.Invoke(kose); }
            else { sonKose = kose; sonDokunus = ms; }
        }
    }

    public static int Sina()
    {
        var h = new Hareket();
        double toplam = 0; int kose = -1; var bas = Yan.Yok;
        h.Kaydi += (_, d) => toplam += d;
        h.KoseCiftDokunus += k => kose = k;
        h.Basladi += y => bas = y;
        void Bekle(bool kosul, string ad) { if (!kosul) throw new Exception("BAŞARISIZ: " + ad); Console.WriteLine("tamam: " + ad); }

        h.Besle(true, .97, .8, 1, 0);
        Bekle(h.Kilit, "sağ kenara dokununca imleç kilitlenir");
        for (int i = 1; i <= 10; i++) h.Besle(true, .97, .8 - i * .05, 1, i * 10);
        h.Besle(false, 0, 0, 0, 200);
        Bekle(bas == Yan.Sag && Math.Abs(toplam - .45) < 1e-9 && !h.Kilit, "sağ kenarda yukarı kaydırma +0.45 verir");

        h.Besle(true, .97, .5, 1, 1000); h.Besle(true, .90, .5, 1, 1010);
        Bekle(!h.Kilit, "kenardan içeri giden parmak serbest kalır");
        h.Besle(false, 0, 0, 0, 1020);

        h.Besle(true, .5, .5, 1, 2000);
        Bekle(!h.Kilit, "ortadaki dokunuş kilitlemez");
        h.Besle(false, 0, 0, 0, 2050);

        h.Besle(true, .95, .05, 1, 3000); h.Besle(false, 0, 0, 0, 3080);
        Bekle(kose == -1, "tek dokunuş köşe eylemi yapmaz");
        h.Besle(true, .95, .05, 1, 3200); h.Besle(false, 0, 0, 0, 3280);
        Bekle(kose == 1, "sağ üst köşeye çift dokunuş");

        toplam = 0;
        h.Besle(true, .5, .97, 1, 4000); h.Besle(true, .6, .97, 2, 4010); h.Besle(true, .8, .97, 2, 4020);
        Bekle(!h.Kilit && toplam == 0, "iki parmak hareketi iptal eder");
        h.Besle(false, 0, 0, 0, 4030);

        h.Besle(true, .97, .5, 1, 5000);              // kalkış raporu gelmedi
        h.Besle(true, .5, .5, 1, 6000);
        Bekle(!h.Kilit, "kopan dokunuş kilidi bırakır");
        return 0;
    }
}
