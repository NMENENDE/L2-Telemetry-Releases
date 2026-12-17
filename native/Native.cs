using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace L2Telemetry {
 public class WindowTarget {public IntPtr Handle;public string Title;public int Pid;}
 public static class Native {
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flags);
  public static bool Uncovered(IntPtr window,Rectangle region){for(int y=region.Top+2;y<region.Bottom;y+=24)for(int x=region.Left+2;x<region.Right;x+=24)if(GetAncestor(WindowFromPoint(new Point(x,y)),2)!=window)return false;return GetAncestor(WindowFromPoint(new Point(region.Right-2,region.Bottom-2)),2)==window;}
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder text,int max);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
  [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect rect);
  [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point pt);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback,IntPtr arg);
  delegate bool EnumCallback(IntPtr h,IntPtr arg);
  [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;}
  public static string[] Players(){var players=new List<string>();EnumWindows(delegate(IntPtr h,IntPtr arg){if(!IsWindowVisible(h))return true;var text=new StringBuilder(1024);GetWindowText(h,text,text.Capacity);string title=text.ToString();if(title.StartsWith("LU4 - ",StringComparison.OrdinalIgnoreCase)&&title.Substring(6).Trim().Length>0)players.Add(title.Substring(6).Trim());return true;},IntPtr.Zero);return players.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}
  public static WindowTarget Find(string player){
   WindowTarget found=null;EnumWindows(delegate(IntPtr h,IntPtr arg){if(!IsWindowVisible(h))return true;var text=new StringBuilder(1024);GetWindowText(h,text,text.Capacity);string title=text.ToString();if(title.StartsWith("LU4 - ",StringComparison.OrdinalIgnoreCase)&&title.Substring(6).Trim().Equals(player,StringComparison.OrdinalIgnoreCase)){int pid;GetWindowThreadProcessId(h,out pid);found=new WindowTarget {Handle=h,Title=title,Pid=pid};return false;}return true;},IntPtr.Zero);return found;
  }
  public static Rectangle Client(IntPtr h){Rect r;if(!GetClientRect(h,out r))throw new InvalidOperationException("No se pudo leer el área del juego.");Point p=new Point(0,0);if(!ClientToScreen(h,ref p))throw new InvalidOperationException("No se pudo localizar la ventana del juego.");return new Rectangle(p.X,p.Y,r.Right-r.Left,r.Bottom-r.Top);}
  public static Rectangle Region(Rectangle client,double x,double y,double w,double h){
   if(x<0||y<0||w<=0||h<=0||x+w>100.001||y+h>100.001)throw new ArgumentException("El recorte queda fuera de la ventana.");
   return new Rectangle(client.X+(int)Math.Round(client.Width*x/100),client.Y+(int)Math.Round(client.Height*y/100),Math.Max(1,(int)Math.Round(client.Width*w/100)),Math.Max(1,(int)Math.Round(client.Height*h/100)));
  }
  public static Bitmap Capture(Rectangle r,int scale){
   using(var raw=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb)){
    using(var g=Graphics.FromImage(raw))g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
    return Enlarge(raw,scale);
   }
  }
  public static Bitmap Enlarge(Bitmap raw,int scale){var result=new Bitmap(raw.Width*scale+40,raw.Height*scale+40,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(result)){g.Clear(Color.Black);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(raw,new Rectangle(20,20,raw.Width*scale,raw.Height*scale));}return result;}
  public static void PrepareMoney(Bitmap bitmap){var data=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);try{int length=data.Stride*data.Height;var bytes=new byte[length];Marshal.Copy(data.Scan0,bytes,0,length);for(int i=0;i<length;i+=4){byte v=(byte)(Math.Max(bytes[i],Math.Max(bytes[i+1],bytes[i+2]))>=140?0:255);bytes[i]=bytes[i+1]=bytes[i+2]=v;bytes[i+3]=255;}Marshal.Copy(bytes,0,data.Scan0,length);}finally{bitmap.UnlockBits(data);}}
 }
 public class OcrResponse { public string[] Lines;public string Language; }
 public class OcrClient : IDisposable {
  Process process;JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024};public string Language="";
  public async Task Start(){
   string script;using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ocr-worker.ps1"))using(var reader=new StreamReader(stream,Encoding.UTF8))script=reader.ReadToEnd();
   var info=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script))){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=new UTF8Encoding(false),StandardErrorEncoding=new UTF8Encoding(false)};
   process=Process.Start(info);process.ErrorDataReceived+=(s,e)=>{};process.BeginErrorReadLine();
   var ready=await Read();if(!ready.ContainsKey("ready")||!(bool)ready["ready"])throw new InvalidOperationException(ready.ContainsKey("error")?(string)ready["error"]:"No se pudo iniciar el OCR de Windows.");Language=(string)ready["language"];
  }
  async Task<Dictionary<string,object>> Read(){var read=process.StandardOutput.ReadLineAsync();if(await Task.WhenAny(read,Task.Delay(15000))!=read){Dispose();throw new TimeoutException("Windows OCR no respondió en 15 segundos.");}string line=await read;if(line==null)throw new InvalidOperationException("El proceso OCR se cerró.");return json.Deserialize<Dictionary<string,object>>(line);}
  public static Size OcrSize(int width,int height){double scale=Math.Min(1d,2000d/Math.Max(width,height));return new Size(Math.Max(1,(int)(width*scale)),Math.Max(1,(int)(height*scale)));}
  public async Task<OcrResponse> Recognize(Bitmap bitmap){
   var safe=OcrSize(bitmap.Width,bitmap.Height);if(safe.Width!=bitmap.Width||safe.Height!=bitmap.Height){using(var resized=new Bitmap(safe.Width,safe.Height)){using(var g=Graphics.FromImage(resized)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(bitmap,new Rectangle(Point.Empty,safe));}return await Recognize(resized);}}
   using(var stream=new MemoryStream()){bitmap.Save(stream,ImageFormat.Png);await process.StandardInput.WriteLineAsync(json.Serialize(new {image=Convert.ToBase64String(stream.ToArray())}));await process.StandardInput.FlushAsync();}
   var response=await Read();if(!response.ContainsKey("ok")||!(bool)response["ok"])throw new InvalidOperationException(response.ContainsKey("error")?(string)response["error"]:"Error OCR.");
   var lines=new List<string>();foreach(var item in (System.Collections.IEnumerable)response["lines"]){var row=(Dictionary<string,object>)item;lines.Add((string)row["text"]);}return new OcrResponse {Lines=lines.ToArray(),Language=(string)response["language"]};
  }
  public void Dispose(){if(process!=null){try{process.StandardInput.Close();if(!process.HasExited&&!process.WaitForExit(500))process.Kill();}catch{}process.Dispose();process=null;}}
 }
 public class Store {
  public readonly string Root;JavaScriptSerializer json=new JavaScriptSerializer {MaxJsonLength=Int32.MaxValue,RecursionLimit=200};
  public Store(string path){Root=path;Directory.CreateDirectory(Path.Combine(Root,"sesiones"));}
  public CaptureSettings LoadSettings(){try{return json.Deserialize<CaptureSettings>(File.ReadAllText(Path.Combine(Root,"configuracion.json")))??new CaptureSettings();}catch{return new CaptureSettings();}}
  public void SaveSettings(CaptureSettings settings){Atomic(Path.Combine(Root,"configuracion.json"),json.Serialize(settings));}
  public void Save(Session session){if(session!=null)Atomic(Path.Combine(Root,"sesiones",session.Id+".json"),json.Serialize(session));}
  public string[] List(){return Directory.GetFiles(Path.Combine(Root,"sesiones"),"*.json").OrderByDescending(x=>x).ToArray();}
  public Session Load(string path){return json.Deserialize<Session>(File.ReadAllText(path));}
  static void Atomic(string path,string content){string tmp=path+".tmp";File.WriteAllText(tmp,content,new UTF8Encoding(false));if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
 }
}
