using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

// A short-lived, non-activating window owned by Orca. All coordinates used
// to place the window are screen pixels. Drawing uses WPF logical units.
public sealed partial class Fireworks : Window
{
    [StructLayout(LayoutKind.Sequential)]
    struct RectI { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out RectI bounds);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref RectI point);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after,
        int x, int y, int width, int height, int flags);

    const int ExStyle = -20, Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;
    const int KeepZOrder = 0x0004, KeepFocus = 0x0010;
    readonly IntPtr owner;
    readonly Stopwatch clock = new Stopwatch();
    readonly string effect;
    readonly double duration;
    readonly Random random = new Random();
    readonly List<Burst> bursts = new List<Burst>();
    IntPtr handle;
    RectI last;

    [STAThread]
    public static void Main(string[] args)
    {
        try { Console.WriteLine(Play(args.Length == 0 ? "festival" : args[0])); }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            Environment.ExitCode = 1;
        }
    }

    static string Play(string effect)
    {
        IntPtr target = IntPtr.Zero;
        foreach (Process app in Process.GetProcessesByName("Orca"))
        {
            using (app)
            {
                IntPtr candidate = app.MainWindowHandle;
                if (candidate == IntPtr.Zero || !IsWindowVisible(candidate) || IsIconic(candidate)) continue;
                target = candidate;
                if (candidate == GetForegroundWindow()) break;
            }
        }
        if (target == IntPtr.Zero) return "No visible Orca window.";
        var window = new Fireworks(target, effect);
        var frame = new DispatcherFrame();
        window.Closed += delegate { frame.Continue = false; };
        window.Show();
        window.clock.Start();
        CompositionTarget.Rendering += window.Tick;
        try { Dispatcher.PushFrame(frame); }
        finally { CompositionTarget.Rendering -= window.Tick; }
        return String.Format("Fireworks finished ({0}x{1}, {2}).", window.last.Right,
            window.last.Bottom, effect);
    }

    Fireworks(IntPtr target, string mode)
    {
        owner = target;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowActivated = false;
        ShowInTaskbar = false;
        Focusable = false;
        IsHitTestVisible = false;
        Width = Height = 1;
        new WindowInteropHelper(this).Owner = owner;

        effect = mode;
        duration = mode == "santa" || mode == "festival" ? 5.8 : mode == "gentle" ? 2.2 : 4.8;
        if (mode == "fireworks" || mode == "festival" || mode == "gentle") PrepareBursts();
        if (mode == "confetti" || mode == "meteors") PrepareParticles();
    }

    protected override void OnSourceInitialized(EventArgs args)
    {
        base.OnSourceInitialized(args);
        handle = new WindowInteropHelper(this).Handle;
        SetWindowLong(handle, ExStyle, GetWindowLong(handle, ExStyle) | Transparent | ToolWindow | NoActivate);
        FollowOwner();
    }

    bool FollowOwner()
    {
        RectI bounds;
        if (IsIconic(owner) || !IsWindowVisible(owner) || !GetClientRect(owner, out bounds)
            || !ClientToScreen(owner, ref bounds) || bounds.Right <= 0 || bounds.Bottom <= 0) return false;
        if (bounds.Left == last.Left && bounds.Top == last.Top &&
            bounds.Right == last.Right && bounds.Bottom == last.Bottom) return true;
        if (!SetWindowPos(handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Right, bounds.Bottom,
            KeepFocus | KeepZOrder)) return false;
        last = bounds;
        return true;
    }

    void Tick(object sender, EventArgs args)
    {
        if (clock.Elapsed.TotalSeconds > duration || !FollowOwner())
        {
            Close();
            return;
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double time = clock.Elapsed.TotalSeconds;
        if (effect == "meteors" || effect == "confetti") DrawParticles(dc, time);
        if (bursts.Count > 0) DrawBursts(dc, time);
        if (effect == "festival" || effect == "santa") DrawSanta(dc, time);
    }
}
