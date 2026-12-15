# Build/Web をローカルで配信する簡易サーバー。 http://localhost:8123
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Build\Web'))
$types = @{ '.html'='text/html; charset=utf-8'; '.js'='application/javascript'; '.wasm'='application/wasm'; '.css'='text/css' }
$l = New-Object Net.HttpListener; $l.Prefixes.Add('http://localhost:8123/'); $l.Start(); Write-Host "http://localhost:8123"
while ($l.IsListening) {
  $c = $l.GetContext(); $r = $c.Response
  try {
    $p = [Uri]::UnescapeDataString($c.Request.Url.AbsolutePath.TrimStart('/')); if (!$p) { $p = 'index.html' }
    $f = [IO.Path]::GetFullPath((Join-Path $root $p))
    if ($f.StartsWith($root + '\') -and (Test-Path -LiteralPath $f -PathType Leaf)) {
      $b = [IO.File]::ReadAllBytes($f); $t = $types[[IO.Path]::GetExtension($f)]; if (!$t) { $t = 'application/octet-stream' }
      $r.ContentType = $t; $r.Headers['Cache-Control'] = 'no-store'; $r.ContentLength64 = $b.Length; $r.OutputStream.Write($b, 0, $b.Length)
    } else { $r.StatusCode = 404 }
  } catch { } finally { $r.Close() }
}
