param(
    [string]$Version = "",
    [ValidateSet("lite", "standalone", "both")]
    [string]$Mode = "both"
)

$ErrorActionPreference = "Stop"

$ReleaseScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectDir = Split-Path -Parent $ReleaseScriptDir
$CsprojPath = Join-Path $ProjectDir "VoiceToText.csproj"

# Read or bump version in VoiceToText.csproj
[xml]$projXml = Get-Content $CsprojPath
$pg = $projXml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1

if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $cleanVer = $Version.TrimStart('v', 'V')
    $pg.Version = $cleanVer
    $pg.AssemblyVersion = "$cleanVer.0"
    $pg.FileVersion = "$cleanVer.0"
    $projXml.Save($CsprojPath)
    $Version = $cleanVer
    Write-Host "Updated VoiceToText.csproj to version v$Version" -ForegroundColor Yellow
} else {
    $Version = $pg.Version.Trim()
}

$DistDir = Join-Path $ProjectDir "dist\v$Version"
if (Test-Path $DistDir) { Remove-Item $DistDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $DistDir | Out-Null

# Detect Inno Setup if installed
$isccCandidates = @(
    (Get-Command iscc -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) }
$iscc = $isccCandidates | Select-Object -First 1

function Build-Variant([string]$VariantName, [bool]$IsSelfContained) {
    $suffix = if ($IsSelfContained) { "-standalone" } else { "-lite" }
    $publishDir = Join-Path $DistDir "publish-$VariantName"
    $zipPath = Join-Path $DistDir "VoiceToText-v$Version-win-x64$suffix.zip"
    New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

    Write-Host ""
    Write-Host "Publishing VoiceToText v$Version ($VariantName, SelfContained=$IsSelfContained)..." -ForegroundColor Cyan

    $scArg = if ($IsSelfContained) { "true" } else { "false" }
    dotnet publish $CsprojPath `
        -c Release `
        -r win-x64 `
        --self-contained $scArg `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=$scArg `
        -p:EnableCompressionInSingleFile=$scArg `
        -p:DebugType=none `
        -p:DebugSymbols=false `
        -o $publishDir | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $VariantName" }

    $zipStageDir = Join-Path $DistDir "zip_stage_$VariantName"
    New-Item -ItemType Directory -Force -Path $zipStageDir | Out-Null
    Copy-Item -Path (Join-Path $publishDir "*") -Destination $zipStageDir -Recurse -Force
    foreach ($helper in @("Install.bat", "Install.ps1", "Uninstall.bat", "Uninstall.ps1")) {
        Copy-Item -Path (Join-Path $ProjectDir $helper) -Destination (Join-Path $zipStageDir $helper) -Force
    }

    Compress-Archive -Path (Join-Path $zipStageDir "*") -DestinationPath $zipPath -Force
    Remove-Item $zipStageDir -Recurse -Force

    if ($iscc) {
        $issPath = Join-Path $ProjectDir "installer\VoiceToText.iss"
        Write-Host "Building Setup EXE ($VariantName) with Inno Setup..." -ForegroundColor Cyan
        & $iscc "/DMyAppVersion=$Version" "/DVariantSuffix=$suffix" "/DPublishDir=$publishDir" "/DOutputDir=$DistDir" $issPath | Out-Host
    }
}

if ($Mode -eq "lite" -or $Mode -eq "both") {
    Build-Variant -VariantName "lite" -IsSelfContained $false
}
if ($Mode -eq "standalone" -or $Mode -eq "both") {
    Build-Variant -VariantName "standalone" -IsSelfContained $true
}

if (-not $iscc) {
    Write-Host ""
    Write-Host "Note: Inno Setup (ISCC.exe) not found locally. ZIP packages are ready, and GitHub Actions will automatically build the Setup .exe files on tag push." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Release v$Version artifacts ready in: $DistDir" -ForegroundColor Green
Get-ChildItem $DistDir -File | Select-Object Name, @{Name='SizeMB';Expression={[math]::Round($_.Length / 1MB, 2)}}, @{Name='SizeKB';Expression={[math]::Round($_.Length / 1KB, 1)}} | Format-Table -AutoSize
