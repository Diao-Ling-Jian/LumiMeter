[CmdletBinding()]
param([switch]$Test,[switch]$Screenshots,[switch]$Package)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $csc)) { throw 'Install .NET Framework 4.8 on a Windows x64 system.' }
    $output = 'build\current'
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    $sources = @(Get-ChildItem -Path Source -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
    $options = @('/nologo','/codepage:65001','/platform:x64','/optimize+','/warn:4','/warnaserror+','/r:System.Web.Extensions.dll')
    $wpf=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
    $options += @("/r:$wpf\UIAutomationClient.dll","/r:$wpf\UIAutomationTypes.dll","/r:$wpf\WindowsBase.dll",'/resource:levelup.wav,levelup.wav','/resource:Source/Buddy.png,Buddy.png','/resource:Source/Lumi.wav,Lumi.wav')
    & $csc @options /target:winexe /win32icon:Source\LumiMeter.ico "/out:$output\LumiMeter.exe" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
    $listenerOptions = @($options | Where-Object { $_ -notlike '/resource:*' })
    & $csc @listenerOptions /target:winexe /define:STANDBY /main:LumiMeter.ExitWatch /win32icon:Source\LumiMeter.ico "/out:$output\LumiStandby.exe" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Standby compilation failed.' }
    $version = (Get-Item -LiteralPath "$output\LumiMeter.exe").VersionInfo.ProductVersion
    if ($Test -or $Screenshots -or $Package) {
        & $csc @options /target:exe /win32icon:Source\LumiMeter.ico /main:Smoke "/out:$output\Smoke.exe" @sources Tests\Smoke.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
        if ($Screenshots) { & "$output\Smoke.exe" docs\images } else { & "$output\Smoke.exe" }
        if ($LASTEXITCODE -ne 0) { throw 'Smoke tests failed.' }
    }
    if ($Package) {
        $archive = "build\LumiMeter-$version-win-x64.zip"
        Compress-Archive -LiteralPath "$output\LumiMeter.exe","$output\LumiStandby.exe",'docs\使用说明.txt','CHANGELOG.md','SECURITY.md','Source/Buddy.png','Source/Lumi.wav' -DestinationPath $archive -Force
        $digest = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
        "$digest  $(Split-Path -Leaf $archive)" | Set-Content -LiteralPath "$archive.sha256" -Encoding ascii
        Write-Output $archive
    }
} finally { Pop-Location }
