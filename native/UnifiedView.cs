using System;using System.IO;using System.Drawing;using System.Threading.Tasks;using System.Web.Script.Serialization;using System.Collections.Generic;using System.Windows.Forms;using Microsoft.Web.WebView2.Core;using Microsoft.Web.WebView2.WinForms;
namespace L2Telemetry {
 public partial class MainForm {
  WebView2 unifiedWeb;bool unifiedDashboard,shutdownComplete;string lastUnifiedSnapshot;public string PendingInstaller;readonly JavaScriptSerializer unifiedJson=new JavaScriptSerializer{MaxJsonLength=16000000};
  const string UiOrigin="https://telemetry.local/";
  void InitUnifiedView(){animation.Stop();Controls.Clear();Text="L2 Telemetry Pro";ShowInTaskbar=true;WindowState=FormWindowState.Normal;Size=new Size(1440,900);MinimumSize=new Size(1000,650);StartPosition=FormStartPosition.CenterScreen;unifiedWeb=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.FromArgb(3,7,17)};Controls.Add(unifiedWeb);}
  async Task StartUnified(){try{
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(store.Root,"webview"));await unifiedWeb.EnsureCoreWebView2Async(env);
   unifiedWeb.CoreWebView2.SetVirtualHostNameToFolderMapping("telemetry.local",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui"),CoreWebView2HostResourceAccessKind.DenyCors);
   unifiedWeb.CoreWebView2.NewWindowRequested+=(s,e)=>e.Handled=true;
   unifiedWeb.CoreWebView2.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith(UiOrigin,StringComparison.Ordinal)&&e.Uri!="about:blank")e.Cancel=true;};
   unifiedWeb.CoreWebView2.WebMessageReceived+=UnifiedMessage;
   string script=@"(()=>{let latest=null,status=null;const captures=[],statuses=[];window.l2Live={onSnapshot:fn=>{captures.push(fn);if(latest)fn(latest)},pause:value=>chrome.webview.postMessage({type:'pause',value:!!value})};window.launcher={start:()=>chrome.webview.postMessage({type:'start'}),cancel:()=>chrome.webview.postMessage({type:'close'}),onStatus:fn=>{statuses.push(fn);if(status)fn(status)}};chrome.webview.addEventListener('message',e=>{if(e.data.type==='capture'){latest=e.data.data;captures.forEach(fn=>fn(latest))}if(e.data.type==='status'){status=e.data.data;statuses.forEach(fn=>fn(status))}})})();";
   await unifiedWeb.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(script);
   unifiedWeb.CoreWebView2.NavigationCompleted+=(s,e)=>{if(unifiedWeb.Source!=null&&unifiedWeb.Source.AbsolutePath.Contains("dashboard")){unifiedDashboard=true;if(lastUnifiedSnapshot!=null)UnifiedSendRaw(lastUnifiedSnapshot);}};
   unifiedWeb.Source=new Uri(UiOrigin+"splash.html");
   if(Program.UiSmoke){OpenUnifiedDashboard();SetStatus("PRUEBA DE INTERFAZ · captura desactivada");return;}
   var current=System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
   string installer=await UnifiedUpdates.Check(store.Root,current,(message,percent)=>UnifiedStatus(message,percent));
   if(installer!=null){PendingInstaller=installer;Close();return;}
   await ocr.Start();numeric=new NumericOcr();ready=true;language.Text="OCR integrado · "+ocr.Language;OpenUnifiedDashboard();SetStatus("OCR integrado listo");await Arm();
  }catch(Exception ex){LogCaptureError("unified-start",ex);MessageBox.Show(this,"No se pudo iniciar el telemétrico: "+ex.Message,"L2 Telemetry Pro",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
  void OpenUnifiedDashboard(){if(unifiedWeb!=null&&unifiedWeb.CoreWebView2!=null){unifiedDashboard=false;unifiedWeb.Source=new Uri(UiOrigin+"dashboard/index.html");}}
  async void UnifiedMessage(object sender,CoreWebView2WebMessageReceivedEventArgs e){try{
   if(!e.Source.StartsWith(UiOrigin,StringComparison.Ordinal))return;var data=unifiedJson.Deserialize<Dictionary<string,object>>(e.WebMessageAsJson);string type=data.ContainsKey("type")?data["type"] as string:null;
   if(type=="close"){Close();return;}if(type=="start"){OpenUnifiedDashboard();return;}
   if(type=="pause"&&!Program.UiSmoke){bool pause=(bool)data["value"];string flag=Path.Combine(store.Root,"pause.capture");if(pause){File.WriteAllText(flag,"pause");bridgePaused=true;StopManual();}else{if(File.Exists(flag))File.Delete(flag);bridgePaused=false;if(!ready){await ocr.Start();numeric=new NumericOcr();ready=true;}await Arm();}}
  }catch(Exception ex){LogCaptureError("unified-message",ex);SetStatus("No se pudo aplicar el cambio: "+ex.Message);}}
  void UnifiedStatus(string text,int progress){if(IsDisposed)return;if(InvokeRequired){BeginInvoke(new Action(()=>UnifiedStatus(text,progress)));return;}if(unifiedWeb!=null&&unifiedWeb.CoreWebView2!=null)unifiedWeb.CoreWebView2.PostWebMessageAsJson(unifiedJson.Serialize(new{type="status",data=new{text=text,ready=false,progress=progress}}));}
  void UnifiedPublish(string snapshot){lastUnifiedSnapshot=snapshot;if(unifiedDashboard)UnifiedSendRaw(snapshot);}
  void UnifiedSendRaw(string snapshot){if(unifiedWeb!=null&&!unifiedWeb.IsDisposed&&unifiedWeb.CoreWebView2!=null)unifiedWeb.CoreWebView2.PostWebMessageAsJson("{\"type\":\"capture\",\"data\":"+snapshot+"}");}
 }
}
