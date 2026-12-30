# Disk Benchmark GUI

Windows WinForms front-end for [Microsoft DiskSpd](https://github.com/microsoft/diskspd) storage benchmarks.

## Requirements

- **OS:** Windows 10 version 1803 (RS4) or later (DiskSpd 2.x requirement).
- **PowerShell:** Windows PowerShell 5.1 or PowerShell 7+ on Windows.
- **DiskSpd:** `diskspd.exe` from the [official Microsoft releases](https://github.com/microsoft/diskspd/releases). The GUI can download and install it for you.

## How to run

From PowerShell:

```powershell
cd path\to\DiskBenchmark
.\DiskBenchmarkGUI.ps1
```

If execution policy blocks the script:

```powershell
powershell -ExecutionPolicy Bypass -File .\DiskBenchmarkGUI.ps1
```

## DiskSpd discovery

On startup the GUI searches, in order:

1. `DiskSpdPath` in `config.json` beside the script (if the file still exists).
2. `diskspd` on the PATH (`Get-Command`).
3. `tools\diskspd.exe` next to `DiskBenchmarkGUI.ps1`.
4. `%LOCALAPPDATA%\DiskBenchmark\tools\diskspd.exe` (default install location).

Use **Browse...** to pick another `diskspd.exe` (saved to `config.json`).

## Get DiskSpd (install)

**Get DiskSpd...** downloads the latest **DiskSpd.ZIP** from `https://github.com/microsoft/diskspd/releases` using the GitHub REST API (`releases/latest`). After confirmation:

- Picks **amd64** or **arm64** from the zip based on the current CPU architecture.
- Installs to `%LOCALAPPDATA%\DiskBenchmark\tools\diskspd.exe`.
- Unblocks the file when supported, runs a short `-?` check, updates `config.json` and the path field.

Errors are shown in a message box and written to the on-form log.

## SSD and data safety

Benchmarks create heavy read/write load. **Write tests wear SSDs and other flash media** and can fill large test files (up to the size you configure). The tool prompts before starting. Use a dedicated test folder on the volume you intend to measure, not system-critical paths.

## Output

Results appear in the grid and can be exported to CSV. Raw DiskSpd output for failed or ambiguous parses is appended to the log.