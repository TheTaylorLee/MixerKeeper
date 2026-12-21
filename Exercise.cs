using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
[assembly:System.Reflection.AssemblyTitle("Mixer Keeper")]
[assembly:System.Reflection.AssemblyVersion("1.1.0.0")]
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Devices{}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface DevicesAPI{void All(int flow,int state,out Outputs devices);void A();void B();void On(Endpoints x);void Off(Endpoints x);}
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Outputs{void Count(out int n);void Get(int i,out Device d);}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Device{void Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object o);void Skip();void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);}
[ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Manager{void Create(ref Guid id,int flags,[MarshalAs(UnmanagedType.IUnknown)]out object session);void B();void List(out Sessions s);void On(Created x);void Off(Created x);}
[ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Sessions{void Count(out int n);void Get(int i,[MarshalAs(UnmanagedType.IUnknown)]out object o);}
[ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Control{void A();void B();void C();void D();void E();void F();void G();void On(Changes x);void Off(Changes x);void J();void Instance([MarshalAs(UnmanagedType.LPWStr)]out string id);void Pid(out int pid);[PreserveSig]int IsSystemSoundsSession();}
[ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Volume{void Set(float v,ref Guid context);void Level(out float v);void Skip();void Mute([MarshalAs(UnmanagedType.Bool)]out bool mute);}
class Keeper{
const string title="Mixer Keeper",run=@"Software\Microsoft\Windows\CurrentVersion\Run",un=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\MixerKeeper",signal=@"Local\MixerKeeper.Exit.1";
static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MixerKeeper"),exe=Path.Combine(folder,"MixerKeeper.exe"),flag=Path.Combine(folder,"paused");
static bool paused;
static NotifyIcon tray;
static ToolStripMenuItem status,pause,check;
static int errors,changed,apps,system;
static void Release(object o){if(o!=null)Marshal.ReleaseComObject(o);}
static void Scan(bool apply){
 errors=changed=apps=system=0;
 DevicesAPI api=null; Outputs outputs=null;
 try{
 api=(DevicesAPI)new Devices();api.All(0,1,out outputs);int n;outputs.Count(out n);
 for(int i=0;i<n;i++){
 Device d=null;object manager=null;Sessions sessions=null;
 try{
 outputs.Get(i,out d);Guid g=typeof(Manager).GUID;d.Activate(ref g,23,IntPtr.Zero,out manager);
 ((Manager)manager).List(out sessions);int count;sessions.Count(out count);
 for(int j=0;j<count;j++){
 object item=null;
 try{
 sessions.Get(j,out item);int kind=((Control)item).IsSystemSoundsSession();
 if(kind!=0 && kind!=1){errors++;continue;}
 float target=kind==0?0f:1f,current;
 Volume volume=(Volume)item;volume.Level(out current);
 if(kind==0)system++;else apps++;
 if(current!=target){if(apply){Guid id=Watch.own;volume.Set(target,ref id);}changed++;}
 }catch(Exception){errors++;}finally{Release(item);}
 }
 }catch(Exception){errors++;}finally{Release(sessions);Release(manager);Release(d);}
 }
 }catch(Exception){errors++;}finally{Release(outputs);Release(api);}
}
static void Tick(){
 if(paused)return;
 Scan(true);
 status.Text=DateTime.Now.ToShortTimeString()+"   ·   "+changed+" adjusted"+(errors>0?"   ·   "+errors+" errors":"");
}
static void Refresh(){
 pause.Text=paused?"Resume checks":"Pause checks";
 check.Enabled=!paused;
 tray.Text=title+(paused?" — Paused":" — Checking every 5 minutes");
 if(paused)status.Text="Paused until resumed";else Tick();
}
static void Run(){
 bool first;
 using(EventWaitHandle stop=new EventWaitHandle(false,EventResetMode.ManualReset,signal,out first)){
 if(!first)return;
 paused=File.Exists(flag);
 Watch.dir=Path.Combine(folder,"Logs");
 string off=Path.Combine(folder,"monitor-off");
 bool monitoring=!File.Exists(off);
 using(var menu=new ContextMenuStrip())
 using(tray=new NotifyIcon())
 using(var timer=new System.Windows.Forms.Timer()){
 menu.Items.Add("Mixer Keeper   ·   5 min").Enabled=false;
 status=new ToolStripMenuItem();status.Enabled=false;menu.Items.Add(status);
 menu.Items.Add(new ToolStripSeparator());
 pause=new ToolStripMenuItem();menu.Items.Add(pause);
 pause.Click+=delegate{try{if(paused)File.Delete(flag);else File.WriteAllText(flag,"paused");paused=!paused;Refresh();}catch(Exception e){MessageBox.Show(e.Message,title);}};
 check=new ToolStripMenuItem("Check now",null,delegate{Tick();});menu.Items.Add(check);
 var monitor=new ToolStripMenuItem("Monitor volume changes");monitor.Checked=monitoring;
 menu.Items.Add(new ToolStripSeparator());menu.Items.Add(monitor);
 monitor.Click+=delegate{
 try{
 if(monitor.Checked){File.WriteAllText(off,"off");Watch.Stop();}
 else{File.Delete(off);Watch.Start();}
 monitor.Checked=!monitor.Checked;
 }catch(Exception e){MessageBox.Show(e.Message,title);}
 };
 menu.Opening+=delegate{monitor.Text="Monitor volume changes"+(monitor.Checked && Watch.fault!=""?" — "+Watch.fault:"");};
 menu.Items.Add("Open log folder",null,delegate{try{Directory.CreateDirectory(Watch.dir);Process.Start("explorer.exe","\""+Watch.dir+"\"");}catch(Exception e){MessageBox.Show(e.Message,title);}});
 menu.Items.Add(new ToolStripSeparator());
 menu.Items.Add("Open volume mixer",null,delegate{Process.Start("ms-settings:apps-volume");});
 menu.Items.Add("Exit",null,delegate{Application.Exit();});
 tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.ContextMenuStrip=menu;
 tray.DoubleClick+=delegate{pause.PerformClick();};
 if(monitoring)Watch.Start();
 Refresh();tray.Visible=true;
 timer.Interval=300000;timer.Tick+=delegate{Watch.Refresh();Tick();};timer.Start();
 ThreadPool.RegisterWaitForSingleObject(stop,delegate(object state,bool timeout){Application.Exit();},null,-1,true);
 try{Application.Run();}finally{Watch.Stop();tray.Visible=false;}
 }
 }
}
static void Stop(){
 EventWaitHandle h;if(EventWaitHandle.TryOpenExisting(signal,out h)){using(h){h.Set();}Thread.Sleep(750);}
}
static void Setup(bool remove){
 if(MessageBox.Show(remove?"Remove Mixer Keeper and its startup entry?":"Install Mixer Keeper for your Windows account and start it at sign-in?\n\nIt will immediately set application sessions to 100% and System Sounds to 0% on all active outputs, then repeat every five minutes. Master volume and mute switches stay unchanged. Local volume change logging is enabled by default and can be turned off in the tray.\n\nLower your listening volume first if needed.",title,MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 Stop();
 using(RegistryKey key=Registry.CurrentUser.CreateSubKey(run)){
 if(remove){
 key.DeleteValue("MixerKeeper",false);Registry.CurrentUser.DeleteSubKeyTree(un,false);
 File.Delete(flag);File.Delete(Path.Combine(folder,"monitor-off"));
 string helper=Path.Combine(Path.GetTempPath(),"MixerKeeper-"+Guid.NewGuid().ToString("N")+".exe");
 File.Copy(exe,helper);Process.Start(helper,"/cleanup");return;
 }
 Directory.CreateDirectory(folder);
 File.Copy(Application.ExecutablePath,exe,true);
 key.SetValue("MixerKeeper","\""+exe+"\" /run");
 using(RegistryKey reg=Registry.CurrentUser.CreateSubKey(un)){
 reg.SetValue("DisplayName",title);reg.SetValue("DisplayIcon",exe);reg.SetValue("DisplayVersion","1.1");
 reg.SetValue("UninstallString","\""+exe+"\" /remove");
 }
 }
 Process.Start(exe,"/run");
 MessageBox.Show("Installed. Right-click the equalizer icon in the notification area to pause or resume checks.",title);
}
static void Exercise(){
 Watch.dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Test-"+Guid.NewGuid().ToString("N"));
 Watch.Start();
 Console.WriteLine("Idle folder exists: "+Directory.Exists(Watch.dir));
 DevicesAPI api=(DevicesAPI)new Devices();Outputs outputs;api.All(0,1,out outputs);
 Device d;outputs.Get(0,out d);Guid g=typeof(Manager).GUID;object o;d.Activate(ref g,23,IntPtr.Zero,out o);
 object session;Guid unique=Guid.NewGuid();((Manager)o).Create(ref unique,0,out session);
 Volume v=(Volume)session;Guid empty=Guid.Empty,own=Watch.own;
 Thread.Sleep(800);Console.WriteLine("After create "+Watch.Count+" "+Watch.fault);
 v.Set(.52f,ref empty);Thread.Sleep(150);v.Set(.47f,ref empty);Thread.Sleep(150);v.Set(1f,ref own);Thread.Sleep(2600);
 Console.WriteLine("Fault: "+Watch.fault);
 Watch.Stop();
 v.Set(.62f,ref empty);v.Set(1f,ref empty);
 string path=Path.Combine(Watch.dir,"Volume.log");
 if(File.Exists(path))Console.WriteLine(File.ReadAllText(path));else Console.WriteLine("no log");
}
[STAThread]static void Main(string[] args){
 try{
 Exercise();return;
 string arg=args.Length==0?"":args[0];
 if(arg=="/cleanup"){for(int i=0;i<40;i++){Thread.Sleep(250);try{File.Delete(exe);break;}catch(IOException){}catch(UnauthorizedAccessException){}}if(Directory.Exists(folder)&&Directory.GetFileSystemEntries(folder).Length==0)Directory.Delete(folder);return;}
 if(arg=="/test"){Watch.dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"TestLogs");Watch.Start();Console.WriteLine("Listeners {0}, fault [{1}]",Watch.Count,Watch.fault);Watch.Stop();Scan(false);Console.WriteLine("Apps {0}, system {1}, differences {2}, errors {3}",apps,system,changed,errors);return;}
 if(arg=="/remove")Setup(true);else if(arg=="/run"||String.Equals(Application.ExecutablePath,exe,StringComparison.OrdinalIgnoreCase))Run();else Setup(false);
 }catch(Exception ex){Console.WriteLine(ex);}
}
}
[ComVisible(true),Guid("24918ACC-64B3-37C1-8CA9-74A66E9957A8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Changes{
 void Name(IntPtr a,IntPtr b);void Icon(IntPtr a,IntPtr b);
 void Level(float v,int mute,IntPtr context);void Channels(int n,IntPtr a,int i,IntPtr c);
 void Group(IntPtr a,IntPtr b);void State(int state);void Gone(int reason);
}
[ComVisible(true),Guid("641DD20B-4D41-49CC-ABA3-174B9477BB08"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Created{void NewSession(IntPtr p);}
[StructLayout(LayoutKind.Sequential)]public struct Prop{public Guid key;public int id;}
[ComVisible(true),Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Endpoints{
 void State(IntPtr id,int s);void Added(IntPtr id);void Removed(IntPtr id);
 void Default(int f,int r,IntPtr id);void Property(IntPtr id,Prop key);
}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public class Listener:Changes{
 internal object session;
 internal string label;
 internal float previous;
 internal bool muted;
 public void Name(IntPtr a,IntPtr b){}public void Icon(IntPtr a,IntPtr b){}
 public void Channels(int n,IntPtr a,int i,IntPtr c){}public void Group(IntPtr a,IntPtr b){}
 public void State(int s){if(s==2)Watch.Refresh();}public void Gone(int r){Watch.Refresh();}
 public void Level(float v,int mute,IntPtr context){
 lock(this){
 bool m=mute!=0;
 if(previous==v && muted==m)return;
 Guid id=context==IntPtr.Zero?Guid.Empty:(Guid)Marshal.PtrToStructure(context,typeof(Guid));
 Watch.Record(string.Format("{0} | {1:0.###}% -> {2:0.###}% | mute {3} -> {4} | {5}",label,previous*100,v*100,muted,m,id==Watch.own?"Mixer Keeper":"unknown source"+(id==Guid.Empty?"":" | context "+id)));
 previous=v;muted=m;
 }}
}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public class Notice:Created,Endpoints{
 public void NewSession(IntPtr p){Watch.Refresh();}
 public void State(IntPtr id,int s){Watch.Refresh();}public void Added(IntPtr id){Watch.Refresh();}
 public void Removed(IntPtr id){Watch.Refresh();}public void Default(int f,int r,IntPtr id){Watch.Refresh();}
 public void Property(IntPtr id,Prop key){}
}
static class Watch{
 internal static readonly Guid own=new Guid("3446ec94-c5dd-48ba-bf2c-8aa2a5656791");
 internal static string dir;
 internal static volatile string fault="";
 static readonly Notice notice=new Notice();
 static DevicesAPI api;
 static Dictionary<string,object> managers=new Dictionary<string,object>();
 static Dictionary<string,Listener> listeners=new Dictionary<string,Listener>();
 static AutoResetEvent refresh=new AutoResetEvent(false),write=new AutoResetEvent(false);
 static ManualResetEvent quit=new ManualResetEvent(false),ready=new ManualResetEvent(false);
 static Thread worker;
 static List<string> pending=new List<string>();
 static volatile bool active;
 internal static void Refresh(){if(active)refresh.Set();}
 internal static void Record(string message){
 lock(pending){
 if(!active)return;
 if(pending.Count<8192)pending.Add(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+" | "+message);
 else fault="Log buffer full";
 if(pending.Count==1)write.Set();
 }}
 static void Flush(){
 string[] lines;
 lock(pending){if(pending.Count==0)return;lines=pending.ToArray();}
 try{
 Directory.CreateDirectory(dir);
 string file=Path.Combine(dir,"Volume.log");
 FileInfo f=new FileInfo(file);
 if(f.Exists && f.Length>=2097152){
 string old=file+".1";if(File.Exists(old))File.Delete(old);File.Move(file,old);
 }
 File.AppendAllLines(file,lines);
 lock(pending){pending.RemoveRange(0,lines.Length);if(pending.Count>0)write.Set();}
 if(fault=="Log write failed")fault="";
 }catch{fault="Log write failed";}
 }
 static void Release(object o){if(o!=null)Marshal.ReleaseComObject(o);}
 static void Drop(string key){
 Listener l=listeners[key];listeners.Remove(key);
 try{((Control)l.session).Off(l);}catch{}Release(l.session);
 }
 static void Detach(string key){
 object o=managers[key];managers.Remove(key);
 try{((Manager)o).Off(notice);}catch{}Release(o);
 }
 static void Attach(Sessions list,int index,string device,HashSet<string> found){
 object item=null;
 try{
 list.Get(index,out item);Control c=(Control)item;
 string key;c.Instance(out key);key=device+"|"+key;
 found.Add(key);if(listeners.ContainsKey(key))return;
 int pid;c.Pid(out pid);string name="PID "+pid;
 if(c.IsSystemSoundsSession()==0)name="System Sounds";
 else if(pid!=0)try{using(Process p=Process.GetProcessById(pid))name=p.ProcessName+" ("+pid+")";}catch{}
 Listener l=new Listener();l.label=name+" | "+device;l.session=item;
 Volume vol=(Volume)item;vol.Level(out l.previous);vol.Mute(out l.muted);
 c.On(l);listeners.Add(key,l);item=null;
 }finally{Release(item);}
 }
 static void Discover(){
 Outputs outputs=null;bool failed=false;
 HashSet<string> devices=new HashSet<string>(),found=new HashSet<string>();
 try{
 api.All(0,1,out outputs);int n;outputs.Count(out n);
 for(int i=0;i<n;i++){
 Device d=null;Sessions list=null;object candidate=null;
 try{
 outputs.Get(i,out d);string id;d.Id(out id);devices.Add(id);
 if(!managers.ContainsKey(id)){
 Guid g=typeof(Manager).GUID;d.Activate(ref g,23,IntPtr.Zero,out candidate);
 ((Manager)candidate).On(notice);managers.Add(id,candidate);candidate=null;
 }
 ((Manager)managers[id]).List(out list);int count;list.Count(out count);
 for(int j=0;j<count;j++)try{Attach(list,j,id,found);}catch{failed=true;}
 }catch{failed=true;}finally{Release(candidate);Release(list);Release(d);}
 }
 foreach(string key in new List<string>(listeners.Keys))if(!found.Contains(key))Drop(key);
 foreach(string id in new List<string>(managers.Keys))if(!devices.Contains(id))Detach(id);
 }finally{Release(outputs);}
 if(failed)fault="Some sessions unavailable";else if(fault=="Some sessions unavailable")fault="";
 }
 internal static int Count{get{return listeners.Count;}}
 static void Loop(){
 try{
 api=(DevicesAPI)new Devices();api.On(notice);
 Discover();ready.Set();
 WaitHandle[] events={quit,write,refresh};
 DateTime deadline=DateTime.MaxValue;
 while(!quit.WaitOne(0)){
 int ms=deadline==DateTime.MaxValue?-1:(int)Math.Max(0,(deadline-DateTime.UtcNow).TotalMilliseconds);
 int result=WaitHandle.WaitAny(events,ms);
 if(result==0)break;
 if(result==1)deadline=DateTime.UtcNow.AddSeconds(2);
 if(result==2){Thread.Sleep(60);try{Discover();}catch{fault="Some sessions unavailable";}}
 if(DateTime.UtcNow>=deadline){Flush();deadline=DateTime.MaxValue;}
 }
 }catch{fault="Monitor unavailable";}
 finally{
 active=false;ready.Set();
 foreach(string k in new List<string>(listeners.Keys))Drop(k);
 foreach(string k in new List<string>(managers.Keys))Detach(k);
 if(api!=null){try{api.Off(notice);}catch{}Release(api);api=null;}
 Flush();
 }}
 internal static void Start(){
 quit.Reset();ready.Reset();fault="";active=true;
 worker=new Thread(Loop);worker.IsBackground=true;worker.SetApartmentState(ApartmentState.MTA);worker.Start();ready.WaitOne(3000);
 }
 internal static void Stop(){if(worker!=null){quit.Set();worker.Join();worker=null;}}
}

