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
        const string FileName = "minibarheroes_save.json";

        public static string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, FileName); }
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
                    it.classBound = it.Slot == EquipSlot.Senjata;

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
            p.settings.displayScale = GameConfig.ClampDisplayScale(p.settings.displayScale);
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
