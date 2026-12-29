# Build the two add-ons against a verified, unmodified PCL 2.99.2.0 host.
param(
    [string]$OfficialZip,
    [string]$HarmonyZip,
    [string]$Output = (Join-Path $PSScriptRoot '..\PCL-Hopper235-2.99.2.0-r2-win.zip')
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$exe = 'Plain Craft Launcher 2.exe'
$stage = Join-Path ([IO.Path]::GetTempPath()) ("PCL-Pack-" + [Guid]::NewGuid().ToString('N'))
$payload = Join-Path $stage 'package'
function Assert-ArchiveHash([string]$File, [string]$Expected) {
    if ((Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $Expected) {
        throw "Unexpected SHA-256 for $File"
    }
}
$null = New-Item -ItemType Directory -Path "$payload\plugins"
try {
    if (!$OfficialZip) {
        $name = '最新正式版.zip'
        $OfficialZip = Join-Path $repo $name
        if (!(Test-Path -LiteralPath $OfficialZip)) {
            $OfficialZip = Join-Path $stage 'official.zip'
            $url = 'https://raw.githubusercontent.com/Meloong-Git/PCL/7076393d4d9b1181e6f0fc17b53dd076d308192d/' + [Uri]::EscapeDataString($name)
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $OfficialZip
        }
    }
    Assert-ArchiveHash $OfficialZip '94222dad42a1027a12cbb290f6e75dd4359bcda5630d78b06253c593b22c8a85'
    Expand-Archive -LiteralPath $OfficialZip -DestinationPath "$stage\official"
    Assert-ArchiveHash "$stage\official\$exe" '8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985'
    Copy-Item -LiteralPath "$stage\official\$exe" -Destination $payload
    Copy-Item -LiteralPath "$PSScriptRoot\Host.config" -Destination "$payload\$exe.config"

    if (!$HarmonyZip) {
        $HarmonyZip = Join-Path $stage 'PCL-Harmony.zip'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/Gu-ZT/PCL-Harmony/releases/download/v1.0.2/PCL-Harmony.zip' -OutFile $HarmonyZip
    }
    Assert-ArchiveHash $HarmonyZip 'd72ae99d4e731ee2a24f00fc78e7dfda9a1527aae7e4ae8fe26c7cc1fc71fcd1'
    Expand-Archive -LiteralPath $HarmonyZip -DestinationPath "$stage\loader"
    foreach ($dll in '0Harmony.dll','PclHarmony.dll','PclHarmony.Contract.dll') {
        Copy-Item -LiteralPath "$stage\loader\libs\official\$dll" -Destination $payload
    }

    # Only ship the extensions. The host already embeds PCLCS and its dependencies.
    & dotnet build "$PSScriptRoot\Mods\HopperMods.vbproj" -c Release "-p:HostDir=$payload"
    if ($LASTEXITCODE -ne 0) { throw 'HopperMods build failed.' }
    Copy-Item -LiteralPath "$PSScriptRoot\Mods\bin\Release\net48\HopperMods.dll" -Destination $payload
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library /optimize+ /codepage:65001 @(
        "/out:$payload\HopperExtensions.dll"
        "/reference:$payload\HopperMods.dll"
        "/reference:$payload\0Harmony.dll"
        "/reference:$payload\PclHarmony.dll"
        "$PSScriptRoot\Entry.cs"
        "$PSScriptRoot\Plugin.cs"
    )
    if ($LASTEXITCODE -ne 0) { throw 'HopperExtensions build failed.' }

    Copy-Item -LiteralPath "$repo\README.md", "$repo\LICENCE", "$PSScriptRoot\Harmony-LICENSE.txt" -Destination $payload
    Copy-Item -LiteralPath "$stage\loader\LICENSE" -Destination "$payload\PCL-Harmony-LICENSE.txt"
    Copy-Item -LiteralPath "$repo\MeloongCore\LICENSE.txt" -Destination "$payload\MeloongCore-LICENSE.txt"
    # ZipFile also preserves the empty directory for optional plugins.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Compression.ZipFile]::CreateFromDirectory($payload, $destination)
    Get-FileHash -LiteralPath $Output -Algorithm SHA256
} finally {
    $expected = [IO.Path]::GetFullPath($stage)
    if ((Resolve-Path -LiteralPath $stage).ProviderPath -eq $expected -and
        [IO.Path]::GetDirectoryName($expected) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and
        !(Get-ChildItem -LiteralPath $stage -Force -Recurse -Attributes ReparsePoint)) {
        Remove-Item -LiteralPath $expected -Recurse -Force
    }
}
