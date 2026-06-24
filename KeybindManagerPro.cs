using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Guna.UI2.WinForms;

public class KeybindManagerPro : IDisposable
{
    // ─── Singleton ───────────────────────────────────────────────────────────────
    private static KeybindManagerPro _instance;
    public static KeybindManagerPro Instance
    {
        get
        {
            if (_instance == null)
                _instance = new KeybindManagerPro();
            return _instance;
        }
    }

    // ─── P/Invoke (Keyboard) ─────────────────────────────────────────────────────
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern IntPtr GetModuleHandle(string lpModuleName);

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL    = 14;
    private const int WM_KEYDOWN     = 0x0100;
    private const int WM_XBUTTONDOWN = 0x020B;
    private const int WM_MBUTTONDOWN = 0x0207;

    // ─── Bind Key (Keyboard OR Mouse) ────────────────────────────────────────────
    public enum MouseButton { None, XButton1, XButton2, MiddleButton }

    public class BindKey
    {
        public Keys Key { get; set; }
        public MouseButton Mouse { get; set; }

        public static readonly BindKey None = new BindKey { Key = Keys.None, Mouse = MouseButton.None };

        public bool IsNone { get { return Key == Keys.None && Mouse == MouseButton.None; } }

        public override string ToString()
        {
            if (Mouse != MouseButton.None) return Mouse.ToString();
            if (Key != Keys.None) return Key.ToString();
            return "None";
        }

        public static BindKey FromString(string s)
        {
            if (string.IsNullOrEmpty(s) || s == "None")
                return None;

            MouseButton mb;
            if (Enum.TryParse<MouseButton>(s, out mb) && mb != MouseButton.None)
                return new BindKey { Key = Keys.None, Mouse = mb };

            Keys k;
            if (Enum.TryParse<Keys>(s, out k))
                return new BindKey { Key = k, Mouse = MouseButton.None };

            return None;
        }
    }

    // ─── Internal Entry ──────────────────────────────────────────────────────────
    private class KeybindEntry
    {
        public string Id { get; }
        public Guna2Button BindButton { get; }
        public BindKey BoundKey { get; set; }
        public Guna2ToggleSwitch Toggle { get; }
        public Action Callback { get; }

        public KeybindEntry(string id, Guna2Button btn, BindKey defaultKey, Guna2ToggleSwitch toggle, Action callback)
        {
            Id = id;
            BindButton = btn;
            BoundKey = defaultKey;
            Toggle = toggle;
            Callback = callback;
        }
    }

    // ─── State ───────────────────────────────────────────────────────────────────
    private readonly List<KeybindEntry> _entries = new List<KeybindEntry>();
    private KeybindEntry _waitingEntry = null;
    private IntPtr _keyHookId   = IntPtr.Zero;
    private IntPtr _mouseHookId = IntPtr.Zero;
    private LowLevelKeyboardProc _keyProc;
    private LowLevelMouseProc    _mouseProc;
    private bool _initialized = false;

    // ─── Initialize ──────────────────────────────────────────────────────────────
    public void Initialize()
    {
        if (_initialized) return;
        _keyProc   = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;

        using (Process curProcess = Process.GetCurrentProcess())
        using (ProcessModule curModule = curProcess.MainModule)
        {
            IntPtr mod = GetModuleHandle(curModule.ModuleName);
            _keyHookId   = SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc,   mod, 0);
            _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL,    _mouseProc, mod, 0);
        }

        Application.ApplicationExit += Application_ApplicationExit;
        _initialized = true;
    }

    private void Application_ApplicationExit(object sender, EventArgs e) { Dispose(); }

    // ─── Register (Keys overload) ─────────────────────────────────────────────────
    public void Register(
        Guna2Button bindButton,
        string id,
        Keys defaultKey = Keys.None,
        Guna2ToggleSwitch toggle = null,
        Action callback = null)
    {
        var bk = new BindKey { Key = defaultKey, Mouse = MouseButton.None };
        RegisterInternal(bindButton, id, bk, toggle, callback);
    }

    // ─── Register Internal ────────────────────────────────────────────────────────
    private void RegisterInternal(Guna2Button bindButton, string id, BindKey defaultKey, Guna2ToggleSwitch toggle, Action callback)
    {
        var entry = new KeybindEntry(id, bindButton, defaultKey, toggle, callback);
        _entries.Add(entry);

        var captured = entry;
        bindButton.Click += (s, e) => StartBinding(captured);

        RefreshButtonText(entry);
    }

    // ─── Start Binding ────────────────────────────────────────────────────────────
    public void StartBinding(Guna2Button button)
    {
        var entry = _entries.Find(e => e.BindButton == button);
        if (entry != null) StartBinding(entry);
    }

    private void StartBinding(KeybindEntry entry)
    {
        if (_waitingEntry != null)
            RefreshButtonText(_waitingEntry);

        _waitingEntry = entry;
        entry.BindButton.Text = "Press key...";
    }

    // ─── Keyboard Hook ────────────────────────────────────────────────────────────
    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
        {
            var key = (Keys)Marshal.ReadInt32(lParam);

            if (_waitingEntry != null)
            {
                if (key == Keys.Escape)
                    _waitingEntry.BoundKey = BindKey.None;
                else
                    _waitingEntry.BoundKey = new BindKey { Key = key, Mouse = MouseButton.None };

                RefreshButtonText(_waitingEntry);
                _waitingEntry = null;
            }
            else
            {
                foreach (var entry in _entries)
                {
                    if (!entry.BoundKey.IsNone && entry.BoundKey.Key == key && entry.BoundKey.Mouse == MouseButton.None)
                        TriggerEntry(entry);
                }
            }
        }
        return CallNextHookEx(_keyHookId, nCode, wParam, lParam);
    }

    // ─── Mouse Hook ───────────────────────────────────────────────────────────────
    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public System.Drawing.Point pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
            MouseButton pressedButton = MouseButton.None;

            if (wParam == (IntPtr)WM_MBUTTONDOWN)
            {
                pressedButton = MouseButton.MiddleButton;
            }
            else if (wParam == (IntPtr)WM_XBUTTONDOWN)
            {
                int xButton = (int)(hookStruct.mouseData >> 16);
                if (xButton == 1) pressedButton = MouseButton.XButton1;
                else if (xButton == 2) pressedButton = MouseButton.XButton2;
            }

            if (pressedButton != MouseButton.None)
            {
                if (_waitingEntry != null)
                {
                    _waitingEntry.BoundKey = new BindKey { Key = Keys.None, Mouse = pressedButton };
                    RefreshButtonText(_waitingEntry);
                    _waitingEntry = null;
                }
                else
                {
                    foreach (var entry in _entries)
                    {
                        if (!entry.BoundKey.IsNone && entry.BoundKey.Mouse == pressedButton)
                            TriggerEntry(entry);
                    }
                }
            }
        }
        return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
    }

    // ─── Trigger ──────────────────────────────────────────────────────────────────
    private void TriggerEntry(KeybindEntry entry)
    {
        if (entry.Toggle != null)
            entry.Toggle.Checked = !entry.Toggle.Checked;

        if (entry.Callback != null)
            entry.Callback();
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────────
    private void RefreshButtonText(KeybindEntry entry)
    {
        entry.BindButton.Text = entry.BoundKey.IsNone ? "None" : entry.BoundKey.ToString();
    }

    // ─── Dispose ──────────────────────────────────────────────────────────────────
    public void Dispose()
    {
        if (_keyHookId != IntPtr.Zero)   { UnhookWindowsHookEx(_keyHookId);   _keyHookId = IntPtr.Zero; }
        if (_mouseHookId != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHookId); _mouseHookId = IntPtr.Zero; }
    }
}
