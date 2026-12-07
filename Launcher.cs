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
    static readonly Color Ink = Color.FromArgb(20,35,37), Muted = Color.FromArgb(62,89,88),
        Paper = Color.FromArgb(245,244,235), Tile = Color.FromArgb(230,235,225),
        Teal = Color.FromArgb(15,89,83), Amber = Color.FromArgb(255,191,112);
    readonly string home;
    readonly ComboBox gpu = new ComboBox(), scaler = new ComboBox(), mode = new ComboBox(),
        generator = new ComboBox(), factor = new ComboBox(), console = new ComboBox();
    readonly TextBox game = new TextBox();
    readonly Button action = new Button(), import = new Button(), openSave = new Button();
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
        BackColor = Paper; ForeColor = Ink;
        ClientSize = new Size(800, 638);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScroll = true;
        page.Size = ClientSize; Controls.Add(page);
        var header = new Horizon();
        Place(page, header, 0,0,800,116);
        Caption(header, "L A R P", 26,15,200,23,10,Amber,true);
        Caption(header, "Horizonte", 23,37,370,60,31,Color.White,true);
        Place(page, controls, 0,116,800,422);
        Caption(controls, "Perfil gráfico", 25,14,236,34,17,Ink,true);
        Place(controls,runtime,285,21,488,23);
        runtime.TextAlign = ContentAlignment.MiddleRight; runtime.ForeColor = Muted;

        var left = new Panel { BackColor = Tile };
        var right = new Panel { BackColor = Tile };
        Place(controls,left,26,60,365,183);
        Place(controls,right,403,60,371,183);
        Choice(left, "Placa de vídeo", gpu, 16,10,333);
        Choice(left, "Reconstrução de imagem", scaler, 16,65,333);
        Choice(left, "Qualidade da imagem", mode, 16,120,333);
        Choice(right, "Geração de quadros", generator, 16,10,339);
        Choice(right, "Multiplicador", factor, 16,65,153);
        Choice(right, "Console", console, 181,65,174);
        Caption(right, "Desligue a geração se o minimapa piscar.",16,138,339,32,9,Muted,false);

        Caption(controls,"Jogo e progresso",25,254,370,35,17,Ink,true);
        Caption(controls,"Pasta que contém game_scarlett_master.exe",27,295,550,22,9,Muted,false);
        Place(controls,game,27,320,616,30);
        Button pick = new Button();
        StyleButton(controls,pick,"Escolher pasta",652,316,122,33,false);
        pick.Click += delegate { var path = Browse("Escolha a pasta do jogo",game.Text); if (path != null) game.Text = path; };
        StyleButton(controls,import,"Importar save…",27,367,152,33,false);
        StyleButton(controls,openSave,"Abrir pasta do save",188,367,173,33,false);
        Caption(controls,"Use o progresso de outra instalação do LARP.",376,372,397,30,9,Muted,false);
        import.Click += delegate { ImportSave(); };
        openSave.Click += delegate { Guard(delegate {
            var folder = Path.Combine(Profiles.ProfileDir(root), "saves");
            Directory.CreateDirectory(folder); Process.Start("explorer.exe", Arg(folder));
        }); };
        var footer = new Panel { BackColor = Ink };
        Place(page,footer,0,538,800,100);
        status.ForeColor = Color.WhiteSmoke;
        Place(footer,status,27,19,468,65);
        StyleButton(footer,action,"",510,21,264,52,true);
        Place(footer,progress,27,80,452,5); progress.Visible=false;
        action.Click += delegate { StartAction(); };

        gpu.Items.AddRange(Profiles.Families); mode.Items.AddRange(Profiles.Modes);
        console.Items.AddRange(new[]{"Series S","Series X"});
        generator.SelectedIndexChanged += delegate { RefreshFactors(); };
        gpu.SelectedIndexChanged += delegate { LoadFamily(); };
        var prefs = Profiles.Read(Prefs);
        int family;
        if (!int.TryParse(Value(prefs,"family",""),out family) || family < 0 || family >= gpu.Items.Count) family = Profiles.Detect();
        gpu.SelectedIndex = family;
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
    static void Choice(Control parent,string title,ComboBox box,int x,int y,int w)
    {
        Caption(parent,title,x,y,w,19,9,Muted,false);
        box.DropDownStyle=ComboBoxStyle.DropDownList; box.FlatStyle=FlatStyle.Flat;
        box.BackColor=Color.White; box.ForeColor=Ink;
        Place(parent,box,x,y+20,w,28);
    }
    static void StyleButton(Control parent,Button b,string title,int x,int y,int w,int h,bool primary)
    {
        b.Text=title; b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=primary ? 0 : 1;
        b.FlatAppearance.BorderColor=Color.FromArgb(155,175,165);
        b.BackColor=primary ? Amber : Paper; b.ForeColor=primary ? Ink : Teal;
        b.Font=new Font("Segoe UI",primary ? 12 : 9,FontStyle.Bold); b.Cursor=Cursors.Hand;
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
        var old = factor.Text;
        factor.Items.Clear();
        int max = Profiles.MaxFactor(GeneratorKey(),gpu.SelectedIndex);
        if (max == 1) factor.Items.Add("1×");
        else for (int i=2; i<=max; i++) factor.Items.Add(i+"×");
        SelectValue(factor,factor.Items.IndexOf(old)); factor.Enabled = max > 2;
    }
    void LoadFamily()
    {
        root = Profiles.InstallRoot(home,gpu.SelectedIndex);
        runtime.Text = Amd ? "Radeon   /   OptiScaler 0.9.5   ·   LARP v1.2.3-amd.2" : "GeForce   /   DLSS e FSR nativos   ·   LARP v1.2.4";
        scaler.Items.Clear();
        scaler.Items.AddRange(Amd ? new[]{"FSR via OptiScaler"} : new[]{"NVIDIA DLSS","AMD FSR"});
        scaler.Enabled = !Amd;
        generator.Items.Clear(); generator.Items.AddRange(new[]{"Desligada","FSR Frame Generation","MVFG"});
        if (gpu.SelectedIndex >= 2) generator.Items.Add("NVIDIA DLSS Frame Generation");
        var ini = Profiles.Read(Settings);
        SelectValue(scaler,!Amd && Value(ini,"upscaler","")=="fsr" ? 1 : 0);
        SelectValue(mode,Array.IndexOf(Profiles.ModeKeys,Value(ini,"upscaler_mode","quality")));
        string multiple = Value(ini,"frame_generation","off");
        string gen = Value(ini,"frame_generator","default");
        SelectValue(generator, multiple=="off" || multiple=="default" ? 0 : Array.IndexOf(new[]{"default","fsr","mvfg","dlss"},gen));
        SelectValue(factor,factor.Items.IndexOf(multiple.Replace("x","×")));
        SelectValue(console,Value(Profiles.Read(Prefs),Amd ? "console_amd" : "console_rtx","s")=="x" ? 1 : 0);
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
        status.Text=ready ? "Pronto para jogar. Confira o perfil e a pasta do jogo." : "Baixe o pacote oficial para a placa selecionada.";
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
                {"family",gpu.SelectedIndex.ToString()},{Amd ? "console_amd" : "console_rtx",console.SelectedIndex==1 ? "x" : "s"} });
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
                    {"frame_generation",generator.SelectedIndex==0 ? "off" : factor.Text.Replace("×","x")}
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
