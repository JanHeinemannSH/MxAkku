# MxAkku

Kleines Windows-Programm, das den Akkustand einer Logitech-Maus im Infobereich der Taskleiste anzeigt.
Getestet mit der MX Master 3S. Andere Logitech-Mäuse mit HID++ 2.0 sollten auch gehen.

![Vorschau der Symbole](vorschau.png)

## Was die App zeigt

- Prozentzahl oben, Batterie mit 5 Balken unten.
- Farbe nach Ladestand: grün, gelb, orange, rot.
- Blau mit Blitz, wenn die Maus lädt.
- `?` in Grau, wenn die Maus nicht erreichbar ist (schläft oder ist aus).
- Hinweis bei 15 % oder weniger.
- Passt sich an helle und dunkle Taskleiste an.

Die App fragt alle 5 Minuten nach, beim Laden jede Minute.

## Verbindung

- Logi Bolt- oder Unifying-Empfänger
- Bluetooth direkt

## Bedienung

Rechtsklick auf das Symbol:

- **Jetzt aktualisieren**
- **Mit Windows starten** (Eintrag unter `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`)
- **Beenden**

Doppelklick auf das Symbol aktualisiert ebenfalls.

## Installation

`MxAkku.exe` aus den [Releases](../../releases) herunterladen und starten. Keine Installation nötig.

Die Datei ist nicht digital signiert. Windows zeigt deshalb beim ersten Start eventuell eine SmartScreen-Warnung.

## Selbst kompilieren

Braucht nur das .NET Framework 4.x, das in Windows enthalten ist:

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize /r:System.Windows.Forms.dll /r:System.Drawing.dll MxAkku.cs
```

## Startoptionen

| Option | Wirkung |
|---|---|
| `--test` | Liest den Akku einmal und schreibt das Ergebnis in `test.txt` |
| `--debug` | Wie `--test`, schreibt zusätzlich die HID++-Kommunikation in `debug.txt` |
| `--preview` | Erzeugt `vorschau.png` mit allen Symbolen |

## Hinweis

Kein offizielles Produkt von Logitech. Logitech und MX Master sind Marken der Logitech International S.A.

## Lizenz

MIT, siehe [LICENSE](LICENSE).
