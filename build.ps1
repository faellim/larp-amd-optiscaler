param(
    [ValidatePattern('^[0-9A-Fa-f]{40}$')]
    [string]$SigningThumbprint
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$stage = $null
Push-Location -LiteralPath $PSScriptRoot
try {
    $target = Join-Path $PSScriptRoot 'LarpLauncher.exe'
    $output = $target
    if ($SigningThumbprint) {
        $signTool = (Get-Command signtool.exe -CommandType Application -ErrorAction Stop).Source
        # Only replace the release file after both signing and verification succeed.
        $stage = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot ('.sign-' + [guid]::NewGuid().ToString('N'))))
        $output = Join-Path $stage.FullName 'LarpLauncher.exe'
    }
    & $compiler /nologo /target:winexe /platform:x64 /codepage:65001 "/out:$output" /win32icon:assets\horizonte.ico /resource:assets\horizonte.ico,horizonte.ico /resource:install.ps1,install.ps1 /resource:start-literal.ps1,start-literal.ps1 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Management.dll Launcher.cs Profiles.cs Horizon.cs
    if ($LASTEXITCODE) { throw 'Falha ao compilar o launcher.' }
    if ($SigningThumbprint) {
        & $signTool sign /sha1 $SigningThumbprint /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 $output
        if ($LASTEXITCODE) { throw 'Falha ao assinar o launcher.' }
        & $signTool verify /pa /tw $output
        if ($LASTEXITCODE) { throw 'Falha ao verificar a assinatura ou o carimbo de tempo.' }
        if ([IO.File]::Exists($target)) {
            [IO.File]::Replace($output, $target, [System.Management.Automation.Language.NullString]::Value)
        } else {
            [IO.File]::Move($output, $target)
        }
    }
} finally {
    Pop-Location
    if ($stage) {
        [IO.File]::Delete((Join-Path $stage.FullName 'LarpLauncher.exe'))
        $stage.Delete()
    }
}
