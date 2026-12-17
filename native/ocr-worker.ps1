$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
[Console]::InputEncoding=New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding=New-Object System.Text.UTF8Encoding($false)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null=[Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime]
$null=[Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.InMemoryRandomAccessStream,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Globalization.Language,Windows.Globalization,ContentType=WindowsRuntime]
$asTask=[System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'} | Select-Object -First 1
function Await($operation,[Type]$type){$task=$asTask.MakeGenericMethod($type).Invoke($null,@($operation));$task.GetAwaiter().GetResult()}
function Reply($value){[Console]::WriteLine((ConvertTo-Json -InputObject $value -Compress -Depth 7))}
try {
 $english=New-Object Windows.Globalization.Language('en-US')
 $engine=[Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($english)
 if($null -eq $engine){$engine=[Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()}
 if($null -eq $engine){throw 'Windows no tiene un idioma OCR instalado.'}
 Reply @{ready=$true;language=$engine.RecognizerLanguage.LanguageTag}
}catch{Reply @{ready=$false;error=$_.Exception.Message};exit 1}
while($null -ne ($line=[Console]::ReadLine())){
 $stream=$null;$bitmap=$null
 try{
  $request=ConvertFrom-Json -InputObject $line
  $bytes=[Convert]::FromBase64String($request.image)
  $stream=New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
  $writer=New-Object Windows.Storage.Streams.DataWriter($stream)
  $writer.WriteBytes($bytes)
  $null=Await ($writer.StoreAsync()) ([uint32])
  $null=$writer.DetachStream();$writer.Dispose();$stream.Seek(0)
  $decoder=Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
  $bitmap=Await ($decoder.GetSoftwareBitmapAsync([Windows.Graphics.Imaging.BitmapPixelFormat]::Bgra8,[Windows.Graphics.Imaging.BitmapAlphaMode]::Premultiplied)) ([Windows.Graphics.Imaging.SoftwareBitmap])
  $result=Await ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
  $words=New-Object System.Collections.Generic.List[object]
  foreach($ocrLine in $result.Lines){foreach($word in $ocrLine.Words){$box=$word.BoundingRect;$words.Add([pscustomobject]@{text=$word.Text;x=[double]$box.X;y=[double]$box.Y;h=[double]$box.Height;cy=[double]$box.Y+[double]$box.Height/2})}}
  $rows=New-Object System.Collections.Generic.List[object]
  foreach($word in ($words | Sort-Object cy,x)){
   $row=$null
   foreach($candidate in $rows){if([Math]::Abs($candidate.cy-$word.cy) -lt [Math]::Max($candidate.h,$word.h)*0.45){$row=$candidate;break}}
   if($null -eq $row){$row=[pscustomobject]@{cy=$word.cy;h=$word.h;words=(New-Object System.Collections.Generic.List[object])};$rows.Add($row)}
   $row.words.Add($word)
  }
  $lines=@($rows | Sort-Object cy | ForEach-Object {@{text=(($_.words | Sort-Object x | ForEach-Object {$_.text}) -join ' ')}})
  Reply @{ok=$true;lines=$lines;language=$engine.RecognizerLanguage.LanguageTag}
 }catch{Reply @{ok=$false;error=$_.Exception.Message}}
 finally{if($bitmap){$bitmap.Dispose()};if($stream){$stream.Dispose()}}
}
