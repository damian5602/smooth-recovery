using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Smooth;

class Program
{
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);

    static bool Recover(bool stop, bool exited, bool ready, double elapsed, bool heartbeat = false) =>
        stop || exited || ((!ready || heartbeat) && elapsed > 25);

    static bool RestartHost(bool exited, bool requested, bool stopping) => exited && requested && !stopping;
    static bool CanStart(string[] args, bool explorer) =>
        explorer ? args is ["--resume"] : args.Length == 0;

    [STAThread]
    static int Main(string[] args) => Guard(args, () =>
    {
        if (args is ["--self-test"])
        {
            WorkAreas.Test();
            Check(CanStart([], false) && !CanStart([], true) && CanStart(["--resume"], true) &&
                !CanStart(["--resume"], false) && !CanStart(["--other"], true));
            Check(!Session.Ours(null) && !Session.Ours("explorer.exe"));
            Check(Recover(true, false, true, 1) && Recover(false, true, true, 1));
            Check(!Recover(false, false, false, 24) && Recover(false, false, false, 26));
            Check(!Recover(false, false, true, 60));
            Check(RestartHost(true, true, false) && !RestartHost(true, true, true) &&
                !RestartHost(false, true, false) && !RestartHost(true, false, false));
            Check(Recover(false, false, true, 26, true) && !Recover(false, false, true, 1, true));
            Check(Session.Ours("\"" + Path.Combine(Install, "SmoothRecovery.exe") + "\""));
            return;
        }
        if (args is ["--restore"])
        {
            if (EventWaitHandle.TryOpenExisting(Session.ExitName, out var restore))
            {
                restore.Set();
                if (EventWaitHandle.TryOpenExisting(Session.ActiveName, out var active))
                {
                    active.Dispose();
                    return;
                }
            }
            if (Session.Ours(Session.Current)) { Session.Restore(); Explorer(); }
            return;
        }
        if (!Session.Installed || !Session.Ours(Session.Current) || !CanStart(args, FindWindow("Progman", null) != 0)) return;
        bool resume = args is ["--resume"];
        if (resume && (Elevated || !BarReady)) throw new InvalidOperationException("Start Smooth before resuming the desktop.");
        using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, Session.ExitName, out bool first);
        if (!first) return;
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Session.ActiveName);
        using var reload = new EventWaitHandle(false, EventResetMode.ManualReset, Session.ReloadName);
        reload.Reset();
        using var beat = new EventWaitHandle(false, EventResetMode.AutoReset, Session.HeartbeatName);
        bool hasHeartbeat = false;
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
            using var areas = new WorkAreas();
            var host = resume ? Launch(Module("Shell"), "--session", "--reload") : Launch(Module("Shell"), "--session");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.SessionEnding += (_, _) => signingOut = true;
            long nextAreas = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            var clock = Stopwatch.StartNew();
            timer.Tick += (_, _) =>
            {
                if (beat.WaitOne(0)) { clock.Restart(); hasHeartbeat = true; }
                bool exited = host.HasExited;
                bool stopping = stop.WaitOne(0) || signingOut;
                if (RestartHost(exited, reload.WaitOne(0), stopping))
                {
                    ready.Reset();
                    reload.Reset();
                    host.Dispose();
                    try { host = Launch(Module("Shell"), "--session", "--reload"); }
                    catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
                    {
                        app.Shutdown();
                        return;
                    }
                    clock.Restart();
                    hasHeartbeat = false;
                }
                else if (Recover(stopping, exited, ready.WaitOne(0), clock.Elapsed.TotalSeconds, hasHeartbeat))
                    app.Shutdown();
                else if (ready.WaitOne(0) && Environment.TickCount64 >= nextAreas)
                {
                    nextAreas = Environment.TickCount64 + 1000;
                    areas.Refresh();
                }
            };
            timer.Start();
            try { app.Run(); }
            finally { host.Dispose(); }
        }
        finally
        {
            stop.Set();
            if (!signingOut)
            {
                try { Session.Restore(); }
                finally
                {
                    if (FindWindow("SmoothShell", "Smooth") != 0 && File.Exists(Bar) && FindWindow("Progman", null) == 0)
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
