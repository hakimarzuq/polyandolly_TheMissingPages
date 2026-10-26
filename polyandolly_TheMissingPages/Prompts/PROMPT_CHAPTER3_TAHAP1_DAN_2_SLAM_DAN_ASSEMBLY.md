# PROMPT TEKNIS: Implementasi & Standarisasi Chapter 3 (Tahap 1: Dual Slam Button & Jaring 3D, Tahap 2: Telekinesis Rumah, Derek Gantry & Konveyor)

> **Lokasi File:** `Prompts/PROMPT_CHAPTER3_TAHAP1_DAN_2_SLAM_DAN_ASSEMBLY.md`  
> **Status:** Siap Dieksekusi  
> **Target Scene:** `Assets/Scenes/SC_Chapter3.unity`  
> **Fokus Pengerjaan:** **Tahap 1** (Aktivasi Pabrik via Dual Jump Slam Button & Mini-Game Melipat Jaring 3D) dan **Tahap 2** (Perakitan Rumah via Telekinesis Olly, Derek Gantry Raksasa Multi-Axis & Sabuk Konveyor Ejektor Pusher).

---

## 1. Analisis Kebutuhan & Revisi Desain Gameplay

Berdasarkan revisi gameplay dari desainer:
1. **Revisi Aktivasi Pabrik (Tahap 1):**
   * **Bukan sekadar diinjak biasa bersamaan:** Mekanik injak lantai (*standing pressure plate*) diubah menjadi **Dual Ground Slam Buttons (Jump Slam)**.
   * **Sifat Asinkron & Terkunci (*Latch*):** Pemain tidak harus membenturkan tombol di detik yang sama persis. Tombol yang terkena Ground Slam (`PlayerSlam.cs`) akan amblas turun dengan visual *clank/hydraulic thud*, memancarkan partikel, dan terkunci (*latched down*).
   * **Pemicu Pabrik:** Begitu **kedua tombol (Tombol P1 & Tombol P2)** telah berhasil di-slam ke bawah, barulah sistem `FactoryActivationManager` terpicu penuh:
     * Lampu sirine bahaya berputar 360°.
     * Audio alarm pabrik berbunyi kencang.
     * Countdown timer darurat 5 menit (300 detik) aktif di papan display 3D.
     * Derek plafon menurunkan kontainer lembaran jaring-jaring 2D dari langit-langit ke meja lipat.

2. **Mini-Game Melipat Jaring-Jaring 2D ke 3D (Tahap 1):**
   * Mini-game timing slider (`NetFoldingMinigame.cs` & `GeometricNet.cs`):
     * Indikator jarum bergerak bolak-balik di slider.
     * Pemain menekan tombol timing saat jarum berada di **Zona Hijau (Sweet Spot)**:
       * **Bangun 1 - Kubus (Cube Base):** 6 panel persegi berengsel (alas, 4 dinding samping, tutup atas) melipat 90° secara fisik menjadi badan rumah 3D.
       * **Bangun 2 - Prisma Segitiga (Triangular Prism Roof):** 5 panel berengsel (alas, 2 sisi miring atap, 2 segitiga depan-belakang) melipat menjadi atap rumah 3D.
     * Setelah kedua bangun terlipat sempurna, event `OnBothNetsFolded` memicu dimulainya Tahap 2.

3. **Perakitan Komponen Rumah & Sabuk Konveyor (Tahap 2):**
   * **Telekinesis Olly (`OllyTelekinesis.cs`):**
     * Di area lantai pabrik berserakan **1 Pintu Kayu** dan **2 Jendela Kaca** (`HousePart.cs`).
     * Olly mengangkat objek-objek tersebut dengan Telekinesis dan mengarahkannya ke soket snap pada kubus (`HouseSocketManager.cs`).
     * Saat mendekat, komponen otomatis mengunci (*snap & lock*), memutar audio klik kayu/kaca, dan menonaktifkan fisika gerak bebasnya.
   * **Operasi Derek Gantry Raksasa Multi-Axis (`FactoryCraneController.cs`):**
     * Derek industri dengan 4 tali kawat baja dinamis (`LineRenderer`) dan kepala magnet elektrostatis (`ToyStoryElectromagnet.cs`) bergerak otomatis:
       1. Menjemput atap prisma segitiga dari meja lipat dan menumpuknya presisi di atas kubus rumah.
       2. Mengangkat rumah utuh yang telah terpasang pintu, jendela, dan atap.
       3. Meletakkan rumah ke atas sabuk konveyor industri.
       4. Mengangkat pintu sekat pabrik (*Blast Gate*) setinggi 5.5 meter.
   * **Sabuk Konveyor & Ejektor Pusher (`FactoryConveyorAndPusher.cs`):**
     * Konveyor aktif berkecepatan 4.5 m/s, membawa rumah meluncur menyusuri jalur pengantaran (*delivery path*).
     * Pemain yang menyusuri sabuk konveyor harus menghadapi lengan pendorong hidrolik (*Piston Rod Pusher*) yang memiliki lampu suar peringatan (*warning beacon*). Lengan pendorong melontarkan pemain ke platform berikutnya untuk melanjutkan ke Tahap 3 (Wahana Kapsul Rel).

---

## 2. Arsitektur Teknis & Modifikasi File

### A. Modifikasi Skrip Tombol Aktivasi (`FactoryPressureButton.cs` / `SlamButton.cs`)
File: `Assets/Scripts/Chapter3/Factory/FactoryPressureButton.cs`
* Pasangkan atau integrasikan dengan logika [`SlamButton.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Puzzle/SlamButton.cs):
  1. Tombol hanya merespons hantaman Ground Slam dari pemain (`PlayerSlam.cs` via `OnSlammed()`).
  2. Nonaktifkan `allowStepActivation = false` agar tidak bisa terpicu hanya dengan diinjak atau dilompati biasa.
  3. Mengunci tombol di posisi bawah (`_isLatched = true`, `pressDepth = 0.2f`).
  4. Menyediakan badge petunjuk visual terstandarisasi di atas tombol:
     * Menampilkan instruksi dinamis: `Lompat [A] + Slam [B]` (Gamepad) atau `[Space] + [Ctrl]/[Q]` (Keyboard).
  5. Mengirimkan sinyal status terkunci ke `FactoryActivationManager`:
     * `activationManager.SetPlayer1Button(true)` untuk tombol 1.
     * `activationManager.SetPlayer2Button(true)` untuk tombol 2.

### B. Penyempurnaan Manajer Aktivasi Pabrik (`FactoryActivationManager.cs`)
File: `Assets/Scripts/Chapter3/Factory/FactoryActivationManager.cs`
* Pastikan `CheckActivation()` mengevaluasi kondisi:
  ```csharp
  if (player1OnButton && player2OnButton && !isActivated)
  {
      ActivateFactory();
  }
  ```
* Saat `ActivateFactory()` dipanggil:
  * Putar sirine bahaya (`sirenLightPivot.Rotate(...)`) dan aktifkan `sirenLightSource`.
  * Putar audio alarm pabrik (`alarmSirenSound`).
  * Aktifkan hitung mundur timer 5 menit (300 detik) pada `timerDisplay3D`.
  * Picu `OnFactoryActivated?.Invoke()`, yang langsung memanggil `FactoryCraneController.DeliverNets()` untuk menurunkan kontainer jaring dari langit-langit ke meja lipat.

### C. Standardisasi Kontrol & UI Mini-Game Jaring (`NetFoldingMinigame.cs`)
File: `Assets/Scripts/Chapter3/NetFolding/NetFoldingMinigame.cs`
* Hubungkan input tombol timing slider ke New Input System:
  * Dukung tombol aksi interaksi utama (Gamepad: `[A]` / `South Button`, Keyboard P1: `[Space]`, Keyboard P2: `[Enter]` / `[Num0]`).
  * Tampilkan feedback visual teks yang tajam (*Sweet Spot: PERFECT!*, *Good!*, *Miss!*).
  * Panel kubus dan prisma melipat bertahap per timing hit (3x Sweet Spot = 100% terlipat).
  * Setelah Kubus dan Prisma selesai, picu event `OnBothNetsFolded`.

### D. Penyelarasan Perakitan Rumah (`HouseSocketManager.cs` & `HousePart.cs`)
File: `Assets/Scripts/Chapter3/HouseAssembly/HouseSocketManager.cs`
* Pastikan soket 1 Pintu (`socketDoor`) dan 2 Jendela (`socketWindow1`, `socketWindow2`) memiliki radius deteksi snap yang nyaman (toleransi jarak ~1.8m).
* Saat bagian rumah dibawa oleh Olly mendekati soket:
  * Putuskan genggaman telekinesis Olly secara bersih (`olly.ReleaseHeldObject()`).
  * Posisikan bagian tepat di soket (`isKinematic = true`, posisi dan rotasi sejajar).
  * Putar audio snap dan efek partikel kecil.
  * Ketika 1 pintu dan 2 jendela terpasang, picu `OnHouseFullyAssembled`.

### E. Otomasi Derek Gantry Raksasa (`FactoryCraneController.cs`)
File: `Assets/Scripts/Chapter3/HouseAssembly/FactoryCraneController.cs`
* Pastikan urutan animasi derek berjalan mulus:
  1. **Fase 1 (Aktivasi Pabrik):** Menurunkan kontainer jaring ke meja lipat (`DeliverNets`).
  2. **Fase 2 (Setelah Jaring Terlipat):** Spreader magnet menjemput Atap Prisma dan menumpuknya di atas Kubus Rumah (`StackRoofOnHouse`).
  3. **Fase 3 (Setelah Pintu & Jendela Terpasang):** Spreader magnet mengangkat seluruh rumah dan meletakkannya ke atas conveyor belt (`PlaceHouseOnConveyor`).
  4. **Fase 4 (Buka Gerbang):** Mengangkat pintu sekat pabrik (*Blast Gate*) setinggi 5.5 meter dan mengaktifkan konveyor.

### F. Konveyor & Ejektor Pusher (`FactoryConveyorAndPusher.cs`)
File: `Assets/Scripts/Chapter3/Conveyor/FactoryConveyorAndPusher.cs`
* Aktifkan pergerakan rumah di konveyor menuju perosotan kolam cat (Tahap 4).
* Sinkronkan interval dorongan lengan hidrolik (*Piston Pusher*):
  * Lampu suar berkedip merah 0.8 detik sebelum lengan mendorong.
  * Lengan piston meluncur cepat (kecepatan 18 m/s, jarak 7 unit), melontarkan pemain ke platform seberang.
  * Lengan piston kembali mundur secara halus (retract).

---

## 3. Langkah-Langkah Eksekusi di Unity

1. **Pembaruan Skrip C#:**
   - Sesuaikan `FactoryPressureButton.cs` agar mengimplementasikan deteksi Ground Slam dari `PlayerSlam.cs` dan melakukan *latch* permanen sampai pabrik aktif.
   - Periksa integrasi event antara `FactoryActivationManager`, `NetFoldingMinigame`, `HouseSocketManager`, dan `FactoryCraneController`.
2. **Pengecekan Prefab / Objek di `SC_Chapter3.unity`:**
   - Verifikasi komponen pada `PressureButton_P1` dan `PressureButton_P2` di dalam hierarki `FactoryActivationManager` (koordinat sekitar `X = -2.5` dan `X = 2.5`).
   - Pastikan terdapat collider trigger yang cukup untuk mendeteksi radius benturan Ground Slam.
   - Pastikan 3 bagian rumah (`Door_Part`, `Window_Part_1`, `Window_Part_2`) memiliki komponen `HousePart`, `Rigidbody`, dan layer yang dapat diinteraksikan oleh Telekinesis Olly.
3. **Cheat Developer di `DeveloperModeManager.cs`:**
   - Pastikan cheat developer yang sudah ada (`[K]` Aktifkan Pabrik, `[F9]` Lipat Jaring, `[F10]` Rakit Rumah) tetap sinkron dan dapat memicu seluruh sekuens Tahap 1 & 2 secara instan untuk kebutuhan QA.

---

## 4. Kriteria Keberhasilan (Acceptance Criteria)

1. **Aktivasi Pabrik via Dual Jump Slam:**
   * Berjalan atau melompat biasa ke atas tombol **TIDAK** memicu tombol.
   * Melakukan **Ground Slam (Lompat + Slam [B]/[Ctrl])** pada tombol P1 membuat tombol amblas ke bawah, berbunyi *clank*, dan terkunci turun.
   * Melakukan Ground Slam pada tombol P2 mengunci tombol kedua.
   * Begitu kedua tombol terkunci, lampu sirine pabrik langsung berputar, alarm berdering, timer 5 menit mulai berjalan, dan derek menurunkan jaring-jaring dari langit-langit.
2. **Melipat Jaring-Jaring 2D ke 3D:**
   * Mini-game timing slider aktif di meja kerja.
   * Menekan tombol aksi pada zona hijau melipat panel secara fisik hingga membentuk Kubus (badan rumah) dan Prisma Segitiga (atap rumah).
3. **Perakitan Rumah:**
   * Olly dapat mengangkat 1 pintu dan 2 jendela menggunakan Telekinesis.
   * Bagian rumah otomatis mengunci (*snap*) saat didekatkan ke soket dinding rumah.
4. **Operasi Derek Gantry:**
   * Derek secara otomatis menumpuk atap prisma di atas badan kubus.
   * Derek mengangkat rumah utuh dan meletakkannya di atas sabuk konveyor.
   * Blast Gate terbuka ke atas.
5. **Konveyor & Pusher:**
   * Rumah bergerak maju di sabuk konveyor.
   * Lengan pendorong hidrolik melontarkan pemain ke platform berikutnya dengan lampu suar peringatan.
6. **Kompilasi:**
   * `dotnet build polyandolly_TheMissingPages.sln` sukses dengan **0 Error**.
