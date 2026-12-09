# Mini Bar Heroes

**Game idle auto-battler yang berjalan sebagai overlay transparan di atas taskbar Windows.**
Dibuat dengan Unity 6 (6000.3.20f1) dan C# sebagai program skripsi S1 Teknik Informatika,
Fakultas Teknologi Informasi, Universitas Tarumanagara.

| | |
|---|---|
| **Penyusun** | Kevin Reinhard M. Hasim |
| **NPM** | 535230132 |
| **Program studi** | Teknik Informatika, FTI Universitas Tarumanagara |
| **Mesin permainan** | Unity 6000.3.20f1 (C#) |
| **Platform** | Windows 10 / 11 (64-bit) |
| **Versi program** | 1.1 |

![Pita arena](docs/arena.png)

*Pita arena. Pada build Windows langitnya benar-benar tembus pandang, sehingga desktop terlihat di belakang pahlawan.*

---

## Daftar isi

1. [Tentang permainan](#tentang-permainan)
2. [Isi repositori](#isi-repositori)
3. [Spesifikasi minimum](#spesifikasi-minimum)
4. [Cara instalasi (pemain)](#cara-instalasi-pemain)
5. [Cara menjalankan dari kode sumber (Unity)](#cara-menjalankan-dari-kode-sumber-unity)
6. [Cara membangun build Windows](#cara-membangun-build-windows)
7. [Manual program](#manual-program)
8. [Panel Penguji](#panel-penguji)
9. [Struktur kode](#struktur-kode)
10. [Pemeriksaan otomatis](#pemeriksaan-otomatis)
11. [English summary](#english-summary)

---

## Tentang permainan

Mini Bar Heroes menempatkan tiga pahlawan bertema sejarah Nusantara pada sebuah pita sempit di
atas taskbar. Pertarungan berjalan otomatis sementara pemain tetap bekerja di aplikasi lain:
jendela permainan tembus pandang per piksel, dan klik diteruskan ke aplikasi di belakangnya
ketika kursor berada di luar area permainan.

Isi permainan:

- **Tiga pahlawan** dengan peran berbeda: Kapitan Jonker (garda depan), Sultan Agung (serangan
  jarak jauh), dan Sultan Ageng (serangan jarak dekat). Tingkat maksimum 40, masing-masing punya
  kemampuan otomatis.
- **Portal**: 3 babak x 10 tahap x 3 tingkat kesulitan (Mudah, Sedang, Sulit). Tahap ke-10 tiap
  babak berisi bos: Jan Pieterszoon Coen, François Tack, dan Johannes Camphuys.
- **Perlengkapan**: 5 slot per pahlawan (senjata, pelindung kepala, baju, sarung tangan, sepatu),
  masing-masing dengan 2 lubang Batu Magis.
- **Kubus**: Penggabungan, Peleburan, Penyematan, dan Pelepasan Batu Magis.
- **Tas** 150 petak dengan tumpukan maksimal 5 barang per petak.
- **Hadiah Saat Ditinggal**, Formasi barisan, Ensiklopedia, Panduan singkat, dan pengaturan
  ketebalan serta skala tampilan.
- **Jendela overlay**: borderless, selalu di atas, tembus pandang per piksel lewat komposisi DWM,
  tembus klik, dapat diseret, dan posisinya diingat.

Seluruh angka keseimbangan (status pahlawan, musuh, bos, peluang jatuhan, biaya Kubus) diambil
dari tabel pada dokumen skripsi; setiap konstanta pada kode mencantumkan nomor tabelnya.

| Jendela Pahlawan dan Status | Jendela Pahlawan dan Portal |
|---|---|
| ![Jendela Pahlawan dan Status](docs/menu-status.png) | ![Jendela Pahlawan dan Portal](docs/menu-portal.png) |

---

## Isi repositori

| Berkas / folder | Isi |
|---|---|
| `Assets/` | Seluruh kode sumber C#, scene, dan aset permainan |
| `Packages/`, `ProjectSettings/` | Konfigurasi proyek Unity |
| `docs/buku_manual/` | **Buku Manual** program (PDF) beserta gambarnya |
| `PANDUAN_MINI_BAR_HEROES.md` | Panduan implementasi: setiap keputusan teknis dan revisi, 37 bagian |
| `README.md` | Berkas ini: ikhtisar, instalasi, dan cara menjalankan |

Berkas hasil build (folder `Library/`, `Temp/`, `Build/`) sengaja tidak disertakan karena dibuat
ulang oleh Unity. Game siap main tersedia pada halaman
[Releases](https://github.com/KevinReinhardHasim/mini-bar-heroes/releases).

---

## Spesifikasi minimum

| Bagian | Kebutuhan |
|---|---|
| Sistem operasi | Windows 10 atau 11, 64-bit |
| Grafis | Mendukung **DirectX 11** (dipakai agar jendela dapat tembus pandang) |
| Ruang penyimpanan | Sekitar 200 MB setelah diekstrak |
| Layar | Cukup untuk jendela permainan: 1220 x 774 piksel pada skala 2x. Skala 1,5x memakai 1037 x 658 dan skala 1x memakai 854 x 542, dapat diganti di Pengaturan |

Permainan tidak memerlukan pemasangan, sambungan internet, maupun hak administrator.
Untuk membuka kode sumbernya diperlukan **Unity 6000.3.20f1**.

---

## Cara instalasi (pemain)

Langkah bergambar ada pada Buku Manual, bagian *Instalasi*
(`docs/buku_manual/Buku_Manual_Mini_Bar_Heroes.pdf`).

1. Buka halaman [Releases](https://github.com/KevinReinhardHasim/mini-bar-heroes/releases) pada
   repositori ini.
2. Unduh berkas **`MiniBarHeroes-Windows.zip`** pada rilis terbaru.
3. Klik kanan berkas itu lalu pilih **Extract All** (atau ekstrak dengan WinRAR/7-Zip) ke folder
   mana pun, misalnya `C:\Games\Mini Bar Heroes`.
4. Buka folder hasil ekstrak, lalu jalankan **`Mini Bar Heroes.exe`**.
5. Bila Windows menampilkan peringatan **SmartScreen** ("Windows protected your PC"), klik
   **More info** lalu **Run anyway**. Peringatan itu muncul karena aplikasinya belum
   bertanda tangan digital berbayar, bukan karena berisi program berbahaya.
6. Permainan muncul sebagai pita di sudut kanan bawah layar, tepat di atas taskbar.

Permainan tidak perlu dipasang ke sistem: cukup diekstrak dan dijalankan. Untuk menghapusnya,
hapus foldernya.

**Tempat berkas simpanan.** Kemajuan permainan disimpan di
`%USERPROFILE%\AppData\LocalLow\Universitas Tarumanagara\Mini Bar Heroes\minibarheroes_save.json`.
Menghapus berkas itu mengembalikan permainan ke keadaan awal.

**Menutup permainan.** Klik kanan ikon permainan pada taskbar lalu pilih Close, tekan Alt+F4,
atau buka Pengaturan di dalam permainan lalu pilih Keluar.

---

## Cara menjalankan dari kode sumber (Unity)

1. Pasang **Unity Hub** dan **Unity 6000.3.20f1** (modul *Windows Build Support*).
2. Unduh repositori ini: tombol **Code > Download ZIP**, atau
   ```
   git clone https://github.com/KevinReinhardHasim/mini-bar-heroes.git
   ```
3. Pada Unity Hub pilih **Add > Add project from disk**, lalu arahkan ke folder hasil unduhan.
4. Buka proyeknya. Impor pertama memakan waktu beberapa menit karena Unity menyusun ulang
   folder `Library/`.
5. Buka scene **`Assets/Scenes/MiniBarHeroes.unity`**.
6. Pada jendela **Game**, pilih resolusi **1220 x 774** (tambahkan lewat tombol `+` bila belum
   ada). Pita arena selebar 690 piksel digambar pada 174 piksel paling bawah, sisanya ruang
   jendela menu.
7. Tekan **Play**.

Di dalam Editor jendela permainan tidak tembus pandang; transparansi, tembus klik, dan
penempelan di atas taskbar hanya berlaku pada build Windows.

---

## Cara membangun build Windows

1. **File > Build Settings**, pastikan platform **Windows** terpilih dan scene
   `Assets/Scenes/MiniBarHeroes.unity` berada paling atas pada daftar.
2. Tekan **Build**, lalu pilih folder keluaran kosong.
3. Hasilnya berisi `Mini Bar Heroes.exe` beserta folder `Mini Bar Heroes_Data`. Seluruh isi folder
   harus disalin bersama-sama agar permainan dapat berjalan.

---

## Manual program

Buku Manual lengkap dengan gambar ada pada
**[`docs/buku_manual/Buku_Manual_Mini_Bar_Heroes.pdf`](docs/buku_manual/Buku_Manual_Mini_Bar_Heroes.pdf)**.
Isinya mencakup instalasi bergambar, penjelasan setiap jendela (Pahlawan, Status, Portal, Kubus,
Formasi, Ensiklopedia, Pengaturan), daftar pahlawan, musuh, bos, Batu Magis, serta cara bermain.

Penjelasan teknis untuk pengembang ada pada
[`PANDUAN_MINI_BAR_HEROES.md`](PANDUAN_MINI_BAR_HEROES.md): 37 bagian berisi keputusan rancangan,
rumus, tata letak, dan catatan tiap revisi.

---

## Panel Penguji

Permainan menyertakan **Panel Penguji**, alat bantu pengujian yang dipakai saat uji alfa bersama
dosen dan penguji: menyalakan Mode Uji (memakai berkas simpanan terpisah supaya kemajuan asli
tidak tersentuh), melompat ke tahap tertentu, mengatur kecepatan pertarungan, serta menambah Emas
dan barang untuk memperagakan fitur tanpa harus bermain dari awal.

Panel dibuka lewat chip **Penguji** pada pita arena. Seluruh kodenya berada pada
`Assets/Scripts/MiniBarHeroes/Penguji/` dengan empat titik sambung bertanda `[Penguji]` di luar
folder itu. Untuk membangun versi tanpa panel ini, tambahkan simbol **`MBH_RILIS`** pada
*Project Settings > Player > Scripting Define Symbols*, lalu bangun ulang kerangka scene.

---

## Struktur kode

Sekitar 20.000 baris C# pada 56 berkas:

```
Assets/Scripts/MiniBarHeroes/
  Core/          keadaan permainan, konfigurasi, basis data, jatuhan, simpanan
  Battle/        unit, rumus damage, proyektil, pengendali pertarungan
  Presentation/  tampilan arena, audio, sprite prosedural
  Platform/      jendela overlay Windows, registry startup, masukan
  UI/            seluruh jendela menu dan kit antarmuka
  Penguji/       Panel Penguji untuk uji alfa
Assets/Editor/   pembangun kerangka scene dan pemeriksa otomatis
Assets/Resources/ aset gambar, suara, dan berkas kisah
```

Kerangka antarmuka ditulis sebagai objek sungguhan ke dalam scene oleh
`MiniBarHeroesSceneBuilder`, lalu dicocokkan kembali lewat nama objek saat permainan berjalan.

---

## Pemeriksaan otomatis

Repositori ini memuat pemeriksa yang membandingkan nilai pada kode dengan tabel dokumen skripsi
dan memeriksa kerangka scene. Jalankan tanpa membuka Unity:

```
"C:\Program Files\Unity\Hub\Editor\6000.3.20f1\Editor\Unity.exe" -batchmode -nographics -quit ^
  -projectPath "<folder proyek>" -executeMethod MiniBarHeroesValidator.Validate -logFile hasil.log
```

Pemeriksaan dinyatakan lulus bila berkas log memuat baris `[MBH] SEMUA PEMERIKSAAN LULUS.`

---

## English summary

Mini Bar Heroes is an idle auto-battler that lives **on top of the Windows desktop**: a borderless,
always-on-top, per-pixel transparent strip sitting right above the taskbar, where a party of pixel
heroes fights waves of enemies and bosses while you keep working. Built in **Unity 6
(6000.3.20f1)** with C# as my undergraduate thesis project.

- **Desktop overlay window.** Per-pixel transparency through DWM composition, click-through decided
  per pixel under the cursor (`WS_EX_TRANSPARENT`), draggable strip with a persisted position. See
  `Assets/Scripts/MiniBarHeroes/Platform/TaskbarOverlay.cs`.
- **Game systems.** Three hero classes, Portal stages across three difficulties, equipment with gem
  sockets, Cube crafting, loot tables, an encyclopedia, offline rewards, and a save system.
- **Data-driven balance.** Every balance constant cites the thesis table it comes from
  (`Core/GameConfig.cs`, `Core/GameDatabase.cs`, `Battle/DamageMath.cs`).
- **Editor tooling.** A scene builder writes the whole object tree into the scene, and a batchmode
  validator checks it headlessly (`Assets/Editor/`).
- **Code size.** About 20k lines of C# across Core, Battle, Presentation, Platform, UI, and the
  tester panel.

Ready-to-play Windows builds are on the
[Releases](https://github.com/KevinReinhardHasim/mini-bar-heroes/releases) page; the Indonesian
implementation guide is [PANDUAN_MINI_BAR_HEROES.md](PANDUAN_MINI_BAR_HEROES.md).

---

## Penulis

Kevin Reinhard M. Hasim · [GitHub](https://github.com/KevinReinhardHasim) ·
[LinkedIn](https://www.linkedin.com/in/kevinreinhardmhasim/) ·
[Portofolio](https://kevinreinhardhasim.github.io)

Aset "War of Batavia" digambar oleh Kevin Tanudjaja. Program dan dokumen ini disusun untuk
keperluan skripsi di Universitas Tarumanagara.
