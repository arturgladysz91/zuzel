# Run from repository root after Release build. Use a fresh destination.
param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
$root = (New-Item -ItemType Directory -Force $Destination).FullName
$prior = $env:SPEEDWAY_BOX2D_NO_WORLDS
try {
    foreach ($suite in 'model','native-control') {
        $old = [xml](Get-Content -Raw "data/experiments/speedway243/regression/$suite.trx")
        $classes = @($old.TestRun.TestDefinitions.UnitTest.TestMethod.className | Sort-Object -Unique)
        if ($suite -eq 'model') {
            $classes += 'CoreSim.Tests.Acceleration244Tests'
            $env:SPEEDWAY_BOX2D_NO_WORLDS='1'
        } else {
            Remove-Item Env:SPEEDWAY_BOX2D_NO_WORLDS -ErrorAction SilentlyContinue
        }
        $filter = ($classes | ForEach-Object {"FullyQualifiedName~$_."}) -join '|'
        dotnet test tests/CoreSim.Tests -c Release --no-build --filter $filter --results-directory $root --logger "trx;LogFileName=$suite.trx"
        # MODEL intentionally trips native-world guards. Compare every status and message.
        $code = $LASTEXITCODE
        if (($suite -eq 'model' -and $code -notin 0,1) -or ($suite -eq 'native-control' -and $code)) {
            throw "$suite runner error $code"
        }
        [xml]$current = Get-Content -Raw "$root/$suite.trx"
        function Get-Study244Results($trx) {
            $trx.TestRun.Results.UnitTestResult | ForEach-Object {
                "$($_.testName) $($_.outcome) $($_.Output.ErrorInfo.Message)"
            } | Sort-Object
        }
        $diff = @(Compare-Object (Get-Study244Results $old) (Get-Study244Results $current))
        $expected = if ($suite -eq 'model') {3} else {0}
        if ($diff.Count -ne $expected -or @($diff | Where-Object {
            $_.SideIndicator -ne '=>' -or $_.InputObject -notlike 'CoreSim.Tests.Acceleration244Tests.* Passed *'
        }).Count) {
            $diff | Format-List
            throw "Unexpected change from #243 in $suite"
        }
    }
} finally {
    $env:SPEEDWAY_BOX2D_NO_WORLDS=$prior
}
python tools/ci/check-shards.py "$root/discovery"
if ($LASTEXITCODE) {throw 'Shard discovery'}
Copy-Item "$root/discovery/coverage.json" -Destination $root
python tools/rider-compatibility-audit/check-consumers.py
if ($LASTEXITCODE) {throw 'Compatibility'}
python -m unittest discover -s tools/ci -p 'test_*.py'
if ($LASTEXITCODE) {throw 'CI tests'}
