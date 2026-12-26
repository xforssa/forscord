// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace forscord.Setup.Core
{
    public static class Patcher
    {
        public static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var s = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <summary>
        /// app.asar -> _app.asar (özgün yedek) ve yerine forscord yükleyicisini yazar.
        /// Dönüş: yedeklenen özgün dosyanın SHA-256 değeri.
        /// </summary>
        public static string Patch(DiscordInstall d, string patcherJsPath)
        {
            string res = d.ResourcesDir;
            string app = d.AsarPath;
            string backup = d.BackupAsarPath;

            if (!Directory.Exists(res))
                throw new SetupException("Discord klasörü bulunamadı.", res);

            bool appExists = File.Exists(app);
            bool backupExists = File.Exists(backup);

            if (!appExists && !backupExists)
                throw new SetupException("Discord'un uygulama dosyası (app.asar) bulunamadı.", app);

            if (appExists)
            {
                bool isPatch;
                AsarWriter.Sniff(app, out isPatch);
                if (!isPatch)
                {
                    // Güncel, yamasız Discord dosyası: eski bir yedek varsa geçersizdir, yenisi yedeklenir.
                    if (backupExists) File.Delete(backup);
                    File.Move(app, backup);
                    backupExists = true;
                }
                else if (!backupExists)
                {
                    throw new SetupException(
                        "Discord dosyaları tutarsız: yama var ancak özgün dosya yedeği (_app.asar) yok.",
                        "Discord'u yeniden kurmanız gerekebilir.");
                }
            }

            string sha = Sha256(backup);

            byte[] asar = AsarWriter.BuildInjector(patcherJsPath);
            string tmp = app + ".forscord-tmp";
            File.WriteAllBytes(tmp, asar);
            if (File.Exists(app)) File.Delete(app);
            File.Move(tmp, app);

            // Doğrulama: yazılan dosya okunabiliyor ve işaretçi var mı?
            bool ok;
            if (AsarWriter.Sniff(app, out ok) != "forscord")
                throw new SetupException("Yama doğrulanamadı.", app);

            return sha;
        }

        /// <summary>
        /// forscord yamasını kaldırır; _app.asar dosyasını app.asar olarak geri koyar.
        /// Dönüş: true = geri yüklendi, false = bu klasörde forscord yaması yoktu.
        /// </summary>
        public static bool Unpatch(string appDir, out string warning)
        {
            warning = null;
            string res = Path.Combine(appDir, "resources");
            string app = Path.Combine(res, "app.asar");
            string backup = Path.Combine(res, "_app.asar");

            bool isPatch = false;
            string kind = File.Exists(app) ? AsarWriter.Sniff(app, out isPatch) : "yok";

            if (kind == "forscord")
            {
                if (!File.Exists(backup))
                {
                    warning = "Özgün Discord dosyası (_app.asar) bulunamadı: " + appDir + ". Discord'u yeniden kurmanız gerekebilir.";
                    return false;
                }
                File.Delete(app);
                File.Move(backup, app);
                return true;
            }

            if (kind == "yok" && File.Exists(backup))
            {
                // app.asar yok, yedek var: yedeği geri koy (yarım kalmış kurulum)
                File.Move(backup, app);
                return true;
            }
            return false;
        }
    }

    public static class Phoenix
    {
        const string BackupSuffix = ".forscord-yedek";

        static string Toml(string root) { return Path.Combine(root, "launcher_settings.toml"); }

        /// <summary>launcher_settings.toml içinde distribution = "phoenix" ise "app" yapar (yedek alarak).</summary>
        public static bool Apply(string root)
        {
            string path = Toml(root);
            if (!File.Exists(path)) return false;
            // Önceki sürümün aldığı yedek varsa yeni adla devralınır; böylece kaldırırken Phoenix ayarı geri yüklenebilir.
            bool adopted = Legacy.AdoptPhoenixBackup(path, path + BackupSuffix);
            string text = File.ReadAllText(path);
            var re = new Regex("(?m)^(\\s*distribution\\s*=\\s*)\"phoenix\"", RegexOptions.IgnoreCase);
            if (!re.IsMatch(text)) return adopted;
            if (!File.Exists(path + BackupSuffix)) File.Copy(path, path + BackupSuffix);
            File.WriteAllText(path, re.Replace(text, "$1\"app\""), new System.Text.UTF8Encoding(false));
            return true;
        }

        public static bool Restore(string root)
        {
            string path = Toml(root);
            string backup = path + BackupSuffix;
            if (!File.Exists(backup)) Legacy.AdoptPhoenixBackup(path, backup);
            if (!File.Exists(backup)) return false;
            File.Copy(backup, path, true);
            File.Delete(backup);
            return true;
        }
    }
}
