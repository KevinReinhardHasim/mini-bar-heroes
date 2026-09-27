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

    /// <summary>Definisi statis satu pahlawan (Tabel 3.1).</summary>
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

    /// <summary>Definisi statis satu keahlian (Tabel 3.3).</summary>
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
    /// dan permata. Seluruh angka mengacu pada Tabel 3.1, 3.3, 3.7, 3.8, dan 3.9.
    /// </summary>
    public static class GameDatabase
    {
        // ============================================================
        //  Pahlawan (Tabel 3.1)
        // ============================================================
        public static readonly HeroDef[] Heroes =
        {
            new HeroDef
            {
                Klass = HeroClass.Warrior,
                Name = "Kapten Patimura", ClassName = "Kesatria",
                WeaponName = "Pedang", HeadgearName = "Helm",
                Hp = 100f, Armor = 30f, Attack = 20f, AtkSpeed = 5f,
                CritChance = 5f, CritDamage = 5f, MoveSpeed = 10f,
                Range = GameConfig.RangeWarrior,
                Tint = new Color(0.85f, 0.30f, 0.25f),
                Description = "Garda depan bertipe melee dengan HP dan Pertahanan tertinggi, " +
                              "tetapi kecepatan serang paling rendah. Berperan sebagai tank."
            },
            new HeroDef
            {
                Klass = HeroClass.Archer,
                Name = "Larasati", ClassName = "Pemanah",
                WeaponName = "Panah", HeadgearName = "Ikat Kepala",
                Hp = 50f, Armor = 10f, Attack = 20f, AtkSpeed = 10f,
                CritChance = 5f, CritDamage = 5f, MoveSpeed = 10f,
                Range = GameConfig.RangeArcher,
                Tint = new Color(0.35f, 0.75f, 0.40f),
                Description = "Karakter lincah dengan serangan proyektil jarak jauh dan " +
                              "kecepatan serang tertinggi, namun HP serta pertahanan terendah."
            },
            new HeroDef
            {
                Klass = HeroClass.Sorcerer,
                Name = "Pangeran Diponegoro", ClassName = "Penyihir",
                WeaponName = "Tongkat Sihir", HeadgearName = "Topi",
                Hp = 50f, Armor = 10f, Attack = 20f, AtkSpeed = 5f,
                CritChance = 10f, CritDamage = 10f, MoveSpeed = 10f,
                Range = GameConfig.RangeSorcerer,
                Tint = new Color(0.55f, 0.45f, 0.90f),
                Description = "Penyerang sihir jarak jauh dengan peluang dan daya kritikal " +
                              "tertinggi. Kedua keahliannya memberi kerusakan kelipatan Serangan."
            }
        };

        public static HeroDef Hero(HeroClass k) { return Heroes[(int)k]; }

        // ============================================================
        //  Keahlian pahlawan (Tabel 3.3)
        // ============================================================
        public static readonly SkillDef[] Skills =
        {
            new SkillDef { Id = "archer_boost",  Owner = HeroClass.Archer,  Name = "Peningkatan Super",
                           Effect = "Menggandakan Kecepatan Serang total (x2) selama 5 detik", Cooldown = 10f },
            new SkillDef { Id = "archer_pierce", Owner = HeroClass.Archer,  Name = "Panah Tajam",
                           Effect = "Panah menembus dan mengenai seluruh musuh dalam satu garis lurus", Cooldown = 15f },
            new SkillDef { Id = "warrior_charge",Owner = HeroClass.Warrior, Name = "Pantang Mundur",
                           Effect = "Menerjang barisan musuh dan memberi kerusakan x2 Serangan total", Cooldown = 20f },
            new SkillDef { Id = "warrior_combo", Owner = HeroClass.Warrior, Name = "Serangan Beruntun",
                           Effect = "Menyerang 10 kali cepat dengan Kecepatan Serang total x2", Cooldown = 25f },
            new SkillDef { Id = "sorc_fire",     Owner = HeroClass.Sorcerer,Name = "Bola Api",
                           Effect = "Menembakkan bola api dengan kerusakan 10x Serangan total", Cooldown = 10f },
            new SkillDef { Id = "sorc_ice",      Owner = HeroClass.Sorcerer,Name = "Bola Es",
                           Effect = "Menembakkan bola es dengan kerusakan 12x Serangan total", Cooldown = 10f }
        };

        public static List<SkillDef> SkillsOf(HeroClass k)
        {
            List<SkillDef> list = new List<SkillDef>();
            for (int i = 0; i < Skills.Length; i++)
                if (Skills[i].Owner == k) list.Add(Skills[i]);
            return list;
        }

        // Parameter numerik keahlian.
        public const float ArcherBoostDuration   = 5f;    // durasi Peningkatan Super
        public const float ArcherBoostMultiplier = 2f;
        public const int   PierceMaxTargets      = 99;   // menembus seluruh musuh dalam satu garis
        public const float WarriorChargeMult     = 2f;
        public const int   ComboHitCount         = 10;
        public const float ComboSpeedMultiplier  = 2f;
        public const float FireballMultiplier    = 10f;
        public const float IceballMultiplier     = 12f;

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
                case EquipSlot.PelindungKepala: return "Pelindung Kepala";
                case EquipSlot.Baju:            return "Baju";
                case EquipSlot.SarungTangan:    return "Sarung Tangan";
                default:                        return "Sepatu";
            }
        }

        public static readonly string[] RarityNames = { "Umum", "Langka", "Unik", "Mistis", "Legenda" };

        public static readonly Color[] RarityColors =
        {
            new Color(0.78f, 0.78f, 0.78f),   // Umum    - abu
            new Color(0.35f, 0.72f, 1.00f),   // Langka  - biru
            new Color(0.55f, 0.90f, 0.45f),   // Unik    - hijau
            new Color(0.80f, 0.45f, 1.00f),   // Mistis  - ungu
            new Color(1.00f, 0.72f, 0.22f)    // Legenda - emas
        };

        // Tabel 3.8 - nilai stat perlengkapan per tingkat kelangkaan.
        // Indeks array = Rarity (Umum .. Legenda).
        static readonly float[] PanahAtkSpd   = {  2f,  4f,  7f, 11f, 16f };
        static readonly float[] PanahCritDmg  = { 10f, 20f, 35f, 55f, 80f };

        static readonly float[] PedangAtk     = {  5f, 10f, 18f, 28f, 40f };
        static readonly float[] PedangCritDmg = { 10f, 20f, 35f, 55f, 80f };

        static readonly float[] TongkatCdr    = {  5f, 10f, 16f, 22f, 30f };
        static readonly float[] TongkatCritDmg= { 10f, 20f, 35f, 55f, 80f };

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
                    if (k == HeroClass.Archer)
                    {
                        mods.Add(new StatMod(StatType.AttackSpeed, PanahAtkSpd[i]));
                        mods.Add(new StatMod(StatType.CritDamage,  PanahCritDmg[i]));
                    }
                    else if (k == HeroClass.Warrior)
                    {
                        mods.Add(new StatMod(StatType.BonusAttack, PedangAtk[i]));
                        mods.Add(new StatMod(StatType.CritDamage,  PedangCritDmg[i]));
                    }
                    else
                    {
                        mods.Add(new StatMod(StatType.CooldownRed, TongkatCdr[i]));
                        mods.Add(new StatMod(StatType.CritDamage,  TongkatCritDmg[i]));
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
        public static readonly string[] GemNames  = { "Delima", "Topaz", "Zamrud", "Safir", "Ametis", "Oniks" };
        public static readonly string[] GemColorNames = { "Merah", "Kuning", "Hijau", "Biru", "Ungu", "Hitam" };

        public static readonly Color[] GemColors =
        {
            new Color(0.90f, 0.20f, 0.25f),  // Delima - merah
            new Color(0.98f, 0.84f, 0.25f),  // Topaz  - kuning
            new Color(0.30f, 0.85f, 0.45f),  // Zamrud - hijau
            new Color(0.30f, 0.55f, 0.95f),  // Safir  - biru
            new Color(0.70f, 0.35f, 0.95f),  // Ametis - ungu
            new Color(0.25f, 0.25f, 0.30f)   // Oniks  - hitam
        };

        static readonly float[] DelimaVal = {  3f,  6f, 11f, 17f, 25f };  // +Bonus Attack
        static readonly float[] TopazVal  = {  1f,  2f,  4f,  6f,  9f };  // +Attack Speed
        static readonly float[] ZamrudVal = {  2f,  4f,  6f,  9f, 13f };  // -Cooldown (%)
        static readonly float[] SafirVal  = {  2f,  4f,  7f, 11f, 16f };  // +Move Speed
        static readonly float[] AmetisVal = {  6f, 12f, 20f, 32f, 48f };  // +Crit Damage (%)
        static readonly float[] OniksVal  = {  1f,  2f, 3.5f, 5.5f, 8f }; // +Dodge (%)

        public static StatType GemStat(GemType g)
        {
            switch (g)
            {
                case GemType.Delima: return StatType.BonusAttack;
                case GemType.Topaz:  return StatType.AttackSpeed;
                case GemType.Zamrud: return StatType.CooldownRed;
                case GemType.Safir:  return StatType.MoveSpeed;
                case GemType.Ametis: return StatType.CritDamage;
                default:             return StatType.Dodge;
            }
        }

        public static float GemValue(GemType g, Rarity r)
        {
            int i = (int)r;
            switch (g)
            {
                case GemType.Delima: return DelimaVal[i];
                case GemType.Topaz:  return TopazVal[i];
                case GemType.Zamrud: return ZamrudVal[i];
                case GemType.Safir:  return SafirVal[i];
                case GemType.Ametis: return AmetisVal[i];
                default:             return OniksVal[i];
            }
        }

        public static string GemEffectText(GemType g)
        {
            switch (g)
            {
                case GemType.Delima: return "+Bonus Serangan";
                case GemType.Topaz:  return "+Kecepatan Serang";
                case GemType.Zamrud: return "-Jeda Kemampuan";
                case GemType.Safir:  return "+Kecepatan Gerak";
                case GemType.Ametis: return "+Kerusakan Kritis";
                default:             return "+Kelit";
            }
        }

        // ============================================================
        //  Batu Segel (Tabel 3.10)
        // ============================================================
        public static readonly string[] SealNames = { "Batu Segel Fajar", "Batu Segel Senja", "Batu Segel Purnama" };

        public static string SealDescription(SealStone s)
        {
            int d = (int)s;
            return "Membuka tahap bos " + (d + 1) + "-10 (" + GameConfig.BossNames[d] + ").\n" +
                   "Setara tingkat kelangkaan Mistis.";
        }

        // ============================================================
        //  Label atribut
        // ============================================================
        public static string StatLabel(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHp:       return "Nyawa Maks";
                case StatType.Armor:       return "Pertahanan";
                case StatType.BonusAttack: return "Bonus Serangan";
                case StatType.AttackSpeed: return "Kecepatan Serang";
                case StatType.CritChance:  return "Peluang Kritis";
                case StatType.CritDamage:  return "Kerusakan Kritis";
                case StatType.CooldownRed: return "Pengurangan Jeda";
                case StatType.MoveSpeed:   return "Kecepatan Gerak";
                default:                   return "Kelit";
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
            string num  = IsPercentStat(t) ? v.ToString("0.#") + "%" : v.ToString("0.#");
            return sign + num + " " + StatLabel(t);
        }
    }
}
