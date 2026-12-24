[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
function Invoke-ReleaseGit {
    & git @args
    if ($LASTEXITCODE -ne 0) { throw "git $args failed." }
}
Push-Location -LiteralPath $PSScriptRoot
try {
    if (Invoke-ReleaseGit status --porcelain) { throw 'Commit changes before packaging.' }
    $head = Invoke-ReleaseGit rev-parse HEAD
    & .\build.ps1 -Package
    $version = (Get-Item -LiteralPath 'build\current\LumiMeter.exe').VersionInfo.ProductVersion
    if ($version -notmatch '^\d+\.\d+(?:\.\d+)?(?:Pre-\d+)?$' -or
        (Invoke-ReleaseGit rev-parse --verify "refs/tags/$version^{commit}") -ne $head -or
        (Invoke-ReleaseGit rev-parse refs/heads/main) -ne $head) { throw 'Version, tag and main must match.' }

    $name = "LumiMeter-$version"
    $dest = Join-Path $PSScriptRoot "releases\$name"
    if (Test-Path -LiteralPath $dest) { throw "Release already exists: $dest" }
    $staging = Join-Path $PSScriptRoot ("build\release-" + [guid]::NewGuid().ToString('N'))
    $gitDir = Join-Path $staging 'LumiGit'
    $source = Join-Path $staging '源码'
    $win = Join-Path $staging 'win-x64'
    New-Item -ItemType Directory -Path $gitDir,$source,$win | Out-Null
    Copy-Item -LiteralPath "build\$name-win-x64.zip","build\$name-win-x64.zip.sha256" -Destination $win
    $zip = Join-Path $win "$name-win-x64.zip"
    if ((Get-FileHash -LiteralPath $zip).Hash -ne ((Get-Content -LiteralPath "$zip.sha256") -split ' ')[0]) {
        throw 'Windows checksum mismatch.'
    }
    Invoke-ReleaseGit archive --format=zip "--output=$source\$name-source.zip" $head
    $bundle = Join-Path $gitDir "$name.bundle"
    $repo = Join-Path $gitDir 'LumiMeter'
    Invoke-ReleaseGit bundle create $bundle --all
    Invoke-ReleaseGit bundle verify $bundle
    Invoke-ReleaseGit clone --quiet --branch main $bundle $repo
    $origin = Invoke-ReleaseGit remote get-url origin
    Invoke-ReleaseGit -C $repo remote set-url origin $origin
    $remoteHead = & git rev-parse --verify --quiet refs/remotes/origin/main
    if ($remoteHead) { Invoke-ReleaseGit -C $repo update-ref refs/remotes/origin/main $remoteHead }
    Invoke-ReleaseGit -C $repo fsck --full
    if ((Invoke-ReleaseGit -C $repo rev-parse HEAD) -ne $head -or
        !(Test-Path -LiteralPath "$repo\.github\workflows\windows.yml")) { throw 'Incomplete checkout.' }
    Copy-Item -LiteralPath 'build\current\LumiGit.exe' -Destination $gitDir
    & "$gitDir\LumiGit.exe" --status
    if ($LASTEXITCODE -ne 0) { throw 'LumiGit self-check failed.' }
    New-Item -ItemType Directory -Path 'releases' -Force | Out-Null
    $stagePath = (Resolve-Path -LiteralPath $staging).Path
    if ((Split-Path -Parent $stagePath) -ne "$PSScriptRoot\build" -or
        (Split-Path -Parent ([IO.Path]::GetFullPath($dest))) -ne "$PSScriptRoot\releases") { throw 'Invalid staging path.' }
    Move-Item -LiteralPath $stagePath -Destination $dest
    Write-Output $dest
} finally { Pop-Location }
