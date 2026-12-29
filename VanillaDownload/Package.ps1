# Run after building the Release configuration. Only package files on this allowlist.
param(
    [string]$HarmonyZip,
    [string]$Output = (Join-Path $PSScriptRoot '..\PCL-Hopper235-2.99.2.0-r1-win.zip')
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$exe = 'Plain Craft Launcher 2.exe'
$bin = Join-Path $repo 'Plain Craft Launcher 2\bin'
$sha256 = 'd72ae99d4e731ee2a24f00fc78e7dfda9a1527aae7e4ae8fe26c7cc1fc71fcd1'
$stage = Join-Path ([IO.Path]::GetTempPath()) ("PCL-Pack-" + [Guid]::NewGuid().ToString('N'))
$payload = Join-Path $stage 'package'
$null = New-Item -ItemType Directory -Path "$payload\plugins"
try {
    if (!$HarmonyZip) {
        $HarmonyZip = Join-Path $stage 'PCL-Harmony.zip'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/Gu-ZT/PCL-Harmony/releases/download/v1.0.2/PCL-Harmony.zip' -OutFile $HarmonyZip
    }
    if ((Get-FileHash -LiteralPath $HarmonyZip -Algorithm SHA256).Hash -ne $sha256) {
        throw 'Expected the original PCL-Harmony v1.0.2 release archive.'
    }
    Expand-Archive -LiteralPath $HarmonyZip -DestinationPath "$stage\loader"
    foreach ($dll in '0Harmony.dll','PclHarmony.dll','PclHarmony.Contract.dll') {
        Copy-Item -LiteralPath "$stage\loader\libs\official\$dll" -Destination $payload
    }

    Copy-Item -LiteralPath "$bin\$exe", "$repo\README.md", "$repo\LICENCE", "$PSScriptRoot\Harmony-LICENSE.txt" -Destination $payload
    Copy-Item -LiteralPath "$stage\loader\LICENSE" -Destination "$payload\PCL-Harmony-LICENSE.txt"
    Copy-Item -LiteralPath "$repo\MeloongCore\LICENSE.txt" -Destination "$payload\MeloongCore-LICENSE.txt"

    # Keep the launcher's binding redirects and configure the loader only in the ZIP.
    [xml]$config = Get-Content -Raw -LiteralPath "$bin\$exe.config"
    $config.configuration.startup.supportedRuntime.sku = '.NETFramework,Version=v4.8'
    foreach ($item in @{
        appDomainManagerAssembly = 'PclHarmony'
        appDomainManagerType = 'PclHarmony.Entry'
        AppContextSwitchOverrides = 'Switch.System.IO.UseLegacyPathHandling=false;Switch.System.IO.BlockLongPaths=false'
    }.GetEnumerator()) {
        $node = $config.CreateElement($item.Key)
        $node.SetAttribute('value', $item.Value)
        $null = $config.configuration.runtime.AppendChild($node)
    }
    $config.Save("$payload\$exe.config")

    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library /optimize+ /codepage:65001 @(
        "/out:$payload\plugins\VanillaDownload.dll"
        "/reference:$payload\0Harmony.dll"
        "/reference:$payload\PclHarmony.dll"
        "$PSScriptRoot\Plugin.cs"
    )
    if ($LASTEXITCODE -ne 0) { throw 'VanillaDownload build failed.' }
    Compress-Archive -Path "$payload\*" -DestinationPath $Output -CompressionLevel Optimal
    Get-FileHash -LiteralPath $Output -Algorithm SHA256
} finally {
    $expected = [IO.Path]::GetFullPath($stage)
    if ((Resolve-Path -LiteralPath $stage).ProviderPath -eq $expected -and
        [IO.Path]::GetDirectoryName($expected) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and
        !(Get-ChildItem -LiteralPath $stage -Force -Recurse -Attributes ReparsePoint)) {
        Remove-Item -LiteralPath $expected -Recurse -Force
    }
}
