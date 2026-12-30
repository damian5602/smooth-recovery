# Smooth Recovery

Sign-in watchdog and Explorer recovery for Smooth Shell on Windows. Part of [Smooth Shell](https://github.com/damian5602/smooth-shell).

The Smooth Shell manager can opt the current account into a test session after installation. Keep this executable installed while the option is active. The recovery process starts the session manager and waits up to 25 seconds for readiness. Failure to launch, loss of the host or **Ctrl + Alt + F11** requests a return to Explorer. Normal sign-out preserves the selection.

To recover through Task Manager, run `"%LOCALAPPDATA%\Programs\SmoothShell\SmoothRecovery.exe" --restore`. Only the exact entry created by the manager is removed. Read the [recovery instructions](https://github.com/damian5602/smooth-shell#recovery) before enabling the shell.

## Build and test

Use Windows x64 and the .NET 10 SDK. Check out [smooth-shell](https://github.com/damian5602/smooth-shell) next to this repository. The shared Kit sources compile into this executable. There is no shared runtime DLL to replace.

```powershell
dotnet publish -c Release -o artifacts -p:DebugType=None
.\artifacts\SmoothRecovery.exe --self-test | Out-Null
if ($LASTEXITCODE) { throw 'Self-test failed' }
```

For independent updates, publish the executable as `SmoothRecovery.exe` on this repository's stable GitHub release. The tag must match the project version, for example `v0.1.0`. The manager verifies the GitHub asset digest and executable metadata. Building does not publish a release.

GPL-3.0. See [LICENSE](LICENSE).
