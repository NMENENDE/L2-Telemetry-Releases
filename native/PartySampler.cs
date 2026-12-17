using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Threading;using Tesseract;
namespace L2Telemetry {
 public partial class MainForm {
  readonly object partyLock=new object();readonly PartyRosterState partyRoster=new PartyRosterState();
  System.Threading.Timer partySampler;int partyBusy;bool partyStopping,partyAvailable;DateTime lastPartyPublish,lastPartyRead;
  void StartPartySampler(){partySampler=new System.Threading.Timer(s=>SampleParty(),null,500,1200);}
  void ResetParty(){lock(partyLock){partyRoster.Clear();partyAvailable=false;}}
  PartySnapshot CurrentParty(){lock(partyLock)return partyRoster.Snapshot(settings.Player,DateTime.UtcNow,armed&&partyAvailable&&(DateTime.UtcNow-lastPartyRead).TotalSeconds<5);}
  void ApplyParty(){var state=CurrentParty();if(session==null)return;session.PartyMembers=state.members.Where(m=>m.readingState=="confirmed").Select(m=>m.name).ToArray();session.PartyAt=session.PartyMembers.Length==0?null:state.at;}
  void SampleParty(){if(!armed||closing||partyStopping||Interlocked.Exchange(ref partyBusy,1)!=0)return;
   try{var game=Native.Find(settings.Player);if(game==null||Native.IsIconic(game.Handle)||Native.GetForegroundWindow()!=game.Handle){lock(partyLock)partyAvailable=false;return;}
    var client=Native.Client(game.Handle);if(client.Width<400||client.Height<300)return;
    if(partyEngine==null){partyEngine=new TesseractEngine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tessdata"),"eng",EngineMode.LstmOnly);partyEngine.SetVariable("tessedit_char_whitelist","ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-");}
    var rows=new List<PartySlotObservation>();var diagnostics=new List<string>();
    for(int slot=0;slot<8;slot++){
     var rect=Native.Region(client,2.55,8.6+slot*3.6,8.0,3.3);if(!Native.Uncovered(game.Handle,rect))continue;
     using(var image=Native.Capture(rect,1)){
      int colored=0,ink=0,dark=0,total=0;
      for(int y=0;y<image.Height;y+=2)for(int x=0;x<image.Width;x+=2){var c=image.GetPixel(x,y);total++;if(c.R<65&&c.G<65&&c.B<65)dark++;if(y<image.Height*.35&&c.R>155&&c.G>155&&c.B>155)ink++;if((c.R>90&&c.R>c.G*1.5&&c.R>c.B*1.3)||(c.B>90&&c.B>c.R*1.5&&c.B>c.G*1.2)||(c.R>110&&c.G>85&&c.B<c.G*.65))colored++;}
      var candidates=new List<Tuple<string,float>>();
      var nameRect=Native.Region(client,2.55,8.6+slot*3.6,8.0,1.7);if(!Native.Uncovered(game.Handle,nameRect))continue;
      using(var original=Native.Capture(nameRect,4))foreach(int threshold in new[]{125,150})using(var bmp=new Bitmap(original))using(var stream=new MemoryStream()){
       WhiteText(bmp,threshold);bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);using(var pix=Pix.LoadFromMemory(stream.ToArray()))using(var page=partyEngine.Process(pix,PageSegMode.SingleLine)){string text=page.GetText().Trim();float score=page.GetMeanConfidence();if(PartyRosterState.ValidName(text)&&score>=.65f)candidates.Add(Tuple.Create(text,score));}
      }
      var agreement=candidates.GroupBy(x=>x.Item1,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()>=2).OrderByDescending(g=>g.Min(x=>x.Item2)).FirstOrDefault();
      string name=agreement==null?null:agreement.OrderByDescending(x=>x.Item2).First().Item1;float confidence=agreement==null?0:agreement.Min(x=>x.Item2);
      diagnostics.Add(slot+" | "+(name??"pending")+" | "+confidence.ToString(System.Globalization.CultureInfo.InvariantCulture)+" | bars="+colored);
      rows.Add(new PartySlotObservation{Slot=slot,Name=name,Confidence=confidence,HasBars=colored>=15,Readable=true,Empty=String.IsNullOrWhiteSpace(name)&&ink==0&&colored==0&&dark>total*.95});
     }
    }
    File.WriteAllLines(Path.Combine(store.Root,"party-readings.txt"),diagnostics);
    if(Native.GetForegroundWindow()!=game.Handle)return;
    lock(partyLock){if(partyStopping||game.Handle!=gameHandle)return;partyRoster.Observe(rows,DateTime.UtcNow);partyAvailable=rows.Count>0;lastPartyRead=DateTime.UtcNow;}
   }catch(Exception ex){lock(partyLock)partyAvailable=false;LogCaptureError("party",ex);}finally{if(partyStopping&&partyEngine!=null){partyEngine.Dispose();partyEngine=null;}Volatile.Write(ref partyBusy,0);}
  }
  void StopPartySampler(){partyStopping=true;if(partySampler!=null)partySampler.Dispose();if(Interlocked.CompareExchange(ref partyBusy,1,0)==0){if(partyEngine!=null){partyEngine.Dispose();partyEngine=null;}}}
 }
}
