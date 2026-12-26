// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;

namespace forscord.Setup.Core
{
    public enum PatchState
    {
        /// <summary>Discord bulunamadı.</summary>
        Missing,
        /// <summary>Discord kurulu, yama yok.</summary>
        Clean,
        /// <summary>forscord ile yamalı.</summary>
        forscord,
        /// <summary>Başka bir mod (ör. Vencord) tarafından yamalı.</summary>
        Other,
        /// <summary>Dosyalar tutarsız (ör. _app.asar var, app.asar yok).</summary>
        Broken
    }

    public sealed class DiscordInstall
    {
        public string Key;
        public string FolderName;
        public string DisplayName;
        public string Root;
        public string AppDir;
        public string AppVersion;
        public bool HasPhoenix;
        public bool Running;
        public PatchState State;

        public bool Found { get { return State != PatchState.Missing; } }
        public string ResourcesDir { get { return AppDir == null ? null : Path.Combine(AppDir, "resources"); } }
        public string AsarPath { get { return Path.Combine(ResourcesDir, "app.asar"); } }
        public string BackupAsarPath { get { return Path.Combine(ResourcesDir, "_app.asar"); } }

        public string StatusText
        {
            get
            {
                switch (State)
                {
                    case PatchState.Missing: return "Bulunamadı";
                    case PatchState.Clean: return "forscord kurulu değil";
                    case PatchState.forscord: return "forscord kurulu";
                    case PatchState.Other: return "Başka bir mod kurulu";
                    case PatchState.Broken: return "Hasarlı";
                    default: return "";
                }
            }
        }
    }

    [DataContract]
    public sealed class PatchedEntry
    {
        [DataMember(Order = 1)] public string Key;
        [DataMember(Order = 2)] public string Root;
        [DataMember(Order = 3)] public string AppDir;
        [DataMember(Order = 4)] public string OriginalSha256;
        [DataMember(Order = 5)] public bool PhoenixChanged;
    }

    [DataContract]
    public sealed class InstallState
    {
        [DataMember(Order = 1)] public string Version;
        [DataMember(Order = 2)] public string InstallDir;
        [DataMember(Order = 3)] public string InstalledAt;
        [DataMember(Order = 4)] public List<PatchedEntry> Entries = new List<PatchedEntry>();

        public const string FileName = "forscord-kurulum.json";

        public static string PathFor(string installDir)
        {
            return Path.Combine(installDir, FileName);
        }

        public static InstallState Load(string installDir)
        {
            try
            {
                string p = PathFor(installDir);
                if (!File.Exists(p)) return null;
                using (var s = File.OpenRead(p))
                {
                    var ser = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(InstallState));
                    var st = (InstallState)ser.ReadObject(s);
                    if (st.Entries == null) st.Entries = new List<PatchedEntry>();
                    return st;
                }
            }
            catch
            {
                return null;
            }
        }

        public void Save()
        {
            Directory.CreateDirectory(InstallDir);
            string tmp = PathFor(InstallDir) + ".tmp";
            using (var s = File.Create(tmp))
            {
                var ser = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(InstallState));
                ser.WriteObject(s, this);
            }
            if (File.Exists(PathFor(InstallDir))) File.Delete(PathFor(InstallDir));
            File.Move(tmp, PathFor(InstallDir));
        }
    }

    public sealed class SetupOptions
    {
        /// <summary>kur | guncelle | onar | kaldir</summary>
        public string Action = "kur";
        public string InstallDir;
        /// <summary>LOCALAPPDATA yerine kullanılacak kök (test için); null ise gerçek LOCALAPPDATA.</summary>
        public string DiscordBase;
        public bool NoRegistry;
        public List<string> Keys = new List<string>();
        public bool DeleteSettings;
        public string SettingsRoot;
        public string Version = "";
    }

    public sealed class Prog
    {
        public double Percent;
        public string Title;
        public string Detail;
    }

    public sealed class SetupResult
    {
        public bool Ok = true;
        public List<string> Lines = new List<string>();
        public List<string> Warnings = new List<string>();
        public int PatchedCount;
        public bool SelfDeleteScheduled;
    }

    public sealed class SetupException : Exception
    {
        public bool NeedsAdmin;
        public string Detail;

        public SetupException(string message, string detail = null, bool needsAdmin = false) : base(message)
        {
            Detail = detail;
            NeedsAdmin = needsAdmin;
        }
    }
}
