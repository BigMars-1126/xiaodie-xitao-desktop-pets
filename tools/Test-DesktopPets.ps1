# Run from PowerShell on Windows x64 with VS Build Tools and OpenGL.
# Example: .\Test-DesktopPets.ps1 -Xitao .\src\Xitao -Xiaodie .\src\Xiaodie
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Xitao,
    [Parameter(Mandatory)][string]$Xiaodie,
    [string]$Compiler
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $Compiler) {
    $vswhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) {
        $Compiler = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
}
if (-not $Compiler) { throw 'Supply -Compiler with the path to Roslyn csc.exe.' }
$Compiler = (Get-Item -LiteralPath $Compiler).FullName
$pets = @(
    @{Name='Xitao'; Root=(Resolve-Path -LiteralPath $Xitao).Path; Art='Whale.png'; Label='whale'},
    @{Name='Xiaodie'; Root=(Resolve-Path -LiteralPath $Xiaodie).Path; Art='Xiaodie.png'; Label='girl'}
)

$run = New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ('run-' + [Guid]::NewGuid().ToString('N')))
$previousTemp = $env:TEMP
$previousTmp = $env:TMP
Push-Location -LiteralPath $run.FullName
try {
    $env:TEMP = $env:TMP = $run.FullName
    $common = @('/nologo','/optimize+','/platform:x64','/target:exe','/deterministic+','/codepage:65001')
    foreach ($pet in $pets) {
        $src = $pet.Root
        # Compile test entry points only. No window, status reader or startup hook.
        $duo = Get-Content -LiteralPath (Join-Path $src 'DuoTest.cs') -Raw -Encoding UTF8
        if ($duo -notmatch 'Guid\.NewGuid\(\)' -or $duo -notmatch 'Local\\DuoTest_' -or
            $duo -match 'new\s+DuoLink\s*\([^,()]+\)') {
            throw "Tests for $($pet.Name) must use private GUID channels."
        }
        $render = @('/unsafe','/define:POSE_TEST','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
        foreach ($file in 'GL.cs','Rig.cs','Stage.cs') { $render += (Join-Path $src $file) }
        $assets = @('vert.glsl,vert','frag.glsl,frag','Actions.png,poses','Locks.png,locks',($pet.Art + ',' + $pet.Label))
        foreach ($asset in $assets) { $render += '/resource:' + (Join-Path $src $asset) }
        foreach ($test in 'DuoTest','BusyTest','DuoPoseTest') {
            $name = "$($pet.Name)-$test"
            $exe = Join-Path $run.FullName "$name.exe"
            $options = $common + @((Join-Path $src 'Duo.cs'),(Join-Path $src "$test.cs"),"/out:$exe")
            if ($test -ne 'DuoTest') { $options += $render }
            Write-Output "Building $name"
            & $Compiler @options
            if ($LASTEXITCODE -ne 0) { throw "Compilation failed for $name ($LASTEXITCODE)." }
            & $exe | Tee-Object -FilePath (Join-Path $run.FullName "$name.log")
            if ($LASTEXITCODE -ne 0) { throw "Regression failure in $name ($LASTEXITCODE)." }
        }
    }
    Write-Output "All six tests passed. Logs are in $($run.FullName)"
} finally {
    $env:TEMP = $previousTemp
    $env:TMP = $previousTmp
    Pop-Location
}
