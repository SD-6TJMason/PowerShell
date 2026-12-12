# Vm Workstation Backup

Scheduled, encrypted backup orchestration for **VMware Workstation** virtual machines on Windows hosts. This repository folder contains a .NET 8 solution with a shared orchestrator library, a **WPF configuration GUI** (default launch), and a **console CLI** for Task Scheduler and automation.

> **Phase 1 (MVP scaffold):** configuration, validation, scheduler sync, and credential alias handling are implemented. **vmrun** snapshots and **restic/rclone** transfer engines are stubbed with explicit TODO markers.

## Solution layout

| Project | Role |
|---------|------|
| `src/VmWorkstationBackup.Core` | Versioned config I/O, validation, credentials, scheduler sync, orchestration stubs |
| `src/VmWorkstationBackup.Gui` | WPF host (`VmWorkstationBackup.exe`) — default entry when double-clicked |
| `src/VmWorkstationBackup.Cli` | Headless entry (`VmWorkstationBackup.Cli`) for scripts and scheduled tasks |
| `tests/VmWorkstationBackup.Core.Tests` | Unit tests for config validation and CLI parsing |

## Configuration on disk (non-secrets only)

On Windows, settings are stored under `%ProgramData%\VmBackup\`.

On Linux and for development overrides, the default is `$XDG_CONFIG_HOME/vm-backup` (or `~/.config/vm-backup`). Set `VMBACKUP_CONFIG_ROOT` to force a custom root (useful in CI).

| Path | Contents |
|------|----------|
| `settings.json` | Global logging, concurrency, encryption toggles, alert webhook (non-secret) |
| `jobs\*.json` | Job id, schedule, source/target references |
| `sources\*.json` | VM display name, `.vmx` path, quiesce preferences |
| `targets\*.json` | Destination type and connection parameters **without passwords** |
| `retention\*.json` | Retention tier counts |
| `credentials.json` | **Aliases only** (`cred://…` secret store keys) |

Secrets are stored in **Windows Credential Manager** (targets prefixed `VmBackup:`). They are never written into JSON files or this git repository.

## Build

Requirements: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
cd VmWorkstationBackup
dotnet build
dotnet test
```

The GUI project targets `net8.0-windows` and can be cross-compiled on Linux with `EnableWindowsTargeting` for CI; run the WPF application on a Windows workstation or VM.

### Publish (Windows)

```powershell
cd VmWorkstationBackup
dotnet publish src/VmWorkstationBackup.Gui/VmWorkstationBackup.Gui.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

## Run

### Graphical configuration (default)

No arguments opens the configuration GUI:

```text
VmWorkstationBackup.exe
VmWorkstationBackup.exe --gui
```

Navigation pages: **Schedules**, **Sources**, **Targets**, **Credentials**, and **Settings** (retention, encryption, alerts, logging, concurrency). **Save & sync schedule** writes config atomically and creates/updates Task Scheduler tasks (`VmBackup\Job-<id>`) via `schtasks.exe` on Windows.

### Headless / scheduled

```text
VmWorkstationBackup.exe --run
VmWorkstationBackup.exe --run --dry-run
VmWorkstationBackup.exe --run --job job-demo --pilot
```

Task Scheduler should invoke:

```text
"C:\Path\To\VmWorkstationBackup.exe" --run --job <job-id>
```

The separate CLI assembly supports the same flags:

```text
dotnet run --project src/VmWorkstationBackup.Cli -- --run --dry-run
```

## What is implemented vs stubbed

| Area | Status |
|------|--------|
| Versioned JSON config load/save | **Implemented** |
| Shared config validation (GUI + CLI) | **Implemented** |
| `cred://` alias registry + Credential Manager store (Windows) | **Implemented** (in-memory store on non-Windows builds) |
| Task Scheduler sync on Save | **Implemented** on Windows via `schtasks` |
| WPF configuration shell | **Implemented** |
| vmrun snapshot/quiesce | **Stub** (`StubVmRunSnapshotModule`) |
| restic/rclone/SMB transfer | **Stub** (`PlaceholderTransferBackend` per destination type) |
| Backup job execution | **Stub** (`StubVmBackupJob`) — dry-run returns pre-flight messages only |
| Restore wizard | **Not started** (planned later) |

## Security notes

- Do not commit secrets, repository passwords, or live `ProgramData` exports.
- Use **Export settings** (future) only for non-secret bundles; re-bind credentials after import on a new machine.
- Scheduled tasks should run under a least-privilege account with access to VM data paths and backup destinations.

## Licence

Part of Tony Mason's PowerShell/tools repository. No licence file is added in this scaffold; follow the parent repository policy.