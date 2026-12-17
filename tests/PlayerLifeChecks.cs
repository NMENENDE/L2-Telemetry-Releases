using System;using L2Telemetry;
class PlayerLifeChecks{
 static void Check(bool x,string label){if(!x)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(){Check(HudRatioParser.Parse("0/5641")=="0 / 5641","zero HP preserved");Check(HudRatioParser.Parse("1258/1258")=="1258 / 1258","full MP preserved");Check(HudRatioParser.Parse("05641")==null,"missing separator rejected");Check(HudRatioParser.Parse("10/0")==null&&HudRatioParser.Parse("999/100")==null,"invalid ratios rejected");Check(PlayerLife.Read(Parser.Parse("lan member Belegost was killed by a member of clan"),"Belegost").state=="dead","real self death message");Check(PlayerLife.Read(Parser.Parse("Clan member Other was killed by a member of clan"),"Belegost")==null,"other player death ignored");Check(PlayerLife.Read(new GameEvent{Kind="damage_out",Actor="Belegost"},"Belegost").state=="alive","own attack proves alive");}
}
