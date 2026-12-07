using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;

internal static class Profiles
{
    internal const string Title = "7952987A";
    internal static readonly string[] SeriesNames = { "AMD Radeon", "RTX 20", "RTX 30", "RTX 40", "RTX 50" };
    internal static readonly string[] SeriesKeys = { "radeon", "rtx20", "rtx30", "rtx40", "rtx50" };

    // Earlier releases stored four capability families, with one shared ID for RTX 20 and 30.
    internal static int FamilyForSeries(int series)
    {
        return series < 2 ? series : series - 1;
    }

    internal static int RestoreSeries(Dictionary<string,string> prefs)
    {
        string value;
        if (prefs.TryGetValue("gpu_series",out value)) {
            int series = Array.IndexOf(SeriesKeys,value);
            if (series >= 0) return series;
        }
        if (prefs.TryGetValue("family",out value)) {
            switch (value) {
                case "0": return 0;
                case "1": return DetectSeries()==2 ? 2 : 1;
                case "2": return 3;
                case "3": return 4;
            }
        }
        return DetectSeries();
    }
    internal static readonly string[] Modes = { "Qualidade", "Ultra qualidade", "Equilibrado", "Desempenho", "Nativo" };
    internal static readonly string[] ModeKeys = { "quality", "ultra quality", "balanced", "performance", "native" };

    static int DetectSeries()
    {
        try {
            using (var search = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
            using (var cards = search.Get()) {
                foreach (ManagementObject card in cards) using (card) {
                    var match = Regex.Match(Convert.ToString(card["Name"]), @"GeForce\s+RTX\s+(20|30|40|50)\d{2}", RegexOptions.IgnoreCase);
                    if (match.Success) {
                        var family = match.Groups[1].Value;
                        return Array.IndexOf(SeriesKeys,"rtx"+family);
                    }
                }
            }
        } catch (ManagementException) { } catch (UnauthorizedAccessException) { } catch (System.Runtime.InteropServices.COMException) { }
        return 0;
    }

    internal static int MaxFactor(string generator, int family)
    {
        if (generator == "mvfg") return 6;
        if (generator == "fsr") return 2;
        if (generator == "dlss" && family >= 2) return family == 3 ? 4 : 2;
        return 1;
    }

    internal static string ProfileDir(string root) { return Path.Combine(root, "data", Title); }

    internal static string InstallRoot(string home, int family)
    {
        var build = Path.Combine(home, "BUILD.txt");
        if (File.Exists(build) && File.Exists(Path.Combine(home, @"bin\larp.exe"))) {
            var line = File.ReadLines(build).FirstOrDefault() ?? "";
            bool amd = line.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0;
            if ((family == 0 && amd && File.Exists(Path.Combine(home, @"bin\dxgi.dll"))) || (family != 0 && !amd))
                return home;
        }
        return Path.Combine(home, family == 0 ? "install" : "install-rtx", "Larp");
    }

    internal static Dictionary<string,string> Read(string path)
    {
        var result = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(path)) foreach (var line in File.ReadAllLines(path)) {
            var m = Regex.Match(line, @"^\s*(\w+)\s*=\s*([^;#]*)");
            if (m.Success) result[m.Groups[1].Value] = m.Groups[2].Value.Trim();
        }
        return result;
    }

    internal static void AtomicText(string path, string value, bool bom)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(temp, value, new UTF8Encoding(bom));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        } finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    internal static void Update(string path, Dictionary<string,string> values)
    {
        var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < lines.Count; i++) {
            var m = Regex.Match(lines[i], @"^(\s*(\w+)\s*=\s*)[^;#]*?(\s*(?:[;#].*)?)$");
            string value;
            if (m.Success && values.TryGetValue(m.Groups[2].Value, out value)) {
                seen.Add(m.Groups[2].Value);
                lines[i] = m.Groups[1].Value + value + m.Groups[3].Value;
            }
        }
        lines.InsertRange(0, values.Where(p => !seen.Contains(p.Key)).Select(p => p.Key + " = " + p.Value));
        AtomicText(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, false);
    }
}

internal static class SaveImport
{
    internal static string Find(string selected)
    {
        var root = Path.GetFullPath(selected).TrimEnd(Path.DirectorySeparatorChar);
        var paths = new List<string>();
        if (string.Equals(Path.GetFileName(root), "saves", StringComparison.OrdinalIgnoreCase)) paths.Add(root);
        foreach (var sub in new[] { @"data\7952987A\saves", @"Larp\data\7952987A\saves", @"7952987A\saves", "saves" })
            paths.Add(Path.Combine(root, sub));
        foreach (var path in paths) {
            if (Directory.Exists(path) && Directory.EnumerateDirectories(path).Any(d =>
                Regex.IsMatch(Path.GetFileName(d), "^[0-9a-f]{16}$", RegexOptions.IgnoreCase))) return path;
        }
        throw new IOException("Não encontrei saves do LARP. Escolha a pasta Larp, data, 7952987A ou saves da instalação de origem.");
    }

    static void NoLinks(string path)
    {
        for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
            if (dir.Exists && (dir.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Escolha a pasta real, sem atalhos ou junções: " + dir.FullName);
    }

    static int CopyTree(DirectoryInfo source, string dest)
    {
        Directory.CreateDirectory(dest);
        int files = 0;
        foreach (var item in source.EnumerateFileSystemInfos()) {
            if ((item.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("O save contém um link: " + item.Name);
            var to = Path.Combine(dest, item.Name);
            if (item is DirectoryInfo) files += CopyTree((DirectoryInfo)item, to);
            else { File.Copy(item.FullName, to); files++; }
        }
        return files;
    }

    internal static string Copy(string selected, string root)
    {
        var source = Find(selected);
        var parent = Path.GetFullPath(Profiles.ProfileDir(root));
        var dest = Path.Combine(parent, "saves");
        NoLinks(source); NoLinks(dest);
        var cmp = StringComparison.OrdinalIgnoreCase;
        if (source.Equals(dest, cmp)) return "Esta instalação já usa o save selecionado.";
        if (parent.StartsWith(source + "\\", cmp) || source.StartsWith(dest + "\\", cmp))
            throw new IOException("Origem e destino se sobrepõem. Escolha outra pasta.");
        Directory.CreateDirectory(parent);
        var stage = Path.Combine(parent, ".import-" + Guid.NewGuid().ToString("N"));
        string backup = null;
        try {
            if (CopyTree(new DirectoryInfo(source), stage) == 0) throw new IOException("A origem não contém arquivos de save.");
            if (Directory.Exists(dest)) {
                backup = Path.Combine(parent, "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0,6), "saves");
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                Directory.Move(dest, backup);
            }
            try { Directory.Move(stage, dest); }
            catch { if (backup != null && !Directory.Exists(dest)) Directory.Move(backup, dest); throw; }
        } finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
        return backup == null ? "Progresso importado." : "Progresso importado. Backup em " + Path.GetFileName(Path.GetDirectoryName(backup)) + ".";
    }
}
