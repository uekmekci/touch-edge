# Touch Edge

**English** | [Türkçe](README.tr.md)

A free, open-source Windows app that turns the edges and corners of your laptop's touchpad into shortcuts.

Slide a finger up the right edge of the touchpad and the volume goes up. Slide along the left edge and the screen gets brighter. Double-tap a corner and your favorite app opens. You decide what each edge and corner does.

![Settings window](docs/settings-en.png)

## Download

**[Download TouchEdge.exe](https://github.com/uekmekci/touch-edge/releases/latest/download/TouchEdge.exe)** (about 56 MB)

There is no installer. Put the file in any folder and double-click it. You do not need to install .NET or anything else.

> **Windows may show a blue "Windows protected your PC" warning on first launch.** The app is not code-signed, so Windows does not recognize it. Click "More info", then "Run anyway". The full source code is on this page, and you can build it yourself.

## Requirements

- Windows 10 (version 2004 or later) or Windows 11, 64-bit
- A **Precision Touchpad**. Almost every laptop made in recent years has one. If you are not sure: open Settings > Bluetooth & devices > Touchpad. If you see gesture settings there, you have one.

Touch Edge does nothing for an external mouse or a desktop PC. It is for touchpads only.

## What it does

A touchpad has four edges and four corners. Each one gets its own action.

**Edges** respond to one finger sliding along them:

| Action | What happens |
|---|---|
| Volume | The volume follows your finger |
| Screen brightness | Changes the brightness of the laptop screen, or of an external monitor that supports it |
| Change track | Slide forward for the next song, back for the previous one |
| Switch windows | Moves through your open windows like Alt+Tab; lift your finger to bring the selected window to the front |

**Corners** respond to a double tap. Corners, and edges if you like, can do these:

| Action | What happens |
|---|---|
| Mute / unmute | Turns the sound off, and on again the next time |
| Play / Pause | Pauses or resumes the music or video that is playing |
| Next / Previous track | Changes the song |
| Open app or link | Opens an app, a file or a web address you choose |

A small indicator appears at the top of the screen for each action:

![On-screen indicator](docs/osd.png)

### Default layout

| Zone | Action |
|---|---|
| Right edge | Volume |
| Left edge | Screen brightness |
| Top edge | Switch windows |
| Bottom edge | Change track |
| Top-right corner | Mute / unmute |
| Other corners | Nothing |

## Setting it up

The settings window opens when you start the app. To open it later, click the Touch Edge icon next to the clock, or run TouchEdge.exe again.

1. Click an edge or a corner on the touchpad drawing on the left.
2. Pick what it should do from the list on the right.

Changes are saved immediately. There is no "OK" button.

### Opening an app or a link

When you pick "Open app or link", Touch Edge lists every app installed on your PC, the same list as "All apps" in the Start menu.

![App picker](docs/picker-en.png)

- **An installed app:** type a few letters to filter the list, then click the app.
- **A link:** type or paste the address (for example `https://youtube.com`) and click the "Open:" row that appears at the top.
- **An app that is not in the list** (a portable app with no installer, a script, a document): click "Not listed? Browse for a file…" at the bottom and choose the file.

### Other settings

- **Sensitivity:** how much the volume or brightness changes for the same finger travel.
- **Edge width:** how far in from the rim still counts as the edge. Choose "Narrow" if actions trigger by accident, "Wide" if the edge is hard to hit.
- **Language:** Turkish or English. The app starts in the language of your Windows.
- **Gestures on:** pauses all gestures without quitting the app.
- **Start with Windows:** Touch Edge starts quietly in the background when you sign in.

Keyboard: left/right arrows change the zone, up/down arrows change the action, Esc closes the window.

Closing the window does not quit the app. To quit, right-click the icon next to the clock and choose "Quit".

## Good to know

- The mouse pointer stays still while you slide along an edge. If you move your finger inward, away from the edge, the pointer starts moving again after a few millimeters, so ordinary pointer movements that begin at an edge still work.
- Touching with two fingers, or pressing the touchpad down to click, cancels the gesture.
- Gestures may not be detected while a window that runs as administrator (Task Manager, for example) is in front. This is a Windows restriction.
- External monitor brightness needs a monitor that supports DDC/CI, with that option enabled in the monitor's own menu. Brightness is applied to the screen the mouse pointer is on.
- There is no keyboard backlight control. Windows has no common way to do it that works across laptop brands.

## Uninstalling

1. Turn off "Start with Windows" in the settings window.
2. Right-click the icon next to the clock and choose "Quit".
3. Delete TouchEdge.exe. To remove your settings too, delete the `%APPDATA%\TouchEdge` folder.

## Privacy

Touch Edge does not connect to the internet and does not collect or send any data. Touchpad data is processed in memory only to recognize the gesture. The only thing written to disk is its own settings file.

## Building from source

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). There are no other dependencies.

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o yayin
```

The result is `yayin\TouchEdge.exe`. Two checks that help during development:

```powershell
dotnet build -c Release
dotnet bin\Release\net11.0-windows10.0.19041.0\TouchEdge.dll --test   # gesture recognition logic
dotnet bin\Release\net11.0-windows10.0.19041.0\TouchEdge.dll --tani   # probes touchpad, volume and brightness access
```

The code uses Turkish names. A map of the files:

| File | Contents |
|---|---|
| `Dokunmatik.cs` | Reads raw HID data from the touchpad |
| `Hareket.cs` | Recognizes edge slides and corner taps |
| `Eylemler.cs` | Volume, brightness and media control |
| `Uygulamalar.cs` | Installed app list and app icons |
| `Gosterge.cs` | On-screen indicator |
| `Ayarlar.cs`, `Ayar.cs` | Settings window, settings file, the two languages |
| `Program.cs` | Startup, tray icon, wiring gestures to actions |

## Contributing and reporting problems

Found a bug or have an idea? Write to the [Issues](https://github.com/uekmekci/touch-edge/issues) page. If your touchpad is not recognized, the make and model of your laptop helps.

The idea was inspired by Brink, a tool for the Mac. Touch Edge is an independent Windows app written from scratch.

## More from the developer

Other apps and games by the same developer: **[uekmekci.github.io](https://uekmekci.github.io)**

## License

[MIT](LICENSE). Use it, change it and share it as you like.
