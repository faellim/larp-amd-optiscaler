using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class Regression
{
    static Type launcher, importer;
    static Form window;
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Field<T>(string name) { return (T)launcher.GetField(name,Instance).GetValue(window); }
    static RadioButton Pill(string group,int index) { return (RadioButton)Field<Panel>(group).Controls[index]; }
    static void Check(bool result,string why) { if (!result) throw new InvalidOperationException(why); }
    static void Write(string file,string data) {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file,data);
    }
    static void Play() {
        var button=Field<Button>("action");
        Check(button.Text=="Jogar","unexpected primary action: "+button.Text);
        button.PerformClick();
        var clock=Stopwatch.StartNew();
        while (!button.Enabled && clock.Elapsed.TotalSeconds<20) { Application.DoEvents(); Thread.Sleep(30); }
        Check(button.Enabled && Field<Label>("status").Text=="Jogo encerrado.","launch did not finish");
    }
    static string Import(string source,string dest) {
        return (string)importer.GetMethod("Copy",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{source,dest});
    }
    static void Reject(string source,string dest,string current) {
        try { Import(source,dest); } catch (TargetInvocationException e) {
            if (!(e.InnerException is IOException)) throw;
            Check(File.ReadAllText(current)=="original","Invalid import changed active progress");
            return;
        }
        throw new InvalidOperationException("Accepted invalid save");
    }

    static void TestSaves(string temp)
    {
        const string account=@"data\7952987A\saves\0009000000000001";
        const string legacy=@"default\SARC0015\blob";
        string target=Path.Combine(temp,"target"), source=Path.Combine(temp,"source");
        string active=Path.Combine(target,account,legacy);
        Write(active,"original");
        string dir=Path.Combine(source,account);
        Directory.CreateDirectory(dir);
        Write(Path.Combine(Path.GetDirectoryName(dir),"readme.txt"),"not a save");
        Reject(source,target,active);
        string modern=Path.Combine(dir,@"default\Player~333dc56ddffd8ea0\v1");
        Write(Path.Combine(modern,"manifest"),"broken");
        Reject(source,target,active);
        using(var stream=File.Create(Path.Combine(modern,"manifest")))
        using(var writer=new BinaryWriter(stream)) {
            foreach(string name in new[]{"Player","","slot"}) {
                byte[] bytes=Encoding.UTF8.GetBytes(name);
                writer.Write(bytes.Length);writer.Write(bytes);
            }
        }
        Reject(source,target,active); // manifest lists a missing blob
        Write(Path.Combine(modern,"0"),"modern");
        Import(source,target);
        Check(File.ReadAllText(Path.Combine(target,account,@"default\Player~333dc56ddffd8ea0\v1\0"))=="modern","versioned save");
        var profile=Path.Combine(target,@"data\7952987A");
        var backup=Directory.GetDirectories(profile,"backup-*").Single();
        Import(Path.Combine(backup,"saves"),target);
        Check(File.ReadAllText(active)=="original","legacy backup restoration");
        Check(Import(target,target).Contains("já usa"),"identity import");
        string interrupted="backup-20261207-120000-abcdef";
        Directory.CreateDirectory(Path.Combine(profile,interrupted));
        Directory.Move(Path.Combine(profile,"saves"),Path.Combine(profile,interrupted,"saves"));
        Write(Path.Combine(profile,".horizonte-save-pending"),interrupted);
        importer.GetMethod("Recover",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{target});
        Check(File.ReadAllText(active)=="original","interrupted save swap");
    }

    static void TestForm(string temp)
    {
        string root=Path.Combine(temp,@"install-rtx\Larp");
        foreach(string name in new[]{"larp.exe",@"D3D12\D3D12Core.dll",@"fsr\amd_fidelityfx_loader_dx12.dll",
            @"fsr\amd_fidelityfx_framegeneration_dx12.dll",@"fsr\amd_fidelityfx_upscaler_dx12.dll",
            @"dlss\nvngx_dlss.dll",@"dlss\nvngx_dlssg.dll"}) Write(Path.Combine(root,"bin",name),"fixture");
        Write(Path.Combine(root,@"bin\launch.ps1"),"param([switch]$SeriesS)\r\nexit 0");
        string ini=Path.Combine(root,@"data\7952987A\settings.ini");
        string pref=Path.Combine(temp,"launcher.ini");
        Write(pref,"family = 2\r\nconsole_rtx = x\r\n");
        string external="upscaler = off\r\nupscaler_mode = ultra performance\r\nframe_generation = 2x\r\nframe_generator = default\r\nextra = keep\r\n";
        Write(ini,external);
        byte[] original=File.ReadAllBytes(ini);
        window=(Form)Activator.CreateInstance(launcher,Instance,null,new object[]{temp},null);
        using(window) {
            window.Opacity=0;window.ShowInTaskbar=false;window.Show();Application.DoEvents();
            Check(Pill("gpu",3).Checked && Pill("console",1).Checked,"legacy preferences");
            Check(Field<Button>("action").Text=="Escolher pasta do jogo","invalid game state");
            Check(Field<ComboBox>("mode").Text.Contains("ultra performance") && Pill("generator",4).Checked,"external values");
            string folder=Path.Combine(temp,"jogo [atual] ç");
            Write(Path.Combine(folder,"game_scarlett_master.exe"),"fixture");
            Field<TextBox>("game").Text=folder;
            Play();
            Check(File.ReadAllBytes(ini).SequenceEqual(original),"Untouched F10 file changed");
            Field<ComboBox>("mode").SelectedIndex=3;
            Pill("gpu",2).PerformClick();Pill("gpu",0).PerformClick();Pill("gpu",2).PerformClick();
            Check(Field<ComboBox>("mode").Text=="Desempenho" && Field<TextBox>("game").Text==folder,"draft lost");
            Play();
            Check(File.ReadAllText(ini)==external.Replace("ultra performance","performance"),"unrelated setting changed");
            Pill("gpu",4).PerformClick();Pill("generator",3).PerformClick();Pill("factor",2).PerformClick();
            Pill("gpu",3).PerformClick();
            Check(Pill("factor",0).Checked && Field<Panel>("factor").Controls.Count==1,"RTX40 cap");
            Pill("gpu",2).PerformClick();
            Check(Pill("generator",0).Checked,"unsupported draft generator");
            Field<Button>("defaults").PerformClick(); Play();
            var result=File.ReadAllText(ini);
            Check(result.Contains("upscaler = dlss") && result.Contains("frame_generation = off") && result.Contains("extra = keep"),"explicit restore");
            File.Delete(Path.Combine(root,@"bin\dlss\nvngx_dlss.dll"));
            Pill("gpu",0).PerformClick();Pill("gpu",3).PerformClick();
            Check(Field<Button>("action").Text=="Reparar instalação","missing DLL detection");
        }
    }

    static void TestRadeon46(string temp) {
        string old=Path.Combine(temp,@"install\Larp");
        string root=Path.Combine(temp,@"install-amd-4.6\Larp");
        string game=Path.Combine(temp,"jogo [atual] ç");
        Write(Path.Combine(old,"BUILD.txt"),"LARP v1.2.3-amd.2 - Windows (AMD Radeon)");
        Write(Path.Combine(old,"game-dir.txt"),game);
        Write(Path.Combine(temp,"launcher.ini"),"gpu_series = radeon");
        foreach (string name in new[]{"larp.exe","dxgi.dll","OptiScaler.ini","amd_fidelityfx_dx12.dll",
            "amd_fidelityfx_upscaler_dx12.dll","amd_fidelityfx_framegeneration_dx12.dll",@"D3D12_Optiscaler\D3D12Core.dll",
            @"D3D12\D3D12Core.dll",@"fsr\amd_fidelityfx_loader_dx12.dll",@"fsr\amd_fidelityfx_framegeneration_dx12.dll",
            @"fsr\amd_fidelityfx_upscaler_dx12.dll"}) Write(Path.Combine(root,"bin",name),"fixture");
        Write(Path.Combine(root,@"bin\launch.ps1"),"param([switch]$SeriesS)\r\nexit 0");
        Write(Path.Combine(root,"BUILD.txt"),"larp.exe built from github.com/iceboerg00/larp-amd, tag amd-4.6, commit d9a350d");
        string options=Path.Combine(root,"options.ini"), settings=Path.Combine(root,@"data\7952987A\settings.ini");
        string opti=Path.Combine(root,@"bin\OptiScaler.ini");
        Write(opti,"[Upscalers]\r\nDx12Upscaler=xess\r\n[Other]\r\nUseFfxInputs=keep\r\n[Inputs]\r\nUseFfxInputs=false\r\n[ProcessFilter]\r\nProcessExclusionList=helper.exe\r\n[FSR]\r\nFsr4Model=int8\r\n");
        Write(options,"xess_fg = off\r\nwave_lanes = default\r\n");
        Write(settings,"upscaler = dlss\r\nupscaler_mode = quality\r\nframe_generation = off\r\n");
        using (window=(Form)Activator.CreateInstance(launcher,Instance,null,new object[]{temp},null)) {
            window.Opacity=0;window.ShowInTaskbar=false;window.Show();Application.DoEvents();
            Check(Field<string>("root")==root && Field<TextBox>("game").Text==game,"separate 4.6 install and previous game folder");
            Check(!Field<ComboBox>("mode").Items.Contains("Ultra qualidade") && Pill("generator",2).Text=="XeSS","4.6 supported controls");
            Pill("generator",2).PerformClick();Play();
            Check(Pill("scaler",0).Checked && File.ReadAllText(settings).Contains("upscaler = fsr") &&
                File.ReadAllText(opti).Contains("Dx12Upscaler=fsr31") && File.ReadAllText(opti).Contains("UseFfxInputs=true") &&
                File.ReadAllText(opti).Contains("UseFfxInputs=keep"),"beta.1 migration to FidelityFX input and configured FSR output");
            Check(File.ReadAllText(options).Contains("xess_fg = 2") && File.ReadAllText(settings).Contains("frame_generation = off") && Pill("generator",2).Checked,"XeSS 2x");
            Pill("scaler",1).PerformClick();
            Pill("gpu",2).PerformClick();Pill("gpu",0).PerformClick();
            Check(Pill("scaler",1).Checked,"unapplied Radeon choice lost on GPU switch");
            Pill("generator",1).PerformClick();Play();
            Check(Pill("scaler",1).Checked && File.ReadAllText(opti).Contains("ProcessExclusionList=helper.exe|larp.exe") &&
                File.ReadAllText(settings).Contains("upscaler = fsr"),"native Radeon mode still intercepts LARP");
            Check(File.ReadAllText(options).Contains("xess_fg = off") && File.ReadAllText(settings).Contains("frame_generator = fsr") && File.ReadAllText(settings).Contains("frame_generation = 2x"),"FSR 2x");
            Pill("generator",0).PerformClick();Play();
            Check(File.ReadAllText(settings).Contains("frame_generation = off") && File.ReadAllText(options).Contains("wave_lanes = default"),"4.6 off");
        }
        // Simulate F10 saving a different game input, then reopen the launcher.
        Write(settings,File.ReadAllText(settings).Replace("upscaler = fsr","upscaler = dlss"));
        using (window=(Form)Activator.CreateInstance(launcher,Instance,null,new object[]{temp},null)) {
            window.Opacity=0;window.ShowInTaskbar=false;window.Show();Application.DoEvents();
            Check(Pill("scaler",1).Checked,"native selection changed after reopen");
            Play();
            Check(File.ReadAllText(settings).Contains("upscaler = fsr"),"relaunch used stale F10 input");
            Pill("scaler",0).PerformClick();Play();
            Check(Pill("scaler",0).Checked && File.ReadAllText(opti).Contains("ProcessExclusionList=helper.exe\r\n") &&
                File.ReadAllText(opti).Contains("Fsr4Model=int8"),"OptiScaler round trip or unrelated config lost");
        }
        using (window=(Form)Activator.CreateInstance(launcher,Instance,null,new object[]{temp},null))
            Check(Pill("scaler",0).Checked,"OptiScaler selection changed after reopen");
    }

    [STAThread] static int Main(string[] args) {
        try {
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            var assembly=Assembly.LoadFrom(args[0]);launcher=assembly.GetType("Launcher");importer=assembly.GetType("SaveImport");
            TestSaves(args[1]);TestForm(args[1]);TestRadeon46(args[1]);
            Console.WriteLine("PASS Radeon provider switching and persistence, saves, crash recovery, F10, drafts, hardware limits, folder state and repair detection");
            return 0;
        } catch(Exception e) { Console.Error.WriteLine(e);return 1; }
    }
}
