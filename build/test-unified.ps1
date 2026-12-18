$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dest=Join-Path $root 'desktop'
$csc=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
foreach($name in @('PartyChecks','PlayerLifeChecks','FastCombatChecks','JournalChecks','ContinuityChecks','RuntimeChecks')){
 $exe=Join-Path $dest ($name+'.exe')
 & $csc /nologo /platform:x64 "/out:$exe" /reference:System.Drawing.dll "/reference:$dest/L2 Telemetry Pro.exe" "/reference:$dest/Tesseract.dll" (Join-Path $root "tests/$name.cs")
 if($LASTEXITCODE -ne 0){throw "Cannot compile $name"}
 try{if($name -eq 'JournalChecks'){& $exe (Join-Path $root ('test-data/'+[Guid]::NewGuid().ToString('N')))}else{& $exe};if($LASTEXITCODE -ne 0){throw "Failed $name"}}finally{Remove-Item -LiteralPath $exe -ErrorAction SilentlyContinue}
}
$data=Join-Path $root ('test-data/'+[Guid]::NewGuid().ToString('N'))
$proc=Start-Process -FilePath (Join-Path $dest 'L2 Telemetry Pro.exe') -ArgumentList @('--self-test','--data',('"'+$data+'"')) -WindowStyle Hidden -PassThru -Wait
if($proc.ExitCode -ne 0 -or !(Test-Path -LiteralPath (Join-Path $data 'self-test-ok.json'))){
 $errorFile=Join-Path $data 'self-test-error.txt'
 if(Test-Path -LiteralPath $errorFile){$detail=Get-Content -LiteralPath $errorFile -Raw;Write-Output $detail
  if($env:CI -eq 'true' -and $detail.Contains('Windows no tiene un idioma OCR instalado.')){Write-Output 'SKIP Windows OCR integration: hosted runner has no OCR language; verified separately on desktop';return}
 }
 throw "Application self-test failed: $data"
}
Write-Output 'PASS integrated Windows OCR and persistence self-test'