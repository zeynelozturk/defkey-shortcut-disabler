using System.ComponentModel;
using System.Runtime.InteropServices;

namespace DefkeyKeyboardShortcutDisabler;

// The hook and its state belong to the WinForms message-loop thread.
internal sealed class KeyboardBlocker : IDisposable
{
    private static readonly Keys[] ModifierKeys =
    [
        Keys.LControlKey, Keys.RControlKey, Keys.LMenu, Keys.RMenu,
        Keys.LShiftKey, Keys.RShiftKey, Keys.LWin, Keys.RWin
    ];

    private readonly HashSet<Keys> _heldModifiers = [];
    private readonly HashSet<PhysicalKey> _heldKeys = [];
    private readonly HashSet<PhysicalKey> _blockedKeys = [];
    private readonly HookProcedure _procedure;
    private nint _hook;

    public KeyboardBlocker() => _procedure = OnKeyboardEvent;

    public Shortcut? SelectedShortcut { get; private set; }

    public bool IsPaused { get; set; }

    public void Block(Shortcut shortcut)
    {
        if (_hook == 0)
        {
            _heldModifiers.Clear();
            foreach (Keys key in ModifierKeys)
            {
                if (GetAsyncKeyState((int)key) < 0)
                    _heldModifiers.Add(key);
            }

            const int lowLevelKeyboardHook = 13;
            _hook = SetWindowsHookEx(lowLevelKeyboardHook, _procedure, GetModuleHandle(null), 0);
            if (_hook == 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        SelectedShortcut = shortcut;
        IsPaused = false;
    }

    public void Restore()
    {
        SelectedShortcut = null;
        IsPaused = false;
    }

    public void Dispose()
    {
        if (_hook != 0)
        {
            UnhookWindowsHookEx(_hook);
            _hook = 0;
        }
    }

    private nint OnKeyboardEvent(int code, nuint message, nint data)
    {
        const nuint keyDown = 0x0100;
        const nuint keyUp = 0x0101;
        const nuint systemKeyDown = 0x0104;
        const nuint systemKeyUp = 0x0105;
        const uint extendedKey = 0x01;

        if (code == 0 && message is keyDown or keyUp or systemKeyDown or systemKeyUp)
        {
            var input = Marshal.PtrToStructure<KeyboardInput>(data);
            var key = (Keys)input.VirtualKey;
            var isDown = message is keyDown or systemKeyDown;

            if (GetModifier(key) != ShortcutModifiers.None)
            {
                if (isDown)
                    _heldModifiers.Add(key);
                else
                    _heldModifiers.Remove(key);
            }
            else
            {
                var physicalKey = new PhysicalKey(key, input.ScanCode, (input.Flags & extendedKey) != 0);
                if (isDown)
                {
                    bool firstPress = _heldKeys.Add(physicalKey);
                    if (firstPress && !IsPaused && SelectedShortcut is { } shortcut &&
                        key == shortcut.Key && ActiveModifiers() == shortcut.Modifiers)
                    {
                        _blockedKeys.Add(physicalKey);
                    }

                    if (_blockedKeys.Contains(physicalKey))
                        return 1;
                }
                else
                {
                    _heldKeys.Remove(physicalKey);
                    // Swallow the matching release even after pause or a shortcut change.
                    if (_blockedKeys.Remove(physicalKey))
                        return 1;
                }
            }
        }

        return CallNextHookEx(0, code, message, data);
    }

    private ShortcutModifiers ActiveModifiers()
    {
        var modifiers = ShortcutModifiers.None;
        foreach (Keys key in _heldModifiers)
            modifiers |= GetModifier(key);
        return modifiers;
    }

    private static ShortcutModifiers GetModifier(Keys key) => key switch
    {
        Keys.LControlKey or Keys.RControlKey => ShortcutModifiers.Control,
        Keys.LMenu or Keys.RMenu => ShortcutModifiers.Alt,
        Keys.LShiftKey or Keys.RShiftKey => ShortcutModifiers.Shift,
        Keys.LWin or Keys.RWin => ShortcutModifiers.Windows,
        _ => ShortcutModifiers.None
    };

    private readonly record struct PhysicalKey(Keys Key, uint ScanCode, bool IsExtended);

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public uint VirtualKey;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint HookProcedure(int code, nuint message, nint data);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int id, HookProcedure procedure, nint module, uint threadId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nuint message, nint data);

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);
}
