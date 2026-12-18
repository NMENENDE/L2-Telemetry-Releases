using System;using System.IO;using System.Linq;using System.Net;using System.Threading.Tasks;using System.Collections.Generic;using System.Security.Cryptography;using System.Web.Script.Serialization;
namespace L2Telemetry {
 public static class UnifiedUpdates {
  public static async Task<string> Check(string data,Version current,Action<string,int> progress){
   try{progress("Buscando actualizaciones…",10);string api="https://api.github.com/repos/NMENENDE/L2-Telemetry-Releases/releases/latest";string text;
    using(var client=new WebClient()){client.Headers[HttpRequestHeader.UserAgent]="L2TelemetryPro/"+current;var task=client.DownloadStringTaskAsync(api);if(await Task.WhenAny(task,Task.Delay(15000))!=task){client.CancelAsync();progress("Canal sin respuesta · iniciando versión actual",100);return null;}text=await task;}
    var json=new JavaScriptSerializer{MaxJsonLength=4000000};var release=json.Deserialize<Dictionary<string,object>>(text);Version latest;
    if(!Version.TryParse(((string)release["tag_name"]).TrimStart('v','V'),out latest)||latest<=current){progress("Versión "+current.ToString(3)+" · al día",100);return null;}
    var assets=((System.Collections.IEnumerable)release["assets"]).Cast<object>().Select(x=>(Dictionary<string,object>)x);var asset=assets.FirstOrDefault(x=>String.Equals((string)x["name"],"L2TelemetryPro-Setup-"+latest.ToString(3)+".exe",StringComparison.Ordinal));if(asset==null)throw new InvalidDataException("La versión no tiene instalador.");
    string url=(string)asset["browser_download_url"],digest=asset.ContainsKey("digest")?asset["digest"] as string:null;
    if(!url.StartsWith("https://github.com/NMENENDE/L2-Telemetry-Releases/releases/download/",StringComparison.Ordinal)||String.IsNullOrEmpty(digest)||!digest.StartsWith("sha256:"))throw new InvalidDataException("Instalador sin verificación disponible.");
    string folder=Path.Combine(data,"updates");Directory.CreateDirectory(folder);string final=Path.Combine(folder,"L2TelemetryPro-Setup-"+latest.ToString(3)+".exe"),temp=final+".download";
    using(var client=new WebClient()){client.Headers[HttpRequestHeader.UserAgent]="L2TelemetryPro/"+current;client.DownloadProgressChanged+=(s,e)=>progress("Descargando "+latest.ToString(3)+" · "+e.ProgressPercentage+"%",e.ProgressPercentage);var task=client.DownloadFileTaskAsync(new Uri(url),temp);if(await Task.WhenAny(task,Task.Delay(600000))!=task){client.CancelAsync();throw new TimeoutException("La descarga tardó demasiado.");}await task;}
    string actual;using(var file=File.OpenRead(temp))using(var sha=SHA256.Create())actual="sha256:"+String.Concat(sha.ComputeHash(file).Select(b=>b.ToString("x2")));
    if(!String.Equals(actual,digest,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("No coincide el checksum del instalador.");
    if(File.Exists(final))File.Delete(final);File.Move(temp,final);progress("Actualización verificada · reiniciando…",100);return final;
   }catch(Exception ex){try{File.AppendAllText(Path.Combine(data,"actualizador.jsonl"),new JavaScriptSerializer().Serialize(new{at=DateTime.UtcNow.ToString("o"),message=ex.GetType().Name+": "+ex.Message.Split('\n')[0]})+Environment.NewLine);}catch{}progress("Actualizador sin conexión · iniciando versión actual",100);return null;}
  }
 }
}
