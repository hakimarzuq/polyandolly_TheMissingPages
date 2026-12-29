# Ringkasan Eksekutif Proyek — Bahan Penyusunan Laporan, Jurnal & Skripsi

Dokumen ini menjadi titik awal (*onboarding context*) untuk sesi penulisan **Laporan, Jurnal Ilmiah, dan Skripsi** game ***Poly & Olly: The Missing Pages***. Seluruh detail histori percakapan dari sesi pengembangan utama tersimpan di [`Docs/ARSIP_PERCAKAPAN_SESI_PENGEMBANGAN.md`](ARSIP_PERCAKAPAN_SESI_PENGEMBANGAN.md).

---

## 1. Identitas & Spesifikasi Proyek
- **Judul Game**: *Poly & Olly: The Missing Pages*
- **Genre & Mode**: 3D Puzzle-Platformer Edukasi Matematika, *2-Player Local Co-Op Split-Screen*
- **Engine & Pipeline**: Unity `6000.6.4f1`, Universal Render Pipeline (URP Forward+ + GPU Resident Drawer & GPU Occlusion Culling), Unity Input System (Keyboard Dual Profile WASD/Arrows & Dual Gamepad), TextMeshPro (Font *Fredoka*)
- **Aset 3D & UI**: Gaya visual *Tearaway / Papercraft* — `43` file `.blend` & `80` skrip Python Blender (`Tools/`), shader kustom `PolyAndOlly/*` (`Cardboard_Triplanar`, `Tearaway_JunglePaper`, `Ch2/3/4_WindSwayLit`, `DreamyIslandSkybox`), serta UI kertas/kartu *Figcraft*
- **Skala Codebase**: `426` skrip C# (`331` skrip runtime, `95` skrip editor/level builder)
- **Status Scene Lengkap (`EditorBuildSettings` & `Assets/Scenes/`)**:
  - **Aktif di Build (`enabled: 1`)**:
    - `0` — `Assets/Scenes/SC_MainMenu.unity` (UI Menu Utama & Lobby)
    - `1` — `Assets/Scenes/SC_MainMenu_Backdrop3D.unity` (Latar 3D diorama 4 bioma: Tropis, Gurun, Salju, Kastil)
    - `2` — `Assets/Scenes/SC_Chapter1-Revisi.unity` (Chapter 1 — Langit Rendah / Pulau Melayang Tropis)
    - `3` — `Assets/Scenes/SC_Chapter2-Revisi.unity` (Chapter 2 — Lembah Salju & Goa Es Orthogonal)
    - `4` — `Assets/Scenes/SC_Chapter3-Revisi.unity` (Chapter 3 — Ngarai Kering & Reruntuhan Gurun + Pabrik Jaring-Jaring)
    - `5` — `Assets/Scenes/SC_Chapter4-Revisi.unity` (Chapter 4 — Dataran Tinggi Berkabut, Katapel Udara & Kastil Kerajaan Terbang; menggabungkan fase akhir Chapter 5)
  - **Nonaktif di Build (`enabled: 0`)**:
    - `Assets/Scenes/SC_Chapter5-Revisi.unity` (Konten & mekanik fase 2–3 telah digabung ke `SC_Chapter4-Revisi.unity`)
  - **Tidak Masuk Build (Legacy / Prototipe / Showcase)**:
    - `Assets/Scenes/CharacterSelectScene.unity`, `Assets/Scenes/LocalLobbyPrototype.unity`, `Assets/Scenes/SampleScene.unity`, `Assets/Scenes/TearawayJungleKit_Showcase.unity`

---

## 2. Kurikulum Matematika & Mekanik Co-Op
- **Karakter**:
  - **Poly**: *Size Shifting* (Small / Normal / Large) + *Double Jump* + *Ground Slam*
  - **Olly**: *Telekinesis* (angkat & pasang objek/blok) + *Double Jump* + *Ground Slam*
- **Materi Pembelajaran per Chapter**:
  - **Chapter 1**: Pengenalan **Bangun Datar** (sisi, sudut, sifat bangun 2D via Monumen & *Glass Bridge*)
  - **Chapter 2**: Pengenalan **Bangun Ruang 3D** (Kubus, Balok, Bola, Kerucut, Tabung, Prisma, Limas melalui *Capsule Coaster Ride* 3-fase & gerbang soal)
  - **Chapter 3**: **Jaring-Jaring Bangun Ruang** (*Net Folding Minigame* dengan garis lipatan, *Assembly* jembatan & rumah/istana dari jaring bangun ruang)
  - **Chapter 4 (gabungan Ch.4 & Ch.5)**: **Keliling, Luas Permukaan & Volume Bangun Ruang** terapan (Fase 1: Penutup Sumur & Pompa Taman Bunga; Fase 2: Jembatan Tertutup Prisma Segitiga + mini guide model; Fase 3: Katapel Pneumatik — Volume Kubus Pemberat, Luas Permukaan Balok Lengan, Luas Permukaan Bola Kapsul; Fase 4: Kincir Angin / Vacuum Penyelamat Kertas Keramat di Kastil)
- **NPC Pemandu (*Mr. Kalkulator*) & Sistem UI**:
  - Standarisasi kontrol & isolasi tombol `[X]` gamepad agar tidak bentrok dengan *Size Shifting* Poly maupun *puzzle*.
  - Navigasi linear tanpa jalan buntu antara Dialog dan Kartu Materi Belajar, serta sinkronisasi *Study Journal* sesuai progres kertas/materi yang sudah didapat.

---

## 3. Kronologi Evolusi Teknis Utama (22 Okt 2026 – 29 Des 2026)
1. **Desain Level & Integrasi Gameplay (`Ch.1 – Ch.5`)**:
   - Penyusunan *Master Level Design Context* (`Docs/LEVEL_DESIGN_CONTEXT.md`).
   - Overhaul Chapter 2 (*Snow Valley Orthogonal Kit*, `Docs/PRD_CHAPTER2_SNOW_VALLEY_OVERHAUL.md`) mengadaptasi pola belokan orthogonal 90° terinspirasi Chapter 1 & 3, *Capsule Ride* 3-fase, Goa Es dengan *FallingIcicle*, dan *RollingSnowball* berbasis jarak audio.
   - Integrasi Chapter 4 & 5 ke `SC_Chapter4-Revisi` termasuk mekanik Katapel Udara 3 komponen, Pompa Sumur dua selang, bunga mekar dinamis setelah disiram, *Pusher* piston ritmik, dan Kastil Kerajaan akhir beserta portal antar-bioma di tiap chapter.
2. **Standarisasi Visual & Audio (`Blender 4.5`, `Figcraft`, `SplitScreen3DAudioRelay`)**:
   - Tema mahkota/aksesori *Mr. Kalkulator* per chapter, kastil penutup di setiap akhir chapter, diorama 3D *Main Menu* lintas bioma tanpa laut, serta perbaikan *VFX* angin/telekinesis/sedot tornado dan audio split-screen 3D.
3. **Audit Arsitektur, Optimasi Performa & Perbaikan Build `.exe`**:
   - Penggantian lookup `FindObjectsByType` / `FindGameObjectsWithTag` di loop `Update`/`FixedUpdate` ke `RuntimeEntityRegistry.GetPlayers()` (O(1) zero-allocation).
   - Pengaktifan GPU Instancing (`1.091` material + `URP_Cardboard_Triplanar.shader`), pembersihan `StaticEditorFlags.BatchingStatic` yang menghalangi *GPU Resident Drawer*, tuning `PC_RPAsset.asset` & `PC_Renderer.asset` (SSAO Depth-only, shadow resolution 2048/1024), serta pengurangan shadow caster prop dekoratif kecil.
   - Perbaikan crash `.exe` saat transisi loading screen ke Chapter 2 (`level3` — `[Position out of bounds!]`): pemisahan `SplitScreen3DAudioRelay.cs` dari `AudioManager.cs` dan pembersihan komponen `MonoScript` embedded (`--- !u!115`) dari `SC_Chapter2-Revisi.unity`, perbaikan `DeveloperModeManager.OnGUI()` `useGUILayout`, penghapusan banner teks `"MENUJU CHAPTER ..."`, clean build Windows `Build/polyandolly_TheMissingPages.exe`, dan kelengkapan collider tombol (`Plate_`, `Z1_Plate_`) serta pohon/jembatan/properti Chapter 4.

---

## 4. Peta Dokumen & Sumber Primer untuk Referensi Penulisan
| Kebutuhan Penulisan | Sumber Utama yang Dapat Dibaca |
| :--- | :--- |
| **Kronologi Percakapan & Keputusan Desain (383 interaksi)** | [`Docs/ARSIP_PERCAKAPAN_SESI_PENGEMBANGAN.md`](ARSIP_PERCAKAPAN_SESI_PENGEMBANGAN.md) |
| **Alur Geografis, Kurikulum & Struktur Chapter 1–5** | [`Docs/LEVEL_DESIGN_CONTEXT.md`](LEVEL_DESIGN_CONTEXT.md) |
| **Studi Kasus PRD Level Overhaul (Chapter 2)** | [`Docs/PRD_CHAPTER2_SNOW_VALLEY_OVERHAUL.md`](PRD_CHAPTER2_SNOW_VALLEY_OVERHAUL.md) |
| **Diagram Sistem & Arsitektur** | `Docs/Diagram_Sistem_PolyAndOlly.drawio`, `Docs/Gambaran_Umum_Sistem_PolyAndOlly.drawio` |
| **Transkrip Mentah Lengkap & 213 Artefak Perencanaan/Audit** | [Sesi Pengembangan Utama](conversation://2faaa39e-0e3b-4a90-bae8-031a5d1f84ed) & `C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed\.system_generated\logs\transcript.jsonl` |
