using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace L2Telemetry {
 public partial class MainForm {
  bool tabletMode; Rectangle previousBounds; FlowLayoutPanel toolbar; readonly Button tabletButton=new Button(); readonly ComboBox displays=new ComboBox(); readonly ComboBox profiles=new ComboBox(); DateTime previousReading=DateTime.MinValue;
  void BuildTablet(FlowLayoutPanel top){
   toolbar=top;top.Height=83;dash.ToggleNames=settings.ToggleNames??new string[0];BuildToggles();BuildDrops();displays.DropDownStyle=ComboBoxStyle.DropDownList;displays.Width=225;
   foreach(var screen in Screen.AllScreens)displays.Items.Add(screen.DeviceName+" · "+screen.Bounds.Width+"×"+screen.Bounds.Height+(screen.Primary?" · PC":" · auxiliar"));
   displays.SelectedIndex=Math.Max(0,Array.FindIndex(Screen.AllScreens,s=>!s.Primary));
   profiles.DropDownStyle=ComboBoxStyle.DropDownList;profiles.Width=115;profiles.Items.AddRange(new object[]{"General","Farmeo","Combate","Economía","Botín"});profiles.SelectedIndex=0;profiles.SelectedIndexChanged+=(s,e)=>{dash.Profile=profiles.Text;dash.Invalidate();};
   SetupButton(tabletButton,"Tablet · pantalla completa (F11)",(s,e)=>ToggleTablet());top.Controls.AddRange(new Control[]{displays,profiles,tabletButton});
   KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F11){ToggleTablet();e.Handled=true;}};
   dash.DoubleClick+=(s,e)=>{if(tabletMode)ToggleTablet();};
   animation.Tick+=(s,e)=>{if(tabletMode&&!Screen.AllScreens.Any(x=>x.Bounds.IntersectsWith(Bounds)))ToggleTablet();};
  }
  void ToggleTablet(){
   if(!tabletMode){var screens=Screen.AllScreens;if(screens.Length<2){SetStatus("Windows detecta una sola pantalla. Conectá spacedesk y elegí Extender estas pantallas.");return;}previousBounds=Bounds;WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;MinimumSize=new Size(300,200);Bounds=screens[Math.Min(displays.SelectedIndex,screens.Length-1)].Bounds;tabletMode=true;dash.Tablet=true;tabs.Visible=false;status.Visible=false;toolbar.Visible=false;}
   else{tabletMode=false;dash.Tablet=false;FormBorderStyle=FormBorderStyle.Sizable;MinimumSize=new Size(1000,700);Bounds=previousBounds;tabs.Visible=!compactMode;status.Visible=true;toolbar.Visible=true;}
   dash.Invalidate();
  }
  bool CanRead(IntPtr game){
   if(Native.IsIconic(game))return false;var foreground=Native.GetForegroundWindow();
   if(foreground!=game&&(foreground!=Handle||Bounds.IntersectsWith(Native.Client(game))))return false;var client=Native.Client(game);return Native.Uncovered(game,Native.Region(client,settings.ChatX,settings.ChatY,settings.ChatWidth,settings.ChatHeight))&&Native.Uncovered(game,Native.Region(client,settings.MoneyX,settings.MoneyY,settings.MoneyWidth,settings.MoneyHeight));
  }
  void TrackReading(){var now=DateTime.UtcNow;if(previousReading!=DateTime.MinValue){double seconds=(now-previousReading).TotalSeconds;if(seconds>0&&seconds<5)session.ObservedSeconds+=seconds;}previousReading=now;}
 }
 public partial class Dashboard {
  public bool Tablet;public string Profile="General";public DateTime VitalsAt=DateTime.MinValue;
  public static long WindowDamage(Session session,DateTime now,int seconds,bool incoming){if(session==null)return 0;return session.Events.Where(x=>x.Kind==(incoming?"damage_in":"damage_out")&&String.Equals(incoming?x.Target:x.Actor,session.Player,StringComparison.OrdinalIgnoreCase)).Where(x=>{DateTime at;return DateTime.TryParse(x.At,out at)&&(now-at.ToUniversalTime()).TotalSeconds>=0&&(now-at.ToUniversalTime()).TotalSeconds<seconds;}).Sum(x=>x.Value);}
  void Tile(Graphics g,float x,float y,string title,string value,Color color){using(var b=new SolidBrush(Color.FromArgb(17,29,52)))g.FillRectangle(b,x,y,425,88);Text(g,title,x+15,y+12,13,Muted,FontStyle.Bold);FitText(g,value,new RectangleF(x+15,y+36,395,43),25,color);}
  string Hour(long value){return Session==null||Session.ObservedSeconds<60?"—":N((long)(value*3600d/Session.ObservedSeconds))+" / h";}
  void PaintTablet(Graphics g){
   using(var b=new SolidBrush(Color.FromArgb(6,11,24)))g.FillRectangle(b,0,485,1400,365);
   Text(g,"BOTÍN",25,493,17,Cyan,FontStyle.Bold);Text(g,"F11 · Configuración",1050,496,13,Muted,FontStyle.Regular);
   PaintPartyPanel(g);
   PaintToggles(g);
  }
 }
}
