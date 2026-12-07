using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

internal sealed class Launcher : Form
{
    readonly string root;
    readonly string installDir;
    readonly TextBox game = new TextBox();
    readonly Button pick = new Button();
    readonly Button action = new Button();
    readonly Label status = new Label();
    readonly ProgressBar progress = new ProgressBar();
    readonly Timer timer = new Timer();
    Process worker;
    string helper;
    bool installing;
    readonly StringBuilder errors = new StringBuilder();

    internal Launcher(string home)
    {
        installDir = Path.Combine(home, "install");
        root = File.Exists(Path.Combine(home, @"bin\larp.exe")) ? home : Path.Combine(installDir, "Larp");
        Text = "LARP + OptiScaler";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(24, 27, 32);
        ForeColor = Color.WhiteSmoke;
        ClientSize = new Size(600, 305);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Add(new Label { Text = "LARP + OptiScaler", Font = new Font(Font.FontFamily, 21, FontStyle.Bold) }, 24, 16, 550, 43);
        Add(new Label { Text = "Windows AMD   ·   Series S   ·   FSR Quality" }, 26, 63, 550, 25);
        Add(new Label { Text = "Pasta do jogo" }, 26, 107, 470, 23);
        Add(game, 26, 134, 423, 31);
        pick.Text = "Procurar…";
        Add(pick, 459, 131, 113, 32);
        pick.Click += delegate {
            using (var dialog = new FolderBrowserDialog { Description = "Selecione a pasta que contém game_scarlett_master.exe", ShowNewFolderButton = false }) {
                if (Directory.Exists(game.Text)) dialog.SelectedPath = game.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) game.Text = dialog.SelectedPath;
            }
        };
        Add(status, 26, 177, 548, 42);
        Add(progress, 26, 226, 548, 5);
        progress.Visible = false;
        action.FlatStyle = FlatStyle.Flat;
        action.BackColor = Color.FromArgb(125, 229, 177);
        action.ForeColor = Color.FromArgb(19, 34, 26);
        Add(action, 26, 245, 548, 40);
        action.Click += delegate { StartAction(); };
        AcceptButton = action;
        var saved = Path.Combine(root, "game-dir.txt");
        if (File.Exists(saved)) game.Text = File.ReadAllText(saved).Trim();
        RefreshAction();
        timer.Interval = 350;
        timer.Tick += delegate { CheckWorker(); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (worker != null && installing && !worker.HasExited) {
                e.Cancel = true;
                status.Text = "A instalação está em andamento. Aguarde para fechar.";
            }
        };
    }

    void Add(Control control, int x, int y, int width, int height)
    {
        control.SetBounds(x, y, width, height);
        if (control == pick) { pick.BackColor = Color.FromArgb(62, 68, 76); pick.FlatStyle = FlatStyle.Flat; }
        Controls.Add(control);
    }

    bool Installed()
    {
        return File.Exists(Path.Combine(root, @"bin\larp.exe"))
            && File.Exists(Path.Combine(root, @"bin\dxgi.dll"))
            && File.Exists(Path.Combine(root, @"bin\launch.ps1"));
    }

    void RefreshAction()
    {
        bool ready = Installed();
        action.Text = ready ? "Jogar" : "Instalar LARP + OptiScaler";
        status.Text = ready ? "Selecione a pasta que contém game_scarlett_master.exe." : "A instalação baixa cerca de 200 MB das releases oficiais.";
        action.Enabled = pick.Enabled = game.Enabled = true;
        progress.Visible = false;
    }

    static string Arg(string value) { return "\"" + value + "\""; }

    void StartAction()
    {
        if (worker != null) return;
        try {
            installing = !Installed();
            string args;
            if (installing) {
                if (Directory.Exists(root)) throw new IOException("Há uma instalação incompleta ou diferente nesta pasta. Coloque o launcher em outra pasta para instalar.");
                helper = Path.Combine(Path.GetTempPath(), "larp-install-" + Guid.NewGuid().ToString("N") + ".ps1");
                using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("install.ps1"))
                using (var output = new FileStream(helper, FileMode.CreateNew, FileAccess.Write)) input.CopyTo(output);
                args = "-File " + Arg(helper) + " -Destination " + Arg(installDir);
            } else {
                var folder = game.Text.Trim().Trim('"');
                if (folder.Length == 0 || !File.Exists(Path.Combine(folder, "game_scarlett_master.exe")))
                    throw new IOException("Selecione a pasta que contém game_scarlett_master.exe.");
                File.WriteAllText(Path.Combine(root, "game-dir.txt"), Path.GetFullPath(folder) + Environment.NewLine, new UTF8Encoding(true));
                args = "-File " + Arg(Path.Combine(root, @"bin\launch.ps1")) + " -SeriesS";
            }
            lock (errors) errors.Clear();
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass " + args) {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true,
                WorkingDirectory = installing ? Path.GetDirectoryName(installDir) : root
            };
            start.EnvironmentVariables.Remove("PSModulePath");
            worker = new Process { StartInfo = start };
            worker.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) {
                if (e.Data != null) lock (errors) { if (errors.Length < 6000) errors.AppendLine(e.Data); }
            };
            worker.Start();
            worker.BeginErrorReadLine();
            action.Enabled = pick.Enabled = game.Enabled = false;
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
            status.Text = installing ? "Instalado. Escolha a pasta do jogo e clique em Jogar." : "Jogo encerrado.";
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Launcher(AppDomain.CurrentDomain.BaseDirectory));
    }
}
