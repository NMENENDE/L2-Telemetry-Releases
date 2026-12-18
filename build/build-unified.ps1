$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$src=Join-Path $root 'native'
$dest=Join-Path $root 'desktop'
$runtime=Join-Path $root 'native-runtime'
New-Item -ItemType Directory -Path $dest -Force | Out-Null
foreach($name in @('Tesseract.dll','licenses','tessdata','x64')){Copy-Item -LiteralPath (Join-Path $runtime $name) -Destination $dest -Recurse -Force}
$sdk=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'webview2.json') -Raw | ConvertFrom-Json
$version=$sdk.version
$vendor=Join-Path $root 'vendor/webview2'
if(!(Test-Path -LiteralPath (Join-Path $vendor 'lib/net462/Microsoft.Web.WebView2.Core.dll'))){
  New-Item -ItemType Directory -Path (Join-Path $root 'vendor') -Force | Out-Null
  $zip=Join-Path $root 'vendor/webview2.zip'
  Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $zip
  if((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant() -ne $sdk.sha256){throw 'WebView2 SDK checksum mismatch'}
  Expand-Archive -LiteralPath $zip -DestinationPath $vendor -Force
}
Copy-Item -LiteralPath (Join-Path $vendor 'LICENSE.txt') -Destination (Join-Path $dest 'licenses/WebView2-LICENSE.txt') -Force
Copy-Item -LiteralPath (Join-Path $vendor 'lib/net462/Microsoft.Web.WebView2.Core.dll') -Destination $dest -Force
Copy-Item -LiteralPath (Join-Path $vendor 'lib/net462/Microsoft.Web.WebView2.WinForms.dll') -Destination $dest -Force
Copy-Item -LiteralPath (Join-Path $vendor 'runtimes/win-x64/native/WebView2Loader.dll') -Destination $dest -Force
New-Item -ItemType Directory -Path (Join-Path $dest 'ui') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'app/dashboard') -Destination (Join-Path $dest 'ui') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $root 'app/splash.html') -Destination (Join-Path $dest 'ui') -Force
$framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$metadata=Join-Path $env:WINDIR 'System32/WinMetadata'
$refs=@('Windows.Foundation.winmd','Windows.Media.winmd','Windows.Storage.winmd','Windows.Graphics.winmd','Windows.Globalization.winmd') | ForEach-Object {'/reference:'+(Join-Path $metadata $_)}
$files=@('TelemetryCore.cs','Native.cs','Dashboard.cs','App.cs','Program.cs','AssemblyInfo.cs','NumericOcr.cs','Tablet.cs','Toggles.cs','Loot.cs','VisualToggles.cs','Bridge.cs','LiveVitals.cs','ChatSampler.cs','VisualCast.cs','CaptureSpool.cs','PartyRoster.cs','PartySampler.cs','PlayerLife.cs','FastCombat.cs','WindowsOcr.cs','CaptureJournal.cs','UnifiedView.cs','UnifiedUpdates.cs') | ForEach-Object {Join-Path $src $_}
& (Join-Path $framework 'csc.exe') /nologo /target:winexe /platform:x64 /optimize+ "/out:$dest/L2 Telemetry Pro.exe" "/win32manifest:$src/app.manifest" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll "/reference:$framework/System.Runtime.dll" "/reference:$framework/System.Runtime.WindowsRuntime.dll" "/reference:$dest/Tesseract.dll" "/reference:$dest/Microsoft.Web.WebView2.Core.dll" "/reference:$dest/Microsoft.Web.WebView2.WinForms.dll" $refs $files
if($LASTEXITCODE -ne 0){throw 'Unified app compilation failed'}
@'
<?xml version="1.0" encoding="utf-8"?>
<configuration><startup useLegacyV2RuntimeActivationPolicy="true"><supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8"/></startup></configuration>
'@ | Set-Content -LiteralPath (Join-Path $dest 'L2 Telemetry Pro.exe.config') -Encoding utf8
