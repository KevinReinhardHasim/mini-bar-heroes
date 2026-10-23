Letakkan sprite asli (PNG, Texture Type: Sprite) di folder ini.
Nama berkas harus sama dengan nama kunci pada SpriteFactory.

Aset "War of Batavia" karya Kevin Tanudjaja yang sudah terpasang:

  hero_Tanker (Kapitan Jonker), hero_Warrior (Sultan Ageng), hero_Thrower (Sultan Agung)
  hero_<Kelas>_walk_0/1, hero_<Kelas>_attack_0/1, potret_<Kelas>
  enemy_Melee_d1, enemy_Ranged_d1 (+ _walk_N, _attack_N)
  boss_1, boss_2 (+ _attack_N, _ultimate_N)
  proj_spear, fx_tebasan_Warrior, skill_<id skill>
  equip_Senjata_<Kelas>_1..5, equip_<Slot>_1..5, gem_<Batu Magis>_1..5
  chest_Biasa, chest_Bos, ui_emas, ui_pengalaman, logo_utama, logo_mbh
  bg_1_langit_kosong .. bg_3_langit_kosong, floor_1 .. floor_3

Frame karakter menghadap kanan dan berpivot di tengah kaki. Babak yang belum
punya gambar musuh atau bos sendiri meminjam gambar babak 1. Berkas yang tidak
ada diganti sprite placeholder buatan kode.
Daftar lengkap ada pada PANDUAN_MINI_BAR_HEROES.md bagian 5 dan 26.
