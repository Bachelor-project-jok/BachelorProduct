param(
    [string]$BrowserPath
)

$ErrorActionPreference = 'Stop'
$reportDirectory = $PSScriptRoot
$reportHtml = Join-Path $reportDirectory 'report.html'
$reportCss = Join-Path $reportDirectory 'report.css'
$reportJs = Join-Path $reportDirectory 'report.js'

if (-not $BrowserPath) {
    $browserCandidates = @(
        (Join-Path $env:ProgramFiles 'Microsoft\Edge\Application\msedge.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe'),
        (Join-Path $env:ProgramFiles 'Google\Chrome\Application\chrome.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Google\Chrome\Application\chrome.exe')
    )
    $BrowserPath = $browserCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}

if (-not $BrowserPath -or -not (Test-Path -LiteralPath $BrowserPath)) {
    throw 'Could not find Edge or Chrome. Pass -BrowserPath with the browser executable path.'
}

$runDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ('benchmark-report-e2e-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $runDirectory
$harnessPath = Join-Path $runDirectory 'report-test.html'
$screenshotPath = Join-Path ([System.IO.Path]::GetTempPath()) 'benchmark-report-dashboard.png'

$harnessScript = @'
<script>
window.addEventListener('load', async () => {
  const repetitions = `Operation,ConcurrentClients,Mechanism,MedianLatencyMs,P95LatencyMs,ThroughputRequestsPerSecond,SuccessfulRequests,TotalRequests,FailedRequests,Timeouts,WorkerAverageCpuPercent,WorkerPeakWorkingSetMb
Ping,1,NamedPipes,0.42,0.8,1200,1200,1200,0,0,8.2,45
Ping,1,gRPC,0.7,1.3,900,900,905,5,1,10.1,62
Ping,1,WebSockets,0.9,1.8,700,700,702,2,0,12.4,70
Ping,10,NamedPipes,2,4,5000,5000,5010,10,2,30,90
Echo,1,NamedPipes,0.5,1,1100,1100,1100,0,0,9,47`;
  const latencySamples = `Operation,ConcurrentClients,Mechanism,LatencyMs,Succeeded
Ping,1,NamedPipes,0.2,true
Ping,1,NamedPipes,0.4,true
Ping,1,NamedPipes,0.8,true
Ping,1,NamedPipes,1.2,true
Ping,1,gRPC,0.4,true
Ping,1,gRPC,0.9,true
Ping,1,gRPC,2,false
Ping,1,WebSockets,0.7,true
Ping,1,WebSockets,1.4,true
Ping,1,WebSockets,3,true
Ping,10,NamedPipes,2,true
Echo,1,NamedPipes,0.5,true`;
  const loadFile = (id, name, contents) => {
    const transfer = new DataTransfer();
    transfer.items.add(new File([contents], name, { type: 'text/csv' }));
    const input = document.getElementById(id);
    input.files = transfer.files;
    input.dispatchEvent(new Event('change', { bubbles: true }));
  };

  loadFile('file', 'repetitions.csv', repetitions);
  loadFile('samplesFile', 'latency-samples.csv', latencySamples);
  await new Promise(resolve => setTimeout(resolve, 50));

  const operation = document.getElementById('operation');
  const clients = document.getElementById('clients');
  const summary = document.getElementById('summary');
  const checks = [];
  const check = (name, condition, detail) => checks.push({ name, passed: Boolean(condition), detail });
  check('filters enabled and populated', !operation.disabled && !clients.disabled
    && operation.options.length === 2 && clients.options.length === 2,
    `${operation.options.length} operations, ${clients.options.length} client counts`);
  check('latency chart rendered', document.querySelectorAll('#latency svg').length === 1,
    `${document.querySelectorAll('#latency svg').length} chart`);
  check('throughput chart rendered', document.querySelectorAll('#throughput svg').length === 1,
    `${document.querySelectorAll('#throughput svg').length} chart`);
  check('latency distribution rendered', document.querySelectorAll('#distribution svg').length === 1,
    `${document.querySelectorAll('#distribution svg').length} chart`);
  const percentileText = document.querySelector('#distributionData table')?.innerText || '';
  check('percentile table has P50, P90, P95, and P99', ['P50 (ms)', 'P90 (ms)', 'P95 (ms)', 'P99 (ms)'].every(x => percentileText.includes(x)), percentileText.split('\n')[1] || 'table missing');
  check('three transport histograms rendered', document.querySelectorAll('#histogram svg').length === 3,
    `${document.querySelectorAll('#histogram svg').length} charts`);
  check('reliability table has three transports', document.querySelectorAll('#details tbody tr').length === 3,
    `${document.querySelectorAll('#details tbody tr').length} rows`);

  operation.value = 'Echo';
  operation.dispatchEvent(new Event('change'));
  check('operation filter updates summary and reliability rows', summary.textContent.includes('Echo | 1 client(s)')
    && document.querySelectorAll('#details tbody tr').length === 1,
    `${summary.textContent}; ${document.querySelectorAll('#details tbody tr').length} row`);

  loadFile('file', 'invalid.csv', 'Operation,ConcurrentClients\nPing,1');
  await new Promise(resolve => setTimeout(resolve, 20));
  check('invalid CSV shows a readable error', document.querySelector('#repetitionsStatus.error')?.textContent.includes('missing required columns'),
    document.querySelector('#repetitionsStatus').textContent);
  check('narrow layout stacks overview charts without page overflow', getComputedStyle(document.querySelector('.charts')).gridTemplateColumns.split(' ').length === 1
    && document.documentElement.scrollWidth <= window.innerWidth,
    `${window.innerWidth}px viewport, ${document.documentElement.scrollWidth}px document`);

  loadFile('file', 'repetitions.csv', repetitions);
  await new Promise(resolve => setTimeout(resolve, 20));
  document.body.dataset.e2eResult = JSON.stringify({ checks, screenshot: 'benchmark-report-dashboard.png' });
  const result = document.createElement('pre');
  result.id = 'e2e-result';
  result.textContent = document.body.dataset.e2eResult;
  document.body.append(result);
});
</script>
'@

try {
    Copy-Item -LiteralPath $reportCss -Destination (Join-Path $runDirectory 'report.css')
    Copy-Item -LiteralPath $reportJs -Destination (Join-Path $runDirectory 'report.js')
    $html = [System.IO.File]::ReadAllText($reportHtml)
    $html = $html.Replace('</body>', "$harnessScript`n</body>")
    [System.IO.File]::WriteAllText($harnessPath, $html, [System.Text.UTF8Encoding]::new($false))

    $previousErrorPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $browserOutput = & $BrowserPath --headless --disable-gpu --no-sandbox --allow-file-access-from-files `
            --force-device-scale-factor=1 --virtual-time-budget=2000 --window-size=700,1200 `
            "--screenshot=$screenshotPath" --dump-dom "file:///$($harnessPath.Replace('\', '/'))" 2>&1 | Out-String
        $browserExitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorPreference
    }

    if ($browserExitCode -ne 0) { throw "Browser exited with code $browserExitCode. $browserOutput" }
    $resultMatch = [regex]::Match($browserOutput, '<pre id="e2e-result">(.*?)</pre>', [System.Text.RegularExpressions.RegexOptions]::Singleline)
    if (-not $resultMatch.Success) { throw "Browser did not return test results. $browserOutput" }
    $resultJson = [System.Net.WebUtility]::HtmlDecode($resultMatch.Groups[1].Value)
    $result = $resultJson | ConvertFrom-Json

    $result.checks | ForEach-Object {
        $status = if ($_.passed) { 'PASS' } else { 'FAIL' }
        Write-Host ("{0}: {1} - {2}" -f $status, $_.name, $_.detail)
    }
    Write-Host "Screenshot: $screenshotPath"
    if ($result.checks.passed -contains $false) { exit 1 }
}
finally {
    Remove-Item -LiteralPath $runDirectory -Recurse -Force -ErrorAction SilentlyContinue
}
