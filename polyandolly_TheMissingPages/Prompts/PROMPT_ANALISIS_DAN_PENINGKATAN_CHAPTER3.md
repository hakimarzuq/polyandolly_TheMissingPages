# PROMPT TEKNIS: Analisis Lengkap Chapter 3 (Pabrik Geometri & Perakitan Rumah) Beserta Tantangan & Rencana Peningkatan

> **Lokasi File:** `Prompts/PROMPT_ANALISIS_DAN_PENINGKATAN_CHAPTER3.md`  
> **Status:** Analisis Komprehensif & Blueprint Peningkatan Standarisasi  
> **Target Scene:** `Assets/Scenes/SC_Chapter3.unity`  
> **Tema Chapter 3:** *Factory & House Assembly* (Pabrik Industri Geometri 3D & Perakitan Rumah)  
> **Pintu Masuk:** Dari Chapter 2 via Truk Angkut (`TruckChapterTransition.cs`)  
> **Pintu Keluar:** Menuju Chapter 4 via Sorotan Abduksi UFO (`UfoTractorBeamTransition.cs`)

---

## 1. Ringkasan Eksekutif & Narasi Chapter 3

Chapter 3 membawa Poly dan Olly masuk ke dalam **Pabrik Geometri Industri Berteknologi Tinggi**. Di sini, kedua pemain bekerja sama mengoperasikan derek gantry raksasa, melipat jaring-jaring 2D menjadi bentuk solid 3D (Kubus & Prisma), merakit rumah kayu menggunakan telekinesis, menaiki wahana kapsul rel berkecepatan tinggi, serta menghitung dan mencampur volume cairan cat di kolam perendaman sebelum akhirnya diabduksi oleh pesawat alien (UFO) menuju Chapter 4.

Gameplay dirancang bertingkat melalui **4 Tahap Tantangan (Stages)** yang menggabungkan kolaborasi co-op, aksi platformer, puzzle matematika edukatif, dan wahana kendaraan.

---

## 2. Analisis Rinci 4 Tahap & Tantangan (Challenges) Chapter 3

```
[ Pintu Masuk Truk Ch 2 ]
          ↓
[ TAHAP 1: AKTIVASI PABRIK & MEJA LIPAT JARING-JARING 3D ]
  • Dual Pressure Plate + Sirine + Countdown Timer 5 Menit
  • Derek Gantry menurunkan kontainer jaring dari plafon
  • Mini-game timing slider: Lipat Kubus (6 sisi) & Prisma Atap (5 sisi)
          ↓
[ TAHAP 2: PERAKITAN RUMAH & SABUK KONVEYOR + PUSHER ]
  • Olly Telekinesis memasang 1 Pintu & 2 Jendela ke soket rumah
  • Derek Gantry 4-kabel menumpuk atap prisma & memindahkan rumah ke konveyor
  • Blast Gate terbuka, rumah meluncur, lengan pendorong ejektor melontarkan pemain
          ↓
[ TAHAP 3: WAHANA KAPSUL REL BERKELOK (CAPSULE RIDE) ]
  • P1 & P2 menaiki Kapsul Pod di rel lengkung 3 lajur (Curved Spline)
  • 8 Tombol Geometri (Persegi, Segitiga, Lingkaran) membuka 8 Palang Berputar
  • Menghindari palang tertutup agar tidak crash & respawn ke stasiun awal
          ↓
[ TAHAP 4: KOLAM CELUP CAT RUMAH, GARASI & TRANSISI UFO ]
  • Puzzle Matematika Edukasi: Slider Volume Co-op (Target: Balok 6x4x3 = 72 m³)
  • Cairan cat naik, rumah nyempulung & dicelup (Dipping Crane) warna-warni
  • Derek memindahkan rumah ke bak truk, Rolling Garage Door terbuka
  • Masuk ke sorotan cahaya abduksi UFO (Tractor Beam) -> SC_Chapter4
```

---

### Tahap 1: Aktivasi Pabrik & Meja Lipat Jaring-Jaring Geometri 3D
* **Banner Scene:** `[ TAHAP 1: MEJA LIPAT JARING-JARING 3D ]`
* **Teks Petunjuk:** *"P1 & P2: Lipat jaring-jaring kubus/balok & pasang pintu/jendela rumah!"*
* **Mekanik & Tantangan:**
  1. **Dual Button Factory Activation (`FactoryActivationManager.cs` & `FactoryPressureButton.cs`):**
     * Memerlukan kedua pemain menginjak tombol tekanan lantai secara bersamaan di depan pintu masuk.
     * Memicu putaran sirine bahaya, audio alarm pabrik, dan hitung mundur timer bahaya 5 menit (300 detik). Jika timer habis, seluruh pemain respawn ke awal pabrik.
     * Mengirim sinyal ke Derek Gantry Industri untuk menurunkan kontainer bahan dari langit-langit ke meja lipat.
  2. **Mini-Game Timing Slider Jaring-Jaring (`NetFoldingMinigame.cs` & `GeometricNet.cs`):**
     * Indikator jarum bergerak bolak-balik di slider horizontal.
     * Pemain harus menghentikan jarum pada **Zona Hijau (Sweet Spot tengah, toleransi ±7% / `0.07f`)** dengan sistem step-based `1/3` per sukses hijau (`33.333%` -> 3x sukses = **TEPAT 100%** terlipat). Zona oranye (`1/6` = `+16.667%`, toleransi ±25%), zona merah (`+10.0%`).
     * **Bangun 1 - Kubus (Cube Base):** 6 panel persegi berengsel (alas, kiri, kanan, depan, belakang, dan penutup atas) melipat halus secara rotasi fisik dari 2D datar menjadi kubus 3D.
     * **Bangun 2 - Prisma Segitiga (Triangular Prism Roof):** 5 panel (alas, 2 sisi miring atap, 2 segitiga depan-belakang) melipat menjadi prisma segitiga atap rumah.

---

### Tahap 2: Perakitan Rumah & Sabuk Konveyor + Pendorong
* **Banner Scene:** `[ TAHAP 2: SABUK KONVEYOR & PUSHER ]`
* **Mekanik & Tantangan:**
  1. **Soket Komponen Rumah (`HouseSocketManager.cs` & `HousePart.cs`):**
     * Terdapat 3 bagian rumah yang tersebar: **1 Pintu Kayu** dan **2 Jendela Kaca**.
     * Olly memanfaatkan mekanik Telekinesis (`OllyTelekinesis.cs`) untuk mengangkat bagian rumah tersebut dan mengarahkannya ke soket snap pada kubus.
     * Saat mendekati soket, bagian terkunci secara otomatis (*isKinematic = true, snap position & rotation*).
  2. **Operasi Derek Gantry Raksasa Multi-Axis (`FactoryCraneController.cs` & `ToyStoryElectromagnet.cs`):**
     * Dilengkapi 4 tali kawat baja dinamis (`LineRenderer`) yang terhubung antara drum winch di troli dan kepala magnet elektrostatis.
     * Derek bergerak di sumbu Z (Gantry), sumbu X (Troli), dan sumbu Y (Spreader kabel):
       - *Fase A:* Menjemput atap prisma segitiga dan menumpuknya presisi di atas kubus rumah.
       - *Fase B:* Mengangkat rumah utuh yang telah beratap dan meletakkannya di atas conveyor belt.
       - *Fase C:* Membuka pintu sekat pabrik (*Blast Gate*) dengan ketinggian angkat 5.5m.
  3. **Conveyor Belt & Player Ejector Pusher (`FactoryConveyorAndPusher.cs` & `ConveyorSlatAnimator.cs`):**
     * Rumah bergerak maju di atas sabuk konveyor berkecepatan 4.5 m/s menyusuri jalur pengantaran (*delivery path*).
     * Pemain melintasi sabuk konveyor berhadapan dengan lengan pendorong mekanik hidrolik (*Piston Rod Pusher*) yang memiliki lampu suar peringatan (*warning beacon*). Lengan pendorong melontarkan pemain ke jalur berikutnya.

---

### Tahap 3: Wahana Kapsul Rel Berkelok (Capsule Ride)
* **Banner Scene:** `[ TAHAP 3: WAHANA KAPSUL REL BERKELOK ]`
* **Teks Petunjuk:** *"P1 & P2: Tekan tombol bentuk geometri sesuai sinyal jalur rel!"*
* **Mekanik & Tantangan:**
  1. **Wahana Kapsul Rel Lengkung 3 Lajur (`CapsulePodVehicle.cs` & `CurvedPathTrack.cs`):**
     * Terdapat 2 Kapsul Pod di stasiun awal rel lengkung (*Catmull-Rom Spline Track*).
     * Pemain menaiki kapsul dan meluncur maju berkecepatan 7.5 m/s.
     * Pemain di dalam kapsul dapat berganti 3 jalur rel secara dinamis:
       - **Lajur 0:** Kiri
       - **Lajur 1:** Tengah
       - **Lajur 2:** Kanan
  2. **Palang Rintangan Berputar & Tombol Bentuk Geometri (`RotatingBarrierGate.cs` & `ShapePressureButton.cs`):**
     * Di sepanjang 3 lajur rel terpasang 8 gerbang palang rintangan berputar (*Rotating Barrier Gates*).
     * Terdapat 8 tombol bentuk geometri 3D (Persegi / Square, Segitiga / Triangle, Lingkaran / Circle, dsb.) di area stasiun.
     * Pemain operator di stasiun harus menginjak tombol bentuk geometri yang sesuai dengan simbol gerbang untuk memutar palang ke atas (*Rotate Up -90°*) agar kapsul teman dapat lewat dengan selamat.
     * Jika kapsul menabrak palang yang masih tertutup: kapsul hancur (*crash*), suara tabrakan berbunyi, dan kapsul beserta pemain di-respawn kembali ke stasiun awal rel.

---

### Tahap 4: Kolam Celup Cat Rumah, Garasi Pabrik & Abduksi UFO
* **Banner Scene:** `[ TAHAP 4: CELUP CAT RUMAH & GARASI ]`
* **Mekanik & Tantangan:**
  1. **Tantangan Edukasi Matematika: Slider Volume Kolam Co-op (`CoopVolumeSlider.cs`):**
     * **Konsep Matematika:** Menghitung volume bangun ruang balok kolam cat:
       $$\text{Panjang} = 6\text{ m}, \quad \text{Lebar} = 4\text{ m}, \quad \text{Kedalaman} = 3\text{ m}$$
       $$\text{Volume Balok } V = p \times l \times t = 6 \times 4 \times 3 = \mathbf{72\text{ m}^3}$$
     * **Tantangan Co-op:** Poly dan Olly harus sama-sama berdiri di gagang slider dan mendorong maju/mundur secara sinkron (`_p1Pushing && _p2Pushing`, kecepatan dorong `pushSpeed = 1.8 m/s`) untuk menyetel volume cairan cat di angka **72 m³** (toleransi `±1 m³`) dan menahannya selama **0.8 detik** (`targetHoldDuration = 0.8f`) hingga terkunci (*locked*).
  2. **Pengisian Cat & Pencelupan Rumah Otomatis (`PaintPoolWaterRise.cs` & `PaintingCraneDipping.cs`):**
     * Setelah volume terkunci di 72 m³, cairan cat mengisi kolam (*surface rise*).
     * Rumah meluncur dari ujung konveyor langsung nyempulung ke dalam kolam cat.
     * Derek celup (*Immersion Dipping Crane*) mengangkat rumah: warna dinding berubah menjadi biru langit (*sky blue*), atap menjadi kuning emas (*golden yellow*), dan pintu menjadi cokelat mahoni (*polished mahogany*).
     * Derek overhead memindahkan rumah yang sudah dicat ke atas bak truk kargo (*Truck Loading*).
  3. **Pintu Garasi Pabrik & Transisi UFO (`RollingGarageDoor.cs` & `UfoTractorBeamTransition.cs`):**
     * Pintu garasi besi beroda (*Rolling Shutter Door*) menggulung ke atas setinggi 6 meter dengan suara motor industri.
     * Pemain keluar dari garasi pabrik ke pelataran terbuka dan melihat Piring Terbang (UFO) melayang (*hovering sinusoidal*) dengan lampu cincin berputar.
     * Pemain melangkah ke sorotan cahaya traktor abduksi (*Tractor Beam*), melayang naik setinggi langit (*levitation*), dan layar bertransisi memuat `SC_Chapter4`.

---

## 3. Daftar Kesenjangan & Masalah yang Ditemukan di Chapter 3

Berdasarkan audit kode pada 21 script di `Assets/Scripts/Chapter3`, ditemukan beberapa area yang belum memenuhi standar modern proyek yang sudah diterapkan di Chapter 1 & 2:

| No | Komponen / Script | Masalah Saat Ini | Standar Proyek yang Diharapkan |
|---|---|---|---|
| 1 | `CapsulePodVehicle.cs` | Menggunakan legacy `Input.GetKeyDown(KeyCode.A)` / `LeftArrow`. Tidak mendukung Gamepad atau pemisahan kontrol P1 WASD vs P2 Arrow Keys. | Sambungkan ke `PlayerActionMapping` / Gamepad (`leftStick.x` / d-pad). |
| 2 | `CapsulePodVehicle.cs` | Tombol naik masih menggunakan visual lokal `mountPromptVisual`. Belum menggunakan `InteractableUI` dan belum menampilkan `VehicleOperatingHUD`. | Terapkan `InteractableUI.EnsureAttached(gameObject, "Naik Kapsul")` dan panggil `VehicleOperatingHUD.Instance.ShowHUD(...)` dengan aksi ringkas: `Pindah Lajur • Turun`. |
| 3 | `CoopVolumeSlider.cs` | Dorongan handle masih menggunakan `Input.GetKey(KeyCode.W)` hardcoded. | Gunakan integrasi input controller/gamepad agar pemain dengan gamepad dapat mendorong slider secara natural. |
| 4 | `NetFoldingMinigame.cs` | Input tombol timing hit masih mencampur `Input.GetKeyDown(KeyCode.E / Space)` dengan gamepad mentah. | Gunakan standar input terpadu sesuai profil perangkat yang aktif pada pemain yang sedang berinteraksi. |
| 5 | `ShapePressureButton.cs` & `FactoryPressureButton.cs` | Label tombol masih menggunakan `TextMesh` 3D lawas (bukan TextMeshPro). | Ganti atau lengkapi dengan `InteractableUI` / TextMeshPro agar teks terlihat tajam dan konsisten. |
| 6 | `DeveloperModeManager.cs` | Cheat Chapter 3 saat ini baru mencakup `[K]` (Aktifkan Pabrik), `[F9]` (Lipat Jaring), dan `[F10]` (Rakit Rumah). Belum ada cheat untuk Tahap 3 (Lewati Rel Kapsul) dan Tahap 4 (Kunci Slider 72 m³). | Tambahkan fungsi cheat developer untuk instant-complete Capsule Ride dan instant-set Slider Cat 72 m³ guna mempermudah testing QA. |

---

## 4. Rencana Kerja Peningkatan (Action Plan)

### Langkah 1: Modernisasi Kontrol Kendaraan Kapsul & HUD Operasional
1. Di `CapsulePodVehicle.cs`:
   - Hubungkan input kemudi ke `PlayerActionMapping` / Gamepad stick horizontal (`leftStick.x`) dan D-Pad.
   - Pasang badge interaksi standar `InteractableUI` dengan label `"Naik Kapsul"` dan tombol interaksi dinamis.
   - Tampilkan `VehicleOperatingHUD`:
     * Format teks ringkas: `<color=#FFDF59><b>[A][D]</b></color> Lajur  •  <color=#FFDF59><b>[X]</b></color> Turun` (Gamepad: `<color=#FFDF59><b>LS</b></color> Lajur  •  <color=#FFDF59><b>[X]</b></color> Turun`).
     * Pastikan HUD diposisikan di viewport pemain pengendara (`X = 0.25` untuk Poly, `X = 0.75` untuk Olly pada split-screen).

### Langkah 2: Peningkatan Kontrol Dorong Slider Volume Co-op (Tahap 4)
1. Di `CoopVolumeSlider.cs`:
   - Baca input maju/mundur dari `BasePlayerController` masing-masing pemain yang sedang berada di trigger pendorong.
   - Dukung input stik analog Gamepad dan tombol arah keyboard tanpa crosstalk.

### Langkah 3: Penambahan Cheat Developer Chapter 3
1. Di `DeveloperModeManager.cs`:
   - Tambahkan fungsi `DevCompleteCapsuleRide()`: Otomatis memindahkan kapsul atau pemain langsung ke stasiun akhir rel.
   - Tambahkan fungsi `DevCompleteVolumeSlider()`: Otomatis menyetel volume slider ke 72 m³ dan memicu pengisian cat & pencelupan rumah.

---

## 5. Kriteria Keberhasilan (Acceptance Criteria)

1. **Tahap 1:** Poly dan Olly menginjak dua tombol pabrik -> sirine dan timer 5 menit aktif -> derek menurunkan jaring -> mini-game timing slider melipat Kubus dan Prisma Atap dengan mulus.
2. **Tahap 2:** Olly memasang 1 pintu dan 2 jendela menggunakan Telekinesis -> derek menumpuk atap dan menaruh rumah ke atas konveyor -> blast gate terbuka -> lengan pendorong ejektor aktif.
3. **Tahap 3:** Pemain menaiki kapsul pod dengan badge `InteractableUI` -> HUD bawah-tengah tampil di viewport pengendara -> pemain mengganti lajur dengan keyboard/gamepad -> tombol geometri membuka palang rintangan berputar.
4. **Tahap 4:** Poly & Olly mendorong slider bersamaan ke 72 m³ -> cairan cat naik -> rumah nyempulung dan dicelup warna-warni -> dimuat ke bak truk -> rolling door terbuka -> pemain masuk tractor beam UFO dan bertransisi ke `SC_Chapter4`.
5. Proyek terkompilasi bersih 0 error (`dotnet build Assembly-CSharp.csproj`).
