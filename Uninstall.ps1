$ErrorActionPreference = "SilentlyContinue"

Write-Host "Uninstalling VoiceToText..." -ForegroundColor Yellow

Get-Process -Name "VoiceToText" | Stop-Process -Force
Start-Sleep -Milliseconds 400

$DesktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "VoiceToText.lnk"
if (Test-Path $DesktopShortcut) { Remove-Item $DesktopShortcut -Force }

$StartMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "VoiceToText"
if (Test-Path $StartMenuDir) { Remove-Item $StartMenuDir -Recurse -Force }

$UninstallRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\VoiceToText"
if (Test-Path $UninstallRegPath) { Remove-Item $UninstallRegPath -Recurse -Force }

$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\VoiceToText"
if (Test-Path $InstallDir) {
    # Schedule removal after script exits if running from inside InstallDir
    Start-Process cmd.exe -ArgumentList "/c timeout /t 2 /nobreak >nul & rmdir /s /q `"$InstallDir`"" -WindowStyle Hidden
}

Write-Host "VoiceToText has been uninstalled. (User settings/history in %LocalAppData%\VoiceToText were preserved.)" -ForegroundColor Green
