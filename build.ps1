$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    & $compiler /nologo /target:winexe /platform:x64 /codepage:65001 /out:LarpLauncher.exe /resource:install.ps1,install.ps1 /resource:start-literal.ps1,start-literal.ps1 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Management.dll Launcher.cs Profiles.cs Horizon.cs
    if ($LASTEXITCODE) { throw 'Falha ao compilar o launcher.' }
} finally { Pop-Location }
