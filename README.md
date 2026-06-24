# KeybindManagerPro

A powerful, singleton-based **global keybind manager** for WinForms applications built with [Guna UI2](https://gunaui.com/). Supports both keyboard keys and mouse buttons (Middle, XButton1, XButton2) with live binding UI integration.

---

## ✨ Features

- 🔑 **Keyboard & Mouse Support** — Bind any keyboard key or mouse side/middle button
- 🖱️ **Global Hooks** — Uses low-level Windows hooks (`WH_KEYBOARD_LL`, `WH_MOUSE_LL`), works even when the app is not in focus
- 🎛️ **Toggle Switch Integration** — Automatically toggles a `Guna2ToggleSwitch` on keybind press
- ⚡ **Callback Support** — Execute any `Action` when a keybind fires
- 🔒 **Singleton Pattern** — One instance manages all binds across the app
- 🧹 **Auto Cleanup** — Unhooks on application exit via `IDisposable`

---

## 📦 Requirements

| Requirement | Details |
|---|---|
| .NET Framework | 4.7+ (WinForms) |
| Guna UI2 | `Guna.UI2.WinForms` NuGet package |
| OS | Windows only (uses `user32.dll`, `kernel32.dll`) |

Install Guna UI2 via NuGet:
```
Install-Package Guna.UI2.WinForms
```

---

## 🚀 Quick Start

### 1. Initialize the Manager

Call `Initialize()` once — best place is your main `Form`'s constructor or `Load` event:

```csharp
private void Form1_Load(object sender, EventArgs e)
{
    KeybindManagerPro.Instance.Initialize();
}
```

---

### 2. Register a Keybind

```csharp
KeybindManagerPro.Instance.Register(
    bindButton: guna2Button1,       // The button user clicks to rebind
    id: "myAction",                 // Unique string ID
    defaultKey: Keys.F5,            // Default key (optional)
    toggle: guna2ToggleSwitch1,     // Toggle switch to flip (optional, can be null)
    callback: () => {               // Action to run (optional, can be null)
        Console.WriteLine("Keybind triggered!");
    }
);
```

---

## 📖 Full API Reference

### `KeybindManagerPro.Instance`
Returns the singleton instance of the manager.

---

### `Initialize()`
Installs the global keyboard and mouse hooks. Must be called once before using any other functionality.

```csharp
KeybindManagerPro.Instance.Initialize();
```

---

### `Register(...)`

Registers a new keybind entry linked to a `Guna2Button`.

```csharp
void Register(
    Guna2Button bindButton,
    string id,
    Keys defaultKey = Keys.None,
    Guna2ToggleSwitch toggle = null,
    Action callback = null
)
```

| Parameter | Type | Description |
|---|---|---|
| `bindButton` | `Guna2Button` | Button that triggers rebind mode when clicked |
| `id` | `string` | Unique identifier for this keybind |
| `defaultKey` | `Keys` | Default keyboard key (use `Keys.None` for no default) |
| `toggle` | `Guna2ToggleSwitch` | Optional toggle switch to flip on activation |
| `callback` | `Action` | Optional callback method to invoke on activation |

---

### `StartBinding(Guna2Button button)`

Manually starts rebind mode for the button's associated keybind. The button text changes to `"Press key..."` and the next key/mouse press is captured.

```csharp
KeybindManagerPro.Instance.StartBinding(guna2Button1);
```

> **Tip:** Press `Escape` during binding to clear the keybind (set to `None`).

---

### `BindKey` Class

Represents a bound key — either a keyboard key or a mouse button.

```csharp
public class BindKey
{
    public Keys Key { get; set; }
    public MouseButton Mouse { get; set; }
    public bool IsNone { get; }              // True if no key is bound
    public override string ToString();       // Returns key name (e.g., "F5", "XButton1")
    public static BindKey FromString(string s); // Parse from saved string
}
```

---

### `MouseButton` Enum

```csharp
public enum MouseButton
{
    None,
    XButton1,      // Side button 1 (Back)
    XButton2,      // Side button 2 (Forward)
    MiddleButton   // Scroll wheel click
}
```

---

### `Dispose()`

Unregisters all hooks. Called automatically on `Application.ApplicationExit`, but you can call it manually:

```csharp
KeybindManagerPro.Instance.Dispose();
```

---

## 💡 Usage Examples

### Example 1 — Simple Key Trigger with Callback

```csharp
KeybindManagerPro.Instance.Register(
    bindButton: btnAimKey,
    id: "aimToggle",
    defaultKey: Keys.CapsLock,
    callback: () => ToggleAim()
);
```

### Example 2 — Mouse Button with Toggle Switch

```csharp
KeybindManagerPro.Instance.Register(
    bindButton: btnFireKey,
    id: "autoFire",
    defaultKey: Keys.None,          // No default, user must bind manually
    toggle: toggleAutoFire,
    callback: () => StartAutoFire()
);
```

### Example 3 — Multiple Binds at Once

```csharp
var mgr = KeybindManagerPro.Instance;
mgr.Initialize();

mgr.Register(btnBind1, "feature1", Keys.F1, toggleFeature1, OnFeature1);
mgr.Register(btnBind2, "feature2", Keys.F2, toggleFeature2, OnFeature2);
mgr.Register(btnBind3, "feature3", Keys.F3, null, OnFeature3);
```

---

## 🔄 Rebinding Flow

```
User clicks BindButton
       │
       ▼
Button shows "Press key..."
       │
       ▼
User presses key or mouse button
       │
  ┌────┴────┐
  │ Escape? │──Yes──▶ Clears bind (set to None)
  └────┬────┘
       │ No
       ▼
Button updates with new key name
Keybind is now active
```

---

## ⚠️ Important Notes

1. **Call `Initialize()` before `Register()`** — hooks must be active first.
2. **Singleton** — do not use `new KeybindManagerPro()` directly; always use `.Instance`.
3. **UI thread safety** — callbacks run on the hook thread. If you update UI inside a callback, use `Control.Invoke()`:
   ```csharp
   callback: () => this.Invoke((Action)(() => label1.Text = "Active!"))
   ```
4. **Escape clears the bind** — pressing Escape during rebind mode sets the key to `None`.
5. **Global hooks** — the manager listens to input globally across the system, not just when your app is focused.

---

## 📁 File Structure

```
YourProject/
├── KeybindManagerPro.cs   ← Drop this file into your project
└── ...
```

No additional setup required — just drop the `.cs` file into your WinForms project.

---

## 📜 License

This project is free to use and modify for personal and commercial projects.

---

## 🙌 Credits

Built using [Guna UI2 WinForms](https://gunaui.com/) for modern UI components.
