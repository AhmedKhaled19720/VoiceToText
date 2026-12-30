$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Csproj = Join-Path $ScriptDir "VoiceToText.csproj"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\VoiceToText"
$Version = "1.0.0"

# Determine source binaries (either from source project build OR standalone portable package)
if (Test-Path $Csproj) {
    [xml]$projXml = Get-Content $Csproj
    $v = ($projXml.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1)
    if ($v) { $Version = $v.Trim() }

    Write-Host "Building VoiceToText v$Version (Release)..." -ForegroundColor Cyan
    dotnet build $Csproj -c Release | Out-Host
    $SourceDir = Join-Path $ScriptDir "bin\Release\net10.0-windows"
} elseif (Test-Path (Join-Path $ScriptDir "VoiceToText.exe")) {
    $SourceDir = $ScriptDir
    $verInfo = (Get-Item (Join-Path $ScriptDir "VoiceToText.exe")).VersionInfo.ProductVersion
    if ($verInfo) { $Version = ($verInfo -split '\+')[0] }
} else {
    throw "Could not find VoiceToText.csproj or VoiceToText.exe in $ScriptDir"
}

if (-not (Test-Path (Join-Path $SourceDir "VoiceToText.exe"))) {
    throw "VoiceToText.exe not found in $SourceDir"
}

Write-Host "Installing VoiceToText v$Version to $InstallDir ..." -ForegroundColor Cyan
Get-Process -Name "VoiceToText" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 400

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Copy-Item -Path (Join-Path $SourceDir "*") -Destination $InstallDir -Recurse -Force

# Copy uninstaller scripts into InstallDir
foreach ($uFile in @("Uninstall.ps1", "Uninstall.bat")) {
    $uPath = Join-Path $ScriptDir $uFile
    if (Test-Path $uPath) {
        Copy-Item -Path $uPath -Destination (Join-Path $InstallDir $uFile) -Force
    }
}

$ExePath = Join-Path $InstallDir "VoiceToText.exe"
$WshShell = New-Object -ComObject WScript.Shell

# Desktop Shortcut
$DesktopDir = [Environment]::GetFolderPath("Desktop")
$DesktopShortcutPath = Join-Path $DesktopDir "VoiceToText.lnk"
$DesktopShortcut = $WshShell.CreateShortcut($DesktopShortcutPath)
$DesktopShortcut.TargetPath = $ExePath
$DesktopShortcut.WorkingDirectory = $InstallDir
$DesktopShortcut.IconLocation = "$ExePath,0"
$DesktopShortcut.Description = "VoiceToText v$Version - تفريغ فويس الواتساب والفيديو بالعامية المصرية"
$DesktopShortcut.Save()

# Start Menu Shortcut
$StartMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "VoiceToText"
New-Item -ItemType Directory -Force -Path $StartMenuDir | Out-Null
$StartShortcutPath = Join-Path $StartMenuDir "VoiceToText.lnk"
$StartShortcut = $WshShell.CreateShortcut($StartShortcutPath)
$StartShortcut.TargetPath = $ExePath
$StartShortcut.WorkingDirectory = $InstallDir
$StartShortcut.IconLocation = "$ExePath,0"
$StartShortcut.Description = "VoiceToText v$Version - تفريغ فويس الواتساب والفيديو بالعامية المصرية"
$StartShortcut.Save()

# Register in Windows Apps & Features (HKCU Uninstall)
$UninstallRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\VoiceToText"
New-Item -Path $UninstallRegPath -Force | Out-Null
Set-ItemProperty -Path $UninstallRegPath -Name "DisplayName" -Value "VoiceToText"
Set-ItemProperty -Path $UninstallRegPath -Name "DisplayVersion" -Value $Version
Set-ItemProperty -Path $UninstallRegPath -Name "Publisher" -Value "VoiceToText"
Set-ItemProperty -Path $UninstallRegPath -Name "DisplayIcon" -Value "$ExePath,0"
Set-ItemProperty -Path $UninstallRegPath -Name "InstallLocation" -Value $InstallDir
Set-ItemProperty -Path $UninstallRegPath -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\Uninstall.ps1`""
Set-ItemProperty -Path $UninstallRegPath -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $UninstallRegPath -Name "NoRepair" -Value 1 -Type DWord

Write-Host ""
Write-Host "Done! VoiceToText v$Version installed successfully." -ForegroundColor Green
Write-Host "Desktop shortcut: $DesktopShortcutPath"
Write-Host "Start Menu shortcut: $StartShortcutPath"
