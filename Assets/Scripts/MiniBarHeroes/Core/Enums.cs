namespace MiniBarHeroes
{
    /// <summary>
    /// Kelas pahlawan (Tabel 3.5 dokumen skripsi). Angkanya sengaja sama
    /// dengan susunan lama, sehingga Tingkat dan perlengkapan di simpanan
    /// lama berpindah ke pahlawan yang statusnya sama.
    /// </summary>
    public enum HeroClass
    {
        Tanker  = 0,   // Kapitan Jonker   (dulu Kapten Patimura)
        Thrower = 1,   // Sultan Agung     (dulu Larasati)
        Warrior = 2    // Sultan Ageng     (dulu Pangeran Diponegoro)
    }

    /// <summary>Tingkat kelangkaan item (5 tingkat, Tabel 3.8 / 3.9).</summary>
    public enum Rarity
    {
        Umum    = 0,
        Langka  = 1,
        Unik    = 2,
        Mistis  = 3,
        Legenda = 4
    }

    /// <summary>Lima slot perlengkapan per pahlawan (bagian 3.1.2.3 A).</summary>
    public enum EquipSlot
    {
        Senjata        = 0,  // Kanjeng Kyai Pleret / Golok Ciomas / Parang Kelewang (beda tiap kelas)
        PelindungKepala= 1,  // Batok
        Baju           = 2,
        SarungTangan   = 3,
        Sepatu         = 4
    }

    /// <summary>
    /// Enam jenis Batu Magis (Tabel 3.9). Namanya mengikuti aset tim visual;
    /// nilai angkanya tetap sama dengan nama lama (Topaz, Safir, Ametis,
    /// Oniks) sehingga data simpanan lama terbaca utuh.
    /// </summary>
    public enum GemType
    {
        Delima   = 0,  // Merah   : +Bonus Attack
        Selong   = 1,  // Jingga  : +Attack Speed
        Zamrud   = 2,  // Hijau   : -Cooldown
        Nilam    = 3,  // Biru    : +Movement Speed
        Kalimaya = 4,  // Ungu    : +Critical Damage
        Segoro   = 5   // Cokelat : +Dodge
    }

    /// <summary>Jenis objek yang bisa disimpan di Inventory.</summary>
    public enum ItemKind
    {
        Equipment = 0,
        Gem       = 1,
        BatuSegel = 2,
        PetiHarta = 3
    }

    /// <summary>Batu Segel, satu untuk tiap dungeon (Tabel 3.10).</summary>
    public enum SealStone
    {
        Fajar   = 0,  // membuka stage bos 1-10
        Senja   = 1,  // membuka stage bos 2-10
        Purnama = 2,  // membuka stage bos 3-10
        GameDev = 3   // easter egg (2026-12-02): membuka Portal Rahasia Mr Rius, barang permanen
    }

    /// <summary>Jenis Peti Harta (Tabel 3.11).</summary>
    public enum ChestType
    {
        Biasa = 0,
        Bos   = 1
    }

    /// <summary>Tingkat kesulitan kampanye (Tabel 3.12).</summary>
    public enum Difficulty
    {
        Easy   = 0,
        Medium = 1,
        Hard   = 2
    }

    /// <summary>Kelas perilaku musuh reguler (Tabel 3.4).</summary>
    public enum EnemyClass
    {
        Melee  = 0,
        Ranged = 1
    }

    /// <summary>Jenis atribut yang dapat diberikan perlengkapan maupun permata.</summary>
    public enum StatType
    {
        MaxHp        = 0,
        Armor        = 1,
        BonusAttack  = 2,
        AttackSpeed  = 3,
        CritChance   = 4,
        CritDamage   = 5,
        CooldownRed  = 6,
        MoveSpeed    = 7,
        Dodge        = 8
    }

    /// <summary>Layar antarmuka (bagian 3.1.6 Rancangan Tampilan).</summary>

    /// <summary>Lambang kecil untuk tombol menu dan tab antarmuka.</summary>
    public enum UiIcon
    {
        Pahlawan,
        Status,
        Portal,
        Kubus,
        Pengaturan,
        Tutup,
        Inventaris,
        Formasi,
        Semua,
        Senjata,
        Pelindung,
        Permata,
        Kunci,
        Tingkat,
        UrutJenis,
        UrutBaru,
        Mudah,
        Sedang,
        Sulit,
        Umum,
        Grafik,
        Suara,
        Lainnya,
        PanahKiri,
        PanahKanan,
        Buku            // Ensiklopedia (2026-12-02)
    }

    public enum ScreenId
    {
        Gameplay  = 0,
        Portal    = 1,
        Formation = 2,
        Loadout   = 3,
        Cube      = 4,
        Inventory = 5,
        Settings  = 6,
        About     = 7,
        Pause     = 8,
        Death     = 9,
        Status    = 10,
        Offline   = 11,  // Hadiah Saat Ditinggal (Gambar 3.7)
        Penguji   = 12,  // [Penguji] Panel Penguji untuk uji alfa
        Panduan   = 13,  // Panduan singkat di awal permainan (2026-11-06)
        Ensiklopedia  = 14,  // Koleksi Batu Magis, kisah pahlawan, babak, dan tokoh (2026-12-02)
        DiBalikDesain = 15,  // Cerita di balik desain game, dari Pengaturan (2026-12-02)
        Rahasia       = 16   // Jendela easter egg GameDev: temuan batu dan kemenangan Mr Rius (2026-12-02)
    }

    /// <summary>State FSM pahlawan (Gambar 3.4).</summary>
    public enum HeroState { Idle, TargetAcquired, Attack, Skill, Dead }

    /// <summary>State FSM musuh reguler (Gambar 3.7).</summary>
    public enum EnemyState { Spawn, Advance, Attack, Dead }

    /// <summary>State FSM bos (Gambar 3.9).</summary>
    public enum BossState { Entrance, Assess, BasicAttack, Ledakan, Dead }
}
