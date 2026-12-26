// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using forscord.Setup.Core;

namespace forscord.Setup
{
    /// <summary>Komut satırı bağımsız değişkenleri. Çoğu anahtar test ve otomasyon içindir.</summary>
    public sealed class CliArgs
    {
        public bool Silent;
        public string Action;            // --islem kur|guncelle|onar|kaldir
        public string Versions = "hepsi"; // --surum stable,canary,ptb | hepsi
        public string InstallDir;        // --konum
        public string DiscordBase;       // --discord-kok
        public string SettingsRoot;      // --ayar-kok
        public bool NoRegistry;          // --kayit-yok
        public bool DeleteSettings;      // --ayarlari-sil
        public bool OpenUninstall;       // --kaldir
        public bool Elevated;            // --yonetici
        public string LogFile;           // --gunluk
        public string RegKey;            // --kayit-anahtari <HKCU alt anahtarı> (yalnız test)
        public string StartMenu;         // --baslat-menusu <klasör> (yalnız test)
        public string Automation;        // --otomatik <klasör>: arayüzü kendi kendine gezip ekran görüntüsü alır

        public static CliArgs Parse(string[] args)
        {
            var c = new CliArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string next = i + 1 < args.Length ? args[i + 1] : null;
                switch (a.ToLowerInvariant())
                {
                    case "--sessiz": c.Silent = true; break;
                    case "--islem": c.Action = next; i++; break;
                    case "--surum": c.Versions = next; i++; break;
                    case "--konum": c.InstallDir = next; i++; break;
                    case "--discord-kok": c.DiscordBase = next; i++; break;
                    case "--ayar-kok": c.SettingsRoot = next; i++; break;
                    case "--kayit-yok": c.NoRegistry = true; break;
                    case "--ayarlari-sil": c.DeleteSettings = true; break;
                    case "--kaldir": c.OpenUninstall = true; break;
                    case "--yonetici": c.Elevated = true; break;
                    case "--gunluk": c.LogFile = next; i++; break;
                    case "--kayit-anahtari": c.RegKey = next; i++; break;
                    case "--baslat-menusu": c.StartMenu = next; i++; break;
                    case "--otomatik": c.Automation = next; i++; break;
                }
            }
            return c;
        }

        public List<string> VersionKeys()
        {
            string v = (Versions ?? "hepsi").Trim().ToLowerInvariant();
            if (v == "hepsi" || v == "all") return new List<string> { "stable", "canary", "ptb" };
            return v.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
        }

        public string ResolveInstallDir()
        {
            if (!string.IsNullOrEmpty(InstallDir)) return InstallDir;
            if (!NoRegistry)
            {
                string reg = UninstallRegistry.ReadInstallLocation();
                if (!string.IsNullOrEmpty(reg)) return reg;
            }
            return Paths.DefaultInstallDir();
        }
    }

    public static class SilentRunner
    {
        public static int Run(CliArgs c)
        {
            var log = new StringBuilder();
            Action<string> write = s =>
            {
                log.AppendLine(DateTime.Now.ToString("HH:mm:ss") + " " + s);
            };
            int code = 0;
            try
            {
                string action = (c.Action ?? "kur").ToLowerInvariant();
                if (action != "kur" && action != "guncelle" && action != "onar" && action != "kaldir")
                    throw new SetupException("Bilinmeyen işlem: " + action + " (kur, guncelle, onar veya kaldir olmalı).");

                var o = new SetupOptions
                {
                    Action = action,
                    InstallDir = c.ResolveInstallDir(),
                    DiscordBase = c.DiscordBase,
                    NoRegistry = c.NoRegistry,
                    DeleteSettings = c.DeleteSettings,
                    SettingsRoot = c.SettingsRoot,
                    Keys = c.VersionKeys()
                };
                if ((c.Versions ?? "hepsi").Trim().ToLowerInvariant() == "hepsi")
                    o.Keys = DiscordScanner.Scan(c.DiscordBase).Where(d => d.Found).Select(d => d.Key).ToList();
                write("İşlem: " + action + " | konum: " + o.InstallDir);
                string last = null;
                var res = Operations.Run(o, p =>
                {
                    string line = (int)p.Percent + "% " + p.Title + " - " + p.Detail;
                    if (line != last) { write(line); last = line; }
                });
                foreach (var l in res.Lines) write("+ " + l);
                foreach (var w in res.Warnings) write("! " + w);
                write("Başarılı.");
            }
            catch (SetupException ex)
            {
                write("HATA: " + ex.Message + (ex.Detail != null ? " [" + ex.Detail + "]" : ""));
                code = ex.NeedsAdmin ? 740 : 1;
            }
            catch (Exception ex)
            {
                write("BEKLENMEYEN HATA: " + ex);
                code = 2;
            }

            string logFile = c.LogFile ?? Path.Combine(Path.GetTempPath(), "forscord-kurulum.log");
            try { File.WriteAllText(logFile, log.ToString(), new UTF8Encoding(true)); } catch { }
            return code;
        }
    }

    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            var c = CliArgs.Parse(args);
            if (!string.IsNullOrEmpty(c.RegKey)) { Paths.RegistryKey = c.RegKey; Legacy.RegistryKey = c.RegKey + "-eski"; Legacy.Isolated = true; }
            if (!string.IsNullOrEmpty(c.StartMenu)) { Paths.StartMenuOverride = c.StartMenu; Legacy.StartMenuOverride = c.StartMenu + "-eski"; }
            if (c.Silent) return SilentRunner.Run(c);
            return Ui.UiHost.Run(c);
        }
    }
}
