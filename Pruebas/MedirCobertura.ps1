<#
.SYNOPSIS
    Mide la cobertura de líneas de Buddy.Core al ejecutar las comprobaciones de PruebasConsola.

.DESCRIPTION
    1. Compila PruebasConsola.
    2. Ejecuta PruebasConsola.exe con Microsoft.CodeCoverage.Console.exe, incluido en Visual Studio.
    3. Convierte el resultado a formato Cobertura (XML).
    4. Muestra tres cifras: Buddy.Core completo, la carpeta Controllers y los archivos *Controller.cs,
       además de una tabla por controlador.

    Los porcentajes globales se calculan sumando líneas cubiertas y líneas totales, nunca promediando
    porcentajes. Si las comprobaciones no terminan con 0 fallidas, el script se detiene sin calcular nada.
    Los resultados se guardan en TestResults\cobertura, carpeta excluida de Git.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Pruebas\MedirCobertura.ps1
#>
param(
    [decimal]$Minimo = 60
)

$ErrorActionPreference = 'Stop'

$raiz = Split-Path $PSScriptRoot -Parent
$proyectoPruebas = Join-Path $raiz 'Pruebas\PruebasConsola'
$ejecutable = Join-Path $proyectoPruebas 'bin\Debug\net10.0-windows\PruebasConsola.exe'
$configuracion = Join-Path $PSScriptRoot 'configuracion-cobertura.xml'
$carpetaControllers = Join-Path $raiz 'Buddy.Core\Controllers'
$salida = Join-Path $raiz 'TestResults\cobertura'
$archivoCoverage = Join-Path $salida 'consola.coverage'
$archivoCobertura = Join-Path $salida 'consola.cobertura.xml'

# Herramienta de cobertura incluida en Visual Studio, localizada con vswhere.
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$instalacion = & $vswhere -latest -products * -property installationPath
$herramienta = Join-Path $instalacion 'Common7\IDE\Extensions\Microsoft\CodeCoverage.Console\Microsoft.CodeCoverage.Console.exe'
if (-not (Test-Path $herramienta)) {
    throw "No se encontró Microsoft.CodeCoverage.Console.exe en $instalacion."
}

# Se eliminan los resultados anteriores para no confundirlos con los de esta ejecución.
New-Item -ItemType Directory -Force $salida | Out-Null
Remove-Item $archivoCoverage, $archivoCobertura -ErrorAction SilentlyContinue

Write-Host 'Compilando PruebasConsola...'
dotnet build $proyectoPruebas -nologo -v q | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'La compilación falló.' }

Write-Host 'Ejecutando las comprobaciones con medición de cobertura...'
$consola = & $herramienta collect --nologo -s $configuracion -o $archivoCoverage $ejecutable
$codigoSalida = $LASTEXITCODE
$resultado = $consola | Where-Object { $_ -match '^Resultado: \d+ aprobadas, \d+ fallidas\.$' } | Select-Object -Last 1
$consola | Where-Object { $_ -match '^  FALLO ' } | Out-Host
if ($codigoSalida -ne 0 -or $resultado -notmatch ', 0 fallidas\.$' -or -not (Test-Path $archivoCoverage)) {
    throw "Medición descartada: las comprobaciones no terminaron correctamente (código $codigoSalida; '$resultado')."
}
Write-Host $resultado

& $herramienta merge --nologo $archivoCoverage -f cobertura -o $archivoCobertura | Out-Null
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $archivoCobertura)) { throw 'No se pudo generar el archivo Cobertura.' }

# Cada línea del código fuente se cuenta una sola vez, aunque aparezca en varios métodos o clases.
[xml]$xml = Get-Content $archivoCobertura -Raw -Encoding UTF8
$lineas = @{}
foreach ($clase in $xml.SelectNodes('//class')) {
    $archivo = [IO.Path]::GetFullPath($clase.filename)
    foreach ($linea in $clase.SelectNodes('lines/line')) {
        $clave = "$archivo|$($linea.number)"
        $cubierta = [long]$linea.hits -gt 0
        if (-not $lineas.ContainsKey($clave) -or $cubierta) { $lineas[$clave] = $cubierta }
    }
}
$detalle = foreach ($entrada in $lineas.GetEnumerator()) {
    $partes = $entrada.Key.Split('|')
    [pscustomobject]@{ Archivo = $partes[0]; Cubierta = $entrada.Value }
}

function Get-Resumen([string]$nombre, $lineasGrupo) {
    $total = @($lineasGrupo).Count
    $cubiertas = @($lineasGrupo | Where-Object Cubierta).Count
    $porcentaje = if ($total -gt 0) { [math]::Round(100 * $cubiertas / $total, 2) } else { 0 }
    [pscustomobject]@{ Ambito = $nombre; Cubiertas = $cubiertas; Totales = $total; Porcentaje = $porcentaje }
}

$prefijoCore = (Join-Path $raiz 'Buddy.Core') + '\'
$prefijoControllers = $carpetaControllers + '\'
$lineasCore = $detalle | Where-Object { $_.Archivo.StartsWith($prefijoCore, [StringComparison]::OrdinalIgnoreCase) }
$lineasCarpeta = $lineasCore | Where-Object { $_.Archivo.StartsWith($prefijoControllers, [StringComparison]::OrdinalIgnoreCase) }

# Los controladores se toman del disco, para incluir también los que no tengan líneas cubiertas.
$controladores = Get-ChildItem $carpetaControllers -Filter '*Controller.cs' | Sort-Object Name
$tabla = foreach ($controlador in $controladores) {
    $lineasControlador = $lineasCarpeta | Where-Object { $_.Archivo -ieq $controlador.FullName }
    if (@($lineasControlador).Count -eq 0) {
        throw "$($controlador.Name) no aparece en el resultado de cobertura; la medición no es válida."
    }
    Get-Resumen $controlador.BaseName $lineasControlador
}
$nombresControladores = $controladores | ForEach-Object FullName
$lineasControladores = $lineasCarpeta | Where-Object { $nombresControladores -icontains $_.Archivo }

Write-Host ''
Write-Host 'Cobertura de líneas por controlador'
$tabla | Sort-Object Porcentaje | Format-Table Ambito, Cubiertas, Totales, @{ Label = 'Porcentaje'; Expression = { '{0:N2} %' -f $_.Porcentaje } },
    @{ Label = "Alcanza $Minimo %"; Expression = { if ($_.Porcentaje -ge $Minimo) { 'Sí' } else { 'No' } } } -AutoSize | Out-Host

Write-Host 'Cifras globales (suma de líneas, no promedio de porcentajes)'
@(
    Get-Resumen 'A. Buddy.Core completo' $lineasCore
    Get-Resumen 'B. Carpeta Controllers' $lineasCarpeta
    Get-Resumen "C. Los $(@($controladores).Count) controladores (*Controller.cs)" $lineasControladores
) | Format-Table Ambito, Cubiertas, Totales, @{ Label = 'Porcentaje'; Expression = { '{0:N2} %' -f $_.Porcentaje } } -AutoSize | Out-Host

Write-Host "Resultados guardados en $salida"
