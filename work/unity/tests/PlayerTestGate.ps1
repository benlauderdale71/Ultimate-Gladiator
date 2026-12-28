# Serialise Windows player tests on one desktop. A second Unity process can
# exhaust the commit budget while both decode large fighter texture maps.
function Enter-GladiatorsPlayerTest {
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
        return $gate
    } catch {
        $gate.Dispose()
        throw
    }
}
