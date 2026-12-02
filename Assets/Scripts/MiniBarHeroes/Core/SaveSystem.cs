using System;
using System.IO;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Hasil perhitungan Offline Reward saat permainan dibuka kembali.</summary>
    public struct OfflineReward
    {
        public bool  HasReward;
        public float Seconds;
        public long  Gold;
        public long  Exp;
    }

    /// <summary>
    /// Penyimpanan permanen profil pemain (JSON) serta perhitungan Offline
    /// Reward untuk sistem passive-progression (bagian 3.1.2 dokumen skripsi).
    /// </summary>
    public static class SaveSystem
    {
#if MBH_ALFA
        /// <summary>
        /// Build uji alfa menyimpan kemajuannya di berkas sendiri, sehingga
        /// bermain di build uji alfa tidak pernah mengubah kemajuan build biasa.
        /// </summary>
        public const string MainFileName = "minibarheroes_alfa.json";
#else
        public const string MainFileName = "minibarheroes_save.json";
#endif

        /// <summary>Berkas simpanan build biasa dan Unity Editor.</summary>
        public const string ReleaseFileName = "minibarheroes_save.json";

        /// <summary>
        /// Berkas simpanan yang sedang dipakai. [Penguji] Mode Uji menggantinya
        /// dengan berkas simpanan uji sehingga simpanan utama tidak tersentuh.
        /// </summary>
        public static string FileName = MainFileName;

        public static string SavePath
        {
            get { return PathOf(FileName); }
        }

        public static string PathOf(string fileName)
        {
            return Path.Combine(Application.persistentDataPath, fileName);
        }

        public static void Save(PlayerProfile profile)
        {
            if (profile == null) return;
            try
            {
                profile.lastPlayedUtc = DateTime.UtcNow.ToString("o");
                string json = JsonUtility.ToJson(profile, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Gagal menyimpan: " + e.Message);
            }
        }

        public static PlayerProfile Load()
        {
            CopyReleaseSaveOnce();
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    PlayerProfile p = JsonUtility.FromJson<PlayerProfile>(json);
                    if (p != null)
                    {
                        Repair(p);
                        return p;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Gagal memuat simpanan: " + e.Message);
            }
            return PlayerProfile.CreateNew();
        }

        /// <summary>
        /// Build uji alfa yang baru pertama kali dibuka memulai kemajuannya dari
        /// salinan simpanan build biasa; sesudah itu keduanya berjalan sendiri.
        /// </summary>
        static void CopyReleaseSaveOnce()
        {
#if MBH_ALFA
            if (FileName != MainFileName) return;
            try
            {
                string own     = PathOf(MainFileName);
                string release = PathOf(ReleaseFileName);
                if (!File.Exists(own) && File.Exists(release)) File.Copy(release, own);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Gagal menyalin simpanan build biasa: " + e.Message);
            }
#endif
        }

        public static void DeleteSave()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] Gagal menghapus: " + e.Message); }
        }

        /// <summary>Melengkapi field yang hilang bila format simpanan berubah.</summary>
        static void Repair(PlayerProfile p)
        {
            if (p.heroes == null || p.heroes.Length != GameConfig.HeroCount)
                p.heroes = new HeroSave[GameConfig.HeroCount];

            for (int i = 0; i < GameConfig.HeroCount; i++)
            {
                if (p.heroes[i] == null) p.heroes[i] = new HeroSave { heroClass = i };
                if (p.heroes[i].equipped == null || p.heroes[i].equipped.Length != 5)
                    p.heroes[i].equipped = new int[5];
            }

            if (p.inventory == null) p.inventory = new System.Collections.Generic.List<ItemInstance>();
            for (int i = 0; i < p.inventory.Count; i++)
            {
                ItemInstance it = p.inventory[i];
                if (it.Kind == ItemKind.Equipment)
                {
                    // Hanya senjata yang terikat kelas; simpanan lama dirapikan.
                    // Perlengkapan universal di simpanan lama masih membawa
                    // kelas acak, yang membuat barang sama tidak mau menumpuk.
                    it.classBound = it.Slot == EquipSlot.Senjata;
                    if (!it.classBound) it.heroClass = 0;

                    if (it.sockets == null || it.sockets.Length != GameConfig.GemSlotsPerEquip)
                        it.sockets = new GemSocket[GameConfig.GemSlotsPerEquip];
                    for (int s = 0; s < it.sockets.Length; s++)
                        if (it.sockets[s] == null) it.sockets[s] = new GemSocket();
                }
                else if (it.sockets == null)
                {
                    it.sockets = new GemSocket[0];
                }

                // Simpanan lama tidak punya jumlah tumpukan.
                it.count = Mathf.Clamp(it.count < 1 ? 1 : it.count, 1, GameConfig.StackMax);
            }

            if (p.formation == null || p.formation.Length != GameConfig.HeroCount)
                p.formation = new int[] { 0, 1, 2 };

            if (p.cleared == null || p.cleared.Length != 3 * GameConfig.TotalStages)
                p.cleared = new bool[3 * GameConfig.TotalStages];

            // Simpanan lama menyimpan tiap barang pada petaknya sendiri;
            // barang yang sama persis dirapikan menjadi tumpukan.
            p.RestackAll();

            if (p.settings == null) p.settings = new GameSettings();

            // Ensiklopedia dan easter egg GameDev (2026-12-02): simpanan lama
            // belum punya catatan koleksi Batu Magis, jadi diisi dari batu yang
            // sedang dimiliki; status Batu Segel GameDev dan tema ikut dirapikan.
            if (p.gemDitemukan == null || p.gemDitemukan.Length != PlayerProfile.TotalJenisGem)
            {
                bool[] lama = p.gemDitemukan;
                p.gemDitemukan = new bool[PlayerProfile.TotalJenisGem];
                if (lama != null)
                    for (int i = 0; i < Mathf.Min(lama.Length, p.gemDitemukan.Length); i++)
                        p.gemDitemukan[i] = lama[i];
            }
            p.CatatSemuaGem();
            p.RapikanRahasia();
            p.settings.displayScale = GameConfig.ClampDisplayScale(p.settings.displayScale);
            p.settings.ketebalanArena = GameConfig.RapikanKetebalan(p.settings.ketebalanArena);
            if (p.settings.windowPosScale >= 0)
                p.settings.windowPosScale = GameConfig.ClampDisplayScale(p.settings.windowPosScale);
            if (p.nextUid < 1) p.nextUid = 1;
            p.currentDungeon = Mathf.Clamp(p.currentDungeon, 1, GameConfig.DungeonCount);
            p.currentStage   = Mathf.Clamp(p.currentStage, 1, GameConfig.StagesPerDungeon);
            p.RefreshDifficultyUnlock();
        }

        // ============================================================
        //  Offline Reward
        // ============================================================

        /// <summary>
        /// Menghitung Gold dan Experience yang terkumpul selama aplikasi ditutup.
        /// Sesuai dokumen, hadiah offline dibatasi pada Gold dan EXP dasar saja
        /// (tanpa jatuhan perlengkapan) dan dibatasi maksimal 8 jam.
        /// </summary>
        public static OfflineReward ComputeOfflineReward(PlayerProfile p)
        {
            OfflineReward r = new OfflineReward();
            if (p == null || string.IsNullOrEmpty(p.lastPlayedUtc)) return r;

            DateTime last;
            if (!DateTime.TryParse(p.lastPlayedUtc, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out last))
                return r;

            double seconds = (DateTime.UtcNow - last.ToUniversalTime()).TotalSeconds;
            if (seconds < GameConfig.OfflineMinSeconds) return r;   // di bawah satu menit tidak dihitung

            float capSeconds = GameConfig.OfflineCapHours * 3600f;
            seconds = Math.Min(seconds, capSeconds);

            // R = Rmaks x (t / 8 jam), berhenti bertambah setelah 8 jam.
            float ratio = Mathf.Clamp01((float)seconds / capSeconds);

            r.HasReward = true;
            r.Seconds   = (float)seconds;
            r.Gold      = (long)Mathf.Floor(GameConfig.OfflineMaxGold * ratio);
            r.Exp       = (long)Mathf.Floor(GameConfig.OfflineMaxExp  * ratio);
            return r;
        }

        public static string FormatDuration(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int h = total / 3600;
            int m = (total % 3600) / 60;
            if (h > 0) return h + " jam " + m + " menit";
            return m + " menit";
        }
    }
}
