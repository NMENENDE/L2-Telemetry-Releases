using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

namespace L2Telemetry {
 public partial class Dashboard : Control {
  public string PlayerName="";public Session Session;public string Status="Iniciando Windows OCR…";public string Skill="PERSONAJE";public DateTime SkillAt=DateTime.MinValue;public double CastSeconds;public Dictionary<string,string> Vitals=new Dictionary<string,string>();
  static readonly Color Cyan=Color.FromArgb(85,233,245),Purple=Color.FromArgb(172,114,255),Pink=Color.FromArgb(255,89,200),Muted=Color.FromArgb(149,173,208);
  public Dashboard(){DoubleBuffered=true;BackColor=Color.FromArgb(6,11,24);MinimumSize=new Size(200,160);}
  static string N(long n){return n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("es-AR"));}
  new static void Text(Graphics g,string text,float x,float y,float size,Color color,FontStyle style){using(var font=new Font("Segoe UI",size,style,GraphicsUnit.Pixel))using(var brush=new SolidBrush(color))g.DrawString(text,font,brush,x,y);}
  static void Center(Graphics g,string text,float cx,float y,float size,Color color){using(var font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel))using(var brush=new SolidBrush(color)){var measured=g.MeasureString(text,font);g.DrawString(text,font,brush,cx-measured.Width/2,y);}}
  static void Arc(Graphics g,RectangleF rect,Color color,float start,float sweep,float width){using(var pen=new Pen(color,width)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawArc(pen,rect,start,Math.Max(0.01f,Math.Min(359.9f,sweep)));}}
  void Gauge(Graphics g,float cx,float cy,float radius,Color color,string title,string value,string subtitle){
   var rect=new RectangleF(cx-radius,cy-radius,radius*2,radius*2);
   using(var brush=new SolidBrush(Color.FromArgb(14,23,48)))g.FillEllipse(brush,rect);
   for(int w=25;w>=5;w-=5)Arc(g,rect,Color.FromArgb(10,color),135,270,w);
   Arc(g,rect,Color.FromArgb(47,67,104),135,270,8);
   for(int i=0;i<=30;i++){double a=(135+i*9)*Math.PI/180;float r1=radius+10,r2=radius+(i%5==0?21:15);using(var pen=new Pen(Color.FromArgb(i%5==0?160:70,color),i%5==0?2:1))g.DrawLine(pen,cx+(float)Math.Cos(a)*r1,cy+(float)Math.Sin(a)*r1,cx+(float)Math.Cos(a)*r2,cy+(float)Math.Sin(a)*r2);}
   Center(g,title,cx,cy-48,11,Muted);Center(g,value,cx,cy-14,27,Color.FromArgb(229,243,255));Center(g,subtitle,cx,cy+40,9,Muted);
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float scale=Math.Min(Width/1400f,Height/(Tablet?850f:485f));g.TranslateTransform((Width-1400*scale)/2,(Height-(Tablet?850:485)*scale)/2);g.ScaleTransform(scale,scale);
   using(var bg=new LinearGradientBrush(new Rectangle(0,0,1400,485),Color.FromArgb(16,29,61),Color.FromArgb(5,10,23),90f))g.FillRectangle(bg,0,0,1400,485);
   using(var pen=new Pen(Color.FromArgb(25,70,98,159),1))for(int y=0;y<485;y+=4)g.DrawLine(pen,0,y,1400,y);
   Text(g,"L2 TELEMETRY /",24,14,20,Color.FromArgb(196,220,255),FontStyle.Bold);Text(g,"CARMINE LU4 · "+(Session==null?PlayerName.ToUpperInvariant():Session.Player.ToUpperInvariant()),26,46,10,Muted,FontStyle.Regular);
   string displayStatus=Status.StartsWith("LEYENDO")?"EN VIVO":Status.StartsWith("En espera")?"EN PAUSA":Status.StartsWith("Captura detenida")||Status.StartsWith("Lectura suspendida")?"REVISAR CONEXIÓN":Session==null?"LISTO PARA CONECTAR":"EN PAUSA";string status=displayStatus.Length>95?displayStatus.Substring(0,95)+"…":displayStatus;Text(g,status,545,23,11,Cyan,FontStyle.Regular);
   if(Session!=null){DateTime began;if(DateTime.TryParse(Session.Started,out began)){var duration=DateTime.UtcNow-began.ToUniversalTime();Text(g,"SESIÓN "+((int)duration.TotalHours).ToString("00")+":"+duration.Minutes.ToString("00")+":"+duration.Seconds.ToString("00"),1125,46,14,Muted,FontStyle.Bold);}}
   Gauge(g,300,210,91,Cyan,"DAÑO REALIZADO",N(Session==null?0:Session.Out()),"SESIÓN");
   Gauge(g,1100,210,91,Pink,"DAÑO RECIBIDO",N(Session==null?0:Session.Incoming()),"SESIÓN");
   var ring=new RectangleF(578,88,244,244);using(var brush=new SolidBrush(Color.FromArgb(17,27,57)))g.FillEllipse(brush,ring);
   for(int w=38;w>=8;w-=6)Arc(g,ring,Color.FromArgb(10,Purple),0,359.8f,w);
   Arc(g,new RectangleF(561,71,278,278),Color.FromArgb(81,134,179),0,359.8f,2);
   Arc(g,new RectangleF(569,79,262,262),Color.FromArgb(100,213,237),0,359.8f,3);
   var counts=Session==null?new List<KeyValuePair<string,int>>():Session.Events.Where(x=>x.Kind=="skill").GroupBy(x=>x.Name).Select(x=>new KeyValuePair<string,int>(x.Key,x.Count())).OrderByDescending(x=>x.Value).Take(6).ToList();
   Color[] colors={Cyan,Purple,Pink,Color.Orange,Color.SpringGreen,Color.CornflowerBlue};
   float angle=-90,total=counts.Sum(x=>x.Value);for(int i=0;i<counts.Count;i++){float sweep=counts[i].Value/total*360;Arc(g,ring,colors[i],angle+2,Math.Max(1,sweep-4),9);angle+=sweep;}
   if(counts.Count==0)Arc(g,ring,Color.FromArgb(53,69,112),0,359.8f,9);
   double elapsed=(DateTime.UtcNow-SkillAt).TotalSeconds;
   if(CastSeconds>0&&elapsed<CastSeconds){float sweep=(float)Math.Max(0,elapsed/CastSeconds*360);Arc(g,new RectangleF(590,100,220,220),Purple,-90,sweep,10);}
   else if(elapsed<1.2){Arc(g,new RectangleF(590,100,220,220),Color.FromArgb((int)(220*(1-elapsed/1.2)),Cyan),0,359.8f,10);}
   string state=SkillAt==DateTime.MinValue?"HABILIDADES":CastSeconds>0&&elapsed<CastSeconds?"CASTEO ESTIMADO":"ÚLTIMA HABILIDAD";
   Center(g,state,700,145,9,Muted);string skill=Skill.Length>23?Skill.Substring(0,22)+"…":Skill;Center(g,skill,700,180,Skill.Length>16?18:25,Color.FromArgb(226,217,255));
   Center(g,SkillAt==DateTime.MinValue?"":CastSeconds>0&&elapsed<CastSeconds?Math.Max(0,CastSeconds-elapsed).ToString("0.0")+" s":"",700,230,10,Cyan);
   float px=225;for(int i=0;i<counts.Count;i++){FitText(g,counts[i].Key+"  "+counts[i].Value,new RectangleF(px,343,155,22),12,colors[i]);px+=165;}
   string collected=Session==null||!Session.Wallet.Current.HasValue?"—":N(Session.Wallet.PositiveChanges),spent=Session==null||!Session.Wallet.Current.HasValue?"—":N(Session.Wallet.NegativeChanges);
   string balance=Session==null||!Session.Wallet.Current.HasValue?"SIN LEER":N(Session.Wallet.Current.Value);
   bool freshBalance=Session!=null&&Session.WalletReadings!=null&&Session.Wallet.Current.HasValue&&Session.WalletReadings.Any(r=>r.Parsed==Session.Wallet.Current&&(DateTime.UtcNow-DateTime.Parse(r.At).ToUniversalTime()).TotalSeconds<10);
   string[] labels={"ADENA GANADA","ADENA GASTADA",freshBalance?"SALDO":"ÚLTIMO SALDO","EXPERIENCIA"};string[] values={collected,spent,balance,N(Session==null?0:Session.Total("xp"))};
   for(int i=0;i<4;i++){float x=25+i*344;using(var brush=new SolidBrush(Color.FromArgb(17,29,52)))g.FillRectangle(brush,x,385,325,75);Text(g,labels[i],x+12,394,9,Muted,FontStyle.Bold);Text(g,values[i],x+12,414,21,i<2?Color.FromArgb(250,210,91):Cyan,FontStyle.Bold);}

   if(Tablet)PaintTablet(g);
   if(Vitals.Count>0)Text(g,String.Join("   ",Vitals.Select(x=>x.Key+" "+x.Value)),30,75,10,Muted,FontStyle.Regular);
  }
 }
}
