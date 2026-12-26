// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace forscord.Setup.Core
{
    public static class DiscordScanner
    {
        static readonly string[][] Branches =
        {
            new[] { "stable", "Discord", "Discord" },
            new[] { "canary", "DiscordCanary", "Discord Canary" },
            new[] { "ptb", "DiscordPTB", "Discord PTB" }
        };

        public static string BaseDir(string overrideBase)
        {
            return !string.IsNullOrEmpty(overrideBase)
                ? overrideBase
                : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }

        public static List<DiscordInstall> Scan(string overrideBase)
        {
            string baseDir = BaseDir(overrideBase);
            var list = new List<DiscordInstall>();
            foreach (var b in Branches)
            {
                var d = new DiscordInstall
                {
                    Key = b[0],
                    FolderName = b[1],
                    DisplayName = b[2],
                    Root = Path.Combine(baseDir, b[1]),
                    State = PatchState.Missing
                };
                try
                {
                    if (Directory.Exists(d.Root))
                    {
                        string app = LatestAppDir(d.Root);
                        if (app != null)
                        {
                            d.AppDir = app;
                            d.AppVersion = Path.GetFileName(app).Substring(4);
                            d.HasPhoenix = Directory.GetDirectories(d.Root, "phoenix-*").Length > 0;
                            d.State = Classify(d);
                            d.Running = IsRunning(d);
                        }
                    }
                }
                catch
                {
                    // Okunamayan klasör: "bulunamadı" olarak kalır
                }
                list.Add(d);
            }
            return list;
        }

        /// <summary>Kök içindeki tüm app-* klasörleri (kaldırma sırasında eski sürümler de temizlenir).</summary>
        public static List<string> AllAppDirs(string root)
        {
            var res = new List<string>();
            if (!Directory.Exists(root)) return res;
            foreach (var dir in Directory.GetDirectories(root, "app-*"))
            {
                if (Directory.Exists(Path.Combine(dir, "resources"))) res.Add(dir);
            }
            return res;
        }

        static string LatestAppDir(string root)
        {
            string best = null;
            Version bestVer = null;
            foreach (var dir in Directory.GetDirectories(root, "app-*"))
            {
                Version v;
                if (!Version.TryParse(Path.GetFileName(dir).Substring(4), out v)) continue;
                string res = Path.Combine(dir, "resources");
                if (!File.Exists(Path.Combine(res, "app.asar")) && !File.Exists(Path.Combine(res, "_app.asar"))) continue;
                if (bestVer == null || v > bestVer) { best = dir; bestVer = v; }
            }
            return best;
        }

        public static PatchState Classify(DiscordInstall d)
        {
            bool hasApp = File.Exists(d.AsarPath);
            bool hasBackup = File.Exists(d.BackupAsarPath);
            if (!hasApp && !hasBackup) return PatchState.Missing;
            if (!hasApp) return PatchState.Broken;

            bool isPatch;
            string kind = AsarWriter.Sniff(d.AsarPath, out isPatch);
            if (!isPatch) return PatchState.Clean;
            if (!hasBackup) return PatchState.Broken;
            return kind == "forscord" ? PatchState.forscord : PatchState.Other;
        }

        public static List<Process> RunningProcesses(string root)
        {
            var res = new List<Process>();
            string prefix = root.TrimEnd('\\') + "\\";
            string[] names = { "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment", "Update" };
            foreach (var n in names)
            {
                Process[] procs;
                try { procs = Process.GetProcessesByName(n); } catch { continue; }
                foreach (var p in procs)
                {
                    try
                    {
                        string f = p.MainModule.FileName;
                        if (f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { res.Add(p); continue; }
                    }
                    catch
                    {
                        // erişilemeyen işlem: bizim değil
                    }
                    p.Dispose();
                }
            }
            return res;
        }

        public static bool IsRunning(DiscordInstall d)
        {
            var procs = RunningProcesses(d.Root);
            bool any = procs.Any(p => !p.ProcessName.Equals("Update", StringComparison.OrdinalIgnoreCase));
            foreach (var p in procs) p.Dispose();
            return any;
        }

        /// <summary>Discord'u önce nazikçe, olmazsa zorla kapatır. Kapatılamazsa false döner.</summary>
        public static bool CloseDiscord(string root)
        {
            var procs = RunningProcesses(root);
            if (procs.Count == 0) return true;

            foreach (var p in procs)
            {
                try { if (!p.HasExited) p.CloseMainWindow(); } catch { }
            }
            System.Threading.Thread.Sleep(1200);
            foreach (var p in procs)
            {
                try { if (!p.HasExited) p.Kill(); } catch { }
            }
            bool ok = true;
            foreach (var p in procs)
            {
                try { if (!p.WaitForExit(5000)) ok = false; } catch { }
                p.Dispose();
            }
            return ok;
        }

        public static string FindExecutable(DiscordInstall d)
        {
            string exe = Path.Combine(d.Root, d.FolderName + ".exe");
            return File.Exists(exe) ? exe : null;
        }

        public static void Launch(DiscordInstall d)
        {
            string update = Path.Combine(d.Root, "Update.exe");
            string exeName = d.FolderName + ".exe";
            if (File.Exists(update))
            {
                Process.Start(new ProcessStartInfo(update, "--processStart " + exeName) { UseShellExecute = false, WorkingDirectory = d.Root });
                return;
            }
            string exe = FindExecutable(d);
            if (exe != null) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = d.Root });
        }
    }
}
