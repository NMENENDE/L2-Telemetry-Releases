using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Tesseract;
using System.IO;
namespace L2Telemetry {
 public static class LootReader {
  public static GameEvent Enrich(GameEvent ev,string player,string[] party,bool fresh){
   Match m;
   var ambiguous=Regex.Match(ev.Text,@"^([A-Za-z][A-Za-z0-9]*)\s*[»>]{2,}\s*(.+?)\s*[»>]{2,}\s*(\d+)\s+(\d+)\s*$");if(ev.Kind=="unknown"&&ambiguous.Success&&ResolveName(ambiguous.Groups[1].Value,new[]{player})==player){ev.Kind="damage_pending";ev.Actor=player;ev.Target=ambiguous.Groups[2].Value.Trim();ev.Name=ambiguous.Groups[3].Value+"|"+ambiguous.Groups[4].Value;ev.Value=0;ev.Source="chat-ocr-ambiguous-amount";}
   if(ev.Kind=="unknown"){
    var hit=Regex.Match(ev.Text,@"^([A-Za-z][A-Za-z0-9]*)\s*(?:[»>]+\s*)?(.+?)\s*(?:[»>]+\s*)?(\d+)\s*$");
    if(hit.Success&&ResolveName(hit.Groups[1].Value,new[]{player})==player){string target=Regex.Replace(hit.Groups[2].Value,@"[»>]","").Trim();if(Regex.IsMatch(target,@"^[A-Za-z][A-Za-z0-9 '\-]+$")&&!Regex.IsMatch(target,@"[0-9]\s*$")){ev.Kind="damage_out";ev.Actor=player;ev.Target=target;ev.Value=Parser.Number(hit.Groups[3].Value);ev.Source="chat-ocr-arrow-loss";}}
   }
   if(ev.Kind=="damage_out"&&ResolveName(ev.Actor??"",new[]{player})==player&&!String.Equals(ev.Actor,player,StringComparison.OrdinalIgnoreCase)){ev.Actor=player;ev.Source="chat-ocr-name-normalized";}
   if(ev.Kind=="unknown"&&(m=Regex.Match(ev.Text,@"^(\d+)\s*(?:[«<]+\s*)?"+Regex.Escape(player)+@"\s*(?:[«<]+\s*)?\s+([A-Za-z][A-Za-z0-9 '\-]+)$")).Success){ev.Kind="damage_in";ev.Value=Parser.Number(m.Groups[1].Value);ev.Target=player;ev.Actor=m.Groups[2].Value.Trim();ev.Source="chat-ocr-arrow-loss";}
   if(ev.Kind=="unknown"&&(m=Regex.Match(ev.Text,@"^"+Regex.Escape(player)+@"\s*[»>]+\s*(.+?)\s+(\d+)$")).Success){ev.Kind="damage_out";ev.Actor=player;ev.Target=m.Groups[1].Value.Trim();ev.Value=Parser.Number(m.Groups[2].Value);ev.Source="chat-ocr-arrow-loss";}
   if(ev.Kind=="drop"){ev.Actor=player;SetItem(ev,ev.Name);}
   else if(ev.Kind=="unknown"&&(m=Regex.Match(ev.Text,@"^([A-Za-z0-9]+) has obtained (.+?)[.,„]*$",RegexOptions.IgnoreCase)).Success){ev.Actor=m.Groups[1].Value;ev.Kind="loot_pending";SetItem(ev,m.Groups[2].Value);string self=ResolveName(ev.Actor,new[]{player});string resolved=ResolveName(ev.Actor,party);if(self!=null){ev.Actor=player;ev.Kind="drop";ev.Source="chat-ocr-self";}else if(fresh&&resolved!=null){ev.Actor=resolved;ev.Kind="party_drop";ev.Source=String.Equals(resolved,m.Groups[1].Value,StringComparison.OrdinalIgnoreCase)?"chat-ocr":"chat-ocr-name-normalized";}if(Regex.IsMatch(ev.Name,@"^adena$",RegexOptions.IgnoreCase))ev.Kind=ev.Kind=="party_drop"?"party_adena":ev.Kind=="drop"?"adena_in":"adena_pending";}
   return ev;
  }
  public static string ResolveName(string raw,string[] roster){var exact=roster.FirstOrDefault(n=>String.Equals(n,raw,StringComparison.OrdinalIgnoreCase));if(exact!=null)return exact;if(raw.Length<5)return null;var matches=roster.Where(n=>n.Length>=raw.Length&&n.Length-raw.Length<=2&&n.EndsWith(raw,StringComparison.OrdinalIgnoreCase)).ToArray();return matches.Length==1?matches[0]:null;}
  public static string NormalizeItem(string raw){return Regex.Replace((raw??"").Trim(),@"\s+by using Sweeper[.,„]*$","",RegexOptions.IgnoreCase).TrimEnd('.',',','„');}
  static void SetItem(GameEvent ev,string raw){raw=NormalizeItem(raw);var m=Regex.Match(raw.Trim().TrimEnd('.',',','„'),@"^(?:(\d[\d,]*)\s+)?(.+)$");if(!m.Success)return;ev.Value=m.Groups[1].Success?Parser.Number(m.Groups[1].Value):1;ev.Name=m.Groups[2].Value.Trim();}
  public static IEnumerable<GameEvent> Items(Session s){return s==null?Enumerable.Empty<GameEvent>():s.Events.Where(x=>x.Kind=="drop"||x.Kind=="party_drop");}
 }
 public partial class MainForm {
  TesseractEngine partyEngine;
  readonly ListView dropsView=new ListView();readonly Label partyLabel=new Label();
  void BuildDrops(){var page=Page("Drops / party");partyLabel.Dock=DockStyle.Top;partyLabel.Height=55;partyLabel.Text="Party: esperando dos lecturas iguales del panel.\nSolo se cuenta botín leído después de confirmar a sus integrantes. Los datos pueden ser parciales.";dropsView.Dock=DockStyle.Fill;dropsView.View=View.Details;dropsView.BackColor=BackColor;dropsView.ForeColor=ForeColor;dropsView.Columns.Add("Ítem",340);dropsView.Columns.Add("Destinatario",190);dropsView.Columns.Add("Cantidad leída",150);page.Controls.Add(dropsView);page.Controls.Add(partyLabel);}
  void EnrichEvent(GameEvent ev){DateTime at;bool fresh=DateTime.TryParse(session.PartyAt,out at)&&(DateTime.UtcNow-at.ToUniversalTime()).TotalSeconds<15;LootReader.Enrich(ev,session.Player,session.PartyMembers??new string[0],fresh);session.Life=PlayerLife.Newest(session.Life,PlayerLife.Read(ev,session.Player));}
  void RefreshDrops(){if(session==null)return;partyLabel.Text="Party leída: "+String.Join(", ",session.PartyMembers??new string[0])+"\nCantidades observadas; pueden faltar mensajes. Adena queda separada del botín de ítems.";dropsView.BeginUpdate();dropsView.Items.Clear();foreach(var group in session.Events.Where(x=>x.Kind=="drop"||x.Kind=="party_drop"||x.Kind=="loot_pending").GroupBy(x=>new{x.Name,x.Actor,x.Kind}).OrderBy(x=>x.Key.Name))dropsView.Items.Add(new ListViewItem(new[]{group.Key.Name,group.Key.Actor+(group.Key.Kind=="loot_pending"?" · POR CONFIRMAR":""),group.Sum(x=>x.Value).ToString("N0")}));dropsView.EndUpdate();}
 }
 public partial class Dashboard {
  void PaintPartyPanel(Graphics g){
   var members=Session==null?new string[0]:Session.PartyMembers??new string[0];DateTime at;bool fresh=Session!=null&&DateTime.TryParse(Session.PartyAt,out at)&&(DateTime.UtcNow-at.ToUniversalTime()).TotalSeconds<15;
   Text(g,members.Length==0?"BOTÍN INDIVIDUAL":"PARTY",25,536,16,Cyan,FontStyle.Bold);FitText(g,members.Length==0?(Session==null?"Esperando lectura":Session.Player+" · sin party confirmada"):String.Join(" · ",members),new RectangleF(25,565,845,47),17,fresh?Muted:Color.Orange);
   Text(g,"ÍTEM",25,621,13,Muted,FontStyle.Bold);Text(g,"CANTIDAD",550,621,13,Muted,FontStyle.Bold);Text(g,"DESTINATARIOS",675,621,13,Muted,FontStyle.Bold);
   var groups=LootReader.Items(Session).GroupBy(x=>x.Name).OrderBy(x=>x.Key).ToArray();int allCount=groups.Length;int offset=allCount==0?0:((int)(DateTime.UtcNow.TimeOfDay.TotalSeconds/8)%((allCount+4)/5))*5;groups=groups.Skip(offset).Take(5).ToArray();
   for(int i=0;i<groups.Length;i++){float y=650+i*30;FitText(g,groups[i].Key,new RectangleF(25,y,505,28),17,Cyan);Text(g,groups[i].Sum(x=>x.Value).ToString("N0"),550,y,18,Muted,FontStyle.Bold);FitText(g,String.Join(", ",groups[i].Select(x=>x.Actor).Distinct()),new RectangleF(675,y,230,28),13,Muted);}
   if(groups.Length==0)Text(g,"Sin ítems nuevos en esta sesión",25,655,17,Muted,FontStyle.Regular);
   Text(g,"Ítems "+(allCount==0?0:offset+1)+"–"+(offset+groups.Length)+" / "+allCount+" · "+(Session==null?0:Session.Events.Count(x=>x.Kind=="loot_pending"))+" por revisar",25,815,13,Muted,FontStyle.Regular);
   Tile(g,950,530,"EXPERIENCIA / H",Hour(Session==null?0:Session.Total("xp")),Cyan);
   Text(g,members.Length==0?"INDIVIDUAL":fresh?"PARTY":"PARTY · SIN ACTUALIZAR",950,757,14,fresh?Cyan:Muted,FontStyle.Regular);
  }
  void PaintDrops(Graphics g){Text(g,"BOTÍN POR ÍTEM · CANTIDADES LEÍDAS",25,535,19,Cyan,FontStyle.Bold);var groups=LootReader.Items(Session).GroupBy(x=>x.Name).OrderByDescending(x=>x.Sum(v=>v.Value)).Take(6).ToArray();for(int i=0;i<groups.Length;i++){float y=575+i*33;FitText(g,groups[i].Key,new RectangleF(25,y,680,30),18,Muted);Text(g,groups[i].Sum(x=>x.Value).ToString("N0"),735,y,20,Cyan,FontStyle.Bold);FitText(g,String.Join(", ",groups[i].Select(x=>x.Actor).Distinct()),new RectangleF(870,y,495,30),14,Muted);}if(groups.Length==0)Text(g,"Esperando drops con destinatario confirmado",25,585,20,Muted,FontStyle.Regular);Text(g,"Party: "+String.Join(", ",Session==null?new string[0]:Session.PartyMembers??new string[0]),25,791,13,Muted,FontStyle.Regular);Text(g,"Totales parciales por OCR · nombres confirmados desde el panel de party",25,818,13,Muted,FontStyle.Regular);}
 }
}
