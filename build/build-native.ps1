$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$src=Join-Path $root 'native'
$dest=Join-Path $root 'native-runtime'
$files=@('TelemetryCore.cs','Native.cs','Dashboard.cs','App.cs','Program.cs','AssemblyInfo.cs','NumericOcr.cs','Tablet.cs','Toggles.cs','Loot.cs','VisualToggles.cs','Bridge.cs','LiveVitals.cs','ChatSampler.cs','VisualCast.cs','CaptureSpool.cs','PartyRoster.cs','PartySampler.cs','PlayerLife.cs','FastCombat.cs') | ForEach-Object {Join-Path $src $_}
$csc=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ "/out:$dest/L2Capture.exe" "/win32manifest:$src/app.manifest" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll "/reference:$dest/Tesseract.dll" "/resource:$src/ocr-worker.ps1,ocr-worker.ps1" $files
if($LASTEXITCODE -ne 0){throw 'Falló la compilación nativa'}
$test=Join-Path $root 'tests/PartyChecks.cs'
$roster=Join-Path $src 'PartyRoster.cs'
$testExe=Join-Path $root 'tests/PartyChecks.exe'
& $csc /nologo "/out:$testExe" $roster $test
if($LASTEXITCODE -ne 0){throw 'Falló la compilación de pruebas'}
& $testExe
if($LASTEXITCODE -ne 0){throw 'Fallaron las pruebas de party'}
$runtimeTest=Join-Path $root 'tests/RuntimeChecks.cs'
$runtimeTestExe=Join-Path $dest 'RuntimeChecks.exe'
& $csc /nologo /platform:x64 "/out:$runtimeTestExe" /reference:System.Drawing.dll "/reference:$dest/Tesseract.dll" $runtimeTest
if($LASTEXITCODE -ne 0){throw 'Falló la compilación de prueba OCR'}
& $runtimeTestExe
if($LASTEXITCODE -ne 0){throw 'El runtime OCR no pudo cargar o reconocer texto'}
Remove-Item -LiteralPath $runtimeTestExe
$lifeTest=Join-Path $root 'tests/PlayerLifeChecks.cs'
$lifeTestExe=Join-Path $dest 'PlayerLifeChecks.exe'
& $csc /nologo /platform:x64 "/out:$lifeTestExe" "/reference:$dest/L2Capture.exe" $lifeTest
if($LASTEXITCODE -ne 0){throw 'Falló la compilación de pruebas de vida'}
& $lifeTestExe
if($LASTEXITCODE -ne 0){throw 'Fallaron las pruebas de vida y ratios'}
Remove-Item -LiteralPath $lifeTestExe
$fastTest=Join-Path $root 'tests/FastCombatChecks.cs'
$fastTestExe=Join-Path $dest 'FastCombatChecks.exe'
& $csc /nologo /platform:x64 "/out:$fastTestExe" "/reference:$dest/L2Capture.exe" $fastTest
if($LASTEXITCODE -ne 0){throw 'Fast combat tests failed to compile'}
& $fastTestExe
if($LASTEXITCODE -ne 0){throw 'Fast combat tests failed'}
Remove-Item -LiteralPath $fastTestExe
