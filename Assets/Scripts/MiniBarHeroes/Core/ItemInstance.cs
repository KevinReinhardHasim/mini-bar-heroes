using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Satu slot dekorasi pada perlengkapan (2 slot per perlengkapan).</summary>
    [Serializable]
    public class GemSocket
    {
        public bool filled;
        public int  gemType;    // GemType
        public int  gemRarity;  // Rarity

        public GemType Type   { get { return (GemType)gemType; } }
        public Rarity  Tier   { get { return (Rarity)gemRarity; } }
    }

    /// <summary>
    /// Satu butir objek dalam permainan: perlengkapan, permata, Batu Segel,
    /// atau Peti Harta (bagian 3.1.2.3 dokumen skripsi).
    /// </summary>
    [Serializable]
    public class ItemInstance
    {
        public int  uid;          // pengenal unik dalam satu simpanan
        public int  order;        // urutan perolehan, dipakai pengurutan "Terbaru"
        public int  kind;         // ItemKind
        public int  rarity;       // Rarity
        public int  slot;         // EquipSlot  (untuk Equipment)
        public int  heroClass;    // HeroClass  (untuk senjata / pelindung kepala)
        public bool classBound;   // true bila hanya bisa dipakai satu kelas
        public int  gemType;      // GemType    (untuk Gem)
        public int  seal;         // SealStone  (untuk Batu Segel)
        public int  chestType;    // ChestType  (untuk Peti Harta)
        public GemSocket[] sockets = new GemSocket[0];

        /// <summary>
        /// Jumlah barang pada tumpukan ini, 1 sampai GameConfig.StackMax.
        /// Simpanan lama tidak punya isian ini, jadi terbaca sebagai 1.
        /// </summary>
        public int count = 1;

        /// <summary>
        /// Uji alfa (2026-12-06): Batu Segel GameDev menjadi Penghargaan GameDev
        /// UNTAR setelah Mr Rius dikalahkan. Diselaraskan oleh
        /// PlayerProfile.RapikanRahasia dari status mrRiusKalah.
        /// </summary>
        public bool penghargaan;

        /// <summary>True bila tidak ada permata tersemat sama sekali.</summary>
        public bool NoGems
        {
            get
            {
                if (sockets == null) return true;
                for (int i = 0; i < sockets.Length; i++)
                    if (sockets[i] != null && sockets[i].filled) return false;
                return true;
            }
        }

        /// <summary>
        /// Apakah dua barang benar-benar sama sehingga boleh menumpuk.
        /// Perlengkapan yang sudah dipasangi permata tidak pernah sama, sebab
        /// isinya berbeda meski jenis dan kelangkaannya sama. Kelas pahlawan
        /// hanya dibandingkan untuk senjata; Batok, Goni, Sarung Tangan, dan
        /// Tarumpah sama persis untuk ketiga pahlawan.
        /// </summary>
        public bool SameAs(ItemInstance o)
        {
            // Peti Harta selalu satuan, sebab dibuka satu per satu.
            if (Kind == ItemKind.PetiHarta || (o != null && o.Kind == ItemKind.PetiHarta))
                return false;

            return o != null
                && kind == o.kind && rarity == o.rarity && slot == o.slot
                && classBound == o.classBound && (!classBound || heroClass == o.heroClass)
                && gemType == o.gemType && seal == o.seal && chestType == o.chestType
                && NoGems && o.NoGems;
        }

        /// <summary>Salinan barang ini berjumlah satu, tanpa uid.</summary>
        public ItemInstance CloneOne()
        {
            ItemInstance c = new ItemInstance
            {
                order = order, kind = kind, rarity = rarity, slot = slot,
                heroClass = heroClass, classBound = classBound, gemType = gemType,
                seal = seal, chestType = chestType, count = 1
            };
            c.sockets = new GemSocket[sockets != null ? sockets.Length : 0];
            for (int i = 0; i < c.sockets.Length; i++) c.sockets[i] = new GemSocket();
            return c;
        }

        public ItemKind  Kind      { get { return (ItemKind)kind; } }
        public Rarity    Tier      { get { return (Rarity)rarity; } }
        public EquipSlot Slot      { get { return (EquipSlot)slot; } }
        public HeroClass Klass     { get { return (HeroClass)heroClass; } }
        public GemType   Gem       { get { return (GemType)gemType; } }
        public SealStone Seal      { get { return (SealStone)seal; } }
        public ChestType Chest     { get { return (ChestType)chestType; } }

        /// <summary>
        /// Barang permanen: Batu Segel GameDev (2026-12-02). Tidak bisa dijual,
        /// tidak hilang saat dipakai, dan tetap masuk walau Tas sedang penuh.
        /// </summary>
        public bool Permanen
        {
            get { return Kind == ItemKind.BatuSegel && Seal == SealStone.GameDev; }
        }

        /// <summary>Batu Segel GameDev yang sudah menjadi Penghargaan GameDev UNTAR.</summary>
        public bool Penghargaan
        {
            get { return Permanen && penghargaan; }
        }

        // ============================================================
        //  Pabrik
        // ============================================================
        /// <summary>
        /// Hanya senjata yang terikat kelas pahlawan. Pelindung kepala, baju,
        /// sarung tangan, dan sepatu bersifat universal sehingga dapat dipakai
        /// pahlawan mana pun.
        /// </summary>
        public static ItemInstance NewEquipment(EquipSlot slot, HeroClass k, Rarity r)
        {
            bool bound = slot == EquipSlot.Senjata;
            ItemInstance it = new ItemInstance
            {
                kind = (int)ItemKind.Equipment,
                rarity = (int)r,
                slot = (int)slot,
                // Perlengkapan universal tidak menyimpan kelas pahlawan, supaya
                // barang yang tampak sama juga tersimpan sama dan menumpuk.
                heroClass = bound ? (int)k : 0,
                classBound = bound,
                sockets = new GemSocket[GameConfig.GemSlotsPerEquip]
            };
            // Setiap perlengkapan memiliki 2 slot dekorasi, apa pun tingkatnya.
            for (int i = 0; i < it.sockets.Length; i++) it.sockets[i] = new GemSocket();
            return it;
        }

        public static ItemInstance NewGem(GemType g, Rarity r)
        {
            return new ItemInstance
            {
                kind = (int)ItemKind.Gem,
                rarity = (int)r,
                gemType = (int)g,
                sockets = new GemSocket[0]
            };
        }

        public static ItemInstance NewSeal(SealStone s)
        {
            // Batu Segel diperlakukan setara tingkat rarity Mistis, termasuk Batu
            // Segel GameDev yang tampil seperti Batu Segel biasa.
            return new ItemInstance
            {
                kind = (int)ItemKind.BatuSegel,
                rarity = (int)Rarity.Mistis,
                seal = (int)s,
                sockets = new GemSocket[0]
            };
        }

        public static ItemInstance NewChest(ChestType c)
        {
            return new ItemInstance
            {
                kind = (int)ItemKind.PetiHarta,
                rarity = (int)Rarity.Umum,
                chestType = (int)c,
                sockets = new GemSocket[0]
            };
        }

        // ============================================================
        //  Tampilan
        // ============================================================
        public string DisplayName()
        {
            switch (Kind)
            {
                case ItemKind.Equipment:
                    return GameDatabase.RarityNames[rarity] + " " + GameDatabase.EquipName(Slot, Klass);
                case ItemKind.Gem:
                    return GameDatabase.RarityNames[rarity] + " " + GameDatabase.GemNames[gemType];
                case ItemKind.BatuSegel:
                    return Penghargaan ? GameDatabase.NamaPenghargaan : GameDatabase.SealNames[seal];
                default:
                    return Chest == ChestType.Bos ? "Peti Harta Bos" : "Peti Harta Biasa";
            }
        }

        public Color TierColor()
        {
            return GameDatabase.RarityColors[Mathf.Clamp(rarity, 0, 4)];
        }

        public string ShortTag()
        {
            switch (Kind)
            {
                case ItemKind.Equipment:
                    switch (Slot)
                    {
                        case EquipSlot.Senjata:         return "SNJ";
                        case EquipSlot.PelindungKepala: return "KPL";
                        case EquipSlot.Baju:            return "BJU";
                        case EquipSlot.SarungTangan:    return "STG";
                        default:                        return "SPT";
                    }
                case ItemKind.Gem:       return "PERMATA";
                case ItemKind.BatuSegel: return "SGL";
                default:                 return "PTI";
            }
        }

        /// <summary>Atribut dasar item (belum termasuk permata yang tersemat).</summary>
        public List<StatMod> BaseStats()
        {
            if (Kind == ItemKind.Equipment)
                return GameDatabase.EquipStats(Slot, Klass, Tier);
            if (Kind == ItemKind.Gem)
            {
                List<StatMod> l = new List<StatMod>(1);
                l.Add(new StatMod(GameDatabase.GemStat(Gem), GameDatabase.GemValue(Gem, Tier)));
                return l;
            }
            return new List<StatMod>();
        }

        /// <summary>Atribut total item termasuk seluruh permata pada slot dekorasi.</summary>
        public List<StatMod> TotalStats()
        {
            List<StatMod> mods = BaseStats();
            for (int i = 0; i < sockets.Length; i++)
            {
                GemSocket s = sockets[i];
                if (s != null && s.filled)
                    mods.Add(new StatMod(GameDatabase.GemStat(s.Type),
                                         GameDatabase.GemValue(s.Type, s.Tier)));
            }
            return mods;
        }

        public int FilledSockets()
        {
            int n = 0;
            for (int i = 0; i < sockets.Length; i++)
                if (sockets[i] != null && sockets[i].filled) n++;
            return n;
        }

        public bool HasFreeSocket()
        {
            for (int i = 0; i < sockets.Length; i++)
                if (sockets[i] != null && !sockets[i].filled) return true;
            return false;
        }

        /// <summary>Harga jual melalui operasi Alchemy pada Cube.</summary>
        public int SellValue()
        {
            if (Kind == ItemKind.PetiHarta || Permanen) return 0;
            return GameConfig.SellPrice[Mathf.Clamp(rarity, 0, 4)];
        }

        /// <summary>Apakah item ini dapat dipasang pada pahlawan tertentu.</summary>
        public bool UsableBy(HeroClass k)
        {
            if (Kind != ItemKind.Equipment) return false;
            return !classBound || Klass == k;
        }

        /// <summary>
        /// Uraian lengkap untuk kotak info. Nama barang tidak diulang di sini
        /// karena sudah tampil sebagai judul kotak info.
        /// </summary>
        /// <param name="infoRahasia">
        /// True setelah Mr Rius dikalahkan: batunya sudah menjadi Penghargaan
        /// GameDev UNTAR. Uji alfa (2026-12-06): sebelum itu keterangannya sudah
        /// menyebut easter egg dan bahwa batu tidak dapat dijual.
        /// </param>
        public string Tooltip(bool infoRahasia = false)
        {
            if (Permanen && (infoRahasia || penghargaan))
                return GameDatabase.GameDevSealInfo + "\nKlik untuk membaca penjelasannya.";
            if (Permanen)
                return GameDatabase.GameDevSealInfoAwal;

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (Kind == ItemKind.Equipment && classBound)
                sb.Append("Khusus ").Append(GameDatabase.Hero(Klass).ClassName).Append("\n");

            List<StatMod> mods = BaseStats();
            for (int i = 0; i < mods.Count; i++)
                sb.Append(GameDatabase.FormatStat(mods[i].Type, mods[i].Value)).Append("\n");

            if (Kind == ItemKind.Equipment)
            {
                sb.Append("Tempat Batu Magis: ").Append(FilledSockets()).Append("/")
                  .Append(sockets.Length).Append("\n");
                for (int i = 0; i < sockets.Length; i++)
                {
                    GemSocket s = sockets[i];
                    if (s != null && s.filled)
                        sb.Append("  * ").Append(GameDatabase.RarityNames[s.gemRarity]).Append(" ")
                          .Append(GameDatabase.GemNames[s.gemType]).Append(" (")
                          .Append(GameDatabase.FormatStat(GameDatabase.GemStat(s.Type),
                                   GameDatabase.GemValue(s.Type, s.Tier))).Append(")\n");
                }
            }

            if (Kind == ItemKind.BatuSegel)
                sb.Append(GameDatabase.SealDescription(Seal)).Append("\n");

            if (Kind == ItemKind.PetiHarta)
                sb.Append("Buka untuk mendapat perlengkapan, Batu Magis, atau Batu Segel.\n");
            else if (Permanen)
                sb.Length = Mathf.Max(0, sb.Length - 1);   // tanpa harga jual, sebab tidak bisa dijual
            else
                sb.Append("Harga jual: ").Append(UIKit.FormatNumber(SellValue())).Append(" Emas");

            return sb.ToString();
        }
    }
}
