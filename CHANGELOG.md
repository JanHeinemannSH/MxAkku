# Changelog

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
