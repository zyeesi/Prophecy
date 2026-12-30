using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Prophecy.UI;

/// <summary>
/// Takes the mouse wheel while the panels are open, and left clicks when asked to; HUD has no API for it. A WH_MOUSE_LL
/// hook on its own thread, as in the Delirium plugin. The game doesn't get what is taken here. That includes the wheel
/// with Ctrl held, which would change stash tabs.
/// </summary>
public sealed class MouseHook : IDisposable
{
    private const int WH_MOUSE_LL = 14, WM_MOUSEWHEEL = 0x20A, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_QUIT = 0x12,
        VK_SHIFT = 0x10, VK_CONTROL = 0x11, Notch = 120, HoldMs = 250;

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
    private static extern short GetAsyncKeyState(int key);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string name);

    /// <summary>Asks Windows: HUD's Input only knows keys that were registered.</summary>
    public static bool IsDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    private readonly HookProc _proc; // kept here so it isn't garbage collected while Windows has it
    private Thread _thread;
    private uint _threadId;
    private long _until, _blockUntil;
    private bool _tookPress; // only used by the hook's thread
    private int _delta, _ctrlDelta;

    /// <summary>Why the hook isn't there, or null.</summary>
    public string Error { get; private set; }

    public MouseHook() => _proc = Callback;

    /// <summary>Call every frame the panels are open. It lets go by itself soon after the last call.</summary>
    public void Hold()
    {
        if (_thread == null)
            Start();
        Volatile.Write(ref _until, Environment.TickCount64 + HoldMs);
    }

    /// <summary>Call every frame after Hold. Left clicks are blocked unless Shift is held. Ends by itself like Hold.</summary>
    public void BlockClicks(bool block) => Volatile.Write(ref _blockUntil, block ? Environment.TickCount64 + HoldMs : 0);

    public void Release()
    {
        Volatile.Write(ref _until, 0);
        BlockClicks(false);
        Interlocked.Exchange(ref _delta, 0);
        Interlocked.Exchange(ref _ctrlDelta, 0);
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

    private void Start()
    {
        using var ready = new ManualResetEventSlim();
        _thread = new Thread(() =>
        {
            _threadId = GetCurrentThreadId();
            var hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero)
                Error = $"mouse: SetWindowsHookEx failed ({Marshal.GetLastWin32Error()})";
            ready.Set();
            if (hook == IntPtr.Zero)
                return;
            while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
            UnhookWindowsHookEx(hook);
        }) { IsBackground = true, Name = "Prophecy.MouseHook" };
        _thread.Start();
        ready.Wait(2000);
    }

    private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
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
        if (_thread == null)
            return;
        PostThreadMessage(_threadId, WM_QUIT, UIntPtr.Zero, IntPtr.Zero);
        _thread.Join(1000);
        _thread = null;
    }
}
