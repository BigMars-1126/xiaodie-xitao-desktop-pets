# Rebuild the Windows x64 release. No package downloads, installation or registration.
[CmdletBinding()]
param(
    [string]$Compiler,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist')
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $Compiler) {
    $locator = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $locator) {
        $Compiler = & $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
}
if (-not $Compiler) { throw 'Install Visual Studio Build Tools with .NET desktop development, or pass -Compiler.' }
$Compiler = (Get-Item -LiteralPath $Compiler).FullName
$out = (New-Item -Path $OutputDirectory -ItemType Directory -Force).FullName
$scratch = (New-Item -ItemType Directory -Path (Join-Path $out ('build-' + [Guid]::NewGuid().ToString('N')))).FullName
$bundle = Join-Path $scratch 'portable'
$apps = (New-Item -ItemType Directory -Path (Join-Path $bundle 'pets') -Force).FullName

# Preserve the original deterministic assembly names of the two standalone builds.
foreach ($pet in 'Xiaodie','Xitao') {
    $bin = New-Item -ItemType Directory -Path (Join-Path $scratch $pet)
    $assembly = Join-Path $bin.FullName 'Duo.exe'
    & (Join-Path $PSScriptRoot "src\$pet\build.ps1") -Compiler $Compiler -Out $assembly | Out-Null
    Copy-Item -LiteralPath $assembly -Destination (Join-Path $apps "$pet.exe")
}
$icon = Join-Path $PSScriptRoot 'src\Xitao\Xitao.ico'
$launcher = Join-Path $bundle 'Start-Pets.exe'
& $Compiler /nologo /platform:x64 /target:winexe /optimize+ /deterministic+ /codepage:65001 /r:System.Windows.Forms.dll "/win32icon:$icon" "/out:$launcher" (Join-Path $PSScriptRoot 'src\Launcher\StartPets.cs')
if ($LASTEXITCODE -ne 0) { throw 'Launcher build failed.' }
$versions = @(Get-ChildItem -LiteralPath $bundle -Filter '*.exe' -File -Recurse | ForEach-Object { $_.VersionInfo.FileVersion } | Sort-Object -Unique)
if ($versions.Count -ne 1) { throw 'Component versions differ.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\QUICKSTART.txt') -Destination (Join-Path $bundle 'README.txt')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination (Join-Path $bundle 'LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ARTWORK.md') -Destination $bundle
Add-Type -AssemblyName System.IO.Compression.FileSystem
$name = 'Xiaodie-Xitao-Desktop-Pets-win-x64.zip'
$zip = Join-Path $scratch $name
[IO.Compression.ZipFile]::CreateFromDirectory($bundle, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$sum = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Copy-Item -LiteralPath $zip -Destination (Join-Path $out $name) -Force
[IO.File]::WriteAllText((Join-Path $out 'SHA256SUMS.txt'), "$sum  $name" + [Environment]::NewLine, [Text.Encoding]::ASCII)
Write-Output "Windows x64 $($versions[0])  $out\$name"
Write-Output "SHA256  $sum"
