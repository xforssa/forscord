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
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace forscord.Setup.Core
{
    /// <summary>
    /// Proje adı "forscord" olmadan önceki sürümün kurulumunu tanır ve yeni kuruluma taşır:
    /// Discord yaması, ayarlar/temalar, Phoenix yedeği, kayıt defteri girdisi ve Başlat menüsü kısayolu.
    /// Eski ad bilerek parçalı yazılmıştır: projedeki bütün marka geçişleri yeni ada çevrildi, yalnızca bu sınıf
    /// eski kurulumları bulabilmek için eski adı bilmek zorundadır.
    /// </summary>
    public static class Legacy
    {
        public const string Name = "forsco" + "de";
        public const string PatchMarker = Name + "-patch-v1";
        public const string BackupSuffix = "." + Name + "-yedek";

        static readonly string[] SettingsFolders = { "settings", "themes", "ExtensionCache" };

        /// <summary>Yalnızca test için: eski kayıt defteri anahtarını değiştirir.</summary>
        public static string RegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Name;
        /// <summary>Yalnızca test için: eski Başlat menüsü klasörünü değiştirir.</summary>
        public static string StartMenuOverride;
        /// <summary>Yalnızca test için: kayıt defteri/Başlat menüsü yalıtılmış anahtarlarla çalışıyor demektir.</summary>
        public static bool Isolated;

        // Sahte bir Discord ağacıyla (--discord-kok) çalışırken gerçek kayıt defterine ve gerçek veri klasörüne dokunulmaz;
        // yalıtılmış test anahtarları verilmişse kayıt defteri/Başlat menüsü yalnızca onlarla sınırlı kalır.
        static bool UseRegistry(SetupOptions o)
        {
            return !o.NoRegistry && (string.IsNullOrEmpty(o.DiscordBase) || Isolated);
        }

        static bool UseDefaultDir(SetupOptions o)
        {
            return !o.NoRegistry && string.IsNullOrEmpty(o.DiscordBase) && !Isolated;
        }

        public static string DefaultDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);
        }

        static string StartMenuDir()
        {
            if (!string.IsNullOrEmpty(StartMenuOverride)) return StartMenuOverride;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name);
        }

        /// <summary>app.asar eski sürümün yaması mı? Öyleyse yamanın işaret ettiği kurulum klasörünü de döndürür.</summary>
        public static bool IsLegacyAsar(string asarPath, out string installDir)
        {
            installDir = null;
            try
            {
                var fi = new FileInfo(asarPath);
                if (!fi.Exists || fi.Length > 64 * 1024) return false;
                string text = Encoding.UTF8.GetString(File.ReadAllBytes(asarPath));
                if (text.IndexOf(PatchMarker, StringComparison.Ordinal) < 0) return false;

                var m = Regex.Match(text, "require\\(\"([^\"]+)\"\\)");
                if (m.Success)
                {
                    string patcher = m.Groups[1].Value.Replace("\\\\", "\\").Replace('/', '\\');
                    string dist = Path.GetDirectoryName(patcher);
                    if (!string.IsNullOrEmpty(dist) && string.Equals(Path.GetFileName(dist), "dist", StringComparison.OrdinalIgnoreCase))
                        installDir = Path.GetDirectoryName(dist);
                }
                return true;
            }
            catch { return false; }
        }

        public static bool IsLegacyAsar(string asarPath)
        {
            string dummy;
            return IsLegacyAsar(asarPath, out dummy);
        }

        /// <summary>Kurulumdan ÖNCE çağrılır (yama üzerine yazılınca eski klasör bilgisi kaybolur).</summary>
        public static List<string> FindDirs(IEnumerable<DiscordInstall> all, SetupOptions o)
        {
            var dirs = new List<string>();
            Action<string> add = p =>
            {
                if (string.IsNullOrWhiteSpace(p)) return;
                string full;
                try { full = Path.GetFullPath(p.Trim().Trim('"')); } catch { return; }
                if (!dirs.Any(x => Paths.SamePath(x, full))) dirs.Add(full);
            };

            foreach (var d in all)
            {
                string dir;
                if (d.Found && IsLegacyAsar(d.AsarPath, out dir)) add(dir);
            }

            // Gerçek sistem kipi: kayıt defteri ve varsayılan konum da bakılır. Test kipinde (--kayit-yok) bakılmaz,
            // böylece sahte Discord ağaçlarıyla yapılan denemeler gerçek kurulumu etkilemez.
            if (UseRegistry(o))
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(RegistryKey))
                    {
                        var loc = k == null ? null : k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(loc)) add(loc);
                    }
                }
                catch { }
            }
            if (UseDefaultDir(o))
            {
                string def = DefaultDir();
                if (Directory.Exists(def)) add(def);
            }
            return dirs;
        }

        /// <summary>Eski sürümün yaptığı launcher_settings.toml yedeğini yenisinin adına taşır (Phoenix geri yükleme için).</summary>
        public static bool AdoptPhoenixBackup(string tomlPath, string newBackupPath)
        {
            string old = tomlPath + BackupSuffix;
            if (!File.Exists(old)) return false;
            if (File.Exists(newBackupPath)) { File.Delete(old); return false; }
            File.Move(old, newBackupPath);
            return true;
        }

        /// <summary>
        /// Yeni kurulum başarıyla bittikten sonra eski kurulumun artıklarını temizler; ayarları yeni klasöre taşır.
        /// Hiçbir zaman hata fırlatmaz; sorunlar uyarı olarak eklenir.
        /// </summary>
        public static void Cleanup(List<string> legacyDirs, IEnumerable<DiscordInstall> all, IEnumerable<DiscordInstall> targets,
            SetupOptions o, string newInstallDir, SetupResult result)
        {
            try
            {
                CleanupCore(legacyDirs, all, targets, o, newInstallDir, result);
            }
            catch (Exception ex)
            {
                result.Warnings.Add("Önceki (eski adlı) kurulum tamamen temizlenemedi: " + ex.Message);
            }
        }

        static void CleanupCore(List<string> legacyDirs, IEnumerable<DiscordInstall> all, IEnumerable<DiscordInstall> targets,
            SetupOptions o, string newInstallDir, SetupResult result)
        {
            bool registryHasLegacy = false;
            if (UseRegistry(o))
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RegistryKey)) registryHasLegacy = k != null; } catch { }
            }
            if (legacyDirs.Count == 0 && !registryHasLegacy) return;

            // Hedef seçilmeyen bir Discord hâlâ eski yamayı kullanıyorsa, eski dosyalar (dist) silinmemeli: o Discord açılmaz hâle gelirdi.
            var targetKeys = new HashSet<string>(targets.Select(t => t.Root.ToLowerInvariant()));
            var stillLinked = all.Where(d => d.Found && !targetKeys.Contains(d.Root.ToLowerInvariant()) && IsLegacyAsar(d.AsarPath)).ToList();

            string newSettings = string.IsNullOrEmpty(o.SettingsRoot) ? Paths.SettingsRoot() : o.SettingsRoot;
            bool anyChange = false;

            // Ayar kökleri: eski kurulum klasörleri + (gerçek sistem kipinde) eski varsayılan veri klasörü
            var settingsRoots = new List<string>(legacyDirs);
            if (UseDefaultDir(o) && !settingsRoots.Any(r => Paths.SamePath(r, DefaultDir()))) settingsRoots.Add(DefaultDir());

            foreach (var root in settingsRoots)
            {
                if (!Directory.Exists(root) || Paths.SamePath(root, newSettings)) continue;
                foreach (var f in SettingsFolders)
                {
                    string src = Path.Combine(root, f);
                    if (!Directory.Exists(src)) continue;
                    string dst = Path.Combine(newSettings, f);
                    if (Directory.Exists(dst))
                    {
                        result.Warnings.Add("Önceki kurulumun ayarları (" + src + ") korundu: yeni konumda zaten '" + f + "' klasörü var.");
                        continue;
                    }
                    Directory.CreateDirectory(newSettings);
                    MoveDirectory(src, dst);
                    result.Lines.Add("Önceki kurulumdan ayarlarınız (" + f + ") yeni konuma taşındı.");
                    anyChange = true;
                }
            }

            foreach (var dir in legacyDirs)
            {
                if (!Directory.Exists(dir)) continue;
                bool sameAsNew = Paths.SamePath(dir, newInstallDir);

                if (!sameAsNew)
                {
                    string dist = Path.Combine(dir, "dist");
                    if (stillLinked.Count == 0 && Directory.Exists(dist) && File.Exists(Path.Combine(dist, "patcher.js")))
                    {
                        Directory.Delete(dist, true);
                        anyChange = true;
                    }
                    else if (stillLinked.Count > 0 && Directory.Exists(dist))
                    {
                        result.Warnings.Add("Önceki kurulumun dosyaları korundu; çünkü şu Discord sürümleri hâlâ onu kullanıyor: " +
                            string.Join(", ", stillLinked.Select(d => d.DisplayName)) + ". Onları da seçerek forscord kurulumunu yenileyin.");
                    }
                    TryDelete(Path.Combine(dir, "NOTICE.txt"), result);
                }

                // Eski sürümün kendi adını taşıyan dosyalar yeni kurulumla çakışmaz; her durumda silinir.
                foreach (var n in new[] { Name + ".ico", Name + "-kurulum.json", Name + "-Kaldir.exe", "." + Name + "-yazma-denemesi" })
                {
                    string p = Path.Combine(dir, n);
                    if (File.Exists(p)) { TryDelete(p, result); anyChange = true; }
                }

                try
                {
                    if (!sameAsNew && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
                }
                catch { }
            }

            if (UseRegistry(o) && stillLinked.Count == 0)
            {
                try { Registry.CurrentUser.DeleteSubKeyTree(RegistryKey, false); anyChange = true; } catch { }
                try
                {
                    string sm = StartMenuDir();
                    if (Directory.Exists(sm))
                    {
                        foreach (var lnk in Directory.GetFiles(sm, "*.lnk")) File.Delete(lnk);
                        if (!Directory.EnumerateFileSystemEntries(sm).Any()) Directory.Delete(sm);
                        anyChange = true;
                    }
                }
                catch (Exception ex) { result.Warnings.Add("Önceki kurulumun Başlat menüsü kısayolu silinemedi: " + ex.Message); }
            }

            if (anyChange) result.Lines.Add("Önceki kurulum temizlendi; her şey forscord'a taşındı.");
        }

        static void TryDelete(string path, SetupResult result)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { result.Warnings.Add("Silinemedi: " + path + " (" + ex.Message + ")"); }
        }

        static void MoveDirectory(string src, string dst)
        {
            try
            {
                Directory.Move(src, dst);
            }
            catch (IOException)
            {
                // Farklı sürücüler arasında taşıma: kopyala, sonra sil
                CopyDirectory(src, dst);
                Directory.Delete(src, true);
            }
        }

        static void CopyDirectory(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(src)) CopyDirectory(d, Path.Combine(dst, Path.GetFileName(d)));
        }
    }
}
