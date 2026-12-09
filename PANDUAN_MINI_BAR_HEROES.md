# Mini Bar Heroes — Panduan Implementasi

Implementasi Unity dari rancangan pada dokumen
`535230132_Proposal_SKRIPSI_KEVIN_terakhir.docx` (BAB III Perancangan).
Seluruh angka keseimbangan diambil langsung dari tabel di dokumen; setiap
konstanta pada kode mencantumkan nomor tabelnya.

---

## 1. Cara menjalankan

1. Buka project di **Unity 6000.3.20f1**.
2. Buka scene **`Assets/Scenes/MiniBarHeroes.unity`** (sudah menjadi scene
   pertama pada Build Settings).
3. Pada jendela **Game**, pilih resolusi **1220 x 780** (tambahkan lewat `+`
   pada daftar resolusi bila belum ada). Pita arena dirender pada 180 piksel
   paling bawah; sisanya adalah ruang panel menu.
4. Tekan **Play**.

Scene `MiniBarHeroes` sudah berisi seluruh kerangka permainan sebagai objek
sungguhan di Hierarchy: kamera, arena, audio, kanvas, dan setiap jendela menu.
Komponen `MbhScenePreview` menggambarkannya langsung di Editor tanpa menekan
Play, lengkap dengan pahlawan beserta musuh atau bos pratinjau. Saat permainan
dijalankan, objek pratinjau dihapus dan kode memakai kerangka yang tersimpan di
scene.

### Build Windows

`File > Build Settings > Windows` lalu Build. Pada hasil build jendela berukuran
**1220 x 780 piksel** dan otomatis:

- menjadi **borderless dan selalu di atas jendela lain**, ditempatkan di sudut
  kanan bawah tepat di atas taskbar;
- memakai **transparansi per-piksel melalui komposisi DWM**, sehingga bagian
  yang tidak digambar benar-benar tembus pandang, termasuk tepi sprite yang
  setengah transparan;
- **tembus klik (click-through)**: ketika kursor berada di luar pita arena dan
  panel yang sedang terbuka, gaya `WS_EX_TRANSPARENT` dipasang sehingga klik
  diteruskan ke aplikasi di belakangnya. Begitu kursor kembali ke area
  permainan, tombol berfungsi seperti biasa;
- **dapat dipindahkan** dengan menyeret pita arena, dan posisinya disimpan pada
  berkas simpanan. Jendela tidak pernah dipindahkan paksa oleh sistem, hanya
  dijaga tetap di lapisan teratas.

Seluruhnya ada pada `Platform/TaskbarOverlay.cs`.

---

## 2. Ukuran dan tata letak

| Bagian | Nilai |
|---|---|
| Lebar jendela | 1220 px (dua kali lebar Taskbar Heroes, Gambar 2.2) |
| Tinggi pita arena | 180 px |
| Tinggi panel menu | 600 px |
| Tinggi jendela total | 780 px |
| Satu unit permainan | 40 px |
| Tinggi karakter | pahlawan 80 px, musuh 70 px, bos 88 px (batas dokumen 96 px) |

Konsekuensi satuan tersebut sudah sesuai dokumen: Attack Speed 10 menghasilkan
satu serangan setiap 0,5 detik, Movement speed 10 menghasilkan 40 piksel per
detik, dan jangkauan serang dinyatakan dalam unit (Warrior 1, Archer 6,
Sorcerer 9, musuh melee 1, musuh ranged 6, bos 6).

---

## 3. Peta dokumen ke kode

| Bagian dokumen | Berkas |
|---|---|
| 3.1 Rancangan Sistem, overlay dan click-through | `Platform/TaskbarOverlay.cs`, `Core/GameApp.cs` |
| 3.1.2 Gameplay, alur stage | `Core/GameApp.cs`, `Battle/BattleManager.cs` |
| Persamaan 3.1 Offline Reward | `Core/SaveSystem.ComputeOfflineReward` |
| Tabel 3.2 Desain Kontrol (mouse + Esc) | `Platform/InputCompat.cs`, `Core/GameApp.Update` |
| Tabel 3.3 & 3.4 status pahlawan | `Core/GameDatabase.cs`, `Core/PlayerProfile.ComputeStats` |
| Persamaan 3.2 EXP, Persamaan 3.3 damage | `Core/GameConfig.cs` |
| Gambar 3.10 FSM Pahlawan | `Battle/HeroUnit.cs` |
| Tabel 3.5 skill pahlawan | `GameDatabase.Skills`, `HeroUnit.CastSkill` |
| Tabel 3.6 musuh, Gambar 3.15 FSM | `Battle/EnemyUnit.cs` |
| Tabel 3.8 & 3.9 bos, Gambar 3.20 FSM | `Battle/BossUnit.cs` |
| Tabel 3.12 Peti Harta | `Core/LootSystem.cs` |
| Tabel 3.14 & 3.16 equipment dan gem | `Core/GameDatabase.cs` |
| Tabel 3.17 Batu Segel | `Core/GameApp.RequestStage`, `HandleStageCleared` |
| Tabel 3.18–3.20 level dan skala musuh | `Core/GameConfig.cs`, `Battle/DamageMath.cs` |
| Tabel 3.21 & 3.22 desain suara | `Presentation/AudioManager.cs` |
| Tabel 3.23 Cube | `Core/LootSystem.cs`, `UI/CubeScreen.cs` |
| Tabel 3.24 pengurutan Inventory | `UI/InventoryScreen.cs` |
| Gambar 3.43–3.53 rancangan tampilan | `UI/*Screen.cs`, `UI/UIManager.cs` |

---

## 4. Tampilan

Bahasa visual antarmuka memakai tema Dermaga VOC: panel kayu jati berbingkai
kuningan tanpa paku sudut, banner judul merah lilin, kartu berwarna laut dalam,
dan bingkai berwarna sesuai kelangkaan barang. Rinciannya ada pada bagian 16.

Semuanya terpusat pada dua berkas sehingga mudah diganti:

- **`UI/UITheme.cs`** — seluruh warna, ukuran font, dan ukuran baku.
- **`Presentation/UISpriteFactory.cs`** — panel, kartu, slot, banner, tombol,
  bingkai rarity, dan bilah. Semua dibuat sebagai sprite 9-slice.

Bila tim DKV sudah membuat aset antarmuka, letakkan PNG di
`Assets/Resources/Art/ui/` dengan nama kunci berikut dan sprite tersebut
otomatis dipakai tanpa mengubah kode:

```
panel  card  slot  banner  button  button_active  button_off
rarity_0 .. rarity_4   bar_track  bar_fill  hud_strip
```

HUD arena memakai gaya "chip" kecil di sudut seperti Taskbar Heroes, bukan bar
selebar layar, agar ruang bertarung tetap lega. Bilah HP tiap pahlawan
ditampilkan langsung di atas kepalanya.

---

## 5. Aset karakter

Sejak 21 Oktober 2026 seluruh karakter, ikon, dan latar memakai aset "War of Batavia" karya
Kevin Tanudjaja (DKV). Rincian pemasangannya ada pada bagian 26. Berkas di
`Assets/Resources/Art/` dibaca menurut nama kuncinya; bila sebuah berkas tidak ada, permainan
memakai gambar placeholder buatan kode.

```
hero_Tanker  hero_Warrior  hero_Thrower            gambar diam, sekaligus awalan frame
hero_<Kelas>_walk_0..3  hero_<Kelas>_attack_0/1    frame jalan (lihat bagian 33) dan serang
potret_<Kelas>                                     potret untuk tab pahlawan
enemy_Melee_d1  enemy_Ranged_d1 (+ _walk_N, _attack_N)   musuh biasa per babak
boss_1  boss_2 (+ _attack_N, _ultimate_N)          bos per babak
proj_spear  fx_tebasan_Warrior                     tombak Sultan Agung, tebasan Sultan Ageng
skill_<id skill>                                   ikon kemampuan, misalnya skill_tanker_guard
equip_Senjata_<Kelas>_<1-5>  equip_<Slot>_<1-5>    ubin perlengkapan per tingkat
gem_<Batu Magis>_<1-5>  chest_Biasa  chest_Bos     ubin Batu Magis dan Peti Harta
ui_emas  ui_pengalaman  logo_utama  logo_mbh       ikon antarmuka dan logo
bg_<1-3>_langit_kosong  floor_<1-3>                latar dan lantai arena
```

Syarat berkas sprite karakter:

- **Pivot di tengah kaki** (Sprite Editor: Custom, Y 0). Sistem menskalakan gambar diam agar
  tingginya sesuai tinggi karakter, dan frame lain memakai skala yang sama, jadi semua frame satu
  karakter harus diperkecil dengan faktor yang sama.
- Semua frame karakter menghadap **kanan**; musuh dan bos dicerminkan di arena.
- Latar transparan (Alpha Is Transparency aktif).

### Latar belakang arena

| Berkas | Babak |
|---|---|
| `bg_1_langit_kosong.png` + `floor_1.png` | Babak 1 - Benteng Holandia |
| `bg_2_langit_kosong.png` + `floor_2.png` | Babak 2 - Teluk Banten |
| `bg_3_langit_kosong.png` + `floor_3.png` | Babak 3 - Pejongkoran |

Ketentuan aset:

- Panorama 2928 x 352 px, langitnya sudah dihapus (alfa 0) sehingga aplikasi di belakang
  permainan terlihat dan bisa diklik. Garis tanahnya pada 1/8 tinggi gambar dari tepi bawah
  (`GameConfig.BackgroundGroundFraction`).
- Pita lantai setinggi 52 px; tingginya menentukan garis pijak karakter.
- Import settings: Filter Mode **Bilinear**, Generate Mip Maps aktif, Max Size 4096 untuk panorama.
- Panorama diulang berderet **tanpa dicerminkan**; lantai diulang bergantian dicerminkan.

Lapisan prosedural (`sky_*`, `skyline_*`, `floor_*`) tetap dipakai sebagai
cadangan bila tidak ada satu pun berkas `bg_*`.

**Audio** — letakkan berkas di `Assets/Resources/Audio/` dengan nama:
`bgm`, `sword`, `arrow`, `magic`, `skill`, `explosion`, `buff`, `hit`, `shot`,
`coin`, `chest`, `levelup`, `enemydown`, `herodown`, `click`.

---

## 6. Keputusan di luar angka dokumen

Nilai berikut tidak disebutkan angkanya pada dokumen dan seluruhnya terkumpul di
`Core/GameConfig.cs` agar mudah diubah:

| Hal | Nilai | Alasan |
|---|---|---|
| Biaya peningkatan status dengan Gold | 500 Gold, naik x1,12 tiap pembelian; +10 HP / +2 ATK / +3 Armor | Dokumen menyebut modul Upgrade tanpa angka |
| Ritme kemunculan musuh | maksimum 6 musuh di arena, satu musuh baru tiap 1,2 detik, 3 musuh sudah ada saat stage dimulai | Dokumen hanya menetapkan kuota total per stage |
| Kecepatan gulir arena saat Idle | 1,6 unit/detik | Dokumen menyebut pahlawan "tetap berjalan pelan" tanpa angka |
| Isi Peti Harta bagian equipment | slot acak dari kelima slot | Tabel 3.11 menyebut "senjata", sedangkan Tabel 3.13 menyebut Peti Harta sebagai sumber semua slot |
| Skala status musuh per stage | di-reset tiap dungeon | Mengikuti kalimat "naik di dalam satu dungeon"; ubah `UseGlobalStageScaling = true` untuk memakai nomor stage global 1–30 |
| Pertumbuhan Level | hanya HP / Attack / Armor | Mengikuti contoh angka Tabel 3.4; ubah `ScaleSecondaryStats = true` bila seluruh status ingin ikut naik |
| Kegagalan Synthesis | keenam item masukan tetap hilang | Dokumen hanya menyebut peluang berhasil 55% |
| Launch at Desktop Startup | pintasan `.url` pada folder Startup pengguna | Tidak menyentuh registry sistem dan mudah dibatalkan |
| Rarity "Epic" | dipakai nama "Mistis" | Paragraf Equipment menulis "Epic", tetapi seluruh tabel (3.14, 3.15, 3.16) memakai "Mistis" |

---

## 7. Pemeriksaan otomatis

`Assets/Editor/MiniBarHeroesValidator.cs` memeriksa scene, aset, dan 86 angka
permainan terhadap Tabel 3.3, 3.4, 3.6, 3.8, 3.9, 3.12, 3.14, 3.16, 3.18, 3.19,
3.20 serta Persamaan 3.1 dan 3.3. Jalankan dari terminal:

```bash
"C:/Program Files/Unity/Hub/Editor/6000.3.20f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "<folder proyek Mini Bar Heroes>" -executeMethod MiniBarHeroesValidator.Validate -logFile -
```

Keluaran yang diharapkan: `[MBH] SEMUA PEMERIKSAAN LULUS.` dengan exit code 0.

---

## 8. Catatan

- Project memakai **Input System package**, sehingga EventSystem dibuat dengan
  `InputSystemUIInputModule` dan seluruh pembacaan mouse/keyboard melalui
  `Platform/InputCompat.cs`. Memakai `UnityEngine.Input` akan melempar
  `InvalidOperationException` dan mematikan semua tombol.
- Prototipe lama (`Assets/script/*.cs` dan `Assets/Scenes/SampleScene.unity`)
  tidak dihapus dan tidak dipakai scene baru.
- Data simpanan berada di
  `%USERPROFILE%\AppData\LocalLow\Universitas Tarumanagara\Mini Bar Heroes\minibarheroes_save.json`
  dan dapat dihapus dari layar Settings.
- Panorama Dungeon 2 (Era VOC) sudah terpasang. Panorama Dungeon 1 dan 3 masih
  menunggu berkas dari tim DKV; sementara ini keduanya memakai panorama
  Dungeon 2.
- Tangkapan layar hasil terakhir tersimpan di folder `_shots` di samping folder
  project.

---

## 9. Revisi setelah playtest pertama

Perubahan berikut diminta setelah pengujian dan sudah diterapkan. Beberapa di
antaranya **berbeda dari dokumen**, sehingga perlu ikut direvisi di skripsi.

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Synthesis: 6 bahan sejenis (boleh beda slot equipment) naik satu tingkat rarity; peluang 90% / 80% / 70% / 60% menurut tingkat bahan | Ya, Tabel 3.23 menulis 55% rata |
| 2 | Proyektil memakai kotak badan dan uji lintasan antar-frame, tidak pernah menembus sasaran | Perbaikan bug |
| 3 | Jangkauan Archer dan Sorcerer menjadi 9 unit | Ya, Tabel 3.3 menulis 6 unit |
| 4 | Semua panel dapat ditutup: tombol X, tombol TUTUP pada baris navigasi, tombol menu pada arena, dan Esc | - |
| 5 | Status dasar hanya dari kenaikan Level; Gold tidak lagi membeli status. Experience: pembunuh dapat penuh, pahlawan hidup lain setengah, pahlawan gugur tidak dapat | Ya, modul Upgrade pada bagian 1.4 |
| 6 | Pahlawan berjalan menghampiri musuh sesuai Movement Speed, termasuk pada stage bos. Jangkauan bos disamakan dengan musuh jarak jauh (6 unit) | Ya, Tabel 3.8 menulis 8 unit |
| 7 | Urutan kartu Formation dibalik: Posisi 1 di kanan, sesuai arah datangnya musuh | - |
| 8 | Perubahan Window Scale dijalankan bertahap setelah resolusi benar-benar berubah, dan seluruh jendela dibersihkan tiap frame oleh ClearCamera sehingga tidak meninggalkan bekas | Perbaikan bug |
| 9 | Peringatan Inventory penuh muncul di HUD dan sebagai pesan; jatuhan baru dibuang tetapi pertarungan tetap berjalan | - |
| 10 | Kalah pada stage bos mengembalikan pemain ke stage 9. Stage bos tidak pernah dimasuki otomatis; pemain memilihnya sendiri dari Portal | Ya |
| 11 | Batu Segel setara rarity Mistis | Ya, Tabel 3.17 menulis Unik |
| 12 | Label menu ditulis lengkap: HERO, STATUS, PORTAL, CUBE, SETTINGS | - |
| 13 | Satu tombol menu pada arena membuka jendela, dan setiap panel memiliki baris navigasi berisi seluruh menu | - |
| 14 | Tampilan bawaan hanya arena; jendela HERO menggabungkan equipment, Inventory yang dapat digulir, dan Formation dalam satu panel bertab | - |

### Struktur antarmuka baru

- **Arena (bawaan)** - chip stage dan Gold di sudut kiri, tombol `^ MENU` di
  sudut kanan, sisanya bebas untuk pertarungan.
- **HERO** - kolom kiri berisi kartu pahlawan dan lima slot equipment, kolom
  tengah bertab Inventory / Formation, kolom kanan berisi rincian item.
- **STATUS** - status lengkap yang memisahkan nilai dasar dari tambahan item,
  beserta keterangan kedua skill.
- **PORTAL, CUBE, SETTINGS** - seperti sebelumnya, kini dengan baris navigasi.

Seluruh isi panel disusun pada kanvas rancangan tetap 1176 x 484 lalu
diperkecil otomatis bila jendela lebih pendek, sehingga tidak pernah ada
elemen yang terpotong pada ukuran jendela mana pun.

## 10. Revisi setelah playtest kedua

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Pahlawan tidak lagi maju-mundur. Ketiganya tetap pada jangkarnya, arena yang bergulir ke kiri. Barisan hanya berhenti ketika **pahlawan terdepan** sudah dapat menyerang, sehingga pahlawan jarak jauh menembak sambil ikut berjalan seperti Taskbar Heroes | Perbaikan mekanik |
| 2 | Tombol `BUKA n PETI` pada jendela HERO membuka seluruh Peti Harta sekaligus | - |
| 3 | Pahlawan yang gugur disembunyikan seluruhnya (badan, bayangan, dan bilah HP) sampai bangkit kembali | - |
| 4 | Musuh datang bergelombang: paling banyak 3 hidup bersamaan, jeda 3 detik, gelombang pembuka 1 musuh. Selama tidak ada yang bertempur, latar dan lantai bergulir pada 1,6x kecepatan rata-rata pahlawan (minimal 1,2 unit/detik) | - |
| 5 | Setiap skill memiliki kotak ikon 80 x 80 px pada jendela STATUS. Aset tinggal ditaruh di `Assets/Resources/Art/skill_<id>.png` | - |
| 6 | Rincian equipment terpasang tidak lagi tertutup slot dekorasi: baris hanya memuat nama dan rarity, rincian penuh muncul sebagai tooltip saat di-hover | Perbaikan tata letak |
| 7 | Hanya senjata yang terikat kelas pahlawan. Pelindung Kepala, Baju, Sarung Tangan, dan Sepatu dapat dipakai semua kelas | Ya, bagian 3.1.2.3 |
| 8 | Cube memiliki penyaring rarity (Semua / Umum / Langka / Unik / Mistis / Legenda) dan jenis (Semua / Equipment / Gem / Key Item) yang berlaku untuk keempat modenya | - |
| 9 | Alchemy dapat menjual massal: centang rarity yang ingin dijual lalu `JUAL YANG DICENTANG`, atau `JUAL SEMUA`. Keduanya meminta konfirmasi sekali tekan lagi. Batu Segel ikut terjual, Peti Harta tidak (harga jualnya nol), dan item yang sedang terpasang selalu dilewati | - |
| 10 | Angka kerusakan diperbesar. Serangan kritikal memakai huruf tebal berwarna emas, ukuran 0,115 (biasa 0,078), tanda seru, dorongan skala 0,55, dan bertahan 1,25 detik | - |

### Berkas yang berubah

- `Battle/BattleManager.cs` - `UpdateScroll()` dengan aturan pahlawan terdepan,
  `EnemyCount`, gelombang musuh.
- `Battle/HeroUnit.cs` - FSM menahan posisi, animasi jalan mengikuti gulir arena,
  `HideVisual()` saat gugur.
- `Battle/FloatingText.cs` - angka kerusakan besar dan pembeda kritikal.
- `UI/UITooltip.cs` (baru) - kotak keterangan `UITooltip` dan komponen
  `HoverInfo.Attach(...)`.
- `UI/HeroScreen.cs` - tooltip pada baris equipment, tombol buka semua peti,
  baris kepala kolom tengah dirapikan agar keterangan kapasitas tidak menimpa tab.
- `UI/StatusScreen.cs` - dua kotak skill berikut slot ikonnya.
- `UI/CubeScreen.cs` - baris penyaring dan papan jual massal.
- `Presentation/SpriteFactory.cs` - `SkillIcon(SkillDef)` membaca `Art/skill_<id>`.

### Aset yang masih ditunggu

- `Assets/Resources/Art/bg_1.png` - panorama Era Portugis.
- `Assets/Resources/Art/bg_3.png` - panorama Era Kekaisaran Jepang.
  Keduanya sebaiknya berbanding sekitar 5:1 dengan garis tanah pada 1/8 tinggi
  gambar dari bawah, sama seperti `bg_2.png`.
- `Assets/Resources/Art/skill_<id>.png` - ikon keenam skill, dengan `<id>`:
  `warrior_charge`, `warrior_combo`, `archer_boost`, `archer_pierce`,
  `sorc_fire`, `sorc_ice`.
- `Assets/Resources/Art/floor_2.png`, `floor_3.png` - lantai dungeon 2 dan 3.

## 11. Revisi setelah playtest ketiga

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Seluruh kerangka permainan kini berupa objek sungguhan di dalam scene, bukan lagi dibuat dari nol setiap kali dijalankan. Lihat bagian "Kerangka di dalam scene" di bawah | Cara kerja, bukan isi |
| 2 | Warrior menahan skillnya sampai ada musuh di dalam jangkauan serangnya. Cooldown tetap berjalan, tetapi skill baru dilepas saat lawan benar-benar berhadapan | - |
| 3 | Kotak equipment pada jendela HERO hanya berisi ikon dan bingkai berwarna rarity, tanpa tulisan apa pun. Rincian item muncul sebagai tooltip saat kotaknya di-hover | - |
| 4 | Item yang sedang terpasang tidak lagi muncul di Inventory, karena tempatnya sudah ada pada kotak equipment | - |
| 5 | Jendela HERO disusun ulang mengikuti Taskbar Heroes: potret di tengah dikelilingi lima kotak equipment, Inventory berupa kisi ikon di kanan, tab Inventory / Formation di bawah, dan satu baris aksi ramping | - |
| 6 | Panorama dan pita lantai yang sudah dikirim dipakai untuk ketiga dungeon, menggantikan latar prosedural | - |
| 7 | Jendela STATUS disederhanakan: dua kotak ikon skill berukuran besar beserta namanya, sedangkan efek dan cooldown muncul saat di-hover | - |
| 8 | Settings memakai empat tab General, Graphic, Audio, dan Others, dengan setiap pengaturan berupa satu baris kotak. Penggeser UI Sound Effects ditambahkan | Ya, Gambar 3.50 |
| 9 | Pada stage bos seluruh barisan digeser sehingga pahlawan terdepan sudah tepat pada batas jangkauannya sejak detik pertama, dan bos tidak pernah menyerang lebih dulu | - |
| 10 | Portal berupa peta ACT 1 / ACT 2 / ACT 3 dengan sepuluh simpul stage yang dihubungkan jalur berkelok, bendera pada stage yang sedang dituju, dan medali merah untuk stage bos | Ya, Gambar 3.44 |
| 11 | Cube memakai pemilih mode berbentuk dropdown berikon, dan kotak keterangan mode di bagian bawah panel | Ya, Gambar 3.47 |

### Kerangka di dalam scene

Sebelumnya seluruh objek permainan baru lahir ketika permainan dijalankan,
sehingga jendela Hierarchy kosong dan tidak ada yang bisa diatur dari Editor.
Sekarang kerangka itu ditulis sekali ke dalam `Assets/Scenes/MiniBarHeroes.unity`
dan tersimpan sebagai objek sungguhan, 564 objek di bawah satu objek induk.

Dua perintah tersedia pada menu **Mini Bar Heroes** di bar menu Unity:

- **Perbarui Kerangka Scene** menambahkan objek yang belum ada tanpa menyentuh
  yang sudah ada. Dipakai setelah menambah layar atau tombol baru pada kode.
- **Bangun Ulang Kerangka** menghapus kerangka lama lalu menulisnya ulang dari
  kode. Seluruh tata letak kembali ke bawaan.

Saat permainan dijalankan, kode tidak membuat objek baru melainkan memakai
objek yang sudah ada di scene, **termasuk posisi dan ukuran yang diubah sendiri
dari Editor**. Aturan ini diatur `Core/SceneTree.cs`: penataan posisi terhadap
objek yang berasal dari scene sengaja dilewati.

Yang tetap dibuat saat permainan berjalan, karena isinya memang berubah-ubah:

- unit pahlawan, musuh, bos, proyektil, dan angka kerusakan;
- lapisan latar arena, yang disusun ulang setiap ganti stage;
- kotak Inventory, baris daftar, dan isi panel lain yang mengikuti data;
- sumber suara, agar tidak ikut berbunyi saat Editor sedang tidak bermain.

### Berkas yang berubah

- `Core/SceneTree.cs` (baru) - jembatan antara kode penyusun dan isi scene.
- `Editor/MiniBarHeroesSceneBuilder.cs` (baru) - alat penulis kerangka.
- `Core/GameApp.cs` - `BuildSceneTree()` dipisah dari `Awake()`.
- `UI/UIKit.cs` - pembuatan objek lewat `SceneTree`, teks bawaan tombol diberi
  nama `Caption` supaya tidak tertukar dengan label tambahan.
- `UI/HeroScreen.cs`, `UI/StatusScreen.cs`, `UI/SettingsScreen.cs`,
  `UI/PortalScreen.cs`, `UI/CubeScreen.cs` - tata letak baru.
- `Presentation/SpriteFactory.cs` - `ActMap`, `MapNodeUv`, `CubeModeIcon`, dan
  aset cadangan untuk panorama serta lantai.
- `Presentation/UISpriteFactory.cs` - `MapNode`, medali bundar simpul peta.
- `Battle/HeroUnit.cs` - Warrior menahan skill sampai musuh masuk jangkauan.
- `Battle/BattleManager.cs` - `BossSpawnX` dan pergeseran barisan pada stage bos.

### Aset yang masih ditunggu

- `Assets/Resources/Art/map_1.png`, `map_2.png`, `map_3.png` - gambar peta ACT.
  Selama belum ada, peta sementara digambar dari kode dengan gaya piksel yang
  sama, dan tinggal ditimpa tanpa mengubah kode.
- `Assets/Resources/Art/cube_0.png` sampai `cube_3.png` - ikon mode Cube.

## 12. Revisi setelah playtest keempat

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1a | Panorama tidak lagi terpotong. Tinggi gambarnya kini dihitung dari ruang di atas garis pijak saja, sebab ruang di bawahnya sudah tertutup pita lantai | Perbaikan bug |
| 1b | Seluruh lapisan latar arena memakai satu kadar kepekatan yang dapat diatur pada Pengaturan > Grafik. Nilai di bawah 100% membuat layar di belakang pita arena ikut terlihat samar | Ya |
| 2 | Skala jendela dihitung dari lebar jendela yang benar-benar berlaku, bukan dari nilai pengaturan, sehingga tata letak selalu benar baik di dalam Editor maupun sesaat setelah jendela berubah ukuran | Perbaikan bug |
| 3 | Permainan hanya memakai Bahasa Indonesia. Pilihan bahasa dihapus dari Pengaturan, dan seluruh istilah Inggris diterjemahkan | Ya, dokumen memakai istilah Inggris |
| 4 | Baris menu bawah dan seluruh tab di dalam panel berubah menjadi tombol lambang berukuran sama. Nama dan keterangannya muncul saat kursor diarahkan ke tombolnya | Ya |

### Kepekatan latar arena

Pita arena digambar dengan alpha yang dapat diatur. Pada permainan hasil build,
jendelanya memakai alpha per piksel lewat `WS_EX_LAYERED` dan
`DwmExtendFrameIntoClientArea`, sehingga nilai di bawah 100% benar-benar
menembus ke layar di belakangnya. **Di dalam Editor efek ini tidak akan pernah
terlihat**, sebab jendela Game selalu pekat. Nilai bawaannya 80%.

Yang ikut tembus hanya lapisan latar: panorama, langit, dan pita lantai. Unit
pahlawan, musuh, angka kerusakan, dan seluruh antarmuka tetap pekat supaya
pertarungan tetap jelas terbaca.

### Daftar istilah

| Sebelumnya | Sekarang |
|---|---|
| HERO / Tanker / Thrower / Warrior | PAHLAWAN / Petarung / Pelempar / Pejuang (sejak bagian 23; sebelumnya Kesatria / Penyihir / Pemanah) |
| Inventory / Formation | Tas / Formasi |
| CUBE / Synthesis / Alchemy / Decoration / Removal | KUBUS / Gabung / Jual / Pasang Batu / Lepas Batu (sejak bagian 33; sebelumnya Penggabungan / Peleburan / Penyematan / Pelepasan) |
| SETTINGS / General / Graphic / Audio / Others | PENGATURAN / Umum / Grafik / Suara / Lainnya |
| ACT / Stage / Dungeon | Babak / Tahap / Babak |
| EASY / MEDIUM / HARD | Mudah / Sedang / Sulit |
| Gold / EXP / Level / Skill / Cooldown | Emas / Pengalaman / Tingkat / Kemampuan / Waktu Tunggu (sejak bagian 33; "Jeda" kini hanya berarti menu saat permainan dihentikan) |
| Max HP / Attack / Armor / Dodge | Nyawa Maksimal / Serangan / Pertahanan / Peluang Menghindar (sejak bagian 33) |
| Attack Speed / Critical Chance / Critical Damage | Kecepatan Serang / Peluang Kritis / Kekuatan Kritis (sejak bagian 33) |
| Cooldown Reduction / Movement Speed | Pengurang Waktu Tunggu (sejak bagian 33) / Kecepatan Gerak |
| Rarity / Gem / Equipment / Key Item / Item | Kelangkaan / Permata / Perlengkapan / Barang Kunci / Barang |

Pemeriksa otomatis memuat bagian `CheckBahasa` yang membaca seluruh teks dari
basis data permainan lalu menolak bila masih ada satu pun kata Bahasa Inggris.

**Dokumen skripsi perlu ikut direvisi**, sebab seluruh tabel pada BAB III masih
memakai istilah Bahasa Inggris.

### Tombol lambang

`SpriteFactory.Ui(UiIcon)` menyediakan 23 lambang, dan seluruhnya dapat ditimpa
aset dari tim visual dengan menaruh berkas `Assets/Resources/Art/ikon_<nama>.png`,
misalnya `ikon_Pahlawan.png`. Tab pahlawan memakai potret kelasnya sendiri, dan
tab babak memakai peta babaknya sendiri, sehingga tidak perlu lambang khusus.

`UIKit.IconButton` membuat tombolnya sekaligus memasang tooltip, dan
`UIScreen.BuildIconTabs` menyusun deretannya.

### Nomor susunan kerangka

`SceneTree.Version` dinaikkan setiap kali susunan objek pada kode berubah, dan
nomornya disimpan di dalam scene lewat komponen `MbhSceneStamp`. Bila nomor di
scene tidak lagi cocok, permainan menyusun ulang kerangkanya sendiri di dalam
memori sehingga sisa tombol lama tidak ikut tergambar. Berkas scene-nya tidak
disentuh; untuk menuliskannya ulang jalankan menu
**Mini Bar Heroes > Bangun Ulang Kerangka**.

## 13. Revisi setelah playtest kelima

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Kepekatan Latar Arena dan Skala Jendela dihapus. Tab Grafik ikut hilang, sehingga Pengaturan kini hanya punya tiga tab: Umum, Suara, dan Lainnya. Tiga label suara yang masih Bahasa Inggris ikut diterjemahkan | - |
| 2 | Seluruh menu kini berada di dalam satu jendela tegak selebar 380 piksel di sisi kanan, di atas pita arena, sesuai rancangan `rancangan_menu.html` yang sudah disetujui. Rinciannya ada pada bagian Jendela menu tegak di bawah | Tata letak |
| 3, 4 | Formasi langsung berlaku di arena. Pahlawan berjalan ke posisi barunya tanpa mengulang tahap, urutan gambarnya ikut berganti, dan aturan gulir arena tetap sama | Perbaikan |
| 5 | Layar Tentang memuat logo UNTAR dan logo Game Development FTI UNTAR dari `Assets/Resources/Art`. Nama berkas yang dikenali: `logo-untar-1` atau `logo_untar`, dan `GameDev_FTI_UNTAR_Logo` atau `logo_gamedev`. Teksturnya dibaca utuh, jadi pengaturan Sprite ganda tidak memotong tulisan di bawah lambang. Keduanya diberi alas terang supaya tulisan abu-abu pada logo UNTAR tetap terbaca | - |
| 6 | Tahap bos diawali pengantar: bos muncul lebih jauh, barisan berjalan mendatanginya, lalu bos menggertak sebelum pertarungan dimulai | - |

### Pengantar tahap bos

1. Bos muncul `GameConfig.BossApproachGap` (5 satuan) lebih jauh dari titik berdiri akhirnya, sambil membesar selama `BossEntranceTime` (2 detik).
2. Arena bergulir sehingga barisan terlihat berjalan mendatangi bos. Gulir mulai direm lebih awal supaya berhenti tepat di batas jangkauan pahlawan terdepan, tidak kebablasan menempel ke bos.
3. Bos menggertak selama `BossTauntTime` (1 detik): tubuhnya dua kali meninggi lalu mereda.
4. Baru setelah itu pertarungan dimulai. Selama pengantar, tidak ada pahlawan maupun bos yang menyerang atau melepas kemampuan.

Titik berdiri akhir bos dihitung dari jangkauan pahlawan yang sedang berada di posisi 1, jadi pengantar tetap benar walau formasinya diubah.

Hasil uji play-mode pada tahap 1-10 Mudah:

| Detik | Keadaan |
|---|---|
| 0 sampai 2 | Bos membesar, barisan berjalan, jarak turun dari 5,8 ke 0,98 |
| 2 sampai 3 | Gulir berhenti, bos menggertak, tidak ada yang terluka |
| 3 | Pertarungan dimulai |

### Jendela menu tegak

Ukurannya diatur di `GameConfig`: lebar `MenuWidthPx` 380, tinggi `MenuHeightPx` 584, jarak dari tepi kanan `MenuRightGapPx` 8, dan jarak dari tepi atas `MenuTopGapPx` 16. Bidang isinya 356 x 486 piksel. Bila layar terlalu pendek, `UIScreen.FitBody` mengecilkan isinya secara merata, bukan memotongnya.

| Jendela | Susunan dari atas ke bawah |
|---|---|
| Pahlawan | Tab tiga pahlawan; kartu potret dikelilingi lima kotak perlengkapan; baris penyaring dan pengurut tas; kisi tas enam kolom; baris bawah berisi tab Tas/Formasi, barang terpilih, serta tombol PASANG dan JUAL |
| Status | Tab pahlawan; kartu potret, tingkat, pengalaman, dan peran; kartu STATUS TOTAL; kartu KEMAMPUAN OTOMATIS yang rinciannya muncul saat di-hover |
| Portal | Tab babak dan tingkat kesulitan; peta tegak dengan tahap 1 di bawah dan tahap bos di atas; kisah babak dan jumlah Batu Segel |
| Kubus | Dropdown mode berikon; penyaring kelangkaan dan jenis; papan kendali mode; daftar barang; keterangan mode |
| Pengaturan, Tentang, Jeda, Gugur | Satu kartu penuh setinggi bidang isi |

Perilaku yang ikut berubah:

1. Hanya kotak jendela menu (ditambah kelonggaran 12 piksel untuk banner judul) dan pita arena yang menangkap klik. Bagian lain jendela permainan tetap tembus ke desktop. Kotaknya dihitung `UIManager.VisibleScreenRectPx` dan dikirim ke `TaskbarOverlay.PanelRectPx`.
2. Pesan singkat bergeser ke kiri saat jendela menu terbuka supaya tidak menimpanya.
3. Nomor susunan kerangka scene naik menjadi 6. Kerangka lama di scene disusun ulang otomatis di memori, tetapi sebaiknya jalankan **Mini Bar Heroes > Bangun Ulang Kerangka** agar tersimpan.

Tata letak yang tersimpan di scene tidak ikut berubah bila kodenya diubah. Karena itu, setiap perubahan tata letak pada kode perlu diikuti Bangun Ulang Kerangka.

Hasil uji play-mode pada kanvas 1220 x 780: ketiga belas tampilan (Pahlawan Tas dan Formasi, Status, Portal, empat mode Kubus beserta daftar modenya, Pengaturan, Tentang, Jeda, Gugur) berukuran 380 x 584 pada x 832 sampai 1212 dan y 180 sampai 764. Skala isinya 1,0, dan tidak ada teks yang melebihi kotaknya. Pemeriksa otomatis lulus.

## 14. Revisi setelah playtest keenam

Rancangannya ditinjau lebih dulu lewat `rancangan_revisi.html` (perbandingan tampilan sekarang dan usulan) dan disetujui dengan tulisan +2 piksel.

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Tombol pita arena `^ MENU` menjadi **Pilihan** dan `v TUTUP` menjadi **Tutup**, tanpa tanda panah | - |
| 2 | Titik emas di keempat sudut dihapus dari semua pop up (jendela menu, kotak info, daftar mode Kubus), lewat `UISpriteFactory.Panel`. Bingkai emasnya tetap | - |
| 3 | Seluruh tulisan naik 2 piksel: `UITheme.FontTitle` 19, `FontHeader` 16, `FontBody` 15, `FontSmall` 13, `FontTiny` 12. Ukuran yang ditulis langsung (label EMAS dan TAS PENUH di HUD, judul Gugur, judul Tentang) ikut naik 2 piksel | - |
| 4 | Tulisan abu-abu dibuat lebih terang: `TextDim` D3C8D2 dan `TextFaint` A597A7 | - |
| 5 | Kotak info diperbesar: lebar 340, judul tebal 16 piksel, garis tipis, isi 15 piksel berwarna terang. Nama barang tidak lagi diulang di isi, kelas perlengkapan ditulis sebagai "Khusus Kesatria", dan harga memakai pemisah ribuan | - |
| 6 | Tombol **BATAL SEMUA** di Kubus (`CubeScreen.CancelAll`): mengosongkan bahan Penggabungan, menghapus centang kelangkaan dan konfirmasi Peleburan, serta membatalkan pilihan Penyematan. Isi Tas tidak berubah | Fitur tambahan |

### Penyesuaian tata letak karena tulisan membesar

1. Status: kartu pahlawan 140 piksel, baris status 18 piksel.
2. Kubus: papan atas 150 piksel, dan tinggi baris daftar mengikuti panjang keterangannya (paling pendek 44 piksel).
3. Pahlawan: tombol JUAL 86 piksel, kolom kapasitas 230 piksel, potret pada kartu Formasi 44 x 50 supaya nama dan tiga baris status muat.
4. Portal: peta 378 piksel, kisah babak 58 piksel.
5. Tentang: kotak logo 140 piksel supaya seluruh nama muat.
6. `SceneTree.Version` naik menjadi 7, dan kerangka scene sudah ditulis ulang.

Tulisan terlihat buram bila jendela Game di Editor lebih sempit dari 1220 piksel, karena antarmuka ikut diperkecil (`GameApp.ActiveScale`). Atur resolusi jendela Game ke 1220 x 780 supaya ukurannya sama dengan build. Angka kerusakan di arena (`FloatingText`) tidak diubah pada revisi ini.

## 15. Revisi setelah playtest ketujuh

Rancangannya ditinjau lewat `rancangan_jendela.html` dan disetujui pemilik permainan.

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Jendela terbuka berdampingan seperti STASH, HERO, dan CUBE pada Taskbar Heroes. Pahlawan selalu di tengah, Status di kiri, sedangkan Portal, Kubus, Pengaturan, dan Tentang bergantian di kanan. Jeda dan Gugur tampil sendirian di tengah | Tata letak |
| 2 | Baris lambang menu hanya ada di jendela Pahlawan (jendela yang dibuka tombol Pilihan). Jendela samping tidak punya baris lambang | - |
| 3 | Aturan barang dipastikan: semua perlengkapan bisa dipakai semua pahlawan, hanya senjata yang khusus satu kelas dan diberi keterangan "Khusus Kesatria" dan sejenisnya. Kode sudah sesuai (`ItemInstance.NewEquipment` dan perapian simpanan lama di `SaveSystem`), jadi tidak ada yang diubah | - |
| 4 | Latar arena memakai berkas baru `Art/bg_2_tanpa_langit.png`: warna langit dan awan dibuat sangat tipis (15 persen) supaya aplikasi di belakang permainan tetap terlihat, dan ujung kanannya dibaurkan ke ujung kiri selebar 120 piksel layar (131 piksel gambar). Panorama kini diulang tanpa dicerminkan. Gambar asli `bg_2.png` tidak diubah | Tampilan |
| 5 | Angka kerusakan dan nama kemampuan yang melayang di arena diperbesar 1,3 kali (`FloatingText.SizeScale`): angka biasa sekitar 26 piksel, kritikal sekitar 38 piksel | - |

### Latar tanpa langit

`SpriteFactory.Background` mencari `bg_N_tanpa_langit` lebih dulu, lalu `bg_N`, lalu panorama pertama yang tersedia. Berkasnya dibuat dengan dua skrip di folder kerja:

1. Langit dicari dengan flood fill dari baris paling atas. Hanya piksel biru langit terang atau putih dan abu kebiruan yang tersambung ke tepi atas yang ditipiskan, jadi air laut dan dinding benteng yang berwarna krem tidak ikut terhapus.
2. Ujung kanan gambar dibaurkan ke ujung kirinya, sehingga ubinnya 675 x 160 piksel dan bisa diulang berderet tanpa garis sambungan.

Bila panorama baru dari desainer sudah dibuat dengan langit transparan dan bisa disambung, cukup simpan sebagai `bg_N_tanpa_langit.png`. Pita lantai pasir tetap diulang bergantian dicerminkan seperti sebelumnya.

### Cara kerja jendela berdampingan

1. Letak jendela diatur `UIScreen.SlotOf` (kiri -1, tengah 0, kanan 1) dan `UIScreen.SlotRightOffset`. Celah antarjendela `UIScreen.WindowGap` 12 piksel, sehingga kiri mulai x 48, tengah x 440, dan kanan x 832 pada kanvas 1220.
2. `UIManager.ShowScreen` membuka jendela samping bersama Pahlawan dan menggantikan jendela lain di sisi yang sama. Membuka Pahlawan membiarkan jendela samping tetap terbuka, sedangkan Jeda dan Gugur menutup semuanya.
3. Lambang menu memanggil `GameApp.ToggleScreen`: sekali membuka, sekali lagi menutup jendela samping itu saja. Tombol X di jendela samping memanggil `GameApp.HideScreen`, sedangkan X di jendela tengah dan tombol Tutup di arena menutup semuanya.
4. Area tangkap klik memakai kotak gabungan semua jendela yang terbuka (`UIManager.VisibleScreenRectPx`).
5. Pesan singkat diletakkan di kiri jendela yang terbuka. Bila jendela Status ikut terbuka sehingga ruang kiri terlalu sempit, pesan pindah ke pita arena tepat di bawah chip HUD.
6. `SceneTree.Version` naik menjadi 8, dan kerangka scene sudah ditulis ulang.

Hasil uji play-mode (15 langkah): semua letak jendela sesuai, lambang menu hanya ada di jendela Pahlawan (6 lambang), Portal menggantikan Kubus di kanan, Tentang menggantikan Pengaturan, X Portal hanya menutup Portal, Jeda menghentikan waktu, dan Portal dari Jeda membuka Pahlawan beserta Portal. Pemeriksa otomatis lulus.

## 16. Revisi keseimbangan dan tema

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Biaya Synthesis menjadi 5.000, 10.000, 15.000, 20.000, dan 25.000 Emas menurut kelangkaan bahan | Angka baru |
| 2 | Musuh biasa memakai pertambahan tetap tiap tahap, bukan pengali kesulitan | Angka baru |
| 3 | HP dan Serangan bos ditulis langsung sebagai tabel per babak dan tingkat kesulitan | Angka baru |
| 4 | Ledakan bos menjadi 500 pada semua tingkat kesulitan, cooldown 10 detik, tetap dikurangi Pertahanan pahlawan | Angka baru |
| 5 | Keahlian bos Peningkatan Damage dihapus, termasuk penandanya di HUD | Fitur dihapus |
| 6 | Serangan dasar bos menjadi satu kali tiap 2,5 detik (Kecepatan Serang 2) | Angka baru |
| 7 | Tema warna Dermaga VOC dipakai untuk seluruh permainan, dengan lapisan warna tipis pada pita arena | Tampilan |
| 8 | Seluruh isi permainan tergambar di Editor tanpa Play Mode lewat komponen pratinjau | Alat bantu |

### Musuh biasa

Semua tingkat kesulitan mulai dari **100 HP dan 30 Serangan** pada tahap 1-1. Tiap tahap berikutnya
menambah nilai tetap, dihitung berlanjut dari 1-1 sampai 3-9 (tahap bos tidak ikut dihitung,
`GameConfig.RegularStageIndex`):

| Tingkat | Tambahan HP per tahap | Tambahan Serangan per tahap | 1-9 | 2-1 | 3-9 |
|---|---|---|---|---|---|
| Mudah | 10 | 5 | 180 HP / 70 Srg | 190 / 75 | 360 / 160 |
| Sedang | 15 | 10 | 220 / 110 | 235 / 120 | 490 / 290 |
| Sulit | 20 | 15 | 260 / 150 | 280 / 165 | 620 / 420 |

Kecepatan Serang musuh tetap 5 (satu serangan per detik) dan Kecepatan Gerak tetap 10. Jumlah musuh
per tahap tidak berubah.

### Bos

HP dan Serangan bos dibaca langsung dari tabel `GameConfig.BossHp` dan `GameConfig.BossAttack`:

| Tingkat | 1-10 | 2-10 | 3-10 |
|---|---|---|---|
| Mudah | 500 HP / 200 Srg | 600 / 250 | 700 / 300 |
| Sedang | 1.000 / 250 | 1.100 / 300 | 1.200 / 350 |
| Sulit | 2.000 / 350 | 2.100 / 400 | 2.200 / 450 |

Bos tetap diam di tempat, Pertahanannya 0, dan menyerang satu kali tiap 2,5 detik. Keahliannya
tinggal satu, yaitu Ledakan: kerusakan tetap 500 pada area di sekitar barisan pahlawan dengan
cooldown 10 detik. Kerusakan itu tetap melewati rumus mitigasi, jadi pahlawan dengan Pertahanan 150
menerima 500 x 100 / 250 = 200.

### Tema Dermaga VOC

Warna diatur di `UITheme`: panel kayu jati `241C14` dengan bingkai kuningan `C9A227`, kartu laut
dalam `17303F`, slot `0E2029`, tombol kayu `2F2419`, banner merah lilin `7E2222`, tulisan krem
`F3E7CF`, dan aksen kuningan `E0B23C`. Warna kelangkaan barang tidak diubah supaya pemain tetap
mudah membedakan barang. Pita arena diberi lapisan gradasi tipis (`UITheme.ArenaTintTop` dan
`ArenaTintBottom`) yang digambar `ArenaView.BuildTint` di atas latar dan lantai, tetapi di belakang
karakter. Gambar panorama aslinya tidak diubah.

### Pratinjau di Editor

`MbhScenePreview` dipasang pada objek Mini Bar Heroes dan berjalan dengan `[ExecuteAlways]`. Di luar
Play Mode komponen ini menyusun kerangka permainan, menampilkan jendela Pahlawan, membangun lapisan
arena, lalu menambahkan gambar pahlawan beserta musuh atau bos di bawah objek `Pratinjau`. Semua
objek pratinjau ditandai `HideFlags.DontSave` sehingga tidak ikut tersimpan ke berkas scene dan
dihapus begitu permainan dijalankan.

Pengaturannya ada di Inspector: `previewDungeon` (babak 1 sampai 3), `previewStage` (tahap 10
menampilkan bos), dan `showPreview`. Menu **Mini Bar Heroes > Perbarui Pratinjau Editor** menyusun
ulang pratinjau kapan saja. Supaya kode bisa dipakai di Editor, penghapusan objek kini lewat
`SceneTree.Kill`, yang memakai `Destroy` saat bermain dan `DestroyImmediate` saat di Editor.

Hasil uji tanpa Play Mode: 624 objek di bawah objek Mini Bar Heroes, tiga lapisan arena (panorama,
lantai, lapisan warna), tiga pahlawan beserta tiga musuh pada tahap biasa atau satu bos pada tahap
ke-10, dan jendela Pahlawan tampil. Pemeriksa otomatis tetap lulus dengan 159 pemeriksaan.

Di tengah atas pita arena pratinjau menampilkan tulisan kecil **"Pratinjau Editor - tekan Play
untuk bermain"**, karena tombol pratinjau memang belum bisa diklik sebelum Play. Tulisan ini juga
bertanda `DontSave`, hilang saat Play, dan tidak ikut ke build.

### Stop Play Mode yang terasa memuat sesuatu

Gejala: setiap kali Play dihentikan, Unity menampilkan jendela proses sekitar 4 sampai 8 detik,
padahal sebelumnya langsung selesai. Log Editor menunjukkan puluhan peringatan
`GameObject (named 'Ikon_Tutup') references runtime script in scene file. Fixing!` lalu
`Reloading assemblies due to reload request`, yaitu Unity memuat ulang seluruh skrip.

Penyebabnya komponen `HoverInfo` (keterangan saat kursor diarahkan). Kelas itu berada di dalam
berkas `UITooltip.cs`, padahal Unity hanya dapat menyimpan komponen yang nama kelasnya sama dengan
nama berkasnya. Sejak kerangka permainan disimpan di scene, komponen ini menempel pada objek scene,
sehingga setiap Play dan Stop Unity harus memperbaikinya lalu memuat ulang skrip.

Perbaikannya:

1. `HoverInfo` dipindah ke berkasnya sendiri, `UI/HoverInfo.cs`. Isi keterangannya ditandai
   `[NonSerialized]` karena selalu diisi ulang oleh kode, jadi scene tidak membawa teks lama dari
   pratinjau.
2. 46 rujukan lama di berkas scene diarahkan ke `HoverInfo.cs`, sehingga tidak ada lagi skrip
   "runtime" yang tertanam di scene.

Hasil uji batchmode (buka scene, Play, Stop): sebelum perbaikan ada 16 peringatan saat Play, 37 saat
Stop, dan pemuatan ulang skrip sekitar 4 detik. Sesudahnya tidak ada peringatan dan tidak ada
pemuatan ulang. Menyusun ulang pratinjau sendiri hanya memerlukan sekitar 0,1 detik, jadi pratinjau
tetap disusun otomatis. Scene tidak berubah menjadi "belum tersimpan" pada seluruh langkah uji, dan
pemeriksa otomatis tetap lulus.


## 17. Skala tampilan dan jendela overlay di build

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Pengaturan > Umum mendapat baris **Skala Tampilan** dengan tombol 1x, 1,5x, dan 2x, serta keterangan ukuran pita arena di bawahnya | Fitur baru |
| 2 | 1x = jendela 610 x 390 (pita arena 610 x 90), 1,5x = 915 x 585 (pita 915 x 135), 2x = 1220 x 780 (pita 1220 x 180, ukuran sebelumnya) | Angka baru |
| 3 | Permainan baru dan data simpanan lama mulai dari 1x. Pilihan terakhir disimpan (`settings.displayScale`) dan dipakai lagi saat permainan dibuka | Fitur baru |
| 4 | Saat skala diganti, pita arena tetap menempel ke tepi layar terdekat | Fitur baru |
| 5 | Jendela overlay di build kembali dipasang: tembus pandang, selalu di atas, dan ditempatkan pada posisi tersimpan | Perbaikan bug |
| 6 | Build Windows memakai Direct3D 11 dan kamera tanpa HDR, sehingga bagian kosong benar-benar tembus pandang | Perbaikan bug |
| 7 | Tembus klik membaca posisi kursor langsung dari Windows, sehingga pita arena bisa diklik lagi setelah kursor pergi | Perbaikan bug |
| 8 | Mouse tetap terbaca walau permainan bukan jendela aktif, dan menyeret pita berhenti tepat saat tombol dilepas | Perbaikan bug |
| 9 | Pintasan "Jalankan saat Windows menyala" ditulis ulang setiap permainan dibuka, supaya selalu menunjuk .exe yang sedang dipakai | Perbaikan |

### Cara kerja skala

Seluruh tata letak tetap disusun pada bidang rancangan 1220 x 780. Skala hanya mengganti ukuran
jendela overlay; `GameApp.ActiveScale` lalu menghitung faktornya dari lebar jendela (610 / 1220 =
0,5), sehingga arena, karakter, HUD, angka kerusakan, dan semua jendela menu ikut mengecil atau
membesar dengan faktor yang sama. Angkanya ada di `GameConfig.DisplayScaleNames`,
`DisplayScaleFactors`, `WindowSizeForScale`, dan `ArenaHeightForScale`.

Aturan menempel ke tepi terdekat (`TaskbarOverlay.KeepNearestEdge`): bila titik tengah pita berada
di separuh kanan layar, ujung kanannya tidak bergeser; di separuh kiri, ujung kirinya. Bila berada
di separuh bawah, sisi bawahnya tidak bergeser; di separuh atas, sisi atasnya. Pita tetap bisa
diseret ke mana saja seperti sebelumnya.

Posisi jendela kini disimpan beserta skalanya (`settings.windowPosScale`). Posisi dari simpanan
lama dianggap milik jendela 2x dan dipindahkan dengan aturan yang sama saat dibuka pada skala lain.
Di Editor posisi tidak lagi disimpan, karena Editor tidak punya jendela sungguhan dan posisinya
hanya akan menaruh jendela build di tempat acak.

### Mencoba skala di Editor

Unity tidak mengizinkan permainan mengubah ukuran jendela Game di Editor. Pada menu ukuran jendela
Game sudah ditambahkan tiga ukuran siap pakai: **MBH 1x** (610 x 390), **MBH 1,5x** (915 x 585),
dan **MBH 2x** (1220 x 780). Saat tombol skala ditekan di Editor, muncul pesan singkat yang
menyebutkan ukuran mana yang perlu dipilih. Di build, jendela berubah ukuran sendiri.

### Tiga masalah build yang ikut ditemukan

1. **Pemasangan jendela overlay hilang.** Ketika Skala Jendela 1,25x dihapus, pemanggilan
   `Overlay.Apply` dan `Overlay.PlaceWindow` ikut terhapus, sehingga build tampil sebagai jendela
   biasa. Pemanggilannya kini ada di `GameApp.ApplyWindowScale`.
2. **Jendela permainan dicari lewat jendela yang sedang aktif.** Setelah ukurannya berubah, atau
   ketika pemain sedang memakai aplikasi lain, jendela overlay tidak aktif sehingga gaya tembus
   pandang dan tembus klik gagal dipasang tanpa pesan apa pun. Kini jendelanya dicari lewat proses
   permainan sendiri (kelas jendela `UnityWndClass`).
3. **Bagian kosong berwarna hitam pekat.** Dua hal harus dipenuhi, dan keduanya diuji terpisah:
   build memakai Direct3D 11 (Project Settings > Player > Other Settings > Graphics APIs for
   Windows), dan kamera tidak memakai HDR, karena format HDR bawaan URP (R11G11B10) tidak punya
   kanal alfa. Hasil uji: Direct3D 11 saja tetap hitam, Direct3D 12 tanpa HDR tetap hitam,
   Direct3D 11 tanpa HDR tembus pandang.

### Hasil uji build

Build uji dijalankan dengan simpanan yang diubah sementara, lalu simpanan asli dikembalikan.
Layar 1920 x 1080 dengan area kerja 1920 x 1020:

| Kasus | Ukuran jendela | Posisi kiri-atas |
|---|---|---|
| 1x, posisi awal | 610 x 390 | (1298, 630) |
| 1,5x, posisi awal | 915 x 585 | (993, 435) |
| 2x, posisi awal | 1220 x 780 | (688, 240) |
| 1x, posisi simpanan lama 2x di (688, 260) | 610 x 390 | (1298, 650) |

Keempatnya memakai gaya jendela popup dengan WS_EX_LAYERED, WS_EX_TOOLWINDOW, dan WS_EX_TOPMOST.
Tembus pandang diperiksa dengan tangkapan layar pada 1x dan 1,5x setelah perbaikan Direct3D 11 dan
HDR: bagian di atas pita memperlihatkan desktop di belakangnya. Pemeriksa otomatis lulus dengan 179
pemeriksaan, termasuk ukuran ketiga skala dan rumus menempel ke tepi terdekat.

### Tembus klik, mouse, dan jalankan saat Windows menyala

Uji pada build sungguhan menemukan tiga masalah lagi:

1. **Pita tidak bisa diklik lagi.** Tembus klik memakai posisi kursor dari Unity. Begitu jendela
   tembus klik, Unity tidak lagi menerima gerakan mouse sehingga posisinya membeku, dan jendela
   tidak pernah kembali bisa diklik. Kini `TaskbarOverlay.CursorInWindow` membaca kursor dari
   Windows (`GetCursorPos`) setiap frame, dan tanda tembus klik dibandingkan dengan gaya jendela
   yang sebenarnya, karena `Apply` menulis ulang gaya jendela saat permainan dibuka.
2. **Mouse mati saat aplikasi lain dipakai.** Bawaan Input System mematikan mouse ketika permainan
   bukan jendela aktif. `InputCompat.KeepMouseWhenUnfocused` mengubahnya menjadi `IgnoreFocus` di
   build, seperti Taskbar Heroes yang bisa langsung disentuh tanpa diaktifkan lebih dulu.
3. **Seret bisa tidak berhenti.** Selama menyeret, tombol kiri kini dibaca dari Windows
   (`GetAsyncKeyState`), sehingga lepasnya tombol tidak pernah terlewat.

Opsi Jalankan saat Windows menyala menulis pintasan `Mini Bar Heroes.url` di folder Startup
milik pengguna (tidak menyentuh registry). Opsi ini hanya bekerja di build; di Editor hanya
tersimpan. Selama opsinya menyala, pintasan ditulis ulang setiap permainan dibuka, jadi tetap benar
walau folder build dipindah. Opsi ini tidak dinyalakan saat pengujian.

Hasil uji build 2x (1220 x 780 di (688, 240)):

| Uji | Hasil |
|---|---|
| Kursor di luar permainan / di area kosong | Tembus klik aktif, klik diteruskan ke aplikasi di belakang |
| Kursor di pita arena | Tembus klik mati, klik diterima permainan |
| Bolak-balik pita dan area kosong | Berganti dengan benar setiap kali |
| Klik tombol Pilihan 4 kali | Terbuka, tertutup, terbuka, tertutup |
| Menyeret pita | Jendela ikut kursor dan berhenti saat tombol dilepas |
| Membuka pintasan .url seperti saat Windows menyala | Permainan berjalan dalam 0,5 detik tanpa peringatan keamanan, juga bila folder build mengandung spasi |

Uji kalimat terakhir hanya meniru cara Windows membuka isi folder Startup; masuk ulang ke Windows
sungguhan belum diuji.

## 18. Tutup lewat taskbar, langit kosong, semi pixel, tulisan, dan pin

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Permainan punya tombol sendiri di taskbar Windows, sehingga bisa ditutup seperti aplikasi biasa dan ikut muncul pada Alt+Tab | Fitur baru |
| 2 | Langit pada pita arena benar-benar dihapus (alfa 0) lewat berkas `bg_2_langit_kosong.png` | Tampilan |
| 3 | Tembus klik mengikuti gambar per piksel, bukan lagi kotak pita arena | Fitur baru |
| 4 | Warna tema Dermaga VOC menempel pada gambar arena, bukan lapisan yang menutupi seluruh pita | Tampilan |
| 5 | Gaya semi pixel: gambar kode dihaluskan dua kali lipat dengan Scale2x, gambar asli dihaluskan saat diperkecil | Tampilan |
| 6 | Tulisan pita arena diperbesar, tulisan menu naik satu piksel, dan seluruh tulisan diberi garis tepi gelap | Tampilan |
| 7 | Pin "Selalu di atas jendela lain" di Pengaturan > Umum, menyala secara bawaan dan diingat | Fitur baru |

### Tutup lewat taskbar

Gaya jendela `WS_EX_TOOLWINDOW` diganti `WS_EX_APPWINDOW`, sehingga permainan punya tombol di
taskbar. Menutup lewat klik kanan tombol taskbar, lewat Alt+F4, maupun lewat Pengaturan > Keluar
sama-sama menyimpan data lebih dulu. Ikon yang tampil masih ikon bawaan Unity; ikon khusus dapat
dipasang kemudian lewat Project Settings > Player > Icon.

### Langit kosong dan tembus klik per piksel

`bg_2_langit_kosong.png` dibuat dari `bg_2_tanpa_langit.png`: seluruh piksel langit (alfa 38, yaitu
15 persen) dijadikan alfa 0, dan tepi pembauran kiri-kanan direntangkan kembali agar sambungannya
tetap halus. Berkas lama tidak disentuh, dan urutan pencarian aset menjadi `bg_N_langit_kosong`,
lalu `bg_N_tanpa_langit`, lalu `bg_N`.

Karena langit kini kosong, kotak tembus klik yang lama tidak lagi masuk akal. `TaskbarOverlay`
membaca satu piksel jendela tepat di bawah kursor setiap dua frame, sesudah gambar selesai
digambar, lalu membandingkan alfanya dengan 0,25. Bagian yang tergambar menangkap klik, bagian
kosong meneruskan klik ke aplikasi di belakangnya. Cara ini sekaligus mencakup HUD, karakter, dan
jendela menu, jadi tidak perlu daftar kotak lagi.

Pengaman: sekali di awal, permainan membaca piksel pita lantai yang pasti tidak tembus pandang.
Bila alfanya tidak penuh, mode per piksel dimatikan dan permainan kembali memakai kotak pita arena
beserta jendela menu, sehingga tidak pernah berubah menjadi tidak bisa diklik sama sekali. Log
`[MBH] Tembus klik mengikuti gambar per piksel.` menandakan mode per piksel berhasil.

### Semi pixel

Gambar kode berukuran kecil (maksimal 64 x 64) dilewatkan algoritme Scale2x di `SpriteFactory`:
setiap piksel menjadi empat, dan sudutnya mengikuti warna tetangga bila dua tetangganya sewarna.
Ppu ikut digandakan sehingga ukurannya di layar tidak berubah. Hasilnya tetap tajam tanpa warna
kabur, tetapi kotaknya setengah ukuran. Gambar asli beresolusi tinggi seperti `hero_Archer.png`
tidak dilewatkan algoritme itu; berkasnya diberi mipmap dan penyaringan halus agar tidak bergerigi
saat diperkecil.

### Tulisan

Pita arena memakai `UITheme.HudFontBig` (20) dan `HudFontSmall` (15); tinggi pita HUD menjadi 38
piksel dan chip stage serta Emas dilebarkan. Tulisan menu naik satu piksel (20, 17, 16, 14),
kecuali tulisan terkecil yang tetap 12 karena keterangan peran pahlawan dan cerita babak sudah pas
pada kotaknya. Seluruh tulisan mendapat garis tepi gelap lewat `UIKit.Label`.

### Hasil uji build

| Uji | Hasil |
|---|---|
| Gaya jendela | `0x000C0028`: taskbar aktif, toolwindow mati, selalu di atas aktif |
| Pin dimatikan | `0x000C0020`: selalu di atas mati, tombol taskbar tetap ada |
| Tembus klik menurun dari tepi atas pita (2x) | Langit tembus, menara dan benteng menangkap klik, contoh profil `.###...###########` |
| Skala 1x | Jendela 610 x 390 di (1298, 630), tembus klik per piksel tetap jalan |
| Jendela menu | Pahlawan, Status, Portal, Kubus, dan Pengaturan diperiksa lewat tangkapan layar; tidak ada tulisan terpotong |
| Pemeriksa otomatis | Lulus, 182 pemeriksaan |

## 19. Menu terbuka ke bawah dan batas layar

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Bila pita arena berada di bagian atas layar sehingga ruang di atasnya tidak cukup, seluruh jendela menu, HUD, dan pesan singkat pindah ke bawah pita | Fitur baru |
| 2 | Pita arena tidak dapat diseret keluar layar; ruang kosong jendela boleh berada di luar layar | Perbaikan |

### Menu terbuka ke bawah

`GameApp.UpdateMenuSide` membandingkan ruang di atas pita dengan tinggi jendela menu yang
dibutuhkan, yaitu `(MenuHeightPx + MenuTopGapPx) x skala` (600 piksel pada 2x, 450 pada 1,5x, dan
300 pada 1x). Bila ruang di atas kurang dan ruang di bawah lebih lega, sisi menu ditukar:

- `TaskbarOverlay.SetArenaAtTop` memindahkan pita ke tepi atas jendela tanpa menggeser letak pita
  di layar, sehingga ruang kosong jendela ikut pindah ke bawah pita.
- `UIManager.SetMenusBelow` memindahkan lapisan HUD dan memanggil `UIScreen.ApplySide` pada setiap
  jendela menu, sehingga jendelanya menempel di bawah pita. Pesan singkat ikut pindah.
- `GameApp.ApplyLayout` menggambar pita arena di tepi atas jendela lewat `Cam.rect`.

Sisi pita ikut disimpan (`settings.windowArenaTop`) sehingga letaknya tidak melompat saat permainan
dibuka lagi.

### Batas layar

`TaskbarOverlay.ClampStrip` menjaga seluruh pita arena tetap berada di dalam layar: mendatar,
jendela dijepit antara 0 dan lebar layar dikurangi lebar jendela; menegak, pita dijepit antara tepi
atas dan tepi bawah layar. Ruang kosong jendela di atas atau di bawah pita boleh berada di luar
layar, sebab tidak tergambar dan tembus klik. Pita masih boleh menutupi taskbar, sesuai pilihan
pemilik permainan.

### Hasil uji build

| Langkah | Hasil |
|---|---|
| Pita diseret jauh ke kiri atas | Jendela berhenti di (0, 0): pita menempel tepi atas layar dan tidak keluar tepi kiri |
| Menu dibuka saat pita di atas | Jendela Pahlawan terbuka di bawah pita, HUD ikut di atas |
| Pita diseret kembali ke bawah | Jendela kembali ke (0, 300): pita menempel tepi bawah layar dan menu kembali terbuka ke atas |
| Pemeriksa otomatis | Lulus, 188 pemeriksaan, termasuk enam pemeriksaan rumus batas layar |

## 20. Tumpukan barang, jendela Formasi, dan tampilan Pahlawan

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Formasi sempat menjadi jendela sendiri di sisi kiri; sejak bagian 22 kembali menjadi tab di jendela Pahlawan | Tampilan |
| 2 | Barang yang sama persis menumpuk, paling banyak 5 per petak | Fitur baru |
| 3 | Kapasitas tas menjadi 150 petak | Angka baru |
| 4 | Kubus: barang yang sedang dipakai sebagai bahan tidak muncul lagi di daftar bawah | Tampilan |
| 5 | Kubus: tombol OTOMATIS melengkapi bahan dengan barang berkelangkaan sama | Fitur baru |
| 6 | Jendela Pahlawan: gambar pahlawan besar di kiri, lima kotak perlengkapan berderet satu kolom di kanan | Tampilan |
| 7 | Tulisan tombol mengecil sendiri bila tidak muat, tidak lagi terpotong | Perbaikan bug |

### Tumpukan barang

`ItemInstance.count` menyimpan jumlah barang pada satu petak, dengan batas
`GameConfig.StackMax` = 5, mengikuti Taskbar Heroes. Penggabungan membutuhkan enam bahan, jadi satu
tumpukan penuh masih perlu ditambah satu barang dari petak berikutnya; tombol OTOMATIS
mengambilnya sendiri.
`ItemInstance.SameAs` menentukan dua barang boleh menumpuk: jenis, kelangkaan, slot, kelas,
jenis permata, Batu Segel, dan Peti Harta harus sama, dan keduanya belum dipasangi permata.
Perlengkapan berpermata tidak pernah menumpuk karena isinya berbeda.

Aturan pemakaian:

- **Memasang perlengkapan** memakai `PlayerProfile.TakeOne`, yang memisahkan satu barang dari
  tumpukan. Yang dilepas kembali digabungkan lewat `MergeBack`.
- **Menjual** menjual seluruh tumpukan sekaligus, dan tombolnya perlu ditekan dua kali bila
  tumpukannya lebih dari satu barang.
- **Bahan Kubus** dari satu tumpukan mengisi beberapa slot sekaligus, sebanyak yang dibutuhkan.
- **Menyematkan permata** memisahkan satu perlengkapan dari tumpukannya lebih dulu.
- **Simpanan lama** dirapikan sekali saat dimuat lewat `PlayerProfile.RestackAll`.

### Tombol OTOMATIS di Kubus

Kelangkaannya mengikuti bahan pertama yang sudah dipilih. Bila belum ada, dipilih kelangkaan yang
jumlah barangnya paling banyak dan mencukupi enam; bila tidak ada yang cukup, dipilih yang
terbanyak lalu muncul pesan berapa yang berhasil terkumpul.

### Tulisan tombol

`CaptionFit` dipasang pada setiap tombol. Ukuran tulisan aslinya diingat, lalu dikecilkan
secukupnya sampai muat satu baris, paling kecil 9 piksel. Pemeriksaannya hanya berjalan ketika
tulisan atau lebar tombolnya berubah.

### Hasil uji

| Uji | Hasil |
|---|---|
| Tujuh permata sama | Dua petak: satu berisi lima, satu berisi dua |
| Mengambil satu dari tumpukan | Tumpukan berkurang satu, barang terpisah berjumlah satu |
| Perlengkapan berpermata | Tidak ikut menumpuk |
| Simpanan lama tujuh petak | Dirapikan menjadi dua petak |
| Tangkapan layar jendela | Pahlawan, Formasi, Kubus, dan Status: tidak ada tulisan terpotong |
| Pemeriksa otomatis | Lulus, 200 pemeriksaan |

**Catatan untuk dokumen skripsi:** kapasitas tas pada dokumen masih 100, sedangkan permainan kini
150, dan sistem tumpukan belum ada di dokumen.

## 21. Perbaikan tumpukan dan tombol OTOMATIS

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Batas tumpukan menjadi 5, mengikuti Taskbar Heroes | Angka baru |
| 2 | Tombol OTOMATIS di Kubus mengikuti saringan, bukan bahan yang sudah dipilih | Fitur baru |
| 3 | Saringan jenis di Kubus dipecah menjadi Semua, Senjata, Pelindung, Permata, dan Barang Kunci | Tampilan |

### Pemeriksaan keluhan "barang sama belum menumpuk"

Isi simpanan diperiksa satu per satu. Setiap kelompok barang sama yang memakai lebih dari satu
petak ternyata sudah benar:

- Dua kelompok berisi tumpukan penuh ditambah sisa, yaitu `6, 6, 6, 5` dan `6, 6, 6, 6, 2` pada
  batas lama. Satu petak memang tidak bisa melebihi batas.
- Kelompok lainnya berisi barang yang sedang dipakai pahlawan. Barang terpasang sengaja tidak ikut
  menumpuk dan tidak muncul di tas.
- Tidak ada satu pun barang terpasang yang jumlahnya lebih dari satu, jadi pemisahan saat memasang
  perlengkapan bekerja benar.

Dengan batas 5, jumlah petak untuk barang yang sama justru bertambah; hal itu sudah disampaikan dan
tetap dipilih pemilik permainan.

### Cara kerja tombol OTOMATIS

1. Slot bahan dikosongkan lebih dulu, supaya isinya selalu sesuai saringan yang sedang aktif.
2. Saringan jenis menentukan barang yang boleh masuk: Senjata, Pelindung, Permata, atau seluruhnya.
3. Kelangkaannya mengikuti saringan kelangkaan. Bila saringan itu masih Semua, dipilih pasangan
   jenis dan kelangkaan dengan barang terbanyak yang mencukupi enam slot.
4. Seluruh bahan Penggabungan harus sejenis dan sama kelangkaannya, jadi perlengkapan tidak pernah
   dicampur dengan permata, dan tingkat Legenda tidak pernah dipilih karena sudah puncak.
5. Karena satu tumpukan berisi lima, kekurangannya diambil dari petak berikutnya yang sama.

### Hasil uji dengan isi tas pemilik permainan

| Saringan | Hasil |
|---|---|
| Senjata, semua kelangkaan | 3 bahan (Umum Panah, Umum Pedang, Umum Pedang) dan pesan bahwa baru 3 dari 6 |
| Permata, semua kelangkaan | 6 permata Umum |
| Pelindung, kelangkaan Mistis | 6 pelindung Mistis, tombol GABUNGKAN menyala |
| Semua jenis, semua kelangkaan | 6 perlengkapan Langka, tidak lagi tercampur permata |

Pemeriksa otomatis lulus dengan 201 pemeriksaan.

## 22. Formasi kembali menjadi tab, berderet mendatar

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Formasi menjadi tab di sebelah Tas, di dalam jendela Pahlawan, mengikuti tampilan Taskbar Heroes | Tampilan |
| 2 | Ketiga pahlawan digambar berderet mendatar, Posisi 1 di kanan seperti urutan di arena | Tampilan |
| 3 | Perpindahan posisi memakai sepasang panah di bawah tiap kartu | Tampilan |
| 4 | Jendela Formasi tersendiri beserta lambangnya di baris menu dihapus | Fitur dihapus |
| 5 | Dua lambang baru: `UiIcon.PanahKiri` dan `UiIcon.PanahKanan` | Aset baru |

### Susunan kartu formasi

Panel formasi menempati ruang yang sama dengan kisi tas (356 x 196). Barisnya: keterangan kecil di
atas, lalu tiga kartu selebar 113 piksel. Kartu paling kiri berisi posisi paling belakang, dan
kartu paling kanan berisi Posisi 1, sama seperti urutan di arena karena musuh datang dari kanan.

Isi tiap kartu, dalam satuan kartu setinggi 178: nomor posisi (y 4), keterangan paling depan atau
paling belakang (y 20), gambar pahlawan 60 x 68 (y 34), nama yang boleh dua baris (y 104), kelas
dan tingkat (y 132), lalu sepasang panah setinggi 26 (y 150).

Arah panah mengikuti arah gerak pahlawannya: panah kanan memajukan, panah kiri memundurkan. Panah
yang tidak mungkin dipakai dimatikan dan digambar pudar, jadi kartu Posisi 1 hanya punya panah kiri
yang aktif dan kartu paling belakang hanya panah kanan.

### Hasil uji

Tangkapan layar jendela Pahlawan pada kedua tab diperiksa: nama sepanjang "Pangeran Diponegoro"
tetap muat dua baris tanpa menabrak panah, keadaan panah sudah benar pada ketiga kartu, dan tab
Tas tetap bekerja seperti semula. Pemeriksa otomatis lulus dengan 201 pemeriksaan, dan nomor
susunan kerangka scene naik menjadi 13.

## 23. Disamakan dengan proposal 9 Oktober, Hadiah Saat Ditinggal, seret jendela, dan tas

Acuan: `535230132_Proposal_Skripsi.docx` (9 Oktober 2026).

| No | Perubahan | Beda dari dokumen? |
|---|---|---|
| 1 | Tiga pahlawan baru: Kapitan Jonker (Petarung), Sultan Agung (Pelempar), Sultan Ageng (Pejuang), Tabel 3.5 | Sesuai |
| 2 | Skill Tabel 3.7: Tombak Tajam, Peningkatan Hebat (Pertahanan x2 selama 5 detik), Serangan Bertubi-tubi (8 pukulan) | Sesuai |
| 3 | Senjata Tabel 3.16/3.17: Kanjeng Kyai Pleret, Golok Ciomas, Parang Kelewang dan Perisai (+Pertahanan 10 sampai 50) | Gambar 3.35 masih menulis CDR untuk parang |
| 4 | Nama perlengkapan: Batok, Goni, Sarung Tangan, Tarumpah | "Gauntlet" diganti Sarung Tangan atas pilihan pemilik |
| 5 | Peluang Penggabungan 60% untuk setiap tingkat | Sesuai |
| 6 | Teks cerita Portal mengikuti bagian Storyline | Kalimat Babak 3 disusun sendiri |
| 7 | Sultan Ageng (jarak dekat) melangkah maju mendampingi pahlawan terdepan | Fitur baru |
| 8 | Hadiah Saat Ditinggal tampil sebagai jendela, pertarungan tetap berjalan | Sesuai Gambar 3.7 dan 3.8 |
| 9 | Batu Segel menumpuk 5 per petak, dihitung per isi, dan dipakai satu per satu | Sesuai |
| 10 | Peti Harta tidak menumpuk; Buka Semua Peti membuka setiap peti | Dokumen menulis semua barang sama menumpuk |
| 11 | Perlengkapan universal yang tampak sama kini menumpuk | Perbaikan bug |
| 12 | Tombol pengurutan merapikan tumpukan dan memindahkan isi tas secara permanen | Sesuai |
| 13 | Jendela tidak lagi melompat ke tepi layar saat diseret | Perbaikan bug |
| 14 | Logo MBH menjadi ikon aplikasi dan tampil di layar Tentang | Aset baru |

### Kelas pahlawan

`HeroClass` kini `Tanker = 0`, `Thrower = 1`, `Warrior = 2`. Angkanya sama dengan susunan lama,
jadi Tingkat dan perlengkapan di simpanan lama berpindah ke pahlawan yang statusnya sama:
Kapten Patimura menjadi Kapitan Jonker, Larasati menjadi Sultan Agung, dan Pangeran Diponegoro
menjadi Sultan Ageng. Senjata lama ikut berganti: Pedang menjadi Parang (Bonus Serangan menjadi
Bonus Pertahanan), Panah menjadi Kanjeng Kyai Pleret, dan Tongkat Sihir menjadi Golok Ciomas.

Gambar pahlawan ada di `Resources/Art/hero_Tanker.png`, `hero_Thrower.png`, dan `hero_Warrior.png`.
Sultan Agung dan Sultan Ageng diambil dari Lampiran 1 proposal, latar abu-abunya dihapus.
Kapitan Jonker memakai gambar yang dikirim pemilik. Gambar Larasati (`hero_Archer.png`) dihapus
dan masih ada di riwayat git.

### Pahlawan jarak dekat di barisan belakang

Jarak antar-posisi formasi sekitar 1,7 unit, lebih besar daripada jangkauan 1 unit, jadi Sultan
Ageng di Posisi 2 tidak akan pernah menjangkau musuh dari posisinya sendiri. Selama ada musuh dalam
`Range + SupportGap + SupportTriggerExtra` dari pahlawan terdepan, ia berjalan ke
`x pahlawan terdepan - SupportGap` (0,55 unit) dan jangkauannya ditambah sejauh jarak itu. Begitu
musuh habis, ia kembali ke posisinya. Uji pada tahap 3-9 Sulit: Sultan Ageng berpindah dari
x = -3,97 ke -2,84, menyerang, lalu kembali.

### Hadiah Saat Ditinggal

Penyebab lama hadiah ini tidak pernah muncul: `Awake` memanggil `ApplySettings`, yang menyimpan
data dan menimpa `lastPlayedUtc` dengan jam saat itu sebelum hadiah dihitung. Kini hadiah dihitung
tepat setelah `SaveSystem.Load`. Jendela `OfflineRewardScreen` muncul setelah tahap dimulai.
Hadiah masuk saat AMBIL HADIAH ditekan, saat jendelanya tertutup dengan cara lain, atau saat
permainan ditutup, jadi tidak pernah hilang. Setiap pahlawan mendapat Pengalaman penuh.

### Seret jendela

Penyebab: saat diseret melewati tengah layar, ruang menu berpindah dari atas ke bawah pita di
tengah seretan. Jendela bergeser sejauh tinggi menu, tetapi titik acuan seretan tidak ikut
digeser, sehingga pita melompat lalu terjepit di tepi layar. Kini pindah sisi ditunda sampai
tombol mouse dilepas, dan saat itu pita tetap di tempatnya. Uji build dengan seretan otomatis:
jendela mengikuti kursor dengan lompatan terbesar 10 piksel per langkah, lalu berpindah sisi
tepat 600 piksel setelah dilepas.

### Galat Play Mode yang ikut diperbaiki

`UIManager` menyegarkan seluruh tulisan setiap kali lembar huruf disusun ulang. Penyegaran itu
terjadi di tengah proses menggambar ulang antarmuka, sehingga Unity mencatat galat "already inside
a graphic rebuild loop". Bila Error Pause menyala, Play Mode berhenti. Penyegarannya kini ditunda
ke `LateUpdate`.

### Ikon aplikasi

Menu **Mini Bar Heroes > Pasang Ikon Aplikasi** memasang `Resources/Art/logo_mbh.png` sebagai
ikon di Player Settings. Ikon itu sudah terpasang, jadi build berikutnya otomatis memakainya.

### Hasil uji

Pemeriksa otomatis lulus dengan 250 pemeriksaan. Kerangka scene ditulis ulang dengan nomor
susunan 14. Dengan simpanan pemilik, Buka Semua Peti membuka 18 peti, dan tas berkurang dari
85 menjadi 73 petak tanpa sisa tumpukan barang sama yang belum penuh.

**Catatan untuk dokumen skripsi:**
- Peti Harta tidak menumpuk.
- Sultan Ageng maju mendampingi pahlawan terdepan.
- Gambar 3.35 menulis parang memberi CDR, sedangkan Tabel 3.17 menulis Bonus Pertahanan; game mengikuti tabel.
- Tampilan Inventory masih menulis 100 slot, padahal kapasitasnya 150.

## 24. Peleburan menghitung isi tumpukan

Keluhan: jumlah Batu Segel di Kubus > Peleburan tidak sama dengan isi Tas. Penyebabnya, layar
Peleburan memperlakukan satu tumpukan sebagai satu barang:

- Kotak kelangkaan, "Terpilih", dan JUAL SEMUA menghitung petak, bukan isi tumpukan.
- Baris daftar tidak menulis jumlah tumpukan.
- Tombol Jual pada satu baris menghapus seluruh tumpukan tetapi hanya membayar harga satu barang.

Sekarang `CountTier` dan `CountAll` menjumlahkan isi tumpukan, baris menulis "x5", dan tombol Jual pada baris
menjual satu barang per klik, sesuai pilihan pemilik. Penjualan massal sudah benar sejak awal (membayar seluruh
isi tumpukan), jadi kini angka yang ditampilkan sama dengan Emas yang diterima.

Uji dengan simpanan pemilik: kotak kelangkaan 14 / 37 / 20 / 54 / 2 (total 127 barang, sebelumnya tertulis 47).
Menjual satu Batu Segel Senja membuat tumpukan 5 menjadi 4 dan menambah 1.500 Emas.

Peluang Legenda tidak diubah, tetap mengikuti Tabel 3.15. Rinciannya: musuh biasa menjatuhkan Peti Harta
Biasa 40%, dua pertiga isi peti berupa perlengkapan atau permata, dan 3% di antaranya Legenda. Hasilnya
0,8% per musuh, atau sekitar 1 dari 125 musuh.

## 25. Musuh datang berkelompok

Permintaan pemilik: musuh muncul langsung beberapa sekaligus seperti gelombang pada Taskbar Heroes, bukan satu
per satu. Data penggemar Task Bar Hero menunjukkan satu tahap terdiri dari 10-18 gelombang. Jumlah per
gelombang 1-11 monster, makin banyak di act yang lebih tinggi. Jeda waktunya tidak tercantum di sumber mana
pun, jadi aturannya dipilih pemilik:

| Aturan | Nilai |
|---|---|
| Isi satu kelompok | Acak 2 atau 3 musuh (`GroupSizeMin`, `GroupSizeMax`); kelompok terakhir bisa lebih kecil bila sisa kuota sedikit |
| Kelompok berikutnya | Muncul di luar layar kanan (`GroupSpawnOffset` 0,5 unit) begitu kelompok sebelumnya habis; tim berjalan menjemputnya |
| Awal tahap | Kelompok pertama sudah menunggu di arena (`OpeningGroupFraction` 0,30) |
| Jarak antar-anggota | 1 unit (`GroupSpacing`) dengan sedikit acak |
| Musuh hidup serentak | Paling banyak 3, sama seperti dokumen |
| Kuota dan urutan varian | Tidak berubah (Tabel 3.21 dan urutan M-1, M-2, R-1, R-2) |

Hasil uji: kelompok baru langsung muncul saat kelompok sebelumnya habis. Sultan Agung mulai melempar sekitar 2,3
detik kemudian dengan perlengkapan pemilik (Kecepatan Gerak 32), dan sekitar 4,9 detik dengan pahlawan
Tingkat 1. Pemeriksa otomatis lulus 251 pemeriksaan.

**Catatan untuk dokumen skripsi:** teks Desain Level masih menulis "musuh berikutnya muncul setiap 3 detik";
sekarang musuh datang per kelompok 2-3 setelah kelompok sebelumnya habis.

**Pembaruan 21 Oktober 2026:** atas permintaan pemilik, musuh kembali muncul satu per satu sesuai proposal
(`OpeningEnemies` 1, satu musuh baru tiap `SpawnInterval` 3 detik, paling banyak 3 hidup serentak). Aturan
kelompok di atas tidak dipakai lagi.

## 26. Aset "War of Batavia" karya Kevin Tanudjaja

Pemilik memberikan folder Google Drive berisi 119 gambar dari Kevin Tanudjaja (DKV): latar dan tanah tiga
babak, frame diam, jalan, dan serang ketiga pahlawan, potret dan ikon skill, musuh babak 1 dan bos babak 1-2,
ubin perlengkapan tingkat 1-5, lima Batu Magis, Peti Harta, koin, pengalaman, dan logo. Seluruhnya diperkecil
dari resolusi aslinya (sampai 5000 px) lalu dipasang ke `Assets/Resources/Art`; frame satu karakter diperkecil
dengan faktor yang sama sehingga tinggi gambar diamnya 256 px.

### Keputusan pemilik

| Hal | Keputusan |
|---|---|
| Babak | Ketiganya berlatar Batavia: Benteng Holandia, Teluk Banten, Pejongkoran (nama berkas latar) |
| Nama bos | Sementara "Bos Babak 1", "Bos Babak 2", "Bos Babak 3" |
| Langit latar | Dihapus di semua latar supaya arena tembus klik |
| Musuh yang belum ada | Musuh biasa babak 2 dan 3 meminjam gambar babak 1; bos babak 3 meminjam bos babak 1 |
| Varian musuh | Varian kedua tiap kelas diberi rona warna (keemasan untuk jarak dekat, hijau zaitun untuk jarak jauh) |
| Warna kelangkaan | Mengikuti ubin aset: Umum abu, Langka hijau, Unik biru, Mistis ungu, Legenda jingga |
| Permata | Menjadi "Batu Magis": Selong (Kecepatan Serang), Nilam (Kecepatan Gerak), Kalimaya (Kerusakan Kritis), Segoro (Kelit), Zamrud dan Delima tetap. Nilai enum tidak berubah, jadi simpanan lama tetap terbaca |
| Ikon skill | Skill 1 = kemampuan pertama pada Tabel 3.7 |
| Serangan dasar bos | Frame serang bos + kilatan pada pahlawan sasaran, tanpa proyektil |
| Senjata Sultan Agung | Tombak yang dipotong dari Full Render, menggantikan anak panah |

### Animasi

- `Unit.SetFrames` memasang frame jalan dan serang. Frame jalan berganti 6 kali per detik; ayunan tubuh
  dikecilkan dan tidak dimiringkan bila frame jalan tersedia. Musuh jarak jauh tidak punya frame jalan,
  jadi tetap memakai gambar diam yang diayun.
- Serangan memakai dua frame: frame pertama (ancang-ancang) tampil sesaat sebelum serangan dilepas, frame
  kedua (pukulan) tepat saat kerusakan diberikan atau tombak dilempar. Lamanya mengikuti selang serang
  (`WindupFor`, `StrikeFor`), jadi Serangan Beruntun dan Serangan Bertubi-tubi tetap terlihat cepat.
- Sultan Ageng menampilkan efek tebasan (`fx_tebasan_Warrior`) pada setiap pukulan, Pantang Mundur memakai
  frame ancang-ancang sepanjang terjangan, dan Tombak Tajam memakai frame lempar.
- Bos: frame serang untuk serangan dasar, frame Ledakan pertama selama peringatan dan frame kedua saat
  meledak. Bos babak 2 tidak punya frame Ledakan, jadi memakai frame serangnya.
- Jangkauan pahlawan terhadap bos diukur dari tepi badan bos (`Unit.ReachAllowance`). Gambar bos asli jauh
  lebih lebar dari placeholder, dan tanpa ini Kapitan Jonker berdiri di dalam gambar bos. Musuh biasa tetap
  diukur dari titik tengahnya, jadi keseimbangan pertarungan biasa tidak berubah.

### Ikon barang

`UIKit.TileSprite` memilih ubin sesuai tingkat kelangkaan barang. Ubin sudah memuat latar dan bingkai warnanya
sendiri, jadi digambar hampir memenuhi kotak (jarak 2 px). Batu Segel, Delima, dan slot kosong masih memakai
gambar buatan kode karena asetnya belum ada.

### Lain-lain

- Rona arena bertema Dermaga VOC (`ArenaTintTop`, `ArenaTintBottom`) dihapus; latar Batavia tampil apa adanya.
- Tab pahlawan dan kartu formasi memakai potret, Hadiah Saat Ditinggal memakai koin Stuiver dan bola
  pengalaman, layar Tentang memakai logo utama "War of Batavia".
- Teks pengantar Portal untuk ketiga babak ditulis ulang sementara, sampai bagian Storyline proposal diperbarui.

### Hasil uji

- Pemeriksa otomatis lulus 265 pemeriksaan, termasuk `CheckBatavia` (nama babak, Batu Magis, warna
  kelangkaan, frame tiap karakter, gambar musuh/bos tiap babak, panjang tombak 1,65 unit, 60 ubin ikon).
- Uji Play Mode dengan simpanan pemilik (dicadangkan lalu dikembalikan): seluruh frame terpakai, termasuk
  frame Ledakan bos babak 1; tanpa galat.

**Catatan untuk dokumen skripsi:** proposal masih menulis tiga era (Portugis, VOC, Jepang), nama bos lama, nama
permata lama, dan anak panah untuk Sultan Agung. Pemilik akan memperbaruinya setelah permainan dan buku manual
selesai.

## 27. Panel Penguji untuk uji alfa (sementara)

Panel tersembunyi untuk memperagakan permainan di depan dosen saat uji alfa. **Panel ini akan dihapus
setelah uji alfa selesai, atas permintaan pemilik.**

### Cara memakai

1. Klik jendela permainan supaya aktif, lalu tekan **Ctrl+Shift+P**. Tekan lagi (atau Esc) untuk menutup.
2. Nyalakan **MODE UJI**. Kemajuan asli disimpan, lalu permainan memakai salinannya pada berkas
   `minibarheroes_uji.json`. Chip merah MODE UJI tampil di pita arena. Selama Mode Uji mati, seluruh tombol
   alat tidak aktif.
3. Matikan Mode Uji untuk kembali ke kemajuan asli. Kecepatan, kebal, dan jeda singkat ikut mati. Bila
   permainan ditutup saat Mode Uji menyala, pembukaan berikutnya langsung memakai simpanan asli.

| Tab | Isi |
|---|---|
| Sumber Daya | Emas +10.000/+100.000/+1.000.000; Tingkat pahlawan +1/+5/40; +5 Batu Segel per babak; +10 Peti Harta Biasa, +3 Peti Harta Bos; beri barang apa pun (tiga senjata, empat pelindung, enam Batu Magis) pada tingkat kelangkaan pilihan, 1 atau 6 buah |
| Kemajuan | Tandai seluruh tahap tuntas sampai Mudah, Sedang, atau Sulit; lompat ke tahap mana pun, termasuk tahap bos tanpa Batu Segel (Batu Segel tidak terpakai) |
| Pertarungan | Kecepatan x1/x2/x5; pahlawan kebal; jeda kemampuan 1 detik; menangkan tahap (sisa kuota dianggap kalah); kalahkan pahlawan (layar Gugur); paksa Ledakan bos |
| Simulasi | Hadiah Saat Ditinggal seolah ditinggal 30 menit, 2 jam, atau 8 jam; salin ulang simpanan uji dari kemajuan asli; mulai simpanan uji dari awal (keduanya ditekan dua kali) |

Catatan: dengan perlengkapan kuat, bos kalah dalam satu dua detik, sehingga Ledakan jarang sempat keluar. Untuk
memperagakan Ledakan, mulai simpanan uji dari awal atau pakai pahlawan Tingkat rendah.

### Letak kode dan cara menghapus

Seluruh kode ada di `Assets/Scripts/MiniBarHeroes/Penguji/` (`Penguji.cs`, `PanelPenguji.cs`,
`PengujiKendali.cs`). Di luar folder itu hanya ada empat titik sambung bertanda `[Penguji]`:

| Berkas | Titik sambung |
|---|---|
| `Core/Enums.cs` | `ScreenId.Penguji = 12` |
| `UI/UIScreen.cs` | `case ScreenId.Penguji:` pada `SlotOf` (slot kiri) |
| `Core/GameApp.cs` | `Penguji.Pasang(this);` di akhir `BuildUI`, dibungkus `#if !MBH_RILIS` |
| `Core/SaveSystem.cs` | `FileName` yang bisa diganti (bawaannya `MainFileName`) |

Nilai tertutup yang diubah panel (misalnya jeda kemampuan pahlawan dan jeda Ledakan bos) diakses lewat
refleksi, sehingga kelas permainan tidak mendapat fungsi tambahan. `CheckPenguji` pada pemeriksa otomatis
memastikan seluruh nama itu masih ada selama panel terpasang.

Langkah menghapus:

1. Hapus folder `Penguji` beserta berkas `.meta`-nya.
2. Hapus keempat titik sambung di atas (`SaveSystem.FileName` kembali menjadi konstanta).
3. Naikkan `SceneTree.Version`, lalu jalankan Mini Bar Heroes > Bangun Ulang Kerangka (panel dan chip MODE UJI
   ikut hilang dari scene).
4. Jalankan pemeriksa otomatis: `CheckPenguji` harus melaporkan "Panel Penguji tidak terpasang".
5. Hapus `minibarheroes_uji.json` di folder simpanan bila masih ada.

### Hasil uji

Uji Play Mode dengan simpanan pemilik (dicadangkan lalu dikembalikan): 42 pemeriksaan lulus, termasuk berkas
simpanan asli tidak berubah selama Mode Uji, Batu Segel tidak terpakai pada tahap bos hasil lompatan, dan
kemajuan asli kembali utuh saat Mode Uji dimatikan. Pemeriksa otomatis lulus 268 pemeriksaan. Pintasan
Ctrl+Shift+P tidak bisa diuji tanpa jendela aktif, jadi perlu dicoba langsung sekali.


## 28. Peluang drop diturunkan (2026-10-23)

Permintaan pemilik: barang Mistis dan Batu Segel terlalu mudah didapat. Draf skripsi
(`535230132_Skripsi_draf_4.2.docx`) ikut disamakan dengan stabilo kuning, termasuk satu butir baru pada 3.2.5;
proposal asli (`535230132_Proposal_Skripsi.docx`) tetap memakai angka lama sebagai arsip.

| Peluang | Lama | Baru |
|---|---|---|
| Peti Harta Biasa dari musuh biasa | 40% | 35% |
| Peti Harta Bos dari bos | 100% | 100% |
| Isi peti: perlengkapan / Batu Magis / Batu Segel | 33,3% / 33,3% / 33,3% | 45% / 45% / 10% |
| Kelangkaan Peti Biasa (Umum sampai Legenda) | 45 / 33 / 12 / 7 / 3 % | 55 / 30 / 10 / 4 / 1 % |
| Kelangkaan Peti Bos (Umum sampai Legenda) | 30 / 25 / 20 / 15 / 10 % | 35 / 30 / 20 / 10 / 5 % |

Angkanya ada di `GameConfig` (`ChestDropChanceRegular`, `ChestRarityBiasa`, `ChestRarityBos`, dan
`ChestContentWeights` yang baru); `LootSystem.OpenChest` kini mengundi jenis isi memakai bobot tersebut.
Pemeriksa otomatis menambah pemeriksaan jumlah bobot isi peti. Simulasi 200.000 undian memberi peti jatuh
34,9%, isi 44,9 / 45,0 / 10,0%, dan kelangkaan 55,1 / 29,9 / 10,1 / 4,0 / 1,0%. Buku manual halaman 8 dan 12
ikut diperbarui.

Build diperbarui di tempat, tidak membuat folder baru: `Game prototype/mini bar heroes 2026-10-21` (build
biasa, dibuat dengan simbol `MBH_RILIS` sehingga Panel Penguji tidak dipasang) dan
`Game prototype/mini bar heroes 2026-10-21 uji alfa` (dengan Panel Penguji). Build lama lainnya dipindah ke
Recycle Bin atas permintaan pemilik.

## 29. Simpanan build uji alfa terpisah (2026-10-23)

Permintaan pemilik: build uji alfa tidak boleh mengubah kemajuan build biasa. Kedua build kini dibedakan
dengan simbol kompilasi tambahan saat build:

| Tempat | Simbol | Panel Penguji | Berkas simpanan | Pintasan Startup |
|---|---|---|---|---|
| Unity Editor (tombol Play) | tidak ada | ada | `minibarheroes_save.json` | `Mini Bar Heroes.url` |
| `mini bar heroes 2026-10-21` | `MBH_RILIS` | tidak ada | `minibarheroes_save.json` | `Mini Bar Heroes.url` |
| `mini bar heroes 2026-10-21 uji alfa` | `MBH_ALFA` | ada | `minibarheroes_alfa.json` | `Mini Bar Heroes Uji Alfa.url` |

Saat build uji alfa pertama kali dibuka dan `minibarheroes_alfa.json` belum ada, `SaveSystem.Load` menyalin
`minibarheroes_save.json` sekali saja (pilihan pemilik), lalu keduanya berjalan sendiri-sendiri. Mode Uji
pada Panel Penguji tetap memakai `minibarheroes_uji.json`, disalin dari simpanan build yang sedang dipakai.
Ketiga berkas berada di folder `AppData\LocalLow\Universitas Tarumanagara\Mini Bar Heroes`.

Catatan Editor: setiap kali Unity dijalankan dalam batchmode (pemeriksa otomatis atau build), Unity menulis
`Library/LastSceneManagerSetup.txt` berisi daftar scene kosong, sehingga Editor berikutnya terbuka dengan
scene kosong. Kembalikan isinya ke `Assets/Scenes/MiniBarHeroes.unity`, atau buka scene itu dari jendela
Project.

## 30. Sepuluh perbaikan dari uji coba pemilik (2026-10-29)

Permintaan pemilik setelah mencoba game; setiap usulan ditunjukkan dulu lewat gambar pratinjau dan disetujui.

| Masalah | Perbaikan | Letak kode |
|---|---|---|
| Sulit tahu senjata untuk siapa | Potret kecil pemilik di pojok kiri atas ubin senjata (Tas, Kubus). Hanya senjata yang terikat kelas, jadi perlengkapan lain tidak diberi tanda | `UIKit.OwnerBadge` |
| Pesan "Emas tidak cukup" jauh dari tombol | Pesan Kubus tampil 5 detik di samping tombol operasinya, GABUNGKAN nonaktif selama Emas kurang, baris biaya merah beserta Emas yang dimiliki | `CubeScreen.Note`, `NoteBox`, `DrawNote` |
| Delima hanya berbingkai, tanpa latar | Ubin sementara `gem_Delima_1..5`: latar warna kelangkaan diambil dari ubin Zamrud, permatanya buatan kode (Drive belum punya gambar Delima) | `Resources/Art` |
| Isi Tas tampil di tengah | Ubin Tas dimulai dari kiri atas | `HeroScreen` (`childAlignment = UpperLeft`) |
| Musuh bergerak statis | Musuh jarak jauh Babak 1 diberi frame jalan; musuh Babak 2-3 dan Bos Babak 3 memakai gambarnya sendiri dari Drive. Musuh Babak 2-3 tidak punya pose diam, jadi frame jalan 1 dipakai (pilihan pemilik). Gambar Bos Babak 3 di Drive menghadap kiri, jadi dicerminkan agar menghadap pahlawan. Bos memang tidak pernah berpindah tempat | `Resources/Art`, `SpriteFactory.EnemyArtKey` |
| Kartu Pahlawan tanpa gambar besar | Gambar full render dari Drive (`full_<kelas>.png`) dengan animasi bernapas buatan kode, karena Drive hanya punya satu gambar diam | `SpriteFactory.FullRender`, `UI/IdleBreath.cs` |
| Ikon Emas dan Pengalaman belum dipakai | Koin Emas di depan jumlah Emas pada HUD, jendela Pahlawan, jendela Kubus, dan baris biaya Penggabungan; bola Pengalaman di depan bilah Pengalaman | `UIManager`, `HeroScreen`, `CubeScreen`, `UIKit.CoinBeforeText` |
| Tidak ada animasi saat musuh kalah | Satu bola Pengalaman per pahlawan hidup dan satu koin Emas terlempar, memantul, lalu terbang ke pahlawan dan ke kotak Emas; kotak Emas menampilkan "+N", pahlawan pembunuh menampilkan "+N Pengalaman". Hanya tampilan, hadiah tetap diberikan saat musuh kalah | `Battle/LootFly.cs`, `BattleManager.SpawnRewardDrops`, `UIManager.PopGold` |
| Barang tingkat tertinggi terlalu mudah | Lihat tabel peluang di bawah | `GameConfig` |

| Peluang | 2026-10-23 | 2026-10-29 |
|---|---|---|
| Kelangkaan Peti Biasa (Umum sampai Legenda) | 55 / 30 / 10 / 4 / 1 % | 70 / 22 / 6 / 1,99 / 0,01 % |
| Kelangkaan Peti Bos (Umum sampai Legenda) | 35 / 30 / 20 / 10 / 5 % | 45 / 30 / 17 / 7 / 1 % |
| Penggabungan Umum / Langka / Unik / Mistis | 60 / 60 / 60 / 60 % | 60 / 50 / 35 / 20 % |

Pengukuran di Editor: 100.000 undian Peti Biasa memberi 70.098 / 21.810 / 6.001 / 2.081 / 10, Peti Bos
44.934 / 30.095 / 16.928 / 7.025 / 1.018, dan 400 Penggabungan per tingkat berhasil 242 / 202 / 133 / 74 kali.

Objek antarmuka baru (`IkonEmas`, `TambahEmas`, `IkonPengalaman`) ditambahkan ke scene lewat menu
**Perbarui Kerangka Scene**, jadi `SceneTree.Version` tetap 17 dan tata letak buatan tangan tidak hilang.
Angka Emas di HUD dan bilah Pengalaman digeser memberi tempat ikon hanya bila letaknya masih bawaan kode
(`UIKit.MoveTopLeft`).

Ikut diperbarui: kedua build (di tempat), draf skripsi `535230132_Skripsi_draf_4.2.docx`/`.pdf` (stabilo
kuning: Tabel 3.14, teks Synthesis, 3.2.4, enam butir baru 3.2.5, BAB IV, Gambar 3.21, 3.61, 3.62, 3.64,
L3.3, L3.7, L4.5, L4.6, L4.8, dan lima baris baru Tabel L5.1), serta buku manual PDF halaman 8, 12, 13, dan 14.

## 31. Delima, ukuran bos, gambar penuh pahlawan, dan peluang Legenda (2026-10-30)

Permintaan pemilik berikutnya; pratinjau disetujui dengan semua pilihan yang direkomendasikan.

| Permintaan | Perbaikan | Letak kode |
|---|---|---|
| Delima sudah ada di Drive | `gem_Delima_1..5` diganti ubin Drive (`Delima-0N.png`, 4500 px, diperkecil ke 128 x 128 seperti batu lain). Berkas `.meta` tetap | `Resources/Art` |
| Bos mengecil saat menyerang | Frame serang bos di Drive digambar dengan ukuran berbeda dari pose diamnya, jadi tampil 12-26% lebih kecil. Frame diekspor ulang lebih besar: Bos Babak 1 serang x1,35 dan Ledakan x1,25, Bos Babak 2 x1,13, Bos Babak 3 x1,18 (kepala dan badan sama besar dengan pose diam). Pivot di `.meta` berupa pecahan lebar, jadi tidak berubah. Frame pahlawan dan musuh biasa sudah dicek dan tidak mengecil | `Resources/Art` |
| Gambar penuh seperti Taskbar Heroes | Klik potret pada kartu pahlawan membuka lapisan gelap di atas seluruh jendela Pahlawan: judul "-Nama Pahlawan-", kelas, keterangan, dan full render besar yang bernapas (`IdleBreath`). Ditutup dengan X, klik di mana saja, atau saat jendela ditutup | `HeroScreen.BuildFullView`, `ShowFullView`, `HideFullView` |
| 1 Legenda tiap 1000 Peti Biasa | Peluang Legenda 0,1% (rata-rata 1 dari 1000), selisihnya diambil dari Mistis. Peti yang keluar Legenda tidak pernah berisi Batu Segel | `GameConfig.ChestRarityBiasa`, `LootSystem.OpenChest` |
| Penggabungan ke Legenda lebih sulit | Mistis ke Legenda 5%; tingkat lain tetap | `GameConfig.SynthesisChanceByTier` |

| Peluang | 2026-10-29 | 2026-10-30 |
|---|---|---|
| Kelangkaan Peti Biasa (Umum sampai Legenda) | 70 / 22 / 6 / 1,99 / 0,01 % | 70 / 22 / 6 / 1,9 / 0,1 % |
| Kelangkaan Peti Bos (Umum sampai Legenda) | 45 / 30 / 17 / 7 / 1 % | tetap |
| Penggabungan Umum / Langka / Unik / Mistis | 60 / 50 / 35 / 20 % | 60 / 50 / 35 / 5 % |

Pengukuran di Editor (100.000 peti): undian Peti Biasa 70.171 / 21.963 / 5.908 / 1.862 / 96 dan Peti Bos
44.957 / 30.117 / 16.940 / 6.995 / 991; dari 100.000 Peti Biasa yang dibuka, 94 berisi barang Legenda dan tidak
satu pun Batu Segel. Penggabungan berhasil 247 / 200 / 152 dari 400 dan 204 dari 4.000 untuk Mistis (5,1%).

Lapisan `GambarPenuh` (beserta `Judul`, `Kelas`, `Label`, `Btn_X`, `Gambar`) ditambahkan ke scene lewat
**Perbarui Kerangka Scene**, jadi `SceneTree.Version` tetap 17. Lapisan dibuat paling akhir di bawah `Panel`
supaya menutupi baris lambang menu. Alfanya 0,985 karena proyek memakai ruang warna linear: pada 0,9 tulisan
terang di bawahnya masih tembus sekitar 30%.

Ikut diperbarui: kedua build (di tempat), draf skripsi `535230132_Skripsi_draf_4.2.docx`/`.pdf` (stabilo
kuning: Tabel 3.14, teks Synthesis, 3.2.2 Komponen Aset, 3.2.4 Modul Pahlawan, 3.2.5 butir Penurunan Peluang dan
Pelengkapan Aset serta dua butir baru, BAB IV, Gambar 3.62 dengan panel gambar penuh, Gambar 3.64, L3.3, L4.7,
L4.8, dan Tabel L5.1 kini 77 baris; [Saran] tentang ubin Delima dihapus karena sudah terpenuhi), serta buku
manual PDF halaman 10-14 dan gambar sumbernya di `docs/buku_manual/img`.

## 32. Revisi Buku Manual: instalasi bergambar dan karakter hi-res (2026-11-01)

Buku manual kini berada di luar repo: `GAME SKRIPSI\docs\Buku_Manual_Mini_Bar_Heroes.pdf` (dipindahkan pemilik), tetap 19
halaman. Versi sebelumnya: `docs\buku_manual\Buku_Manual_Mini_Bar_Heroes_versi_1030.pdf` di folder yang sama.

| Halaman | Perubahan |
|---|---|
| 4 | Tautan unduh ZIP dari Google Form (bisa diklik, alamatnya juga tertulis), 5 langkah bergambar menggantikan daftar teks, nama simpanan ditulis `minibarheroes_alfa.json` karena ZIP-nya build uji alfa, bagian Data simpanan dan Menutup dipersingkat |
| 7 | Tiga pahlawan memakai Full Render asli Drive |
| 8 | Bos Babak 1-2 memakai Full Render asli Drive; Bos Babak 3 dan musuh biasa diekspor ulang dari gambar asli Drive; Bos Babak 3 kini menghadap kiri seperti Bos Babak 1-2 |

Gambar pecah karena manual memakai sprite game setinggi 256 piksel. Bos Babak 3 dan musuh biasa tidak punya Full Render di
Drive, jadi tetap tampak kotak-kotak sampai perancang visual menyediakannya.

Gambar langkah 1, 2, 3, dan 5 berasal dari tampilan asli. Langkah 4 (peringatan SmartScreen) berlabel "Ilustrasi", karena
peringatan itu tidak muncul saat salinan game bertanda unduhan internet dibuka di PC pengembang.

Sampul (halaman 1) ikut memakai Full Render ketiga pahlawan pada hari yang sama, dengan urutan dan garis emas yang tetap.

## 33. Logo FTI UNTAR, NPM, animasi jalan, dan kata yang lebih natural (2026-11-02)

Semua perubahan ini dipilih pemilik dari pratinjau sebelum diterapkan.

| Perubahan | Rincian | Berkas |
|---|---|---|
| Logo | Logo FTI UNTAR menggantikan logo UNTAR lama. Kotaknya lebih lebar (251 x 100) dan kotak logo Game Development mengecil (95 x 100) | `logo_untar_fti.png`, `SettingsScreen.AboutScreen` |
| Tentang | Isi jendela naik 40 piksel, jadi baris "Universitas Tarumanagara" tidak lagi tertutup tombol KEMBALI. "Penulis" menjadi "Dibuat oleh" | `SettingsScreen.AboutScreen` |
| NPM | "NIM" Kevin Tanudjaja menjadi "NPM" | `GameConfig.ArtBy` |
| Animasi jalan | 4 frame, 8 frame per detik; tubuh naik 2 piksel pada frame kaki terangkat | `Unit.WalkFps`, `Unit.WalkBob`, `Resources/Art/*_walk_0..3` |
| Kata | Kalimat kaku diganti, "permainan" dan "bilah tugas" menjadi "game" dan "taskbar", dan RPG boleh dipakai | 17 berkas `Assets/Scripts` |
| Angka | Ribuan memakai titik (381.522), pecahan memakai koma (1,5) | `UIKit.FormatNumber`, `UIKit.FormatDecimal` |
| Tata letak | Kotak keterangan Kubus lebih tinggi 16 piksel supaya keterangan Gabung muat, dan slider suara 110 piksel supaya "Suara Tombol dan Menu" tidak tertutup | `CubeScreen`, `SettingsScreen.SliderRow` |

### Animasi jalan

Drive hanya berisi 2 frame jalan per karakter. Empat frame dalam game tersusun seperti berikut:

| Frame | Isi |
|---|---|
| `walk_0` | Gambar asli perancang 1 |
| `walk_1` | Badan atas gambar 1, kaki belakang terangkat dan maju (buatan) |
| `walk_2` | Gambar asli perancang 2 |
| `walk_3` | Badan atas gambar 2, kaki belakang terangkat dan maju (buatan) |

Keempat frame satu karakter berukuran sama dan berpivot sama. Gambar asli 2 digeser supaya kepalanya berimpit dengan gambar
asli 1, sehingga badan tidak lagi melompat kiri-kanan. Pada musuh jarak dekat, pedang tetap naik turun karena dua gambar
aslinya memang berbeda posisi pedang. Bila perancang visual menyediakan frame jalan baru, cukup timpa keempat berkas ini.

### Istilah yang berubah

| Sebelumnya | Sekarang |
|---|---|
| Kerusakan Kritis | Kekuatan Kritis |
| Jeda (kemampuan) | Waktu Tunggu; menu Esc tetap bernama Jeda |
| Pengurangan Jeda | Pengurang Waktu Tunggu |
| Kelit | Peluang Menghindar |
| Slot dekorasi | Tempat Batu Magis |
| Penggabungan / Peleburan / Penyematan / Pelepasan | Gabung / Jual / Pasang Batu / Lepas Batu |
| MISS | MELESET |
| Nyawa Maks | Nyawa Maksimal |
| pita arena | arena |
| Skala Tampilan | Ukuran Tampilan |

### Catatan untuk pengubah kode

Nama objek baris Pengaturan (`Row_<label>`) dan tombol (`Btn_<tulisan>`) berasal dari tulisannya. Mengganti tulisan berarti
nama objek di scene ikut berubah. Bila nama di scene tidak diganti, game membuat objek baru dan objek lama tetap tergambar. Pada
revisi ini, enam `Row_` dan tiga `Btn_+<jumlah Emas>` diganti langsung di berkas scene, jadi `SceneTree.Version` tetap 17 dan
susunan tangan tidak terhapus.

### Hasil uji

- Pemeriksa otomatis lulus; pemeriksaan frame jalan kini mengharapkan 4 frame.
- Uji play-mode pada semua jendela: 0 galat. Sprite berganti walk_0 sampai walk_3 dan tubuh naik 0,05 satuan pada frame ganjil.
- Kedua build dibuat ulang di tempatnya, lalu dijalankan 12 detik: tidak ada galat pada `Player.log`.

Buku Manual ikut diperbarui, yaitu logo, NPM, istilah, dan 17 tangkapan layar. Kalimat penjelasnya tetap memakai kata
"permainan". Draf skripsi tidak diubah atas pilihan pemilik, jadi masih memakai istilah lama. ZIP uji alfa di Drive juga belum
berisi perubahan ini.

## 34. Arena sempit, HUD di pasir, panduan, peti otomatis, dan seret barang (2026-11-06)

Semua perubahan ini dipilih pemilik dari pratinjau sebelum diterapkan.

| Perubahan | Rincian | Berkas |
|---|---|---|
| Arena | Lebar 690 px pada 2x (dulu 1220), tinggi 174. Jendela tetap 1220 x 774, karena tiga jendela menu berderet di atasnya | `GameConfig.ArenaWidthPx`, `WindowWidthPx` |
| HUD | Chip tahap, Emas, dan tombol Pilihan pindah ke pasir. Pasir setinggi chip itu (46 px). Tanda Tas penuh di kiri atas, chip bos di kanan atas | `UIManager.BuildHud`, `GameConfig.GroundBandPx` |
| Barisan | Titik berdiri pahlawan memakai jarak tetap (0,3 / -1,4 / -3,1 unit dari tengah), bukan pecahan lebar arena | `BattleManager.AnchorUnits` |
| Skala | 1x = 0,7, 1,5x = 0,85, 2x = 1,0. Permainan baru mulai di 1,5x. Bila layar terlalu pendek, dipakai skala terbesar yang muat; pilihan pemain tetap tersimpan | `GameConfig.DisplayScaleFactors`, `GameApp.FittingScale` |
| Panduan | 6 halaman bergambar, muncul sekali (sesudah Hadiah Saat Ditinggal bila ada), menghentikan pertarungan, dan bisa dibuka lagi dari Pengaturan > Lainnya > Panduan bermain | `UI/PanduanScreen.cs`, `Resources/Art/panduan_1..6` |
| Peti | Setiap Peti Harta terbuka sendiri 40 detik (waktu permainan) setelah didapat. Tombol Buka Semua Peti menyala, berlencana jumlah peti, dan menunjukkan hitung mundurnya | `GameApp.UpdatePetiOtomatis`, `HeroScreen.RefreshPeti` |
| Seret barang | Dari Tas ke petak lain (urutan buatan pemain, `invSort = -1`, sampai tombol urutkan ditekan), ke slot pahlawan (pasang), dari slot ke Tas (lepas), dan dari Tas ke Kubus (bahan Gabung, perlengkapan atau Batu Magis untuk Pasang Batu) | `UI/ItemDrag.cs`, `UI/ItemDropTarget.cs` |
| Gugur | Jendela Gugur dihapus. Gantinya pemberitahuan kecil di tengah atas arena dengan tombol ULANGI; ringkasan tahap muncul saat kursor diarahkan. Tahap tetap diulang sendiri setelah 6 detik | `UIManager.ShowGugur`, `GameApp.HandleDefeat` |
| Hadiah Saat Ditinggal | Tombol menghitung mundur dari 30. Saat habis, jendela tertutup dan hadiah tetap masuk | `OfflineRewardScreen.Tick` |

### Letak arena di dalam jendela

Yang disimpan kini adalah tepi kiri arena di layar (`stripX`, `stripPosScale`), bukan tepi kiri jendela. Jendela diletakkan
supaya arena berada di tepi kanannya, sehingga jendela menu terbuka ke kiri. Bila arena diseret ke dekat tepi kiri layar,
jendela berhenti di tepi layar dan arena bergeser di dalamnya (`TaskbarOverlay.ArenaOffsetPx`). Kamera arena, HUD, dan
pemeriksaan klik ikut letak itu. Simpanan lama yang hanya punya `windowX` dibaca sekali dengan ukuran lama (1220 x 780,
faktor 0,5 / 0,75 / 1), lalu pita tetap menempel ke tepi layar terdekat.

Di Editor tidak ada jendela sungguhan, jadi arena selalu rata kanan. Ukuran Game view siap pakai di Editor perlu disesuaikan
dengan ukuran baru: MBH 1x = 854 x 542, MBH 1,5x = 1037 x 658, MBH 2x = 1220 x 774.

### Catatan untuk pengubah kode

- Jendela Gugur (`Screen_Death`) sudah dihapus dari scene. `ScreenId.Death` masih ada di daftar, tetapi tidak dipakai lagi.
- Chip HUD di scene yang masih di letak lama dipindah lewat `UIKit.MoveTopLeft`, `MoveTopRight`, dan `MovePlace`. Chip yang
  sudah digeser tangan di Editor dibiarkan.
- Peti tidak terbuka sendiri selama barang sedang diseret, supaya petak Tas tidak disusun ulang di tengah seretan.
- Saat barang diseret, jendela tetap menangkap klik walau kursor lewat di atas bagian yang tembus pandang.

### Hasil uji

- Pemeriksa otomatis lulus, termasuk ukuran skala baru, letak arena di dalam jendela, dan angka 40 / 30 / 6 detik.
- Uji play-mode: Hadiah menghitung mundur (27, lalu 25). Panduan terbuka sendiri dengan waktu berhenti, lalu tidak muncul lagi
  setelah SELESAI. Sesudah 50 detik permainan, peti di Tas berkurang dari 9 menjadi 5; selama itu musuh terus menjatuhkan
  peti baru.
- Seret barang diuji pada empat arah. Batu Magis yang diseret ke slot senjata ditolak.
- Pemberitahuan gugur muncul, dan tahap diulang setelah 6 detik. Tidak ada galat.

## 35. Jendela menu di tengah arena dan Emas ringkas (2026-11-07)

Kedua perubahan dipilih pemilik dari pratinjau ("Di tengah arena", "1,3 jt dan 2,1 M").

| Perubahan | Rincian | Berkas |
|---|---|---|
| Lebar jendela | Pada build, jendela overlay kini selebar layar; tingginya tetap 774 x skala. Bagian kosong tetap tembus klik per piksel. Lebar kanvas = lebar layar / skala | `GameApp.ApplyWindowScale`, `TaskbarOverlay.ScreenWidthPx` |
| Jendela Pahlawan | Selalu tepat di tengah arena (dijepit 8 px dari tepi kanvas) | `UIScreen.SusunX`, `UIManager.SusunJendela` |
| Jendela samping | Status di kiri; Portal, Kubus, dan Pengaturan di kanan. Bila sisinya tidak cukup ruang, jendela pindah ke sisi lain. Bila Status dan Portal terbuka bersama dan hanya satu sisi yang lapang, keduanya berderet di sisi itu; bila tidak ada sisi yang cukup untuk dua jendela, ketiganya berderet dan jendela Pahlawan digeser secukupnya | `UIScreen.SusunX` |
| Pesan singkat | Selalu di tengah arena (diubah lagi 2026-11-07, lihat 35.1). Aturan lama "ruang kosong kiri, lalu kanan" membuat pesan muncul di atas aplikasi lain setelah jendela selebar layar | `UIManager.PlaceToast` |
| Emas | Mulai 1.000.000 ditulis ringkas dengan satu angka desimal, dibulatkan ke bawah: 1,3 jt dan 2,1 M. Di bawah satu juta tetap lengkap. Dipakai di HUD, jendela Pahlawan, dan Kubus; biaya dan hadiah tetap lengkap | `UIKit.FormatGold` |
| Contoh piksel | Pemeriksaan tembus klik mengambil contoh di tengah arena, bukan di tengah jendela | `TaskbarOverlay` |

Di Editor kanvas tetap 1220 px dengan arena rata kanan (tengah arena x 875), jadi jendela Pahlawan berada di x 685 dan
jendela samping di x 293. Tiga jendela sekaligus tidak muat di 1220 px, sehingga ketiganya berderet (48 / 440 / 832).

### Hasil uji

- Pemeriksa otomatis lulus, termasuk `SusunX` (pojok kanan, tengah layar, hanya Portal, kanvas sempit) dan `FormatGold`.
- Uji play-mode: Pahlawan x 685 dengan tengah arena 875; Emas 1.381.922 tampil "1,3 jt". Tidak ada galat.
- Kedua build dibuat ulang di tempatnya dan dijalankan: jendela selebar layar (1920 x 774 piksel fisik pada layar 125%),
  gaya overlay terpasang, tanpa galat di `Player.log`.

### 35.1 Pesan singkat selalu di tengah arena (2026-11-07)

Pemilik melihat pesan "1 Peti Harta dibuka." muncul di kiri layar, di atas Word. Aturan lama mencarikan pesan tempat di
ruang kosong kiri atau kanan jendela menu; sejak jendela game selebar layar, ruang itu berada di atas aplikasi lain.
Pemilik memilih dari mockup: "di dalam arena, tepat di bawah jendela Pahlawan", dan tanpa menu tetap seperti sebelumnya.

| Keadaan | Letak pesan (tengah arena, lebar 674) |
|---|---|
| Tanpa jendela menu | Tepat di atas arena, 8 px dari tepinya (tidak berubah) |
| Ada jendela menu | Di dalam arena, 4 px dari tepi atas, tepat di bawah jendela Pahlawan |
| Chip bos atau Tas penuh tampil | Turun ke bawah chip: 46 px dari tepi atas arena |
| Pemberitahuan Gugur tampil | Turun ke bawah pemberitahuan: 50 px dari tepi atas arena |
| Pita diseret ke atas layar (menu di bawah) | Tepat di atas pasir: 90 px dari tepi atas arena, tidak menimpa chip HUD |

Bila chip bos, Tas penuh, atau Gugur muncul selagi pesan tampil, pesan langsung dipindah (`UIManager.Update`).
Perubahan ini hanya di game; draf skripsi tidak diubah (permintaan pemilik), dan Buku Manual tidak menyebut letak pesan.

Hasil uji: pemeriksa otomatis lulus; uji play-mode mengukur kelima keadaan di atas (ditambah Pahlawan + Status +
Portal sekaligus) persis pada angka tersebut, tanpa galat.

## 36. Peta Portal dan ikon Batu Segel dari perancang visual (2026-11-11)

Perancang visual menambah dua folder di Drive "Mini Bar Heroes: War of Batavia": `UI/Map 1-3.png` (9 Nov) dan
`Segel/Segel 1-3.png` (8 Nov). Pemilik memilih dari mockup: Segel dipasangkan menurut nomornya, tombol tahap diletakkan
di atas jalan pada peta, label "[1-1]" dihapus (pilihan B), dan tahap yang sedang dimainkan diberi bendera.

| Berkas di `Assets/Resources/Art` | Asal | Dipakai oleh |
|---|---|---|
| `map_1.png`, `map_2.png`, `map_3.png` (700 x 744) | Drive `UI/Map 1-3.png`, dipotong ke isi gambar, 13 px langit atas dibuang supaya perbandingannya 350 : 372 | `SpriteFactory.ActMap`, latar peta Portal |
| `map_tab_1.png` .. `map_tab_3.png` (184 x 120) | Potongan bagian atas peta yang sama, perbandingan 46 : 30 | `SpriteFactory.ActMapTab`, tab Babak 1-3 |
| `seal_Fajar.png`, `seal_Senja.png`, `seal_Purnama.png` (128 x 128) | Drive `Segel 1`, `Segel 2`, `Segel 3` | `SpriteFactory.SealStoneIcon`: Tas, Kubus, Panel Penguji |

Perubahan Portal (`UI/PortalScreen.cs`):

| Bagian | Sebelumnya | Sekarang |
|---|---|---|
| Letak simpul tahap | Satu jalur sinus untuk ketiga babak (`MapNodeUv(index)`) | Letak di atas jalan per babak (`SpriteFactory.MapNodeUv(babak, index)`, tabel `ArtMapNodeUv`); diterapkan ulang di `Refresh` setiap ganti babak |
| Label "[1-1]" | Tampil di kanan simpul | Objeknya tetap ada di scene tetapi dinonaktifkan |
| Tahap yang sedang dimainkan | Bendera kecil tanpa tulisan | Simpul +10 dengan cincin emas (`UISpriteFactory.MapNodeCurrent`), bendera merah berujung belah (`FlagCloth`) bertuliskan tahapnya, misalnya "1-6" |
| Arah bendera | Selalu ke kanan | Ke kanan, kecuali bila ke kiri lebih sedikit menutupi simpul lain atau tepi peta (`FlagClash`) |
| Syarat bendera | Babak dan tahap sama | Ditambah tingkat kesulitan yang dilihat harus sama dengan `Battle.Diff` |
| Simpul terkunci | Warna nonaktif tombol 65% tembus | Tidak tembus pandang (disabledColor alfa 1) agar terlihat di atas gambar |
| Nomor tab babak | Tinta gelap | Terang bergaris tepi gelap |

Objek scene baru: `Tulisan` di bawah setiap `Bendera1..10/Kain` (10 objek, lewat *Perbarui Kerangka Scene*, tanpa menaikkan versi).

### Hasil uji

- Pemeriksa otomatis lulus, termasuk pemeriksaan baru: gambar peta, tab, dan ikon Batu Segel dari Drive terpasang, serta
  simpul tiap babak di dalam bidang peta dan tidak saling menindih walau bercincin emas (sisa jarak 1,3 / 2,1 / 4,9).
- Uji play-mode: bendera tampil pada 1-6, 2-4, 3-9, dan 1-10 dengan tulisan yang benar; tidak tampil saat tingkat Sedang
  dilihat; untuk ke-30 tahap selalu ada sisi bendera yang tidak menutupi simpul lain. Tidak ada galat.
- Kedua build dibuat ulang di tempatnya dan dijalankan (gaya overlay 0x94000000).
- Buku Manual: hal. 9 (gambar Portal baru, penunjuk 3 dan 4 dipindah), hal. 12 (tiga ikon Batu Segel), hal. 14 (ikon Batu
  Segel Senja di gambar Kubus Jual). Teks manual tidak diubah.
- Draf skripsi 4.5: butir 33 dan 34 di 3.2.5 beserta Tabel 3.61-3.62 dan Gambar 3.87-3.90; bagian lain tidak diubah.

## 37. Proyek uji alfa: turun tingkat dan easter egg mudah (2026-12-06)

Sejak 2026-12-04 proyek ini (`Mini Bar Heroes uji alfa`) adalah salinan terpisah dari proyek utama, dengan simbol
`MBH_ALFA` di Player Settings, sehingga tombol Play di Editor memakai simpanan `minibarheroes_alfa.json` dan Panel
Penguji. Perubahan di bawah ini hanya ada di proyek uji alfa; proyek utama tidak berubah.

Permintaan pemilik game:

| Bagian | Sebelumnya | Sekarang (uji alfa) |
|---|---|---|
| Panel Penguji, Tingkat pahlawan | +1, +5, Tk 40; hanya saat Mode Uji | -5, -1, +1, +5, Tk 40; bisa tanpa Mode Uji dan langsung tersimpan di simpanan yang sedang dipakai |
| Batu Segel GameDev | Jatuh 0,35% per musuh di tahap 3-3 Sulit | Jatuh saat simpul 3-3 di peta Portal tingkat Sulit diklik cepat 3 kali (jeda antarklik paling lama 0,4 detik); tahapnya harus sudah terbuka; sekali saja |
| Klik biasa simpul 3-3 Sulit | Langsung memulai tahap | Tetap memulai tahap, setelah jeda 0,4 detik selama batunya belum didapat |
| Jendela Temuan Rahasia | Tidak menjelaskan easter egg | "Kamu menemukan easter egg!": batu ini easter egg dari game Mini Bar Heroes dan tidak dapat dijual |
| Keterangan batu sebelum Mr Rius kalah | Seperti Batu Segel biasa | Easter egg, membuka Portal Rahasia, tidak dapat dijual |
| Setelah Mr Rius kalah | Batu tetap bernama Batu Segel GameDev | Menjadi **Penghargaan GameDev UNTAR**: ikon medali (cincin emas, pita hijau) `Resources/Art/award_gamedev.png`, keterangan kenang-kenangan dari GameDev UNTAR, tetap tidak bisa dijual |
| Kekuatan Mr Rius | 2x bos Babak 3 Sulit | Tetap |

Berkas yang diubah: `Penguji/Penguji.cs`, `Penguji/PanelPenguji.cs`, `UI/PortalScreen.cs`, `UI/RahasiaScreen.cs`,
`UI/HeroScreen.cs`, `UI/UIKit.cs`, `Presentation/SpriteFactory.cs`, `Core/ItemInstance.cs` (isian `penghargaan`),
`Core/PlayerProfile.cs` (`RapikanRahasia` menyelaraskan `penghargaan` dengan `mrRiusKalah`), `Core/GameDatabase.cs`,
`Core/GameConfig.cs` (`KlikRahasia`, `JedaKlikRahasia`; peluang jatuh acak dihapus), `Battle/BattleManager.cs`, dan
pemeriksa otomatis. Objek scene baru lewat *Perbarui Kerangka Scene*: `Btn_-5`, `Btn_-1` pada setiap baris tingkat dan
`InfoTanpaModeUji` pada kartu Tingkat pahlawan.

### Hasil uji

- Pemeriksa otomatis lulus, termasuk pemeriksaan baru: klik rahasia 3 kali, gambar `award_gamedev`, keterangan batu
  sebelum dan sesudah Mr Rius kalah, nama Penghargaan GameDev UNTAR, dan pengalaman awal setiap tingkat 1-40.
- Uji play-mode (simpanan dialihkan ke berkas uji, simpanan asli dicek md5): tingkat turun 38 ke 33 dan 40 ke 39 tanpa
  Mode Uji; satu klik simpul 3-3 Sulit memulai tahap 3-3 Sulit tanpa batu; klik cepat 3 kali menjatuhkan batu dan
  membuka Temuan Rahasia tanpa memulai tahap; setelah Mr Rius kalah batunya menjadi Penghargaan GameDev UNTAR. Tidak ada
  galat. Pratinjau: `GAME SKRIPSI/_shots/uji_alfa_easter_egg`.
- Build `Game prototype/mini bar heroes 2026-10-21 uji alfa` dibuat ulang dari proyek ini, dan
  `mini bar heroes terupdate alfa.zip` dibuat ulang dari folder build tersebut.
