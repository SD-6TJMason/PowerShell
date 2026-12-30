# Disk Benchmark GUI - Windows PowerShell 5.1 / PowerShell 7 on Windows
# Requires DiskSpd.exe from https://github.com/microsoft/diskspd/releases
#Requires -Version 5.1

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$script:ConfigPath = Join-Path $PSScriptRoot 'config.json'
$script:LocalDiskSpdPath = Join-Path $env:LOCALAPPDATA 'DiskBenchmark\tools\diskspd.exe'

function Get-DiskSpdConfig {
    if (-not (Test-Path -LiteralPath $script:ConfigPath)) {
        return [pscustomobject]@{ DiskSpdPath = $null }
    }
    try {
        $raw = Get-Content -LiteralPath $script:ConfigPath -Raw -Encoding UTF8
        $obj = $raw | ConvertFrom-Json
        return [pscustomobject]@{ DiskSpdPath = $obj.DiskSpdPath }
    }
    catch {
        return [pscustomobject]@{ DiskSpdPath = $null }
    }
}

function Save-DiskSpdConfig {
    param([string]$DiskSpdPath)
    $payload = [ordered]@{ DiskSpdPath = $DiskSpdPath }
    $payload | ConvertTo-Json | Set-Content -LiteralPath $script:ConfigPath -Encoding UTF8
}

function Test-DiskSpdExecutable {
    param([string]$Path)
    return (
        $Path -and
        (Test-Path -LiteralPath $Path -PathType Leaf) -and
        ([IO.Path]::GetFileName($Path) -ieq 'diskspd.exe')
    )
}

function Get-DiskSpdInstallArch {
  param()
  $arch = $env:PROCESSOR_ARCHITECTURE
  if ($env:PROCESSOR_ARCHITEW6432) { $arch = $env:PROCESSOR_ARCHITEW6432 }
  switch -Regex ($arch) {
    'ARM64' { return 'arm64' }
    'AMD64|x64' { return 'amd64' }
    default { return 'amd64' }
  }
}

function Get-DiskSpdPath {
    param([string]$CurrentBrowsePath)
    $candidates = New-Object System.Collections.Generic.List[string]

    $cfg = Get-DiskSpdConfig
    if ($cfg.DiskSpdPath) { [void]$candidates.Add($cfg.DiskSpdPath) }

    $cmd = Get-Command diskspd -ErrorAction SilentlyContinue
    if ($cmd -and $cmd.Source) { [void]$candidates.Add($cmd.Source) }

    [void]$candidates.Add((Join-Path $PSScriptRoot 'tools\diskspd.exe'))
    [void]$candidates.Add($script:LocalDiskSpdPath)
    if ($CurrentBrowsePath) { [void]$candidates.Add($CurrentBrowsePath) }

    foreach ($path in $candidates) {
        if (Test-DiskSpdExecutable $path) { return $path }
    }
    return $null
}

function Test-DiskSpdRunnable {
    param([string]$Path)
    if (-not (Test-DiskSpdExecutable $Path)) { return $false }
    try {
        $p = Start-Process -FilePath $Path -ArgumentList @('-?') -Wait -PassThru -WindowStyle Hidden -ErrorAction Stop
        return ($p.ExitCode -eq 0 -or $p.ExitCode -eq 1)
    }
    catch {
        return $false
    }
}

function Get-DiskSpdBlockArg {
    param([string]$ComboText)
    switch ($ComboText) {
        '1M' { return '1024K' }
        default { return $ComboText }
    }
}

function ConvertFrom-DiskSpdNumber {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $Text }
    $normalized = $Text.Trim()
    if ($normalized -match ',') {
        $normalized = $normalized -replace '\.', '' -replace ',', '.'
    }
    if ([double]::TryParse($normalized, [globalization.numberstyles]::Float, [globalization.cultureinfo]::InvariantCulture, [ref]$null)) {
        return $normalized
    }
    return $Text.Trim()
}

function Install-DiskSpdRelease {
    param(
        [scriptblock]$Log,
        [scriptblock]$SetExePath
    )
    $confirm = [Windows.Forms.MessageBox]::Show(
        "Download the latest DiskSpd release from the official Microsoft GitHub repository?`n`nhttps://github.com/microsoft/diskspd/releases",
        'Install DiskSpd',
        'YesNo',
        'Question'
    )
    if ($confirm -ne 'Yes') { return $false }

    $arch = Get-DiskSpdInstallArch
    $tempRoot = Join-Path ([IO.Path]::GetTempPath()) ("DiskBenchmark_DiskSpd_{0}" -f [guid]::NewGuid().ToString('N'))
    $zipPath = Join-Path $tempRoot 'DiskSpd.ZIP'
    try {
        & $Log "Fetching latest DiskSpd release metadata..."
        $release = Invoke-RestMethod -Uri 'https://api.github.com/repos/microsoft/diskspd/releases/latest' -Method Get -ErrorAction Stop
        $asset = $release.assets | Where-Object { $_.name -ieq 'DiskSpd.ZIP' } | Select-Object -First 1
        if (-not $asset) { throw 'Latest release does not include DiskSpd.ZIP.' }

        New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null
        & $Log "Downloading $($asset.name)..."
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -UseBasicParsing -ErrorAction Stop

        $extractDir = Join-Path $tempRoot 'extract'
        Expand-Archive -LiteralPath $zipPath -DestinationPath $extractDir -Force
        $innerExe = Join-Path $extractDir "$arch\diskspd.exe"
        if (-not (Test-Path -LiteralPath $innerExe)) {
            throw "diskspd.exe for architecture '$arch' was not found in the release zip."
        }

        $destDir = Split-Path -Parent $script:LocalDiskSpdPath
        New-Item -ItemType Directory -Path $destDir -Force | Out-Null
        Copy-Item -LiteralPath $innerExe -Destination $script:LocalDiskSpdPath -Force
        if (Get-Command Unblock-File -ErrorAction SilentlyContinue) {
            Unblock-File -LiteralPath $script:LocalDiskSpdPath -ErrorAction SilentlyContinue
        }

        if (-not (Test-DiskSpdRunnable $script:LocalDiskSpdPath)) {
            throw 'Installed diskspd.exe did not respond to a version check.'
        }

        Save-DiskSpdConfig -DiskSpdPath $script:LocalDiskSpdPath
        & $SetExePath $script:LocalDiskSpdPath
        & $Log "DiskSpd installed to $script:LocalDiskSpdPath ($arch)."
        [Windows.Forms.MessageBox]::Show(
            "DiskSpd was installed successfully.`n$script:LocalDiskSpdPath",
            'Install complete',
            'OK',
            'Information'
        ) | Out-Null
        return $true
    }
    catch {
        $msg = $_.Exception.Message
        & $Log "ERROR: DiskSpd install failed: $msg"
        [Windows.Forms.MessageBox]::Show(
            "Could not install DiskSpd.`n`n$msg",
            'Install failed',
            'OK',
            'Error'
        ) | Out-Null
        return $false
    }
    finally {
        if (Test-Path -LiteralPath $tempRoot) {
            Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

$form = New-Object Windows.Forms.Form
$form.Text = 'Disk Benchmark - DiskSpd'
$form.Size = New-Object Drawing.Size(840, 690)
$form.StartPosition = 'CenterScreen'
$form.MinimumSize = New-Object Drawing.Size(840, 690)
$font = New-Object Drawing.Font('Segoe UI', 9)
$form.Font = $font

function New-Label($text, $x, $y, $w = 125) {
    $c = New-Object Windows.Forms.Label
    $c.Text = $text
    $c.SetBounds($x, $y, $w, 24)
    $form.Controls.Add($c)
    return $c
}
function New-TextBox($text, $x, $y, $w = 180) {
    $c = New-Object Windows.Forms.TextBox
    $c.Text = $text
    $c.SetBounds($x, $y, $w, 25)
    $form.Controls.Add($c)
    return $c
}
function New-Combo($items, $x, $y, $w = 150) {
    $c = New-Object Windows.Forms.ComboBox
    $c.DropDownStyle = 'DropDownList'
    $c.SetBounds($x, $y, $w, 25)
    [void]$c.Items.AddRange([object[]]$items)
    $c.SelectedIndex = 0
    $form.Controls.Add($c)
    return $c
}
function New-Button($text, $x, $y, $w = 100) {
    $c = New-Object Windows.Forms.Button
    $c.Text = $text
    $c.SetBounds($x, $y, $w, 28)
    $form.Controls.Add($c)
    return $c
}

New-Label 'DiskSpd.exe' 12 14 | Out-Null
$exe = New-TextBox '' 140 12 400
$getDiskSpd = New-Button 'Get DiskSpd...' 550 11 115
$browseExe = New-Button 'Browse...' 672 11 115

New-Label 'Test folder' 12 50 | Out-Null
$defaultTestFolder = Join-Path $env:LOCALAPPDATA 'DiskBenchmark\tests'
if (-not (Test-Path -LiteralPath $defaultTestFolder)) {
    try { New-Item -ItemType Directory -Path $defaultTestFolder -Force | Out-Null } catch { $defaultTestFolder = [Environment]::GetFolderPath('LocalApplicationData') }
}
$folder = New-TextBox $defaultTestFolder 140 48 540
$browseFolder = New-Button 'Browse...' 690 47 115

New-Label 'Profile' 12 88 | Out-Null
$profile = New-Combo @('Quick', 'Standard', 'Extended', 'Custom') 140 86 150
New-Label 'File size (MiB)' 320 88 120 | Out-Null
$size = New-TextBox '256' 445 86 80
New-Label 'Duration (s)' 550 88 105 | Out-Null
$duration = New-TextBox '10' 665 86 90

New-Label 'Block size' 12 124 | Out-Null
$block = New-Combo @('4K', '16K', '64K', '1M') 140 122 150
New-Label 'Threads' 320 124 120 | Out-Null
$threads = New-Combo @('1', '2', '4', '8') 445 122 80
New-Label 'Queue depth' 550 124 105 | Out-Null
$queue = New-Combo @('1', '4', '8', '16', '32') 665 122 90

New-Label 'Access pattern' 12 160 | Out-Null
$pattern = New-Combo @('Both', 'Sequential', 'Random') 140 158 150
New-Label 'Operation' 320 160 120 | Out-Null
$operation = New-Combo @('Both', 'Read', 'Write') 445 158 120
New-Label 'Caching' 590 160 70 | Out-Null
$cache = New-Combo @('Both', 'Cached', 'Uncached') 665 158 140

$run = New-Button 'Start benchmark' 12 203 155
$cancel = New-Button 'Cancel' 177 203 100
$cancel.Enabled = $false
$export = New-Button 'Export CSV' 287 203 110
$status = New-Label 'Ready' 410 207 390

$grid = New-Object Windows.Forms.DataGridView
$grid.SetBounds(12, 245, 793, 230)
$grid.ReadOnly = $true
$grid.AllowUserToAddRows = $false
$grid.AutoSizeColumnsMode = 'Fill'
$grid.RowHeadersVisible = $false
foreach ($name in @('Pattern', 'Operation', 'Cache', 'MB/s', 'IOPS', 'Status')) {
    [void]$grid.Columns.Add($name, $name)
}
$form.Controls.Add($grid)

$log = New-Object Windows.Forms.TextBox
$log.Multiline = $true
$log.ScrollBars = 'Vertical'
$log.ReadOnly = $true
$log.SetBounds(12, 487, 793, 145)
$form.Controls.Add($log)

$script:results = New-Object System.Collections.ArrayList
$script:jobs = New-Object System.Collections.ArrayList
$script:idx = 0
$script:proc = $null
$script:temp = ''
$script:cancelled = $false

function Write-UiLog {
    param([string]$Message)
    $log.AppendText("$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $Message`r`n")
}

function Set-DiskSpdExeField {
    param([string]$Path)
    $exe.Text = $Path
}

function Initialize-DiskSpdPath {
    $found = Get-DiskSpdPath -CurrentBrowsePath $exe.Text
    if ($found) {
        Set-DiskSpdExeField -Path $found
        Write-UiLog "Using DiskSpd: $found"
    }
    else {
        Write-UiLog 'DiskSpd not found. Browse, use Get DiskSpd..., or add tools\diskspd.exe beside this script.'
    }
}

$browseExe.Add_Click({
    $d = New-Object Windows.Forms.OpenFileDialog
    $d.Filter = 'Executable (*.exe)|*.exe'
    if ($d.ShowDialog() -eq 'OK') {
        if (Test-DiskSpdExecutable $d.FileName) {
            $exe.Text = $d.FileName
            Save-DiskSpdConfig -DiskSpdPath $d.FileName
            Write-UiLog "DiskSpd path saved: $($d.FileName)"
        }
        else {
            [Windows.Forms.MessageBox]::Show('Select a file named diskspd.exe.', 'Invalid selection') | Out-Null
        }
    }
})

$getDiskSpd.Add_Click({
    $getDiskSpd.Enabled = $false
    try {
        [void](Install-DiskSpdRelease -Log ${function:Write-UiLog} -SetExePath ${function:Set-DiskSpdExeField})
    }
    finally {
        $getDiskSpd.Enabled = $true
    }
})

$browseFolder.Add_Click({
    $d = New-Object Windows.Forms.FolderBrowserDialog
    if ($d.ShowDialog() -eq 'OK') { $folder.Text = $d.SelectedPath }
})

$profile.Add_SelectedIndexChanged({
    switch ($profile.Text) {
        'Quick' { $size.Text = '256'; $duration.Text = '10' }
        'Standard' { $size.Text = '1024'; $duration.Text = '30' }
        'Extended' { $size.Text = '4096'; $duration.Text = '60' }
    }
})

$export.Add_Click({
    if ($script:results.Count -eq 0) {
        [Windows.Forms.MessageBox]::Show('No results to export.') | Out-Null
        return
    }
    $d = New-Object Windows.Forms.SaveFileDialog
    $d.Filter = 'CSV (*.csv)|*.csv'
    $d.FileName = 'DiskBenchmark.csv'
    if ($d.ShowDialog() -eq 'OK') {
        $script:results | Export-Csv -NoTypeInformation -Path $d.FileName -Encoding UTF8
        Write-UiLog "Exported $($d.FileName)"
    }
})

function Finish-Benchmark {
    $timer.Stop()
    if ($script:proc) {
        try { $script:proc.Dispose() } catch { }
        $script:proc = $null
    }
    if ($script:temp -and (Test-Path -LiteralPath $script:temp)) {
        try {
            Remove-Item -LiteralPath $script:temp -Force -ErrorAction Stop
            Write-UiLog 'Temporary test file deleted.'
        }
        catch {
            Write-UiLog "WARNING: Could not delete test file: $($_.Exception.Message)"
        }
    }
    $run.Enabled = $true
    $cancel.Enabled = $false
    $status.Text = if ($script:cancelled) { 'Cancelled' } else { 'Complete' }
}

$timer = New-Object Windows.Forms.Timer
$timer.Interval = 250
$timer.Add_Tick({
    if ($null -eq $script:proc) { return }
    if (-not $script:proc.HasExited) { return }

    $job = $script:jobs[$script:idx]
    $code = $script:proc.ExitCode
    try {
        $output = if (Test-Path -LiteralPath $script:out) { [IO.File]::ReadAllText($script:out) } else { '' }
        $err = if (Test-Path -LiteralPath $script:err) { [IO.File]::ReadAllText($script:err) } else { '' }
        $mb = ''
        $iops = ''
        $state = if ($code -eq 0) { 'OK' } else { "Error $code" }
        if ($code -eq 0) {
            $section = if ($job.Operation -eq 'Read') { 'read' } else { 'write' }
            $match = [regex]::Match($output, "(?ims)^\s*$section\s+IO\s*\r?\n(?<body>.*?)(?=^\s*(?:read|write|total)\s+IO\s*$|\z)")
            if ($match.Success) {
                $lines = $match.Groups['body'].Value -split '\r?\n'
                foreach ($line in $lines) {
                    if ($line -match '^\s*total:\s+\d+\s*\|\s*([\d.,]+)\s*\|\s*([\d.,]+)') {
                        $mb = ConvertFrom-DiskSpdNumber $Matches[1]
                        $iops = ConvertFrom-DiskSpdNumber $Matches[2]
                        break
                    }
                }
            }
            if (-not $mb) { $state = 'Completed (see log)' }
        }
        [void]$grid.Rows.Add($job.Pattern, $job.Operation, $job.Cache, $mb, $iops, $state)
        [void]$script:results.Add([pscustomobject]@{
                Timestamp    = (Get-Date).ToString('s')
                Folder       = $folder.Text
                Pattern      = $job.Pattern
                Operation    = $job.Operation
                Cache        = $job.Cache
                Block        = $block.Text
                Threads      = $threads.Text
                QueueDepth   = $queue.Text
                FileMiB      = $size.Text
                DurationSec  = $duration.Text
                MBps         = $mb
                IOPS         = $iops
                ExitCode     = $code
                Status       = $state
            })
        Write-UiLog "$($job.Pattern) $($job.Operation) $($job.Cache): $state MB/s=$mb IOPS=$iops"
        if ($err.Trim()) { Write-UiLog ($err.Trim() -replace '\r?\n', ' | ') }
        if ($state -ne 'OK') { Write-UiLog "Raw output: $output" }
    }
    catch {
        Write-UiLog "Parsing error: $($_.Exception.Message)"
    }
    finally {
        foreach ($p in @($script:out, $script:err)) {
            Remove-Item -LiteralPath $p -Force -ErrorAction SilentlyContinue
        }
    }
    $script:proc.Dispose()
    $script:proc = $null
    $script:idx++
    if ($script:cancelled -or $script:idx -ge $script:jobs.Count) {
        Finish-Benchmark
        return
    }
    Start-NextDiskSpdJob
})

function Start-NextDiskSpdJob {
    $j = $script:jobs[$script:idx]
    $status.Text = "Running $($script:idx + 1)/$($script:jobs.Count): $($j.Pattern) $($j.Operation) $($j.Cache)"
    $blockArg = Get-DiskSpdBlockArg $block.Text
    $args = @(
        "-c$($size.Text)M"
        "-b$blockArg"
        "-t$($threads.Text)"
        "-o$($queue.Text)"
        "-d$($duration.Text)"
        '-W2'
        '-C1'
        '-L'
    )
    if ($j.Pattern -eq 'Random') { $args += '-r' }
    if ($j.Operation -eq 'Write') { $args += '-w100' } else { $args += '-w0' }
    if ($j.Cache -eq 'Uncached') { $args += '-Su' } else { $args += '-Sb' }
    $args += "`"$script:temp`""

    $script:out = Join-Path $env:TEMP ("diskspd_out_{0}.txt" -f [guid]::NewGuid().ToString('N'))
    $script:err = Join-Path $env:TEMP ("diskspd_err_{0}.txt" -f [guid]::NewGuid().ToString('N'))
    try {
        $script:proc = Start-Process -FilePath $exe.Text -ArgumentList $args -RedirectStandardOutput $script:out -RedirectStandardError $script:err -PassThru -WindowStyle Hidden
        $timer.Start()
        Write-UiLog "Started: $($j.Pattern) $($j.Operation) $($j.Cache)"
    }
    catch {
        Write-UiLog "Launch failed: $($_.Exception.Message)"
        $script:cancelled = $true
        Finish-Benchmark
    }
}

$run.Add_Click({
    try {
        if (-not (Test-DiskSpdExecutable $exe.Text)) { throw 'Select or install a valid DiskSpd.exe.' }
        if (-not (Test-Path -LiteralPath $folder.Text -PathType Container)) { throw 'Select an existing test folder.' }
        $n = 0
        $d = 0
        if (-not [int]::TryParse($size.Text, [ref]$n) -or $n -lt 64 -or $n -gt 65536) { throw 'File size must be 64 to 65536 MiB.' }
        if (-not [int]::TryParse($duration.Text, [ref]$d) -or $d -lt 1 -or $d -gt 3600) { throw 'Duration must be 1 to 3600 seconds.' }
        $root = [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($folder.Text))
        $drive = New-Object IO.DriveInfo($root)
        if ($drive.AvailableFreeSpace -lt ([long]$n * 1MB + 256MB)) { throw 'Not enough free space (test size plus 256 MiB reserve required).' }
        if ([Windows.Forms.MessageBox]::Show(
                'Disk benchmarks generate heavy I/O and write tests cause SSD wear. Continue?',
                'Confirm benchmark',
                'YesNo',
                'Warning'
            ) -ne 'Yes') { return }

        $timer.Stop()
        $script:temp = Join-Path $folder.Text ("DiskSpd_Benchmark_{0}.dat" -f [guid]::NewGuid().ToString('N'))
        $script:jobs.Clear()
        $script:results.Clear()
        $grid.Rows.Clear()
        $script:idx = 0
        $script:cancelled = $false

        $patterns = if ($pattern.Text -eq 'Both') { @('Sequential', 'Random') } else { @($pattern.Text) }
        $operations = if ($operation.Text -eq 'Both') { @('Read', 'Write') } else { @($operation.Text) }
        $caches = if ($cache.Text -eq 'Both') { @('Cached', 'Uncached') } else { @($cache.Text) }
        foreach ($pt in $patterns) {
            foreach ($op in $operations) {
                foreach ($ca in $caches) {
                    [void]$script:jobs.Add([pscustomobject]@{ Pattern = $pt; Operation = $op; Cache = $ca })
                }
            }
        }
        $run.Enabled = $false
        $cancel.Enabled = $true
        Start-NextDiskSpdJob
    }
    catch {
        [Windows.Forms.MessageBox]::Show($_.Exception.Message, 'Cannot start') | Out-Null
    }
})

$cancel.Add_Click({
    $script:cancelled = $true
    if ($script:proc) {
        try { $script:proc.Kill() } catch { }
    }
    Write-UiLog 'Cancellation requested.'
})

$form.Add_FormClosing({
    if ($script:proc -and -not $script:proc.HasExited) {
        $_.Cancel = $true
        [Windows.Forms.MessageBox]::Show('A benchmark is running. Click Cancel and wait for cleanup before closing.') | Out-Null
    }
})

$form.Add_Load({ Initialize-DiskSpdPath })

[void]$form.ShowDialog()