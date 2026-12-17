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
public sealed partial class Fireworks
{
    [StructLayout(LayoutKind.Sequential)]
    struct RectI { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out RectI bounds);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref RectI point);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after,
        int x, int y, int width, int height, int flags);

    const int Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;
    const int KeepZOrder = 0x0004, KeepFocus = 0x0010;
    readonly IntPtr owner;
    readonly Stopwatch clock = new Stopwatch();
    readonly string effect;
    readonly double duration;
    readonly Random random = new Random();
    readonly List<Burst> bursts = new List<Burst>();
    readonly DrawingVisual visual = new DrawingVisual();
    readonly DispatcherFrame frame = new DispatcherFrame();
    IntPtr handle;
    double ActualWidth, ActualHeight;
    RectI last;

    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--hover")
        {
            Hover.Watch(int.Parse(args[1]), int.Parse(args[2]));
            return;
        }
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
        window.Run();
        return String.Format("Fireworks finished ({0}x{1}, {2}).", window.last.Right,
            window.last.Bottom, effect);
    }

    Fireworks(IntPtr target, string mode)
    {
        owner = target;
        effect = mode;
        duration = mode == "santa" || mode == "festival" ? 5.8 : mode == "gentle" ? 2.2 : 4.8;
        if (mode == "fireworks" || mode == "festival" || mode == "gentle") PrepareBursts();
        if (mode == "confetti" || mode == "meteors") PrepareParticles();
    }

    void Run()
    {
        const int Popup = unchecked((int)0x80000000);
        const int ShowWithoutActivation = 4;
        var options = new HwndSourceParameters("Task Fireworks", 1, 1) {
            ParentWindow = owner,
            WindowStyle = Popup,
            ExtendedWindowStyle = Transparent | ToolWindow | NoActivate,
            UsesPerPixelOpacity = true
        };
        using (var source = new HwndSource(options))
        {
            handle = source.Handle;
            // Use a single software surface for the short-lived transparent overlay.
            source.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
            source.RootVisual = visual;
            source.Disposed += delegate { frame.Continue = false; };
            if (!FollowOwner()) return;
            ShowWindow(handle, ShowWithoutActivation);
            clock.Start();
            // Use one dispatcher timer. Draw from elapsed time, so a busy
            // renderer skips missed frames instead of queuing them.
            var timer = new DispatcherTimer(DispatcherPriority.Render);
            timer.Interval = TimeSpan.FromMilliseconds(15);
            timer.Tick += Tick;
            timer.Start();
            try { Dispatcher.PushFrame(frame); }
            finally { timer.Stop(); }
        }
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
        var transform = PresentationSource.FromVisual(visual).CompositionTarget.TransformFromDevice;
        ActualWidth = bounds.Right * transform.M11;
        ActualHeight = bounds.Bottom * transform.M22;
        last = bounds;
        return true;
    }

    void Tick(object sender, EventArgs args)
    {
        if (clock.Elapsed.TotalSeconds > duration || !FollowOwner())
        {
            frame.Continue = false;
            return;
        }
        using (DrawingContext dc = visual.RenderOpen()) Draw(dc);
    }

    void Draw(DrawingContext dc)
    {
        double time = clock.Elapsed.TotalSeconds;
        if (effect == "meteors" || effect == "confetti") DrawParticles(dc, time);
        if (bursts.Count > 0) DrawBursts(dc, time);
        if (effect == "festival" || effect == "santa") DrawSanta(dc, time);
    }
}
