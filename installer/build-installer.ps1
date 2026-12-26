# SPDX-License-Identifier: GPL-3.0-only
# forscord Kurulum Sihirbazı
# Copyright (c) 2026 forscord contributors
# Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
# esinlenilmiştir. Ayrıntılar için NOTICE.txt dosyasına bakın.
<#
.SYNOPSIS
    forscord Kurulum Sihirbazi'ni (dist\forscord-Setup.exe) bastan sona derler.

.DESCRIPTION
    Adimlar:
      1. forscord'u uretim kipinde derler (pnpm build --standalone)   [-SkipAppBuild ile atlanir]
         Kaynak kodu baglantilari icin depo adresi: -Repo, forscord_repo ortam degiskeni veya "origin" uzak deposu.
         Adres bulunamazsa uydurulmaz; baglantilar gosterilmez. Yayin derlemesinde (-Release) adres zorunludur.
      2. Logodan cok cozunurluklu ICO uretir (yoksa)
      3. .NET SDK'yi bulur; yoksa kullanici dizinine kurar (yonetici izni gerekmez)
      4. Yuk paketini (patcher/preload/renderer + LICENSE + SHA-256 listesi) hazirlar
      5. WPF kurulum sihirbazini derler ve dist\forscord-Setup.exe olarak yazar
      6. Dosya ozelliklerini (ProductName, FileDescription, OriginalFilename) dogrular

    Gereksinimler: Windows 10/11, Node.js 22+, pnpm, Python 3 + Pillow (yalnizca ICO yoksa).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
    powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1 -SkipAppBuild
    powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1 -Release -Repo sahip/depo
#>
[CmdletBinding()]
param(
    [switch]$SkipAppBuild,
    [string]$OutDir,
    [string]$Repo,
    [switch]$Release
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
if (-not $OutDir) { $OutDir = Join-Path $root 'dist' }

function Step($msg) { Write-Host ""; Write-Host (">> " + $msg) -ForegroundColor Magenta }
function Fail($msg) { Write-Host ("HATA: " + $msg) -ForegroundColor Red; exit 1 }
function Check-Exit($what) { if ($LASTEXITCODE -ne 0) { Fail ($what + " basarisiz oldu (cikis kodu " + $LASTEXITCODE + ")") } }

$pkg = Get-Content (Join-Path $root 'package.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$version = $pkg.version
Write-Host ("forscord surumu: " + $version)

# Kaynak kodu deposu ("sahip/depo"): -Repo > forscord_repo > "origin" uzak deposu. Asla uydurulmaz.
function Resolve-Repo {
    $r = $Repo
    if (-not $r) { $r = $env:forscord_repo }
    if (-not $r) {
        try { $r = (& git -C $root remote get-url origin 2>$null) } catch { $r = $null }
    }
    if (-not $r) { return '' }
    $r = ($r | Select-Object -First 1).ToString().Trim()
    $r = $r -replace '^https?://github\.com/', '' -replace '^git@github\.com:', '' -replace '\.git$', '' -replace '/+$', ''
    if ($r -match '^[\w.-]+/[\w.-]+$') { return $r }
    return ''
}
$sourceRepo = Resolve-Repo
if ($sourceRepo) { Write-Host ("kaynak kodu deposu: https://github.com/" + $sourceRepo) }
else { Write-Host "kaynak kodu deposu: tanimli degil (baglantilar gosterilmeyecek)" -ForegroundColor Yellow }
if ($Release) {
    if (-not $sourceRepo) { Fail "Yayin derlemesi icin kaynak kodu deposu gerekli: -Repo sahip/depo, forscord_repo veya 'origin' uzak deposu. GPL-3.0 geregi dagitilan surume karsilik gelen kaynak kodunun adresi verilmelidir." }
    if ($SkipAppBuild) { Fail "-Release ile -SkipAppBuild birlikte kullanilamaz: uygulama, depo adresi gomulerek yeniden derlenmelidir." }
}
$env:forscord_repo = $sourceRepo

# 1) forscord'u derle -------------------------------------------------------------------------
if (-not $SkipAppBuild) {
    Step "forscord derleniyor (pnpm build --standalone)"
    Push-Location $root
    try {
        if (-not (Test-Path (Join-Path $root 'node_modules'))) {
            pnpm install --frozen-lockfile
            Check-Exit "pnpm install"
        }
        pnpm build --standalone
        Check-Exit "pnpm build"
    } finally { Pop-Location }
}

$distSrc = Join-Path $root 'dist'
$payloadFiles = @('patcher.js', 'preload.js', 'renderer.js', 'renderer.css', 'patcher.js.LEGAL.txt', 'renderer.js.LEGAL.txt')
foreach ($f in $payloadFiles) {
    if (-not (Test-Path (Join-Path $distSrc $f))) { Fail ("dist\" + $f + " bulunamadi. Once 'pnpm build --standalone' calistirin.") }
}
$head = (Get-Content (Join-Path $distSrc 'renderer.js') -TotalCount 4) -join "`n"
if ($head -notmatch 'Standalone: true') { Fail "dist\renderer.js 'standalone' kipinde derlenmemis. 'pnpm build --standalone' kullanin." }
$maxLine = (Get-Content (Join-Path $distSrc 'renderer.js') -TotalCount 40 | Measure-Object -Property Length -Maximum).Maximum
if ($maxLine -lt 10000) { Fail "dist\renderer.js kucultulmemis (dev) derleme gorunuyor. Uretim derlemesi gerekir: pnpm build --standalone" }

# 2) ICO ---------------------------------------------------------------------------------------
$assets = Join-Path $here 'Assets'
$ico = Join-Path $assets 'forscord.ico'
if (-not (Test-Path $ico) -or -not (Test-Path (Join-Path $assets 'logo.png'))) {
    Step "Logodan ICO uretiliyor"
    $py = Get-Command python -ErrorAction SilentlyContinue
    if (-not $py) { Fail "ICO yok ve Python bulunamadi. Python 3 + Pillow kurun veya hazir Assets\forscord.ico dosyasini koyun." }
    & python -I (Join-Path $here 'tools\make-ico.py') (Join-Path $assets 'logo-source.png') $ico (Join-Path $assets 'logo.png')
    Check-Exit "ICO uretimi"
}

# 3) .NET SDK ----------------------------------------------------------------------------------
function Find-Dotnet {
    $cands = @()
    $c = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($c) { $cands += $c.Source }
    $cands += (Join-Path $env:LOCALAPPDATA 'forscord-build\dotnet\dotnet.exe')
    foreach ($d in $cands) {
        if (Test-Path $d) {
            $sdks = & $d --list-sdks 2>$null
            if ($sdks | Where-Object { $_ -match '^(8|9|10)\.' }) { return $d }
        }
    }
    return $null
}
$dotnet = Find-Dotnet
if (-not $dotnet) {
    Step ".NET SDK kuruluyor (kullanici dizinine, yonetici izni gerekmez)"
    $dl = Join-Path $env:LOCALAPPDATA 'forscord-build\dl'
    New-Item -ItemType Directory -Force $dl | Out-Null
    $script = Join-Path $dl 'dotnet-install.ps1'
    Invoke-WebRequest -UseBasicParsing -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $script
    & $script -Channel 8.0 -InstallDir (Join-Path $env:LOCALAPPDATA 'forscord-build\dotnet') -NoPath
    $dotnet = Find-Dotnet
    if (-not $dotnet) { Fail ".NET SDK kurulamadi." }
}
Write-Host ("dotnet: " + $dotnet)
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

# 4) Yuk paketi ----------------------------------------------------------------------------------
Step "Yuk paketi hazirlaniyor"
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$payloadDir = Join-Path $here 'payload'
New-Item -ItemType Directory -Force $payloadDir | Out-Null
$zipPath = Join-Path $payloadDir 'payload.zip'
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

$entries = @()
foreach ($f in $payloadFiles) { $entries += , @($f, (Join-Path $distSrc $f)) }
$entries += , @('LICENSE', (Join-Path $root 'LICENSE'))

$utf8 = New-Object System.Text.UTF8Encoding($false)
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    $sums = New-Object System.Text.StringBuilder
    foreach ($e in $entries) {
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $e[1], $e[0], 'Optimal')
        $h = (Get-FileHash -Algorithm SHA256 -Path $e[1]).Hash.ToLowerInvariant()
        [void]$sums.Append($h + ' *' + $e[0] + "`n")
    }
    $meta = @(@('VERSION', $version), @('SHA256SUMS.txt', $sums.ToString()))
    if ($sourceRepo) { $meta += , @('SOURCE', ('https://github.com/' + $sourceRepo)) }
    foreach ($pair in $meta) {
        $entry = $zip.CreateEntry($pair[0], 'Optimal')
        $sw = New-Object System.IO.StreamWriter($entry.Open(), $utf8)
        $sw.Write($pair[1])
        $sw.Dispose()
    }
} finally { $zip.Dispose() }
Write-Host ("payload.zip: {0:N0} bayt" -f (Get-Item $zipPath).Length)

# 5) Derleme -------------------------------------------------------------------------------------
Step "Kurulum sihirbazi derleniyor"
$buildOut = Join-Path $here 'out\release'
if (Test-Path $buildOut) { Remove-Item $buildOut -Recurse -Force }
& $dotnet build (Join-Path $here 'forscord.Setup.csproj') -c Release --no-incremental "-p:Version=$version" -o $buildOut
Check-Exit "dotnet build"

$built = Join-Path $buildOut 'forscord-Setup.exe'
if (-not (Test-Path $built)) { Fail "forscord-Setup.exe uretilemedi." }
New-Item -ItemType Directory -Force $OutDir | Out-Null
$target = Join-Path $OutDir 'forscord-Setup.exe'
Copy-Item $built $target -Force

# 6) Dogrulama -----------------------------------------------------------------------------------
Step "Dogrulama"
$fi = (Get-Item $target).VersionInfo
$expected = @{
    ProductName      = 'forscord'
    FileDescription  = "forscord Kurulum Sihirbaz" + [char]0x0131
    OriginalFilename = 'forscord-Setup.exe'
}
$ok = $true
foreach ($k in $expected.Keys) {
    $actual = $fi.$k
    if ($actual -ne $expected[$k]) { Write-Host ("  [X] {0}: beklenen '{1}', bulunan '{2}'" -f $k, $expected[$k], $actual) -ForegroundColor Red; $ok = $false }
    else { Write-Host ("  [OK] {0} = {1}" -f $k, $actual) -ForegroundColor Green }
}
Add-Type -AssemblyName System.Drawing
$icon = [System.Drawing.Icon]::ExtractAssociatedIcon($target)
if ($icon) { Write-Host ("  [OK] exe simgesi okunuyor ({0}x{1})" -f $icon.Width, $icon.Height) -ForegroundColor Green } else { $ok = $false }
if (-not $ok) { Fail "Dogrulama basarisiz." }

$hash = (Get-FileHash -Algorithm SHA256 -Path $target).Hash
Write-Host ""
Write-Host ("Hazir: " + $target) -ForegroundColor Green
Write-Host ("Boyut : {0:N0} bayt" -f (Get-Item $target).Length)
Write-Host ("SHA256: " + $hash)
