using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyVersion("1.6.0.2")]
[assembly: AssemblyFileVersion("1.6.0.2")]
[assembly: AssemblyInformationalVersion("1.6.0-beta.2")]
[assembly: AssemblyProduct("LARP Horizonte")]
[assembly: AssemblyTitle("LARP Horizonte")]

internal sealed class Launcher : Form
{
    readonly string home;
    readonly PillGroup gpu = new PillGroup(), console = new PillGroup(), scaler = new PillGroup(),
        generator = new PillGroup(), factor = new PillGroup();
    readonly ComboBox mode = new NightChoice();
    int Family { get { return Profiles.FamilyForSeries(gpu.SelectedIndex); } }
    int Multiplier { get { return generator.SelectedIndex > 0 ? factor.SelectedIndex + 2 : 1; } }
    readonly TextBox game = new TextBox();
    readonly Button action = new GlowButton("\uE768"), import = new GlowButton("\uE8B5"), openSave = new GlowButton("\uE838");
    readonly Button copy = new GlowButton("\uE8C8"), defaults = new GlowButton("\uE777");
    readonly Label savePath = new Label();
    readonly ToolTip tips = new ToolTip();
    readonly Label status = new Label(), runtime = new Label();
    readonly Panel page = new Panel(), controls = new Panel();
    readonly ProgressBar progress = new ProgressBar();
    readonly Timer timer = new Timer();
    readonly StringBuilder errors = new StringBuilder();
    Process worker;
    string helper, root;
    bool installing, importing, binding, ready;
    string phase, lastGame;
    sealed class Draft {
        internal readonly Dictionary<string,string> Graphics = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        internal string Folder;
        internal string Xess;
        internal bool? UseOpti;
        internal int? ConsoleIndex;
    }
    readonly Dictionary<string,Draft> drafts = new Dictionary<string,Draft>(StringComparer.OrdinalIgnoreCase);
    Draft draft;
    const string Custom = "F10";
    int backendCount;
    bool Amd { get { return gpu.SelectedIndex == 0; } }
    string[] QualityKeys { get { return Amd ? Profiles.RadeonModeKeys : Profiles.ModeKeys; } }
    string[] GeneratorKeys { get { return Amd ? RadeonGenerators : GeForceGenerators; } }
    static readonly string[] RadeonGenerators = { "default", "fsr", "xess" };
    static readonly string[] GeForceGenerators = { "default", "fsr", "mvfg", "dlss" };
    string Settings { get { return Path.Combine(Profiles.ProfileDir(root), "settings.ini"); } }
    string Prefs { get { return Path.Combine(home, "launcher.ini"); } }
    string OptiIni { get { return Path.Combine(root,"bin","OptiScaler.ini"); } }

    internal Launcher(string directory)
    {
        home = Path.GetFullPath(directory);
        Text = "LARP Horizonte " + typeof(Launcher).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
        Icon = new Icon(typeof(Launcher), "horizonte.ico");
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI",10);
        BackColor = Night.Base; ForeColor = Night.Text;
        ClientSize = new Size(840, 730);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScroll = true;
        page.Size = ClientSize;
        ClientSize = new Size(Math.Min(page.Width,Screen.FromControl(this).WorkingArea.Width-24),
                              Math.Min(page.Height,Screen.FromControl(this).WorkingArea.Height-48));
        Controls.Add(page);
        var header = new Horizon();
        Place(page,header,0,0,840,114);
        Caption(header,"L A R P",27,15,130,23,10,Night.Apricot,true);
        Caption(header,"Horizonte",24,37,355,66,33,Color.White,true);
        Place(page,controls,0,114,840,528);
        Caption(controls,"Perfil gráfico",26,11,235,35,18,Night.Text,true);
        Place(controls,runtime,347,18,464,25);
        runtime.TextAlign=ContentAlignment.MiddleRight; runtime.ForeColor=Night.Soft;

        var left=new NightCard(); var right=new NightCard();
        Choice(controls,"Placa de vídeo",gpu,26,49,788);
        Place(controls,left,26,116,385,178); Place(controls,right,424,116,390,178);
        Choice(left,"Reconstrução de imagem",scaler,16,8,353);
        Choice(left,"Qualidade da imagem",mode,16,66,353);
        Choice(left,"Console",console,16,118,353);
        Choice(right,"Geração de quadros",generator,16,8,358);
        Choice(right,"Multiplicador",factor,16,66,358);
        StyleButton(right,defaults,"Restaurar perfil",16,126,168,36,false);
        defaults.Click += delegate {
            scaler.SelectedIndex=0; mode.SelectedIndex=0; generator.SelectedIndex=0; console.SelectedIndex=0;
            if (Amd) { draft.UseOpti=true; draft.Xess="off"; }
            else draft.Graphics["upscaler"]="dlss";
            draft.Graphics["upscaler_mode"]="quality";
            draft.Graphics["frame_generation"]="off"; draft.Graphics["frame_generator"]="default";
            status.Text=Installed() ? "Perfil padrão selecionado. Clique em Jogar para aplicar." : "Perfil padrão selecionado. Instale o LARP para continuar.";
        };
        tips.SetToolTip(generator,"Se o minimapa piscar, experimente desligar a geração de quadros.");
        tips.SetToolTip(defaults,"Qualidade, Series S e geração de quadros desligada.");
        Caption(controls,"Jogo e progresso",26,302,380,38,18,Night.Text,true);
        var library=new NightCard();
        Place(controls,library,26,347,788,165);
        Caption(library,"Pasta do jogo",16,12,320,20,10,Night.Text,true);
        var input=new Panel { BackColor=Night.Field };
        Place(library,input,16,39,597,32);
        game.BackColor=Night.Field; game.ForeColor=Night.Text; game.BorderStyle=BorderStyle.None;
        Place(input,game,10,6,577,21);
        tips.SetToolTip(game,"Selecione a pasta que contém game_scarlett_master.exe.");
        var pick=new GlowButton("\uE8B7");
        StyleButton(library,pick,"Escolher pasta",623,37,149,36,false);
        pick.Click += delegate { var path=Browse("Escolha a pasta que contém game_scarlett_master.exe",game.Text); if (path!=null) game.Text=path; };
        var divider=new Panel { BackColor=Night.Line }; Place(library,divider,16,83,756,1);
        Caption(library,"Save desta instalação",16,95,252,24,10,Night.Text,true);
        savePath.AutoEllipsis=true; savePath.ForeColor=Night.Soft; savePath.UseMnemonic=false;
        Place(library,savePath,16,122,374,27);
        StyleButton(library,copy,"Copiar",391,106,91,37,false);
        StyleButton(library,openSave,"Abrir pasta",491,106,121,37,false);
        StyleButton(library,import,"Importar save…",621,106,151,37,false);
        copy.Click += delegate { Guard(delegate {
            Clipboard.SetText(Path.Combine(Profiles.ProfileDir(root),"saves"));
            status.Text="Caminho completo da pasta de saves copiado.";
        }); };
        import.Click += delegate { ImportSave(); };
        openSave.Click += delegate { Guard(delegate {
            var folder = Path.Combine(Profiles.ProfileDir(root), "saves");
            Directory.CreateDirectory(folder); Process.Start("explorer.exe", Arg(folder));
        }); };
        var footer=new Panel { BackColor=Color.FromArgb(34,28,42) };
        Place(page,footer,0,642,840,88);
        var rule=new Panel { BackColor=Night.Line };Place(footer,rule,0,0,840,1);
        status.ForeColor=Night.Text; status.TextAlign=ContentAlignment.MiddleLeft;
        Place(footer,status,27,8,468,68);
        StyleButton(footer,action,"",512,17,302,52,true);
        Place(footer,progress,27,76,452,4); progress.Visible=false;
        action.Click += delegate { StartAction(); };

        gpu.SetOptions(Profiles.SeriesNames); mode.Items.AddRange(Profiles.Modes);
        console.SetOptions("Series S","Series X");
        scaler.SelectionChanged += delegate {
            if (binding) return;
            if (Amd) draft.UseOpti=scaler.SelectedIndex==0;
            else if (scaler.Controls[scaler.SelectedIndex].Text==Custom) draft.Graphics.Remove("upscaler");
            else draft.Graphics["upscaler"]=scaler.SelectedIndex==0 ? "dlss" : "fsr";
        };
        mode.SelectedIndexChanged += delegate {
            if (!binding && mode.SelectedIndex >= 0 && mode.SelectedIndex < QualityKeys.Length)
                draft.Graphics["upscaler_mode"]=QualityKeys[mode.SelectedIndex];
            else if (!binding) draft.Graphics.Remove("upscaler_mode");
        };
        console.SelectionChanged += delegate { if (!binding) draft.ConsoleIndex=console.SelectedIndex; };
        game.TextChanged += delegate {
            if (!binding && draft!=null) { draft.Folder=game.Text; lastGame=game.Text; RefreshButton(); }
        };
        generator.SelectionChanged += delegate {
            if (binding) return;
            int previous = factor.SelectedIndex;
            binding=true;
            try { RefreshFactors(previous); } finally { binding=false; }
            if (generator.SelectedIndex >= backendCount) {
                draft.Xess=null;
                draft.Graphics.Remove("frame_generator"); draft.Graphics.Remove("frame_generation");
            } else {
                bool xess=GeneratorKey()=="xess";
                if (Amd) draft.Xess=xess ? "2" : "off";
                draft.Graphics["frame_generation"]=generator.SelectedIndex==0 || xess ? "off" : Multiplier+"x";
                if (generator.SelectedIndex!=0 && !xess) draft.Graphics["frame_generator"]=GeneratorKey();
                else draft.Graphics.Remove("frame_generator");
            }
        };
        factor.SelectionChanged += delegate {
            if (!binding && generator.SelectedIndex>0 && generator.SelectedIndex<backendCount)
                draft.Graphics["frame_generation"]=Multiplier+"x";
        };
        gpu.SelectionChanged += delegate { LoadFamily(); };
        gpu.SelectedIndex = Profiles.RestoreSeries(Profiles.Read(Prefs));
        timer.Interval = 350; timer.Tick += delegate { CheckWorker(); };
        FormClosing += delegate(object sender,FormClosingEventArgs e) {
            if (importing || (worker != null && installing && !worker.HasExited)) {
                e.Cancel=true; status.Text="Aguarde a conclusão para fechar.";
            }
        };
    }

    static void Place(Control parent,Control child,int x,int y,int w,int h)
    { child.SetBounds(x,y,w,h); parent.Controls.Add(child); }
    static void Caption(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold)
    {
        var label = new Label { Text=text, ForeColor=color, BackColor=Color.Transparent,
            Font=new Font("Segoe UI",size,bold ? FontStyle.Bold : FontStyle.Regular), UseMnemonic=false };
        Place(parent,label,x,y,w,h);
    }
    static void Choice(Control parent,string title,Control box,int x,int y,int w)
    {
        Caption(parent,title,x,y,w,19,9,Night.Soft,false);
        box.AccessibleName=title;
        Place(parent,box,x,y+20,w,box is PillGroup ? 34 : 29);
    }
    static void StyleButton(Control parent,Button b,string title,int x,int y,int w,int h,bool primary)
    {
        ((GlowButton)b).Primary=primary;
        b.Text=title;
        b.Font=new Font("Segoe UI",primary ? 13 : 9,FontStyle.Bold);
        Place(parent,b,x,y,w,h);
    }
    static string Value(Dictionary<string,string> entries,string key,string fallback)
    { string value; return entries.TryGetValue(key,out value) ? value : fallback; }
    string GeneratorKey()
    {
        return GeneratorKeys[Math.Max(0,generator.SelectedIndex)];
    }
    void RefreshFactors(int previous)
    {
        if (generator.SelectedIndex >= backendCount) {
            factor.SetOptions(Custom); factor.SelectedIndex=0; factor.Enabled=false; return;
        }
        int max = Profiles.MaxFactor(GeneratorKey(), Family);
        string[] labels = max == 1 ? new[]{"1×"} : Enumerable.Range(2,max-1).Select(n => n+"×").ToArray();
        factor.SetOptions(labels);
        factor.SelectedIndex = Math.Max(0, Math.Min(previous, labels.Length-1));
        factor.Enabled = labels.Length > 1;
    }
    void LoadFamily()
    {
        binding=true;
        try {
            root = Profiles.InstallRoot(home,Family);
            if (!drafts.TryGetValue(root,out draft)) drafts[root]=draft=new Draft();
            var save=Path.Combine(Profiles.ProfileDir(root),"saves");
            string channelFolder=Amd ? Profiles.RadeonFolder : "install-rtx";
            savePath.Text=(string.Equals(root.TrimEnd('\\'),home.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase) ? "" : channelFolder+"\\Larp\\")+"data\\"+Profiles.Title+"\\saves";
            tips.SetToolTip(savePath,save);
            runtime.Text=Amd ? "Radeon   /   OptiScaler 0.9.5   ·   LARP AMD 4.6" : "GeForce   /   DLSS e FSR nativos   ·   LARP v1.2.4";
            var ini=Profiles.Read(Settings);
            foreach (var edit in draft.Graphics) ini[edit.Key]=edit.Value;
            string sr=Value(ini,"upscaler","dlss");
            var scaleKeys=new[]{"dlss","fsr"};
            var scales=Amd ? new[]{"FSR via OptiScaler","FSR do LARP"} : new[]{"NVIDIA DLSS","AMD FSR"};
            int provider=Amd ? ((draft.UseOpti ?? Profiles.UsesOptiScaler(OptiIni)) ? 0 : 1) : Array.IndexOf(scaleKeys,sr);
            LoadPills(scaler,scales,provider,sr);
            if (Amd) {
                tips.SetToolTip(scaler.Controls[0],"O F10 mostra FSR. Durante a partida, Insert abre o painel do OptiScaler.");
                tips.SetToolTip(scaler.Controls[1],"O LARP processa a imagem com seu próprio FSR.");
            }
            scaler.Enabled=scaler.Controls.Count>1;
            string quality=Value(ini,"upscaler_mode","quality");
            int q=Array.IndexOf(QualityKeys,quality);
            mode.Items.Clear(); mode.Items.AddRange(Amd ? Profiles.RadeonModes : Profiles.Modes);
            if (q<0) q=mode.Items.Add("F10 · "+quality);
            mode.SelectedIndex=q;
            string multiple=Value(ini,"frame_generation","off"), gen=Value(ini,"frame_generator","default");
            var backends=Amd ? new[]{"Desligada","FSR","XeSS"} : Family>=2 ? new[]{"Desligada","FSR","MVFG","DLSS"} : new[]{"Desligada","FSR","MVFG"};
            backendCount=backends.Length;
            var optionsPath=Path.Combine(root,"options.ini");
            string xess=Amd ? draft.Xess ?? Value(Profiles.Read(optionsPath),"xess_fg",File.Exists(optionsPath) ? "2" : "off") : "off";
            if (xess!="off") { gen="xess"; multiple=xess+"x"; }
            int index=Array.IndexOf(GeneratorKeys,gen);
            int n=1;
            if (index>=backendCount && draft.Graphics.ContainsKey("frame_generator")) {
                multiple="off"; draft.Graphics["frame_generation"]="off"; draft.Graphics.Remove("frame_generator");
            }
            if (multiple=="off") index=0;
            else if (index<=0 || index>=backendCount || !int.TryParse(multiple.TrimEnd('x'),out n) || n<2) index=-1;
            else if (n>Profiles.MaxFactor(gen,Family)) {
                if (draft.Graphics.ContainsKey("frame_generation")) {
                    n=Profiles.MaxFactor(gen,Family); draft.Graphics["frame_generation"]=n+"x";
                } else index=-1;
            }
            LoadPills(generator,backends,index,gen+" · "+multiple);
            RefreshFactors(n-2);
            console.SelectedIndex=draft.ConsoleIndex ?? (Value(Profiles.Read(Prefs),Amd ? "console_amd" : "console_rtx","s")=="x" ? 1 : 0);
            var saved=Path.Combine(root,"game-dir.txt");
            if (Amd && !File.Exists(saved) && lastGame==null) {
                var old=File.Exists(Path.Combine(home,"game-dir.txt")) ? home : Path.Combine(home,"install","Larp");
                saved=Path.Combine(old,"game-dir.txt");
            }
            game.Text=draft.Folder ?? (File.Exists(saved) ? File.ReadAllText(saved).Trim() : lastGame ?? "");
            if (GameReady()) lastGame=game.Text;
        } finally { binding=false; }
        RefreshAction();
    }
    void LoadPills(PillGroup group,string[] labels,int index,string raw)
    {
        if (index<0) labels=labels.Concat(new[]{Custom}).ToArray();
        group.SetOptions(labels);
        group.SelectedIndex=index<0 ? labels.Length-1 : index;
        if (index<0) {
            var custom=group.Controls[group.SelectedIndex];
            custom.AccessibleDescription="Personalizado no LARP: "+raw;
            tips.SetToolTip(custom,custom.AccessibleDescription);
        }
    }

    string Browse(string description,string start)
    {
        using (var dlg = new FolderBrowserDialog { Description=description, ShowNewFolderButton=false }) {
            if (Directory.Exists(start)) dlg.SelectedPath=start;
            return dlg.ShowDialog(this)==DialogResult.OK ? dlg.SelectedPath : null;
        }
    }
    void Guard(Action run) { try { run(); } catch (Exception ex) { status.Text=ex.Message; } }
    async void ImportSave()
    {
        try {
            Profiles.RequireIdle();
            var selection=Browse("Escolha a instalação antiga ou atual do LARP, ou a pasta de saves.","");
            if (selection==null) return;
            SaveImport.Recover(root);
            var from=SaveImport.Find(selection);
            var to=Path.Combine(Profiles.ProfileDir(root),"saves");
            if (!from.Equals(to,StringComparison.OrdinalIgnoreCase) && Directory.Exists(to) &&
                MessageBox.Show(this,"Importar de " + from + "?\n\nO progresso atual será guardado em uma pasta de backup.",Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK) return;
            Profiles.RequireIdle();
            var target=root;
            importing=true; UseWaitCursor=true; controls.Enabled=action.Enabled=false;
            status.Text="Verificando e importando o save…";
            status.Text=await System.Threading.Tasks.Task.Run(()=>SaveImport.Copy(from,target));
        } catch (Exception ex) { status.Text=ex.Message; }
        finally { importing=false; UseWaitCursor=false; controls.Enabled=action.Enabled=true; }
    }
    bool Installed()
    {
        if (Amd) {
            var build=Path.Combine(root,"BUILD.txt");
            if (!File.Exists(build) || !(File.ReadLines(build).FirstOrDefault() ?? "").Contains(Profiles.RadeonBuild)) return false;
            var options=new FileInfo(Path.Combine(root,"options.ini"));
            if (!options.Exists || options.Length==0) return false;
        }
        var bin=Path.Combine(root,"bin");
        var common=new[]{ "larp.exe","launch.ps1",@"D3D12\D3D12Core.dll",@"fsr\amd_fidelityfx_loader_dx12.dll",
            @"fsr\amd_fidelityfx_framegeneration_dx12.dll",@"fsr\amd_fidelityfx_upscaler_dx12.dll" };
        var channel=Amd ? new[]{"dxgi.dll","OptiScaler.ini","amd_fidelityfx_dx12.dll","amd_fidelityfx_upscaler_dx12.dll",
            "amd_fidelityfx_framegeneration_dx12.dll",@"D3D12_Optiscaler\D3D12Core.dll"} :
            new[]{@"dlss\nvngx_dlss.dll",@"dlss\nvngx_dlssg.dll"};
        return common.Concat(channel).All(name=>{
            var file=new FileInfo(Path.Combine(bin,name)); return file.Exists && file.Length>0;
        });
    }
    string GameFolder { get { return game.Text.Trim().Trim('"'); } }
    bool GameReady() {
        try { return GameFolder.Length>0 && File.Exists(Path.Combine(GameFolder,"game_scarlett_master.exe")); }
        catch (ArgumentException) { return false; }
    }
    void RefreshButton()
    {
        if (ready) {
            action.Text=GameReady() ? "Jogar" : "Escolher pasta do jogo";
            ((GlowButton)action).Glyph=GameReady() ? "\uE768" : "\uE8B7";
        } else {
            action.Text=Directory.Exists(root) ? "Reparar instalação" : Amd ? "Instalar para Radeon" : "Instalar para RTX";
            ((GlowButton)action).Glyph="\uE896";
        }
    }
    void RefreshAction()
    {
        ready=Installed();
        RefreshButton();
        status.Text=ready ? "LARP instalado." : Directory.Exists(root) ? "Faltam componentes do LARP. Repare para continuar." : "Instale o LARP para a placa selecionada.";
        controls.Enabled=action.Enabled=true; import.Enabled=openSave.Enabled=ready; progress.Visible=false;
    }

    static string Arg(string value) { return "\"" + value + "\""; }

    void StartAction()
    {
        if (worker != null) return;
        try {
            Profiles.RequireIdle();
            installing = !Installed();
            string args;
            if (installing) {
                helper=Path.Combine(Path.GetTempPath(),"larp-install-"+Guid.NewGuid().ToString("N")+".ps1");
                using (var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("install.ps1"))
                using (var output=new FileStream(helper,FileMode.CreateNew,FileAccess.Write)) input.CopyTo(output);
                args="-File "+Arg(helper)+" -Channel "+(Amd ? "AMD" : "RTX")+" -Destination "+Arg(Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar))) +
                    (Directory.Exists(root) ? " -RepairRoot "+Arg(root.TrimEnd(Path.DirectorySeparatorChar)) : "");
            } else {
                if (!GameReady()) {
                    var selected=Browse("Escolha a pasta que contém game_scarlett_master.exe",GameFolder);
                    if (selected!=null) {
                        game.Text=selected;
                        status.Text=GameReady() ? "Pasta selecionada. Clique em Jogar." : "O executável do jogo não foi encontrado nesta pasta.";
                    }
                    return;
                }
                SaveImport.Recover(root);
                var folder=Path.GetFullPath(GameFolder);
                Profiles.AtomicText(Path.Combine(root,"game-dir.txt"),folder+Environment.NewLine,true);
                if (Amd) {
                    Profiles.SetRadeonScaler(OptiIni,scaler.SelectedIndex==0);
                    draft.Graphics["upscaler"]="fsr";
                }
                Profiles.Update(Settings,draft.Graphics);
                if (Amd && draft.Xess!=null)
                    Profiles.Update(Path.Combine(root,"options.ini"),new Dictionary<string,string> {{"xess_fg",draft.Xess}});
                args="-File "+Arg(LaunchScript(root,folder))+(console.SelectedIndex==0 ? " -SeriesS" : "");
                Profiles.Update(Prefs,new Dictionary<string,string> {
                    {"family",Family.ToString()},{"gpu_series",Profiles.SeriesKeys[gpu.SelectedIndex]},
                    {Amd ? "console_amd":"console_rtx",console.SelectedIndex==1 ? "x":"s"} });
            }
            lock (errors) errors.Clear();
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass " + args) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = installing,
                WorkingDirectory = installing ? home : root
            };
            start.EnvironmentVariables.Remove("PSModulePath");
            worker = new Process { StartInfo = start };
            worker.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) {
                if (e.Data != null) lock (errors) { if (errors.Length < 6000) errors.AppendLine(e.Data); }
            };
            phase=null;
            if (installing) worker.OutputDataReceived += delegate(object sender,DataReceivedEventArgs e) {
                if (e.Data!=null && e.Data.StartsWith("PHASE ")) System.Threading.Interlocked.Exchange(ref phase,e.Data.Substring(6));
            };
            worker.Start();
            if (installing) worker.BeginOutputReadLine();
            worker.BeginErrorReadLine();
            action.Enabled = controls.Enabled = false;
            status.Text = installing ? "Baixando, verificando e instalando os componentes…" : "Jogo em execução. A primeira abertura pode levar alguns minutos.";
            progress.Style = ProgressBarStyle.Marquee;
            progress.Visible = installing;
            timer.Start();
        } catch (Exception ex) {
            if (worker != null) { worker.Dispose(); worker = null; }
            CleanupHelper();
            RefreshAction();
            status.Text = ex.Message;
        }
    }

    internal static string LaunchScript(string root,string folder)
    {
        var path=Path.Combine(root,@"bin\launch.ps1");
        if ((root+folder).IndexOfAny(new[]{'[',']'})<0) return path;
        // Preserve the installed package's options and switches, including local edits.
        var source=File.ReadAllText(path);
        foreach (var pair in new[]{ "Test-Path $gameFile","Test-Path $title","Test-Path $ini",
            "Get-Content $gameFile","Get-Content $ini","Get-Content \"$log.err\"","Add-Content $log","Set-Location $here",
            "Test-Path $gameSettings","Test-Path (Join-Path $dir" })
            source=source.Replace(pair,pair.Insert(pair.IndexOf(' ')," -LiteralPath"));
        source=source.Replace("Set-Content -Path (Join-Path $logs","Set-Content -LiteralPath (Join-Path $logs");
        int start=source.IndexOf("$p = Start-Process -FilePath (Join-Path $bin 'larp.exe')",StringComparison.Ordinal);
        int end=source.IndexOf("$null = $p.Handle",Math.Max(0,start),StringComparison.Ordinal);
        if (start>=0 && end>start) {
            using (var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("start-literal.ps1"))
            using (var reader=new StreamReader(stream))
                source=source.Substring(0,start)+reader.ReadToEnd()+Environment.NewLine+source.Substring(end);
        }
        var literal=Path.Combine(root,@"bin\launch-horizonte.ps1");
        Profiles.AtomicText(literal,source,true);
        return literal;
    }

    void CleanupHelper()
    {
        if (helper != null) { File.Delete(helper); helper = null; }
    }

    void CheckWorker()
    {
        if (worker == null) return;
        if (!worker.HasExited) {
            switch (System.Threading.Interlocked.Exchange(ref phase,null)) {
                case "larp": status.Text="Baixando o LARP…"; break;
                case "opti": status.Text="Baixando o OptiScaler…"; break;
                case "verify": status.Text="Conferindo o SHA-256 do pacote…"; break;
                case "install": status.Text="Extraindo e instalando os componentes…"; break;
            }
            return;
        }
        timer.Stop();
        worker.WaitForExit();
        int code = worker.ExitCode;
        worker.Dispose();
        worker = null;
        CleanupHelper();
        RefreshAction();
        if (code != 0 || (installing && !Installed())) {
            status.Text = installing ? "A instalação falhou. Você pode tentar novamente." : "O jogo encerrou com erro. Consulte logs\\play.log na pasta do LARP.";
            string details;
            lock (errors) details = errors.ToString().Trim();
            MessageBox.Show(this, status.Text + (details.Length > 0 ? Environment.NewLine + details : ""), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        } else {
            if (installing) {
                try {
                    Profiles.Update(Prefs,new Dictionary<string,string> { {"family",Family.ToString()},{"gpu_series",Profiles.SeriesKeys[gpu.SelectedIndex]} });
                } catch (IOException ex) {
                    status.Text="Instalado. Falha ao lembrar a placa: "+ex.Message; return;
                } catch (UnauthorizedAccessException ex) {
                    status.Text="Instalado. Falha ao lembrar a placa: "+ex.Message; return;
                }
            } else drafts.Remove(root);
            LoadFamily();
            status.Text = installing ? "Instalado. Escolha a pasta do jogo e clique em Jogar." : "Jogo encerrado.";
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool owner;
        using (var mutex = new System.Threading.Mutex(true, @"Local\LarpHorizonteLauncher", out owner)) {
            if (!owner) { MessageBox.Show("O launcher já está aberto.", "LARP Horizonte"); return; }
            try { Application.Run(new Launcher(AppDomain.CurrentDomain.BaseDirectory)); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "LARP Horizonte", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
