param([string]$Compiler = "", [string]$Out = "WhalePet.exe")
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if (-not $Compiler) {
        $pf = [Environment]::GetFolderPath('ProgramFilesX86')
        $vswhere = Join-Path $pf "Microsoft Visual Studio\Installer\vswhere.exe"
        if (Test-Path -LiteralPath $vswhere) {
            $install = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -property installationPath
            if ($install) { $Compiler = Join-Path $install "MSBuild\Current\Bin\Roslyn\csc.exe" }
        }
        if (-not $Compiler) { $Compiler = Join-Path $pf "Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe" }
    }
    if (-not (Test-Path -LiteralPath $Compiler)) { throw 'Pass a Roslyn csc.exe path with -Compiler.' }
    & $Compiler /nologo /unsafe /optimize+ /platform:x64 /codepage:65001 /target:winexe /deterministic+ /win32icon:Xitao.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:vert.glsl,vert /resource:frag.glsl,frag /resource:watch.cjs,watch /resource:Whale.png,whale /resource:Actions.png,poses /resource:Locks.png,locks GL.cs Rig.cs Stage.cs Duo.cs Bridge.cs Window.cs Follow.cs Info.cs /r:Microsoft.CSharp.dll "/out:$Out"
    if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
    Get-Item -LiteralPath $Out
} finally { Pop-Location }
