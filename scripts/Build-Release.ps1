$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$release = Join-Path $root 'release'
$meta = Get-Content (Join-Path $release 'version.json') -Raw | ConvertFrom-Json
$version = [string]$meta.version
$label = [string]$meta.label
if ($version -notmatch '^\d+\.\d+\.\d+$' -or $label -notmatch '^\d+\.\d+(\.\d+)?$') { throw 'Invalid release version or label.' }
$normalizedLabel = if ($label -match '^\d+\.\d+$') { "$label.0" } else { $label }
if ([version]$version -ne [version]$normalizedLabel) { throw 'Release label and version differ.' }
$project = Join-Path $root 'src/RomSelect.csproj'
[xml]$xml = Get-Content $project -Raw
if ($xml.Project.PropertyGroup.Version -ne $version) { throw 'Project and release versions differ.' }
if ((Get-Content (Join-Path $root 'src/Updater.cs') -Raw) -notmatch ('CurrentVersion="' + [regex]::Escape($version) + '"')) { throw 'Updater version does not match release version.' }

$work = Join-Path ([System.IO.Path]::GetTempPath()) ("RomSelect-build-" + [guid]::NewGuid().ToString('N'))
$publish = Join-Path $work 'publish'
$package = Join-Path $work 'package'
$dist = Join-Path $root 'dist'
if (Test-Path $dist) { throw 'dist already exists; use a clean checkout.' }
New-Item -ItemType Directory -Path $publish,$package,$dist | Out-Null
try {
    & dotnet publish $project -c Release -r win-x64 --self-contained true -o $publish
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed: $LASTEXITCODE" }
    $exe = Get-Item (Join-Path $publish 'RomSelect.exe')
    if ($exe.VersionInfo.ProductName -ne 'RomSelect' -or ([version]$exe.VersionInfo.FileVersion).ToString(3) -ne $version) { throw 'Executable identity or version invalid.' }
    $sha = (Get-FileHash $exe.FullName -Algorithm SHA256).Hash
    Copy-Item $exe.FullName (Join-Path $package 'RomSelect.exe')
    Copy-Item $exe.FullName (Join-Path $dist "RomSelect_Setup_$label.exe")
    @{app='RomSelect';version=$version;sha256=$sha;size=$exe.Length} | ConvertTo-Json | Set-Content (Join-Path $package 'RomSelect.update.json') -Encoding utf8NoBOM
    foreach ($name in @('LICENSE.txt','LISEZMOI.txt','README.en.txt')) { Copy-Item (Join-Path $release $name) $package }
    Copy-Item (Join-Path $release 'notices/*') $package
    # Preserve the previous update ZIP structure, excluding build output.
    foreach ($folder in @(@{Name='Source';Path='src'},@{Name='Tests';Path='tests'})) {
      $target = Join-Path $package $folder.Name
      $base = Join-Path $root $folder.Path
      New-Item -ItemType Directory -Path $target | Out-Null
      foreach ($file in (Get-ChildItem $base -Recurse -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })) {
        $relative = [System.IO.Path]::GetRelativePath($base,$file.FullName)
        $dest = Join-Path $target $relative
        [System.IO.Directory]::CreateDirectory((Split-Path $dest -Parent)) | Out-Null
        Copy-Item $file.FullName $dest
      }
    }
    # The exported source has the historic Source/Tests layout.
    $packTestProject = Join-Path $package 'Tests/Tests.csproj'
    (Get-Content $packTestProject -Raw).Replace('../src/','../Source/') | Set-Content $packTestProject -Encoding utf8NoBOM
    $zip = Join-Path $dist "RomSelect_Update_$label.zip"
    [System.IO.Compression.ZipFile]::CreateFromDirectory($package,$zip,[System.IO.Compression.CompressionLevel]::Optimal,$false)
    Copy-Item (Join-Path $release 'LISEZMOI.txt') (Join-Path $dist "LISEZMOI_RomSelect_$label.txt")
    # The previous updater must validate the candidate, including its PE structure.
    & dotnet run --project (Join-Path $root 'tests/Tests.csproj') -c Release -- $zip $version
    if ($LASTEXITCODE -ne 0) { throw "Compatibility tests failed: $LASTEXITCODE" }
    Get-ChildItem $dist -File | Sort-Object Name | ForEach-Object {
      "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"
    } | Set-Content (Join-Path $dist 'SHA256SUMS.txt') -Encoding utf8NoBOM
    Write-Host "Release $version built and validated."
} finally {
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
}
