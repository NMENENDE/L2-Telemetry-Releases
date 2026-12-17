using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace L2Telemetry {
 public partial class MainForm {
  void BuildToggles(){var page=Page("Toggles");var names=new TextBox{Dock=DockStyle.Fill,Multiline=true,BackColor=BackColor,ForeColor=ForeColor,Text=String.Join(Environment.NewLine,settings.ToggleNames??new string[0])};var note=new Label{Dock=DockStyle.Top,Height=65,Text="Una habilidad por línea. Hasta cuatro indicadores.\nCalibrá cada toggle apagado y encendido.\nVerde: activo · rojo: inactivo · gris: sin lectura válida."};var save=new Button{Dock=DockStyle.Bottom,Height=35,Text="Guardar toggles"};save.Click+=(s,e)=>{settings.ToggleNames=names.Lines.Select(x=>x.Trim()).Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Take(4).ToArray();dash.ToggleNames=settings.ToggleNames;store.SaveSettings(settings);dash.Invalidate();};page.Controls.Add(names);page.Controls.Add(note);page.Controls.Add(save);BuildVisualButtons(page);}
 }
 public partial class Dashboard {
  public string[] ToggleNames=new string[0];
  static void FitText(Graphics g,string value,RectangleF bounds,float size,Color color){float fitted=size;while(fitted>11){using(var f=new Font("Segoe UI",fitted,FontStyle.Bold,GraphicsUnit.Pixel))if(g.MeasureString(value,f).Width<=bounds.Width)break;fitted-=1;}using(var f=new Font("Segoe UI",fitted,FontStyle.Bold,GraphicsUnit.Pixel))using(var b=new SolidBrush(color))using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(value,f,b,bounds,format);}
  public static bool? ToggleState(Session session,string name){if(session==null)return null;var last=session.Events.LastOrDefault(x=>(x.Kind=="effect_on"||x.Kind=="effect_off"||x.Kind=="skill")&&String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase));if(last==null)return null;DateTime at;if(!DateTime.TryParse(last.At,out at))return null;if(session.Reviews.Any(x=>{DateTime gap;return DateTime.TryParse(x.At,out gap)&&gap.ToUniversalTime()>at.ToUniversalTime();}))return null;if(last.Kind=="skill")return null;return last.Kind=="effect_on";}
  void PaintToggles(Graphics g){using(var b=new SolidBrush(Color.FromArgb(17,29,52)))g.FillRectangle(b,950,635,425,88);Text(g,"TOGGLES",965,643,12,Muted,FontStyle.Bold);if(ToggleNames.Length==0){Text(g,"Elegí tus skills en la pestaña Toggles",965,674,14,Muted,FontStyle.Regular);return;}for(int i=0;i<Math.Min(4,ToggleNames.Length);i++){float x=965+i*102;bool? state=null;if((DateTime.UtcNow-VisualAt).TotalSeconds<5)VisualStates.TryGetValue(ToggleNames[i],out state);Color color=state.HasValue?(state.Value?Color.FromArgb(71,247,154):Color.FromArgb(255,83,111)):Muted;for(int r=18;r>=11;r-=2)using(var glow=new SolidBrush(Color.FromArgb(12,color)))g.FillEllipse(glow,x-r+10,665-r+10,r*2,r*2);using(var b=new SolidBrush(color))g.FillEllipse(b,x,665,20,20);FitText(g,ToggleNames[i],new RectangleF(x,691,99,23),13,color);}}
 }
}
