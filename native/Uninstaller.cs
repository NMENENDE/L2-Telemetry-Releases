using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

static class Uninstaller {
 [STAThread] static void Main(string[] args){Application.EnableVisualStyles();try{
  string here=Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
  if(args.Length!=2||args[0]!="--remove"){
   if(MessageBox.Show("¿Desinstalar L2 Telemetry?\nLas sesiones y la configuración de la carpeta datos se conservarán.","L2 Telemetry",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   string helper=Path.Combine(Path.GetTempPath(),"L2Telemetry-Uninstall-"+Guid.NewGuid().ToString("N")+".exe");File.Copy(Application.ExecutablePath,helper);Process.Start(new ProcessStartInfo(helper,"--remove "+Convert.ToBase64String(Encoding.UTF8.GetBytes(here))){UseShellExecute=true});return;
  }
  string target=Path.GetFullPath(Encoding.UTF8.GetString(Convert.FromBase64String(args[1])));
  if(!File.Exists(Path.Combine(target,"producto-l2telemetry.txt"))||File.ReadAllText(Path.Combine(target,"producto-l2telemetry.txt"))!="L2Telemetry-Local-0.3")throw new Exception("No se encontró una instalación válida en el destino.");
  foreach(string file in new[]{"L2Telemetry.exe","Desinstalar.exe","LEEME.txt","producto-l2telemetry.txt","Tesseract.dll","x64/tesseract50.dll","x64/leptonica-1.82.0.dll","tessdata/eng.traineddata","licenses/LICENSE-wrapper.txt","licenses/LICENSE-tesseract.txt","licenses/LICENSE-tessdata.txt","licenses/LICENSE-leptonica.txt"}){string path=Path.GetFullPath(Path.Combine(target,file.Replace('/',Path.DirectorySeparatorChar)));if(!path.StartsWith(target.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new Exception("Ruta de desinstalación inválida.");if(File.Exists(path))File.Delete(path);}
  foreach(string folder in new[]{"x64","tessdata","licenses"}){string directory=Path.Combine(target,folder);if(Directory.Exists(directory)&&Directory.GetFileSystemEntries(directory).Length==0)Directory.Delete(directory,false);}
  string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"L2 Telemetry.lnk");if(File.Exists(link)){Type type=Type.GetTypeFromProgID("WScript.Shell");object shell=Activator.CreateInstance(type),shortcut=type.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{link});string pointed=(string)shortcut.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,shortcut,new object[0]);if(String.Equals(Path.GetFullPath(pointed),Path.Combine(target,"L2Telemetry.exe"),StringComparison.OrdinalIgnoreCase))File.Delete(link);}
  using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\L2Telemetry")){if(key!=null&&String.Equals((string)key.GetValue("InstallLocation"),target.TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase)){key.Close();Registry.CurrentUser.DeleteSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\L2Telemetry",false);}}
  if(Directory.Exists(target)&&Directory.GetFileSystemEntries(target).Length==0)Directory.Delete(target,false);
  MessageBox.Show("Aplicación desinstalada. Tus datos se conservaron en:\n"+Path.Combine(target,"datos"),"L2 Telemetry");
 }catch(Exception ex){MessageBox.Show("No se pudo completar la desinstalación. Cerrá L2 Telemetry y volvé a intentarlo.\n\n"+ex.Message,"L2 Telemetry",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
}
