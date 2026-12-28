<#
  Build the API, website, migrations and demo-data generator, and run them on your own Linux server.
  Setup: copy settings.example.json to settings.json and edit it. See README.md in this folder.

    .\deploy\deploy.ps1                  build, upload and (re)start
    .\deploy\deploy.ps1 -Action seed     load demo data into an empty database
    .\deploy\deploy.ps1 -Action reset    DELETE the database, then start again with fresh demo data
    .\deploy\deploy.ps1 -Action status   show the containers
    .\deploy\deploy.ps1 -Action logs     show recent logs
    .\deploy\deploy.ps1 -Action package  build into deploy\out only; nothing is uploaded
#>
param(
    [ValidateSet('deploy', 'seed', 'reset', 'status', 'logs', 'package')]
    [string]$Action = 'deploy'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $PSScriptRoot 'out'

function Invoke-Checked([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed (exit code $LASTEXITCODE)." }
}

$settingsFile = Join-Path $PSScriptRoot 'settings.json'
if (-not (Test-Path $settingsFile)) {
    if ($Action -ne 'package') { throw 'deploy\settings.json is missing. Copy settings.example.json to settings.json and edit it.' }
    $settingsFile = Join-Path $PSScriptRoot 'settings.example.json'
}
$settings = Get-Content -Raw $settingsFile | ConvertFrom-Json

$dir = $settings.remoteDir
# The script deletes folders inside remoteDir, so it must be a plain folder name in the server user's home.
if ($dir -notmatch '^[A-Za-z0-9_-]+$') { throw 'remoteDir must be a simple folder name (letters, numbers, - and _).' }

$ssh = @('-o', 'ConnectTimeout=20', '-o', 'StrictHostKeyChecking=accept-new')
if ($settings.sshKey) { $ssh += @('-i', $settings.sshKey) }

function Invoke-Server([string]$Command) { Invoke-Checked 'ssh' ($ssh + @($settings.server, $Command)) }

if ($Action -in 'seed', 'status', 'logs') {
    Invoke-Server "bash $dir/server.sh $Action"
    return
}
if ($Action -eq 'reset') {
    if ((Read-Host "This DELETES all data on $($settings.server). Type YES to continue") -cne 'YES') { return }
    Invoke-Server "bash $dir/server.sh reset"
    return
}

# --- build ---------------------------------------------------------------
if (Test-Path $out) { Remove-Item -Recurse -Force $out }
New-Item -ItemType Directory -Force $out | Out-Null

Push-Location (Join-Path $root 'src')
try {
    $projects = @{ api = 'WebsiteApi'; migrations = 'DataStorage.Migrations'; seed = 'MockData.TestHarness' }
    foreach ($name in $projects.Keys) {
        $project = "Nullref.ShiftMarketplace.$($projects[$name])"
        Invoke-Checked 'dotnet' @('publish', "$project\$project.csproj", '-c', 'Release', '-o', (Join-Path $out $name))
        # Local settings files must never reach the server.
        foreach ($local in 'appsettings.development*.json', 'appsettings.release.json') {
            Get-ChildItem (Join-Path $out $name) -Filter $local | Remove-Item
        }
    }

    Set-Location 'Nullref.ShiftMarketplace.Website'
    Invoke-Checked 'npm' @('ci')
    $env:VITE_DEMO_LOGIN = "$($settings.demoLogin)".ToLower()
    Invoke-Checked 'npm' @('run', 'build')
    Copy-Item -Recurse 'dist' (Join-Path $out 'web')
}
finally {
    Remove-Item Env:VITE_DEMO_LOGIN -ErrorAction SilentlyContinue
    Pop-Location
}

# Server files, written with Unix line endings.
foreach ($file in 'docker-compose.yml', 'Caddyfile', 'server.sh', 'Dockerfile.api', 'Dockerfile.migrations', 'Dockerfile.seed') {
    $text = (Get-Content -Raw (Join-Path $PSScriptRoot $file)) -replace "`r`n", "`n"
    [IO.File]::WriteAllText((Join-Path $out $file), $text)
}
if ($settings.domain) {
    $address = $settings.domain
    $url = "https://$($settings.domain)"
}
else {
    $address = ':80'
    $url = "http://$($settings.server.Split('@')[-1])"
}
[IO.File]::WriteAllText((Join-Path $out 'site.env'), "SITE_ADDRESS=$address`nPUBLIC_URL=$url`n")

if ($Action -eq 'package') {
    Write-Host "Built into $out"
    return
}

# --- upload and start ----------------------------------------------------
$bundle = Join-Path $PSScriptRoot 'bundle.tar.gz'
Invoke-Checked 'tar' @('-czf', $bundle, '-C', $out, '.')
try {
    Invoke-Checked 'scp' ($ssh + @($bundle, "$($settings.server):$dir.tar.gz"))
}
finally {
    Remove-Item $bundle -ErrorAction SilentlyContinue
}
Invoke-Server "mkdir -p $dir && cd $dir && rm -rf api migrations seed web && tar -xzf ../$dir.tar.gz && rm ../$dir.tar.gz && bash server.sh up"
Write-Host "Done. Open $url"
