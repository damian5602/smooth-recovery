using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Smooth;

class Program
{
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);

    [STAThread]
    static int Main(string[] args) => Guard(args, () =>
    {
        if (args is ["--self-test"])
        {
            Check(!Session.Ours(null) && !Session.Ours("explorer.exe"));
            Check(Session.Ours("\"" + Path.Combine(Install, "SmoothRecovery.exe") + "\""));
            return;
        }
        if (args is ["--restore"])
        {
            if (EventWaitHandle.TryOpenExisting(Session.ExitName, out var restore)) { restore.Set(); return; }
            if (Session.Ours(Session.Current)) { Session.Restore(); Explorer(); }
            return;
        }
        if (args.Length != 0 || !Session.Installed || !Session.Ours(Session.Current) || FindWindow("Progman", null) != 0) return;
        using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, Session.ExitName, out bool first);
        if (!first) return;
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Session.ActiveName);
        bool signingOut = false;
        try
        {
            if (Elevated) throw new InvalidOperationException("Cannot start an elevated shell.");
            using var source = new HwndSource(new HwndSourceParameters("Smooth recovery") { ParentWindow = -3 });
            if (!RegisterHotKey(source.Handle, 1, 0x4003, 0x7A)) throw new InvalidOperationException("Ctrl+Alt+F11 unavailable.");
            source.AddHook((nint h, int msg, nint id, nint p, ref bool handled) =>
            {
                if (msg == 0x312) stop.Set();
                return 0;
            });
            using var host = Launch(Module("Shell"), "--session");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.SessionEnding += (_, _) => signingOut = true;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            var clock = Stopwatch.StartNew();
            timer.Tick += (_, _) =>
            {
                if (stop.WaitOne(0) || host.HasExited || (!ready.WaitOne(0) && clock.Elapsed.TotalSeconds > 25))
                    app.Shutdown();
            };
            timer.Start();
            app.Run();
        }
        finally
        {
            stop.Set();
            if (!signingOut)
            {
                try { Session.Restore(); }
                finally
                {
                    if (BarReady && File.Exists(Bar) && FindWindow("Progman", null) == 0)
                    {
                        try { Launch(Bar, "--quit").WaitForExit(3500); } catch (System.ComponentModel.Win32Exception) { }
                    }
                    Explorer();
                }
            }
        }
    });

    static void Explorer()
    {
        if (FindWindow("Progman", null) == 0)
            Launch(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
    }
}
