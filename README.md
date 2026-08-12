# SentinelAV — Phases 1–5: Scan Flow + Quarantine + Firewall & Health Report + Scheduled Scans + Real-Time Protection

A Windows-only WPF (.NET 8) desktop security app. Delivered so far:

- **WPF app shell** with target picker, live progress, results grid, scan history.
- **ClamAV integration** — wraps `clamscan.exe` (recursive scan, parses `OK` / `FOUND` / `ERROR` lines).
- **SQLite storage** (`Microsoft.Data.Sqlite`) — persists scan sessions and per-file findings to
  `%LocalAppData%\SentinelAV\sentinel.db`.
- **End-to-end flow**: pick a folder → scan → view infected/clean/error results → history reloadable via double-click.
- **Quarantine management (Phase 2)**:
  - Right-click infected results → *Quarantine selected file(s)*. Files are moved to
    `%LocalAppData%\SentinelAV\Quarantine` with random names and XOR-encoded contents so
    they cannot be accidentally executed; metadata is kept in SQLite.
  - **Quarantine screen** ("Quarantine…" button): list items, restore or permanently delete
    (multi-select supported). Permanent delete asks for confirmation.
  - **Restore conflict handling**: if the original path is occupied or its folder is gone,
    the file is restored to `Desktop\SentinelAV-Restored` with a unique name.
  - **Auto-quarantine** checkbox: when enabled (persisted setting), all threats found by a
    scan are quarantined automatically on completion.

- **Firewall & health report (Phase 3)** — "Health & Firewall…" button opens a window with:
  - **Firewall tab**: per-profile (Domain/Private/Public) status via the native
    `HNetCfg.FwPolicy2` COM API, one-click *Enable Firewall* (requires running as
    Administrator), and a read-only view of firewall rules.
  - **Health Report tab**: one-click report combining firewall status, CPU usage
    (sampled via `GetSystemTimes`), memory load (`GlobalMemoryStatusEx`), fixed-disk
    usage, pending Windows updates (WUA COM API, cached/offline search), startup items
    (HKCU/HKLM Run keys + Startup folders), recent scans and quarantine count.
    Report can be saved as a `.txt` file.
  - **Startup Items tab**: grid of everything launching at logon.

- **Scheduled scans (Phase 4)** — "Schedule…" button opens configuration:
  - Choose target folder, **Daily or Weekly** frequency (weekly with day of week),
    and 24-hour start time; config persists in the SQLite Settings table.
  - Saving registers/updates a **Windows Task Scheduler** task
    (`SentinelAV Scheduled Scan`, via `schtasks.exe`) that launches the app with
    `--scheduled-scan`; disabling removes the task. The window shows the task's
    registration state and next run time.
  - The `--scheduled-scan` mode runs headless (no window): it scans the configured
    target, records the session in the normal scan history, and honours the
    auto-quarantine setting — then exits.

- **Real-time protection (Phase 5)** — "Real-Time…" button opens the protection window:
  - Watches the user's **Downloads** folder by default (add/remove watched folders,
    persisted in settings) with `FileSystemWatcher` (subdirectories included).
  - New/renamed files are debounced, queued, and scanned one-by-one with ClamAV once
    the file is fully written (browser temp files like `.crdownload`/`.part` are skipped;
    locked files are polled until ready, up to 30 s).
  - Threats are **auto-quarantined** when the auto-quarantine setting is on; otherwise
    flagged in the live **Activity log** (Detected → Clean/Infected/Quarantined/Error).
  - The on/off state persists — protection resumes automatically on next launch and
    keeps running while the main window is open (it lives at app level, not the window).

## Prerequisites

1. Windows 10/11, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
2. [ClamAV for Windows](https://www.clamav.net/downloads) installed at
   `C:\Program Files\ClamAV` (or `clamscan.exe` on PATH).
3. Signature database downloaded once: run `freshclam.exe` (copy
   `conf_examples\freshclam.conf.sample` to `freshclam.conf` and remove the `Example` line first).

Test detection safely with an [EICAR test file](https://www.eicar.org/download-anti-malware-testfile/).

## Run

```powershell
cd src/SentinelAV
dotnet run
```

## Project layout

```
src/SentinelAV/
  App.xaml(.cs)            WPF entry; initializes SQLite schema
  MainWindow.xaml(.cs)     UI: pick target, scan, results + history
  Data/Database.cs         Connection + schema (ScanSessions, ScanFindings)
  Data/ScanRepository.cs   CRUD for sessions/findings
  Scanning/ClamAvLocator.cs   Finds clamscan.exe
  Scanning/ClamAvScanner.cs   Runs & parses clamscan output
  Scanning/ScanService.cs     Orchestrates scan + persistence
  Quarantine/QuarantineService.cs  Vault: XOR-encode/move, restore (with fallback), delete
  QuarantineWindow.xaml(.cs)  Quarantine screen: restore / permanent delete
  Data/QuarantineRepository.cs  Quarantine metadata CRUD
  Data/SettingsRepository.cs    Key/value settings (auto-quarantine flag)
  Health/FirewallService.cs      Native firewall status / enable / rules (COM)
  Health/SystemInfoService.cs    Disk, CPU, memory metrics (Win32)
  Health/StartupItemsService.cs  Run keys + Startup folder enumeration
  Health/WindowsUpdateService.cs Pending updates via WUA COM API
  Health/HealthReportService.cs  Aggregates everything into a report (+ text export)
  HealthWindow.xaml(.cs)         Firewall & health report UI
  Scheduling/ScheduleConfig.cs        Schedule settings (persisted in Settings table)
  Scheduling/ScheduledTaskService.cs  Register/remove Task Scheduler task (schtasks.exe)
  Scheduling/ScheduledScanRunner.cs   Headless scan for --scheduled-scan launches
  ScheduleWindow.xaml(.cs)            Schedule configuration UI
  RealTime/RealTimeProtectionService.cs  Watchers + scan queue + auto-quarantine
  RealTime/FileReadiness.cs              Wait-until-written / temp-download filtering
  RealTime/WatchedFolders.cs             Persisted watched-folder list
  RealTime/RealTimeEvent.cs              Activity log entry model
  RealTimeWindow.xaml(.cs)               Real-time protection UI
```

> **Note:** the scheduled task points at the currently running executable, so for
> reliable scheduled scans publish/run from a stable path (e.g. `dotnet publish`
> then run the published `SentinelAV.exe` once to save the schedule).

All roadmap phases are now delivered.
