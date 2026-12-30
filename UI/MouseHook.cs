using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Prophecy.UI;

/// <summary>
/// Takes the mouse wheel while the panels are open, and left clicks when asked to; HUD has no API for it. A WH_MOUSE_LL
/// hook on its own thread, as in the Delirium plugin, and only while it is needed. The game doesn't get what is taken here. That includes the wheel
/// with Ctrl held, which would change stash tabs.
/// </summary>
public sealed class MouseHook : IDisposable
{
    private const int WH_MOUSE_LL = 14, WM_NULL = 0, WM_MOUSEWHEEL = 0x20A, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_QUIT = 0x12,
        VK_SHIFT = 0x10, VK_CONTROL = 0x11, Notch = 120, HoldMs = 250, JoinMs = 1000;
    private const int IdleMs = 2000, CheckMs = 250, LongestPressMs = 5000, LostMs = 1000, RetryMs = 5000;

    [StructLayout(LayoutKind.Sequential)]
    private struct HookData
    {
        public int X, Y;
        public uint MouseData, Flags, Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Msg
    {
        public IntPtr Hwnd;
        public uint Message;
        public UIntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public int X, Y;
    }

    private readonly record struct Point(int X, int Y);

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    private static extern int GetMessage(out Msg msg, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint thread, uint msg, UIntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    private static extern UIntPtr SetTimer(IntPtr hwnd, UIntPtr id, uint ms, IntPtr proc);
    [DllImport("user32.dll")]
    private static extern bool KillTimer(IntPtr hwnd, UIntPtr id);
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point at);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string name);

    /// <summary>Asks Windows: HUD's Input only knows keys that were registered.</summary>
    public static bool IsDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    private readonly HookProc _proc; // kept here so it isn't garbage collected while Windows has it
    private readonly object _lock = new(); // for the four after it
    private Thread _thread;
    private bool _hooked;
    private long _keepUntil, _retryAt;
    private uint _threadId;
    private long _until, _blockUntil, _lastSeen;
    private Point _cursor;
    private bool _tookPress; // only used by the hook's thread
    private int _delta, _ctrlDelta;

    /// <summary>Why the hook isn't there, or null.</summary>
    public string Error { get; private set; }

    public MouseHook() => _proc = Callback;

    /// <summary>
    /// Call every frame the hook may be needed soon. It takes nothing yet. Without calls the hook removes itself after a
    /// moment, also when the plugin is switched off.
    /// </summary>
    public void Keep()
    {
        lock (_lock)
        {
            var now = Environment.TickCount64;
            _keepUntil = now + IdleMs;
            if (_hooked && IsLost(now))
                Stop();
            if (!_hooked && now >= _retryAt)
                Start(now);
        }
    }

    /// <summary>Call when the hook isn't needed any more. It goes as soon as a blocked press is released.</summary>
    public void Unhook()
    {
        lock (_lock)
        {
            if (!_hooked)
                return;
            Release();
            _keepUntil = Math.Min(_keepUntil, Environment.TickCount64);
            PostThreadMessage(_threadId, WM_NULL, UIntPtr.Zero, IntPtr.Zero); // so that it looks now
        }
    }

    /// <summary>Call every frame after Keep while the wheel is needed. It lets go by itself soon after the last call.</summary>
    public void HoldWheel() => Volatile.Write(ref _until, Environment.TickCount64 + HoldMs);

    public void ReleaseWheel()
    {
        Volatile.Write(ref _until, 0);
        Interlocked.Exchange(ref _delta, 0);
        Interlocked.Exchange(ref _ctrlDelta, 0);
    }

    /// <summary>Call every frame after Keep. Left clicks are blocked unless Shift is held. Ends by itself like HoldWheel.</summary>
    public void BlockClicks(bool block) => Volatile.Write(ref _blockUntil, block ? Environment.TickCount64 + HoldMs : 0);

    public void Release()
    {
        ReleaseWheel();
        BlockClicks(false);
    }

    /// <summary>Whole notches since the last call, without and with Ctrl. Down is positive, the way a list moves.</summary>
    public (int Plain, int Ctrl) Take()
    {
        return (Whole(ref _delta), Whole(ref _ctrlDelta));

        static int Whole(ref int delta)
        {
            var notches = Volatile.Read(ref delta) / Notch; // a smooth wheel sends parts of a notch
            if (notches != 0)
                Interlocked.Add(ref delta, -notches * Notch);
            return -notches;
        }
    }

    /// <summary>
    /// Windows removes a hook that answers too slowly, and doesn't say so. The cursor then moves without the hook seeing it.
    /// </summary>
    private bool IsLost(long now)
    {
        if (!GetCursorPos(out var at) || at == _cursor)
            return false;
        _cursor = at;
        return now - Volatile.Read(ref _lastSeen) > LostMs;
    }

    private void Start(long now)
    {
        _thread?.Join(JoinMs); // the last one may still be on its way out
        var ready = new ManualResetEventSlim();
        _tookPress = false;
        Volatile.Write(ref _lastSeen, now);
        _thread = new Thread(() => Run(ready)) { IsBackground = true, Name = "Prophecy.MouseHook" };
        _hooked = true;
        _thread.Start();
        ready.Wait(JoinMs);
        if (Error == null)
            return;
        _hooked = false;
        _retryAt = now + RetryMs;
    }

    private void Run(ManualResetEventSlim ready)
    {
        _threadId = GetCurrentThreadId();
        var hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        Error = hook == IntPtr.Zero ? $"mouse: SetWindowsHookEx failed ({Marshal.GetLastWin32Error()})" : null;
        var timer = hook == IntPtr.Zero ? UIntPtr.Zero : SetTimer(IntPtr.Zero, UIntPtr.Zero, CheckMs, IntPtr.Zero);
        ready.Set();
        if (hook == IntPtr.Zero)
            return;
        while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0 && !IsDone()) { }
        KillTimer(IntPtr.Zero, timer);
        UnhookWindowsHookEx(hook);
    }

    /// <summary>Nobody needs the hook any more. Asked by the hook's thread, now and then.</summary>
    private bool IsDone()
    {
        if (!Monitor.TryEnter(_lock)) // Stop holds it while it waits for this thread
            return false;
        try
        {
            var now = Environment.TickCount64;
            if (now < _keepUntil || _tookPress && now < _keepUntil + LongestPressMs)
                return false;
            _hooked = false;
            return true;
        }
        finally
        {
            Monitor.Exit(_lock);
        }
    }

    private void Stop()
    {
        if (_hooked)
            PostThreadMessage(_threadId, WM_QUIT, UIntPtr.Zero, IntPtr.Zero);
        _thread?.Join(JoinMs);
        _thread = null;
        _hooked = false;
    }

    private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        Volatile.Write(ref _lastSeen, Environment.TickCount64);
        if (code >= 0 && (int)wParam == WM_MOUSEWHEEL && Environment.TickCount64 < Volatile.Read(ref _until))
        {
            var data = Marshal.PtrToStructure<HookData>(lParam);
            Interlocked.Add(ref IsDown(VK_CONTROL) ? ref _ctrlDelta : ref _delta, (short)(data.MouseData >> 16));
            return 1;
        }

        if (code >= 0 && TakesClick((int)wParam, IsDown(VK_SHIFT)))
            return 1;
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    /// <summary>
    /// A press and its release are blocked together. The game would otherwise see a release without a press, or a button
    /// that stays down.
    /// </summary>
    internal bool TakesClick(int message, bool shift)
    {
        if (message == WM_LBUTTONDOWN)
            return _tookPress = !shift && Environment.TickCount64 < Volatile.Read(ref _blockUntil);
        if (message != WM_LBUTTONUP || !_tookPress)
            return false;
        _tookPress = false;
        return true;
    }

    /// <summary>The thread has to be gone before HUD unloads the plugin: Windows would call into nothing.</summary>
    public void Dispose()
    {
        Release();
        lock (_lock)
            Stop();
    }
}
