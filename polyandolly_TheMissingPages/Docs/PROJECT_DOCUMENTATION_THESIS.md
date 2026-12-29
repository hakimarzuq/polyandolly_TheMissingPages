# `PROJECT_DOCUMENTATION_THESIS.md` — Dokumentasi Teknis Proyek *Poly & Olly: The Missing Pages*

> **Peran Dokumen:** Sumber data teknis faktual (*technical analysis*) untuk penyusunan **Bab III (Metode Pelaksanaan Tugas Akhir — GDLC)** dan bab terkait pada skripsi. Dokumen ini **bukan** naskah skripsi final.  
> **Tanggal Audit:** 29 Desember 2026  
> **Cakupan Bukti:** `ProjectSettings/`, `Packages/manifest.json`, `Assets/Scenes/*.unity`, `Assets/Prefabs/`, `Assets/Resources/`, `Assets/Assets/`, `Assets/Scripts/`, `Assets/Settings/`, `Assets/Audio/`, `Tools/`, `Build/`, riwayat Git (`HEAD` `6b3c3e7` + `1.010` entri *working tree*), dan `Docs/`.  
> **Konvensi Status:**
> - **`[Terimplementasi]`** — Ada dan aktif di *source code* serta *scene build* saat ini.
> - **`[Parsial / Perlu Verifikasi]`** — Sebagian aktif, memiliki ketidaksesuaian antar-file, atau belum diuji ulang setelah perubahan terakhir.
> - **`[Rancangan Awal / Legacy]`** — Tercatat di dokumen lama atau masih tersimpan di disk, tetapi tidak aktif dalam alur *build* utama saat ini.
> - **`[Belum Terverifikasi]`** / **`[Belum Diimplementasikan]`** — Tidak terdapat bukti implementasi atau data evaluasi di repositori.

---

## A. Identitas dan Konsep Game

| Atribut | Data Terverifikasi | Bukti / Sumber |
|---|---|---|
| **Nama Game** | *Poly & Olly: The Missing Pages* (nama produk teknis: `polyandolly_TheMissingPages`, versi `0.1.0`, `companyName: DefaultCompany`) | `ProjectSettings/ProjectSettings.asset`, `Assets/Scripts/Chapter5/Ending/VictoryEndingManager.cs` |
| **Genre** | *3D Cooperative Puzzle-Platformer Adventure* (game edukasi matematika) | Struktur `Assets/Scenes/SC_Chapter1..4-Revisi.unity`, `Assets/Assets/Scripts/Player/`, `Assets/Scripts/Chapter1..4/` |
| **Platform** | **Utama (Aktif):** PC Standalone Windows 64-bit (`Direct3D 12`, `Build/polyandolly_TheMissingPages.exe`, default `1024×768`).<br>**Sekunder (Template, belum target build aktif):** Konfigurasi Android (`AndroidMinSdkVersion: 26`, IL2CPP) dan `Mobile_RPAsset.asset` tersedia, namun `QualitySettings.asset` hanya memiliki tier `PC` yang mengecualikan `Android` & `iPhone`. | `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/QualitySettings.asset`, `Assets/Settings/Mobile_RPAsset.asset`, `Build/` |
| **Target Pengguna** | **Target desain dari penyusun skripsi:** siswa **kelas IV dan V SD** dengan materi bangun datar dan bangun ruang.<br>**Status verifikasi:** Kesesuaian formal dengan dokumen kurikulum nasional dan uji keterbacaan/keterpakaian pada siswa kelas IV–V SD **`[Belum Terverifikasi]`** (tidak ada dokumen pemetaan CP/KD resmi maupun uji coba siswa di repositori). | Permintaan pengguna (29 Des 2026); tidak ditemukan dokumen kurikulum resmi di `Docs/` |
| **Jumlah Pemain** | **2 pemain lokal** (*2-Player Local Co-Op Split-Screen* dalam satu PC). Sejumlah mekanik dan portal mendukung *solo fallback* untuk pengujian/kelanjutan alur, tetapi mekanik inti tertentu wajib 2 pemain (dirinci pada Bagian C & D). | `Assets/Assets/Scripts/Lobby/`, `Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs`, `Assets/Scripts/Common/ChapterPortal/` |
| **Game Objective** | Poly dan Olly bekerja sama melintasi 4 chapter aktif (`Floating Island`, `Snowy Paper Valley`, `Arid Canyon`, `Sky-Citadel`), menyelesaikan rintangan platformer dan *puzzle* geometri, mengumpulkan potongan kertas (*Paper Fragment*), menggunakan mesin *Vacuum* untuk menjatuhkan kertas ajaib terakhir dari Pohon Suci Kerajaan, lalu memasuki *Grand Reunion Altar* di dalam kastil untuk menyatukan buku *The Missing Pages*. | `Assets/Scripts/Common/ChapterPortal/ChapterPaperFragmentPickup.cs`, `Assets/Scripts/Chapter5/Ending/TheMissingPagesItem.cs`, `Assets/Scripts/Chapter4/SkyAdventure/GrandCastleClimaxAltar.cs`, `VictoryEndingManager.cs` |
| **Core Gameplay Loop** | 1. Eksplorasi 3D co-op di lintasan chapter → 2. Bertemu **Mr. Kalkulator** (dialog & kartu materi → tersimpan di *Study Journal*) → 3. Menghadapi rintangan fisik & *puzzle* geometri → 4. Umpan balik langsung (VFX/audio/bangunan muncul, atau respawn/acak ulang jika salah) → 5. Aktivasi *checkpoint* & simpan otomatis ke `save.json` → 6. Pengambilan *Paper Fragment* & pembukaan portal ke chapter berikutnya (atau *Altar Ending* di Chapter 4). | `TutorialNpc.cs`, `GeometryStudyGuideUI.cs`, `SimpleCheckpoint.cs`, `SaveService.cs`, `ChapterPortalGate.cs`, `VictoryEndingManager.cs` |
| **Karakteristik Utama** | (1) Gaya visual *stylized papercraft / Tearaway*; (2) 2-player *local co-op* dengan *dynamic split-screen* (`shared` ↔ `split`); (3) Kemampuan asimetris karakter (Poly *Size Shifting* vs Olly *Telekinesis*); (4) Asimetri informasi dan peran fisik dalam *puzzle* geometri; (5) Integrasi materi belajar ke *Study Journal* di dalam alur permainan. | Seluruh `Assets/Assets/Scripts/` dan `Assets/Scripts/` |

---

## B. Cerita dan Karakter

### B.1 Sinopsis & Latar Dunia Permainan
- **Sinopsis faktual (berdasarkan teks di *scene*, skrip, dan dokumen):** Di sebuah dunia bergaya kertas (*Dunia Kertas / storybook papercraft*), dua karakter utama **Poly** dan **Olly** mendarat terpisah di gua tutorial awal pulau melayang menggunakan kapsul parasut origami (`SkyDropPodIntro.cs:12`). Setelah bersatu kembali di Pintu Reuni (`ReunionGate_Section`), mereka dipandu **Mr. Kalkulator** dan para penjaga wilayah untuk menjelajahi serangkaian bioma, mempelajari materi geometri, menyelesaikan *puzzle* struktural, dan mengumpulkan potongan-potongan halaman buku cerita *The Missing Pages* hingga kertas ajaib terakhir yang tersangkut di puncak Pohon Suci Kerajaan berhasil disatukan kembali ke dalam buku cerita raksasa (`VictoryEndingManager.cs`).
- **Latar dunia permainan (`Docs/LEVEL_DESIGN_CONTEXT.md` vs implementasi aktif):**
  - **Rancangan awal (`[Rancangan Awal / Legacy]`):** *Vertical V-Shape Arc* 5 chapter (`Langit Rendah → Lembah Salju & Pesisir Es → Ngarai Kering & Reruntuhan Gurun → Dataran Tinggi Berkabut & Hutan Purba → Benteng Awan & Puncak Kertas`).
  - **Implementasi build aktif (`[Terimplementasi]`):** 4 chapter (`Floating Island / Awakening Woods` → `Snowy Paper Valley` → `Arid Canyon & Desert Ruins` → `Sky-Citadel` gabungan Ch.4 + Fase 3 Ch.5).
- **Tujuan perjalanan Poly dan Olly:** Menaklukkan rintangan di setiap bioma, membuka segel/struktur dengan perhitungan geometri, mengumpulkan `PaperFragment_Ch1`–`Ch3`, mengambil `Sobekan_Kertas_Keramat` (`TheMissingPagesItem`), dan menyatukan kembali buku cerita di altar kastil (`GrandReunionAltar_Center`).
- **Makna judul *The Missing Pages* (`[Parsial / Belum Terverifikasi]`):**
  - Bukti literal di *source code*: `ChapterPaperFragmentPickup.cs:17` menyebut potongan halaman buku yang hilang yang dikumpulkan di tiap chapter; `VictoryEndingManager.cs` menampilkan teks `"Kertas Ajaib terakhir melayang kembali menuju Buku Cerita The Missing Pages..."` dan `"Halaman terakhir menyatu! Seluruh kisah Poly & Olly kini utuh kembali!"`.
  - **Yang TIDAK dijelaskan di kode maupun dokumen (tidak boleh diasumsikan):** *penyebab* hilangnya halaman, apakah ada antagonis yang merobek/mencurinya *(kecuali docstring legacy `Assets/Scripts/Chapter5/Boss/UfoBossController.cs:14` yang menyebut bos UFO menjatuhkan halaman, tetapi tidak dipakai di build aktif)*, serta narasi prolog pembuka (`TutorialNpcSetup.cs:391` mencatat NPC prolog sempat dihapus untuk rencana *scene* prolog di masa depan).

### B.2 Karakter Utama dan Pendukung

| Karakter | Peran | Latar Belakang / Asal-Usul di Repositori | Kemampuan / Fungsi Teknis | Bukti File |
|---|---|---|---|---|
| **Poly** | Karakter utama (Player 1 default) | `[Belum Terverifikasi]` — tidak ada biodata, spesies, usia, atau alasan kekuatan di kode/dokumen | *Walk/Sprint*, *Double Jump*, *Ground Slam*, **Size Shifting** (`Small 1/3×`, `Normal 1.0×`, `Large 1.5×`) untuk masuk celah rendah, menghancurkan batu/es/bola salju retak, dan menekan jungkat-jungkit berat | `Assets/Assets/Scripts/Player/PolyController.cs`, `Assets/Resources/Prefabs/Poly_Player.prefab` |
| **Olly** | Karakter utama (Player 2 default) | `[Belum Terverifikasi]` — tidak ada biodata/relasi tertulis di kode/dokumen | *Walk/Sprint*, *Double Jump*, *Ground Slam*, **Telekinesis** jarak jauh (`8,0 m`) untuk mengangkat & memasang bola energi/*Inti Cryo*/objek bertag ke *socket* | `Assets/Assets/Scripts/Player/OllyController.cs`, `OllyTelekinesis.cs`, `Assets/Resources/Prefabs/Olly_Player.prefab` |
| **Mr. Kalkulator** | NPC pemandu utama lintas chapter | `[Belum Terverifikasi]` — tidak ada cerita asal-usul | Muncul otomatis saat didekati (`appearRadius: 6,8 m`), melayang & berbicara (`IsTalking`), ekspresi layar wajah 2D (`idleSmile`, `happyWink`, `talking`, `ideaStar`), memicu dialog berhalaman & kartu materi belajar. Aksesori/tatakan berbeda per bioma (`CalcBase_Ch1..4`, `CalcAcc_Ch1..3`) | `Assets/Assets/Scripts/UI/TutorialNpc.cs`, `CalculatorGuideVisual.cs`, `Assets/Assets/Prefabs/Npc/TutorialNpc.prefab` |
| **NPC Penjaga Chapter 4** (`Budi`, `Sari`, `Bima`, `Surya`) | NPC pemandu kontekstual di Ch.4 | Hanya tampil nama & jabatan singkat di dialog | Menggunakan prefab `TutorialNpc.prefab`: `NPC_Petani_1` (*Penjaga Taman Kerajaan Budi*), `NPC_Petani_2` (*Arsitek Istana Sari*), `NPC_Petani_3` (*Insinyur Kerajaan Bima*), `NPC_Surya_4` (*Kepala Mekanik Istana Surya*) | `Assets/Scenes/SC_Chapter4-Revisi.unity` |
| **NPC Legacy Ch.5** (`Bagas/Bagus`, `Dedi`, `Surya_3`) | `[Rancangan Awal / Legacy]` | Hanya di *scene* nonaktif `SC_Chapter5-Revisi.unity` | `NPC_Bagas_1` (Rumah Merpati Kubus), `NPC_Dedi_2` (Tenda Kemah Prisma), `NPC_Surya_3` (Kincir Angin) | `Assets/Scenes/SC_Chapter5-Revisi.unity` |

### B.3 Alur Cerita dari Awal hingga *Victory Ending*
1. **Awal (`SC_Chapter1-Revisi`):** Poly & Olly turun di dua gua tutorial terpisah (`Intro_JungleCaves`, `SkyDropPodIntro.cs`), mempelajari kemampuan masing-masing lewat Mr. Kalkulator, membuka `ReunionGate_Section`, lalu disambut `Guide_Ch1_Reunion_Welcome` di *Awakening Woods*. Mereka menyeberangi 4 jembatan kaca bangun datar dan mengambil `PaperFragment_Ch1` (`page_ch1`) untuk mengaktifkan portal ke Chapter 2.
2. **Tengah 1 (`SC_Chapter2-Revisi`):** Keluar dari `ArrivalPortal_FromCh1` di *Snowy Paper Valley*, melintasi koridor `90°`, goa es, sungai es, tebing bola salju, serta 3 fase *Capsule Coaster* bangun ruang 3D. Di akhir jalur *Frost-Melt*, salju mulai mencair menuju ngarai gurun; mereka mengambil `PaperFragment_Ch2` (`page_ch2`) dan memasuki portal ke Chapter 3.
3. **Tengah 2 (`SC_Chapter3-Revisi`):** Keluar di *Arid Canyon*, melewati pasir hisap, jembatan fatamorgana, pilar gelombang kejut, badai pasir, dan melipat jaring-jaring 2D menjadi 3 monumen (`Tangga Balok`, `Jembatan Pilar`, `Istana Kerajaan`). Di perbatasan dataran tinggi berlumut, mereka mengambil `PaperFragment_Ch3` (`page_ch3`) menuju Chapter 4.
4. **Klimaks & *Victory Ending* (`SC_Chapter4-Revisi`):** Mendarat di *Sky-Citadel*, memulihkan Taman Herbal & Sumur Mata Air (`Budi`), membangun Jembatan Galeri Prisma (`Sari`), merakit serta meluncurkan Katapel Pneumatik (`Bima`), dan memulihkan Menara Kincir Aether (`Surya`). Daya kincir mengalir melalui kabel (`Chapter5VacuumPowerCable`) ke `Finale_CardboardVacuum`. Kedua pemain bekerja sama menyedot perisai daun `Finale_GiantPapercraftTree` dan menarik `Sobekan_Kertas_Keramat` (`TheMissingPagesItem`, `deferVictoryToCastleAltar: 1`). Saat diambil, gerbang emas ganda `Ch4V2_CastleGateDoors` terbuka (`104°`); pemain berjalan ke `GrandReunionAltar_Center` (`radius: 7,2 m`) sehingga `VictoryEndingManager.TriggerVictory()` menjalankan:
   - **Cutscene** (`3,0 s` di YAML / `3,1 s` default kode): buku raksasa `giantStorybookObj` naik (Beat 1, `1,05 s`) → halaman terakhir melayang menyatu ke buku (Beat 2, `1,35 s`) → kembang api/konfeti/lonceng (`≥ 0,55 s`).
   - **Credits Roll** (`creditsScrollSpeed: 76`, dapat dipercepat `2,6×`, dibalik `-1,4×`, atau dilewati setelah `0,7 s`).
   - **Panel Victory:** Menampilkan `"SELAMAT! TAMAT!"`, `victoryHeadline`, `victoryClosingBox`, serta tombol `Main Lagi dari Chapter 1`, `Ulangi Chapter 4`, dan `Kembali ke Menu Utama`. *(Catatan: field `victoryRecapBody` berisi ringkasan Ch.1–4 masih tersimpan di YAML/skrip, tetapi secara sengaja **tidak dirender** pada kartu UI di `VictoryEndingManager.cs:591-601`.)*

---

## C. Mekanisme Gameplay

### C.1 *Player Movement*, *Jumping*, dan *Platforming*
- **Komponen Fisika:** Menggunakan **`Rigidbody`** (bukan `CharacterController`) dengan `FreezeRotationX/Y/Z`, `m_Mass: 50`, `m_UseGravity: 1`, `m_IsKinematic: 0`, `m_CollisionDetection: 2` (`ContinuousDynamic`), `RigidbodyInterpolation.Interpolate`, `animator.applyRootMotion = false` (`Assets/Resources/Prefabs/Poly_Player.prefab`, `Olly_Player.prefab`, `Assets/Assets/Scripts/Player/BasePlayerController.cs`).
- **Parameter Fisika Dunia:** `Gravity = (0, -9.81, 0) m/s²`, `DefaultSolverIterations = 6` (`ProjectSettings/DynamicsManager.asset`), `timeScale = 1` (`ProjectSettings/TimeManager.asset`).
- **Perbedaan Default Script vs Nilai Aktif di Prefab** *(penting untuk akurasi metodologi)*:

| Parameter | Default `BasePlayerController.cs` | Nilai Aktif `Poly_Player.prefab` | Nilai Aktif `Olly_Player.prefab` |
|---|---|---|---|
| `walkSpeed` | `5.0` | **`3.0 m/s`** | **`3.0 m/s`** |
| `sprintSpeed` | `9.0` | **`5.0 m/s`** | **`5.0 m/s`** |
| `jumpForce` | `8.0` | **`5.0 m/s`** | **`4.5 m/s`** *(bottleneck desain)* |
| `maxJumps` | `1` | **`2`** (*Double Jump*) | **`2`** (*Double Jump*) |
| `doubleJumpForce` | — | **`3.2 m/s`** | **`3.2 m/s`** |
| `groundDistance` | `0.2` | **`0.25 m`** | **`0.25 m`** |
| `acceleration / deceleration` | `35 / 30` | `35 / 30` | `35 / 30` |
| `rotationSpeed` | `720°/s` | `720°/s` | `720°/s` |
| `jumpBufferTime` | `0.20 s` | `0.20 s` | `0.20 s` |

- **Deteksi Tanah & Platform Bergerak:** `Physics.CheckSphere` + `OverlapSphereNonAlloc` (buffer 16) yang mengabaikan collider pemain sendiri. Perpindahan di atas platform bergerak (`CoopMovingRaft`, `SandstoneFerrySlab`, `RotatingSkyGearDisk`, `SkyPulleyLift`) memakai `SetActivePlatformVelocity(...)` (`0,15 s` timeout). *Knockback* rintangan memakai `ApplyKnockback(vel, lockDur = 0,42 s)`. Arah gerak relatif terhadap bidang XZ kamera pemain.
- **Ground Slam (`Assets/Assets/Scripts/Player/PlayerSlam.cs`):** Hanya aktif saat di udara (`!isGrounded`). *State*: `Idle → Hanging (0,15 s, gravitasi mati) → Descending (25 m/s) → Stunned (0,40 s) → Idle`. Saat mendarat: `OverlapSphere(impactRadius: 1,2 m)` mendeteksi `SlamButton`, `PressureButton`, `FactoryPressureButton`, `ShapePressureButton`; memicu VFX `SlamImpact`, *squash & stretch*, *hit-stop* (`0,056 s` Large / `0,042 s` normal), *trauma shake* (`0,54` / `0,36`), *FOV punch*, *rumble*, dan *music duck* (`-4,5 dB` saat Large).

### C.2 Kemampuan Poly & Kemampuan Olly
- **Poly (`Assets/Assets/Scripts/Player/PolyController.cs`):**
  - *Size Shifting* (`PolySizeState`: `Small = 0`, `Normal = 1`, `Large = 2`) dengan pengali skala **`1/3×` (`0,333`)**, **`1,0×`**, **`1,5×`**, kecepatan transisi `4,5`, `sizeShiftPreDelay: 1,15 s`, `sizeShiftPostLockDuration: 0,12 s`.
  - Membesar memeriksa ruang langit-langit via `Physics.SphereCastAll` (`HasCeilingClearanceFor`).
  - **Tidak mengubah `Rigidbody.mass`** — memodifikasi `transform.localScale`, `groundDistance`, skala VFX/hit-stop/shake *slam* (`1,45×` Large, `0,70×` Small), dan *pitch/stride/volume* audio langkah.
  - Tombol `[X]` diisolasi saat dekat `TutorialNpc`, `ChapterPaperFragmentPickup`, `TheMissingPagesItem`, `NetBuildMinigame`, atau `CatapultPhaseController`, serta saat UI dialog/materi aktif.
- **Olly (`Assets/Assets/Scripts/Player/OllyController.cs`, `OllyTelekinesis.cs`):**
  - *Telekinesis*: `detectionRadius: 8,0 m`, mendeteksi tag `"Telekinesable"` serta tipe `HousePart`, `UfoFloorTile`, `RocketComponentPart`, `TelekinesisAnchorItem`.
  - Titik pegang dasar: `Olly.pos + Up × 1,8 + CamForward × 3,5`; ruang gerak 3D kamera dibatasi `maxTelekinesisExtents = (3, 2, 4)`, `moveOffsetSpeed = 4,0`, `followSmoothSpeed = 12,0`.
  - Objek yang diangkat diatur `isKinematic = true`, `useGravity = false`, kolisi terhadap semua pemain dimatikan sementara, dilengkapi `SweepTestAll` + `ComputePenetration` agar tidak menembus dinding/lantai. **Tidak ada gaya lempar (*throw force*)** — melepas objek mengembalikan `isKinematic = false`, `useGravity = true`, dan kecepatan nol.
  - *Socket snap* otomatis dalam jarak `3,5 m` (`BridgeSocket`, `RampSocket`, `CatapultBucketSocket`, `FarmPlotSocketManager`, `HouseSocket`, `UfoFloorSocket`, `TelekinesisAnchorItem`).
  - Saat aktif, *Sprint* dan *Jump* dimatikan serta kecepatan jalan dikalikan `0,75×`. Secara eksplisit **dilarang mengangkat karakter pemain** (`IsPlayerTarget`).

### C.3 Interaksi Objek & Antarpemain
- **Interaksi Objek:** `InteractableUI.cs` (tombol *billboard* world-space), `SlamButton.cs` (opsi `oneTimeUse`, `autoReset`, `allowStepActivation`, emission glow), `SimpleSymbolPlatePuzzle.cs` (injak simultan atau berurutan), `TutorialNpc.cs`, `NetBuildMinigame.cs`, `ChapterPaperFragmentPickup.cs`, `TheMissingPagesItem.cs`, dan *walk-on* `PaperNumberGrid.cs`.
- **Interaksi Antarpemain:** Kolisi padat dengan proteksi anti-dorong horizontal (`preventPlayerPushing = true`). **Tidak ada** mekanisme gendong (*carry*), menunggangi pemain lain, atau tali pengikat (*tether/rope*). *(Skrip `CoopChainController.cs` di folder `Chapter4/Floor2/` merupakan `[Rancangan Awal / Legacy]` yang tidak terpasang di `SC_Chapter4-Revisi.unity`.)*

### C.4 *Local Co-Op*, *Dynamic Split-Screen*, & Input
- **Pairing Perangkat (`Assets/Assets/Scripts/Lobby/`):** `PlayerInputManager` bawaan Unity **tidak digunakan** (`LocalPlayerJoinManager.cs:13`). `InputDeviceRegistry.cs` selalu menampilkan 2 chip keyboard (`KeyboardProfile1`, `KeyboardProfile2`) + 1 chip per gamepad (`InputSystem.onDeviceChange`). `PlayerSlotAssignment.cs` menegakkan aturan R1–R10 (1 perangkat = 1 karakter, tukar via kolom tengah, cabut perangkat mereset slot & *Ready*). `LobbySessionData.cs` meneruskan pilihan ke `CoopInputManager.cs` (dengan *fallback* otomatis bila scene dijalankan langsung: 2 pad → P1/P2; 1 pad → P1 pad & P2 panah; 0 pad → WASD & panah).
- **Dynamic Split-Screen (`Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs`, `CameraController.cs`):** Sistem 3 kamera kustom (tanpa Cinemachine): `sharedCamera`, `polyCamera`, `ollyCamera`. Histeresis jarak **`splitDistance = 11,0 m`** / **`mergeDistance = 9,0 m`**, durasi transisi `0,55 s` (`SmoothStep`), otomatis menukar sisi kiri/kanan (`swapDeadzone = 0,6 m`). Kamera pemain memiliki `cameraDistance = 6,5 m` (`mounted = 12,0 m`), anti-clip `SphereCastAll(r=0,28 m)`, *trauma shake* Perlin, *FOV punch*, serta `SetExternalCameraOverride()` untuk *Vacuum* & *Ending Cutscene*.
- **Routing Input & Kontrol (`Assets/Assets/Scripts/Lobby/PlayerInputSource.cs`, `CameraInputRouting.cs`):** Saat `hasExplicitInputProfile == true`, input dibaca langsung lewat `PlayerActionMapping` (anti-*crosstalk*):

| Aksi | `KeyboardProfile1` (Poly default) | `KeyboardProfile2` (Olly default) | `GamepadDevice` |
|---|---|---|---|
| **Gerak / Sprint** | `WASD` / `LShift` | `Panah` / `RShift` | `L-Stick` (dz `0,15`) / `R1` |
| **Kamera / Mouse Look** | Mouse *(bila aktif)* | Tanpa mouse jika 2 KB | `R-Stick` (dz `0,15`, tanpa mouse) |
| **Lompat / Ground Slam** | `Space` / `Q` | `Enter`, `RCtrl`, `NumpadEnter` / `.`, `Numpad1` | `A` (`buttonSouth`) / `B` (`buttonEast`) |
| **Interaksi** | `E` | `/` | `X` (`buttonWest`) |
| **Poly Size Shrink / Grow** | `C` / `R` | `[`, `Numpad7` / `]`, `Numpad9` | `X` / `Y` |
| **Olly TK Ambil-Lepas / XY / Z** | `F` / `IJKL` / `O`,`U`,Scroll | `F` / `Numpad 8,5,2,4,6` / `9,+,O` & `7,3,-,U` | `X`,`Y` / `D-Pad` / `RT–LT` (dz `0,05`) |
| **Jurnal / Pause** | `Y` / `Esc`, `P` | — / `Esc` | `L1` / `Start`, `Select` |

> *Catatan ketidaksesuaian:* `ActiveInputDeviceTracker.cs:247-249` masih memuat *fallback glyph* lawas (`C`/`RCtrl` Slam, `LB`/`Q`/`RShift` TK, `F` Interact P2), namun `PlayerActionMapping.GetActionKeyName()` diprioritaskan lebih dulu.

### C.5 *Checkpoint*, *Respawn*, *Save/Load*, & Sistem Progres
- **Checkpoint & Respawn (`Assets/Scripts/Chapter1/Common/SimpleCheckpoint.cs`, `PlayerRespawnSystem.cs`):** Aktivasi senyap tanpa *toast UI*. Mendukung kedatangan asinkron (`_hasPolyReached`, `_hasOllyReached`). `PlayerRespawnSystem` menghormati *God Mode*, mengembalikan `GeometricStone` & melepas telekinesis bila Olly mati saat memegangnya, serta menonaktifkan interpolasi sementara saat teleport + memanggil `SnapCamerasTracking()`. (`Checkpoint.cs` / `CheckpointManager.cs` adalah sistem `[Rancangan Awal / Legacy]`.)
- **Save & Load (`Assets/Assets/Scripts/Core/SaveService.cs`):**
  - File **JSON atomik** (`save.json.tmp` → *replace*) di `Application.persistentDataPath/save.json`.
  - Field `SaveData`: `version` (`1`), `chapterScene` (default `"SC_Chapter1-Revisi"`), `checkpointIndex` (`0`), `timestamp` (UTC ISO `"o"`), `unlockedJournalIds` (`List<string>`), `collectedPaperFragmentIds` (`List<string>`).
  - Pengaturan audio/kontrol/grafis disimpan terpisah di **`PlayerPrefs`** (`SettingsService.cs`).
- **Progres Permainan:** Disimpan per *chapter* saat melewati portal (`SaveCheckpoint(destScene, 0)`) dan pada *checkpoint* non-sub (`isAdventureSubCheckpoint == false`). `PaperFragment` tercatat permanen agar portal langsung terbuka saat *Continue* (*anti-softlock*). Koin `SimpleCollectibleBreadcrumb` **tidak** disimpan ke `save.json` (hanya pemandu visual).
- **Kondisi Berhasil & Gagal:** Tidak ada *Game Over* permanen atau nyawa terbatas. Kesalahan/jatuh selalu memulihkan pemain ke *checkpoint* fase aktif (Ch.1 *Glass Bridge* & Ch.2 *Capsule Coaster* juga mereset kedua pemain dan mengacak ulang soal fase; Ch.4 Fase 4 mengacak ulang preset dimensi).

---

## D. Perancangan Chapter dan Level

> **Catatan Lintas-Chapter:** Seluruh 3 *Paper Fragment* keluar (`PaperFragment_Ch1`, `Ch2`, `Ch3`) di *scene YAML* meng-override `startLocked: 0` (default prefab `1`), dan seluruh 3 portal keluar (`VictoryPortal_To_Chapter2`, `Portal_To_SC_Chapter3-Revisi`, `Portal_To_SC_Chapter4-Revisi`) meng-override `startDormant: 1` serta **`requireBothPlayers: 0`** (1 pemain cukup untuk memicu transisi, meski default prefab Ch.3 adalah `1`). Pada `SC_Chapter3-Revisi.unity`, `Portal_To_SC_Chapter4-Revisi` memiliki override posisi lokal mentah `(0, 54, -0.14)` yang **`[Parsial / Perlu Verifikasi]`** di Unity Editor.

### D.1 Chapter 1 — *Floating Island / Awakening Woods* (`Assets/Scenes/SC_Chapter1-Revisi.unity`)
- **Konsep Lingkungan:** Gugusan pulau melayang senja indigo-violet (*sunset twilight*) dengan langit `Sky_DreamyIsland.mat`, awan kumulus, kabut ungu `Exp2`, dan gua tutorial terpisah.
- **Urutan Area & Aktivitas (Z ≈ `-84` → `+591,3`):**
  1. `Intro_JungleCaves` (`SkyDropPodIntro`) — Gua Poly (`Poly_GrowBreakableBoulder`, `Poly_Pot_L/R`, tombol slam) & Gua Olly (`Olly_TelekinesisRelic` → `Olly_RuneGate`, `Olly_Pot_L/R`, tombol slam) → `ReunionGate_Section` (`ReunionGateController`).
  2. `Zone_Adventure_01_AwakeningWoods` (`Biped2_Zone1_Flow`) — `Z1_CoopSymbolPlates` (simultan), `Z1_OrbPuzzle` (telekinesis), `Z1_SlideWall_1/2`.
  3. `Stage_Puzzle_01` (`BridgeSegment_Phase1`) — Gerbang studi `Materi_Fase1` (3 halaman) + *Glass Bridge* Fase 1 (Kurva & Lingkaran, timer *hint* `60 s`).
  4. `Zone_Adventure_02_PendulumGorge` — `Z2_Pendulum_1..3` (`maxAngle: 48°`, `swingSpeed: 1,65`), `Obstacle_WeightSeesaw` (`requireLargePoly: 1`), `Z2_UpperRampPlatePuzzle`, `Z2_BouncePillow_End`.
  5. `Stage_Puzzle_02` (`BridgeSegment_Phase2`) — `Materi_Fase2` (`jumlahHalaman: 6`) + *Glass Bridge* Fase 2 (Segitiga, timer `70 s`).
  6. `Zone_Adventure_03_SteppeCliffs` — `Z3_BouncePillow_1..3`, `Z3_SymbolSequencePuzzle` (`● → ▼ → ■`), `Z3_OrbSocket_Final` (telekinesis).
  7. `Stage_Puzzle_03` (`BridgeSegment_Phase3`) — `Materi_Fase3` (`jumlahHalaman: 6`) + *Glass Bridge* Fase 3 (Segiempat, timer `80 s`).
  8. `Zone_Adventure_04_WindCanyon` — `GiantRotatingLog_1..4` (`Obstacle_RotatingLog.prefab`), `DualSlamWindGenerator` (jendela sinkron `1,8 s`, `UpdraftColumnTrigger`, `WindFan_RibbonRing`).
  9. `Stage_Puzzle_04` (`BridgeSegment_Phase4`) — `Materi_Fase4` (`jumlahHalaman: 0`, langsung buka) + *Glass Bridge* Fase 4 (Campuran 5 warna, timer `90 s`).
  10. `Zone_Adventure_05_OrigamiClimax` — `Z5_SlideGate_1/2`, `ChasingLogObstacle` (`rollSpeed: 3,55`), `Z5_TwinVictoryPlates`, `Z5_VictoryBounce`.
  11. `Stage_EndGoal` — `Ch1_FinalCastle_Tropics`, `PaperFragment_Ch1` (`page_ch1`), `VictoryPortal_To_Chapter2` (`SC_Chapter2-Revisi`, `requireBothPlayers: 0`).
- **Klasifikasi:**
  - *Pure Obstacle:* `Poly_GrowBreakableBoulder`, `Poly/Olly_Pot_L/R`, `Z1/Z5_SlideWall/Gate`, `Z2_Pendulum_1..3`, `Obstacle_WeightSeesaw`, `Z2/Z3/Z5_BouncePillow`, `GiantRotatingLog_1..4`, `DualSlamWindGenerator`, `ChasingLogObstacle`, serta teka-teki mekanis non-matematika (`Olly_TelekinesisRelic`, `Z1/Z2/Z5` *symbol plates*, `Z1/Z3` *OrbPuzzle*, `Z3_SymbolSequencePuzzle`, `ReunionGate_Section`).
  - *Pure Mathematical Puzzle:* Gerbang studi `PhaseGate_System` (Fase 1–3; akses kartu materi).
  - *Hybrid (Obstacle + Math Puzzle):* `Stage_Puzzle_01..04` (*Glass Bridge*, `GlassBridgeManager`, `192` `GlassBridgeTile` & `192` `ShapeTileVisual` = `4×8×2×3`) — menggabungkan lompatan platforming bergiliran & ubin pecah/timer dengan identifikasi bangun datar 2D.
- **Materi Pembelajaran:** **12 bangun datar aktif** (`Geometry2DDatabase`, `Assets/Scripts/Chapter1/Common/Geometry2DShapeType.cs`): 3 kurva, 4 segitiga, 5 segiempat. *(5 nilai enum lama dikeluarkan dari database: `Annulus`, `Pentagon`, `ScaleneTriangle`, `AcuteTriangle`, `Kite`.)*
- **Kerja Sama, Sukses/Gagal & Syarat Selesai:** Wajib 2 pemain di `ReunionGate`, 4 *Study Gate*, `WeightSeesaw`, `DualSlamWindGenerator`, pelat simultan, dan *Glass Bridge* (petunjuk nama di jembatan rekan). Salah ubin/habis waktu/jatuh/tertabrak *Chasing Log* me-respawn kedua pemain ke *checkpoint* fase & mengacak ulang fase tersebut. Selesai saat mengambil `PaperFragment_Ch1` & memasuki `VictoryPortal_To_Chapter2`.
- **18 `SimpleCheckpoint`:** `Checkpoint_Adv1_CaveStart` (init), `Adv1_Reunion`, `Adv1_Mid`, `Checkpoint_0`, `Adv2_Start`, `Adv2_Seesaw`, `Adv2_UpperCliff`, `Checkpoint_1` *(both=1)*, `Adv3_Start`, `Adv3_Mid`, `Adv3_HighCliff`, `Checkpoint_2` *(both=1)*, `Adv4_Start`, `Adv4_WindCanyon`, `Checkpoint_3` *(both=1)*, `Adv5_Start`, `Adv5_ForkHub`, `Checkpoint_4` *(both=1)*.

### D.2 Chapter 2 — *Snowy Paper Valley* (`Assets/Scenes/SC_Chapter2-Revisi.unity`)
- **Konsep Lingkungan:** Lembah salju *lavender-periwinkle* dengan tata letak **ortogonal `90°` S-Curve**, jembatan kayu *trestle*, goa es berstalaktit, lantai es licin, sungai es, dan zona *Frost-Melt* menuju gurun.
- **Urutan Area & Aktivitas (Z ≈ `-5,8` → `+1757,5`):**
  1. `ArrivalPortal_FromCh1` → `CP_Z0_Start` → `Zone_Adventure_00_LandingCove`: `Z0_Climb_RisingBridge` (pelat simultan), `Z0_Summit_IceGeyser`, `Z0_Overlook_CrackedBoulder`, `Z0_RollingSnowball_Spawner` (`interval: 4,2 s`, `speed: 9,2`).
  2. `Stage_Puzzle_01_CapsuleCoaster` (`+X`, `162→590`): `PhaseStudyCircle_Fase1` (3 halaman), `Capsule_Pod_Fase1` (`speed: 7,5 m/s`, `allowManualDismount: 0`), `6×3 = 18` `RotatingBarrierGate` (`Kubus, Balok, Tabung`), `6` `ShapePressureButton` (`boxHoldRadiusXZ: 1,45`).
  3. `Zone_Adventure_01_IceCavern`: `Adv1_Skate_SlideWall_1/2`, `Adv1_Skate_CrackedIce`, `Adv1_FoldingSnowBridge` (`7× OrigamiFoldingTile`), Goa Es (`Adv1_GoaEs_EntryWall`, `IcePendulum_1/2`, `SlideSlab_1/2`, `FallingIcicleCeilingZone` + `9× FallingIcicleHazard` fatal), `Adv1_Exit_AssistGeyser`, `GlacialPendulum`, `IceGeyser`.
  4. `Stage_Puzzle_02_CapsuleCoaster` (`-X`, `376→-52`): `PhaseStudyCircle_Fase2` (3 halaman), `Capsule_Pod_Fase2`, `18` `RotatingBarrierGate` (`Bola, Kerucut, Limas`), `6` `ShapePressureButton`.
  5. `Zone_Adventure_02_GlacialGorge`: `Adv2_CoopRiverRaft` (`CoopMovingRaft`), `Adv2_River_Pendulum`, `Adv2_FrostPineLog_1..3` (`RotatingLogObstacle`), `Adv2_SlipperyIceZone` (1 zona aktif!), `Adv2_Skate_SlideSlab`, `Adv2_CryoBridgeGate` (Inti Cryo telekinesis), `Adv2_Climb_SlideSlab_1`, `Adv2_CryoMaze_Pendulum`, `Adv2_CryoMaze_SlideSlab`.
  6. `Zone_Adventure_03_BlizzardCliffs`: `Adv3_BlizzardWind_1..4` (`Obstacle_WindZone_Tearaway.prefab`), `Adv3_PlateGuardSlab`, `Adv3_RollingSnowball_Spawner` (`interval: 3,8 s`, `speed: 10,2`), `Adv3_Conduit_EastOpensWest` & `WestOpensEast` (pelat lintas jalur + `Ch2_CastleBarrierGate`), `Adv3_SequenceDrawbridge`, `Adv3_DualWindBeacon` (`DualSlamWindGenerator`, `1,15 s`) + `Adv3_SkyBoostRing_1..5`.
  7. `Stage_Puzzle_03_DualQACoaster` (`+Z`, `942→1434`): `PhaseStudyCircle_Fase3` (6 halaman), `2` pod paralel (`Capsule_Pod_Fase3_A/B`, `waitForPartner: 1`), `8` baris `QA_Baris1..8` (`8× Fase2AnswerGate` pemecah Voronoi + `24× Fase2TargetGate` hologram). Urutan default YAML sebelum pengacakan runtime: `Prisma, Prisma, Tabung, Bola, Bola, Limas, Bola, Limas`.
  8. `Zone_Adventure_04_FrostMeltFinale`: Percabangan Y-Fork — Barat (Poly: `TimingPatternTilesObstacle`, `Adv4_WestGap_Dock`, `Adv4_WestFork_CrawlArch`, `Adv4_WestUnlocksEastGate`) & Timur (Olly: `EastFork_Log1/2`, `EastFork_SlideSlab_1/2`) → `Adv4_VictoryPlates_Gate` (`DualSlamCastleGate`, sinkron `1,15 s`) → `Ch2_FinalCastle_Snow`, `PaperFragment_Ch2` (`page_ch2`), `Portal_To_SC_Chapter3-Revisi` (`requireBothPlayers: 0`).
- **Klasifikasi:**
  - *Pure Obstacle:* Zona `00`, `01`, `02`, `03`, `04` (termasuk bola salju, es jatuh, lantai es licin, badai angin, rakit, log berputar, ubin lipat/pola, jembatan telekinesis/pelat, `DualSlamCastleGate`).
  - *Pure Mathematical Puzzle:* `PhaseStudyCircle_Fase1..3`.
  - *Hybrid (Obstacle + Math Puzzle):* `Stage_Puzzle_01`, `02`, `03` (*Capsule Coaster* — mengemudi kapsul berpindah rel & menahan tombol tepat waktu sambil mengidentifikasi bangun ruang 3D).
- **Materi & Catatan Teknis:** **7 bangun ruang aktif** (`Kubus`, `Balok`, `Bola`, `Tabung`, `Kerucut`, `Prisma`, `Limas`; **`Torus` dikonfirmasi dikecualikan** di scene & kode). Catatan: Fase 1–2 di *scene* menggunakan skrip **`Assets/Scripts/Chapter3/CapsuleRide/*`** (bukan `Chapter2/CapsuleRide/`), sedangkan Fase 3 menggunakan `Fase2QACoopManager.cs`.
- **Kerja Sama, Sukses/Gagal & Syarat Selesai:** Wajib 2 pemain di 3 *Study Circle*, *Capsule Ride* Fase 1–2 (1 menyetir, 1 menahan tombol; tukar di Trip 2), Fase 3 (`waitForPartner: 1`, komunikasi silang), `Z0_Climb_RisingBridge`, `Adv3_Conduit`, `Adv4` Y-Fork, `Adv3_DualWindBeacon`, dan `Adv4_VictoryPlates_Gate`. Menabrak gerbang salah/terlambat menekan tombol menyebabkan *crash* kapsul, reset kedua pemain/stasiun, dan pengacakan ulang seluruh baris.
- **18 `SimpleCheckpoint` (semua `requireBothPlayers: 1`):** `CP_Z0_Start` (init), `0B_Overlook`, `1_PreF1`, `2_Fase1Start`, `3_Fase1End`, `3B_Adv1Start`, `4_CavernExit`, `5_Fase2Start`, `6_Fase2End`, `6B_RiverDock`, `6C_SkatingCorner`, `7_Adv3Start`, `7B_PreSnowball`, `7C_ConduitStart`, `8_Fase3Start`, `9_Fase3End`, `10_Delta`, `11_PreGate`.

### D.3 Chapter 3 — *Arid Canyon & Desert Ruins* (`Assets/Scenes/SC_Chapter3-Revisi.unity`)
- **Konsep Lingkungan:** Ngarai batu kering dan reruntuhan gurun keemasan (`Ch3_DesertCanyon_Skybox.mat`), tebing strata di atas jurang dengan `6` `AbyssKillZone`, kolam oasis, dan transisi bebatuan berlumut menuju dataran tinggi.
- **Urutan Area & Aktivitas (Z ≈ `-130` → `+1378`):**
  1. `Arrival_CanyonPortalWall` / `ArrivalPortal_FromCh2` → `CP_Z0_Start` → `NPC_Tutorial_Ch3_Start`.
  2. `Zone_Ch3_00_FrostMeltTrail`: `Z0_MirageIntro` (`MirageRelayBridge`), `2× RuinShockwavePillar`, `Z0_Quicksand_Slab_1/2` (`QuicksandSinkSlab`), `2× RuinShockwavePillar`.
  3. **NetBuild Fase 1 — `Tangga Balok`** (`Structure_Stairs_Phase1`, `6` slot Balok, `4` platform `A..D`, `NPC_Tutorial_Ch3_Fase1`, `Ch3_Materi_Fase1`).
  4. `Zone_Ch3_01_TilesAndPendulums`: `Adv1_Quicksand_1_Slab_1..3`, `RuinShockwavePillar` (total `7` di zona ini), `Adv1_OasisFerry_Ferry_A/B` (`SandstoneFerrySlab`), `Adv1_Quicksand_Long_Slab_1..3`.
  5. **NetBuild Fase 2 — `Jembatan Pilar`** (`Structure_Bridge_Phase2`, `12` slot = `6 Tabung + 6 Balok`, `6` platform `A..F`, `NPC_Tutorial_Ch3_Fase2`, `Ch3_Materi_Fase2`).
  6. `Zone_Ch3_02_WindAndOrbs`: `RuinShockwavePillar` (`5`), `Adv2_Wind_1..4` (`PeriodicWindZoneObstacle`), `Adv2_Mirage_Gorge` (`MirageRelayBridge`).
  7. **NetBuild Fase 3 — `Istana Kerajaan`** (`Structure_Castle_Phase3`, `14` slot = `4 Tabung + 4 Kerucut + 5 Balok + 1 Prisma`, `8` platform `A..H`, `NPC_Tutorial_Ch3_Fase3`, `Ch3_Materi_Fase3`) + `RealMonument_CitadelCastle_Phase3` (`CitadelDrawbridgeController`).
  8. `Zone_Ch3_03_GeysersAndSeesaw`: `RuinShockwavePillar` (`4`), `BounceSandGeyser` (`8× BouncyPadObstacle` di W1/W2/W3), `Adv3_Quicksand_Climb_Slab_1/2`, `Adv3_Mirage_Summit` (`MirageRelayBridge`), `Adv3_TwinVictorySeals` (`SimpleSymbolPlatePuzzle` simultan), `NPC_Tutorial_Ch3_End`.
  9. **Goal:** `PaperFragment_Ch3` (`page_ch3`), `Ch3_FinalCastle_Canyon`, `Victory_CanyonPortalWall`, `Portal_To_SC_Chapter4-Revisi` (`requireBothPlayers: 0`).
- **Klasifikasi:**
  - *Pure Obstacle:* `Zone_Ch3_00..03` — `MirageRelayBridge` (`×3`), `RuinShockwavePillar` (`×20`), `QuicksandSinkSlab` (`×10`, kecepatan leleh mengikuti ukuran Poly: Kecil `0,35×`, Normal `1,0×`, Besar `2,0×`), `SandstoneFerrySlab` (`×2`), `PeriodicWindZoneObstacle` (`×4`), `BouncyPadObstacle` (`×8`), `Adv3_TwinVictorySeals`.
  - *Pure Mathematical Puzzle:* `NetBuild` Fase 1–3 (`Structure_Stairs/Bridge/Castle` — memilih jaring-jaring 2D yang benar & menghindari pengecoh, melipat dengan *timing bar* `NetBuildMinigame`). *(Berjalan antar platform ringan tanpa bahaya.)*
  - *Hybrid:* Tidak ada penggabungan *hazard* aktif di dalam satu loop *minigame* pelipatan.
- **Materi:** **Jaring-jaring 6 bangun ruang** (`Balok`, `Tabung`, `Kerucut`, `Prisma Segitiga`, `Kubus`, `Limas Segiempat`).
- **Kerja Sama, Sukses/Gagal & Syarat Selesai:** `NetBuild` dapat dijalankan 2 pemain bersamaan (`NetFoldingSplitScreenHUD`), tetapi juga dapat diselesaikan solo; `MirageRelayBridge` dirancang untuk *relay* tahan altar. *Net* pengecoh yang selesai dilipat ditolak & dihancurkan (`RejectSolidRoutine`, tanpa reset level). Selesai saat `PaperFragment_Ch3` diambil & memasuki portal ke `SC_Chapter4-Revisi`.
- **12 `SimpleCheckpoint`:** `CP_Z0_Start` (init), `CP_Z0_Mid`, `Checkpoint_0_Start` *(both=0)*, `CP_Adv1_A`, `CP_Adv1_B`, `Checkpoint_1_Fase2Start`, `CP_Adv2_A`, `CP_Adv2_B`, `Checkpoint_2_Fase3Start`, `CP_Adv3_A`, `CP_Adv3_B`, `CP_Adv3_D`.

### D.4 Chapter 4 — *Sky-Citadel* Terintegrasi (`Assets/Scenes/SC_Chapter4-Revisi.unity`)
- **Konsep Lingkungan:** Menggabungkan konten Chapter 4 (Taman, Sumur, Katapel) dan Fase 3 Chapter 5 (Menara Kincir, *Vacuum*, Pohon Raksasa) dalam tema **Sky-Citadel V3** di atas lautan awan (`Ch4_SkyCitadel_Skybox.mat`, `Ch4_SkyOceanVista`, `Ch4_SkyRainbow`, `Ch4_SkyWaterfall`, `Ch4_VolumetricCloudMist`). *Tidak ada* `TrianglePond` maupun `PigeonHouse_Cube` di scene ini.
- **Urutan Area & Aktivitas (Z ≈ `-139,2` → `+606`):**
  1. `Act1_NaturalSkyHighlands`: `ArrivalPortal_FromCh3` → `CoopSlideBridge_01` → `SkyPulleyLift_01` → `CoopSlideBridge_02` → `SkyPulleyLift_02`.
  2. **Pulau 1 — Fase 1A & 1B (`Stage_Phase_1`):** `NPC_Petani_1` (*Budi*), `GardenPlot_Phase1` (Persegi → Persegi Panjang acak), `WellPlot_Phase1` + `Well_WaterPumpStation` (Lingkaran `r=7` → `4×` pompa biru) dengan `PaperGrid_Phase1` & `Chalkboard_Phase1` bersama → membuka `Bridge_1to2_Barrier`.
  3. `Act2_CastlePrecinct` (Run 1→2): `Ch4V2_GrandCastle_EntryGate`, `CastlePistonPusher_01..02`, `CoopSlideBridge_03`, `CastlePistonPusher_03..04`, `CoopSlideBridge_04`.
  4. **Pulau 2 — Fase 2 (`Stage_Phase_2`):** `NPC_Petani_2` (*Sari*), `PaperGrid_Phase2`, `Chalkboard_Phase2`, `CoveredBridge_Phase2` (Prisma Segitiga Sama Kaki, *volume-first*, `singleFixedPreset: 1`) → membuka `Bridge_2to3_EntranceGate`.
  5. `Act2_CastlePrecinct` (Run 2→3): `RotatingSkyGear_01..04` (berputar `±20°–24°/s`), `CastlePistonPusher_05..06`.
  6. **Pulau 3 — Fase 3 (`Stage_Phase_3`):** `NPC_Petani_3` (*Bima*), `PaperGrid_Phase3`, `Chalkboard_Phase3`, `CatapultLauncher_Phase3` (Kubus V → Balok Lp → Bola Lp → `6×` pompa pneumatik bergantian → kedua pemain wajib naik → peluncuran parabola `2,2 s`, puncak `26,5 m`).
  7. **Pulau 4 — Fase 4 (`Island_Phase4`):** `NPC_Surya_4` (*Surya*), `PaperGrid_Phase4`, `Chalkboard_Phase4`, `Plot_Phase4_CylinderSilo` (Tabung Lp → V → Luas Baling-baling, preset acak Set A/B/C) → mengalirkan daya ke `Windmill_To_Vacuum_PowerCable`.
  8. **Klimaks (`Finale_Vacuum_And_GiantTree`):** `Vacuum_PowerSlamButton_Host` (`Chapter5VacuumSlamSwitch`, wajib *Ground Slam*), `Finale_CardboardVacuum` (P1 geser kenop *pitch* `0°–38°` dengan kontak tubuh; P2 tunggangi ujung selang *yaw* `-34°..+52°`), `Finale_GiantPapercraftTree` (`12× Chapter5TreeLeafCluster`), `Sobekan_Kertas_Keramat` (`TheMissingPagesItem`, `deferVictoryToCastleAltar: 1`).
  9. **Ending (`Act3_EnterableGrandSkyCastle`):** `Bridge_Phase4ToTree_Barrier` turun, pintu emas `Ch4V2_CastleGateDoors` terbuka (`104°`), masuk ke `GrandReunionAltar_Center` (`radius: 7,2 m`) → `VictoryEndingManager`.
- **Klasifikasi:**
  - *Pure Obstacle:* `CoopSlideBridge_01..04`, `SkyPulleyLift_01..02`, `CastlePistonPusher_01..06`, `RotatingSkyGear_01..04`, `Finale_CardboardVacuum` + `GiantPapercraftTree` (aksi fisik ko-op tanpa input soal matematika), `GrandCastleClimaxAltar`.
  - *Pure Mathematical Puzzle:* `Phase_1` Taman Herbal (keypad), `Phase_2` Jembatan Galeri (keypad), `Phase_4` Menara Kincir (keypad).
  - *Hybrid (Obstacle + Math Puzzle):* `Phase_1b_Well_Manager` (keypad luas lingkaran → `4×` pompa kaki) dan `Phase_3` `CatapultLauncher_Phase3` (3 input rumus perakitan → `6×` pompa bergantian → naik berdua & peluncuran).
- **Kerja Sama, Sukses/Gagal & Syarat Selesai:** **Wajib 2 pemain** pada **Katapel Fase 3** (`_polyBoarded && _ollyBoarded`) dan **Vacuum Finale** (stasiun *pitch* P1 + stasiun *yaw* P2). Salah jawaban *keypad* ditolak dengan silang merah; khusus Fase 4, preset soal langsung **diacak ulang** (`RollDifferentPreset()`). Selesai saat `GrandReunionAltar_Center` dipicu.
- **4 `SimpleCheckpoint`:** `Checkpoint_0_Start` (init, `both=0`), `Checkpoint_1_Phase2` (`both=1`), `Checkpoint_2_Phase3` (`both=1`), `Checkpoint_3_Phase4` (`both=0`).
- **Kill Zones:** `SafetyKillZone` (`Y=-18`), `SkyKillZone_Tier1_Ph1Adv1` (`Y=-10`), `SkyKillZone_Tier2_Ph2Adv2` (`Y=4`), `SkyKillZone_Tier3_Ph3Ph4` (`Y=20`).

---

## E. Pemetaan Materi Pembelajaran

> **Peringatan Akademik:** Kesesuaian materi, tingkat kesulitan, maupun satuan ukur terhadap dokumen **Kurikulum Nasional (Kelas IV / V SD)** **`[Belum Diverifikasi]`** secara resmi oleh ahli materi/guru. Tabel di bawah murni mendokumentasikan apa yang **benar-benar diimplementasikan** di *source code* dan *scene*.

| Chapter | Nama Puzzle | Materi Matematika | Tujuan Pembelajaran yang Dituju *(berdasarkan desain)* | Aturan Puzzle | Contoh Soal / Perhitungan Aktual di Kode | Solusi Puzzle | Bentuk Umpan Balik | Mekanisme Kerja Sama |
|---|---|---|---|---|---|---|---|---|
| **Ch.1** | `Stage_Puzzle_01` (*Glass Bridge* Fase 1) | Bangun datar lengkung (`Lingkaran`, `Elips`, `Oval`) | Mengenali bentuk & nama bangun datar lengkung | 8 langkah × 3 lajur; 1 benar, 2 pecah; giliran 1 langkah/orang; *hint* `60 s` | `Geometry2DDatabase`: `Lingkaran` (`K=2πr, L=πr²`), `Elips` (`L=πab`), `Oval` (kurva telur asimetris) | Injak model 3D sesuai teks nama di ubin tengah rekan | Hijau/emisif + *chime* (benar); kaca pecah 6 serpihan + *shake* + respawn & acak ulang (salah) | Rekan membaca ubin teks petunjuk untuk pelompat |
| **Ch.1** | `Stage_Puzzle_02` (*Glass Bridge* Fase 2) | Keluarga segitiga (`Sama Sisi`, `Sama Kaki`, `Siku-Siku`, `Tumpul`) | Membedakan jenis segitiga | 8 langkah; giliran 2 langkah/orang; *hint* `70 s`; anti-skip | `Sama Sisi` (`K=3s, L=(s²√3)/4`), `Sama Kaki` (`L=½at`), `Siku-Siku` (`a²+b²=c²`), `Tumpul` (`>90°`) | Pilih bentuk 3D sesuai petunjuk rekan | Sama seperti Fase 1 | Giliran & petunjuk silang |
| **Ch.1** | `Stage_Puzzle_03` (*Glass Bridge* Fase 3) | Keluarga segiempat (`Persegi`, `Persegi Panjang`, `Belah Ketupat`, `Jajar Genjang`, `Trapesium`) | Membedakan 5 bangun segiempat | 8 langkah; giliran 3 langkah/orang; *hint* `80 s` | `Persegi` (`L=s²`), `Persegi Panjang` (`L=pl`), `Belah Ketupat` (`L=½d1d2`), `Jajar Genjang` (`L=at`), `Trapesium` (`L=½(a+b)t`) | Pilih model 3D sesuai teks petunjuk | Sama seperti Fase 1 | Giliran & petunjuk silang |
| **Ch.1** | `Stage_Puzzle_04` (*Glass Bridge* Fase 4) | Campuran 2D (5 bangun berpalet warna unik) | Membedakan lintas keluarga bangun datar | 8 langkah; giliran 4 langkah/orang; *hint* `90 s`; ≥1 kurva, ≥1 segitiga, ≥1 segiempat | 1 bangun per warna (`#8ecae6`, `#219ebc`, `#023047`, `#ffb703`, `#fb8500`) | Pilih bentuk sesuai petunjuk rekan | Sama seperti Fase 1 | Giliran & petunjuk silang |
| **Ch.2** | `Stage_Puzzle_01` (*Capsule Coaster* Fase 1) | Bangun ruang: `Kubus`, `Balok`, `Tabung` | Mengenali visual 3D kubus, balok, tabung | 6 baris × 3 lajur; 1 kapsul/trip (`speed: 7,5 m/s`); tombol tahan (`boxHoldRadiusXZ: 1,45`) | Contoh urutan YAML: Row1=`Kubus`, Row2=`Tabung`, Row3=`Balok`, Row4=`Tabung`, Row5=`Balok`, Row6=`Kubus` (pengecoh `Limas/Kerucut/Bola/Prisma`) | Rekan menahan `ShapePressureButton` sesuai gerbang di jalur | Pintu engsel membuka `90°` + lonceng (benar); *crash* kapsul + reset & acak ulang (salah) | 1 naik kapsul, 1 tekan/tahan tombol di stasiun; tukar di Trip 2 |
| **Ch.2** | `Stage_Puzzle_02` (*Capsule Coaster* Fase 2) | Bangun ruang: `Bola`, `Kerucut`, `Limas` | Mengenali visual 3D bola, kerucut, limas | Sama seperti Fase 1 | Contoh YAML: Row1=`Bola`, Row2=`Limas`, Row3=`Kerucut`, Row4=`Limas`, Row5=`Kerucut`, Row6=`Bola` | Tahan tombol sesuai bentuk gerbang | Sama seperti Fase 1 | Sama seperti Fase 1 |
| **Ch.2** | `Stage_Puzzle_03` (*Dual-Track Q&A* Fase 3) | 7 Bangun ruang tanpa *Torus* | Menguji identifikasi nama↔bentuk 3D | 2 pod paralel (`waitForPartner: 1`); 8 baris soal/jawaban bergantian antara Track A & B | Contoh YAML: `Prisma, Prisma, Tabung, Bola, Bola, Limas, Bola, Limas` (acak ulang saat *crash*) | Sebutkan nama dari `Fase2AnswerGate` agar rekan memilih `Fase2TargetGate` benar | Panel berubah hologram & terbuka `90°`; dinding es hancur Voronoi (benar); *crash* kedua pod & acak ulang (salah) | Wajib 2 pemain berkoordinasi lintas jalur |
| **Ch.3** | `NetBuild` Fase 1 (`Tangga Balok`) | Jaring-jaring `Balok` (`2,0×2,0×3,6`) | Menghubungkan jaring 2D ke bangun 3D balok | 6 slot `Balok`, 4 platform (`2` benar, `2` pengecoh `Kubus/Tabung`); *timing bar* `needleSpeed=2,2`, hijau `±0,07` = `+33,33%` | Lipat engsel jaring `0° → 90°` 3× kena zona hijau = `100%` | Pilih & lipat `6× Balok` | Garis lipat hilang → solid terbang Bezier `1,35 s` → tangga terwujud (`_RevealProgress`); pengecoh terlempar & hancur | Paralel 2 pemain melipat berbeda *net* (`NetFoldingSplitScreenHUD`) |
| **Ch.3** | `NetBuild` Fase 2 (`Jembatan Pilar`) | Jaring-jaring `Tabung` & `Balok` | Membedakan jaring tabung & balok dari pengecoh | 12 slot (`6 Tabung + 6 Balok`), 6 platform (pengecoh `Kerucut/Prisma/Kubus/Limas`) | `Tabung`: *chain-roll* `90°` + step `24°` + tutup `±90°`; `Balok`: `90°` | Lipat `6× Tabung` & `6× Balok` | Jembatan terpasang & transformasi magis | Paralel (opsional solo) |
| **Ch.3** | `NetBuild` Fase 3 (`Istana Kerajaan`) | Jaring-jaring `Tabung`, `Kerucut`, `Balok`, `Prisma` | Mengidentifikasi 4 jenis jaring sekaligus | 14 slot (`4 Tabung, 4 Kerucut, 5 Balok, 1 Prisma`), 8 platform (pengecoh `3 Kubus, 3 Limas`) | `Prisma`: miring `128,66°`, segitiga `90°`; `Kerucut`: *chain-roll* + tutup | Lipat seluruh 14 komponen | Istana terwujud & jembatan tarik turun (`CitadelDrawbridgeController`) | Paralel (opsional solo) |
| **Ch.4** | Fase 1A (`Taman Herbal`) | Keliling Persegi & Luas Persegi Panjang | Menghitung $K=4s$ & $L=p\times l$ | Acak tiap *Start* (`s∈[4..8]`, `p,l∈[3..8], p≠l`); *walk-on keypad* `0–9`, `HAPUS`, `ENTER` | Sampel YAML: `s=5` → $K=4\times 5 = 20$; `p=7, l=4` → $L=7\times 4 = 28$ | Injak angka `20`→`ENTER`, lalu `28`→`ENTER` | Centang/silang 3D, audio sintesis, bunga taman mekar | Opsional berbagi input keypad |
| **Ch.4** | Fase 1B (`Sumur Mata Air`) | Luas Lingkaran (`skipWellWallStage=1`) | Menghitung $L = \pi r^2$ ($\pi=22/7$) | Fixed `r=7 cm, d=14 cm` (memakai papan & keypad Fase 1), lalu `4×` injak pompa biru | $L = \frac{22}{7}\times 7^2 = 154\text{ cm}^2$ | Masukkan `154`, lalu pompa `4×` | Penutup sumur muncul, air mengalir, `Bridge_1to2_Barrier` terbuka | Pompa biru 2 pad (dapat solo/berdua) |
| **Ch.4** | Fase 2 (`Jembatan Galeri`) | Volume & Luas Permukaan Prisma Segitiga Sama Kaki (*volume-first*) | Menghitung $V$ lalu $L_p$ prisma segitiga | Fixed (`singleFixedPreset: 1`); keypad `m³` lalu `m²` | $a=6, t_1=4, s=5, t_2=5$: $V=\frac{1}{2}\times 6\times 4\times 5 = 60\text{ m}^3$; $L_p = 2(12) + (6+5+5)\times 5 = 104\text{ m}^2$ | Masukkan `60`, lalu `104` | Lantai & atap jembatan galeri terpasang, gerbang `Bridge_2to3_EntranceGate` turun | Opsional berbagi keypad |
| **Ch.4** | Fase 3 (`Katapel Pelontar`) | Volume Kubus, Luas Permukaan Balok & Bola | Menghitung $V$ kubus, $L_p$ balok & bola | Fixed 3 komponen (satuan campuran `dm`/`cm`!) + `6×` pompa bergantian + naik berdua | • Kubus $s=5\text{ dm}$: $V=5^3=125\text{ dm}^3$<br>• Balok $50\times 20\times 20\text{ cm}$: $L_p=2(1000+1000+400)=4800\text{ cm}^2$<br>• Bola $r=7\text{ dm}$: $L_p=4\times\frac{22}{7}\times 7^2=616\text{ dm}^2$ | Masukkan `125`, `4800`, `616`; pompa bergantian; naik berdua | *Wireframe* merah bila salah; konfeti & komponen muncul bila benar; peluncuran parabola | **Wajib 2 pemain** saat peluncuran; pompa bergantian bernilai `1,0` vs `0,45` |
| **Ch.4** | Fase 4 (`Menara Kincir Aether`) | Luas Permukaan Tabung, Volume Tabung, Luas Baling-baling Persegi Panjang | Menghitung $L_p$, $V$ tabung & $L=p\times l$ | Acak 3 preset (`singleFixedPreset: 0`); **salah = acak ulang preset berbeda** (`RollDifferentPreset()`) | • Set A ($r=7, t=3$, bilah $6\times 2$): `Lp=440, V=462, L=12`<br>• Set B ($t=8$, $8\times 3$): `Lp=660, V=1232, L=24`<br>• Set C ($t=10$, $9\times 4$): `Lp=748, V=1540, L=36` | Masukkan 3 angka sesuai preset aktif | Menara marmer, roda gigi emas, dan 4 layar baling-baling muncul; daya kabel menyala ke *Vacuum* | Opsional berbagi keypad; lanjut *Vacuum* wajib berdua |

> **Catatan Konsistensi Satuan (Temuan Faktual):** `Phase_1b` memakai `cm`/`cm²`, `Phase_2` memakai `m`/`m³`/`m²`, `Phase_3` mencampur `dm³`, `cm²`, dan `dm²` dalam satu fase, dan `Phase_4` memakai `m`/`m²`. Perlu dipertimbangkan untuk pembahasan desain soal/ahli materi di skripsi.

---

## F. Aset dan Visual

### F.1 *Art Direction* & *Stylized Papercraft*
- Mengusung estetika ***Tearaway / Papercraft*** (kertas lipat, karton bergelombang, potongan *solid-color* cerah, sudut tajam ber-*flat shading*, dan lentera hangat).
- Menggunakan **5 *modular environment kits***: `TearawayJungleKit` (`146` FBX, `36` MAT, `79` prefab), `TearawaySnowKit` (`142` FBX, `1` prefab), `TearawayCanyonKit` (`57` FBX, `56` MAT), `TearawaySkyCitadelKit` (`66` FBX, `58` MAT), dan `TearawayCoastalKit` (`33` FBX).

### F.2 Teknik 3D Modeling, *Low-Poly*, & *Modular Modeling*
- **`Tools/Blender/` (`43` file `.blend`, `58` skrip Python Blender 4.5):**
  - Geometri prosedural `bmesh`: **`46/58`** skrip.
  - *Flat shading* (`shade_flat` / `use_smooth = False`): **`36/58`** (vs *smooth shading* `4/58`).
  - *Procedural noise/random displacement*: **`29/58`**.
  - Tekstur prosedural Python (`PIL`/`numpy`): **`29/58`** (serat kardus kraft, alur gelombang, motif chevron/spiral).
  - Operasi UV: **`12/58`**; `bevel()`: **`10/58`**; `triangulate`: **`9/58`**; *auto-smooth/sharp*: **`8/58`**; *solidify*: **`3/58`**; *vertex colors*: **`1/58`**.
  - `Boolean`, `Decimate`, `Subsurf`: **`0/58`**.
- **Pipeline Ekspor Non-Destruktif:** `Tools/Blender/export_blend_to_fbx.py` (sesuai aturan `.agents/rules/blender-approval-gate.md`: pratinjau GUI Blender → persetujuan pengguna → ekspor FBX `FBX_SCALE_ALL`, `add_leaf_bones=False`, `use_armature_deform_only=True`). Total **`.fbx` di `Assets/`: `542` file**.

### F.3 *Rigging* & Animasi
- **Animator Controllers (`3` file `.controller`, `0` file `.anim` — seluruh klip tertanam di `.fbx`):**
  1. `Assets/Assets/Animator/PolyAnimator.controller` — 1 *layer*, `10` parameter, `8` *state*, `7` klip FBX (`Poly_Final/ANIM/`: `idle`, `walk`, `Running`, `First Jump`, `Second Jump`, `Slam`, `Size Shifting`).
  2. `Assets/Assets/Animator/OllyAnimator.controller` — **2 *layer*** (`Base Layer` + `Upper Body Layer` dengan `OllyUpperBodyMask.mask`), `10` parameter; `Double Jump` memakai ulang `Poly_Final/ANIM/Second Jump.fbx`.
  3. `Assets/TearawayJungleKit/GuideCharacter/Animations/CalculatorGuide_Animator.controller` — `Generic`, `1` parameter (`IsTalking`), `2` *state* (`HoverFly`, `TalkFly`).
- **Tulang / *Armature* & *SkinnedMeshRenderer*:**
  - **Poly** (`Poly_Final/Poly.fbx`, Humanoid): **`34` tulang**, `1` SMR (`tripo_node_06a30f63`).
  - **Olly** (`Olly_Final/Olly_Rigged.fbx`, Humanoid): **`61` tulang**, `3` SMR (`Temp_Olly_Body`, `Olly_Hair_Braid_R`, `Olly_Hair_Braid_L`) + **`SecondaryBonePhysics.cs`** (*Verlet spring-damper* `LateUpdate`, maks `3` substep `1/60 s`, `10` rantai: `Braid_L/R` 7 tulang + `8` rantai rok 2 tulang, `8` kapsul kolisi).
  - **Mr. Kalkulator** (`CalculatorGuide_Rigged.fbx`, Generic): **`9` tulang**, `8` SMR (`Body_Chassis`, `Face_Screen`, `Keypad_Buttons`, `Arm_L/R`, `Leg_L/R`, `Cape_Hero`).
  - **`CardboardVacuum_Machine.fbx`** (Generic): **16 tulang** (`Vacuum_Hose_Armature`: `HoseBone_00..15`).
  - **`CatapultLauncher_Rigged.fbx`** (Generic): **2 tulang** (`Bellows_Armature`).
  - **`WindFan_Ribbons.blend`** (`Tools/Blender/VFX/`): **4 tulang** (`.blend` saja, belum ditemukan FBX terpisah di `Assets/`).
- **Animasi Prosedural:** `JuiceSquashStretch.cs` (*spring-damper* visual-only pada *child* agar tidak mengganggu skala kolisi `PolyController`, mendukung `SettingsService.ReduceFlashing`).

### F.4 Material, Tekstur, Shader, Pencahayaan & URP
- **Material (`857` `.mat`, excl. TMP Examples):** `574` `URP/Lit`, `97` `URP/Simple Lit`, `8` `URP/Particles/Unlit`, `3` `TMP_SDF-Mobile`, **`175` memakai shader kustom**.
- **Tekstur (`318`, excl. TMP Examples):** `296` `.png`, `22` `.jpg`, `0` `.tga/.exr/.hdr` (`201` UI/screenshot + `117` tekstur 3D/karakter/VFX).
- **Shader Kustom (`23` `.shader` non-TMP, `0` `.shadergraph`):** `URP_Cardboard_Triplanar.shader` (`54` mat), `Ch3_WindSwayLit.shader` (`26`), `URP_Tearaway_JunglePaper.shader` (`24`), `Ch4_WindSwayLit.shader` (`18`), `Ch2_WindSwayLit.shader` (`12`), `URP_VFX_StylizedShockRing.shader` (`7`), `Ch3_NetPaperEdgeLit.shader` (`6`), `URP_VFX_PaperConfetti.shader` (`5`), `DreamyIslandSkybox.shader` (`5`), `Ch3_SunShaftBeam.shader` (`3`), `Ch4_SkyOceanVista.shader` (`2`), `LaserNoiseEmissive.shader` (`2`), `Ch4_VolumetricCloudMist.shader` (`2`), serta masing-masing 1 mat untuk `Ch3_MagicMaterializeLit`, `URP_VFX_DropShadowRing`, `Ch4_SkyWaterfall`, `Ch4_SkyRainbow`, `URP_StylizedLiquidWater`, `URP_VFX_TelekinesisBeam`, `LitCloudPuff`, `VolumetricTractorBeam`, `URP_Tearaway_FrostIce`. (`Ch3_QuicksandDissolveLit.shader` = `0` `.mat` terpasang.)
- **Pencahayaan Scene:** **`0` *baked lightmap* / `0` `LightingData.asset`** — seluruh `Directional Light` aktif bertipe **Realtime** (`m_Lightmapping: 4`) dengan *Soft Shadows*, *Ambient Trilight*, kabut `Exp2`, dan *skybox* `DreamyIslandSkybox.shader`. Ch.3 & Ch.4 menambah *RimFillLight* tanpa bayangan.
- **URP (`Assets/Settings/PC_RPAsset.asset`, `PC_Renderer.asset`):** `URP 17.6.0`, **Forward+** (`m_RenderingMode: 2`), `GPU Resident Drawer` (`Instanced Drawing` + *GPU Occlusion Culling*), `SRP Batcher`, `HDR`, `Soft Shadows`, `SSAO` (`Downsample: 1`, `Intensity: 0.9`, `Radius: 0.65`). *(Nilai dasar `PC_RPAsset`: `MSAA: 1`, `RenderScale: 0.8`, `ShadowDistance: 25`, `Cascade: 1` di-override saat runtime oleh `SettingsService.Initialize()` dengan preset default **`High`**: `SMAA`, `2× MSAA`, `100%`, `80 m`, `4` cascades.)*
- **Post-Processing Volume Profiles:**
  - Ch.1 (`Chapter1_Dreamy_PostProcessProfile.asset`): **Aktif** (`ACES`, `Bloom 0.78`, `SplitToning`, `ColorAdjustments`, `Vignette 0.12`).
  - **Ch.2 (`Chapter2_HD_PostProcessProfile.asset` & `Ch2_Snow_VolumeProfile.asset`):** **`[BUG DIKETAHUI]`** — **kosong/rusak** (`4` dan `5` referensi `{fileID: 0}` null!).
  - Ch.3 (`Ch3_Cinematic_VolumeProfile.asset`): **Aktif** (`ACES`, `Bloom 0.68`, `ColorAdjustments`, `SplitToning`, `Vignette 0.12`).
  - Ch.4 (`Ch4_SkyCitadel_VolumeProfile.asset`): **Aktif** (`ACES`, `Bloom 0.58`, `ColorAdjustments`, `SplitToning`, `Vignette 0.18`). *(Terdapat duplikat tak terpakai di `Materials/Chapter4` berisi 3 null ref.)*

### F.5 Aset Buatan Sendiri vs Pihak Ketiga (Sumber & Lisensi)

| Kategori | Bukti File | Status Kepemilikan / Sumber / Lisensi |
|---|---|---|
| **Lingkungan, Prop, Kastil, Mesin, VFX 3D** | `Tools/Blender/*.blend`, `*.py`, `Assets/Tearaway*Kit/` | **Buatan proyek** (prosedural skrip Python Blender 4.5 + suntingan GUI). |
| **Model Karakter Utama (`Poly`, `Olly`)** | `Assets/Assets/Characters/{Poly,Olly}*/` — tekstur bernama `tripo_image_*` / `tripo_rgb_*` | **`[Parsial / Perlu Verifikasi Lisensi]`** — prefiks `tripo_*` mengindikasikan kemungkinan generasi dari alat AI *Tripo*, tetapi **tidak ada** file lisensi, catatan sumber, atau file `.blend` asli di repositori. |
| **UI, Papan Tulis, Poster Materi** | `Assets/UI_Design/poly_olly_ui.figcraft`, `Tools/generate_storybook_prompts_and_chalkboards.py`, `Assets/Assets/Prefabs/materi/` | UI FigCraft & papan tulis Python PIL dibuat dalam proyek; sumber ilustrasi `materi/*.jpg/*.png` tidak dicatat lisensinya di repositori (`[Belum Terverifikasi]`). |
| **Font `Fredoka`** | `Assets/Assets/Fonts/Fredoka/Fredoka-{Regular,SemiBold,Bold}.ttf` | **Pihak ketiga** — metadata biner TTF memuat `Version 2.001, The Fredoka Project Authors, http://scripts.sil.org/OFL` (SIL Open Font License); **file `OFL.txt` terpisah belum disertakan**. |
| **TextMesh Pro & Font Bawaan** | `Assets/TextMesh Pro/Fonts/` (`LiberationSans - OFL.txt`, `Anton`, `Bangers`, `Oswald`, `Roboto - AFL`, `Unity - OFL.txt`) | **Pihak ketiga (paket Unity TMP)** dengan lisensi OFL/AFL (*kecuali `Electronic Highway Sign.TTF` tanpa file lisensi*). |
| **Audio & Tool Sintesis** | `Assets/Audio/*.wav` (dihasilkan `Tools/Audio/*.py`), `FluidSynth v2.6.3`, `FluidR3_GM.sf2`, `GeneralUser-GS.sf2` | Audio hasil generasi lokal/prosedural (`numpy`/`midiutil`/`pedalboard`). **Pihak ketiga yang dibundel di `Tools/Audio/`:** FluidSynth `v2.6.3`, `FluidR3_GM.sf2` *(komentar kode menyebut MIT)*, `GeneralUser-GS.sf2` — **tidak ada file lisensi terpisah** di folder tersebut. |
| **Unity Template & Packages** | `Assets/TutorialInfo/`, `Packages/manifest.json` | Bawaan Unity Technologies + `com.annulusgames.lit-motion` (GitHub, *tidak dipakai di kode runtime*). Tidak ada penanda Mixamo, Sketchfab, atau Asset Store. |

---

## G. User Interface

### G.1 Komponen UI & Klasifikasi (Diegetic / Non-Diegetic / Spatial)
Seluruh 18 skrip di `Assets/Assets/Scripts/UI/` beserta mode Canvas:

| Fitur / Modul | Script / Prefab | Render Mode | Kategori UI | Keterangan Teknis |
|---|---|---|---|---|
| **Title & Main Menu** | `TitleScreenOverlayController.cs`, `MainMenuController.cs`, `MainMenuBackdropController.cs` (`SC_MainMenu` + `SC_MainMenu_Backdrop3D`) | `ScreenSpaceOverlay` + Diorama 3D | Non-diegetic + Diegetic | *Press Any Key* → `New Game` (`ConfirmDialog` bila ada save), `Continue` (cek `HasSave()`), `Settings`, `Exit`. **Tidak ada layar Chapter Select.** |
| **Join Manager** | `JoinManagerController.cs`, `JoinManagerPanel.cs`, `PlayerSlotAssignment.cs`, `CoopCharacter3DStage.cs` | `ScreenSpaceOverlay` + `512×512` RT 3D | Non-diegetic | UI 3 kolom (`Poly | 4 Baris Perangkat | Olly`), pratinjau 3D karakter di `y = -480`, aturan R1–R10. |
| **Pause Menu** | `PauseMenuController.cs` (`Resources/Prefabs/PauseMenuCanvas.prefab`) | `ScreenSpaceOverlay` (`m_RenderMode: 0`) | Non-diegetic | `Esc`/`P`/`Start`/`Select`; `timeScale=0`, `AudioListener.pause=true`; opsi `Resume`, `Journal`, `Controls`, `Settings`, `Back to Main Menu`. |
| **Settings** | `SettingsPanel.cs` | `ScreenSpaceOverlay` | Non-diegetic | 3 tab: **Kontrol** (Sensitivitas Kamera/Mouse, Invert Y, Vibrasi, panduan tombol *read-only*, Reset), **Suara** (Master, Music, SFX), **Grafis** (10 opsi + preset Low/Med/High/Ultra). *`ScreenShakeStrength` & `ReduceFlashing` belum memiliki baris UI.* |
| **HUD In-Game** | `VehicleOperatingHUD.cs` (`sortingOrder=140`), `NetBuildChecklistHUD.cs`, `NetFoldingSplitScreenHUD.cs`, `CatapultFigcraftHUD.cs` | `ScreenSpaceOverlay` | Non-diegetic | `VehicleOperatingHUD` bergeser `anchorX = 0,25/0,75` saat *split-screen*. **`CatapultFigcraftHUD` saat ini dinonaktifkan (`HideAll()` di dalam kedua metode tampil).** |
| **Loading Screen** | `LoadingScreenController.cs` (`sortingOrder=500`), `LoadingScreen3DStage.cs` | `ScreenSpaceOverlay` + `512×288` RT 3D | Non-diegetic | Animasi Poly & Olly berlari monokrom (`UnscaledTime`, min `1,65 s`) khusus transisi `SC_Chapter1..4-Revisi`. |
| **Tutorial & Dialog** | `TutorialNpc.cs`, `CalculatorGuideVisual.cs`, `TutorialGuideUI.cs` (`sortingOrder=999`) | Diegetic (NPC + wajah 2D) + `ScreenSpaceOverlay` | Diegetic + Non-diegetic | Penggantian token dinamis `{INTERACT}` / `{JUMP}`, isolasi tombol `[X]`, penutup `Q`/`B` (`0,25 s` debounce). |
| **Antarmuka Pembelajaran** | `GeometryStudyGuideUI.cs` (`StudyGuideCanvas.prefab`), `JournalPanelUI.cs`, `StudyMaterialConfig.cs` | `ScreenSpaceOverlay` | Non-diegetic | Kartu materi bergambar dari `Assets/Assets/Prefabs/materi/`; *Study Journal* dibuka via Pause atau `L1`/`Y`. |
| **Petunjuk Interaksi & Panel Dunia** | `InteractableUI.cs`, `Capsule_Ride_Section*.prefab` (`FloatingInteractCanvas`) | `WorldSpace` (`m_RenderMode: 2`) | **Spatial UI** | Ikon tombol *billboard* di atas objek interaktif (`PromptTargetPlayer`: `OllyOnly`/`PolyOnly`/`Anyone`). |
| **Konfirmasi & Kemenangan** | `ConfirmDialog.cs`, `VictoryEndingManager.cs` | `ScreenSpaceOverlay` | Non-diegetic | Fokus default `ConfirmDialog` di *Cancel* (indeks `0`). |
| **Papan Tulis & Tombol Lantai** | `ChalkboardController.cs`, `PaperNumberGrid.cs`, `ShapePressureButton.cs`, `Ch2_IceAnswerBarrier` | Objek 3D dalam dunia | **Diegetic** | Soal, satuan, centang/silang 3D, lingkaran pensil, dan label ubin berada langsung di dunia 3D. |

### G.2 Implementasi *Progressive Disclosure* (`[Terimplementasi]`)
1. **`TutorialNpc.cs`:** Tersembunyi saat jauh, muncul dengan ledakan `38` partikel *sparkle* & animasi *Ease-Out Back* saat pemain masuk `appearRadius = 6,8 m` (hilang di `11,5 m`).
2. **`InteractableUI.cs`:** Muncul hanya saat berada dalam jarak `maxDistance` (`8,0 m`) dan *viewport frustum*, serta tersembunyi saat objek dipegang Olly atau dialog aktif. *(Catatan faktual: **tidak ada** pengecekan occlusion raycast line-of-sight.)*
3. **`TutorialGuideUI.cs`:** Halaman dialog ditampilkan bertahap; tombol kanan berubah menjadi `"Materi"` hanya di halaman terakhir bila tersedia `StudyMaterialConfig`, menjaga pemain tetap terkunci mulus.
4. **`StudyJournalManager`:** Hanya menampilkan materi (`idMateri`) yang sudah pernah dibuka/ditemui pemain.
5. **`ChapterPortalGate.cs`:** Transisi status `Dormant` (`"BUTUH POTONGAN KERTAS"`) → `Activating` (`0,75 s`) → `Active` setelah `PaperFragment` diambil.
6. **`NetBuildChecklistHUD.cs`:** Muncul saat fase dimulai dan otomatis memudar (`0,85 s` jeda + `0,40 s` fade) setelah seluruh kebutuhan slot lengkap.
7. **`VehicleOperatingHUD.cs`:** Hanya tampil saat pemain menaiki kendaraan (`Catapult`, `Pig Ride`, `Capsule Pod`).

---

## H. Sistem Audio

- **`AudioManager.cs` (`Assets/Assets/Scripts/Audio/AudioManager.cs`, singleton `DontDestroyOnLoad`):**
  - **Voice Pool:** `24` `AudioSource` (`Voice_00..23`, *round-robin*, *steal oldest*, nol alokasi runtime untuk *one-shot*).
  - **Kurva Volume:** Kuadratik ke dB (`20 × log10(g²)`, rentang `-80..0 dB`) untuk `MasterVolume`, `MusicVolume`, `SFXVolume`.
  - **Distance Culling:** Suara spasial (`customRolloff` atau `spatialBlend ≥ 0,80`) di-skip bila `(pos - listener)² > (MaxDistance + 2)²` sebelum mengambil *voice*.
  - **Combo & Fanfare:** `PlayCombo` menaikkan pitch sepanjang tangga pentatonik `{0,2,4,7,9,12,14,16,19,21,24}` (reset `1,6 s`); `PlayFanfare` memanggil `DuckMusic(-5,5 dB, 0,45 s, 0,65 s)` + kuantisasi *beat* opsional via `PlayScheduled`.
- **`AudioLibrarySO.cs` (`Assets/Resources/Audio/AudioLibrary.asset`):**
  - Memetakan seluruh **`117`** `SoundEventSO` (`Assets/Audio/Events/`: Ch1=`17`, Ch2=`10`, Ch3=`3`, Ch4=`3`, Ch5=`11`, Player=`23`, Shared=`26`, UI=`18`, VFX=`6`), **`13`** `AudioClip` loop langsung, dan **`6`** entri `sceneMusic` (`MainMenu` `106 bpm`, `Chapter1` `116 bpm`, `Chapter2` `108 bpm`, `Chapter3` `108 bpm`, `Chapter4` `118 bpm`, `Chapter5` `132 bpm`). *(Catatan: file `AudioId.cs` dan `ChapterAudioTrigger.cs` **tidak ada** di proyek.)*
- **`AudioMixer` (`Assets/Audio/Mixers/PolyAndOllyAudioMixer.mixer`):**
  - Hierarki: `Master` (*Compressor* `-2 dB`) → `MusicDuck` (*Duck Volume* sidechain `-20 dB`, ratio `2,8`) → `Music` (*Lowpass Simple*) | `SFX` → `SFX_Player`, `SFX_World` (*Send* → `MusicDuck`), `SFX_Ambience`, `UI`, `Fanfare` (*Send* → `MusicDuck`).
  - *Snapshot* **`Gameplay`**: `MusicDuck -5 dB`, `Lowpass 22.000 Hz`, `SFX_Player +2,5 dB`, `SFX_World +3 dB`, `SFX_Ambience -3 dB`, `UI +0,5 dB`, `Fanfare +2 dB`.
  - *Snapshot* **`Paused`** (transisi `0,16 s` / kembali `0,22 s`): `MusicDuck -11 dB`, `Lowpass 850 Hz`, `SFX_Player -6 dB`, `SFX_World -8 dB`, `SFX_Ambience -10 dB`, `UI` & `Fanfare` tetap.
- **Adaptive Music (*Base* & *Action* Layer):** 2-deck (`A`/`B`), masing-masing memiliki `baseStem` dan `actionStem` yang dijadwalkan presisi sampel lewat `AudioSettings.dspTime + 0,08` (`PlayScheduled`), *crossfade* `1,4 s`, intensitas *action stem* diperhalus secara eksponensial (`1 - exp(-3 × unscaledDt)`). Ambience juga memakai 2-deck terpisah.
- **Spatial Audio & *AudioListener* pada Split-Screen:** Hanya **1 `AudioListener`** yang aktif (`sharedCamera` saat bergabung; `polyCamera` saat *split* `>= 0,5`). `RemapToSplitScreenListener()` membandingkan jarak kuadrat ke Poly vs Olly; bila lebih dekat ke Olly, posisi suara ditransformasikan dari ruang lokal `"Olly Camera"` ke ruang *AudioListener* aktif. **`SplitScreen3DAudioRelay.cs`** memperbarui posisi *proxy* suara loop setiap `LateUpdate()`. Loop dunia memakai kurva *custom rolloff* 5-titik yang turun ke `0,0` di `maxDistance`.
- **SFX, Variasi & Cooldown (`SoundEventSO.cs`):** Seluruh `117` aset mengaktifkan `avoidRepeatLast = 1` (indeks acak anti-pengulangan berurutan), `volume: 0,55–1,0`, `volumeJitter` (default `(0,93; 1,00)`), `pitchRange: 0,92–1,08`, `cooldownSeconds: 0,03–0,3 s` (basis `Time.unscaledTime`), `minDistance: 4–16`, `maxDistance: 20–65`, dan `ignoreListenerPause = 1` pada `19` aset (`18` UI + `SE_Scene_Transition`). `PlayerAudioController.cs` menyesuaikan *pitch/stride/volume* langkah berdasarkan ukuran Poly serta material permukaan. `UIAudioBinder.cs` mengaitkan audio UI otomatis setiap `0,65 s`. `Chapter4AudioSynth.cs` menyediakan sintesis fallback `44.100 Hz` untuk mekanik Ch.4.

---

## I. Arsitektur Teknis

- **Versi Unity & Package Utama (`ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`):** Unity `6000.6.4f1`, C# (`426` skrip: `95` Editor, `297` runtime non-TMP, `34` TMP), `URP 17.6.0`, `Input System 1.20.0`, `uGUI 2.6.0`, `Test Framework 1.8.0`, `Timeline 6.6.0`, `AI Navigation 2.0.14`, `VFX Graph 17.6.0`, `Visual Scripting 1.9.12`. *Terpasang tetapi tidak dipakai di kode runtime:* `Cinemachine 6.6.0`, `LitMotion`.
- **Struktur Scene (`ProjectSettings/EditorBuildSettings.asset`, total `11` `.unity` di `Assets/Scenes/`):**
  - *Aktif di build (6):* `SC_MainMenu`, `SC_MainMenu_Backdrop3D`, `SC_Chapter1-Revisi`, `SC_Chapter2-Revisi`, `SC_Chapter3-Revisi`, `SC_Chapter4-Revisi`.
  - *Nonaktif (1):* `SC_Chapter5-Revisi` (`enabled: 0` — Fase 3 dipindah via `Chapter4And5MergeTool.cs`).
  - *Tidak masuk build (4):* `CharacterSelectScene`, `LocalLobbyPrototype`, `SampleScene`, `TearawayJungleKit_Showcase`.
- **Skrip Inti & Tanggung Jawab (Folder bersarang `Assets/Assets/Scripts/` + `Assets/Scripts/`):**
  - *Core (`PolyAndOlly.Core`):* `RuntimeEntityRegistry.cs` (*O(1) zero-alloc registry*), `CoopInputManager.cs` (*auto-spawn* pemain & *split-screen*), `SaveService.cs`, `SettingsService.cs`, `PlayModeStateReset.cs` (*Domain Reload disabled*), `DeveloperModeManager.cs`, `GameData.cs`.
  - *Lobby (`PolyAndOlly.Lobby`):* `PlayerSlotAssignment.cs`, `InputDeviceRegistry.cs`, `PlayerInputSource.cs`, `JoinManagerController.cs`, `LobbySessionData.cs`.
  - *Camera (`PolyAndOlly.Cameras`):* `DynamicSplitScreen.cs`, `CameraController.cs`, `CameraInputRouting.cs`.
  - *Player (`PolyAndOlly.Player`):* `BasePlayerController.cs`, `PolyController.cs`, `OllyController.cs`, `OllyTelekinesis.cs`, `PlayerSlam.cs`, `SecondaryBonePhysics.cs`.
  - *Audio & VFX:* `AudioManager.cs`, `AudioLibrarySO.cs`, `SoundEventSO.cs`, `SplitScreen3DAudioRelay.cs`, `PlayerAudioController.cs`, `UIAudioBinder.cs`, `VFXManager.cs` (pool maks `24`/ID), `GameFeelManager.cs` (*hit-stop*, *trauma shake*, *rumble*), `JuiceSquashStretch.cs`, `ParticleDistanceCuller.cs`.
  - *Chapter Flow (`Assets/Scripts/Common/ChapterPortal/`):* `ChapterPortalBiomePreset.cs`, `ChapterPaperFragmentPickup.cs`, `ChapterPortalGate.cs`, `ChapterPortalArrivalIntro.cs`, `AbyssKillZone.cs`, serta `SceneTransitionTrigger.cs`.
  - *Gameplay Chapter:* `Chapter1/*` (`GlassBridgeManager`, `Geometry2DShapeType`, `PhaseCheckpointGateController`, `StudyMaterialConfig`, `GeometryStudyGuideUI`, `SimpleCheckpoint`, `PlayerRespawnSystem`, `AdventureObstacles/*`); `Chapter2/*` (`Fase2QACoopManager`, `Geometry3DDatabase`, `Obstacles/*`); `Chapter3/*` (`CapsuleRide/*` dipakai Ch.2!, `NetBuild/*`, `NetFolding/*`, `AdventureObstacles/*`); `Chapter4/*` (`AreaPerimeter/*`, `Catapult/*`, `SkyAdventure/*`); `Chapter5/*` (`SurfaceVolume/*`, `VacuumFinale/*`, `Ending/*`).
- **Hubungan Antarsistem:** *MonoBehaviour composition* (`263` subkelas langsung), *static event bridges* (`OnPauseStateChanged`, `OnSaveUpdated`, `OnJournalUpdated`, `OnSessionUpdated`, `OnSizeStateChanged`), *auto-bootstrapped singletons* (`DontDestroyOnLoad`), serta `RuntimeEntityRegistry` untuk memutus ketergantungan `FindObjectsByType` per *frame*.
- **Sistem Input, Kamera, Penyimpanan, Puzzle, & Progres:** Diatur terpusat berturut-turut oleh `PlayerActionMapping` → `BasePlayerController`/`OllyTelekinesis` → `DynamicSplitScreen` + `CameraController` → `SaveService` (`save.json`) & `SettingsService` (`PlayerPrefs`) → kontroler *puzzle* spesifik tiap chapter → `SimpleCheckpoint` + `StudyJournalManager` + `ChapterPaperFragmentPickup`/`ChapterPortalGate`.

---

## J. Status Pengembangan dan Pengujian

### J.1 Ringkasan Status Fitur
- **Selesai / `[Terimplementasi]`:** Seluruh sistem inti (`Core`, `Lobby`, `Camera`, `Player`, `Audio`, `VFX`, `SaveService`, `SettingsService`, `TutorialNpc`, `StudyJournal`, `LoadingScreen`, `ChapterPortal`), `SC_MainMenu` + `Backdrop3D`, alur aktif 4 chapter (`SC_Chapter1..4-Revisi`), serta *ending cutscene + credits + victory panel*.
- **Sedang Dikembangkan / `[Parsial / Perlu Verifikasi]`:**
  1. **Sinkronisasi build `.exe`:** `Build/polyandolly_TheMissingPages.exe` memiliki *timestamp* campuran (`RuntimeInitializeOnLoads.json` `27 Des 23:15`, `app.info` `28 Des 20:44`, `boot.config`/`sharedassets` `28 Des 21:06`) dan **belum mencakup** perbaikan *collider* `29 Des 2026` (Ch.1 `10` PlateRim+`10` PlateCap; Ch.2 `24` PlateRim+`8` PlateCap; Ch.4 `260` collider + `isReadable` pada `23` FBX) — **perlu *clean rebuild***.
  2. **Uji manual `.exe` ke Chapter 2 (`level3`):** Belum dikonfirmasi pasca-perbaikan *crash* `MonoScript` *embedded*.
  3. **Perubahan akhir tanpa *Play Mode* ulang:** Interaksi kamera anti-clip, respawn checkpoint lintas rekan, tornado sedot partikel, *Main Menu* tanpa laut, reposisi Mr. Kalkulator Ch.1 & isolasi `[X]`, serta *Telekinesis beam* (`#371`, `#374–#380`).
  4. **Skrip lingkungan hidup Ch.3:** `Ch3CanyonWindController`, `Ch3TumbleweedRoller`, `Ch3CameraDustRig` selesai ditulis tetapi memiliki **`0` instans** di `SC_Chapter3-Revisi.unity`.
  5. **Working tree Git:** `1.010` entri belum di-*commit/push* pada branch `feature_gameplay_integration`.
- **Belum Diimplementasikan / `[Belum Diimplementasikan]`:**
  - Baris UI `ScreenShakeStrength` & `ReduceFlashing` pada `SettingsPanel.cs`.
  - Layar *Chapter Select* untuk pemain (saat ini hanya lewat *Continue* atau *Developer Mode*).
  - Pembersihan kode *legacy* (`architecture_cleanup_and_oop_plan.md` ditunda).
  - **Validasi ahli materi & media, pemetaan kurikulum resmi kelas IV–V SD, tabel *Black-Box testing* formal, kuesioner *usability* (SUS/UEQ), serta uji efektivitas belajar (*pretest/posttest*, *N-Gain*) terhadap siswa.**

### J.2 Bug dan Keterbatasan yang Diketahui
1. **Profil *Volume* Ch.2 kosong/rusak:** `Assets/Settings/Chapter2_HD_PostProcessProfile.asset` (`4` null ref) & `Assets/Materials/Chapter2/SnowValley/Ch2_Snow_VolumeProfile.asset` (`5` null ref). Duplikat tak terpakai Ch.4 juga berisi `3` null ref.
2. **`CatapultFigcraftHUD.cs` tertekan (`HideAll()`):** Kedua metode tampilan status pompa dan *countdown* sementara hanya memanggil `HideAll()`.
3. **`VictoryEndingManager.cs`:** Field `victoryRecapBody` tidak dirender di UI Victory.
4. **Ketidaksinkronan tes otomatis & kode:**
   - `PlayerSlotAssignmentTestRunner`: `6–7` kegagalan pra-ada (`PauseMenu ☰`, *clamp* baris `SettingsPanel`, preset LOW `R48`, `PressureButton DontDestroyOnLoad` di EditMode, `R99 maxJumps=2`, `R100 12/14` bentuk).
   - `Chapter3IntegrationTestRunner`: tes 1–2 mencari `HUD_BottomPill` (sementara `VehicleOperatingHUD.ShowCapsuleHUD` memakai `HUD_FigcraftCapsule_Poly/Olly`) dan tes akhir masih mengharapkan `"SC_Chapter4"` (bukan `"-Revisi"`).
5. **Override & typo teks minor:** Typo `"Poly K giant"` pada `NPC_Tutorial_Ch2_Start`, referensi `"Squid Game"` pada `NPC_Tutorial_Ch1`, *stale YAML override* `data[2]` (`NPC_Petani_1`) dan `data[3]` (`NPC_Petani_3`) di Ch.4, override lokal mentah `Portal_To_SC_Chapter4-Revisi` `(0, 54, -0.14)` di Ch.3, dan *fallback glyph* lawas di `ActiveInputDeviceTracker.cs:247-249`.
6. **Kode & aset *legacy* membebani repositori:** `44` skrip Ch.4 UFO/Floor2, `12` skrip Ch.5 UFO/Rocket/Laser, `5` folder Ch.3 tak terpakai, `Chapter2/CapsuleRide/` lama, `LocalPlayerJoinManager`/`CharacterSelectUI`, `SC_Chapter5-Revisi.unity` nonaktif, `TextMesh Pro/Examples & Extras/` (`7` error HDRP contoh di `check_unity_project.py`).
7. **Ketidaksesuaian satuan soal Ch.4:** Fase 3 mencampur `dm` (kubus, bola) dan `cm` (balok); Fase 1B memakai `cm` sedangkan Fase 2 & 4 memakai `m`.
8. **Keterbatasan lisensi aset:** File lisensi terpisah belum lengkap untuk `Fredoka`, `FluidSynth`, `FluidR3_GM.sf2`, `GeneralUser-GS.sf2`, dan sumber model/tekstur `tripo_*` karakter utama belum terdokumentasi.

### J.3 Pengujian Internal yang Benar-Benar Telah Dilakukan
1. **Custom Editor Test Runners (`Assets/Assets/Scripts/Editor/`, bukan NUnit):**
   - `PlayerSlotAssignmentTestRunner.cs` (`3.830` baris): `94/8` → `98/6` → `101/6` → terakhir tercatat **`100 PASSED / 7 FAILED`**.
   - `LobbySystemTestRunner.cs`: **`9 PASSED / 0 FAILED`**.
   - `VehicleHUDTestRunner.cs`: **`8 PASSED / 0 FAILED`**.
   - `Chapter2IntegrationTestRunner.cs` (`20` tes), `Chapter3IntegrationTestRunner.cs` (`20` tes), `GameFeelAndVFXTests.cs` (`10` EditMode + `4` PlayMode), `NetSpawnPlannerTests.cs` (`3.000` kasus: `1.000` seed × `3` fase) — tersedia di repositori *(ringkasan hasil run terakhir tidak tercatat di arsip penutup)*.
2. **Kompilasi & Pemeriksaan Statis:** `dotnet build` = **`0` Error** (`768` runtime / `72` editor warning pra-ada); `check_unity_project.py` = `0` error proyek (`7` error contoh HDRP TMP); `check_unity_build_size.py` = `0` error/warning (`2.308` file).
3. **Play Mode E2E (Unity Editor):** Verifikasi telekinesis Ch.1, NPC dialog → materi → `JournalCount=3` Ch.3, Ch.4 Fase 2 (`44` ditolak → `440` → `154`), Ch.4 Fase 3 (`36 → 72 → 42 → pompa 100%`), *Vacuum Finale* (`~20,49 s`), serta transisi `Ch.1 → Ch.2 → Ch.3 → Ch.4` (`0` *Console Error*, `#381`).
4. **Build `.exe` & Perbaikan Crash (`28 Des 2026`, `#381`):** Memperbaiki *crash* `level3` (Ch.2) akibat `14` komponen `MonoBehaviour` yang menunjuk ke `2` blok `MonoScript` *embedded* (`--- !u!115`) dengan mengekstrak `SplitScreen3DAudioRelay.cs` dan membersihkan YAML `SC_Chapter2-Revisi.unity`, serta memperbaiki `DeveloperModeManager.OnGUI()` (`useGUILayout`). Smoke test `.exe` berhasil *boot* (`6 s` & `23 s`, `GPU Resident Drawer created with GPU Occlusion Culling`), namun input sintetis `keybd_event` tidak berhasil melewati *Main Menu* sehingga transisi `.exe` mandiri ke Ch.2 belum terverifikasi otomatis.
5. **Uji Pengguna / Siswa / Ahli:** **`[Belum Dilakukan]`** — tidak terdapat catatan *pretest/posttest*, *N-Gain*, SUS, UEQ, validasi ahli, maupun *Black-Box testing* formal.

### J.4 Data Performa yang Tersedia (Unity Editor Play Mode — bukan Profiler `.exe`)
- **Pass A — `SC_Chapter1-Revisi` (`29 Nov 2026`, `60` *warmup* + `180` frame sampel):**
  - FPS rata-rata: `89,92 → 102,10 FPS` (`+13,5%`)
  - *Frame time* CPU: `11,11 ms → 9,79 ms` (`-11,9%`) | GPU: `2,91 ms → 1,83 ms` (`-37,1%`)
  - *GC Alloc*/frame: `40,69 KB → 12,69 KB` (`-68,8%`) | Lonjakan maks: `3.030,63 KB → 183,83 KB` (`-93,9%`)
  - Segitiga/frame: `155.531 → 133.737` (`-14,0%`) | `Mono Used`: `134,35 MB → 123,10 MB` (`-8,4%`)
  - `AudioSources` aktif: `222 → 30` (`-86,5%`) | `MonoBehaviours` aktif: `557 → 399` (`-28,4%`).
- **Pass B — Lintas Chapter (`28 Des 2026`, `#381`, Editor Play Mode `vSync=0`, tanpa FPS):**
  - Ch.1: *Batches* `98 → 22`, *SetPass* `461–470 → 422`.
  - Ch.2: *Draw Calls* `4.836 → 4.413`, GPU `8,52 ms → 0,13 ms` *(sampel tunggal pasca-load — tidak representatif penuh)*.
  - Ch.3: *Draw Calls* `3.025 → 2.915`, *Batches* `28 → 22`, *SetPass* `162 → 144`.
  - Ch.4: *Draw Calls* `4.548 → 3.706`, *SetPass* `540 → 474`, CPU `11,70 → 11,27 ms`, GPU `6,50 → 5,45 ms`.
