# The Windows PowerShell 5.1 Start-Process cmdlet expands wildcard characters in
# its working directory and output paths. Use the native process and stream APIs.
$start = [Diagnostics.ProcessStartInfo]::new()
$start.FileName = [IO.Path]::Combine($bin, 'larp.exe')
$start.WorkingDirectory = $here
$start.Arguments = $args_ -join ' '
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$stdout = [IO.File]::Create($log)
try {
    $stderr = [IO.File]::Create("$log.err")
    try {
        $p = [Diagnostics.Process]::Start($start)
        $outCopy = $p.StandardOutput.BaseStream.CopyToAsync($stdout)
        $errCopy = $p.StandardError.BaseStream.CopyToAsync($stderr)
        $p.WaitForExit()
        [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]@($outCopy,$errCopy))
    } finally { $stderr.Dispose() }
} finally { $stdout.Dispose() }
