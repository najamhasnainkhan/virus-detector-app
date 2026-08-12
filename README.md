# SentinelAV — Phase 1: Skeleton + Core Scan Flow

A Windows-only WPF (.NET 8) desktop security app. This phase delivers:

- **WPF app shell** with target picker, live progress, results grid, scan history.
- **ClamAV integration** — wraps `clamscan.exe` (recursive scan, parses `OK` / `FOUND` / `ERROR` lines).
- **SQLite storage** (`Microsoft.Data.Sqlite`) — persists scan sessions and per-file findings to
  `%LocalAppData%\SentinelAV\sentinel.db`.
- **End-to-end flow**: pick a folder → scan → view infected/clean/error results → history reloadable via double-click.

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
```

## Roadmap (later phases)

Quarantine management → firewall status & health report → scheduled scans → real-time protection.
