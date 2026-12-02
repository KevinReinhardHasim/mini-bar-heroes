using System;
using System.IO;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Opsi "Launch at Desktop Startup" pada layar Settings.
    ///
    /// Implementasi memakai pintasan .url di dalam folder Startup pengguna
    /// (Start Menu &gt; Programs &gt; Startup). Cara ini tidak menyentuh registry
    /// sistem, hanya menulis satu berkas di folder milik pengguna, dan dapat
    /// dibatalkan kapan saja dari layar Settings.
    /// </summary>
    public static class StartupRegistry
    {
#if MBH_ALFA
        // Build uji alfa memakai pintasan sendiri agar tidak menimpa pintasan build biasa.
        const string ShortcutName = "Mini Bar Heroes Uji Alfa.url";
#else
        const string ShortcutName = "Mini Bar Heroes.url";
#endif

        static string ShortcutPath
        {
            get
            {
                string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                return string.IsNullOrEmpty(startup) ? null : Path.Combine(startup, ShortcutName);
            }
        }

        public static bool IsEnabled()
        {
            string path = ShortcutPath;
            return !string.IsNullOrEmpty(path) && File.Exists(path);
        }

        /// <summary>
        /// Berkas .exe permainan. Unity menaruh data permainan di folder
        /// "NamaGame_Data" di samping "NamaGame.exe".
        /// </summary>
        static string ExePath()
        {
            string data = Application.dataPath;
            if (!string.IsNullOrEmpty(data) && data.EndsWith("_Data"))
                return Path.GetFullPath(data.Substring(0, data.Length - "_Data".Length) + ".exe");

            string[] args = Environment.GetCommandLineArgs();
            return args.Length > 0 ? Path.GetFullPath(args[0]) : null;
        }

        /// <summary>
        /// Dipanggil saat permainan dibuka: bila opsinya menyala, pintasan
        /// ditulis ulang supaya selalu menunjuk .exe yang sedang berjalan,
        /// walau folder build sudah dipindah atau diganti.
        /// </summary>
        public static void RefreshIfEnabled(bool enabled)
        {
#if !UNITY_EDITOR
            if (!enabled) return;
            string message;
            if (!SetLaunchAtStartup(true, out message))
                Debug.LogWarning("[MBH] Pintasan startup gagal diperbarui: " + message);
#endif
        }

        /// <summary>Mengaktifkan atau menonaktifkan peluncuran otomatis.</summary>
        public static bool SetLaunchAtStartup(bool enable, out string message)
        {
#if UNITY_EDITOR
            message = enable
                ? "Opsi tersimpan. Peluncuran otomatis hanya berlaku pada hasil build, bukan di Editor."
                : "Opsi dimatikan.";
            return true;
#else
            message = "";
            if (Application.platform != RuntimePlatform.WindowsPlayer)
            {
                message = "Peluncuran otomatis hanya tersedia pada Windows.";
                return false;
            }

            string path = ShortcutPath;
            if (string.IsNullOrEmpty(path))
            {
                message = "Folder Startup tidak ditemukan.";
                return false;
            }

            try
            {
                if (enable)
                {
                    string exe = ExePath();
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                    {
                        message = "Berkas game tidak ditemukan.";
                        return false;
                    }

                    string url = "file:///" + exe.Replace("\\", "/");
                    string content = "[InternetShortcut]\r\nURL=" + url + "\r\nIconIndex=0\r\nIconFile="
                                   + exe + "\r\n";
                    File.WriteAllText(path, content);
                    message = "Mini Bar Heroes akan dijalankan saat Windows menyala.";
                }
                else
                {
                    if (File.Exists(path)) File.Delete(path);
                    message = "Game tidak lagi berjalan otomatis saat Windows menyala.";
                }
                return true;
            }
            catch (Exception e)
            {
                message = "Gagal mengubah pengaturan: " + e.Message;
                return false;
            }
#endif
        }
    }
}
