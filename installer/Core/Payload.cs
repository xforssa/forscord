// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace forscord.Setup.Core
{
    public static class Payload
    {
        public static Stream Open(string name)
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) throw new SetupException("Kurulum paketi bozuk: gömülü kaynak bulunamadı (" + name + ").");
            return s;
        }

        public static bool Exists(string name)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceNames() is string[] names && Array.IndexOf(names, name) >= 0;
        }

        public static string ReadText(string name)
        {
            using (var s = Open(name))
            using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }

        public static long EstimatedBytes()
        {
            if (!Exists("payload.zip")) return 0;
            using (var s = Open("payload.zip"))
            using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            {
                long total = 0;
                foreach (var e in z.Entries) total += e.Length;
                return total;
            }
        }

        /// <summary>Kaynak kodu deposunun adresi (derleme sırasında biliniyorsa), yoksa boş.</summary>
        public static string Source()
        {
            if (!Exists("payload.zip")) return "";
            using (var s = Open("payload.zip"))
            using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            {
                var e = z.GetEntry("SOURCE");
                if (e == null) return "";
                using (var r = new StreamReader(e.Open(), Encoding.UTF8)) return r.ReadToEnd().Trim();
            }
        }

        /// <summary>NOTICE.txt metni; sonuna kaynak kodu adresi (veya bilinmediği) eklenir.</summary>
        public static string NoticeText()
        {
            string text = ReadText("NOTICE.txt").TrimEnd();
            string src = Source();
            string line = string.IsNullOrEmpty(src)
                ? "Kaynak kodu: Bu derlemede kaynak kodu deposunun adresi tanımlı değil. Karşılık gelen kaynak kodu için forscord'un yayımlandığı depoya bakın."
                : "Kaynak kodu: " + src;
            return text + "\n\n" + line + "\n";
        }

        /// <summary>
        /// Arayüzdeki dar lisans kutusu için NOTICE metni: === ayraçlarını kısaltır ve paragraf içindeki sert satır
        /// sonlarını birleştirir (girintili liste/tablo satırlarına dokunmaz). Dosyaya yazılan metin değişmez.
        /// </summary>
        public static string NoticeForDisplay()
        {
            string[] lines = NoticeText().Replace("\r\n", "\n").Split('\n');
            var sb = new StringBuilder();
            bool inBullet = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].TrimEnd();
                if (l.StartsWith("====")) { sb.Append(new string('=', 40)).Append('\n'); inBullet = false; continue; }
                string next = i + 1 < lines.Length ? lines[i + 1].TrimEnd() : "";
                bool bullet = l.StartsWith("- ");
                bool cont = inBullet && IsBulletContinuation(l);
                if (l.Length == 0 || (!bullet && !cont && char.IsWhiteSpace(l[0]))) inBullet = false;
                else if (bullet) inBullet = true;

                bool plain = l.Length > 0 && !char.IsWhiteSpace(l[0]) && !bullet && i > 0;
                bool joinNext;
                if (plain) joinNext = next.Length > 0 && !char.IsWhiteSpace(next[0]) && !next.StartsWith("====");
                else if (bullet || cont) joinNext = IsBulletContinuation(next);
                else joinNext = false;
                sb.Append(l).Append(joinNext ? " " : "\n");
            }
            return sb.ToString().TrimEnd() + "\n";
        }

        // "- madde" satırının iki boşlukla girintili devam satırı mı (iç içe madde veya tablo değil)?
        static bool IsBulletContinuation(string l)
        {
            return l.Length > 2 && l[0] == ' ' && l[1] == ' ' && !char.IsWhiteSpace(l[2]) && l[2] != '-';
        }

        public static string Version()
        {
            if (!Exists("payload.zip")) return "";
            using (var s = Open("payload.zip"))
            using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            {
                var e = z.GetEntry("VERSION");
                if (e == null) return "";
                using (var r = new StreamReader(e.Open(), Encoding.UTF8)) return r.ReadToEnd().Trim();
            }
        }

        /// <summary>Gömülü paketi hedef dist klasörüne açar ve SHA256SUMS.txt ile doğrular.</summary>
        public static void ExtractTo(string distDir, Action<double> progress)
        {
            if (!Exists("payload.zip"))
                throw new SetupException("Kurulum paketi bozuk: forscord dosyaları bu kurulum programında yok.");

            Directory.CreateDirectory(distDir);
            var sums = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            using (var s = Open("payload.zip"))
            using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            {
                int i = 0;
                int count = z.Entries.Count;
                foreach (var e in z.Entries)
                {
                    i++;
                    if (string.IsNullOrEmpty(e.Name)) continue;
                    string name = e.Name;
                    if (name.IndexOfAny(new[] { '\\', '/' }) >= 0 || name == ".." || name == ".")
                        throw new SetupException("Kurulum paketi bozuk: geçersiz dosya adı.", name);

                    string target = Path.Combine(distDir, name);
                    string tmp = target + ".forscord-tmp";
                    using (var src = e.Open())
                    using (var dst = File.Create(tmp)) src.CopyTo(dst);
                    if (File.Exists(target)) File.Delete(target);
                    File.Move(tmp, target);

                    if (progress != null) progress((double)i / count);
                }
            }

            string sumFile = Path.Combine(distDir, "SHA256SUMS.txt");
            if (!File.Exists(sumFile)) throw new SetupException("Kurulum paketi bozuk: SHA256SUMS.txt eksik.");
            foreach (var line in File.ReadAllLines(sumFile))
            {
                var t = line.Trim();
                if (t.Length == 0) continue;
                int sp = t.IndexOf(' ');
                if (sp < 0) continue;
                sums[t.Substring(sp + 1).Trim().TrimStart('*')] = t.Substring(0, sp).ToLowerInvariant();
            }
            foreach (var kv in sums)
            {
                string f = Path.Combine(distDir, kv.Key);
                if (!File.Exists(f) || Patcher.Sha256(f) != kv.Value)
                    throw new SetupException("Kurulum paketi doğrulanamadı: dosya bozuk veya eksik.", kv.Key);
            }
            if (!File.Exists(Path.Combine(distDir, "patcher.js")))
                throw new SetupException("Kurulum paketi bozuk: patcher.js eksik.");
        }
    }
}
