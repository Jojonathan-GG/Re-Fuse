param(
    [switch]$SetupOnly,
    [switch]$SkipTests,
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $root "Restory"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.0.67f1\Editor\Unity.exe"
$logs = Join-Path $proj "Logs"
New-Item -ItemType Directory -Force -Path $logs | Out-Null

function Invoke-Unity([string[]]$arguments, [string]$logName) {
    $log = Join-Path $logs $logName
    Write-Host ">> Unity $logName"
    # Unity is a GUI-subsystem app: pipe its output so PowerShell waits for exit
    # and populates $LASTEXITCODE.
    & $unity @arguments -logFile $log 2>&1 | Out-Null
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        Write-Host "Unity exited with code $code. Tail of $log :" -ForegroundColor Red
        Get-Content $log -Tail 25
        if ($code -eq 198) {
            Write-Host "Unity license is missing/expired. Sign in to Unity Hub and activate Unity Personal, then rerun." -ForegroundColor Yellow
        }
        exit $code
    }
    return $log
}

Invoke-Unity @("-batchmode", "-nographics", "-projectPath", $proj,
    "-executeMethod", "Restory.EditorTools.BuildGame.SetupProject", "-quit") "setup.log" | Out-Null
if (-not (Select-String -Path (Join-Path $logs "setup.log") -Pattern "SETUP_OK" -Quiet)) {
    Write-Host "SETUP_OK not found in setup.log" -ForegroundColor Red
    exit 1
}
Write-Host "SETUP_OK" -ForegroundColor Green

if ($SetupOnly) { exit 0 }

if (-not $SkipTests) {
    Invoke-Unity @("-batchmode", "-nographics", "-projectPath", $proj,
        "-runTests", "-testPlatform", "EditMode",
        "-testResults", (Join-Path $logs "tests.xml")) "tests.log" | Out-Null
    $xml = [xml](Get-Content (Join-Path $logs "tests.xml") -Raw)
    $run = $xml.'test-run'
    Write-Host ("TESTS total={0} passed={1} failed={2}" -f $run.total, $run.passed, $run.failed)
    if ([int]$run.failed -ne 0) { exit 2 }
}

if (-not $SkipBuild) {
    Invoke-Unity @("-batchmode", "-nographics", "-projectPath", $proj,
        "-executeMethod", "Restory.EditorTools.BuildGame.BuildWindows", "-quit") "build.log" | Out-Null
    if (-not (Select-String -Path (Join-Path $logs "build.log") -Pattern "BUILD_OK" -Quiet)) {
        Write-Host "BUILD_OK not found in build.log" -ForegroundColor Red
        exit 3
    }
    Write-Host "BUILD_OK" -ForegroundColor Green

    $exe = Join-Path $proj "Build\Restory.exe"
    $buildDir = Join-Path $proj "Build"
    Write-Host ">> Autotest $exe"
    $p = Start-Process -FilePath $exe -WorkingDirectory $buildDir -Wait -PassThru `
        -ArgumentList "-autotest", "-screen-width", "1600", "-screen-height", "900", "-screen-fullscreen", "0"
    $auto = Join-Path $buildDir "Logs\autotest.log"
    if (Test-Path $auto) {
        Write-Host "Autotest exit code $($p.ExitCode); tail:"
        Get-Content $auto -Tail 8
        if (-not (Select-String -Path $auto -Pattern "AUTOTEST_OK" -Quiet)) { exit 4 }
        Write-Host "AUTOTEST_OK" -ForegroundColor Green
    } else {
        Write-Host "autotest.log missing" -ForegroundColor Red
        exit 5
    }
}
