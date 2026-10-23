using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Sistem jatuhan (Peti Harta) dan operasi Cube.
    /// Mengacu pada Tabel 3.11 (peluang isi peti) dan Tabel 3.13 (operasi Cube).
    /// </summary>
    public static class LootSystem
    {
        // ============================================================
        //  Peti Harta
        // ============================================================

        /// <summary>Peluang musuh menjatuhkan Peti Harta (35% reguler, 100% bos).</summary>
        public static ItemInstance RollChestDrop(bool isBoss)
        {
            float chance = isBoss ? GameConfig.ChestDropChanceBoss : GameConfig.ChestDropChanceRegular;
            if (Random.value > chance) return null;
            return ItemInstance.NewChest(isBoss ? ChestType.Bos : ChestType.Biasa);
        }

        /// <summary>Mengundi tingkat kelangkaan menurut jenis peti (Tabel 3.11).</summary>
        public static Rarity RollRarity(ChestType type)
        {
            float[] w = type == ChestType.Bos ? GameConfig.ChestRarityBos : GameConfig.ChestRarityBiasa;
            float roll = Random.value;
            float acc = 0f;
            for (int i = 0; i < w.Length; i++)
            {
                acc += w[i];
                if (roll <= acc) return (Rarity)i;
            }
            return Rarity.Umum;
        }

        /// <summary>Mengundi jenis isi peti: 0 perlengkapan, 1 permata, 2 Batu Segel.</summary>
        static int RollContent()
        {
            float[] w = GameConfig.ChestContentWeights;
            float roll = Random.value;
            float acc = 0f;
            for (int i = 0; i < w.Length; i++)
            {
                acc += w[i];
                if (roll <= acc) return i;
            }
            return 0;
        }

        /// <summary>
        /// Membuka Peti Harta. Isi peti adalah salah satu dari perlengkapan,
        /// permata, atau Batu Segel menurut GameConfig.ChestContentWeights
        /// (45%, 45%, dan 10%).
        /// </summary>
        public static ItemInstance OpenChest(ChestType type, int currentDungeon)
        {
            Rarity r = RollRarity(type);
            int pick = RollContent();

            if (pick == 0)
            {
                // Perlengkapan: slot acak; senjata dan pelindung kepala terikat kelas.
                EquipSlot slot = (EquipSlot)Random.Range(0, 5);
                HeroClass k    = (HeroClass)Random.Range(0, GameConfig.HeroCount);
                return ItemInstance.NewEquipment(slot, k, r);
            }
            if (pick == 1)
            {
                GemType g = (GemType)Random.Range(0, 6);
                return ItemInstance.NewGem(g, r);
            }

            // Batu Segel untuk dungeon yang sedang dimainkan.
            int d = Mathf.Clamp(currentDungeon - 1, 0, GameConfig.DungeonCount - 1);
            return ItemInstance.NewSeal((SealStone)d);
        }

        // ============================================================
        //  Cube - Synthesis (Tabel 3.13)
        // ============================================================

        /// <summary>
        /// Apakah 6 item terpilih memenuhi syarat Synthesis.
        ///
        /// Syaratnya hanya dua: seluruh bahan bertingkat rarity sama, dan
        /// seluruhnya berjenis sama (semua equipment, atau semua gem). Slot
        /// equipment boleh dicampur bebas, misalnya 5 senjata dan 1 baju,
        /// tetapi equipment tidak dapat digabung bersama gem.
        /// </summary>
        public static bool CanSynthesize(List<ItemInstance> picks, out string reason)
        {
            reason = "";
            if (picks == null || picks.Count != GameConfig.SynthesisInputCount)
            {
                reason = "Pilih tepat " + GameConfig.SynthesisInputCount + " barang bertingkat kelangkaan sama.";
                return false;
            }

            ItemInstance first = picks[0];
            if (first.Kind != ItemKind.Equipment && first.Kind != ItemKind.Gem)
            {
                reason = "Hanya perlengkapan dan Batu Magis yang dapat disintesis.";
                return false;
            }
            if (first.Tier == Rarity.Legenda)
            {
                reason = "Tingkat Legenda sudah maksimum.";
                return false;
            }

            for (int i = 1; i < picks.Count; i++)
            {
                if (picks[i].rarity != first.rarity)
                {
                    reason = "Seluruh bahan harus bertingkat kelangkaan sama.";
                    return false;
                }
                if (picks[i].kind != first.kind)
                {
                    reason = "Perlengkapan tidak dapat digabung bersama Batu Magis.";
                    return false;
                }
            }
            return true;
        }

        public static int SynthesisCost(Rarity sourceTier)
        {
            return GameConfig.SynthesisCost[Mathf.Clamp((int)sourceTier, 0, 4)];
        }

        /// <summary>
        /// Peluang keberhasilan Synthesis menurut tingkat rarity bahan:
        /// Umum 90%, Langka 80%, Unik 70%, Mistis 60%.
        /// </summary>
        public static float SynthesisChance(Rarity sourceTier)
        {
            return GameConfig.SynthesisChanceByTier[Mathf.Clamp((int)sourceTier, 0, 4)];
        }

        /// <summary>
        /// Menggabungkan 6 bahan menjadi 1 item acak satu tingkat rarity lebih
        /// tinggi. Untuk equipment, slot dan kelas hasilnya diundang ulang
        /// secara acak. Bahan selalu dikonsumsi, baik berhasil maupun gagal.
        /// </summary>
        public static ItemInstance Synthesize(List<ItemInstance> picks, out bool success)
        {
            ItemInstance src = picks[0];
            success = Random.value <= SynthesisChance(src.Tier);
            if (!success) return null;

            Rarity next = (Rarity)Mathf.Min((int)src.Tier + 1, (int)Rarity.Legenda);

            if (src.Kind == ItemKind.Gem)
                return ItemInstance.NewGem((GemType)Random.Range(0, 6), next);

            EquipSlot slot = (EquipSlot)Random.Range(0, 5);
            HeroClass k    = (HeroClass)Random.Range(0, GameConfig.HeroCount);
            return ItemInstance.NewEquipment(slot, k, next);
        }

        // ============================================================
        //  Cube - Decoration & Removal
        // ============================================================

        /// <summary>Menyematkan permata ke slot dekorasi perlengkapan.</summary>
        public static bool Decorate(ItemInstance equip, ItemInstance gem, out string message)
        {
            message = "";
            if (equip == null || equip.Kind != ItemKind.Equipment)
            {
                message = "Pilih satu perlengkapan.";
                return false;
            }
            if (gem == null || gem.Kind != ItemKind.Gem)
            {
                message = "Pilih satu Batu Magis.";
                return false;
            }
            for (int i = 0; i < equip.sockets.Length; i++)
            {
                GemSocket s = equip.sockets[i];
                if (s != null && !s.filled)
                {
                    s.filled    = true;
                    s.gemType   = gem.gemType;
                    s.gemRarity = gem.rarity;
                    message = gem.DisplayName() + " disematkan pada " + equip.DisplayName() + ".";
                    return true;
                }
            }
            message = "Seluruh slot dekorasi sudah terisi.";
            return false;
        }

        public static int RemovalCost(Rarity gemTier)
        {
            return GameConfig.RemovalCost[Mathf.Clamp((int)gemTier, 0, 4)];
        }

        /// <summary>Melepas permata dari slot dekorasi; permata yang dilepas hilang.</summary>
        public static bool RemoveGem(ItemInstance equip, int socketIndex, out string message)
        {
            message = "";
            if (equip == null || equip.Kind != ItemKind.Equipment) { message = "Pilih satu perlengkapan."; return false; }
            if (socketIndex < 0 || socketIndex >= equip.sockets.Length) { message = "Slot tidak sah."; return false; }

            GemSocket s = equip.sockets[socketIndex];
            if (s == null || !s.filled) { message = "Slot dekorasi kosong."; return false; }

            message = GameDatabase.GemNames[s.gemType] + " dilepas dan hilang.";
            s.filled = false;
            return true;
        }
    }
}
