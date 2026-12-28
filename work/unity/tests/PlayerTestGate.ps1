# Serialise Windows player tests on one desktop. A second Unity process can
# exhaust the commit budget while both decode large fighter texture maps.
function Enter-GladiatorsPlayerTest {
    param([string]$BuildName)
    # Cancel queued work for a superseded preview before acquiring the gate.
    # A cancelled job always raises an error, never a passing result.
    if ($BuildName -and (Test-Path -LiteralPath "$PSScriptRoot/../../../Unity/Logs/$BuildName.cancel")) {
        throw "Cancelled superseded $BuildName player test. Remove Unity/Logs/$BuildName.cancel to resume."
    }
    $gate = [Threading.Mutex]::new($false, 'Local\Gladiators.WindowsPlayerTests')
    try {
        $timer = [Diagnostics.Stopwatch]::StartNew()
        try {
            if (!$gate.WaitOne(0)) {
                Write-Warning 'Waiting for the other Gladiators player test to finish before loading the roster.'
                while (!$gate.WaitOne(1000)) {
                    if ($timer.Elapsed.TotalMinutes -gt 90) {throw 'Another player test still owns the desktop after 90 minutes.'}
                }
            }
        } catch [Threading.AbandonedMutexException] {
            # The previous host died. WaitOne has transferred ownership to us.
            Write-Warning 'Previous test host exited. Check for an orphaned player before interpreting timings.'
        }
        # Separate Windows app containers can have different Local object
        # namespaces. A shared exclusive file also gates those processes.
        $dir=Join-Path $PSScriptRoot '../../../Unity/Logs'
        [void][IO.Directory]::CreateDirectory($dir)
        $path=Join-Path $dir 'GladiatorsPlayer.lock'
        while($true){
            try{
                $file=[IO.File]::Open($path,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
                return [pscustomobject]@{Mutex=$gate;File=$file}
            }catch [IO.IOException]{
                if(($_.Exception.HResult -band 65535) -notin 32,33 -or $timer.Elapsed.TotalMinutes -gt 90){throw}
                Start-Sleep -Milliseconds 400
            }
        }
    } catch {
        $gate.Dispose()
        throw
    }
}

function Exit-GladiatorsPlayerTest($Lease) {
    try { $Lease.File.Dispose() }
    finally {
        try { $Lease.Mutex.ReleaseMutex() }
        finally { $Lease.Mutex.Dispose() }
    }
}
