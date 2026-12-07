using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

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
    readonly Label savePath = new Label(), heading = new Label();
    readonly Button settingsPage = new GlowButton("\uE713");
    readonly Panel tuning = new Panel();
    readonly Panel library = new NightCard();
    readonly Panel factorRow = new Panel();
    readonly ToolTip tips = new ToolTip();
    readonly Label status = new Label(), runtime = new Label();
    readonly Panel page = new Panel(), controls = new Panel();
    readonly ProgressBar progress = new ProgressBar();
    readonly Timer timer = new Timer();
    readonly StringBuilder errors = new StringBuilder();
    Process worker;
    string helper, root;
    bool installing;
    bool Amd { get { return gpu.SelectedIndex == 0; } }
    string Settings { get { return Path.Combine(Profiles.ProfileDir(root), "settings.ini"); } }
    string Prefs { get { return Path.Combine(home, "launcher.ini"); } }

    internal Launcher(string directory)
    {
        home = Path.GetFullPath(directory);
        Text = "LARP Horizonte";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI",10);
        BackColor = Night.Base; ForeColor = Night.Text;
        ClientSize = new Size(840, 591);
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
        Place(page,controls,0,114,840,389);
        heading.Text="Preparar partida";
        heading.Font=new Font("Segoe UI",18,FontStyle.Bold);
        Place(controls,heading,26,14,480,36);
        StyleButton(controls,settingsPage,"Ajustes gráficos",635,13,178,36,false);
        Choice(controls,"Placa de vídeo",gpu,26,57,788);
        Choice(controls,"Console",console,26,123,320);
        Place(controls,runtime,346,147,466,26);
        runtime.TextAlign=ContentAlignment.MiddleRight;
        runtime.ForeColor=Night.Soft;
        runtime.Visible=false;

        Place(controls,tuning,26,200,788,172);
        var left=new NightCard(); var right=new NightCard();
        Place(tuning,left,0,0,386,172);
        Place(tuning,right,398,0,390,172);
        Choice(left,"Reconstrução de imagem",scaler,16,11,354);
        Choice(left,"Qualidade da imagem",mode,16,86,354);
        Choice(right,"Geração de quadros",generator,16,11,358);
        Place(right,factorRow,16,70,358,54);
        Choice(factorRow,"Multiplicador",factor,0,0,358);
        StyleButton(right,defaults,"Restaurar perfil",16,128,172,35,false);
        tuning.Visible=false;
        settingsPage.Click += delegate {
            bool show = !tuning.Visible;
            library.Visible=!show;
            tuning.Visible=runtime.Visible=show;
            heading.Text=show ? "Ajustes gráficos" : "Preparar partida";
            settingsPage.Text=show ? "Voltar à partida" : "Ajustes gráficos";
            ((GlowButton)settingsPage).Glyph=show ? "\uE72B" : "\uE713";
        };
        defaults.Click += delegate {
            scaler.SelectedIndex=0; mode.SelectedIndex=0; generator.SelectedIndex=0; console.SelectedIndex=0;
            status.Text=Installed() ? "Perfil padrão selecionado. Clique em Jogar para aplicar." : "Perfil padrão selecionado. Instale o LARP para continuar.";
        };
        tips.SetToolTip(generator,"Se o minimapa piscar, experimente desligar a geração de quadros.");
        tips.SetToolTip(defaults,"Qualidade, Series S e geração de quadros desligada.");
        Place(controls,library,26,200,788,172);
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
        Place(page,footer,0,503,840,88);
        var rule=new Panel { BackColor=Night.Line };Place(footer,rule,0,0,840,1);
        status.ForeColor=Night.Text; status.TextAlign=ContentAlignment.MiddleLeft;
        Place(footer,status,27,8,468,68);
        StyleButton(footer,action,"",512,17,302,52,true);
        Place(footer,progress,27,76,452,4); progress.Visible=false;
        action.Click += delegate { StartAction(); };

        gpu.SetOptions(Profiles.SeriesNames); mode.Items.AddRange(Profiles.Modes);
        console.SetOptions("Series S","Series X");
        generator.SelectionChanged += delegate { RefreshFactors(); };
        gpu.SelectionChanged += delegate { LoadFamily(); };
        gpu.SelectedIndex = Profiles.RestoreSeries(Profiles.Read(Prefs));
        timer.Interval = 350; timer.Tick += delegate { CheckWorker(); };
        FormClosing += delegate(object sender,FormClosingEventArgs e) {
            if (worker != null && installing && !worker.HasExited) {
                e.Cancel=true; status.Text="Aguarde o término da instalação para fechar.";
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
    static void SelectValue(ComboBox box, int index)
    { box.SelectedIndex = index >= 0 && index < box.Items.Count ? index : 0; }
    string GeneratorKey()
    {
        return generator.SelectedIndex < 1 ? "default" : new[]{"default","fsr","mvfg","dlss"}[generator.SelectedIndex];
    }
    void RefreshFactors()
    {
        int previous = factor.SelectedIndex;
        int max = Profiles.MaxFactor(GeneratorKey(), Family);
        string[] labels = max == 1 ? new[]{"1×"} : Enumerable.Range(2,max-1).Select(n => n+"×").ToArray();
        factor.SetOptions(labels);
        factor.SelectedIndex = Math.Max(0, Math.Min(previous, labels.Length-1));
        factor.Enabled = labels.Length > 1;
        factorRow.Visible = max > 1;
    }
    void LoadFamily()
    {
        root = Profiles.InstallRoot(home,Family);
        var save=Path.Combine(Profiles.ProfileDir(root),"saves");
        string channelFolder=Amd ? "install" : "install-rtx";
        savePath.Text=(string.Equals(root.TrimEnd('\\'),home.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase) ? "" : channelFolder+"\\Larp\\")+"data\\"+Profiles.Title+"\\saves";
        tips.SetToolTip(savePath,save);
        runtime.Text = Amd ? "Radeon   /   OptiScaler 0.9.5   ·   LARP v1.2.3-amd.2" : "GeForce   /   DLSS e FSR nativos   ·   LARP v1.2.4";
        scaler.SetOptions(Amd ? new[]{"FSR via OptiScaler"} : new[]{"NVIDIA DLSS","AMD FSR"});
        scaler.Enabled = !Amd;
        generator.SetOptions(Family >= 2 ? new[]{"Desligada","FSR","MVFG","DLSS"} : new[]{"Desligada","FSR","MVFG"});
        var ini = Profiles.Read(Settings);
        scaler.SelectedIndex = !Amd && Value(ini,"upscaler","")=="fsr" ? 1 : 0;
        SelectValue(mode,Array.IndexOf(Profiles.ModeKeys,Value(ini,"upscaler_mode","quality")));
        string multiple = Value(ini,"frame_generation","off");
        string gen = Value(ini,"frame_generator","default");
        int backend = Array.IndexOf(new[]{"default","fsr","mvfg","dlss"},gen);
        generator.SelectedIndex = multiple!="off" && multiple!="default" && backend>0 && backend<generator.Controls.Count ? backend : 0;
        int savedFactor;
        if (int.TryParse(multiple.TrimEnd('x'),out savedFactor) && savedFactor >= 2 && savedFactor-2 < factor.Controls.Count)
            factor.SelectedIndex = savedFactor-2;
        console.SelectedIndex = Value(Profiles.Read(Prefs),Amd ? "console_amd" : "console_rtx","s")=="x" ? 1 : 0;
        var saved = Path.Combine(root,"game-dir.txt");
        if (File.Exists(saved)) game.Text = File.ReadAllText(saved).Trim();
        RefreshAction();
    }
    string Browse(string description,string start)
    {
        using (var dlg = new FolderBrowserDialog { Description=description, ShowNewFolderButton=false }) {
            if (Directory.Exists(start)) dlg.SelectedPath=start;
            return dlg.ShowDialog(this)==DialogResult.OK ? dlg.SelectedPath : null;
        }
    }
    void Guard(Action run) { try { run(); } catch (Exception ex) { status.Text=ex.Message; } }
    static void RequireIdle()
    {
        var processes = Process.GetProcessesByName("larp");
        try { if (processes.Length>0) throw new IOException("Feche o LARP antes de continuar."); }
        finally { foreach (var p in processes) p.Dispose(); }
    }
    void ImportSave()
    {
        Guard(delegate {
            RequireIdle();
            var selection=Browse("Escolha a instalação antiga ou atual do LARP, ou a pasta de saves.","");
            if (selection==null) return;
            var from=SaveImport.Find(selection);
            var to=Path.Combine(Profiles.ProfileDir(root),"saves");
            if (!from.Equals(to,StringComparison.OrdinalIgnoreCase) && Directory.Exists(to) &&
                MessageBox.Show(this,"Importar de " + from + "?\n\nO progresso atual será guardado em uma pasta de backup.",Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK) return;
            RequireIdle();
            UseWaitCursor=true;
            try { status.Text=SaveImport.Copy(from,root); } finally { UseWaitCursor=false; }
        });
    }
    bool Installed()
    {
        return File.Exists(Path.Combine(root,@"bin\larp.exe")) && File.Exists(Path.Combine(root,@"bin\launch.ps1")) &&
            (!Amd || File.Exists(Path.Combine(root,@"bin\dxgi.dll")));
    }
    void RefreshAction()
    {
        bool ready=Installed();
        action.Text=ready ? "Jogar" : Amd ? "Instalar para Radeon" : "Instalar para RTX";
        ((GlowButton)action).Glyph=ready ? "\uE768" : "\uE896";
        status.Text=ready ? "LARP instalado. Pronto para configurar a partida." : "Instale o LARP para a placa selecionada.";
        controls.Enabled=action.Enabled=true; import.Enabled=openSave.Enabled=ready; progress.Visible=false;
    }

    static string Arg(string value) { return "\"" + value + "\""; }

    void StartAction()
    {
        if (worker != null) return;
        try {
            RequireIdle();
            installing = !Installed();
            string args;
            Profiles.Update(Prefs,new Dictionary<string,string> {
                {"family",Family.ToString()},{"gpu_series",Profiles.SeriesKeys[gpu.SelectedIndex]},{Amd ? "console_amd" : "console_rtx",console.SelectedIndex==1 ? "x" : "s"} });
            if (installing) {
                if (Directory.Exists(root)) throw new IOException("A pasta já contém uma instalação incompleta: " + root);
                helper=Path.Combine(Path.GetTempPath(),"larp-install-"+Guid.NewGuid().ToString("N")+".ps1");
                using (var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("install.ps1"))
                using (var output=new FileStream(helper,FileMode.CreateNew,FileAccess.Write)) input.CopyTo(output);
                args="-File "+Arg(helper)+" -Channel "+(Amd ? "AMD" : "RTX")+" -Destination "+Arg(Path.GetDirectoryName(root));
            } else {
                var folder=game.Text.Trim().Trim('"');
                if (folder.Length==0 || !File.Exists(Path.Combine(folder,"game_scarlett_master.exe")))
                    throw new IOException("Selecione a pasta que contém game_scarlett_master.exe.");
                Profiles.AtomicText(Path.Combine(root,"game-dir.txt"),Path.GetFullPath(folder)+Environment.NewLine,true);
                Profiles.Update(Settings,new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                    {"upscaler",Amd ? "default" : scaler.SelectedIndex==0 ? "dlss" : "fsr"},
                    {"upscaler_mode",Profiles.ModeKeys[mode.SelectedIndex]},
                    {"frame_generator",GeneratorKey()},
                    {"frame_generation",generator.SelectedIndex==0 ? "off" : Multiplier+"x"}
                });
                args="-File "+Arg(Path.Combine(root,@"bin\launch.ps1"))+(console.SelectedIndex==0 ? " -SeriesS" : "");
            }
            lock (errors) errors.Clear();
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass " + args) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true,
                WorkingDirectory = installing ? home : root
            };
            start.EnvironmentVariables.Remove("PSModulePath");
            worker = new Process { StartInfo = start };
            worker.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) {
                if (e.Data != null) lock (errors) { if (errors.Length < 6000) errors.AppendLine(e.Data); }
            };
            worker.Start();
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

    void CleanupHelper()
    {
        if (helper != null) { File.Delete(helper); helper = null; }
    }

    void CheckWorker()
    {
        if (worker == null || !worker.HasExited) return;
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
            if (!installing) LoadFamily();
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
