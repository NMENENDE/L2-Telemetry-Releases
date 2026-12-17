using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Text.RegularExpressions;using System.Threading;using Tesseract;
namespace L2Telemetry {
 public static class HudRatioParser{
  public static string Parse(string text){var m=Regex.Match((text??"").Trim(),@"^(\d{1,7})\s*/\s*(\d{1,7})$");long a,b;if(!m.Success||!Int64.TryParse(m.Groups[1].Value,out a)||!Int64.TryParse(m.Groups[2].Value,out b)||b<=0||b>1000000||a>b)return null;return a+" / "+b;}
 }
 public partial class MainForm {
  TesseractEngine liveHud;readonly object hudLock=new object();System.Threading.Timer hudSampler;int hudBusy;bool hudStopping,hudAvailable;DateTime hudReadAt;LifeReading hudLife;int hudZeroHits;
  readonly Dictionary<string,long> hudMaximum=new Dictionary<string,long>();readonly Dictionary<string,DateTime> hudTimes=new Dictionary<string,DateTime>();
  readonly Dictionary<string,string> pendingHud=new Dictionary<string,string>();readonly Dictionary<string,DateTime> pendingHudAt=new Dictionary<string,DateTime>();
  bool HudActive(){lock(hudLock)return armed&&hudAvailable&&(DateTime.UtcNow-hudReadAt).TotalSeconds<3;}
  void ApplyHud(){lock(hudLock){foreach(var p in pendingHud)vitals[p.Key]=p.Value;foreach(var p in pendingHudAt)hudTimes[p.Key]=p.Value;if(pendingHudAt.Count>0)dash.VitalsAt=pendingHudAt.Values.Max();dash.Vitals=new Dictionary<string,string>(vitals);if(session!=null)session.Life=PlayerLife.Newest(session.Life,hudLife);}}
  void StartHudSampler(){hudSampler=new System.Threading.Timer(s=>SampleHud(),null,300,1000);}
  static void WhiteText(Bitmap b,int threshold){var data=b.LockBits(new Rectangle(0,0,b.Width,b.Height),System.Drawing.Imaging.ImageLockMode.ReadWrite,System.Drawing.Imaging.PixelFormat.Format32bppArgb);try{var bytes=new byte[data.Stride*data.Height];System.Runtime.InteropServices.Marshal.Copy(data.Scan0,bytes,0,bytes.Length);for(int i=0;i<bytes.Length;i+=4){byte v=(byte)(Math.Min(bytes[i],Math.Min(bytes[i+1],bytes[i+2]))>threshold?0:255);bytes[i]=bytes[i+1]=bytes[i+2]=v;bytes[i+3]=255;}System.Runtime.InteropServices.Marshal.Copy(bytes,0,data.Scan0,bytes.Length);}finally{b.UnlockBits(data);}}
  void SampleHud(){if(!armed||closing||hudStopping||Interlocked.Exchange(ref hudBusy,1)!=0)return;try{var game=Native.Find(settings.Player);if(game==null||Native.IsIconic(game.Handle)||Native.GetForegroundWindow()!=game.Handle){lock(hudLock)hudAvailable=false;return;}var client=Native.Client(game.Handle);if(client.Width<400||client.Height<300)return;
   if(liveHud==null){liveHud=new TesseractEngine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tessdata"),"eng",EngineMode.LstmOnly);liveHud.SetVariable("tessedit_char_whitelist","0123456789/");}
   string[] keys={"CP","HP","MP"};var log=new List<string>();bool observed=false;
   for(int i=0;i<3;i++){var rect=Native.Region(client,6.6,1.75+i,6.8,1.05);if(!Native.Uncovered(game.Handle,rect))continue;var reads=new List<string>();using(var original=Native.Capture(rect,5))foreach(int threshold in new[]{115,135})using(var bmp=new Bitmap(original))using(var stream=new MemoryStream()){WhiteText(bmp,threshold);bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);using(var pix=Pix.LoadFromMemory(stream.ToArray()))using(var page=liveHud.Process(pix,PageSegMode.SingleLine)){string text=page.GetText().Trim(),pair=HudRatioParser.Parse(text);log.Add(keys[i]+" "+threshold+": "+text);if(pair!=null)reads.Add(pair);}}
    if(Native.GetForegroundWindow()!=game.Handle||!Native.Uncovered(game.Handle,rect))return;
    var accepted=reads.GroupBy(x=>x).FirstOrDefault(x=>x.Count()>=2);if(accepted==null)continue;long maximum=Int64.Parse(accepted.Key.Split('/')[1].Trim()),previous;
    lock(hudLock){if(hudStopping||game.Handle!=gameHandle)return;if(hudMaximum.TryGetValue(keys[i],out previous)&&previous==maximum){pendingHud[keys[i]]=accepted.Key;pendingHudAt[keys[i]]=DateTime.UtcNow;if(keys[i]=="HP"){long current=Int64.Parse(accepted.Key.Split('/')[0].Trim());hudZeroHits=current==0?hudZeroHits+1:0;if(current>0||hudZeroHits>=2)hudLife=new LifeReading{state=current==0?"dead":"alive",at=DateTime.UtcNow.ToString("o"),source="hud"};}observed=true;}hudMaximum[keys[i]]=maximum;}
   }
   lock(hudLock){hudAvailable=observed;if(observed)hudReadAt=DateTime.UtcNow;}File.WriteAllLines(Path.Combine(store.Root,"hud-readings.txt"),log);
  }catch(Exception ex){lock(hudLock)hudAvailable=false;LogCaptureError("hud",ex);}finally{if(hudStopping&&liveHud!=null){liveHud.Dispose();liveHud=null;}Volatile.Write(ref hudBusy,0);}}
  void ResetHud(){lock(hudLock){hudLife=null;hudZeroHits=0;hudAvailable=false;pendingHud.Clear();pendingHudAt.Clear();hudMaximum.Clear();}vitals.Clear();hudTimes.Clear();dash.VitalsAt=DateTime.MinValue;}
  void StopHudSampler(){hudStopping=true;if(hudSampler!=null)hudSampler.Dispose();if(Interlocked.CompareExchange(ref hudBusy,1,0)==0&&liveHud!=null){liveHud.Dispose();liveHud=null;}}
 }
}
