# Master Level Design Context — *Poly & Olly: The Missing Pages* (Chapter 1–5)

Dokumen ini menyimpan konteks induk **alur geografis, naratif, transisi lingkungan, kurikulum matematika, serta struktur scene & builder** untuk seluruh 5 chapter agar konsisten di sepanjang pengembangan.

---

## 1. Alur Besar Geografis & Naratif Dunia Kertas (`Vertical V-Shape Arc`)

Perjalanan Poly dan Olly membentuk lintasan **turun dari langit rendah ke permukaan bumi, melintasi daratan hingga kaki pegunungan, mendaki dataran tinggi berkabut, lalu melambung kembali ke puncak langit tertinggi**:

```text
[Ch. 1: Langit Rendah] ──(Meluncur / Turun ke Daratan)──> [Ch. 2: Lembah Salju & Pesisir Es (Tearaway Snow)]
                                                                    │
                                                            (Aliran Es Mencair ke Ngarai Kering)
                                                                    ▼
[Ch. 5: Benteng Awan & Puncak Kertas] <──(Pelontar Angin / Menara)── [Ch. 4: Dataran Tinggi Berkabut] <──(Mendaki Kaki Pegunungan)── [Ch. 3: Ngarai Kering & Reruntuhan Gurun]
```

> **Prinsip Transisi Visual:** Setiap perpindahan chapter wajib memiliki transisi lingkungan yang masuk akal secara geografis dan menghadirkan palet visual yang kontras dari chapter sebelumnya.

---

## 2. Rincian Per Chapter (Naratif, Biome, Gameplay & Implementasi)

### Chapter 1 — *Floating Island* (Pulau Melayang Awal / Langit Rendah)
* **Posisi Geografis & Alur:** Titik awal petualangan di gugusan pulau melayang rendah di atas lautan awan tipis. Di awal chapter, Poly dan Olly terpisah di dua gua tutorial sebelum bertemu di `ReunionGate_Section`, menuntaskan pulau-pulau petualangan dan puzzle, lalu dari gerbang akhir mereka **meluncur/turun menuju daratan utama** (Chapter 2).
* **Suasana & Visual Target:** Senja ajaib (*sunset twilight*) dengan langit indigo-violet berbintang, nebula cyan, awan kumulus bervolume keemasan, kabut awan bawah horizon, pulau kertas hijau rimbun, air terjun & lentera kunang-kunang HDR.
* **Kurikulum Matematika:** **Pengenalan Bangun Datar** (Sifat, jumlah sisi/sudut, bentuk geometri 2D via Monumen Belajar & *Glass Bridge* batu pahatan).
* **Gameplay & Struktur Teknis:**
  * Scene: `Assets/Scenes/SC_Chapter1-Revisi.unity`
  * Arsitektur Level: Gua Tutorial (`Intro_JungleCaves`) + `ReunionGate_Section` + 5 Zona Adventure (`Zone_Adventure_01..05` lengkap dengan pendulum, seesaw, trampolin 4-kaki, orb telekinesis, kipas angin + *WindFan_Ribbons*, batu bergeser) + 4 *Stage Puzzle* (`Stage_Puzzle_01..04`, 2 jembatan paralel berubin batu *Stone-Glass*, tembok pemisah tengah, & plakat soal).
  * Kemampuan Pemain: Poly (`Size Shifting` Small/Normal/Large + `Double Jump`), Olly (`Telekinesis` + `Double Jump`), serta `Ground Slam`.
  * Builder & Skrip Terkait: `Chapter1RevisiBuilder.cs`, `Chapter1MechanicsBlenderAssembler.cs`, `Chapter1DreamyAtmosphereBuilder.cs`, `Chapter1PuzzleStoneThemeBuilder.cs`, `Assets/Scripts/Chapter1/*`.

---

### Chapter 2 — *Snowy Paper Valley & Frost Plains* (Lembah Salju & Pesisir Es Kertas)
* **Posisi Geografis & Alur:** **Titik pendaratan pertama di permukaan daratan (*mainland*)** setelah meluncur dari pulau melayang Chapter 1. Lembah salju luas berselimut kertas putih dingin dengan teluk & sungai es biru-pirus, zona adventure berbelok-belok panjang, serta zona akhir (*Frost-Melt Canyon*) tempat salju menipis mencair menuju bebatuan ngarai Chapter 3.
* **Suasana & Visual Target (*Tearaway Unfolded Snow Style*):** Langit senja musim dingin *lavender-periwinkle* berkabut ungu-indigo, lantai dek salju putih kontras (*folded paper flaps* & bercak es pirus), tebing karton bertingkat ungu-slate, pinus kerucut bertudung salju, pohon ranting siluet gelap, awan gulung silinder, pita angin ungu, serta lentera ranting kayu bercahaya oranye hangat sebagai penuntun jalan.
* **Kurikulum Matematika:** **Pengenalan Bangun Ruang 3D** (Kubus, Balok, Bola, Kerucut, Tabung, Prisma, Limas — mencocokkan nama & bentuk bangun ruang tanpa Torus).
* **Gameplay & Struktur Teknis (Saat Ini di Project):**
  * Scene: `Assets/Scenes/SC_Chapter2-Revisi.unity`
  * Mekanik Utama Terimplementasi: *Capsule Ride* 3-Fase (`Frost Breeze`, `Glacial River Skimmer`, `Twin Frost Canyon` 3D Roller-Coaster) dengan rel 3-lajur, deret gerbang bangun ruang (`isStaticLockedGate`), tombol *ShapePressureButton* berlabel lantai di Stasiun A–D, Fase 3 rel ganda 8 Q&A bangun ruang, *Randomize on Crash*, plus 4 Adventure Zones co-op berkelok dengan *Snow Keep* relief segitiga, *FrostWheel Seesaw*, *IceSpring Trampoline*, *Glacier WindGeyser*, *Snow Sled Raft*, *Pearl & IceSocket*, *Ice Pendulum Arch*, dan *Blizzard Wind Beacon*.
  * Kit & Builder Terkait: `Tools/Blender/build_ch2_snow_valley.py`, `Assets/TearawaySnowKit/`, `Chapter2SnowValleyBuilder.cs`, `Chapter2SnowDressingBuilder.cs`, `Chapter2SnowAtmosphereBuilder.cs`, `Assets/Scripts/Chapter2/*`, `Assets/Scripts/Chapter3/CapsuleRide/*`.

---

### Chapter 3 — *Arid Canyon & Desert Ruins* (Ngarai Kering & Reruntuhan Gurun)
* **Posisi Geografis & Alur:** Mengikuti jalur daratan yang makin tandus ke pedalaman menuju **tebing-tebing batu ngarai kering dan reruntuhan kuno** tempat halaman buku berikutnya tersimpan. Ngarai ini sekaligus menjadi **kaki pegunungan** sebelum pendakian ke Chapter 4.
* **Suasana & Visual Target:** Panas, kering, berdebu keemasan/terakota/batu pasir ngarai (*canyon* & reruntuhan kuno), bayangan tebing tajam, cahaya matahari gurun yang kontras sebelum kabut sejuk hutan dataran tinggi di Chapter 4.
* **Kurikulum Matematika:** **Jaring-Jaring Bangun Ruang** (Membentuk/melipat jaring 2D menjadi bangun ruang 3D: Balok `2.0x2.0x3.6`, Tabung, Kerucut, Prisma, Kubus, Limas).
* **Gameplay & Struktur Teknis (Saat Ini di Project):**
  * Scene: `Assets/Scenes/SC_Chapter3-Revisi.unity`
  * Mekanik Utama Terimplementasi: 3 Fase `NetBuildPhaseController` (Fase 1 merakit Tangga, Fase 2 merakit Jembatan, Fase 3 merakit Istana Kerajaan + *NetFolding* / *FactoryCrane* / *HouseAssembly*, platform `Platform_Phase1..3`, serta skrip `Assets/Scripts/Chapter3/*`).
  * Builder & Skrip Terkait: `Chapter3RevisiBuilder.cs`, `Chapter3SceneRefurbisher.cs`, `Assets/Scripts/Chapter3/*`.
  * *Catatan Penyelarasan:* Arsitektur visual & lingkungan `SC_Chapter3-Revisi.unity` nantinya diarahkan agar bernuansa **Ngarai Kering, Tebing Batu, & Reruntuhan Gurun di Kaki Pegunungan** alih-alih pulau mengambang hijau generik.

---

### Chapter 4 — *Misty Highland & Ancient Forest* (Dataran Tinggi Berkabut & Hutan Purba)
* **Posisi Geografis & Alur:** **Mendaki dari kaki ngarai (Chapter 3) menuju dataran tinggi yang rimbun dan berkabut tebal.** Di puncak hutan purba ini terdapat **menara atau pelontar angin purba** (serta terowongan/portal puncak) yang menghubungkan daratan ke lapisan langit tertinggi di Chapter 5.
* **Suasana & Visual Target:** Sejuk, hijau lumut gelap-emerald, pepohonan purba tinggi, batu berlumut, kabut volumetrik tebal di antara lembah & kanopi hutan, lentera hangat misterius di tengah kabut (*misty highland* yang kontras tajam dengan gurun kering Chapter 3).
* **Kurikulum Matematika:** **Keliling & Luas Bangun Datar** (Persegi & Persegi Panjang acak berpagar via Keypad di Fase 1, Lingkaran/Sumur `r=7, K=44, L=154` di Fase 2, Segitiga Siku-Siku & Sama Kaki / Kolam Ikan di Fase 3 — dengan papan tulis kalkulator & grid kertas buku catatan).
* **Gameplay & Struktur Teknis (Saat Ini di Project):**
  * Scene: `Assets/Scenes/SC_Chapter4-Revisi.unity`
  * Mekanik Utama Terimplementasi: 3 Fase `Chapter4PhaseController` (Fase 1 `Persegi & Persegi Panjang` acak + keypad 0–9/Hapus/Enter + kebun; Fase 2 `Membangun Sumur` melingkar; Fase 3 `Kolam Ikan Segitiga` + pompa air & terowongan gerbang ke Chapter 5), plus modul `Floor2Tower`, `CoopChain`, `RisingGrid`, `UfoHumanCannon` di `Assets/Scripts/Chapter4/*`.
  * Builder & Skrip Terkait: `Chapter4RevisiBuilder.cs`, `Chapter4PrinterSetup.cs`, `RedesignCoopSliderAndDeepPool.cs`, `Assets/Scripts/Chapter4/*`.
  * *Catatan Penyelarasan:* Lingkungan `SC_Chapter4-Revisi.unity` diarahkan untuk memperkuat atmosfer **Dataran Tinggi Rimbun & Hutan Purba Berkabut Tebal** dengan pelontar angin / menara purba penghubung menuju langit Chapter 5.

---

### Chapter 5 — *Cloud Citadel / Origami Peak* (Benteng Awan & Puncak Kertas)
* **Posisi Geografis & Alur:** **Klimaks perjalanan kembali berada di ketinggian ekstrem** — sebuah istana / benteng kertas raksasa di atas lautan awan tempat seluruh halaman buku geometri yang hilang disatukan kembali.
* **Suasana & Visual Target:** Megah, epik, cerah bercahaya keemasan-biru di atas lautan awan putih-perak yang luas, struktur origami & benteng kertas kolosal, rasa puncak tertinggi dunia (*sky citadel finale*).
* **Kurikulum Matematika:** **Luas Permukaan & Volume Bangun Ruang 3D** (Fase 1 Kubus: Rumah Merpati Pos `Lp = 6s², V = s³`; Fase 2 Prisma Segitiga Siku-Siku: Bak Penampung Sekam Angin `Lp = 2×L_alas + K_alas×tp, V = ½×a×b×tp`; Fase 3 Tabung: Silo Kincir Utama `Lp = 2πr(r+t), V = πr²t` + Gerbang Mekanis & Sobekan Kertas Keramat).
* **Gameplay & Struktur Teknis (Saat Ini di Project):**
  * Scene: `Assets/Scenes/SC_Chapter5-Revisi.unity`
  * Mekanik Utama Terimplementasi: 3 Pulau menanjak (`PigeonHouse_Cube`, `CampingTent_Prism`/Sekam Angin, `WindmillTower_Cylinder`/Silo Utama), `GiantPapercraft_Tree`, `CardboardVacuum_Machine` (*VacuumFinale*), `UfoBossController`, keypad papan tulis 3D.
  * Builder & Skrip Terkait: `Chapter5RevisiBuilder.cs`, `Chapter5PolishPreviewWindow.cs`, `BatteryTerminalSetup.cs`, `Assets/Scripts/Chapter5/*`.
  * *Catatan Penyelarasan:* Nuansa bukit kincir di atas lautan awan diperkuat menjadi **Benteng Awan & Puncak Kertas Raksasa** sebagai klimaks penyatuan seluruh halaman buku.

---

## 3. Aturan Konsistensi untuk Setiap Perubahan Level di Masa Depan
1. **Jaga Transisi Masuk & Keluar Antar Chapter:**
   - Akhir Ch. 1 (`langit rendah`) -> meluncur turun ke daratan awal Ch. 2.
   - Akhir Ch. 2 (`lembah salju & pesisir es`) -> aliran es mencair (*Frost-Melt*) menuju wilayah gersang Ch. 3.
   - Akhir Ch. 3 (`ngarai gurun/kaki gunung`) -> mendaki tebing menuju hutan tinggi Ch. 4.
   - Akhir Ch. 4 (`hutan tinggi berkabut`) -> menara/pelontar angin purba melambung ke Ch. 5.
   - Akhir Ch. 5 (`benteng awan/puncak kertas`) -> klimaks penyatuan seluruh halaman buku.
2. **Jangan Mengubah Logika Soal/Kurikulum Matematika Tanpa Persetujuan User:** Mekanik matematika per chapter (`Ch.1` Bangun Datar, `Ch.2` Bangun Ruang, `Ch.3` Jaring-Jaring, `Ch.4` Keliling & Luas 2D, `Ch.5` Luas Permukaan & Volume 3D) harus tetap terjaga saat melakukan *polish* visual maupun *redesign* biome.
