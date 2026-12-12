param(
    [ValidateRange(1024,65535)][int]$Port = 8791,
    [ValidatePattern('^\d{8}-\d{6}-[a-f0-9]{8}$')][string]$BuildId
)

# Only the six files from the local CITY player can be served. No URL becomes a filesystem path.
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\Builds\CityDeploy\Web'
$build = Get-ChildItem -LiteralPath $root -Directory |
    Where-Object { (!$BuildId -or $_.Name -eq $BuildId) -and
        (Test-Path -LiteralPath (Join-Path $_.FullName 'build-report.json')) } |
    Sort-Object Name -Descending | Select-Object -First 1
if (!$build) { throw 'Build CITY Web in Unity first.' }
$report = Get-Content -Raw -LiteralPath (Join-Path $build.FullName 'build-report.json') | ConvertFrom-Json
if ($report.result -ne 'Succeeded') { throw 'Selected build failed.' }
$player = Join-Path $build.FullName 'player'
$types = @{
    '/index.html' = 'text/html; charset=utf-8'
    '/NotoSans-OFL.txt' = 'text/plain; charset=utf-8'
    '/Build/player.loader.js' = 'application/javascript'
    '/Build/player.framework.js.br' = 'application/javascript'
    '/Build/player.wasm.br' = 'application/wasm'
    '/Build/player.data.br' = 'application/octet-stream'
}
$paths = @{}
foreach ($key in $types.Keys) {
    $paths[$key] = Get-Item -LiteralPath (Join-Path $player $key.Substring(1))
}
$server = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,$Port)
$server.Start()
try {
    Write-Host "CITY $($build.Name)   http://127.0.0.1:$Port/   Ctrl+C to stop"
    while ($true) {
        if (!$server.Pending()) { Start-Sleep -Milliseconds 30; continue }
        $client = $server.AcceptTcpClient()
        try {
            $client.ReceiveTimeout = 1500
            $client.SendTimeout = 5000
            $stream = $client.GetStream()
            $reader = [IO.StreamReader]::new($stream,[Text.Encoding]::ASCII)
            $line = $reader.ReadLine()
            if (!$line) { continue }
            $method,$url,$protocol = $line.Split(' ')
            while ($reader.ReadLine()) {}
            $key = $url.Split('?')[0]
            if ($key -eq '/') { $key = '/index.html' }
            $header = "HTTP/1.1 404 Not Found`r`nContent-Length: 0`r`n"
            $file = $paths[$key]
            if ($method -notin 'GET','HEAD') { $file = $null }
            if ($file) {
                $header = "HTTP/1.1 200 OK`r`nContent-Type: $($types[$key])`r`nContent-Length: $($file.Length)`r`n"
                if ($key.EndsWith('.br')) { $header += "Content-Encoding: br`r`n" }
            }
            $bytes = [Text.Encoding]::ASCII.GetBytes($header+"Cache-Control: no-store`r`nConnection: close`r`n`r`n")
            $stream.Write($bytes,0,$bytes.Length)
            if ($file -and $method -eq 'GET') {
                $source = $file.OpenRead()
                try { $source.CopyTo($stream) } finally { $source.Dispose() }
            }
        } catch [IO.IOException] {
            # Browsers may close speculative connections without a request.
        } finally { $client.Dispose() }
    }
} finally { $server.Stop() }
