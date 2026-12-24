# Fetches the MediaPipe Unity plugin and keeps only what body tracking on Windows needs. Run it once after cloning,
# with Unity closed:
#   powershell -ExecutionPolicy Bypass -File tools\get-mediapipe.ps1
# To use a copy that has already been downloaded, add: -Archive <path to the .tgz>
param([string]$Archive)
$ErrorActionPreference = 'Stop'
$version = '0.16.3'
$sha256 = 'cc3e77a219e0b99618ae3be64c31a566197deedc69c1e136acf52d65d7cf2e79'
$name = 'com.github.homuler.mediapipe'
$unity = Join-Path (Split-Path $PSScriptRoot) 'unity'
$package = Join-Path $unity "Packages\$name"
$models = Join-Path $unity 'Assets\StreamingAssets\models'
if (Test-Path $package) { Write-Host "Already there: $package. Delete it first to fetch it again."; exit 0 }

$work = Join-Path ([IO.Path]::GetTempPath()) ("mediapipe-" + [guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null
try {
    if (-not $Archive) {
        $Archive = Join-Path $work 'plugin.tgz'
        Write-Host 'Downloading 290 MB...'
        (New-Object Net.WebClient).DownloadFile("https://github.com/homuler/MediaPipeUnityPlugin/releases/download/v$version/$name-$version.tgz", $Archive)
    }
    if ((Get-FileHash $Archive -Algorithm SHA256).Hash -ne $sha256) { throw 'The download is damaged, or is not the expected version.' }
    & "$env:SystemRoot\System32\tar.exe" -xzf $Archive -C $work
    if ($LASTEXITCODE -ne 0) { throw 'Could not unpack the download.' }

    $from = Join-Path $work 'package'
    # Its drawing helpers, which we do not use, are what need Unity's UI package.
    Get-ChildItem "$from\Runtime\Scripts\Unity" | Where-Object { $_.Name -notin 'Extension', 'Extension.meta' } | Remove-Item -Recurse
    foreach ($other in 'Android', 'iOS', 'libmediapipe_c.dylib', 'libmediapipe_c.so') {
        Remove-Item -Recurse "$from\Runtime\Plugins\$other", "$from\Runtime\Plugins\$other.meta"
    }
    New-Item -ItemType Directory -Force $models | Out-Null
    foreach ($size in 'lite', 'full', 'heavy') { Copy-Item "$from\PackageResources\MediaPipe\pose_landmarker_$size.bytes" $models }

    New-Item -ItemType Directory $package | Out-Null
    foreach ($keep in 'Runtime', 'Runtime.meta', 'LICENSE.md', 'LICENSE.md.meta', 'Third Party Notices.md', 'Third Party Notices.md.meta') {
        Move-Item "$from\$keep" $package
    }
    $json = "{`n  `"name`": `"$name`",`n  `"version`": `"$version`",`n  `"displayName`": `"MediaPipe Unity Plugin (trimmed)`",`n  `"unity`": `"2022.3`",`n  `"license`": `"MIT`"`n}`n"
    [IO.File]::WriteAllText("$package\package.json", $json)
    Write-Host "Done: $package"
}
finally { Remove-Item -Recurse -Force $work }
