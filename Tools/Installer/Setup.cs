using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Win32;

internal static class Setup {
    const string ProductId="Kinetic-7B1F82EF";
    static string root, key, menu, desktop, receipt;
    static bool quiet, testing;
    static Action<int,string> progress=(p,s)=>{};
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles();
        quiet=args.Contains("/quiet");
        try {
            string test=Value(args,"/test-root"); testing=test!=null;
            root=testing?Path.GetFullPath(test):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Kinetic");
            if(testing&&!root.StartsWith(Path.GetFullPath(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase))throw new Exception("Test installations must be inside TEMP.");
            key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\"+ProductId+(testing?"-Test":"");
            menu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),testing?"Kinetic Installer Test":"Kinetic");
            desktop=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),testing?"Kinetic Installer Test.lnk":"Kinetic.lnk");
            receipt=Path.Combine(root,"install-receipt.xml");
            RejectLinks(root);
#if UNINSTALL
            string wait=Value(args,"/wait");
            if(wait==null) {
                if(!quiet&&MessageBox.Show("Remove Kinetic from this computer?\n\nSaved games and settings in your user profile are kept.","Uninstall Kinetic",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return 0;
                string helper=Path.Combine(Path.GetTempPath(),"Kinetic-Uninstall-"+Guid.NewGuid().ToString("N")+".exe");
                File.Copy(Assembly.GetExecutingAssembly().Location,helper);
                Process.Start(new ProcessStartInfo(helper,"/quiet /wait "+Process.GetCurrentProcess().Id+(testing?" /test-root \""+root+"\"":"")){UseShellExecute=false});
                return 0;
            }
            try{Process.GetProcessById(int.Parse(wait)).WaitForExit(15000);}catch(ArgumentException){}
            Uninstall(); return 0;
#else
            if(quiet){Install(!args.Contains("/no-desktop"));return 0;}
            return Wizard();
#endif
        } catch(Exception e) {
            try{File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kinetic-Setup-error.log"),DateTime.Now+"\n"+e);}catch{}
            if(!quiet)MessageBox.Show(e.Message+"\n\nDetails: %TEMP%\\Kinetic-Setup-error.log","Kinetic setup",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
    static string Value(string[] args,string name){int i=Array.IndexOf(args,name);if(i<0)return null;if(i+1>=args.Length)throw new Exception("Missing "+name+" value.");return args[i+1];}
    static void RejectLinks(string dir){for(var p=new DirectoryInfo(dir);p!=null;p=p.Parent)if(p.Exists&&(p.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("Install location cannot contain directory links.");}
    static string Safe(string baseDir,string relative){if(String.IsNullOrWhiteSpace(relative)||Path.IsPathRooted(relative)||relative.Contains(":")||relative.Split('/','\\').Any(s=>s==".."))throw new Exception("Unsafe package path.");string full=Path.GetFullPath(Path.Combine(baseDir,relative.Replace('/',Path.DirectorySeparatorChar)));if(!full.StartsWith(baseDir.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("Invalid package path.");return full;}
    static string Hash(string file){using(var sha=SHA256.Create())using(var input=File.OpenRead(file))return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();}
    static void CheckRunning(){foreach(var p in Process.GetProcessesByName("ParkourTagArena")){try{if(p.MainModule.FileName.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Close Kinetic before installing or uninstalling.");}catch(System.ComponentModel.Win32Exception){}finally{p.Dispose();}}}
    static void Shortcut(string file,string exe){if(File.Exists(file))throw new Exception("A shortcut already exists: "+file);Type type=Type.GetTypeFromProgID("WScript.Shell");dynamic shell=Activator.CreateInstance(type);dynamic link=shell.CreateShortcut(file);link.TargetPath=exe;link.WorkingDirectory=root;link.Description="Kinetic";link.IconLocation=exe+",0";link.Save();System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}
    static void Install(bool addDesktop){
        CheckRunning();
        if(Directory.Exists(root))throw new Exception("Kinetic's install folder already exists. Uninstall the existing copy in Windows Settings first, or move your existing folder aside. Nothing was replaced.");
        using(var existing=Registry.CurrentUser.OpenSubKey(key))if(existing!=null)throw new Exception("Kinetic is already registered. Uninstall it in Windows Settings first.");
        if(Directory.Exists(menu)||File.Exists(desktop)&&addDesktop)throw new Exception("Kinetic shortcuts already exist. Remove or rename them before installing.");
        string stage=root+".setup-"+Guid.NewGuid().ToString("N"),archive=Path.Combine(Path.GetTempPath(),"Kinetic-payload-"+Guid.NewGuid().ToString("N")+".zip");
        bool committed=false,registered=false,menuCreated=false,desktopCreated=false;
        try{
            progress(3,"Checking package integrity…");
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))using(var output=File.Create(archive)){if(stream==null)throw new Exception("Game payload missing.");stream.CopyTo(output);}
            if(Hash(archive)!=PackageInfo.Hash)throw new Exception("Setup package is damaged. Obtain a fresh copy.");
            Directory.CreateDirectory(stage);
            using(var zip=ZipFile.OpenRead(archive)){
                int i=0;foreach(var entry in zip.Entries){string target=Safe(stage,entry.FullName);if(entry.FullName.EndsWith("/")){Directory.CreateDirectory(target);continue;}Directory.CreateDirectory(Path.GetDirectoryName(target));entry.ExtractToFile(target);progress(5+(++i*75/zip.Entries.Count),"Installing game files…");}
            }
            foreach(string file in new[]{"ParkourTagArena.exe","UnityPlayer.dll","ParkourTagArena_Data/globalgamemanagers","ParkourTagArena_Data/Managed/ParkourTag.Arena.dll","Uninstall.exe"})if(!File.Exists(Safe(stage,file)))throw new Exception("Required game file is missing: "+file);
            var files=Directory.GetFiles(stage,"*",SearchOption.AllDirectories).Select(f=>new XElement("file",new XAttribute("path",f.Substring(stage.Length+1).Replace('\\','/')),new XAttribute("sha256",Hash(f)))).ToArray();
            new XDocument(new XElement("install",new XAttribute("product",ProductId),new XAttribute("root",root),new XAttribute("version","1.1.0"),new XAttribute("desktop",addDesktop),files)).Save(Path.Combine(stage,"install-receipt.xml"));
            Directory.CreateDirectory(Path.GetDirectoryName(root));Directory.Move(stage,root);committed=true;
            progress(85,"Creating shortcuts…");Directory.CreateDirectory(menu);menuCreated=true;
            Shortcut(Path.Combine(menu,"Kinetic.lnk"),Path.Combine(root,"ParkourTagArena.exe"));Shortcut(Path.Combine(menu,"Uninstall Kinetic.lnk"),Path.Combine(root,"Uninstall.exe"));
            if(addDesktop){Shortcut(desktop,Path.Combine(root,"ParkourTagArena.exe"));desktopCreated=true;}
            using(var reg=Registry.CurrentUser.CreateSubKey(key)){registered=true;reg.SetValue("DisplayName",testing?"Kinetic Installer Test":"Kinetic");reg.SetValue("DisplayVersion","1.1.0");reg.SetValue("InstallLocation",root);reg.SetValue("DisplayIcon",Path.Combine(root,"ParkourTagArena.exe"));reg.SetValue("UninstallString","\""+Path.Combine(root,"Uninstall.exe")+"\""+(testing?" /test-root \""+root+"\"":""));reg.SetValue("QuietUninstallString","\""+Path.Combine(root,"Uninstall.exe")+"\" /quiet"+(testing?" /test-root \""+root+"\"":""));reg.SetValue("NoModify",1);reg.SetValue("NoRepair",1);reg.SetValue("EstimatedSize",(int)Math.Min(int.MaxValue,new DirectoryInfo(root).EnumerateFiles("*",SearchOption.AllDirectories).Sum(f=>f.Length)/1024));}
            progress(100,"Kinetic is installed.");
        }catch{
            if(registered)Registry.CurrentUser.DeleteSubKeyTree(key,false);
            if(desktopCreated)File.Delete(desktop);
            if(menuCreated){foreach(string s in new[]{"Kinetic.lnk","Uninstall Kinetic.lnk"}){string f=Path.Combine(menu,s);if(File.Exists(f))File.Delete(f);}if(!Directory.EnumerateFileSystemEntries(menu).Any())Directory.Delete(menu);}
            if(committed&&Directory.Exists(root)){RejectLinks(root);Directory.Delete(root,true);}throw;
        }finally{if(File.Exists(archive))File.Delete(archive);if(Directory.Exists(stage)){RejectLinks(stage);Directory.Delete(stage,true);}}
    }
    static void Uninstall(){
        CheckRunning();RejectLinks(root);
        var doc=XDocument.Load(receipt);var install=doc.Root;
        if((string)install.Attribute("product")!=ProductId||!String.Equals((string)install.Attribute("root"),root,StringComparison.OrdinalIgnoreCase))throw new Exception("Install receipt does not match this location.");
        var files=install.Elements("file").Select(e=>new{Path=Safe(root,(string)e.Attribute("path")),Hash=(string)e.Attribute("sha256")}).ToArray();
        // Only remove unchanged files listed in our receipt. Preserve player-added/modified files.
        foreach(var file in files){RejectLinks(Path.GetDirectoryName(file.Path));if(File.Exists(file.Path)&&(File.GetAttributes(file.Path)&FileAttributes.ReparsePoint)==0&&Hash(file.Path)==file.Hash)File.Delete(file.Path);}
        foreach(string s in new[]{Path.Combine(menu,"Kinetic.lnk"),Path.Combine(menu,"Uninstall Kinetic.lnk"),desktop})if(File.Exists(s)){
            Type type=Type.GetTypeFromProgID("WScript.Shell");dynamic shell=Activator.CreateInstance(type);dynamic link=shell.CreateShortcut(s);string target=link.TargetPath;System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);if(target.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))File.Delete(s);
        }
        if(Directory.Exists(menu)&&!Directory.EnumerateFileSystemEntries(menu).Any())Directory.Delete(menu);
        Registry.CurrentUser.DeleteSubKeyTree(key,false);File.Delete(receipt);
        RemoveEmpty(root);
    }
    static void RemoveEmpty(string folder){foreach(string dir in Directory.GetDirectories(folder)){if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0)RemoveEmpty(dir);}if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);}
    static int Wizard(){
        int result=1;var form=new Form{Text="Kinetic Setup",ClientSize=new Size(620,420),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,BackColor=Color.FromArgb(245,247,250),Font=new Font("Segoe UI",10)};
        var title=new Label{Text="KINETIC",Font=new Font("Segoe UI",28,FontStyle.Bold),ForeColor=Color.FromArgb(35,76,135),Location=new Point(32,25),AutoSize=true};
        var copy=new Label{Text="Install Kinetic 1.1.0\n\nWindows 64-bit · Current user only\nUnity and administrator access are not needed to play.",Location=new Point(36,90),Size=new Size(550,100)};
        var location=new TextBox{Text=root,ReadOnly=true,Location=new Point(36,210),Size=new Size(545,28)};
        var desktopOption=new CheckBox{Text="Create a desktop shortcut",Checked=true,Location=new Point(36,251),AutoSize=true};
        var status=new Label{Text="Start menu shortcuts and an uninstall entry will be added.",Location=new Point(36,290),Size=new Size(545,42)};
        var bar=new ProgressBar{Location=new Point(36,335),Size=new Size(545,9)};
        var cancel=new Button{Text="Cancel",Location=new Point(365,365),Size=new Size(100,32)};var install=new Button{Text="Install",Location=new Point(478,365),Size=new Size(103,32),BackColor=Color.FromArgb(35,76,135),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        bool busy=false,done=false;form.Controls.AddRange(new Control[]{title,copy,location,desktopOption,status,bar,cancel,install});form.AcceptButton=install;form.CancelButton=cancel;
        form.FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};cancel.Click+=(s,e)=>form.Close();
        install.Click+=(s,e)=>{if(done){form.Close();return;}busy=true;install.Enabled=cancel.Enabled=desktopOption.Enabled=false;progress=(p,t)=>{bar.Value=p;status.Text=t;Application.DoEvents();};try{Install(desktopOption.Checked);done=true;result=0;install.Text="Finish";copy.Text="Ready to play\n\nOpen Kinetic from the Start menu or your desktop.\nUse Windows Settings → Apps to uninstall.";cancel.Visible=false;}catch(Exception ex){status.Text="Installation did not complete.";MessageBox.Show(form,ex.Message,"Kinetic setup",MessageBoxButtons.OK,MessageBoxIcon.Error);}finally{busy=false;install.Enabled=cancel.Enabled=desktopOption.Enabled=true;}};
        Application.Run(form);return result;
    }
}
