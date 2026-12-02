using UnityEngine;

namespace MiniBarHeroes
{
    public struct DamageResult
    {
        public float Amount;
        public bool  Crit;
        public bool  Dodged;
    }

    /// <summary>
    /// Perhitungan kerusakan sesuai bagian 3.1.2.2 A dokumen skripsi:
    ///   - Serangan kritikal = 2 x Attack total + persentase Critical Damage.
    ///   - Damage_diterima  = Attack x 100 / (100 + Armor), minimum 1.
    ///   - Dodge (dari sepatu dan Batu Magis Segoro) membatalkan serangan.
    /// </summary>
    public static class DamageMath
    {
        public static DamageResult Compute(float rawAttack, StatBlock attacker, StatBlock defender, bool canCrit)
        {
            DamageResult r = new DamageResult();

            if (defender.Dodge > 0f && Random.value * 100f < defender.Dodge)
            {
                r.Dodged = true;
                r.Amount = 0f;
                return r;
            }

            float outgoing = rawAttack;
            if (canCrit && attacker.CritChance > 0f && Random.value * 100f < attacker.CritChance)
            {
                r.Crit = true;
                outgoing = rawAttack * (GameConfig.CritBaseMultiplier + attacker.CritDamage / 100f);
            }

            r.Amount = GameConfig.MitigatedDamage(outgoing, defender.Armor);
            return r;
        }

        /// <summary>
        /// Atribut musuh reguler. Seluruh tingkat kesulitan mulai dari 100 HP
        /// dan 30 Serangan pada tahap 1-1, lalu naik dengan pertambahan tetap
        /// tiap tahap: HP 10, 15, atau 20 dan Serangan 5, 10, atau 15 menurut
        /// tingkat kesulitan. Tahapnya dihitung berlanjut sampai 3-9.
        /// </summary>
        public static StatBlock EnemyStats(int dungeon, int stage, Difficulty diff)
        {
            int index = GameConfig.RegularStageIndex(dungeon, stage);
            int d     = Mathf.Clamp((int)diff, 0, 2);

            StatBlock sb = new StatBlock
            {
                MaxHp       = GameConfig.EnemyBaseHp     + GameConfig.EnemyHpGrowth[d]  * index,
                Attack      = GameConfig.EnemyBaseAttack + GameConfig.EnemyAtkGrowth[d] * index,
                AttackSpeed = GameConfig.EnemyBaseAtkSpd,   // tidak berubah antar-stage
                MoveSpeed   = GameConfig.EnemyBaseMoveSpd,  // tidak berubah antar-stage
                Armor       = 0f,
                CritChance  = 0f,
                CritDamage  = 0f,
                CooldownRed = 0f,
                Dodge       = 0f
            };
            sb.Clamp();
            return sb;
        }

        /// <summary>
        /// Atribut bos pada babak dan tingkat kesulitan tertentu (tahap ke-10).
        /// HP dan Serangannya dibaca langsung dari tabel, tidak lagi dihitung
        /// dari pengali tingkat kesulitan.
        /// </summary>
        /// <summary>
        /// Atribut Mr Rius, bos rahasia easter egg GameDev (2026-12-02): Nyawa dan
        /// Serangan bos Babak 3 tingkat Sulit dikali GameConfig.MrRiusPengaliNyawa
        /// dan GameConfig.MrRiusPengaliSerangan (keduanya 2x).
        /// </summary>
        public static StatBlock MrRiusStats()
        {
            StatBlock sb = BossStats(GameConfig.DungeonCount, GameConfig.BossStageIndex, Difficulty.Hard);
            sb.MaxHp  *= GameConfig.MrRiusPengaliNyawa;
            sb.Attack *= GameConfig.MrRiusPengaliSerangan;
            return sb;
        }

        public static StatBlock BossStats(int dungeon, int stage, Difficulty diff)
        {
            int d = Mathf.Clamp((int)diff, 0, 2);
            int b = Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount) - 1;

            StatBlock sb = new StatBlock
            {
                MaxHp       = GameConfig.BossHp[d, b],
                Attack      = GameConfig.BossAttack[d, b],
                AttackSpeed = GameConfig.BossBaseAtkSpd,
                MoveSpeed   = GameConfig.BossBaseMoveSpd,
                Armor       = GameConfig.BossBaseArmor,   // bos tidak memitigasi damage
                CritChance  = 0f,
                CritDamage  = 0f,
                CooldownRed = 0f,
                Dodge       = 0f
            };
            sb.Clamp();
            sb.MoveSpeed = 0f;   // bos diam di tempat
            return sb;
        }

        /// <summary>
        /// Damage skill Ledakan bernilai tetap 500 pada seluruh tingkat
        /// kesulitan, lalu tetap dikurangi Pertahanan pahlawan.
        /// </summary>
        public static float BossLedakanDamage(int dungeon, int stage, Difficulty diff)
        {
            return GameConfig.BossLedakanDamage;
        }
    }
}
