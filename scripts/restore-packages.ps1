[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$pkgRoot = Join-Path $root "packages"

$paquetes = @(
    @{ id = "questpdf"; ver = "2026.9.2"; dir = "QuestPDF.2026.9.2" },
    @{ id = "system.buffers"; ver = "4.6.1"; dir = "System.Buffers.4.6.1" },
    @{ id = "system.memory"; ver = "4.6.3"; dir = "System.Memory.4.6.3" },
    @{ id = "system.numerics.vectors"; ver = "4.6.1"; dir = "System.Numerics.Vectors.4.6.1" },
    @{ id = "system.runtime.compilerservices.unsafe"; ver = "6.1.2"; dir = "System.Runtime.CompilerServices.Unsafe.6.1.2" }
)

$faltaAlgo = $false
foreach ($p in $paquetes) {
    if (-not (Test-Path (Join-Path $pkgRoot $p.dir))) {
        $faltaAlgo = $true
        break
    }
}

if (-not $faltaAlgo) {
    Write-Host "Paquetes NuGet listos." -ForegroundColor Green
    return
}

$tmp = Join-Path $env:TEMP ("cialmaseg-paq-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null

try {
    foreach ($p in $paquetes) {
        $destino = Join-Path $pkgRoot $p.dir
        if (Test-Path $destino) { continue }

        Write-Host "Descargando $($p.id) $($p.ver)..." -ForegroundColor Cyan
        $nupkg = Join-Path $tmp ($p.id + ".nupkg")
        $url = "https://api.nuget.org/v3-flatcontainer/$($p.id)/$($p.ver)/$($p.id).$($p.ver).nupkg"
        Invoke-WebRequest -Uri $url -OutFile $nupkg

        $zip = Join-Path $tmp ($p.id + ".zip")
        Copy-Item $nupkg $zip -Force
        New-Item -ItemType Directory -Force -Path $destino | Out-Null
        Expand-Archive -Path $zip -DestinationPath $destino -Force
    }

    Write-Host "Paquetes NuGet listos." -ForegroundColor Green
}
finally {
    Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
