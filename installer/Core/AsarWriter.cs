// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace forscord.Setup.Core
{
    /// <summary>
    /// Discord'un app.asar dosyasının yerine yazılan, küçük ve yalnızca iki dosyalı asar arşivini üretir.
    /// Biçim: [4][başlıkBoyutu][yükBoyutu][metinUzunluğu] + JSON başlık (4 bayta hizalı) + dosya içerikleri.
    /// </summary>
    public static class AsarWriter
    {
        public const string Marker = "forscord-patch-v1";

        public static byte[] BuildInjector(string patcherJsPath)
        {
            string requirePath = patcherJsPath.Replace('\\', '/').Replace("\"", "\\\"");
            byte[] indexJs = new UTF8Encoding(false).GetBytes("// " + Marker + "\nrequire(\"" + requirePath + "\");\n");
            byte[] packageJson = new UTF8Encoding(false).GetBytes("{\"name\":\"discord\",\"main\":\"index.js\"}");
            return Build(new List<KeyValuePair<string, byte[]>>
            {
                new KeyValuePair<string, byte[]>("index.js", indexJs),
                new KeyValuePair<string, byte[]>("package.json", packageJson)
            });
        }

        public static byte[] Build(List<KeyValuePair<string, byte[]>> files)
        {
            var header = new StringBuilder("{\"files\":{");
            long offset = 0;
            for (int i = 0; i < files.Count; i++)
            {
                if (i > 0) header.Append(',');
                header.Append('"').Append(files[i].Key).Append("\":{\"size\":").Append(files[i].Value.Length)
                      .Append(",\"offset\":\"").Append(offset).Append("\"}");
                offset += files[i].Value.Length;
            }
            header.Append("}}");

            byte[] json = Encoding.UTF8.GetBytes(header.ToString());
            int strLen = json.Length;
            int padded = (strLen + 3) & ~3;
            int payloadSize = 4 + padded;
            int headerBufLen = 4 + payloadSize;

            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(4);
                w.Write(headerBufLen);
                w.Write(payloadSize);
                w.Write(strLen);
                w.Write(json);
                for (int i = strLen; i < padded; i++) w.Write((byte)0);
                foreach (var f in files) w.Write(f.Value);
                w.Flush();
                return ms.ToArray();
            }
        }

        /// <summary>Küçük bir asar dosyasının içeriğinde forscord işaretçisini arar (yalnızca küçük dosyalar okunur).</summary>
        public static string Sniff(string asarPath, out bool isPatch)
        {
            isPatch = false;
            var fi = new FileInfo(asarPath);
            if (!fi.Exists) return "yok";
            if (fi.Length > 64 * 1024) return "orijinal";
            string text = Encoding.UTF8.GetString(File.ReadAllBytes(asarPath));
            // Önceki ada ait kurulumlar da bizimdir (taşınma işlemi Legacy sınıfında yapılır)
            if (text.IndexOf(Marker, StringComparison.Ordinal) >= 0 ||
                text.IndexOf(Legacy.PatchMarker, StringComparison.Ordinal) >= 0) { isPatch = true; return "forscord"; }
            if (text.IndexOf("patcher.js", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("vencord", StringComparison.OrdinalIgnoreCase) >= 0) { isPatch = true; return "diger"; }
            return "bilinmeyen";
        }
    }
}
