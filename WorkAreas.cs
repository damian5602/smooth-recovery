using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Smooth;

// SPI_SETWORKAREA targets the monitor containing the rectangle. Never persist it in the user profile.
sealed class WorkAreas : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    readonly record struct Rect(int Left, int Top, int Right, int Bottom);
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public int Size; public Rect Bounds, Work; public uint Flags; }
    delegate bool Visit(nint hwnd, nint unused);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit, nint unused);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] static extern nint MonitorFromWindow(nint hwnd, int fallback);
    [DllImport("user32.dll")] static extern nint GetPropW(nint hwnd, [MarshalAs(UnmanagedType.LPWStr)] string key);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(nint monitor, ref Info info);
    [DllImport("user32.dll")] static extern bool SystemParametersInfoW(uint action, uint param, ref Rect rect, uint flags);
    readonly Dictionary<nint, (Rect bounds, Rect original, Rect set)> saved = new();

    static Rect Reserve(Rect bounds, Rect original, int strip)
    {
        if (strip is < -512 or > 512 || strip == 0) return original;
        var area = strip < 0 ? original with { Top = Math.Max(original.Top, bounds.Top - strip) }
                             : original with { Bottom = Math.Min(original.Bottom, bounds.Bottom - strip) };
        return area.Bottom - area.Top < 160 ? original : area;
    }

    internal void Refresh(bool restore = false)
    {
        var requests = new Dictionary<nint, int>();
        if (!restore && FindWindow("Progman", null) == 0 && GetWindowThreadProcessId(FindWindow("SmoothShell", "Smooth"), out uint owner) != 0)
            EnumWindows((hwnd, _) =>
            {
                if (GetWindowThreadProcessId(hwnd, out var pid) == 0 || pid != owner) return true;
                var strip = GetPropW(hwnd, "Smooth.WorkArea.1");
                if (strip != 0 && MonitorFromWindow(hwnd, 0) is var m && m != 0) requests[m] = (int)strip;
                return true;
            }, 0);
        foreach (var m in saved.Keys.Union(requests.Keys).ToArray())
        {
            Info info = new() { Size = Marshal.SizeOf<Info>() };
            if (!GetMonitorInfoW(m, ref info)) { saved.Remove(m); continue; }
            var original = info.Work;
            if (saved.TryGetValue(m, out var prev))
            {
                if (prev.bounds == info.Bounds && info.Work == prev.set) original = prev.original;
                else saved.Remove(m);
            }
            var target = Reserve(info.Bounds, original, requests.GetValueOrDefault(m));
            if (target != info.Work && !SystemParametersInfoW(47, 0, ref target, 2)) continue;
            if (target == original) saved.Remove(m);
            else saved[m] = (info.Bounds, original, target);
        }
    }

    public void Dispose() => Refresh(true);

    internal static void Test()
    {
        Rect b = new(-1920, -180, 0, 900);
        Check(Reserve(b, b, -60).Top == -120 && Reserve(b, b, 72).Bottom == 828);
        var smaller = b with { Bottom = 700 };
        Check(Reserve(b, smaller, 70) == smaller && Reserve(b, b, int.MinValue) == b && Reserve(b, b, 0) == b);
    }
}
