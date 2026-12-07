$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
& (Join-Path $repo 'build.ps1')
$temp = [IO.Path]::Combine([IO.Path]::GetTempPath(),'horizonte-regression-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($temp)
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $test = Join-Path $temp 'Regression.exe'
    & $compiler /nologo /platform:x64 /codepage:65001 "/out:$test" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll (Join-Path $PSScriptRoot 'Regression.cs')
    if ($LASTEXITCODE) { throw 'Regression test compilation failed.' }
    & $test (Join-Path $repo 'LarpLauncher.exe') $temp
    if ($LASTEXITCODE) { throw 'Regression tests failed.' }
} finally {
    $check = Get-Item -LiteralPath $temp
    if ($check.Parent.FullName -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $check.Name -match '^horizonte-regression-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $check.FullName -Recurse -Force
    }
}
