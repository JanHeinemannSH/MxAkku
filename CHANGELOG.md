# Changelog

## 1.4.0 – unreleased

- **New tray icon**: a much larger number with a slim, colour-coded level bar below.
- **Sharp at any scaling**: MxAkku now tells Windows that it handles display scaling itself.
  Before, Windows could enlarge a 16 px icon and blur it above 100 %.
- **New menu**: device and level on top, light or dark like the taskbar, round corners on Windows 11.
- **Notifications** show a mouse with the current level instead of the stock Windows symbols.
- **New program icon**: a mouse whose body is the battery.

## 1.3.0 – 2026-12-15

- **Last known level while asleep**: instead of `?`, the icon shows the last level in grey,
  and the tooltip says when it was read.
- **Fully charged notice**: one notification when charging is done.
- **Warn at** menu: low battery warning at 10, 15 (default), 20 or 30 %, saved under
  `HKCU\Software\MxAkku`. A second, urgent warning comes at 5 %.
- **All devices in the tooltip** when more than one Logitech device answers.
- The icon updates right away after a switch between light and dark taskbar or a scaling change,
  and MxAkku reads again a few seconds after wake-up from standby.

## 1.2.0 – 2026-12-14

- New **Device** menu: choose which Logitech device the tray icon shows, or keep
  "Automatic (first found)". The choice is saved by device name under `HKCU\Software\MxAkku`.
- If the chosen device is asleep or off, the icon shows `?` instead of switching to another device.
- Faster device search: all 6 receiver slots are asked at once, then MxAkku waits once
  (full scan about 3 s instead of up to 18 s).
- `--test` lists all devices found and the scan time.
- Low battery notification now says "Battery low" (it also covers keyboards).

## 1.1.0 – 2026-12-14

- Program icon for the exe (mouse with a green battery), shown in Explorer, Start menu and Task Manager.
- `tools\make-icon.ps1` generates `app.ico` from code.

## 1.0.0 – 2026-12-14

First public release.

- Battery level and charging state in the Windows tray (HID++ 2.0, features `0x1004` and `0x1000`).
- Logi Bolt, Unifying and direct Bluetooth.
- Colour-coded icon for light and dark taskbars, pixel-exact at 16/24/32 px.
- Low battery notification at 15 %.
- Start with Windows option.
- English and German UI, following the Windows display language.
