// MxAkku - shows the battery level of a Logitech mouse (HID++ 2.0) in the Windows system tray.
// Build: csc /target:winexe /optimize /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:app.ico /win32manifest:app.manifest MxAkku.cs
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("MxAkku")]
[assembly: System.Reflection.AssemblyDescription("Logitech mouse battery level in the Windows system tray")]
[assembly: System.Reflection.AssemblyProduct("MxAkku")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 Jan Heinemann, MIT License")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]

// UI text: German on a German Windows, English everywhere else.
static class L
{
    static readonly bool De = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
    public static string T(string en, string de) { return De ? de : en; }
}

static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    public struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID; public ushort ProductID; public ushort VersionNumber; }

    [StructLayout(LayoutKind.Sequential)]
    public struct HIDP_CAPS
    {
        public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
            NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
            NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct OVERLAPPED { public IntPtr Internal, InternalHigh; public int Offset, OffsetHigh; public IntPtr hEvent; }

    [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] public static extern bool HidD_GetAttributes(IntPtr h, ref HIDD_ATTRIBUTES a);
    [DllImport("hid.dll")] public static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr p);
    [DllImport("hid.dll")] public static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] public static extern int HidP_GetCaps(IntPtr p, out HIDP_CAPS c);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr w, int flags);
    [DllImport("setupapi.dll")] public static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref SP_DEVICE_INTERFACE_DATA data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int req, IntPtr info);
    [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr CreateFile(string n, uint acc, uint share, IntPtr sec, uint disp, uint flags, IntPtr t);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool ReadFile(IntPtr h, IntPtr buf, int n, IntPtr read, IntPtr ov);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool WriteFile(IntPtr h, IntPtr buf, int n, IntPtr written, IntPtr ov);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GetOverlappedResult(IntPtr h, IntPtr ov, out int n, bool wait);
    [DllImport("kernel32.dll")] public static extern bool CancelIoEx(IntPtr h, IntPtr ov);
    [DllImport("kernel32.dll")] public static extern IntPtr CreateEvent(IntPtr a, bool manual, bool init, string name);
    [DllImport("kernel32.dll")] public static extern bool ResetEvent(IntPtr h);
    [DllImport("kernel32.dll")] public static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h); // Windows 10 1607 and later
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct NOTIFYICONDATA
    {
        public int cbSize; public IntPtr hWnd; public int uID, uFlags, uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern bool Shell_NotifyIcon(int msg, ref NOTIFYICONDATA data);

    public static readonly IntPtr INVALID = new IntPtr(-1);
}

// An open HID++ channel (long reports, 20 bytes, report ID 0x11).
class HidppChannel : IDisposable
{
    readonly IntPtr h, ev, ov, buf;
    const int LEN = 20;
    public static StringBuilder Log;

    public HidppChannel(string path)
    {
        h = Native.CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
        if (h == Native.INVALID) throw new Exception("Cannot open device");
        ev = Native.CreateEvent(IntPtr.Zero, true, false, null);
        ov = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.OVERLAPPED)));
        buf = Marshal.AllocHGlobal(64);
    }

    void PrepOv()
    {
        Native.ResetEvent(ev);
        var o = new Native.OVERLAPPED { hEvent = ev };
        Marshal.StructureToPtr(o, ov, false);
    }

    bool Finish(uint timeout, out int n)
    {
        n = 0;
        if (Native.WaitForSingleObject(ev, timeout) != 0)
        {
            Native.CancelIoEx(h, ov);
            Native.GetOverlappedResult(h, ov, out n, true);
            return false;
        }
        return Native.GetOverlappedResult(h, ov, out n, false);
    }

    void Write(byte[] data)
    {
        Marshal.Copy(data, 0, buf, LEN);
        PrepOv();
        int n;
        if (!Native.WriteFile(h, buf, LEN, IntPtr.Zero, ov) && Marshal.GetLastWin32Error() != 997) throw new Exception("Write failed");
        if (!Finish(1000, out n)) throw new Exception("Write timed out");
    }

    byte[] Read(int timeoutMs)
    {
        PrepOv();
        int n;
        if (!Native.ReadFile(h, buf, LEN, IntPtr.Zero, ov) && Marshal.GetLastWin32Error() != 997) return null;
        if (!Finish((uint)Math.Max(1, timeoutMs), out n) || n < LEN) return null;
        var r = new byte[LEN];
        Marshal.Copy(buf, r, 0, LEN);
        return r;
    }

    static int swCounter;

    // Sends an HID++ 2.0 request and returns the 16 parameter bytes of the reply (or null).
    // Every request gets its own software ID (1..15), so late replies to earlier
    // requests are recognised and dropped.
    public byte[] Request(byte dev, byte feat, byte func, byte[] args, int timeoutMs = 1500)
    {
        byte SW = (byte)(swCounter++ % 15 + 1);
        var req = new byte[LEN];
        req[0] = 0x11; req[1] = dev; req[2] = feat; req[3] = (byte)((func << 4) | SW);
        if (args != null) Array.Copy(args, 0, req, 4, Math.Min(args.Length, 16));
        Write(req);
        if (Log != null) Log.AppendLine("-> " + BitConverter.ToString(req, 0, 8));
        var end = Environment.TickCount + timeoutMs;
        while (true)
        {
            int left = end - Environment.TickCount;
            if (left <= 0) return null;
            var r = Read(left);
            if (r == null) { if (Log != null) Log.AppendLine("   (no reply)"); return null; }
            if (Log != null) Log.AppendLine("<- " + BitConverter.ToString(r, 0, 10));
            if (r[0] != 0x11 || r[1] != dev) continue;
            if (r[2] == 0xFF && r[3] == feat && r[4] == req[3]) return null; // HID++ error
            if (r[2] == feat && r[3] == req[3])
            {
                var p = new byte[16];
                Array.Copy(r, 4, p, 0, 16);
                return p;
            }
        }
    }

    // Asks several receiver slots at once whether a device is there and returns the slots
    // that answered. Sending all requests first and then waiting once keeps the search short:
    // empty slots never answer on Windows (the receiver's error reply arrives on another HID
    // collection), and a sleepy device can take well over half a second to reply.
    public List<byte> Ping(byte[] devs, int timeoutMs)
    {
        var expect = new Dictionary<byte, byte>();
        foreach (var dev in devs)
        {
            byte sw = (byte)(swCounter++ % 15 + 1);
            var req = new byte[LEN];
            req[0] = 0x11; req[1] = dev; req[2] = 0x00; req[3] = sw;   // root feature, getFeature(0x1004)
            req[4] = 0x10; req[5] = 0x04;
            try { Write(req); } catch { continue; }
            if (Log != null) Log.AppendLine("-> " + BitConverter.ToString(req, 0, 8) + " (ping)");
            expect[dev] = sw;
        }
        var alive = new List<byte>();
        var end = Environment.TickCount + timeoutMs;
        while (expect.Count > 0)
        {
            int left = end - Environment.TickCount;
            if (left <= 0) break;
            var r = Read(left);
            if (r == null) break;
            if (Log != null) Log.AppendLine("<- " + BitConverter.ToString(r, 0, 10));
            byte sw;
            if (r[0] != 0x11 || !expect.TryGetValue(r[1], out sw)) continue;
            bool reply = r[2] == 0x00 && r[3] == sw;                     // normal answer
            bool error = r[2] == 0xFF && r[3] == 0x00 && r[4] == sw;     // HID++ error: device is there too
            if (reply || error) { alive.Add(r[1]); expect.Remove(r[1]); }
        }
        return alive;
    }

    public void Dispose()
    {
        Native.CloseHandle(h); Native.CloseHandle(ev);
        Marshal.FreeHGlobal(ov); Marshal.FreeHGlobal(buf);
    }
}

class BatteryInfo
{
    public string Key;      // HID path + device index, identifies the connection
    public string Name;
    public int Percent;     // -1 = unknown
    public bool Charging;
    public bool Full;
}

static class Logi
{
    class Candidate { public string Path; public bool Bluetooth; }

    static List<Candidate> FindChannels()
    {
        var list = new List<Candidate>();
        Guid g; Native.HidD_GetHidGuid(out g);
        IntPtr set = Native.SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (set == Native.INVALID) return list;
        try
        {
            for (int i = 0; ; i++)
            {
                var d = new Native.SP_DEVICE_INTERFACE_DATA();
                d.cbSize = Marshal.SizeOf(d);
                if (!Native.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) break;
                int req;
                Native.SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
                IntPtr det = Marshal.AllocHGlobal(req);
                try
                {
                    Marshal.WriteInt32(det, IntPtr.Size == 8 ? 8 : 6);
                    if (!Native.SetupDiGetDeviceInterfaceDetail(set, ref d, det, req, out req, IntPtr.Zero)) continue;
                    string path = Marshal.PtrToStringUni(det + 4);
                    if (path.IndexOf("046d", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    IntPtr h = Native.CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (h == Native.INVALID) continue;
                    try
                    {
                        var a = new Native.HIDD_ATTRIBUTES(); a.Size = Marshal.SizeOf(a);
                        if (!Native.HidD_GetAttributes(h, ref a) || a.VendorID != 0x046D) continue;
                        IntPtr pp;
                        if (!Native.HidD_GetPreparsedData(h, out pp)) continue;
                        Native.HIDP_CAPS c;
                        Native.HidP_GetCaps(pp, out c);
                        Native.HidD_FreePreparsedData(pp);
                        // Receiver (Bolt/Unifying): 0xFF00/0x0002, direct Bluetooth: 0xFF43/0x0202
                        if (c.UsagePage == 0xFF00 && c.Usage == 0x0002) list.Add(new Candidate { Path = path });
                        else if (c.UsagePage == 0xFF43 && c.Usage == 0x0202) list.Add(new Candidate { Path = path, Bluetooth = true });
                    }
                    finally { Native.CloseHandle(h); }
                }
                finally { Marshal.FreeHGlobal(det); }
            }
        }
        finally { Native.SetupDiDestroyDeviceInfoList(set); }
        return list;
    }

    // Caches the feature indexes per device. They never change.
    static readonly Dictionary<string, byte> featureCache = new Dictionary<string, byte>();
    static string currentKey;

    // Returns the feature index, or 0 if the device does not support the feature.
    // Throws TimeoutException if the device does not reply.
    static byte FeatureIndex(HidppChannel ch, byte dev, ushort feature)
    {
        string key = currentKey + "#" + feature;
        byte fi;
        if (featureCache.TryGetValue(key, out fi)) return fi;
        var args = new byte[] { (byte)(feature >> 8), (byte)feature };
        var r = ch.Request(dev, 0x00, 0, args);
        if (r == null) r = ch.Request(dev, 0x00, 0, args);
        if (r == null) throw new TimeoutException();
        featureCache[key] = r[0];
        return r[0];
    }

    static string DeviceName(HidppChannel ch, byte dev)
    {
        byte fi = FeatureIndex(ch, dev, 0x0005);
        if (fi == 0) return null;
        var r = ch.Request(dev, fi, 0, null);
        if (r == null) return null;
        int len = r[0];
        var sb = new StringBuilder();
        while (sb.Length < len)
        {
            var p = ch.Request(dev, fi, 1, new byte[] { (byte)sb.Length });
            if (p == null) break;
            for (int i = 0; i < 16 && sb.Length < len; i++) if (p[i] != 0) sb.Append((char)p[i]); else { len = sb.Length; break; }
        }
        return sb.Length > 0 ? sb.ToString() : null;
    }

    static BatteryInfo ReadBattery(HidppChannel ch, byte dev)
    {
        // Feature 0x1004 "Unified Battery" (MX Master 3/3S and others)
        byte fi = FeatureIndex(ch, dev, 0x1004);
        if (fi != 0)
        {
            var r = ch.Request(dev, fi, 1, null);
            if (r != null)
            {
                int pct = r[0];
                if (pct == 0) // device only reports levels
                    pct = (r[1] & 8) != 0 ? 100 : (r[1] & 4) != 0 ? 60 : (r[1] & 2) != 0 ? 20 : (r[1] & 1) != 0 ? 5 : -1;
                return new BatteryInfo { Percent = pct, Charging = r[2] == 1 || r[2] == 2, Full = r[2] == 3 };
            }
            return null; // device has 0x1004 but did not reply: do not guess
        }
        // Feature 0x1000 "Battery Status" (older devices)
        fi = FeatureIndex(ch, dev, 0x1000);
        if (fi != 0)
        {
            var r = ch.Request(dev, fi, 0, null);
            if (r != null)
                return new BatteryInfo { Percent = r[0] == 0 ? -1 : r[0], Charging = r[2] >= 1 && r[2] <= 2, Full = r[2] == 3 };
        }
        return null;
    }

    // Reads every reachable Logitech device with a battery.
    // Devices that are asleep or switched off do not appear in the list.
    public static List<BatteryInfo> QueryAll()
    {
        var list = new List<BatteryInfo>();
        foreach (var c in FindChannels())
        {
            IEnumerable<byte> devs;
            if (c.Bluetooth) devs = new byte[] { 0xFF };
            else
            {
                // Receiver: first find out which of the 6 slots have a device that answers
                try { using (var ch = new HidppChannel(c.Path)) devs = ch.Ping(new byte[] { 1, 2, 3, 4, 5, 6 }, 2000); }
                catch { continue; }
            }
            foreach (var dev in devs)
            {
                var b = TryDevice(c.Path, dev);
                if (b != null) list.Add(b);
            }
        }
        // Two devices with the same name: number them so the menu can tell them apart
        var seen = new Dictionary<string, int>();
        foreach (var b in list)
        {
            int n;
            seen[b.Name] = n = (seen.TryGetValue(b.Name, out n) ? n : 0) + 1;
            if (n > 1) b.Name += " (" + n + ")";
        }
        return list;
    }

    static readonly Dictionary<string, string> names = new Dictionary<string, string>();

    static BatteryInfo TryDevice(string path, byte dev)
    {
        string key = path + "#" + dev;
        try
        {
            using (var ch = new HidppChannel(path))
            {
                currentKey = key;
                var b = ReadBattery(ch, dev);
                if (b == null) return null;
                string n;
                if (!names.TryGetValue(key, out n))
                {
                    try { n = DeviceName(ch, dev); } catch (TimeoutException) { n = null; }
                    if (n != null) names[key] = n; else n = L.T("Logitech device", "Logitech-Gerät");
                }
                b.Name = n;
                b.Key = key;
                return b;
            }
        }
        catch { return null; }
    }
}

class TrayApp : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "MxAkku";
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    const string SettingsKey = @"Software\MxAkku", DeviceValue = "Device", WarnValue = "WarnAt";
    static readonly int[] WarnLevels = { 10, 15, 20, 30 };
    const int CriticalAt = 5;
    readonly ToolStripMenuItem autostart, deviceMenu, warnMenu;
    readonly SynchronizationContext ui;
    readonly HeaderItem header = new HeaderItem();
    readonly MenuRenderer renderer = new MenuRenderer();
    IntPtr iconHandle = IntPtr.Zero, balloonIcon = IntPtr.Zero;
    int busy;
    bool warned, warnedCritical, chargeSeen;
    int warnAt = LoadWarnAt();
    BatteryInfo lastGood;                // last device shown with a known level
    DateTime lastGoodTime;
    string selected = LoadSelection();   // device name chosen in the menu, null = first found
    List<BatteryInfo> devices = new List<BatteryInfo>();

    public TrayApp()
    {
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        var menu = new ContextMenuStrip { Renderer = renderer };
        menu.Items.Add(header);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Refresh now", "Jetzt aktualisieren"), null, (s, e) => Refresh());
        deviceMenu = new ToolStripMenuItem(L.T("Device", "Gerät"));
        menu.Items.Add(deviceMenu);
        BuildDeviceMenu();
        warnMenu = new ToolStripMenuItem(WarnText());
        foreach (int lvl in WarnLevels)
        {
            int v = lvl;
            warnMenu.DropDownItems.Add(new ToolStripMenuItem(v + " %", null, (s, e) => SetWarnAt(v)) { Checked = v == warnAt });
        }
        menu.Items.Add(warnMenu);
        autostart = new ToolStripMenuItem(L.T("Start with Windows", "Mit Windows starten"), null, (s, e) => ToggleAutostart()) { Checked = IsAutostart() };
        menu.Items.Add(autostart);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Exit", "Beenden"), null, (s, e) => ExitThread());
        Pad(menu.Items);
        Pad(warnMenu.DropDownItems);
        foreach (var m in new ToolStripDropDown[] { menu, deviceMenu.DropDown, warnMenu.DropDown })
        {
            m.ImageScalingSize = new Size(Dpi.Scale(16), Dpi.Scale(16));
            m.HandleCreated += (s, e) => renderer.RoundCorners((Control)s);
            if (m.IsHandleCreated) renderer.RoundCorners(m); // the main menu already has its window here
        }
        menu.Opening += (s, e) => renderer.Light = IconPainter.LightTaskbar();
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (s, e) => Refresh();
        header.Set("MxAkku", -1, false, false, L.T("Reading …", "Wird gelesen …"));
        SetIcon(-1, false, L.T("MX battery: reading …", "MX Akku: wird gelesen …"));
        tray.Visible = true;

        timer.Interval = 5 * 60 * 1000;
        timer.Tick += (s, e) => Refresh();
        timer.Start();
        SystemEvents.PowerModeChanged += OnPowerMode;
        SystemEvents.UserPreferenceChanged += OnRedraw;
        SystemEvents.DisplaySettingsChanged += OnRedraw;
        Refresh();
    }

    // After standby: read again a few seconds after wake-up, when the receiver is back.
    void OnPowerMode(object s, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) ui.Post(_ => timer.Interval = 5000, null);
    }

    // Light/dark theme or display scaling changed: redraw the icon right away.
    void OnRedraw(object s, EventArgs e)
    {
        ui.Post(_ => SetIcon(lastPercent, lastCharging, tray.Text, lastStale), null);
    }

    void Refresh()
    {
        if (Interlocked.Exchange(ref busy, 1) == 1) return;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            List<BatteryInfo> found = null;
            try { found = Logi.QueryAll(); } catch { }
            ui.Post(__ =>
            {
                devices = found ?? new List<BatteryInfo>();
                BuildDeviceMenu();
                Show(Pick());
                busy = 0;
            }, null);
        });
    }

    // The device to show: the one chosen in the menu, otherwise the first one found.
    BatteryInfo Pick()
    {
        if (selected == null) return devices.Count > 0 ? devices[0] : null;
        return devices.Find(d => d.Name == selected);
    }

    void BuildDeviceMenu()
    {
        var items = deviceMenu.DropDownItems;
        items.Clear();
        var auto = new ToolStripMenuItem(L.T("Automatic (first found)", "Automatisch (erstes gefundenes)"), null, (s, e) => Select(null));
        auto.Checked = selected == null;
        items.Add(auto);
        items.Add(new ToolStripSeparator());
        foreach (var d in devices)
        {
            string name = d.Name;
            string pct = d.Percent < 0 ? "?" : d.Percent + " %";
            var item = new ToolStripMenuItem(name + " (" + pct + ")", null, (s, e) => Select(name));
            item.Checked = name == selected;
            items.Add(item);
        }
        // The chosen device is asleep or off: keep it in the list so the choice stays visible
        if (selected != null && devices.Find(d => d.Name == selected) == null)
            items.Add(new ToolStripMenuItem(selected + L.T(" (not reachable)", " (nicht erreichbar)"), null, (s, e) => Select(selected)) { Checked = true });
        if (devices.Count == 0 && selected == null)
            items.Add(new ToolStripMenuItem(L.T("No device found", "Kein Gerät gefunden")) { Enabled = false });
        Pad(items);
    }

    // Taller rows, as in the Windows 11 menus
    static void Pad(ToolStripItemCollection items)
    {
        foreach (ToolStripItem it in items)
            if (it is ToolStripMenuItem && !(it is HeaderItem)) it.Padding = new Padding(it.Padding.Left, Dpi.Scale(3), it.Padding.Right, Dpi.Scale(3));
    }

    string WarnText() { return L.T("Warn at ", "Warnen bei ") + warnAt + " %"; }

    void Select(string name)
    {
        if (name != selected) { warned = warnedCritical = chargeSeen = false; lastGood = null; }
        selected = name;
        SaveSetting(DeviceValue, name);
        BuildDeviceMenu();
        Show(Pick());
        Refresh();
    }

    static string LoadSelection()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(SettingsKey)) return k == null ? null : k.GetValue(DeviceValue) as string; }
        catch { return null; }
    }

    // Saves a choice from the menu, null removes it. If that fails, the choice still applies until exit, so say so.
    void SaveSetting(string valueName, object value)
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(SettingsKey))
                if (value == null) k.DeleteValue(valueName, false); else k.SetValue(valueName, value);
        }
        catch
        {
            tray.ShowBalloonTip(5000, L.T("Setting not saved", "Einstellung nicht gespeichert"),
                L.T("Windows refused to save it. Your choice only applies until MxAkku exits.",
                    "Windows hat das Speichern verweigert. Die Auswahl gilt nur, bis MxAkku beendet wird."), ToolTipIcon.Warning);
        }
    }

    static int LoadWarnAt()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(SettingsKey))
            {
                object v = k == null ? null : k.GetValue(WarnValue);
                if (v is int && Array.IndexOf(WarnLevels, (int)v) >= 0) return (int)v;
            }
        }
        catch { }
        return 15;
    }

    void SetWarnAt(int v)
    {
        warnAt = v;
        warned = false;
        warnMenu.Text = WarnText();
        foreach (ToolStripMenuItem it in warnMenu.DropDownItems) it.Checked = it.Text == v + " %";
        SaveSetting(WarnValue, v); // an int is stored as DWORD
        Refresh();
    }

    // All devices on one line, the shown one first, e.g. "MX Master 3S 55 % · MX Keys 80 %"
    string AllDevices(BatteryInfo shown)
    {
        var parts = new List<string>();
        if (shown != null) parts.Add(Short(shown));
        foreach (var d in devices) if (d != shown) parts.Add(Short(d));
        return string.Join(" \u00B7 ", parts.ToArray());
    }

    static string Short(BatteryInfo d)
    {
        return d.Name + " " + (d.Percent < 0 ? "?" : d.Percent + " %") + (d.Charging ? " \u26A1" : "");
    }

    // Tooltips hold 63 characters: drop the second line first if it does not fit.
    static string Tip(string line1, string line2)
    {
        string t = line1 + "\n" + line2;
        return t.Length <= 63 ? t : line1;
    }

    void Show(BatteryInfo b)
    {
        if (b == null || b.Percent < 0)
        {
            string who = b != null ? b.Name : selected;
            timer.Interval = 60 * 1000; // try again soon
            // Asleep: keep showing the last known level in grey
            if (lastGood != null && (who == null || who == lastGood.Name))
            {
                header.Set(lastGood.Name, lastGood.Percent, false, true,
                    L.T("Asleep or off, last read at ", "Schläft oder aus, zuletzt um ") + lastGoodTime.ToString("HH:mm"));
                SetIcon(lastGood.Percent, false, Tip(lastGood.Name + L.T(": last " + lastGood.Percent + " % at ", ": zuletzt " + lastGood.Percent + " % um ") + lastGoodTime.ToString("HH:mm"),
                    L.T("Asleep or off?", "Schläft oder aus?")), true);
                return;
            }
            header.Set(who ?? L.T("No device found", "Kein Gerät gefunden"), -1, false, false, L.T("Asleep or off?", "Schläft oder aus?"));
            SetIcon(-1, false, who != null
                ? who + L.T(": not reachable (asleep or off?)", ": nicht erreichbar (schläft oder aus?)")
                : L.T("MX battery: no device found (asleep or off?)", "MX Akku: kein Gerät gefunden (schläft oder aus?)"));
            return;
        }
        lastGood = b;
        lastGoodTime = DateTime.Now;
        timer.Interval = (b.Charging ? 1 : 5) * 60 * 1000; // every minute while charging
        int p = b.Percent;
        string state = b.Charging ? L.T(" (charging)", " (lädt)") : b.Full ? L.T(" (full)", " (voll)") : "";
        string updated = L.T("Updated: ", "Stand: ") + DateTime.Now.ToString("HH:mm");
        header.Set(b.Name, p, b.Charging, false, updated + state);
        SetIcon(p, b.Charging, devices.Count > 1 ? Tip(AllDevices(b), updated) : Tip(b.Name + ": " + p + " %" + state, updated));

        if (p <= CriticalAt && !b.Charging && !warnedCritical)
        {
            Notify(p, L.T("Battery almost empty", "Akku gleich leer"),
                b.Name + L.T(": only " + p + " % left. Charge now.", ": nur noch " + p + " %. Jetzt laden."), ToolTipIcon.Error);
            warnedCritical = warned = true;
        }
        else if (p <= warnAt && !b.Charging && !warned)
        {
            Notify(p, L.T("Battery low", "Akku fast leer"),
                b.Name + L.T(": " + p + " % left. Please charge soon.", ": noch " + p + " %. Bitte bald laden."), ToolTipIcon.Warning);
            warned = true;
        }
        if (p > warnAt + 5 || b.Charging) warned = false;
        if (p > CriticalAt + 5 || b.Charging) warnedCritical = false;

        // Charging finished: say once that the cable can come off
        if (b.Charging) chargeSeen = true;
        else if (b.Full && chargeSeen)
        {
            Notify(p, L.T("Fully charged", "Voll geladen"),
                b.Name + L.T(": 100 %. You can unplug the cable.", ": 100 %. Das Kabel kann ab."), ToolTipIcon.Info);
            chargeSeen = false;
        }
        else if (!b.Full) chargeSeen = false;
    }

    // Windows notification with the battery level as picture. NotifyIcon can only show the stock
    // symbols, so this talks to the shell directly and falls back to NotifyIcon if that fails.
    void Notify(int percent, string title, string text, ToolTipIcon fallback)
    {
        try
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var window = (NativeWindow)typeof(NotifyIcon).GetField("window", F).GetValue(tray);
            IntPtr hNew;
            using (var bmp = MousePicture.Draw(SystemInformation.IconSize.Width, percent)) hNew = bmp.GetHicon();
            if (balloonIcon != IntPtr.Zero) Native.DestroyIcon(balloonIcon);
            balloonIcon = hNew;
            var d = new Native.NOTIFYICONDATA
            {
                cbSize = Marshal.SizeOf(typeof(Native.NOTIFYICONDATA)),
                hWnd = window.Handle,
                uID = (int)typeof(NotifyIcon).GetField("id", F).GetValue(tray),
                uFlags = 0x10,                 // NIF_INFO
                szTip = "", szInfo = text, szInfoTitle = title,
                dwInfoFlags = 0x4 | 0x20,      // NIIF_USER | NIIF_LARGE_ICON
                hBalloonIcon = hNew
            };
            if (Native.Shell_NotifyIcon(1, ref d)) return; // NIM_MODIFY
        }
        catch { }
        tray.ShowBalloonTip(5000, title, text, fallback);
    }

    int lastPercent = -1; bool lastCharging, lastStale;

    void SetIcon(int percent, bool charging, string tip, bool stale = false)
    {
        lastPercent = percent; lastCharging = charging; lastStale = stale;
        int size = Dpi.TrayIconSize();
        using (var bmp = IconPainter.Draw(size, percent, charging, IconPainter.LightTaskbar(), stale))
        {
            IntPtr hNew = bmp.GetHicon();
            var old = tray.Icon;
            tray.Icon = Icon.FromHandle(hNew);
            if (old != null) old.Dispose();
            if (iconHandle != IntPtr.Zero) Native.DestroyIcon(iconHandle);
            iconHandle = hNew;
        }
        tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
    }

    static bool IsAutostart()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null;
    }

    void ToggleAutostart()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (IsAutostart()) k.DeleteValue(RunName, false);
            else k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
        }
        autostart.Checked = IsAutostart();
    }

    protected override void ExitThreadCore()
    {
        timer.Stop();
        SystemEvents.PowerModeChanged -= OnPowerMode;
        SystemEvents.UserPreferenceChanged -= OnRedraw;
        SystemEvents.DisplaySettingsChanged -= OnRedraw;
        tray.Visible = false;
        tray.Dispose();
        if (iconHandle != IntPtr.Zero) Native.DestroyIcon(iconHandle);
        if (balloonIcon != IntPtr.Zero) Native.DestroyIcon(balloonIcon);
        base.ExitThreadCore();
    }
}

// Display scaling. The app is system DPI aware (app.manifest), the taskbar can still have its own scaling.
static class Dpi
{
    static readonly float Factor = SystemInformation.SmallIconSize.Width / 16f;
    public static int Scale(int px) { return (int)Math.Round(px * Factor); }

    public static int TrayIconSize()
    {
        try
        {
            IntPtr bar = Native.FindWindow("Shell_TrayWnd", null);
            int dpi = bar == IntPtr.Zero ? 0 : Native.GetDpiForWindow(bar);
            if (dpi >= 96) return (int)Math.Round(16 * dpi / 96f);
        }
        catch { } // Windows 10 before 1607
        return SystemInformation.SmallIconSize.Width;
    }
}

static class Shapes
{
    public static GraphicsPath Rounded(float x, float y, float w, float h, float rad)
    {
        var p = new GraphicsPath();
        float d = Math.Min(rad * 2, Math.Min(w, h));
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void Fill(Graphics g, Color c, float x, float y, float w, float h, float rad)
    {
        using (var br = new SolidBrush(c))
        using (var path = Rounded(x, y, w, h, rad)) g.FillPath(br, path);
    }

    // Level bar with round ends. The filled part never gets shorter than its height.
    public static void Bar(Graphics g, int x, int y, int w, int h, int percent, Color c, Color track)
    {
        Fill(g, track, x, y, w, h, h / 2f);
        if (percent >= 0) Fill(g, c, x, y, Math.Max(h, (int)Math.Round(w * Math.Min(percent, 100) / 100f)), h, h / 2f);
    }
}

// Draws the tray icon: a large number with a slim level bar below.
static class IconPainter
{
    public static bool LightTaskbar()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object v = k == null ? null : k.GetValue("SystemUsesLightTheme");
                return v is int && (int)v == 1;
            }
        }
        catch { return false; }
    }

    // Brighter colours on dark, darker ones on light backgrounds. p < 0 = unknown or stale: grey
    public static Color LevelColor(int p, bool charging, bool light)
    {
        if (p < 0) return light ? Color.FromArgb(122, 122, 122) : Color.FromArgb(154, 154, 154);
        if (charging) return light ? Color.FromArgb(10, 120, 212) : Color.FromArgb(76, 180, 255);
        if (p >= 60) return light ? Color.FromArgb(31, 157, 63) : Color.FromArgb(91, 209, 91);
        if (p >= 40) return light ? Color.FromArgb(217, 154, 0) : Color.FromArgb(255, 200, 46);
        if (p >= 20) return light ? Color.FromArgb(224, 108, 0) : Color.FromArgb(255, 146, 46);
        return light ? Color.FromArgb(217, 44, 44) : Color.FromArgb(255, 80, 80);
    }

    public static Color TrackColor(bool light) { return light ? Color.FromArgb(189, 189, 189) : Color.FromArgb(85, 85, 85); }

    // stale = last known level of a device that is asleep: drawn in grey
    public static Bitmap Draw(int size, int percent, bool charging, bool light, bool stale = false)
    {
        var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        float k = size / 16f;
        bool bolt = charging && percent >= 0;
        Color textCol = stale ? (light ? Color.FromArgb(110, 110, 110) : Color.FromArgb(160, 160, 160))
                      : light ? Color.FromArgb(20, 20, 20) : Color.White;

        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // Level bar (bottom), whole pixels high; a bit higher while charging to hold the bolt
            int barH = (int)Math.Round((bolt ? 4 : 3) * k), barY = size - barH;
            Shapes.Bar(g, 0, barY, size, barH, percent, LevelColor(stale ? -1 : percent, charging, light), TrackColor(light));

            // Number (top): fills the free area and may get up to 22 % narrower to stay tall
            string t = percent < 0 ? "?" : percent.ToString();
            float areaH = barY - Math.Max(1, (int)Math.Round((bolt ? 1.6f : 1.3f) * k));
            using (var ff = new FontFamily("Segoe UI"))
            using (var path = new GraphicsPath())
            {
                path.AddString(t, ff, (int)FontStyle.Bold, 100f, PointF.Empty, StringFormat.GenericTypographic);
                RectangleF r = path.GetBounds();
                float sx = Math.Min(areaH / r.Height, size / r.Width);
                float sy = Math.Min(areaH / r.Height, sx / 0.78f);
                using (var m = new Matrix())
                {
                    m.Translate((size - r.Width * sx) / 2f, (areaH - r.Height * sy) / 2f);
                    m.Scale(sx, sy);
                    m.Translate(-r.X, -r.Y);
                    path.Transform(m);
                }
                using (var br = new SolidBrush(textCol)) g.FillPath(br, path);
            }

            // Lightning bolt while charging, centred on the bar. The gap around it is really
            // transparent, so it fits any taskbar colour.
            if (bolt)
            {
                float h = 4.8f * k, w = h * 0.66f, cx = size / 2f, cy = size - 2.4f * k;
                var pts = new PointF[] {
                    new PointF(cx + w * 0.15f, cy - h / 2), new PointF(cx - w * 0.5f, cy + h * 0.08f),
                    new PointF(cx - w * 0.02f, cy + h * 0.08f), new PointF(cx - w * 0.15f, cy + h / 2),
                    new PointF(cx + w * 0.5f, cy - h * 0.08f), new PointF(cx + w * 0.02f, cy - h * 0.08f) };
                g.CompositingMode = CompositingMode.SourceCopy;
                using (var pen = new Pen(Color.Transparent, 1.5f * k) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pts);
                g.CompositingMode = CompositingMode.SourceOver;
                using (var br = new SolidBrush(textCol)) g.FillPolygon(br, pts);
            }
        }
        return bmp;
    }
}

// Draws a mouse whose body fills up like a battery: program icon and notifications.
static class MousePicture
{
    public static Bitmap Draw(int size, int percent)
    {
        var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        float k = size / 64f;
        bool low = percent <= 30; // 30 is the highest warning level
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Body(g, 11 * k, 1 * k, 42 * k, 62 * k, 21 * k, Color.FromArgb(247, 249, 251), Color.FromArgb(185, 193, 203));
            Body(g, 15 * k, 5 * k, 34 * k, 54 * k, 17 * k, Color.FromArgb(58, 64, 73), Color.FromArgb(28, 32, 38));

            // Level, clipped by a straight cut through the inner shape
            float top = 8 * k + 48 * k * (1 - Math.Max(0, Math.Min(percent, 100)) / 100f);
            g.SetClip(new RectangleF(0, top, size, size - top));
            Body(g, 18 * k, 8 * k, 28 * k, 48 * k, 14 * k,
                low ? Color.FromArgb(255, 122, 107) : Color.FromArgb(139, 227, 106),
                low ? Color.FromArgb(226, 52, 43) : Color.FromArgb(47, 174, 74));
            g.ResetClip();

            // Scroll wheel
            Shapes.Fill(g, Color.FromArgb(28, 32, 38), 27 * k, 12 * k, 10 * k, 19 * k, 5 * k);
            Shapes.Fill(g, Color.White, 29.5f * k, 14.5f * k, 5 * k, 14 * k, 2.5f * k);
        }
        return bmp;
    }

    static void Body(Graphics g, float x, float y, float w, float h, float rad, Color from, Color to)
    {
        // The brush is a little larger than the shape: gradients wrap around at their border
        using (var br = new LinearGradientBrush(new RectangleF(x - 1, y - 1, w + 2, h + 2), from, to, 90f))
        using (var path = Shapes.Rounded(x, y, w, h, rad)) g.FillPath(br, path);
    }
}

// First menu row: device name, level, bar and time of the last reading. Not clickable.
class HeaderItem : ToolStripMenuItem
{
    string name = "", sub = "";
    int percent = -1;
    bool charging, stale;

    public HeaderItem() { Enabled = false; }

    string PercentText { get { return percent < 0 ? "?" : percent + " %"; } }

    public void Set(string name, int percent, bool charging, bool stale, string sub)
    {
        this.name = name; this.percent = percent; this.charging = charging; this.stale = stale; this.sub = sub;
        // The text is never drawn. It reserves the width and is what screen readers read.
        string line = name + "        " + PercentText;
        Text = line.Length >= sub.Length ? line : sub;
        AccessibleName = name + " " + PercentText + ", " + sub;
        Invalidate();
    }

    public override Size GetPreferredSize(Size constrainingSize)
    {
        return new Size(base.GetPreferredSize(constrainingSize).Width, 2 * Font.Height + Dpi.Scale(28));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        bool light = IconPainter.LightTaskbar();
        Color text = light ? Color.FromArgb(20, 20, 20) : Color.White;
        Color dim = light ? Color.FromArgb(90, 90, 90) : Color.FromArgb(190, 190, 190);
        int pad = Dpi.Scale(12), w = Width - 2 * pad, y = Dpi.Scale(7);
        // P without EndEllipsis: measuring with it returns the width of the shortened text
        const TextFormatFlags P = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine, F = P | TextFormatFlags.EndEllipsis;
        using (var bold = new Font(Font, FontStyle.Bold))
        {
            int pw = TextRenderer.MeasureText(g, PercentText, bold, Size.Empty, P).Width;
            TextRenderer.DrawText(g, name, bold, new Rectangle(pad, y, w - pw - Dpi.Scale(8), bold.Height), text, F);
            TextRenderer.DrawText(g, PercentText, bold, new Rectangle(pad + w - pw, y, pw, bold.Height), stale ? dim : text, P);
        }
        y += Font.Height + Dpi.Scale(5);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        Shapes.Bar(g, pad, y, w, Dpi.Scale(4), percent, IconPainter.LevelColor(stale ? -1 : percent, charging, light), IconPainter.TrackColor(light));
        g.PixelOffsetMode = PixelOffsetMode.Default;
        g.SmoothingMode = SmoothingMode.Default;
        y += Dpi.Scale(9);
        TextRenderer.DrawText(g, sub, Font, new Rectangle(pad, y, w, Font.Height), dim, F);
    }
}

// Menu in the style of Windows 11: follows the light or dark taskbar, round corners where Windows has them.
class MenuRenderer : ToolStripProfessionalRenderer
{
    public bool Light;
    bool rounded;

    Color Back { get { return Light ? Color.FromArgb(249, 249, 249) : Color.FromArgb(44, 44, 44); } }
    Color Line { get { return Light ? Color.FromArgb(220, 220, 220) : Color.FromArgb(69, 69, 69); } }
    Color Hover { get { return Light ? Color.FromArgb(236, 236, 236) : Color.FromArgb(61, 61, 61); } }

    Color TextColor(ToolStripItem it)
    {
        if (!it.Enabled) return Light ? Color.FromArgb(130, 130, 130) : Color.FromArgb(150, 150, 150);
        return Light ? Color.FromArgb(20, 20, 20) : Color.White;
    }

    // Windows 11 only. Windows 10 rejects the call and the menu keeps its square border.
    public void RoundCorners(Control menu)
    {
        int round = 2; // DWMWCP_ROUND
        try { rounded = Native.DwmSetWindowAttribute(menu.Handle, 33, ref round, 4) == 0; } // DWMWA_WINDOW_CORNER_PREFERENCE
        catch { }
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using (var br = new SolidBrush(Back)) e.Graphics.FillRectangle(br, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (rounded) return; // Windows draws the border along the round corners
        using (var pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Enabled || !(e.Item.Selected || e.Item.Pressed)) return;
        int m = Dpi.Scale(4);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Shapes.Fill(e.Graphics, Hover, m, 1, e.Item.Width - 2 * m, e.Item.Height - 2, m);
        e.Graphics.SmoothingMode = SmoothingMode.Default;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // Not base.OnRenderItemText: it switches to system colours for selected and disabled rows
        var r = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, r, TextColor(e.Item), e.TextFormat | TextFormatFlags.VerticalCenter);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        float s = Dpi.Scale(4), cx = e.ArrowRectangle.X + e.ArrowRectangle.Width / 2f, cy = e.Item.Height / 2f;
        Stroke(e.Graphics, TextColor(e.Item), new PointF(cx - s / 2, cy - s), new PointF(cx + s / 2, cy), new PointF(cx - s / 2, cy + s));
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        float s = Dpi.Scale(4), cx = e.ImageRectangle.X + e.ImageRectangle.Width / 2f, cy = e.Item.Height / 2f;
        Stroke(e.Graphics, TextColor(e.Item), new PointF(cx - s, cy), new PointF(cx - s * 0.25f, cy + s * 0.75f), new PointF(cx + s * 1.25f, cy - s * 0.8f));
    }

    static void Stroke(Graphics g, Color c, params PointF[] pts)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(c, 1.2f * Dpi.Scale(10) / 10f)) g.DrawLines(pen, pts);
        g.SmoothingMode = SmoothingMode.Default;
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using (var pen = new Pen(Line)) e.Graphics.DrawLine(pen, 0, e.Item.Height / 2, e.Item.Width, e.Item.Height / 2);
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--preview")
        {
            // Preview sheet of all states at 16/24/32 px, 4x zoom, dark and light taskbar
            int[] ps = { 100, 75, 50, 25, 5, 60, -1 };
            int[] sizes = { 16, 24, 32 };
            const int Z = 4, cell = 32 * Z + 12;
            using (var sheet = new Bitmap(ps.Length * cell, 2 * sizes.Length * cell))
            using (var g = Graphics.FromImage(sheet))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                for (int li = 0; li < 2; li++)
                    for (int si = 0; si < sizes.Length; si++)
                        for (int pi = 0; pi < ps.Length; pi++)
                        {
                            int x = pi * cell, y = (li * sizes.Length + si) * cell;
                            using (var bg = new SolidBrush(li == 0 ? Color.FromArgb(32, 32, 32) : Color.FromArgb(238, 238, 238)))
                                g.FillRectangle(bg, x, y, cell, cell);
                            using (var b = IconPainter.Draw(sizes[si], ps[pi], pi == 5, li == 1))
                                g.DrawImage(b, x + 6, y + 6, sizes[si] * Z, sizes[si] * Z);
                        }
                sheet.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview.png"));
            }
            return;
        }
        if (args.Length > 0 && (args[0] == "--test" || args[0] == "--debug"))
        {
            if (args[0] == "--debug") HidppChannel.Log = new StringBuilder();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var all = Logi.QueryAll();
            if (HidppChannel.Log != null)
                System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "debug.txt"), HidppChannel.Log.ToString());
            var msg = new StringBuilder();
            if (all.Count == 0) msg.AppendLine("No device found.");
            foreach (var b in all)
                msg.AppendLine(b.Name + ": " + b.Percent + " %, charging=" + b.Charging + ", full=" + b.Full);
            msg.AppendLine("Scan took " + watch.ElapsedMilliseconds + " ms.");
            System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test.txt"), msg.ToString());
            return;
        }
        bool created;
        using (new Mutex(true, "MxAkku_SingleInstance", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.Run(new TrayApp());
        }
    }
}
