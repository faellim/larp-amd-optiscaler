using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    internal static readonly string[] RadeonModes = { "Qualidade", "Equilibrado", "Desempenho", "Ultra desempenho", "Nativo" };
    internal static readonly string[] RadeonModeKeys = { "quality", "balanced", "performance", "ultra performance", "native" };
    internal const string RadeonFolder = "install-amd-4.6";
    internal const string RadeonBuild = "github.com/iceboerg00/larp-amd, tag amd-4.6,";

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
        if (generator == "fsr" || generator == "xess") return 2;
        if (generator == "dlss" && family >= 2) return family == 3 ? 4 : 2;
        return 1;
    }

    internal static void RequireIdle()
    {
        var processes = Process.GetProcessesByName("larp");
        try { if (processes.Length>0) throw new IOException("Feche o LARP antes de continuar."); }
        finally { foreach (var p in processes) p.Dispose(); }
    }
    internal static string ProfileDir(string root) { return Path.Combine(root, "data", Title); }

    internal static string InstallRoot(string home, int family)
    {
        var build = Path.Combine(home, "BUILD.txt");
        if (File.Exists(build)) {
            var line = File.ReadLines(build).FirstOrDefault() ?? "";
            bool amd = line.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0;
            if ((family == 0 && line.Contains(RadeonBuild)) || (family != 0 && !amd))
                return home;
        }
        return Path.Combine(home, family == 0 ? RadeonFolder : "install-rtx", "Larp");
    }

    internal static Dictionary<string,string> Read(string path, string section = null)
    {
        var result = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        bool inside = section == null;
        if (File.Exists(path)) foreach (var line in File.ReadAllLines(path)) {
            if (section != null && line.TrimStart().StartsWith("[")) {
                inside = line.Trim().Equals("[" + section + "]",StringComparison.OrdinalIgnoreCase);
                continue;
            }
            if (!inside) continue;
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
        if (values.Count == 0) return;
        var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
        if (EditLines(lines, 0, lines.Count, values))
            AtomicText(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, false);
    }

    static bool EditLines(List<string> lines, int start, int end, Dictionary<string,string> values)
    {
        bool changed = false;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = start; i < end; i++) {
            var m = Regex.Match(lines[i], @"^(\s*(\w+)\s*=\s*)[^;#]*?(\s*(?:[;#].*)?)$");
            string value;
            if (m.Success && values.TryGetValue(m.Groups[2].Value, out value)) {
                seen.Add(m.Groups[2].Value);
                var replacement = m.Groups[1].Value + value + m.Groups[3].Value;
                if (replacement != lines[i]) { lines[i] = replacement; changed = true; }
            }
        }
        var missing = values.Where(p => !seen.Contains(p.Key)).Select(p => p.Key + " = " + p.Value).ToList();
        lines.InsertRange(start, missing);
        return changed || missing.Count > 0;
    }

    static bool EditSection(List<string> lines, string section, Dictionary<string,string> values)
    {
        string header = "[" + section + "]";
        int start = lines.FindIndex(l => l.Trim().Equals(header,StringComparison.OrdinalIgnoreCase));
        if (start < 0) { start = lines.Count; lines.Add(header); }
        int end = lines.FindIndex(start+1,l => l.TrimStart().StartsWith("["));
        return EditLines(lines,start+1,end < 0 ? lines.Count : end,values);
    }

    // The fork exposes FidelityFX input to both providers. OptiScaler's process filter
    // puts its DXGI proxy in pass-through mode before any graphics hooks are installed.
    static string[] RadeonExclusions(string ini)
    {
        string value;
        if (!Read(ini,"ProcessFilter").TryGetValue("ProcessExclusionList",out value) ||
            value.Equals("auto",StringComparison.OrdinalIgnoreCase)) return new string[0];
        return value.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries);
    }

    internal static bool UsesOptiScaler(string ini)
    {
        return !RadeonExclusions(ini).Contains("larp.exe",StringComparer.OrdinalIgnoreCase);
    }

    internal static void SetRadeonScaler(string ini, bool useOpti)
    {
        var lines = File.ReadAllLines(ini).ToList();
        var exclusions = RadeonExclusions(ini).ToList();
        var filter = new Dictionary<string,string>();
        if (useOpti) {
            if (exclusions.RemoveAll(n => n.Equals("larp.exe",StringComparison.OrdinalIgnoreCase)) > 0)
                filter["ProcessExclusionList"] = exclusions.Count == 0 ? "auto" : string.Join("|",exclusions);
            string target;
            if (Read(ini,"ProcessFilter").TryGetValue("TargetProcessName",out target) &&
                target.Length > 0 && !target.Equals("auto",StringComparison.OrdinalIgnoreCase) &&
                !target.Equals("larp.exe",StringComparison.OrdinalIgnoreCase)) filter["TargetProcessName"] = "larp.exe";
        } else if (!exclusions.Contains("larp.exe",StringComparer.OrdinalIgnoreCase)) {
            exclusions.Add("larp.exe");
            filter["ProcessExclusionList"] = string.Join("|",exclusions);
        }
        bool changed = filter.Count > 0 && EditSection(lines,"ProcessFilter",filter);
        if (useOpti) {
            changed |= EditSection(lines,"Inputs",new Dictionary<string,string> {{"EnableFfxInputs","true"},{"UseFfxInputs","true"}});
            changed |= EditSection(lines,"Upscalers",new Dictionary<string,string> {{"Dx12Upscaler","fsr31"}});
        }
        if (changed) AtomicText(ini,string.Join(Environment.NewLine,lines)+Environment.NewLine,false);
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

    // Validate the private staged copy. Current LARP uses length-prefixed UTF-8
    // names and numbered blobs; earlier versions stored encoded blob names directly.
    static bool Committed(DirectoryInfo container, DirectoryInfo version)
    {
        if (!Regex.IsMatch(version.Name, @"^v[1-9][0-9]*$")) return false;
        var manifest = Path.Combine(version.FullName, "manifest");
        if (!File.Exists(manifest)) return false;
        using (var reader = new BinaryReader(File.OpenRead(manifest))) {
            var stream = reader.BaseStream;
            int fields = 0;
            while (stream.Position < stream.Length) {
                if (stream.Length - stream.Position < 4) return false;
                uint length = reader.ReadUInt32();
                if (length > stream.Length - stream.Position || length > int.MaxValue) return false;
                if (length>65536) return false;
                var bytes=reader.ReadBytes((int)length);
                try { new UTF8Encoding(false,true).GetCharCount(bytes); }
                catch (DecoderFallbackException) { return false; }
                if (fields == 0) {
                    if (length == 0) return false;
                    ulong hash = 14695981039346656037UL;
                    var slug = new StringBuilder();
                    foreach (byte b in bytes) {
                        hash = unchecked((hash ^ b) * 1099511628211UL);
                        if (slug.Length>=100) continue;
                        char c=(char)b;
                        if ((c>='A' && c<='Z') || (c>='a' && c<='z') || (c>='0' && c<='9') || c=='-' || c=='_') slug.Append(c);
                        else slug.Append('%').Append(b.ToString("X2"));
                    }
                    if (slug.Length>100) slug.Length=100;
                    if (!container.Name.Equals(slug+"~"+hash.ToString("x16"),StringComparison.OrdinalIgnoreCase)) return false;
                } else if (fields>=2 && !File.Exists(Path.Combine(version.FullName,(fields-2).ToString()))) return false;
                fields++;
            }
            return fields > 2;
        }
    }

    static bool HasProgress(string stage)
    {
        foreach (var account in new DirectoryInfo(stage).EnumerateDirectories()) {
            if (!Regex.IsMatch(account.Name, "^[0-9a-fA-F]{16}$")) continue;
            foreach (var config in account.EnumerateDirectories())
                foreach (var container in config.EnumerateDirectories()) {
                    if (container.Name.Contains("~")) {
                        if (container.EnumerateDirectories().Any(v => Committed(container,v))) return true;
                    } else if (Regex.IsMatch(container.Name, @"^(?:[\w-]|%[0-9A-Fa-f]{2})+$") &&
                               container.EnumerateFiles().Any(f => Regex.IsMatch(f.Name, @"^(?:[\w-]|%[0-9A-Fa-f]{2})+$") && f.Length > 0)) {
                        return true;
                    }
                }
        }
        return false;
    }

    internal static void Recover(string root)
    {
        var parent = Profiles.ProfileDir(root);
        var marker = Path.Combine(parent, ".horizonte-save-pending");
        if (!File.Exists(marker)) return;
        var name = File.ReadAllText(marker);
        if (!Regex.IsMatch(name, @"^backup-\d{8}-\d{6}-[a-f0-9]{6}$"))
            throw new IOException("Registro de importação inválido em " + parent);
        var backup = Path.Combine(parent,name,"saves");
        var dest = Path.Combine(parent,"saves");
        NoLinks(dest); NoLinks(backup);
        if (!Directory.Exists(dest)) Directory.Move(backup,dest);
        File.Delete(marker);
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
        Recover(root);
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
        var marker = Path.Combine(parent,".horizonte-save-pending");
        try {
            CopyTree(new DirectoryInfo(source), stage);
            if (!HasProgress(stage)) throw new IOException("Nenhum contêiner de save válido foi encontrado. Confira a pasta de origem.");
            Profiles.RequireIdle();
            if (Directory.Exists(dest)) {
                backup = Path.Combine(parent, "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0,6), "saves");
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                Profiles.AtomicText(marker,Path.GetFileName(Path.GetDirectoryName(backup)),false);
                Directory.Move(dest, backup);
            }
            try { Directory.Move(stage, dest); }
            catch { if (backup != null && !Directory.Exists(dest)) Directory.Move(backup, dest); throw; }
            if (backup != null) File.Delete(marker);
        } finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
        return backup == null ? "Progresso importado." : "Progresso importado. Backup em " + Path.GetFileName(Path.GetDirectoryName(backup)) + ".";
    }
}
