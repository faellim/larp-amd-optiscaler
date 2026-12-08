param(
    [ValidateSet('AMD', 'RTX')][string]$Channel = 'AMD',
    [string]$Destination,
    [string]$RepairRoot
)

$ErrorActionPreference = 'Stop'
function Get-ArchiveHash($path) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::OpenRead($path)
    try { [BitConverter]::ToString($algorithm.ComputeHash($stream)).Replace('-', '') }
    finally { $stream.Dispose(); $algorithm.Dispose() }
}
if (-not $Destination) {
    $folder = if ($Channel -eq 'RTX') { 'install-rtx' } else { 'install-amd-4.6' }
    $Destination = Join-Path $PSScriptRoot $folder
}
$destinationPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
$target = Join-Path $destinationPath 'Larp'
if ($RepairRoot) {
    $target = (Resolve-Path -LiteralPath $RepairRoot).Path
    $destinationPath = [IO.Path]::GetDirectoryName($target)
    $build = [IO.Path]::Combine($target,'BUILD.txt')
    if ([IO.File]::Exists($build)) {
        $pattern = if ($Channel -eq 'AMD') { 'github\.com/iceboerg00/larp-amd, tag amd-4\.6,' } else { 'v1\.2\.4(?:\s|$)' }
        $line = [IO.File]::ReadLines($build) | Select-Object -First 1
        if ($line -notmatch $pattern) {
            throw "Esta instalacao pertence a outra versao: $line. Instale este perfil em uma pasta propria."
        }
    } elseif ($Channel -eq 'AMD' -and [IO.File]::Exists([IO.Path]::Combine($target,'bin','larp.exe'))) {
        $exe = [IO.FileInfo]::new([IO.Path]::Combine($target,'bin','larp.exe'))
        if ($exe.Length -gt 0 -and (Get-ArchiveHash $exe.FullName) -ne 'E3228BD244FFE25FF3ACF80984E7A6140F2FB558211D33F1FDEC8962F624F406') { throw 'O executavel existente nao pertence ao AMD 4.6.' }
    }
} elseif (Test-Path -LiteralPath $target) {
    throw "A pasta $target ja existe. Escolha outro destino."
}

function Get-VerifiedArchive($url, $path, $sha256) {
    & curl.exe --fail --location --silent --show-error --retry 2 --output $path $url
    if ($LASTEXITCODE -ne 0) { throw "Falha ao baixar $url" }
    [Console]::WriteLine("PHASE verify")
    if ((Get-ArchiveHash $path) -ne $sha256) {
        throw "SHA-256 invalido para $(Split-Path -Leaf $path)."
    }
}

New-Item -ItemType Directory -Force -Path $destinationPath | Out-Null
$tempRoot = (Resolve-Path -LiteralPath $destinationPath).Path.TrimEnd('\')
$stage = Join-Path $tempRoot ('larp-optiscaler-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null

try {
    $larpArchive = Join-Path $stage 'larp.zip'
    $optiArchive = Join-Path $stage 'optiscaler.7z'
    $larpExtracted = Join-Path $stage 'larp'
    $optiExtracted = Join-Path $stage 'opti'

    [Console]::WriteLine("PHASE larp")
    if ($Channel -eq 'RTX') {
        Get-VerifiedArchive 'https://github.com/larpcity/larp/releases/download/v1.2.4/larp-v1.2.4-windows-FULL.zip' $larpArchive 'fedad17e1312dbd43ced5534c3f766c4b52fd7abc42a477ed6ff1cb60e022f67'
    } else {
        Write-Host 'Baixando LARP AMD 4.6 de iceboerg00 e OptiScaler v0.9.5...'
        Get-VerifiedArchive 'https://github.com/iceboerg00/larp-amd/releases/download/amd-4.6/larp-amd-4.6.zip' $larpArchive 'A8F9C2B57D41147A440CC2AA4217C815F78DD9D48D56D27DA0259304F5351A1B'
        [Console]::WriteLine("PHASE opti")
        Get-VerifiedArchive 'https://github.com/optiscaler/OptiScaler/releases/download/v0.9.5/Optiscaler_0.9.5-final.20261116.7z' $optiArchive '77E3ED76BED04E1FB32BACB5A72799FF172F3DA22ED5231C0CF3E84FE6761662'
    }
    [Console]::WriteLine("PHASE install")
    New-Item -ItemType Directory -Path $larpExtracted | Out-Null
    & tar.exe -xf $larpArchive -C $larpExtracted
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao extrair o ZIP do LARP.' }
    $larp = if ($Channel -eq 'AMD') { $larpExtracted } else { Join-Path $larpExtracted 'Larp' }
    $bin = Join-Path $larp 'bin'
    if (-not (Test-Path -LiteralPath (Join-Path $bin 'larp.exe') -PathType Leaf)) {
        throw 'O pacote oficial nao contem Larp\bin\larp.exe no caminho esperado.'
    }
    if ($Channel -eq 'AMD') {
        # Let the Horizonte profile control generation. The fork otherwise forces XeSS 2x even when F10 says off.
        $options = Join-Path $larp 'options.ini'
        $optionsText = [IO.File]::ReadAllText($options)
        if ($optionsText -notmatch '(?m)^xess_fg = 2\r?$') { throw 'Opcao XeSS inesperada no pacote AMD.' }
        [IO.File]::WriteAllText($options, $optionsText.Replace('xess_fg = 2','xess_fg = off'))
        New-Item -ItemType Directory -Path $optiExtracted | Out-Null
        & tar.exe -xf $optiArchive -C $optiExtracted
        if ($LASTEXITCODE -ne 0) { throw 'Falha ao extrair o arquivo 7z do OptiScaler com tar.exe.' }
        $components = @(
            'D3D12_Optiscaler', 'Licenses', 'amd_fidelityfx_dx12.dll',
            'amd_fidelityfx_upscaler_dx12.dll', 'amd_fidelityfx_framegeneration_dx12.dll',
            'libxell.dll', 'libxess.dll', 'libxess_dx11.dll', 'libxess_fg.dll'
        )
        foreach ($name in ($components + @('OptiScaler.ini', 'dxgi.dll'))) {
            if (Test-Path -LiteralPath (Join-Path $bin $name)) { throw "Arquivo em conflito: $name" }
        }
        foreach ($name in $components) {
            Copy-Item -LiteralPath (Join-Path $optiExtracted $name) -Destination $bin -Recurse
        }

        $optiIni = Get-Content -LiteralPath (Join-Path $optiExtracted 'OptiScaler.ini') -Raw
        $optiIni = $optiIni -replace '(?m)^Dx12Upscaler=auto\r?$', 'Dx12Upscaler=fsr31' -replace '(?m)^Dxgi=auto\r?$', 'Dxgi=false' -replace '(?m)^StreamlineSpoofing=auto\r?$', 'StreamlineSpoofing=false' -replace '(?m)^FGInput=auto\r?$', 'FGInput=nofg' -replace '(?m)^FGOutput=auto\r?$', 'FGOutput=nofg'
        $fg = [regex]::new('(?ms)^(\[FrameGen\][^\r\n]*\r?\n(?:(?!^\[).)*?)^Enabled=auto\r?$')
        $optiIni = $fg.Replace($optiIni, '${1}Enabled=false', 1)
        Set-Content -LiteralPath (Join-Path $bin 'OptiScaler.ini') -Value $optiIni -Encoding ascii
        Copy-Item -LiteralPath (Join-Path $optiExtracted 'OptiScaler.dll') -Destination (Join-Path $bin 'dxgi.dll')
    }
    $settings = Join-Path $larp 'data\7952987A'
    New-Item -ItemType Directory -Force -Path $settings | Out-Null
    [string[]]$defaults = if ($Channel -eq 'AMD') { @('upscaler = fsr', 'antilag2 = on') } else { @('upscaler = dlss') }
    ($defaults + @('upscaler_mode = quality', 'frame_generation = off')) |
        Set-Content -LiteralPath (Join-Path $settings 'settings.ini') -Encoding ascii

    New-Item -ItemType Directory -Force -Path $destinationPath | Out-Null
    if ($RepairRoot) {
        # Install only missing/empty package files. Each temporary file is on
        # the same volume, and no user data tree is traversed or replaced.
        $files = @([IO.Directory]::EnumerateFiles($bin,'*',[IO.SearchOption]::AllDirectories))
        $files += [IO.Path]::Combine($larp,'BUILD.txt')
        if ($Channel -eq 'AMD') { $files += [IO.Path]::Combine($larp,'options.ini') }
        foreach ($source in $files) {
            $to = [IO.Path]::Combine($target,$source.Substring($larp.Length+1))
            $parent = [IO.DirectoryInfo]::new([IO.Path]::GetDirectoryName($to))
            for ($d=$parent; $null -ne $d; $d=$d.Parent) {
                if ($d.Exists -and ($d.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Link de pasta: $($d.FullName)" }
            }
            $dest = [IO.FileInfo]::new($to)
            if ($dest.Exists -and ($dest.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Link de arquivo: $to" }
            if ($dest.Exists -and $dest.Length -gt 0) { continue }
            [void][IO.Directory]::CreateDirectory($parent.FullName)
            $tmp = "$to.$([guid]::NewGuid().ToString('N')).tmp"
            try {
                [IO.File]::Copy($source,$tmp)
                if ($dest.Exists) { [IO.File]::Replace($tmp,$to,"$tmp.bak"); [IO.File]::Delete("$tmp.bak") }
                else { [IO.File]::Move($tmp,$to) }
            } finally { [IO.File]::Delete($tmp) }
        }
    } else {
        [IO.Directory]::Move($larp, $target)
    }
    Write-Host "Instalado em $target"
    Write-Host 'Execute configure.cmd para apontar para os arquivos do jogo e depois series-s.cmd.'
}
finally {
    $resolvedStage = Resolve-Path -LiteralPath $stage -ErrorAction SilentlyContinue
    if ($resolvedStage -and $resolvedStage.Path.StartsWith($tempRoot + '\larp-optiscaler-', [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $resolvedStage.Path -Recurse -Force -ErrorAction SilentlyContinue
    }
}
