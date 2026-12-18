using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Globalization;

namespace L2Telemetry {
 public class GameEvent {
  public string EvidenceId {get;set;} public string At {get;set;} public string Kind {get;set;} public string Actor {get;set;} public string Target {get;set;} public string Name {get;set;} public long Value {get;set;} public long Sp {get;set;} public string Text {get;set;} public string Source {get;set;}
 }
 public static class Parser {
  public static GameEvent Parse(string text) {
   var e=new GameEvent {At=DateTime.UtcNow.ToString("o"),Text=text,Kind="unknown",Source="chat-ocr"}; Match m;
   bool recovered=Regex.IsMatch(text,@"^ou (?:use|have) ");if(recovered){text="Y"+text;e.Source="chat-ocr-prefix-recovered";}
   text=Regex.Replace(text,@"([»><«])\s+(?=[»><«])","$1");
   if((m=Regex.Match(text,@"^(.+?)\s*[»>]{2,}\s*(.+?)\s*[»>]{2,}\s*(\d+)\s*$")).Success){e.Kind="damage_out";e.Actor=m.Groups[1].Value.Trim();e.Target=m.Groups[2].Value.Trim();e.Value=Number(m.Groups[3].Value);}
   else if((m=Regex.Match(text,@"^(\d+)\s*[«<]{2,}\s*(.+?)\s*[«<]{2,}\s*(.+)$")).Success){e.Kind="damage_in";e.Actor=m.Groups[3].Value.Trim();e.Target=m.Groups[2].Value.Trim();e.Value=Number(m.Groups[1].Value);}
   else if((m=Regex.Match(text,@"^You have (?:obtained|earned) ([\d,]+) adena\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="adena_in";e.Value=Number(m.Groups[1].Value);}
   else if((m=Regex.Match(text,@"^(?:You have spent |You paid )([\d,]+) adena\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="adena_out";e.Value=Number(m.Groups[1].Value);}
   else if((m=Regex.Match(text,@"^([\d,]+) adena (?:(?:has|have) )?disappeared\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="adena_out";e.Value=Number(m.Groups[1].Value);}
   else if((m=Regex.Match(text,@"^You have acquired ([\d,]+) XP and ([\d,]+) SP\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="xp";e.Value=Number(m.Groups[1].Value);e.Sp=Number(m.Groups[2].Value);}
   else if((m=Regex.Match(text,@"^You use (.+?)\.?$",RegexOptions.IgnoreCase)).Success){e.Name=m.Groups[1].Value.TrimEnd('.');e.Kind=Regex.IsMatch(e.Name,"scroll|potion|elixir|soulshot|spiritshot",RegexOptions.IgnoreCase)?"item":"skill";}
   else if((m=Regex.Match(text,@"^Use Soulshot \((.+)\)\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="soulshot";e.Name=m.Groups[1].Value;}
   else if((m=Regex.Match(text,@"^You have obtained (.+?)\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="drop";e.Name=m.Groups[1].Value.TrimEnd('.');}
   else if((m=Regex.Match(text,@"^(.+?) landed a critical hit!$",RegexOptions.IgnoreCase)).Success){e.Kind="critical";e.Actor=m.Groups[1].Value;}
   else if((m=Regex.Match(text,@"^([\d,]+) HP has been restored\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="heal";e.Value=Number(m.Groups[1].Value);}
   if(e.Kind=="unknown"&&(m=Regex.Match(text,@"^The effects? of (.+?) (?:flow through you|has been activated)\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="effect_on";e.Name=m.Groups[1].Value;}
   else if(e.Kind=="unknown"&&(m=Regex.Match(text,@"^The effects? of (.+?) (?:has|have) been removed\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="effect_off";e.Name=m.Groups[1].Value;}
   if(e.Kind=="unknown"&&(m=Regex.Match(text,@"^(.+?) has been aborted\.?$",RegexOptions.IgnoreCase)).Success){e.Kind="effect_off";e.Name=m.Groups[1].Value;}
   return e;
  }
  public static long Number(string value){long n;return long.TryParse(value.Replace(",",""),NumberStyles.None,CultureInfo.InvariantCulture,out n)?n:0;}
  public static long? Wallet(string text){
   string s=Regex.Replace(Regex.Replace(text.Trim(),@"\s*([,.])\s*","$1"),@"\s+"," ");
   // The integer prefix may be ungrouped when OCR drops an early separator.
   // Every remaining separated group must still contain exactly three digits.
   if(!Regex.IsMatch(s,@"^(?:[0-9]+(?:[,. ][0-9]{3})+|[0-9]+)$"))return null;
   long n;if(!long.TryParse(s.Replace(",","").Replace(".","").Replace(" ",""),out n)||n<0||n>1000000000000L)return null;return n;
  }
 }
 public class FrameResult { public List<GameEvent> Events=new List<GameEvent>();public bool Gap;public bool Baseline; }
 public class FrameReader {
  List<string> previous=new List<string>();bool initialized;readonly HashSet<string> acceptedPending=new HashSet<string>();
  public string[] Names=new string[0];
  public string Player="Belegost";
  GameEvent Recognize(string text){return LootReader.Enrich(Parser.Parse(text),Player,Names??new string[0],true);}
  string Key(string text){
   string raw=Regex.Replace(text.Trim().ToLowerInvariant(),@"\s+"," ");
   // Canonicalize only syntax: preserve every parsed amount and actor/target.
   var ev=Recognize(text);
   if(ev.Kind=="damage_pending")return "damage_out|"+(ev.Actor??"").ToLowerInvariant()+"|"+(ev.Target??"").ToLowerInvariant()+"|"+(ev.Name??"").Split('|')[0];
   if(ev.Kind=="damage_out"||ev.Kind=="damage_in")return ev.Kind+"|"+(ev.Actor??"").ToLowerInvariant()+"|"+(ev.Target??"").ToLowerInvariant()+"|"+ev.Value;
   if(ev.Kind=="xp")return "xp|"+ev.Value+"|"+ev.Sp;
   if(ev.Kind=="adena_in"||ev.Kind=="adena_out")return ev.Kind+"|"+ev.Value;
   if(ev.Kind=="drop"||ev.Kind=="party_drop")return ev.Kind+"|"+(ev.Actor??Player).ToLowerInvariant()+"|"+(ev.Name??"").ToLowerInvariant()+"|"+ev.Value;
   if(ev.Kind=="skill"||ev.Kind=="item"||ev.Kind=="effect_on"||ev.Kind=="effect_off")return ev.Kind+"|"+(ev.Name??"").ToLowerInvariant();
   if(ev.Kind=="soulshot"||Regex.IsMatch(raw,@"^(?:u?se) soulshot "))return "soulshot|"+Regex.Replace(raw,@"^(?:u?se) ","").TrimEnd('.');
   return raw;
  }
  public void Reset(){previous.Clear();initialized=false;acceptedPending.Clear();}
  public static IEnumerable<string> JoinLootLines(IEnumerable<string> text){var lines=text.Where(x=>!String.IsNullOrWhiteSpace(x)).ToArray();for(int i=0;i<lines.Length;i++){string line=lines[i];if(Regex.IsMatch(line,@"^(?:[A-Za-z0-9]+ has obtained |You have obtained )")&&!Regex.IsMatch(line.Trim(),@"[.,„]$")&&i+1<lines.Length&&Regex.IsMatch(lines[i+1],@"^[A-Za-z][A-Za-z0-9 ()'-]*[.]$")&&!Regex.IsMatch(lines[i+1],@"^(You |Use |Clan |The |There |.+ has obtained )")){line+=" "+lines[++i];}yield return line;}}
  void ResolvePending(List<string> lines,int boundary,FrameResult result){
   var oldKeys=previous.Select(Key).ToArray();var newKeys=lines.Select(Key).ToArray();
   for(int i=0;i<previous.Count;i++){var old=Recognize(previous[i]);if(old.Kind!="damage_pending"||!acceptedPending.Contains(oldKeys[i]))continue;string key=oldKeys[i];if(oldKeys.Count(x=>x==key)!=1||newKeys.Count(x=>x==key)!=1)continue;int at=Array.IndexOf(newKeys,key);if(at<0||at>=boundary)continue;var confirmed=Recognize(lines[at]);if(confirmed.Kind!="damage_out")continue;confirmed.Source="chat-ocr-pending-confirmed";result.Events.Add(confirmed);acceptedPending.Remove(key);previous[i]=lines[at];
   }
  }
  public FrameResult Read(IEnumerable<string> text){
   var result=new FrameResult();var lines=JoinLootLines(text).ToList();while(lines.Count>2&&(Recognize(lines[lines.Count-1]).Kind=="unknown"||Recognize(lines[lines.Count-1]).Kind=="skill")&&!Regex.IsMatch(lines[lines.Count-1].Trim(),@"[.!?]$"))lines.RemoveAt(lines.Count-1);if(lines.Count==0)return result;
   if(!initialized){previous=lines;initialized=true;result.Baseline=true;return result;}
   var a=previous.Select(Key).ToArray();var b=lines.Select(Key).ToArray();
   if(a.SequenceEqual(b)){ResolvePending(lines,b.Length,result);previous=lines;return result;}
   if(b.Length>=2&&b.Length<a.Length&&a.Take(b.Length).SequenceEqual(b)){ResolvePending(lines,b.Length,result);return result;}
   int overlap=0;for(int n=Math.Min(a.Length,b.Length);n>=2;n--){if(a.Skip(a.Length-n).SequenceEqual(b.Take(n))){overlap=n;break;}}
   if(overlap==0){
    // Match a unique stable tail when OCR varies in older lines.
    for(int n=Math.Min(6,a.Length);n>=2&&overlap==0;n--){
     var tail=a.Skip(a.Length-n).ToArray();if(n==2&&!tail.Any(k=>Regex.IsMatch(k,@"^(damage_|xp\||adena_|drop\||party_drop\||skill\|)")))continue;var positions=new List<int>();int inPrevious=0;
     for(int p=0;p<=a.Length-n;p++)if(a.Skip(p).Take(n).SequenceEqual(tail))inPrevious++;
     for(int p=0;p<=b.Length-n;p++)if(b.Skip(p).Take(n).SequenceEqual(tail))positions.Add(p+n);
     if(inPrevious==1&&positions.Count==1)overlap=positions[0];
    }
   }
   if(overlap==0){for(int skip=1;skip<=2&&skip<=a.Length-3&&overlap==0;skip++){var oldTail=previous.Skip(previous.Count-skip).ToArray();if(oldTail.Any(x=>Parser.Parse(x).Kind!="unknown"||Regex.IsMatch(x,"has obtained|You have obtained",RegexOptions.IgnoreCase)))continue;var anchor=a.Take(a.Length-skip).Skip(Math.Max(0,a.Length-skip-4)).ToArray();var positions=new List<int>();for(int pos=0;pos<=b.Length-anchor.Length;pos++)if(b.Skip(pos).Take(anchor.Length).SequenceEqual(anchor))positions.Add(pos+anchor.Length);int occurrences=0;for(int pos=0;pos<=a.Length-anchor.Length;pos++)if(a.Skip(pos).Take(anchor.Length).SequenceEqual(anchor))occurrences++;if(positions.Count!=1||occurrences!=1)continue;int boundary=positions[0];if(boundary+skip>b.Length)continue;if(lines.Skip(boundary).Take(skip).Any(x=>Parser.Parse(x).Kind!="unknown"||Regex.IsMatch(x,"has obtained|You have obtained",RegexOptions.IgnoreCase)))continue;overlap=boundary+skip;}}
   if(overlap==0)result.Gap=true;else {ResolvePending(lines,overlap,result);foreach(string line in lines.Skip(overlap)){if(Recognize(line).Kind=="damage_pending")acceptedPending.Add(Key(line));result.Events.Add(Parser.Parse(line));}}
   previous=lines;return result;
  }
 }
 public class BalanceChange {public string At {get;set;} public long Before {get;set;} public long After {get;set;} public long Delta {get;set;} public bool LongGap {get;set;}}
 public class WalletLedger {
  public long? Opening {get;set;} public long? Current {get;set;} public long PositiveChanges {get;set;} public long NegativeChanges {get;set;} public List<BalanceChange> Changes {get;set;}
  long? candidate;int repetitions;DateTime candidateAt=DateTime.MinValue,lastAccepted=DateTime.MinValue;
  public WalletLedger(){Changes=new List<BalanceChange>();}
  public void ResetCandidate(){candidate=null;repetitions=0;candidateAt=DateTime.MinValue;}
  public bool Observe(long? value,DateTime at){
   if(candidate.HasValue&&(at-candidateAt).TotalSeconds>10)ResetCandidate();
   if(!value.HasValue)return false;
   if(candidate!=value){candidate=value;candidateAt=at;repetitions=1;return false;}repetitions++;if(repetitions<3)return false;
   if(!Current.HasValue){Opening=Current=value;lastAccepted=at;return true;}
   long delta=value.Value-Current.Value;if(delta==0){lastAccepted=at;candidateAt=at;return false;}
   Changes.Add(new BalanceChange {At=at.ToString("o"),Before=Current.Value,After=value.Value,Delta=delta,LongGap=lastAccepted!=DateTime.MinValue&&(at-lastAccepted).TotalSeconds>10});
   if(delta>0)PositiveChanges+=delta;else NegativeChanges-=delta;Current=value;lastAccepted=at;candidateAt=at;return true;
  }
 }
 public class Session {
 public string ProcessStarted {get;set;}public string[] LastLines {get;set;}
 public LifeReading Life {get;set;}
 public string[] PartyMembers {get;set;} public string PartyAt {get;set;}
 public double ObservedSeconds {get;set;}
  public string LastSourceAt {get;set;} public string Id {get;set;} public string Player {get;set;} public string Started {get;set;} public string Ended {get;set;} public int ProcessId {get;set;} public string State {get;set;} public List<GameEvent> Events {get;set;} public WalletLedger Wallet {get;set;} public int Gaps {get;set;} public int Frames {get;set;} public string OcrLanguage {get;set;} public string Accuracy {get;set;}
  public List<FrameReview> Reviews {get;set;}
  public string LastWalletText {get;set;} public bool LastWalletValid {get;set;}
  public List<WalletReading> WalletReadings {get;set;}
  public Session(){Id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");Player="Belegost";Started=DateTime.UtcNow.ToString("o");Events=new List<GameEvent>();Reviews=new List<FrameReview>();WalletReadings=new List<WalletReading>();Wallet=new WalletLedger();State="active";Accuracy="Provisional: OCR y movimientos netos observados; no equivale a un libro completo de transacciones.";}
  public long Total(string kind){return Events.Where(e=>e.Kind==kind).Sum(e=>e.Value);}
  public long Out(){return Events.Where(e=>e.Kind=="damage_out"&&String.Equals(e.Actor,Player,StringComparison.OrdinalIgnoreCase)).Sum(e=>e.Value);}
  public long Incoming(){return Events.Where(e=>e.Kind=="damage_in"&&String.Equals(e.Target,Player,StringComparison.OrdinalIgnoreCase)).Sum(e=>e.Value);}
 }
 public class FrameReview {public string State {get;set;}public string Note {get;set;}public string At {get;set;} public string Reason {get;set;} public string[] Lines {get;set;}}
 public class WalletReading {public string At {get;set;} public string Text {get;set;} public long? Parsed {get;set;} public bool Accepted {get;set;} public string Engine {get;set;} public float? Confidence {get;set;}}
 public class CaptureSettings {
  public double ChatX=0,ChatY=52.4,ChatWidth=17.8,ChatHeight=24.7;
  public double MoneyX=88.2,MoneyY=98.1,MoneyWidth=4.4,MoneyHeight=1.2;
  public string[] ToggleNames=new[]{"Focus Attack","War Frenzy","Polearm Accuracy","Accuracy"};public string Player="Belegost";public Dictionary<string,double> CastSeconds=new Dictionary<string,double>();public int Interval=750;
 }
}

