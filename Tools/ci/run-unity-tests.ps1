param(
    [ValidateSet("EditMode", "PlayMode")]
    [string]$Mode = "EditMode",

    [string]$TestFilter = "",

    [string]$UnityEditor = ""
)

$ErrorActionPreference = "Stop"
$project = (Resolve-Path -LiteralPath (
    Join-Path $PSScriptRoot "..\.."
)).Path

if (-not $UnityEditor) {
    if ($env:UNITY_EDITOR_PATH) {
        $UnityEditor = $env:UNITY_EDITOR_PATH
    }
    else {
        $UnityEditor = "E:\Unity\Editor\Unity.exe"
    }
}

if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) {
    throw "No encuentro Unity. Indica -UnityEditor con su ruta real."
}

$UnityEditor = (Resolve-Path -LiteralPath $UnityEditor).Path
$projectPath = [System.IO.Path]::GetFullPath($project).TrimEnd([char[]]'\/')
$processes = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction Stop)
foreach ($process in $processes) {
    if (-not $process.ExecutablePath) {
        throw "No se pudo identificar un proceso Unity. No se ejecuta batchmode."
    }
    if ($process.ExecutablePath -and $process.ExecutablePath -eq $UnityEditor) {
        throw "El Unity Editor seleccionado ya esta abierto. No se ejecuta batchmode."
    }
    if (-not $process.CommandLine) {
        throw "No se pudo comprobar el proyecto de un proceso Unity. No se ejecuta batchmode."
    }
    $match = [regex]::Match($process.CommandLine,
        '(?i)(?:^|\s)-projectPath(?:\s+|=)(?:"([^"]+)"|(\S+))')
    if (-not $match.Success -and $process.ExecutablePath -match '(?i)[\\/]Editor[\\/]Unity\.exe$') {
        throw "No se pudo comprobar el proyecto de un Unity Editor. No se ejecuta batchmode."
    }
    if ($match.Success) {
        $openProject = if ($match.Groups[1].Success) { $match.Groups[1].Value } else { $match.Groups[2].Value }
        if (-not [System.IO.Path]::IsPathRooted($openProject)) {
            throw "No se pudo resolver la ruta del proyecto de un proceso Unity. No se ejecuta batchmode."
        }
        $openProject = [System.IO.Path]::GetFullPath($openProject).TrimEnd([char[]]'\/')
        if ($openProject -eq $projectPath) {
            throw "El proyecto ya esta abierto en Unity. No se ejecuta batchmode."
        }
    }
}

$folder = Join-Path $env:LOCALAPPDATA "NoSparkCodex\TestResults\$Mode"
New-Item -ItemType Directory -Force -Path $folder | Out-Null

$stamp = (Get-Date -Format "yyyyMMdd-HHmmss") + "-" + [guid]::NewGuid().ToString('N')
$xml = Join-Path $folder "$stamp.xml"
$log = Join-Path $folder "$stamp.log"

$unityArgs = @(
    "-batchmode",
    "-projectPath", $project,
    "-runTests",
    "-testPlatform", $Mode,
    "-testResults", $xml,
    "-logFile", $log
)

if ($TestFilter) {
    $unityArgs += @("-testFilter", $TestFilter)
}

Write-Host "Ejecutando: $Mode"
Write-Host "Resultados: $xml"
Write-Host "Log: $log"

# Quote each Windows argument independently; paths and filters may contain spaces.
$quotedArgs = $unityArgs | ForEach-Object {
    $argument = [regex]::Replace($_, '(\\*)"', '$1$1\"')
    $argument = [regex]::Replace($argument, '(\\+)$', '$1$1')
    '"' + $argument + '"'
}
$unityProcess = Start-Process -FilePath $UnityEditor -ArgumentList ($quotedArgs -join ' ') -PassThru
try {
    $processHandle = $unityProcess.Handle
    $unityProcess.WaitForExit()
    $exitCode = $unityProcess.ExitCode
}
finally {
    $unityProcess.Dispose()
}






# Esperar el resultado NUnit de Unity
$deadline = [DateTime]::UtcNow.AddSeconds(60)
$parsedReport = $null
$xmlError = $null

while ([DateTime]::UtcNow -lt $deadline) {

    if (Test-Path -LiteralPath $xml -PathType Leaf) {
        try {
            $candidate = New-Object System.Xml.XmlDocument
            $candidate.Load($xml)

            if ($candidate.DocumentElement -and
                $candidate.DocumentElement.Name -eq "test-run") {

                $parsedReport = $candidate
                break
            }

            $xmlError = "La raiz XML no es test-run."
        }
        catch {
            $xmlError = $_.Exception.Message
        }
    }

    Start-Sleep -Milliseconds 500
}

if ($null -eq $parsedReport) {
    throw "No se obtuvo XML NUnit valido. ExitCode=$exitCode. Detalle=$xmlError. Revisa $log"
}

$run = $parsedReport.DocumentElement

# El log es evidencia auxiliar, no condicion de aprobacion
if (Test-Path -LiteralPath $log -PathType Leaf) {
    Write-Host "Log disponible: $log"
}
else {
    Write-Warning "El XML esta disponible, pero el log aun no aparece: $log"
}




if ($run.Name -ne "test-run") {
    throw "Formato XML inesperado. Revisar manualmente: $xml"
}

$counts = @{}
foreach ($name in @("total", "passed", "failed", "skipped", "inconclusive")) {
    $value = 0
    if (-not [int]::TryParse($run.GetAttribute($name), [ref]$value) -or $value -lt 0) {
        throw "Contador NUnit ausente o invalido ($name). Revisa $xml"
    }
    $counts[$name] = $value
}
$total = $counts.total
$passed = $counts.passed
$failed = $counts.failed
$skipped = $counts.skipped
$inconclusive = $counts.inconclusive
$result = $run.GetAttribute("result")

Write-Host "Total: $total | Pasados: $passed | Fallidos: $failed | Omitidos: $skipped | Inconclusos: $inconclusive"

Write-Host "Codigo de salida Unity: $exitCode"
Write-Host "Estado NUnit: $result"

if ($total -lt 1 -or $passed -ne $total -or $failed -ne 0 -or $skipped -ne 0 -or $inconclusive -ne 0 -or
    $result -ne "Passed" -or $exitCode -ne 0) {
    throw "Pruebas no aprobadas. Revisa el XML y el log."
}

Write-Host "PRUEBAS SUPERADAS"
