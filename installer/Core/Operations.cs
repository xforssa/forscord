// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace forscord.Setup.Core
{
    public static class Operations
    {
        /// <summary>Arayüzde ilerlemenin gözle görülebilmesi için adımlar arasında kısa bekleme (ms). Sessiz kipte 0.</summary>
        public static int PaceMs = 0;

        static readonly string[] SettingsFolders = { "settings", "themes", "ExtensionCache" };

        static void Step(Action<Prog> rp, double percent, string title, string detail)
        {
            if (rp != null) rp(new Prog { Percent = percent, Title = title, Detail = detail });
            if (PaceMs > 0) System.Threading.Thread.Sleep(PaceMs);
        }

        public static SetupResult Run(SetupOptions o, Action<Prog> report)
        {
            try
            {
                return o.Action == "kaldir" ? Uninstall(o, report) : Apply(o, report);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new SetupException("Bu işlem için yönetici izni gerekiyor.", ex.Message, true);
            }
            catch (IOException ex)
            {
                throw new SetupException(
                    "Bir dosya başka bir program tarafından kullanılıyor veya yazılamadı. Discord'un tamamen kapalı olduğundan emin olup yeniden deneyin.",
                    ex.Message);
            }
        }

        public static string ValidateDir(string input, bool create = true)
        {
            if (string.IsNullOrWhiteSpace(input))
                throw new SetupException("Kurulum konumu boş olamaz.");

            string full;
            try
            {
                full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(input.Trim().Trim('"')));
            }
            catch
            {
                throw new SetupException("Kurulum konumu geçerli bir klasör yolu değil.", input);
            }

            string root = Path.GetPathRoot(full) ?? "";
            if (string.Equals(root.TrimEnd('\\'), full.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                throw new SetupException("Kurulum konumu bir sürücünün kök dizini olamaz. Lütfen bir alt klasör seçin.", full);

            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (!string.IsNullOrEmpty(win) && full.StartsWith(win.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                throw new SetupException("Kurulum konumu Windows klasörünün içinde olamaz.", full);

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            foreach (var n in new[] { "Discord", "DiscordCanary", "DiscordPTB" })
            {
                string dd = Path.Combine(local, n);
                if (string.Equals(full.TrimEnd('\\'), dd, StringComparison.OrdinalIgnoreCase) ||
                    full.StartsWith(dd + "\\", StringComparison.OrdinalIgnoreCase))
                    throw new SetupException("Kurulum konumu Discord klasörünün içinde olamaz.", full);
            }

            if (!create) return full;
            Directory.CreateDirectory(full);
            string probe = Path.Combine(full, ".forscord-yazma-denemesi");
            File.WriteAllText(probe, "x");
            File.Delete(probe);
            return full;
        }

        static string ActionTitle(string action)
        {
            switch (action)
            {
                case "guncelle": return "forscord Güncelleniyor...";
                case "onar": return "forscord Onarılıyor...";
                case "kaldir": return "forscord Kaldırılıyor...";
                default: return "forscord Yükleniyor...";
            }
        }

        static SetupResult Apply(SetupOptions o, Action<Prog> rp)
        {
            var result = new SetupResult();
            string title = ActionTitle(o.Action);

            Step(rp, 2, "Dosyalar Hazırlanıyor...", "Kurulum konumu denetleniyor");
            string dir = ValidateDir(o.InstallDir);
            string dist = Path.Combine(dir, "dist");

            var all = DiscordScanner.Scan(o.DiscordBase);
            // Yama üzerine yazılmadan önce eski adın kurulum klasörleri bulunur
            var legacyDirs = Legacy.FindDirs(all, o);
            var targets = new List<DiscordInstall>();
            foreach (var key in o.Keys.Distinct())
            {
                var d = all.FirstOrDefault(x => x.Key == key);
                if (d == null || !d.Found)
                    throw new SetupException("Seçilen Discord sürümü bulunamadı: " + (d != null ? d.DisplayName : key) + ". Önce Discord'u kurun ve bir kez açın.");
                targets.Add(d);
            }
            if (targets.Count == 0)
                throw new SetupException("Hiçbir Discord sürümü seçilmedi. Lütfen en az bir sürüm seçin.");

            Step(rp, 8, "Dosyalar Hazırlanıyor...", "Discord çalışıyor mu denetleniyor");
            foreach (var d in targets)
            {
                if (d.Running)
                {
                    Step(rp, 10, "Dosyalar Hazırlanıyor...", d.DisplayName + " kapatılıyor");
                    if (!DiscordScanner.CloseDiscord(d.Root))
                        throw new SetupException(d.DisplayName + " kapatılamadı. Lütfen Discord'u kendiniz kapatıp (sistem tepsisindekini de) yeniden deneyin.");
                }
            }

            Step(rp, 15, title, "forscord dosyaları kopyalanıyor");
            Payload.ExtractTo(dist, f => { if (rp != null) rp(new Prog { Percent = 15 + f * 25, Title = title, Detail = "forscord dosyaları kopyalanıyor" }); });
            Step(rp, 40, title, "Dosyalar doğrulandı");

            string version = !string.IsNullOrEmpty(o.Version) ? o.Version : Payload.Version();
            string patcher = Path.Combine(dist, "patcher.js");

            var state = InstallState.Load(dir) ?? new InstallState();
            state.InstallDir = dir;
            state.Version = version;
            state.InstalledAt = DateTime.Now.ToString("s");

            for (int i = 0; i < targets.Count; i++)
            {
                var d = targets[i];
                double basePct = 45 + 35.0 * i / targets.Count;
                Step(rp, basePct, title, d.DisplayName + " için yama uygulanıyor");

                bool phoenix = false;
                string sha = Patcher.Patch(d, patcher);
                try { phoenix = Phoenix.Apply(d.Root); } catch (Exception ex) { result.Warnings.Add("Phoenix ayarı değiştirilemedi: " + ex.Message); }
                var previous = state.Entries.FirstOrDefault(e => e.Key == d.Key && Paths.SamePath(e.Root, d.Root));
                bool phoenixChanged = phoenix || (previous != null && previous.PhoenixChanged);

                state.Entries.RemoveAll(e => e.Key == d.Key && Paths.SamePath(e.Root, d.Root));
                state.Entries.Add(new PatchedEntry
                {
                    Key = d.Key, Root = d.Root, AppDir = d.AppDir, OriginalSha256 = sha, PhoenixChanged = phoenixChanged
                });
                result.PatchedCount++;
                result.Lines.Add(d.DisplayName + " (" + d.AppVersion + ") için forscord " + VerbDone(o.Action) + ".");
                if (phoenix) result.Lines.Add(d.DisplayName + ": Phoenix yerine klasik istemci seçildi.");
            }

            Step(rp, 82, title, "Kurulum bilgileri kaydediliyor");
            File.WriteAllText(Path.Combine(dir, "NOTICE.txt"), Payload.NoticeText(), new System.Text.UTF8Encoding(false));
            using (var s = Payload.Open("forscord.ico"))
            using (var f = File.Create(Path.Combine(dir, Paths.IconName))) s.CopyTo(f);

            string uninstaller = Path.Combine(dir, Paths.UninstallerName);
            try
            {
                string self = Paths.CurrentExe();
                if (!Paths.SamePath(self, uninstaller)) File.Copy(self, uninstaller, true);
            }
            catch (Exception ex)
            {
                result.Warnings.Add("Kaldırıcı kopyalanamadı: " + ex.Message);
            }

            long size = 0;
            foreach (var f in Directory.GetFiles(dist)) size += new FileInfo(f).Length;
            if (File.Exists(uninstaller)) size += new FileInfo(uninstaller).Length;

            if (!o.NoRegistry)
            {
                Step(rp, 90, title, "Windows uygulama listesine ekleniyor");
                UninstallRegistry.Write(dir, version, size);
                try
                {
                    Shortcut.Create(Paths.StartMenuLink(), uninstaller, "", Path.Combine(dir, Paths.IconName),
                        "forscord Kurulum Sihirbazı: güncelle, onar veya kaldır");
                }
                catch (Exception ex)
                {
                    result.Warnings.Add("Başlat menüsü kısayolu oluşturulamadı: " + ex.Message);
                }
            }

            Step(rp, 96, title, "Önceki kurulum denetleniyor");
            Legacy.Cleanup(legacyDirs, all, targets, o, dir, result);

            state.Save();
            Step(rp, 100, "Tamamlandı", "Her şey hazır");
            return result;
        }

        static string VerbDone(string action)
        {
            switch (action)
            {
                case "guncelle": return "güncellendi";
                case "onar": return "onarıldı";
                default: return "kuruldu";
            }
        }

        static SetupResult Uninstall(SetupOptions o, Action<Prog> rp)
        {
            var result = new SetupResult();
            string title = ActionTitle("kaldir");

            Step(rp, 3, "Dosyalar Hazırlanıyor...", "Kurulum bilgileri okunuyor");
            string dir = Path.GetFullPath(Environment.ExpandEnvironmentVariables((o.InstallDir ?? "").Trim().Trim('"')));
            var state = InstallState.Load(dir);

            var roots = new List<string>();
            foreach (var d in DiscordScanner.Scan(o.DiscordBase))
                if (Directory.Exists(d.Root)) roots.Add(d.Root);
            if (state != null)
                foreach (var e in state.Entries)
                    if (!string.IsNullOrEmpty(e.Root) && Directory.Exists(e.Root) && !roots.Any(r => Paths.SamePath(r, e.Root)))
                        roots.Add(e.Root);

            Step(rp, 10, title, "Discord kapatılıyor");
            foreach (var r in roots)
            {
                if (!DiscordScanner.CloseDiscord(r))
                    throw new SetupException("Discord kapatılamadı. Lütfen Discord'u kendiniz kapatıp (sistem tepsisindekini de) yeniden deneyin.");
            }

            for (int i = 0; i < roots.Count; i++)
            {
                string root = roots[i];
                Step(rp, 20 + 50.0 * i / Math.Max(1, roots.Count), title, "Özgün Discord dosyaları geri yükleniyor");
                foreach (var app in DiscordScanner.AllAppDirs(root))
                {
                    string warn;
                    if (Patcher.Unpatch(app, out warn))
                    {
                        result.PatchedCount++;
                        result.Lines.Add(Path.GetFileName(root) + ": özgün Discord dosyaları geri yüklendi (" + Path.GetFileName(app) + ").");
                    }
                    if (warn != null) result.Warnings.Add(warn);
                }
                try
                {
                    if (Phoenix.Restore(root)) result.Lines.Add(Path.GetFileName(root) + ": Phoenix ayarı özgün haline döndürüldü.");
                }
                catch (Exception ex) { result.Warnings.Add("Phoenix ayarı geri yüklenemedi: " + ex.Message); }
            }

            Step(rp, 75, title, "forscord dosyaları siliniyor");
            string dist = Path.Combine(dir, "dist");
            if (Directory.Exists(dist)) Directory.Delete(dist, true);
            foreach (var name in new[] { "NOTICE.txt", Paths.IconName, InstallState.FileName })
            {
                string p = Path.Combine(dir, name);
                if (File.Exists(p)) File.Delete(p);
            }

            if (!o.NoRegistry)
            {
                Step(rp, 85, title, "Kayıt ve kısayollar temizleniyor");
                UninstallRegistry.Delete();
                try
                {
                    if (File.Exists(Paths.StartMenuLink())) File.Delete(Paths.StartMenuLink());
                    string sm = Paths.StartMenuDir();
                    if (Directory.Exists(sm) && !Directory.EnumerateFileSystemEntries(sm).Any()) Directory.Delete(sm);
                }
                catch (Exception ex) { result.Warnings.Add("Başlat menüsü kısayolu silinemedi: " + ex.Message); }
            }

            if (o.DeleteSettings)
            {
                Step(rp, 92, title, "Ayarlar ve temalar siliniyor");
                var settingsRoots = new List<string> { dir };
                string sr = string.IsNullOrEmpty(o.SettingsRoot) ? Paths.SettingsRoot() : o.SettingsRoot;
                if (!settingsRoots.Any(r => Paths.SamePath(r, sr))) settingsRoots.Add(sr);
                foreach (var r in settingsRoots)
                {
                    foreach (var f in SettingsFolders)
                    {
                        string p = Path.Combine(r, f);
                        if (Directory.Exists(p)) Directory.Delete(p, true);
                    }
                }
                result.Lines.Add("Ayarlar, temalar ve eklenti verileri silindi.");
            }
            else
            {
                result.Lines.Add("Ayarlarınız ve temalarınız korundu.");
            }

            string uninstaller = Path.Combine(dir, Paths.UninstallerName);
            if (File.Exists(uninstaller))
            {
                string self = Paths.CurrentExe();
                if (Paths.SamePath(self, uninstaller))
                {
                    SelfDelete.Schedule(uninstaller, dir);
                    result.SelfDeleteScheduled = true;
                }
                else
                {
                    try { File.Delete(uninstaller); } catch (Exception ex) { result.Warnings.Add("Kaldırıcı silinemedi: " + ex.Message); }
                }
            }
            try
            {
                if (!result.SelfDeleteScheduled && Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                    Directory.Delete(dir);
            }
            catch { }

            Step(rp, 100, "Tamamlandı", "Her şey hazır");
            return result;
        }
    }
}
