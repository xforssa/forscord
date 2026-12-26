// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace forscord.Setup.Core
{
    public static class Paths
    {
        public const string AppName = "forscord";
        public const string UninstallerName = "forscord-Kaldir.exe";
        public const string IconName = "forscord.ico";
        public static string RegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\forscord";
        /// <summary>Yalnızca test için: Başlat menüsü klasörünü değiştirir.</summary>
        public static string StartMenuOverride;

        public static string DefaultInstallDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "forscord");
        }

        /// <summary>Çalışma zamanı, ayarları her zaman %APPDATA%\forscord altında tutar.</summary>
        public static string SettingsRoot()
        {
            return DefaultInstallDir();
        }

        public static string StartMenuDir()
        {
            if (!string.IsNullOrEmpty(StartMenuOverride)) return StartMenuOverride;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "forscord");
        }

        public static string StartMenuLink()
        {
            return Path.Combine(StartMenuDir(), "forscord Kurulum Sihirbazı.lnk");
        }

        public static string CurrentExe()
        {
            return Process.GetCurrentProcess().MainModule.FileName;
        }

        public static bool SamePath(string a, string b)
        {
            try
            {
                return string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }

    public static class UninstallRegistry
    {
        public static string ReadInstallLocation()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Paths.RegistryKey))
                {
                    return k == null ? null : k.GetValue("InstallLocation") as string;
                }
            }
            catch { return null; }
        }

        public static void Write(string installDir, string version, long sizeBytes)
        {
            string exe = Path.Combine(installDir, Paths.UninstallerName);
            using (var k = Registry.CurrentUser.CreateSubKey(Paths.RegistryKey))
            {
                k.SetValue("DisplayName", "forscord");
                k.SetValue("DisplayVersion", version);
                k.SetValue("Publisher", "forscord");
                k.SetValue("DisplayIcon", Path.Combine(installDir, Paths.IconName));
                k.SetValue("InstallLocation", installDir);
                k.SetValue("UninstallString", "\"" + exe + "\" --kaldir");
                k.SetValue("QuietUninstallString", "\"" + exe + "\" --sessiz --islem kaldir");
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("EstimatedSize", (int)Math.Max(1, sizeBytes / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        public static void Delete()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(Paths.RegistryKey, false); } catch { }
        }
    }

    public static class Shortcut
    {
        public static void Create(string linkPath, string target, string arguments, string iconPath, string description)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(linkPath));
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new InvalidOperationException("WScript.Shell kullanılamıyor.");
            object shell = Activator.CreateInstance(t);
            try
            {
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { linkPath });
                Type lt = lnk.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
                lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, lnk, new object[] { arguments ?? "" });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(target) });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { iconPath });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { description });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(lnk);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }
        }
    }

    public static class SelfDelete
    {
        /// <summary>Çalışan exe kendini silemez: gecikmeli bir cmd ile siler; klasör boşsa kaldırır.</summary>
        public static void Schedule(string exePath, string dirToRemoveIfEmpty)
        {
            string args = "/c ping 127.0.0.1 -n 4 > nul & del /f /q \"" + exePath + "\"" +
                          (dirToRemoveIfEmpty != null ? " & rmdir \"" + dirToRemoveIfEmpty + "\"" : "");
            Process.Start(new ProcessStartInfo("cmd.exe", args)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }
    }
}
