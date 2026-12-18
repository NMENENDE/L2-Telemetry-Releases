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
