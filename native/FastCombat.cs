using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Threading;using System.Web.Script.Serialization;using Tesseract;
namespace L2Telemetry {
 public sealed class FastCombatReading {public string at {get;set;}public string kind {get;set;}public long value {get;set;}public string source {get;set;}}
 public sealed class FastCombatTracker {
  Dictionary<string,int> previous;public FastCombatReading Latest {get;private set;}
  string Key(GameEvent e){return e.Kind+":"+e.Value;}
  public FastCombatReading Observe(IEnumerable<GameEvent> events,string player,DateTime at){var own=events.Where(e=>e.Value>0&&e.Value<=10000000&&(e.Kind=="damage_out"&&String.Equals(e.Actor,player,StringComparison.OrdinalIgnoreCase)||e.Kind=="damage_in"&&String.Equals(e.Target,player,StringComparison.OrdinalIgnoreCase))).ToArray();var counts=own.GroupBy(Key).ToDictionary(g=>g.Key,g=>g.Count());GameEvent fresh=null;if(previous!=null)foreach(var e in own){int before;previous.TryGetValue(Key(e),out before);if(counts[Key(e)]>before)fresh=e;}previous=counts;if(fresh!=null)Latest=new FastCombatReading{at=at.ToString("o"),kind=fresh.Kind,value=fresh.Value,source="visual-chat"};return Latest;}
  public void Reset(){previous=null;Latest=null;}
 }
 public partial class MainForm {
  readonly object fastCombatLock=new object();readonly FastCombatTracker fastCombatTracker=new FastCombatTracker();System.Threading.Timer fastCombatSampler;TesseractEngine fastCombatEngine;int fastCombatBusy;bool fastCombatStopping,fastCombatAvailable;
  void StartFastCombat(){fastCombatSampler=new System.Threading.Timer(s=>SampleFastCombat(),null,600,800);}
  void ResetFastCombat(){lock(fastCombatLock){fastCombatTracker.Reset();fastCombatAvailable=false;}}
  FastCombatReading CurrentFastCombat(){lock(fastCombatLock){var x=fastCombatTracker.Latest;DateTime at;return armed&&fastCombatAvailable&&x!=null&&DateTime.TryParse(x.at,out at)&&(DateTime.UtcNow-at.ToUniversalTime()).TotalSeconds<2.5?x:null;}}
  void SampleFastCombat(){if(!armed||closing||fastCombatStopping||Interlocked.Exchange(ref fastCombatBusy,1)!=0)return;try{var game=Native.Find(settings.Player);if(game==null||Native.IsIconic(game.Handle)||Native.GetForegroundWindow()!=game.Handle||ChatBacklog()<3){ResetFastCombat();return;}var client=Native.Client(game.Handle);double height=Math.Min(settings.ChatHeight,11);var rect=Native.Region(client,settings.ChatX,settings.ChatY+settings.ChatHeight-height,settings.ChatWidth,height);if(!Native.Uncovered(game.Handle,rect)){ResetFastCombat();return;}
   if(fastCombatEngine==null)fastCombatEngine=new TesseractEngine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tessdata"),"eng",EngineMode.LstmOnly);var at=DateTime.UtcNow;string text;float confidence;
   using(var image=Native.Capture(rect,2))using(var stream=new MemoryStream()){Native.PrepareMoney(image);image.Save(stream,System.Drawing.Imaging.ImageFormat.Png);using(var pix=Pix.LoadFromMemory(stream.ToArray()))using(var page=fastCombatEngine.Process(pix,PageSegMode.SingleBlock)){text=page.GetText();confidence=page.GetMeanConfidence();}}
   if(Native.GetForegroundWindow()!=game.Handle||!Native.Uncovered(game.Handle,rect)||confidence<.75f)return;
   var events=text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(line=>LootReader.Enrich(Parser.Parse(line.Trim()),settings.Player,new string[0],false)).ToArray();
   lock(fastCombatLock){if(fastCombatStopping||game.Handle!=gameHandle)return;fastCombatTracker.Observe(events,settings.Player,at);fastCombatAvailable=true;}
  }catch(Exception ex){ResetFastCombat();LogCaptureError("fast-combat",ex);}finally{if(fastCombatStopping&&fastCombatEngine!=null){fastCombatEngine.Dispose();fastCombatEngine=null;}Volatile.Write(ref fastCombatBusy,0);}}
  void StopFastCombat(){fastCombatStopping=true;if(fastCombatSampler!=null)fastCombatSampler.Dispose();if(Interlocked.CompareExchange(ref fastCombatBusy,1,0)==0&&fastCombatEngine!=null){fastCombatEngine.Dispose();fastCombatEngine=null;}}
 }
}
