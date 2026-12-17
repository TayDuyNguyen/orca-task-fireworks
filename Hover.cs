using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;

internal static class Hover
{
    struct XY { public int X, Y; }
    struct Bounds { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out XY point);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(XY p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Bounds rect);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);

    internal static void Watch(int parentId, int orcaId)
    {
        using (var parent = Process.GetProcessById(parentId))
        {
            int lastX = int.MinValue, lastY = int.MinValue;
            bool inside = false;
            while (!parent.WaitForExit(180))
            {
                XY p;
                if (!GetCursorPos(out p)) continue;
                IntPtr window = GetAncestor(WindowFromPoint(p), 2);
                int pid;
                GetWindowThreadProcessId(window, out pid);
                Bounds b;
                if (pid != orcaId || !GetWindowRect(window, out b) ||
                    p.Y < b.Bottom - 96 || p.Y >= b.Bottom || p.X < b.Left || p.X >= b.Right)
                {
                    // Preserve the latch while the picker owns focus.
                    if (pid == orcaId) { inside = false; lastX = int.MinValue; }
                    continue;
                }
                if (p.X == lastX && p.Y == lastY) continue;
                lastX = p.X; lastY = p.Y;
                try
                {
                    var el = AutomationElement.FromPoint(new Point(p.X, p.Y));
                    bool hit = false;
                    for (int i = 0; el != null && i < 4; i++, el = TreeWalker.ControlViewWalker.GetParent(el))
                    {
                        if (el.Current.ControlType != ControlType.Button ||
                            !(el.Current.Name.Contains("Completed chats") || el.Current.HelpText.Contains("Completed chats"))) continue;
                        hit = true;
                        if (!inside) Console.WriteLine("hover");
                        break;
                    }
                    inside = hit;
                }
                catch (ElementNotAvailableException) { inside = false; }
                catch (COMException) { inside = false; }
            }
        }
    }
}
