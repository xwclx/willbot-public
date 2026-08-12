$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$test = Join-Path $env:TEMP 'UOPilotNew.RealBarReadHarness.exe'
& $csc /nologo /target:exe ("/out:" + $test) /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll (Join-Path $root 'src\Model.cs') (Join-Path $root 'src\BarNumberReader.cs') (Join-Path $root 'src\BarReader.cs') (Join-Path $root 'tests\RealBarReadHarness.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilação do harness real falhou.' }
# The harness only calls window-query APIs and CopyFromScreen. It never restores,
# focuses, moves the cursor, clicks, presses a key, or invokes SendInput.
& $test
if ($LASTEXITCODE -ne 0) { throw 'Teste real bloqueado, percentual inválido ou número aceito incoerente com a barra; veja o diagnóstico acima.' }
