<div align="center">

<img src="docs/icon.png" alt="MxAkku icon" width="96">

# MxAkku

**Your Logitech mouse battery, right in the Windows taskbar.**

[![Latest release](https://img.shields.io/github/v/release/JanHeinemannSH/MxAkku?label=download)](https://github.com/JanHeinemannSH/MxAkku/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/JanHeinemannSH/MxAkku/total)](https://github.com/JanHeinemannSH/MxAkku/releases)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![Size](https://img.shields.io/badge/size-~80%20KB-brightgreen)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

<img src="docs/demo.gif" alt="MxAkku tray icon: battery level drops, low battery warning, then charging" width="760">

</div>

Ever had your MX Master die in the middle of a meeting? MxAkku puts the battery level
where you can actually see it: a tiny icon next to the clock, with the percentage and a
colour-coded battery. One small exe (under 80 KB). No Logi Options+, no installer, no background service,
no internet.

> *Akku* is German for "battery".

## Features

- **Percentage at a glance**: the number sits right in the tray icon.
- **Colour-coded battery**: green, yellow, orange, red.
- **Charging indicator**: blue battery with a lightning bolt.
- **Low battery warning**: a Windows notification at 15 % (or 10, 20, 30 %, your choice), and a second, urgent one at 5 %.
- **Fully charged notice**: tells you when the cable can come off.
- **Last known level while asleep**: the icon keeps the last value in grey instead of going blank.
- **Light and dark taskbar**: the icon follows your Windows theme.
- **Sharp at any scaling**: drawn pixel-exact for 16, 24 and 32 px.
- **Smart polling**: every 5 minutes, every minute while charging.
- **Start with Windows**: one click in the tray menu.
- **Several devices**: pick mouse or keyboard in the **Device** menu.
- **Tiny and private**: a single exe, no network access, no telemetry, no admin rights.
- **English and German UI**: follows your Windows display language.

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
and tell us if it worked.

## Installation

1. Download `MxAkku.exe` from the [latest release](https://github.com/JanHeinemannSH/MxAkku/releases/latest).
2. Put it in a permanent folder, for example `%LOCALAPPDATA%\MxAkku`.
3. Double-click it. The icon appears in the tray (you may need to drag it out of the `^` overflow).
4. Right-click the icon and tick **Start with Windows**.

> **SmartScreen warning?** The exe is not code-signed, so Windows may show
> "Windows protected your PC". Click **More info → Run anyway**. If you prefer,
> [build it yourself](#build-from-source) in 10 seconds.

Requires Windows 10 or 11 (uses the .NET Framework 4.x that ships with Windows).

## Usage

| Action | Result |
|---|---|
| Hover the icon | Device name, battery level, charging state, time of last update (all devices if you have several) |
| Double-click | Refresh now |
| Right-click | Menu: **Refresh now**, **Device**, **Warn at**, **Start with Windows**, **Exit** |

### Several Logitech devices?

Open **Device** in the tray menu. It lists every Logitech device that answered, with its
battery level, for example `MX Master 3S (55 %)` and `MX Keys (80 %)`. Pick the one the icon
should show. The default, **Automatic (first found)**, shows the first device found.
If the chosen device is asleep, the icon shows `?` until it wakes up.

A grey icon means the mouse did not answer. It is probably asleep or switched off. The grey
number is the last level MxAkku saw (the tooltip says when), and a grey `?` means it has not
seen one yet. Move the mouse and the icon updates within a minute. After standby MxAkku reads
again a few seconds after wake-up.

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

- **Icon shows `?`**: wake the mouse and double-click the icon. Still `?`? Run
  `MxAkku.exe --debug` and attach `debug.txt` to an issue.
- **Icon not visible**: open *Settings → Personalization → Taskbar → Other system tray icons*
  and switch MxAkku on.
- **Wrong device shown**: right-click the icon, open **Device** and pick the right one.
- **A device is missing in the Device menu**: it is probably asleep. Wake it up and
  click **Refresh now**.

## Contributing

Bug reports, device reports and pull requests are welcome.
Please keep it small: one file, no dependencies.

## License

[MIT](LICENSE) © 2026 Jan Heinemann

*Not affiliated with or endorsed by Logitech. Logitech, Logi, MX Master, Logi Bolt and
Unifying are trademarks of Logitech International S.A.*
