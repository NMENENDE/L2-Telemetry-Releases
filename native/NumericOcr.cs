using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using Tesseract;

namespace L2Telemetry {
 public class NumericResult {public long? Value;public string Text;public float Confidence;}
 public sealed class NumericOcr : IDisposable {
  readonly TesseractEngine engine;
  public NumericOcr(){engine=new TesseractEngine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tessdata"),"eng",EngineMode.LstmOnly);engine.SetVariable("tessedit_char_whitelist","0123456789,.");engine.SetVariable("user_defined_dpi","150");}
  public NumericResult Read(Bitmap raw){
   var attempts=new List<string>();var values=new List<Tuple<long,float>>();
   for(int scale=1;scale<=3;scale++)using(var image=Native.Enlarge(raw,scale)){
    Native.PrepareMoney(image);
    using(var memory=new MemoryStream()){
     image.Save(memory,System.Drawing.Imaging.ImageFormat.Png);
     using(var pix=Pix.LoadFromMemory(memory.ToArray()))using(var page=engine.Process(pix,PageSegMode.SingleLine)){
      string text=page.GetText().Trim();float confidence=page.GetMeanConfidence();long? value=Parser.Wallet(text);
      attempts.Add(scale+"x: "+text+" ["+confidence.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+"]");
      if(value.HasValue&&confidence>=0.75f)values.Add(Tuple.Create(value.Value,confidence));
     }
    }
   }
   var groups=values.GroupBy(x=>x.Item1).OrderByDescending(x=>x.Count()).ToArray();long? chosen=null;float score=0;
   if(groups.Length>0&&groups[0].Count()>=2&&!values.Any(x=>x.Item1!=groups[0].Key&&x.Item2>=0.9f)){chosen=groups[0].Key;score=groups[0].Min(x=>x.Item2);}
   return new NumericResult{Value=chosen,Confidence=score,Text="Tesseract local / "+String.Join(" / ",attempts)};
  }
  public void Dispose(){engine.Dispose();}
 }
}
