using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Kumpulan atribut akhir sebuah pahlawan setelah Level, peningkatan Gold,
    /// perlengkapan, dan permata dijumlahkan.
    /// </summary>
    public struct StatBlock
    {
        public float MaxHp;
        public float Armor;
        public float Attack;
        public float AttackSpeed;
        public float CritChance;
        public float CritDamage;
        public float CooldownRed;   // persen pengurangan cooldown
        public float MoveSpeed;
        public float Dodge;         // persen peluang menghindar

        public void Add(StatType t, float v)
        {
            switch (t)
            {
                case StatType.MaxHp:       MaxHp       += v; break;
                case StatType.Armor:       Armor       += v; break;
                case StatType.BonusAttack: Attack      += v; break;
                case StatType.AttackSpeed: AttackSpeed += v; break;
                case StatType.CritChance:  CritChance  += v; break;
                case StatType.CritDamage:  CritDamage  += v; break;
                case StatType.CooldownRed: CooldownRed += v; break;
                case StatType.MoveSpeed:   MoveSpeed   += v; break;
                case StatType.Dodge:       Dodge       += v; break;
            }
        }

        public float Get(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHp:       return MaxHp;
                case StatType.Armor:       return Armor;
                case StatType.BonusAttack: return Attack;
                case StatType.AttackSpeed: return AttackSpeed;
                case StatType.CritChance:  return CritChance;
                case StatType.CritDamage:  return CritDamage;
                case StatType.CooldownRed: return CooldownRed;
                case StatType.MoveSpeed:   return MoveSpeed;
                default:                   return Dodge;
            }
        }

        /// <summary>Membatasi nilai agar tetap masuk akal (mis. CDR tidak melebihi 80%).</summary>
        public void Clamp()
        {
            MaxHp       = Mathf.Max(1f, MaxHp);
            Armor       = Mathf.Max(0f, Armor);
            Attack      = Mathf.Max(1f, Attack);
            AttackSpeed = Mathf.Max(0.5f, AttackSpeed);
            CritChance  = Mathf.Clamp(CritChance, 0f, 100f);
            CritDamage  = Mathf.Max(0f, CritDamage);
            CooldownRed = Mathf.Clamp(CooldownRed, 0f, 80f);
            MoveSpeed   = Mathf.Max(1f, MoveSpeed);
            Dodge       = Mathf.Clamp(Dodge, 0f, 75f);
        }

        /// <summary>Selang serangan efektif dalam detik.</summary>
        public float AttackInterval { get { return GameConfig.AttackInterval(AttackSpeed); } }

        /// <summary>Cooldown keahlian setelah dikurangi Cooldown Reduction.</summary>
        public float EffectiveCooldown(float baseCd)
        {
            return Mathf.Max(0.5f, baseCd * (1f - CooldownRed / 100f));
        }

        /// <summary>Kecepatan gerak dalam world unit per detik.</summary>
        public float WorldSpeed { get { return MoveSpeed * GameConfig.MoveSpeedToUnits; } }
    }
}
