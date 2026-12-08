# Online integration test for the two pinned official packages. Uses synthetic game data.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
& (Join-Path $repo 'build.ps1')
$exe = Join-Path $repo 'LarpLauncher.exe'
$type = [Reflection.Assembly]::LoadFile($exe).GetType('Launcher')
$launchScript = $type.GetMethod('LaunchScript',[Reflection.BindingFlags]'Static, NonPublic')
$testRoot = [IO.Path]::Combine([IO.Path]::GetTempPath(),'horizonte-packages-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($testRoot)
function Install-PackageForTest($channel,$dest,[switch]$Repair) {
    $arguments = @('-Channel',$channel,'-Destination',$dest)
    if ($Repair) { $arguments += @('-RepairRoot',[IO.Path]::Combine($dest,'Larp')) }
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $repo 'install.ps1') @arguments
    if ($LASTEXITCODE) { throw "Installation failed ($channel, repair=$Repair)" }
}
try {
    $game = [IO.Path]::Combine($testRoot,'jogo [atual] ç')
    [void][IO.Directory]::CreateDirectory($game)
    $gameExe = [IO.Path]::Combine($game,'game_scarlett_master.exe')
    [IO.File]::WriteAllText($gameExe,'fixture')
    $probe = [IO.Path]::Combine($testRoot,'probe.exe')
    $src = [IO.Path]::Combine($testRoot,'probe.cs')
    [IO.File]::WriteAllText($src,'using System; class Probe { static void Main(string[] a) { Console.OutputEncoding = new System.Text.UTF8Encoding(false); foreach (var v in a) Console.WriteLine(v); } }')
    & (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe') /nologo "/out:$probe" $src
    if ($LASTEXITCODE) { throw 'Probe compilation failed' }
    foreach ($ch in 'AMD','RTX') {
        $dest = [IO.Path]::Combine($testRoot,"perfil [$ch]")
        Install-PackageForTest $ch $dest
        $root = [IO.Path]::Combine($dest,'Larp')
        $name = if ($ch -eq 'AMD') {'amd_fidelityfx_upscaler_dx12.dll'} else {'dlss\nvngx_dlssg.dll'}
        $dll = [IO.Path]::Combine($root,'bin',$name)
        $hash = (Get-FileHash -LiteralPath $dll).Hash
        $ini = [IO.Path]::Combine($root,'data\7952987A\settings.ini')
        if ($ch -eq 'AMD') {
            $exe46 = [IO.Path]::Combine($root,'bin','larp.exe')
            if ((Get-FileHash -LiteralPath $exe46).Hash -ne 'E3228BD244FFE25FF3ACF80984E7A6140F2FB558211D33F1FDEC8962F624F406' -or
                [IO.File]::ReadAllText([IO.Path]::Combine($root,'options.ini')) -notmatch '(?m)^xess_fg = off\s*$' -or
                [IO.File]::ReadAllText($ini) -notmatch '(?m)^upscaler = dlss\s*$') { throw 'Wrong AMD runtime or defaults' }
        }
        $progress = [IO.Path]::Combine($root,'data\7952987A\saves\fixture')
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($progress))
        [IO.File]::WriteAllText($progress,'keep')
        [IO.File]::AppendAllText($ini,"manual_mip_bias = 1" + [Environment]::NewLine)
        $iniHash = (Get-FileHash -LiteralPath $ini).Hash
        if ($ch -eq 'AMD') { [IO.File]::Delete($dll) } else { [IO.File]::WriteAllBytes($dll,[byte[]]@()) }
        Install-PackageForTest $ch $dest -Repair
        if ((Get-FileHash -LiteralPath $dll).Hash -ne $hash -or (Get-FileHash -LiteralPath $ini).Hash -ne $iniHash -or [IO.File]::ReadAllText($progress) -ne 'keep') {
            throw "Repair did not preserve files for $ch"
        }
        [IO.File]::Copy($probe,[IO.Path]::Combine($root,'bin','larp.exe'),$true)
        [IO.File]::WriteAllText([IO.Path]::Combine($root,'game-dir.txt'),$game,[Text.UTF8Encoding]::new($true))
        $script = $launchScript.Invoke($null,[object[]]@([string]$root,[string]$game))
        & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $script -SeriesS
        if ($LASTEXITCODE) { throw "Launch script failed for $ch" }
        $argsSeen = [IO.File]::ReadAllLines([IO.Path]::Combine($root,'logs','play.log'))
        if ($argsSeen -notcontains $gameExe -or $argsSeen -notcontains 'series-s') { throw "Incorrect arguments for $ch" }
        if ($ch -eq 'AMD') {
            $settings46=[IO.File]::ReadAllText($ini)
            if (!$settings46.Contains('manual_mip_bias = 1') -or !$settings46.Contains('global_illumination_quality = medium')) {
                throw 'Series S defaults overwrote settings on a path containing brackets'
            }
            & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $script
            $argsX = [IO.File]::ReadAllLines([IO.Path]::Combine($root,'logs','play.log'))
            if ($LASTEXITCODE -or $argsX -notcontains $gameExe -or $argsX -contains 'series-s') { throw 'Incorrect Series X launch' }
        }
    }
    Write-Host 'PASS official packages, missing/empty DLL repair, preserved saves and settings, literal paths.'
} finally {
    $check = Get-Item -LiteralPath $testRoot
    if ($check.Parent.FullName -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $check.Name -match '^horizonte-packages-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $check.FullName -Recurse -Force
    }
}
