# Compile le mod et l'application.
#   .\build.ps1                       dossier « dist », pour cet ordinateur
#   .\build.ps1 -Release              installateur et version portable, dans « release »
#   .\build.ps1 -GameDir "D:\...\Sons Of The Forest"
#   .\build.ps1 -Dev                  ajoute les actions de test au mod
# Il faut le SDK .NET 10, et le jeu avec RedLoader déjà lancé une fois
# (c'est lui qui fabrique les fichiers contre lesquels le mod est compilé).
param([string]$GameDir = '', [switch]$Dev, [switch]$Release)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Find-Game {
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { $steam = (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -ErrorAction SilentlyContinue).InstallPath }
    if (-not $steam) { return '' }
    $libs = @($steam)
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path $vdf) {
        $libs += [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value.Replace('\\', '\') }
    }
    foreach ($l in $libs) {
        $d = Join-Path $l 'steamapps\common\Sons Of The Forest'
        if (Test-Path (Join-Path $d 'SonsOfTheForest.exe')) { return $d }
    }
    return ''
}

function Find-Iscc {
    foreach ($d in @("$env:LOCALAPPDATA\Programs", ${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
        $f = Join-Path $d 'Inno Setup 6\ISCC.exe'
        if (Test-Path $f) { return $f }
    }
    throw 'Inno Setup 6.7 est introuvable : https://jrsoftware.org/isdl.php'
}

function Reset-Dir([string]$d) {
    if (Test-Path $d) { Remove-Item $d -Recurse -Force }
    New-Item -ItemType Directory -Force $d | Out-Null
}

# Le mod et les licences, à côté de l'application.
function Add-Payload([string]$d) {
    New-Item -ItemType Directory -Force "$d\mod" | Out-Null
    Copy-Item src\SonsOfTheForestTrainer.Mod\bin\Release\net6.0\SonsOfTheForestTrainer.dll "$d\mod\" -Force
    Copy-Item src\SonsOfTheForestTrainer.Mod\manifest.json "$d\mod\" -Force
    Remove-Item "$d\*.xml", "$d\*.pdb" -ErrorAction SilentlyContinue
}

function Add-Licenses([string]$d) {
    New-Item -ItemType Directory -Force "$d\licences" | Out-Null
    Copy-Item LICENSE "$d\licences\Sons Of The Forest Trainer.txt"
    Copy-Item installer\THIRD-PARTY-NOTICES.txt "$d\licences\"
    # Avis du moteur .NET livré avec l'application.
    $pack = Get-ChildItem "$env:USERPROFILE\.nuget\packages\microsoft.netcore.app.runtime.win-x64" -Directory -ErrorAction SilentlyContinue |
        Where-Object Name -like '10.*' | Sort-Object { [version]$_.Name } | Select-Object -Last 1
    if ($pack) {
        Copy-Item "$($pack.FullName)\LICENSE.TXT" "$d\licences\Microsoft .NET.txt"
        Copy-Item "$($pack.FullName)\THIRD-PARTY-NOTICES.TXT" "$d\licences\Microsoft .NET, composants.txt"
    }
}

function Publish-App([string]$out, [string[]]$options) {
    dotnet publish src\SonsOfTheForestTrainer.App -c Release -r win-x64 -v q -nologo -o $out @options
    if ($LASTEXITCODE) { throw "Échec de la compilation de l'application" }
}

# ── Mod ──────────────────────────────────────────────────────────
if (-not $GameDir) { $GameDir = $env:SOTF_DIR }
if (-not $GameDir) { $GameDir = Find-Game }
if (-not $GameDir) { throw 'Jeu introuvable : indique-le avec -GameDir "D:\...\Sons Of The Forest".' }
if (-not (Test-Path (Join-Path $GameDir '_Redloader\Game'))) { throw "RedLoader n'a pas encore préparé ses fichiers : lance le jeu une fois avec RedLoader." }
if ($Dev -and $Release) { throw 'Une version publique ne contient pas les actions de test : retire -Dev.' }
$extra = @("-p:GameDir=$GameDir")
if ($Dev) { $extra += '-p:Dev=true' }
dotnet build src\SonsOfTheForestTrainer.Mod -c Release -v q -nologo --no-incremental @extra
if ($LASTEXITCODE) { throw 'Échec de la compilation du mod' }

# ── Cet ordinateur ───────────────────────────────────────────────
if (-not $Release) {
    Reset-Dir dist
    Publish-App dist @('--self-contained', 'false', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true')
    Add-Payload dist
    Write-Host 'Prêt : dist\SonsOfTheForestTrainer.exe'
    return
}

# ── Version publique ─────────────────────────────────────────────
$version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version
Reset-Dir release

# Installateur : .NET est inclus, rien d'autre à installer.
Publish-App release\app @('--self-contained', 'true')
Add-Payload release\app
Add-Licenses release\app
& (Find-Iscc) /Qp "/DAppVersion=$version" installer\SonsOfTheForestTrainer.iss
if ($LASTEXITCODE) { throw "Échec de la compilation de l'installateur" }

# Version portable : un seul programme, sans installation.
$port = 'release\portable\Sons Of The Forest Trainer'
Publish-App $port @('--self-contained', 'true', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:EnableCompressionInSingleFile=true')
Add-Payload $port
Add-Licenses $port
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory("$PSScriptRoot\release\portable", "$PSScriptRoot\release\Sons-Of-The-Forest-Trainer-$version-portable.zip", 'Optimal', $false)

Get-ChildItem release -File | ForEach-Object {
    '{0}  {1}  ({2:N1} Mo)' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower(), $_.Name, ($_.Length / 1MB)
}
