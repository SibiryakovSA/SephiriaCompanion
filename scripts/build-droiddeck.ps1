param([Parameter(Mandatory)][string]$GameDirectory)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $env:DOTNET_CLI_HOME = "$PWD/tools/dotnet-home"
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $dotnet = if (Test-Path tools/dotnet/dotnet.exe) { "$PWD/tools/dotnet/dotnet.exe" } else { 'dotnet' }
    & $dotnet build droiddeck/DroidDeck.csproj -c Release "-p:SephiriaGameDir=$GameDirectory" --nologo
    if ($LASTEXITCODE) { throw 'DroidDeck AddOn build failed' }
    $version = (Get-Content mod/metadata.json -Raw | ConvertFrom-Json).modVersion
    $manifest = Get-Content droiddeck/companion.json -Raw | ConvertFrom-Json
    if ($manifest.version -ne $version) { throw 'DroidDeck version mismatch' }
    $stage = "$PWD/artifacts/deck-$([Guid]::NewGuid().ToString('N'))"
    $addon = "$stage/game/AddOns/SephiriaCompanion"
    $page = "$stage/page"
    New-Item -ItemType Directory -Path $page,$addon | Out-Null
    Copy-Item droiddeck/companion.json $stage
    Copy-Item mod/metadata.json,droiddeck/bin/Release/netstandard2.1/SephiriaCompanion.dll $addon
    Copy-Item web/*.js,web/style.css $page -Exclude api.js,dom.js
    Copy-Item web/dom.js "$page/common-dom.js"
    Copy-Item droiddeck/api.js,droiddeck/images.js,droiddeck/dom.js $page
    $html = (Get-Content web/index.html -Raw).Replace('href="/style.css"','href="./style.css"').Replace('<script type="module" src="/app.js">','<script src="/droiddeck/bridge.js"></script><script type="module" src="./app.js">')
    if (!$html.Contains('/droiddeck/bridge.js')) { throw 'Missing bridge' }
    Set-Content "$page/index.html" $html -Encoding utf8NoBOM
    Add-Content "$page/app.js" "window.addEventListener('deckConnected', () => { if (!connected && !paused) startConnection(); });"
    $target = "$PWD/artifacts/SephiriaCompanion-$version.ddcompanion"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,"$stage.ddcompanion")
    Move-Item -LiteralPath "$stage.ddcompanion" -Destination $target -Force
    Get-FileHash $target
} finally { Pop-Location }
