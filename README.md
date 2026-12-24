<div align="center">

<img src="docs/icon.png" alt="MxAkku icon" width="96">

# MxAkku

**Your Logitech mouse battery, right in the Windows taskbar.**

[![Latest release](https://img.shields.io/github/v/release/JanHeinemannSH/MxAkku?label=download)](https://github.com/JanHeinemannSH/MxAkku/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/JanHeinemannSH/MxAkku/total)](https://github.com/JanHeinemannSH/MxAkku/releases)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![Size](https://img.shields.io/badge/size-under%20100%20KB-brightgreen)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

<img src="docs/demo.gif" alt="MxAkku tray icon: battery level drops, low battery warning, charging, then fully charged" width="760">

</div>

Ever had your MX Master die in the middle of a meeting? MxAkku puts the battery level
where you can see it: a small icon next to the clock, with a large percentage and a
colour-coded level bar. It is one exe of about 97 KB. No Logi Options+, no installer,
no background service, no internet.

> *Akku* is German for "battery".

## Features

- **Percentage at a glance**: the number fills most of the tray icon.
- **Colour-coded level bar**: green, yellow, orange, red. Blue with a lightning bolt while charging.
- **Low battery warning**: a Windows notification with the level as a picture, at 15 %. You can choose 10, 20 or 30 % instead.
  A second, urgent warning comes at 5 %.
- **Fully charged notice**: tells you when the cable can come off.
- **Last level while asleep**: the icon keeps the last known value in grey.
- **Several devices**: pick mouse or keyboard in the **Device** menu. The tooltip lists all of them.
- **Light and dark taskbar**: icon and menu follow your Windows theme and switch right away.
- **Sharp at any scaling**: drawn at the exact size your taskbar uses, for example 16, 24 or 32 px.
- **Menu with details**: right-click for device, level and time of the last reading.
- **Start with Windows**: one click in the tray menu.
- **Small and private**: one exe under 100 KB, no network access, no telemetry, no admin rights.
- **English and German**: follows your Windows display language.

<p align="center"><img src="docs/preview.png" alt="All icon states at 16, 24 and 32 px on dark and light taskbars" width="600"></p>

## Supported devices

| Connection | Status |
|---|---|
| Logi Bolt receiver | ✅ |
| Unifying receiver | ✅ |
| Bluetooth (direct) | ✅ |

Tested with the **Logitech MX Master 3S**. Other Logitech mice and keyboards that speak
HID++ 2.0 and report their battery via feature `0x1004` (Unified Battery) or `0x1000`
(Battery Status) should work too, for example MX Master 3, MX Anywhere 3 or MX Keys.
Tried another device? Please [open an issue](https://github.com/JanHeinemannSH/MxAkku/issues)
and tell me if it worked.

## Installation

1. Download `MxAkku.exe` from the [latest release](https://github.com/JanHeinemannSH/MxAkku/releases/latest).
2. Put it in a permanent folder, for example `%LOCALAPPDATA%\MxAkku`.
3. Double-click it. The icon appears in the tray (you may need to drag it out of the `^` overflow).
4. Right-click the icon and tick **Start with Windows**.

> **SmartScreen warning?** The exe is not code-signed, so Windows may show
> "Windows protected your PC". Click **More info → Run anyway**. If you prefer,
> [build it yourself](#build-from-source) in 10 seconds.

Requires Windows 10 or 11. MxAkku uses the .NET Framework 4.x that ships with Windows.

### Uninstall

1. Right-click the icon and untick **Start with Windows**.
2. Click **Exit** and delete `MxAkku.exe`.
3. Optional: delete the registry key `HKCU\Software\MxAkku`. It only holds your device and warning choice.

## Usage

| Action | Result |
|---|---|
| Hover the icon | Battery level, charging state and time of the last update. With several devices, all of them. |
| Double-click | Refresh now |
| Right-click | Menu with the current level on top, then **Refresh now**, **Device**, **Warn at**, **Start with Windows**, **Exit** |

### What the icon shows

| Icon | Meaning |
|---|---|
| Number with green, yellow, orange or red bar | Current battery level |
| Blue bar with lightning bolt | Charging |
| Grey number | The device is asleep or off. This is the last level MxAkku read. The tooltip says when. |
| Grey `?` | No level read yet. Move the mouse, the icon updates within a minute. |

MxAkku reads the battery every 5 minutes. While charging, and while the device does not
answer, it reads every minute. After standby it reads again a few seconds after wake-up.

### Several Logitech devices?

Open **Device** in the tray menu. It lists every Logitech device that answered, with its
battery level, for example `MX Master 3S (55 %)` and `MX Keys (80 %)`. Pick the one the icon
should show. The default, **Automatic (first found)**, shows the first device found.
If the chosen device is asleep, the icon stays on that device and turns grey.

### Low battery warning

Open **Warn at** in the tray menu and pick 10, 15, 20 or 30 %. The default is 15 %.
MxAkku warns once per discharge. At 5 % a second, urgent warning follows.

### Command-line options

| Option | What it does |
|---|---|
| `--test` | Reads all devices once and writes the result to `test.txt` |
| `--debug` | Like `--test`, plus the raw HID++ traffic in `debug.txt` |
| `--preview` | Renders all icon states into `preview.png` |

## How it works

MxAkku talks to the mouse directly over **HID++ 2.0**, Logitech's vendor protocol,
using only Windows' built-in `hid.dll` and `setupapi.dll`:

1. Find Logitech HID interfaces (vendor ID `0x046D`) that accept HID++ long reports.
2. Ask the device for the index of the battery feature (`0x1004`, fallback `0x1000`).
3. Read level and charging state, and the device name via feature `0x0005`.
4. Draw the icon with GDI+ and update the tray.

No driver, no Logitech software, no admin rights.

## Build from source

The C# compiler ships with Windows, so you need nothing else:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The exe lands in `bin\MxAkku.exe`.

The program icon `app.ico` is generated too:

```powershell
powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
```

To regenerate the demo GIF (needs [ffmpeg](https://ffmpeg.org/)):

```powershell
powershell -ExecutionPolicy Bypass -File tools\make-demo.ps1
```

## Troubleshooting

- **Icon shows `?` or stays grey**: wake the mouse and double-click the icon. No change? Run
  `MxAkku.exe --debug` and attach `debug.txt` to an issue.
- **Icon not visible**: open *Settings → Personalization → Taskbar → Other system tray icons*
  and switch MxAkku on.
- **Wrong device shown**: right-click the icon, open **Device** and pick the right one.
- **MxAkku no longer starts with Windows**: Windows remembers the folder of the exe. If you
  moved it, untick and tick **Start with Windows** again.
- **A device is missing in the Device menu**: it is probably asleep. Wake it up and
  click **Refresh now**.

## Contributing

Bug reports, device reports and pull requests are welcome.
Please keep it small: one file, no dependencies, and the exe stays under 100 KB.

## License

[MIT](LICENSE) © 2026 Jan Heinemann

*Not affiliated with or endorsed by Logitech. Logitech, Logi, MX Master, Logi Bolt and
Unifying are trademarks of Logitech International S.A.*
