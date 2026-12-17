using System;using System.Linq;using System.Collections.Generic;using System.Text.RegularExpressions;
namespace L2Telemetry {
 public sealed class LifeReading{public string state {get;set;}public string at {get;set;}public string source {get;set;}}
 public static class PlayerLife {
  public static LifeReading Read(GameEvent e,string player){if(e==null||String.IsNullOrEmpty(player))return null;string text=e.Text??"",state=null;
   if(e.Kind=="death"&&String.Equals(e.Target,player,StringComparison.OrdinalIgnoreCase)||Regex.IsMatch(text,@"^(?:c?lan member )?"+Regex.Escape(player)+@" (?:was killed|has died|died)(?:[ .]|$)",RegexOptions.IgnoreCase)||Regex.IsMatch(text,@"^(?:You|ou) (?:have been killed|have died|died)\b",RegexOptions.IgnoreCase))state="dead";
   else if(e.Kind=="revive"&&String.Equals(e.Target,player,StringComparison.OrdinalIgnoreCase)||e.Kind=="damage_out"&&String.Equals(e.Actor,player,StringComparison.OrdinalIgnoreCase)||e.Kind=="skill"&&(String.IsNullOrEmpty(e.Actor)||String.Equals(e.Actor,player,StringComparison.OrdinalIgnoreCase)))state="alive";
   return state==null?null:new LifeReading{state=state,at=e.At,source="chat"};
  }
  public static LifeReading Newest(LifeReading a,LifeReading b){DateTime at,bt;if(a==null||!DateTime.TryParse(a.at,out at))return b;if(b==null||!DateTime.TryParse(b.at,out bt))return a;return bt.ToUniversalTime()>at.ToUniversalTime()?b:a;}
  public static LifeReading Latest(IEnumerable<GameEvent> events,string player,LifeReading known=null){return Newest(events.Reverse().Select(e=>Read(e,player)).FirstOrDefault(e=>e!=null),known);}
 }
}
