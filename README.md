# Kenar

Windows için touchpad kenar hareketleri. Sistem tepsisinde çalışır.

- Sağ kenar: ses
- Sol kenar: ekran parlaklığı (harici monitörde DDC/CI)
- Alt kenar: sonraki / önceki parça
- Üst kenar: pencere değiştir (Alt+Tab)
- Köşeye çift dokunma: atanabilir eylem

Precision Touchpad ve .NET 11 gerekir.

## Derleme ve kurulum

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o yayin
powershell -ExecutionPolicy Bypass -File .\kur.ps1
```

## Sınama

```powershell
dotnet build -c Release
dotnet bin\Release\net11.0-windows10.0.19041.0\Kenar.dll --test   # hareket mantığı
dotnet bin\Release\net11.0-windows10.0.19041.0\Kenar.dll --tani   # touchpad, ses, parlaklık yoklaması
```
