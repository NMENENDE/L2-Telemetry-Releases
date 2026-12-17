using System;using System.IO;using System.Drawing;using System.Linq;using System.Text.RegularExpressions;using Tesseract;
namespace L2Telemetry {
 public sealed class CastReading{public bool active;public double? progress;public int width;public string name;public string at;}
 public static class CastPixels {
  public static int Width(Bitmap b,int left,int row){int best=0,good=0;for(int y=Math.Max(0,row-3);y<=Math.Min(b.Height-1,row+3);y++){int start=-1;for(int x=Math.Max(0,left-3);x<=Math.Min(b.Width-1,left+3);x++){var c=b.GetPixel(x,y);if(c.B>135&&c.G>85&&c.R<115&&c.B>c.G*1.1&&c.B>c.R*1.5){start=x;break;}}if(start<0)continue;int end=start;while(end<b.Width){var c=b.GetPixel(end,y);if(!(c.B>135&&c.G>85&&c.R<115&&c.B>c.G*1.1&&c.B>c.R*1.5))break;end++;}int width=end-start;if(width>=6){good++;best=Math.Max(best,width);}}return good>=3?best:0;}
 }
 public partial class MainForm {
  CastReading visualCast=new CastReading{at=DateTime.UtcNow.ToString("o")};TesseractEngine castTextEngine;bool castWasActive;string castName="";DateTime lastCastText=DateTime.MinValue,lastCalibrationRead=DateTime.MinValue;double calibratedCastWidth;int calibratedClientWidth,calibratedClientHeight;DateTime probeStopAt=DateTime.MaxValue;
  void ReadVisualCast(Rectangle client,DateTime at){
   var rect=Native.Region(client,47.3,82.3,12,3.2);if(!Native.Uncovered(gameHandle==IntPtr.Zero?Native.Find(settings.Player).Handle:gameHandle,rect))return;
   using(var image=Native.Capture(rect,1)){
    int left=20+(int)Math.Round(client.Width*.476953125)-(rect.X-client.X),row=20+(int)Math.Round(client.Height*.8375)-(rect.Y-client.Y);int width=CastPixels.Width(image,left,row);
    bool active=width>0;if(!active){castWasActive=false;visualCast=new CastReading{active=false,at=at.ToString("o"),name=castName};return;}
    if(!castWasActive){castName="";lastCastText=DateTime.MinValue;}castWasActive=true;
    if((at-lastCastText).TotalMilliseconds>300&&String.IsNullOrEmpty(castName)){
     lastCastText=at;if(castTextEngine==null){castTextEngine=new TesseractEngine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tessdata"),"eng",EngineMode.LstmOnly);}
     var area=new Rectangle(Math.Max(0,left-2),Math.Max(0,row-22),Math.Min(230,image.Width-left),20);using(var label=image.Clone(area,System.Drawing.Imaging.PixelFormat.Format32bppArgb))using(var enlarged=Native.Enlarge(label,3))using(var stream=new MemoryStream()){
      WhiteText(enlarged,130);enlarged.Save(stream,System.Drawing.Imaging.ImageFormat.Png);using(var pix=Pix.LoadFromMemory(stream.ToArray()))using(var page=castTextEngine.Process(pix,PageSegMode.SingleLine)){string text=Regex.Replace(page.GetText().Trim(),@"[^A-Za-z0-9 '\-]","");if(page.GetMeanConfidence()>.55&&Regex.IsMatch(text,@"^[A-Za-z][A-Za-z '\-]{2,45}$"))castName=text;}
     }
    }
    if((at-lastCalibrationRead).TotalSeconds>2){lastCalibrationRead=at;string file=Path.Combine(store.Root,"cast-calibration.json");if(File.Exists(file)){try{var c=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(file));calibratedCastWidth=Convert.ToDouble(c["width"]);calibratedClientWidth=Convert.ToInt32(c["clientWidth"]);calibratedClientHeight=Convert.ToInt32(c["clientHeight"]);}catch{calibratedCastWidth=0;}}}
    visualCast=new CastReading{active=true,width=width,name=castName,at=at.ToString("o"),progress=calibratedCastWidth>20&&calibratedClientWidth==client.Width&&calibratedClientHeight==client.Height?(double?)Math.Min(1,width/calibratedCastWidth):null};
   }
  }
 }
}

