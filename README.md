# Kenar

Windows için touchpad kenar hareketleri. Sistem tepsisinde çalışır.

Dört kenara ve dört köşeye ayarlar penceresinden eylem atanır (tepsi simgesine tıkla ya da programı yeniden aç):

- Kenarlar (kaydırma): ses, ekran parlaklığı, parça değiştir, pencere değiştir
- Kenar ve köşeler (tek seferlik): sesi kapat, oynat/duraklat, sonraki/önceki parça, program ya da bağlantı aç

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
