using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Satu butir atribut yang diberikan sebuah item.</summary>
    public struct StatMod
    {
        public StatType Type;
        public float    Value;

        public StatMod(StatType type, float value) { Type = type; Value = value; }
    }

    /// <summary>Definisi statis satu pahlawan (Tabel 3.5).</summary>
    public class HeroDef
    {
        public HeroClass Klass;
        public string    Name;
        public string    ClassName;
        public string    WeaponName;
        public string    HeadgearName;
        public float     Hp, Armor, Attack, AtkSpeed, CritChance, CritDamage, MoveSpeed;
        public float     Range;
        public Color     Tint;
        public string    Description;
    }

    /// <summary>Definisi statis satu keahlian (Tabel 3.7).</summary>
    public class SkillDef
    {
        public string    Id;
        public string    Name;
        public string    Effect;
        public float     Cooldown;
        public HeroClass Owner;
    }

    /// <summary>
    /// Basis data statis Mini Bar Heroes: pahlawan, keahlian, perlengkapan,
    /// dan permata. Seluruh angka mengacu pada Tabel 3.5, 3.7, 3.16, 3.17, dan 3.19.
    /// </summary>
    public static class GameDatabase
    {
        // ============================================================
        //  Pahlawan (Tabel 3.5)
        // ============================================================
        public static readonly HeroDef[] Heroes =
        {
            new HeroDef
            {
                Klass = HeroClass.Tanker,
                Name = "Kapitan Jonker", ClassName = "Petarung",
                WeaponName = "Parang Kelewang dan Perisai", HeadgearName = "Batok",
                Hp = 100f, Armor = 30f, Attack = 20f, AtkSpeed = 5f,
                CritChance = 5f, CritDamage = 5f, MoveSpeed = 10f,
                Range = GameConfig.RangeTanker,
                Tint = new Color(0.85f, 0.30f, 0.25f),
                Description = "Bersenjata parang dan perisai, berdiri paling depan. Nyawa dan Pertahanannya " +
                              "paling tinggi, tetapi serangannya paling lambat."
            },
            new HeroDef
            {
                Klass = HeroClass.Thrower,
                Name = "Sultan Agung", ClassName = "Pelempar",
                WeaponName = "Kanjeng Kyai Pleret", HeadgearName = "Batok",
                Hp = 50f, Armor = 10f, Attack = 20f, AtkSpeed = 10f,
                CritChance = 5f, CritDamage = 5f, MoveSpeed = 10f,
                Range = GameConfig.RangeThrower,
                Tint = new Color(0.86f, 0.66f, 0.26f),
                Description = "Melempar tombak dari jauh dengan serangan paling cepat, tetapi Nyawa dan " +
                              "Pertahanannya paling rendah. Cocok di barisan belakang."
            },
            new HeroDef
            {
                Klass = HeroClass.Warrior,
                Name = "Sultan Ageng", ClassName = "Pejuang",
                WeaponName = "Golok Ciomas", HeadgearName = "Batok",
                Hp = 50f, Armor = 10f, Attack = 20f, AtkSpeed = 5f,
                CritChance = 10f, CritDamage = 10f, MoveSpeed = 10f,
                Range = GameConfig.RangeWarrior,
                Tint = new Color(0.40f, 0.55f, 0.88f),
                Description = "Bersenjata Golok Ciomas dengan peluang dan kekuatan kritis paling tinggi. " +
                              "Pertahanannya tipis, cocok di barisan tengah."
            }
        };

        public static HeroDef Hero(HeroClass k) { return Heroes[(int)k]; }

        // ============================================================
        //  Keahlian pahlawan (Tabel 3.7)
        // ============================================================
        public static readonly SkillDef[] Skills =
        {
            new SkillDef { Id = "thrower_boost",  Owner = HeroClass.Thrower, Name = "Peningkatan Super",
                           Effect = "Kecepatan Serang jadi 2 kali lipat selama 5 detik", Cooldown = 10f },
            new SkillDef { Id = "thrower_pierce", Owner = HeroClass.Thrower, Name = "Tombak Tajam",
                           Effect = "Tombak menembus dan mengenai semua musuh dalam satu garis lurus", Cooldown = 15f },
            new SkillDef { Id = "warrior_charge", Owner = HeroClass.Warrior, Name = "Pantang Mundur",
                           Effect = "Menerjang barisan musuh dengan kekuatan 2 kali lipat Serangan", Cooldown = 20f },
            new SkillDef { Id = "warrior_combo",  Owner = HeroClass.Warrior, Name = "Serangan Beruntun",
                           Effect = "Menyerang 10 kali beruntun dengan Kecepatan Serang 2 kali lipat", Cooldown = 25f },
            new SkillDef { Id = "tanker_guard",   Owner = HeroClass.Tanker,  Name = "Peningkatan Hebat",
                           Effect = "Pertahanan jadi 2 kali lipat selama 5 detik", Cooldown = 10f },
            new SkillDef { Id = "tanker_barrage", Owner = HeroClass.Tanker,  Name = "Serangan Bertubi-tubi",
                           Effect = "Menyerang 8 kali beruntun dengan Kecepatan Serang 2 kali lipat", Cooldown = 15f }
        };

        public static List<SkillDef> SkillsOf(HeroClass k)
        {
            List<SkillDef> list = new List<SkillDef>();
            for (int i = 0; i < Skills.Length; i++)
                if (Skills[i].Owner == k) list.Add(Skills[i]);
            return list;
        }

        // Parameter numerik keahlian.
        public const float ThrowerBoostDuration   = 5f;   // durasi Peningkatan Super
        public const float ThrowerBoostMultiplier = 2f;
        public const int   PierceMaxTargets       = 99;   // menembus seluruh musuh dalam satu garis
        public const float WarriorChargeMult      = 2f;
        public const int   ComboHitCount          = 10;   // Serangan Beruntun
        public const float ComboSpeedMultiplier   = 2f;
        public const float TankerGuardDuration    = 5f;   // durasi Peningkatan Hebat
        public const float TankerGuardMultiplier  = 2f;
        public const int   BarrageHitCount        = 8;    // Serangan Bertubi-tubi

        // ============================================================
        //  Perlengkapan (Tabel 3.7 & 3.8)
        // ============================================================

        /// <summary>Nama slot perlengkapan sesuai kelas pahlawan.</summary>
        public static string EquipName(EquipSlot slot, HeroClass k)
        {
            switch (slot)
            {
                case EquipSlot.Senjata:         return Hero(k).WeaponName;
                // Selain senjata bersifat universal, sehingga namanya tidak
                // lagi dibedakan menurut kelas pahlawan.
                case EquipSlot.PelindungKepala: return "Batok";
                case EquipSlot.Baju:            return "Goni";
                case EquipSlot.SarungTangan:    return "Sarung Tangan";
                default:                        return "Tarumpah";
            }
        }

        public static readonly string[] RarityNames = { "Umum", "Langka", "Unik", "Mistis", "Legenda" };

        public static readonly Color[] RarityColors =
        {
            // Mengikuti warna latar ubin aset tingkat 1 sampai 5.
            new Color(0.78f, 0.78f, 0.78f),   // Umum    - abu
            new Color(0.45f, 0.84f, 0.32f),   // Langka  - hijau
            new Color(0.36f, 0.62f, 1.00f),   // Unik    - biru
            new Color(0.80f, 0.45f, 1.00f),   // Mistis  - ungu
            new Color(1.00f, 0.56f, 0.22f)    // Legenda - jingga
        };

        // Tabel 3.17 - nilai stat perlengkapan per tingkat kelangkaan.
        // Indeks array = Rarity (Umum .. Legenda).
        static readonly float[] TombakAtkSpd   = {  2f,  4f,  7f, 11f, 16f };
        static readonly float[] TombakCritDmg  = { 10f, 20f, 35f, 55f, 80f };

        static readonly float[] GolokAtk       = {  5f, 10f, 18f, 28f, 40f };
        static readonly float[] GolokCritDmg   = { 10f, 20f, 35f, 55f, 80f };

        static readonly float[] ParangArmor    = { 10f, 20f, 30f, 40f, 50f };
        static readonly float[] ParangCritDmg  = { 10f, 20f, 35f, 55f, 80f };

        static readonly float[] HelmHp        = { 20f, 40f, 70f,110f,160f };
        static readonly float[] HelmArmor     = {  5f, 10f, 18f, 28f, 40f };

        static readonly float[] BajuHp        = { 30f, 60f,100f,150f,220f };
        static readonly float[] BajuArmor     = {  8f, 16f, 26f, 40f, 60f };

        static readonly float[] GloveCritDmg  = {  8f, 16f, 26f, 40f, 58f };
        static readonly float[] GloveAtkSpd   = {  1f,  3f,  5f,  8f, 12f };
        static readonly float[] GloveCdr      = {  3f,  6f, 10f, 15f, 22f };

        static readonly float[] BootMoveSpd   = {  3f,  6f, 10f, 15f, 22f };
        static readonly float[] BootDodge     = {  2f,  4f,  7f, 11f, 16f };

        /// <summary>
        /// Daftar atribut sebuah perlengkapan menurut slot, kelas pemakai,
        /// dan tingkat kelangkaan (Tabel 3.8).
        /// </summary>
        public static List<StatMod> EquipStats(EquipSlot slot, HeroClass k, Rarity r)
        {
            int i = (int)r;
            List<StatMod> mods = new List<StatMod>(3);
            switch (slot)
            {
                case EquipSlot.Senjata:
                    if (k == HeroClass.Thrower)
                    {
                        // Kanjeng Kyai Pleret milik Sultan Agung
                        mods.Add(new StatMod(StatType.AttackSpeed, TombakAtkSpd[i]));
                        mods.Add(new StatMod(StatType.CritDamage,  TombakCritDmg[i]));
                    }
                    else if (k == HeroClass.Warrior)
                    {
                        // Golok Ciomas milik Sultan Ageng
                        mods.Add(new StatMod(StatType.BonusAttack, GolokAtk[i]));
                        mods.Add(new StatMod(StatType.CritDamage,  GolokCritDmg[i]));
                    }
                    else
                    {
                        // Parang Kelewang dan Perisai milik Kapitan Jonker
                        mods.Add(new StatMod(StatType.Armor,      ParangArmor[i]));
                        mods.Add(new StatMod(StatType.CritDamage, ParangCritDmg[i]));
                    }
                    break;

                case EquipSlot.PelindungKepala:
                    mods.Add(new StatMod(StatType.MaxHp, HelmHp[i]));
                    mods.Add(new StatMod(StatType.Armor, HelmArmor[i]));
                    break;

                case EquipSlot.Baju:
                    mods.Add(new StatMod(StatType.MaxHp, BajuHp[i]));
                    mods.Add(new StatMod(StatType.Armor, BajuArmor[i]));
                    break;

                case EquipSlot.SarungTangan:
                    mods.Add(new StatMod(StatType.CritDamage,  GloveCritDmg[i]));
                    mods.Add(new StatMod(StatType.AttackSpeed, GloveAtkSpd[i]));
                    mods.Add(new StatMod(StatType.CooldownRed, GloveCdr[i]));
                    break;

                default: // Sepatu
                    mods.Add(new StatMod(StatType.MoveSpeed, BootMoveSpd[i]));
                    mods.Add(new StatMod(StatType.Dodge,     BootDodge[i]));
                    break;
            }
            return mods;
        }

        // ============================================================
        //  Permata (Tabel 3.9)
        // ============================================================
        public static readonly string[] GemNames  = { "Delima", "Selong", "Zamrud", "Nilam", "Kalimaya", "Segoro" };
        public static readonly string[] GemColorNames = { "Merah", "Jingga", "Hijau", "Biru", "Ungu", "Cokelat" };

        public static readonly Color[] GemColors =
        {
            new Color(0.90f, 0.20f, 0.25f),  // Delima   - merah
            new Color(0.95f, 0.62f, 0.30f),  // Selong   - jingga
            new Color(0.40f, 0.85f, 0.55f),  // Zamrud   - hijau
            new Color(0.25f, 0.50f, 0.98f),  // Nilam    - biru
            new Color(0.68f, 0.44f, 0.86f),  // Kalimaya - ungu
            new Color(0.74f, 0.50f, 0.32f)   // Segoro   - cokelat
        };

        static readonly float[] DelimaVal   = {  3f,  6f, 11f, 17f, 25f };  // +Bonus Attack
        static readonly float[] SelongVal   = {  1f,  2f,  4f,  6f,  9f };  // +Attack Speed
        static readonly float[] ZamrudVal   = {  2f,  4f,  6f,  9f, 13f };  // -Cooldown (%)
        static readonly float[] NilamVal    = {  2f,  4f,  7f, 11f, 16f };  // +Move Speed
        static readonly float[] KalimayaVal = {  6f, 12f, 20f, 32f, 48f };  // +Crit Damage (%)
        static readonly float[] SegoroVal   = {  1f,  2f, 3.5f, 5.5f, 8f }; // +Dodge (%)

        public static StatType GemStat(GemType g)
        {
            switch (g)
            {
                case GemType.Delima:   return StatType.BonusAttack;
                case GemType.Selong:   return StatType.AttackSpeed;
                case GemType.Zamrud:   return StatType.CooldownRed;
                case GemType.Nilam:    return StatType.MoveSpeed;
                case GemType.Kalimaya: return StatType.CritDamage;
                default:               return StatType.Dodge;
            }
        }

        public static float GemValue(GemType g, Rarity r)
        {
            int i = (int)r;
            switch (g)
            {
                case GemType.Delima:   return DelimaVal[i];
                case GemType.Selong:   return SelongVal[i];
                case GemType.Zamrud:   return ZamrudVal[i];
                case GemType.Nilam:    return NilamVal[i];
                case GemType.Kalimaya: return KalimayaVal[i];
                default:               return SegoroVal[i];
            }
        }

        public static string GemEffectText(GemType g)
        {
            switch (g)
            {
                case GemType.Delima:   return "+Bonus Serangan";
                case GemType.Selong:   return "+Kecepatan Serang";
                case GemType.Zamrud:   return "-Waktu Tunggu Kemampuan";
                case GemType.Nilam:    return "+Kecepatan Gerak";
                case GemType.Kalimaya: return "+Kekuatan Kritis";
                default:               return "+Peluang Menghindar";
            }
        }

        // ============================================================
        //  Batu Segel (Tabel 3.10)
        // ============================================================
        public static readonly string[] SealNames =
        {
            "Batu Segel Fajar", "Batu Segel Senja", "Batu Segel Purnama", "Batu Segel GameDev"
        };

        /// <summary>
        /// Penjelasan Batu Segel GameDev yang tampil saat batunya diklik di Tas
        /// (permintaan pemilik game, 2026-12-02). Hanya bisa dibaca setelah
        /// Mr Rius dikalahkan; sebelum itu batunya tampil seperti Batu Segel biasa.
        /// </summary>
        public const string GameDevSealStory =
            "Selamat, Mr Rius sudah kamu kalahkan! Batu Segel GameDev kini menjadi " +
            "Penghargaan GameDev UNTAR, kenang-kenangan dari GameDev UNTAR karena kamu " +
            "berhasil menuntaskan easter egg game Mini Bar Heroes.\n\n" +
            "Penghargaan ini permanen: tidak bisa dijual dan tidak akan hilang.";

        /// <summary>Keterangan singkat Penghargaan GameDev UNTAR (setelah Mr Rius dikalahkan).</summary>
        public const string GameDevSealInfo =
            "Kenang-kenangan dari GameDev UNTAR karena berhasil mengalahkan Mr Rius.\n" +
            "Barang permanen: tidak bisa dijual dan tidak hilang.";

        /// <summary>
        /// Uji alfa (2026-12-06): nama Batu Segel GameDev setelah Mr Rius dikalahkan,
        /// sebagai award kenang-kenangan dari GameDev UNTAR (permintaan pemilik game).
        /// </summary>
        public const string NamaPenghargaan = "Penghargaan GameDev UNTAR";

        /// <summary>
        /// Uji alfa (2026-12-06): keterangan Batu Segel GameDev sebelum Mr Rius
        /// dikalahkan. Pemilik game meminta pemain langsung tahu bahwa batu ini
        /// easter egg dan tidak dapat dijual.
        /// </summary>
        public const string GameDevSealInfoAwal =
            "Easter egg dari game Mini Bar Heroes.\n" +
            "Membuka Portal Rahasia.\n" +
            "Tidak dapat dijual.";

        public static string SealDescription(SealStone s)
        {
            // Sebelum Mr Rius kalah, keterangannya sama seperti Batu Segel lain.
            if (s == SealStone.GameDev)
                return "Membuka Portal Rahasia.\nSetara kelangkaan Mistis.";

            int d = (int)s;
            return "Membuka tahap bos " + (d + 1) + "-10 (" + GameConfig.BossNames[d] + ").\n" +
                   "Setara kelangkaan Mistis.";
        }

        // ============================================================
        //  Label atribut
        // ============================================================
        public static string StatLabel(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHp:       return "Nyawa Maksimal";
                case StatType.Armor:       return "Pertahanan";
                case StatType.BonusAttack: return "Bonus Serangan";
                case StatType.AttackSpeed: return "Kecepatan Serang";
                case StatType.CritChance:  return "Peluang Kritis";
                case StatType.CritDamage:  return "Kekuatan Kritis";
                case StatType.CooldownRed: return "Pengurang Waktu Tunggu";
                case StatType.MoveSpeed:   return "Kecepatan Gerak";
                default:                   return "Peluang Menghindar";
            }
        }

        public static bool IsPercentStat(StatType t)
        {
            return t == StatType.CritChance || t == StatType.CritDamage ||
                   t == StatType.CooldownRed || t == StatType.Dodge;
        }

        public static string FormatStat(StatType t, float v)
        {
            string sign = t == StatType.CooldownRed ? "-" : "+";
            string num  = IsPercentStat(t) ? UIKit.FormatDecimal(v) + "%" : UIKit.FormatDecimal(v);
            return sign + num + " " + StatLabel(t);
        }
    }
}
