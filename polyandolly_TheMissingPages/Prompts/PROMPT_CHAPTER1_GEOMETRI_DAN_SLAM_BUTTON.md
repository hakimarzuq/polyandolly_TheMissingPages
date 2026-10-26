# PROMPT REKAYASA: Sistem GUI Edukasi Bangun Ruang Telekinesis & Standarisasi Ground Slam Button di Chapter 1

Bertindaklah sebagai **Senior Unity Gameplay & UI/UX Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

---

## 1. Analisis Masalah Saat Ini di Chapter 1

### A. Belum Adanya GUI Edukasi saat Olly Mengangkat Batu Geometri di Jembatan
1. Objek batu di jembatan Chapter 1 dikendalikan oleh script [`GeometricStone.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter1/BridgePatching/GeometricStone.cs) dengan tipe enum `GeometryShapeType`:
   * *Square, Parallelogram, Circle, Trapezoid, Kite, Rectangle, Triangle, Rhombus, Pentagon*.
2. Saat ini, ketika Olly mengangkat batu tersebut dengan Telekinesis (`RB` / `F`), **tidak ada umpan balik visual edukatif sama sekali**.
3. **Kebutuhan**: Saat batu diangkat dengan telekinesis, harus muncul **GUI Full-Screen / Overlay Edukatif Holo-Card** yang menjelaskan informasi bangun ruang tersebut secara mendalam (Nama bangun, Jumlah Sisi/Bidang, Jumlah Rusuk, Jumlah Titik Sudut, Bentuk Alas, dan Ciri-Ciri Geometrisnya). Begitu batu dilepas atau dipasang ke socket jembatan, GUI otomatis menghilang dengan mulus (*fade-out*).

### B. Tombol Pemuncul Jembatan (`PressureButton` / `SlamButton`) Terinjak Hanya dengan Lompat Biasa
1. **Akar Masalah di Scene & Code**:
   * Di scene `SC_Chapter1.unity` (baris 6082), komponen `SlamButton` pada objek `PressureButton` memiliki setting:
     ```yaml
     allowStepActivation: 1
     ```
   * Di [`SlamButton.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Puzzle/SlamButton.cs) baris 248–265, `OnTriggerEnter` dan `OnCollisionEnter` mengecek:
     ```csharp
     if (allowStepActivation && !isPressed)
     {
         if (other.CompareTag("Player") || other.GetComponentInParent<BasePlayerController>() != null)
         {
             OnSlammed();
         }
     }
     ```
2. **Dampak di Gameplay**:
   * Tombol yang seharusnya membutuhkan aksi kombinasi **LOMPAT + SLAM** (Ground Slam) justru bisa aktif hanya dengan disentuh kaki, diinjak sambil berjalan, atau mendarat dari lompatan biasa.
   * Puzzle penyeberangan sungai kehilangan tantangan dan esensi mekanik Ground Slam Poly.

### C. UI Petunjuk Tombol Masih Menggunakan Teks Statis Kuno
* [`PressureButton.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter1/RiverCrossing/PressureButton.cs) masih menggunakan `TMPro.TextMeshPro` mentah dengan teks statis:
  `LOMPAT [A] & SLAM [B]\nUntuk Menekan Tombol!`
* Teks ini tidak menggunakan standar badge pill UI baru yang konsisten, tidak beranimasi halus, dan kurang dinamis jika pemain berganti dari Gamepad ke Keyboard.

---

## 2. Rencana Arsitektur & Spesifikasi Solusi

### Bagian 1: Sistem GUI Full-Screen Edukasi Geometri (`GeometricShapeInspectorUI.cs`)
Buat script dan prefab UI overlay edukasi:
1. **Basis Data Karakteristik Geometri (Bangun Datar & Representasi 3D Ruang)**:
   * **Square (Kubus / Balok Persegi)**:
     * *Nama*: Kubus / Balok Persegi
     * *Sisi/Bidang*: 6 Sisi
     * *Rusuk*: 12 Rusuk
     * *Titik Sudut*: 8 Titik Sudut
     * *Bentuk Alas*: Persegi (4 sisi sama panjang, 4 sudut 90°)
     * *Ciri*: Semua bidang kongruen, diagonal ruang sama panjang.
   * **Rectangle (Balok / Cuboid)**:
     * *Nama*: Balok (Prisma Persegi Panjang)
     * *Sisi/Bidang*: 6 Sisi
     * *Rusuk*: 12 Rusuk (4 panjang, 4 lebar, 4 tinggi)
     * *Titik Sudut*: 8 Titik Sudut
     * *Bentuk Alas*: Persegi Panjang
     * *Ciri*: Memiliki 3 pasang bidang sejajar yang identik.
   * **Triangle (Prisma Segitiga)**:
     * *Nama*: Prisma Segitiga
     * *Sisi/Bidang*: 5 Sisi (2 alas segitiga + 3 bidang tegak)
     * *Rusuk*: 9 Rusuk
     * *Titik Sudut*: 6 Titik Sudut
     * *Bentuk Alas*: Segitiga
     * *Ciri*: Memiliki alas dan atap segitiga yang sejajar dan identik.
   * **Circle (Tabung / Silinder)**:
     * *Nama*: Tabung (Silinder)
     * *Sisi/Bidang*: 3 Sisi (2 lingkaran + 1 selimut melengkung)
     * *Rusuk*: 2 Rusuk Lengkung
     * *Titik Sudut*: 0 Titik Sudut
     * *Bentuk Alas*: Lingkaran
     * *Ciri*: Tidak memiliki sudut tajam/titik sudut, jarak jari-jari konstan.
   * **Trapezoid (Prisma Trapesium)**:
     * *Nama*: Prisma Trapesium
     * *Sisi/Bidang*: 6 Sisi
     * *Rusuk*: 12 Rusuk
     * *Titik Sudut*: 8 Titik Sudut
     * *Bentuk Alas*: Trapesium (sepasang sisi sejajar berjarak tinggi $t$).
   * **Parallelogram (Prisma Jajar Genjang)**:
     * *Nama*: Prisma Jajar Genjang
     * *Sisi/Bidang*: 6 Sisi
     * *Rusuk*: 12 Rusuk
     * *Titik Sudut*: 8 Titik Sudut
     * *Bentuk Alas*: Jajar Genjang (sisi berhadapan sejajar dan sama panjang).
   * **Pentagon (Prisma Segi Lima)**:
     * *Nama*: Prisma Segi Lima
     * *Sisi/Bidang*: 7 Sisi (2 alas segi lima + 5 bidang tegak)
     * *Rusuk*: 15 Rusuk
     * *Titik Sudut*: 10 Titik Sudut
     * *Bentuk Alas*: Segi Lima (Pentagon).
   * **Rhombus (Prisma Belah Ketupat)**:
     * *Nama*: Prisma Belah Ketupat
     * *Sisi/Bidang*: 6 Sisi
     * *Rusuk*: 12 Rusuk
     * *Titik Sudut*: 8 Titik Sudut
     * *Bentuk Alas*: Belah Ketupat (keempat rusuk alas sama panjang).
   * **Kite (Prisma Layang-Layang)**:
     * *Nama*: Prisma Layang-Layang
     * *Sisi/Bidang*: 6 Sisi
     * *Rusuk*: 12 Rusuk
     * *Titik Sudut*: 8 Titik Sudut
     * *Bentuk Alas*: Layang-layang (2 pasang sisi bersebelahan sama panjang).

2. **Tampilan Visual UI (Modern Sci-Fi / Edukasi Kaca Transparan)**:
   * *Backdrop*: Layar penuh gelap semi-transparan dengan vignette halus (`rgba(6, 12, 24, 0.75)`).
   * *Center Holo-Panel*: Kartu kaca transparan (*Glassmorphism*) berbingkai cyan/gold.
   * *Header*: Label badge `[DATA GEOMETRI RUANG - CHAPTER 1]` + Nama Bangun tebal.
   * *Stat Grid (4 Card Elegan)*:
     * 🔷 **SISI / BIDANG**: Angka besar + keterangan.
     * 📏 **RUSUK**: Angka besar + keterangan.
     * 📐 **TITIK SUDUT**: Angka besar + keterangan.
     * 🔵 **BENTUK ALAS**: Nama bentuk alas.
   * *Deskripsi Edukatif*: Teks ringkas penjelasan rumus / sifat-sifat matematis.
   * *Footer Hint*: Petunjuk tombol aksi dinamis (`<b>[RB]</b> Pasang ke Jembatan / Lepas`).
3. **Koneksi Event Otomatis**:
   * Sambungkan ke `GeometricStone.OnTelekinesisGrab()` -> `GeometricShapeInspectorUI.Show(stone.ShapeType)`.
   * Sambungkan ke `GeometricStone.OnTelekinesisRelease()` & `OnSnapped` -> `GeometricShapeInspectorUI.Hide()`.

---

### Bagian 2: Pengetatan Logika Ground Slam pada `PressureButton` & `SlamButton`
1. **Nonaktifkan Injekan Biasa (`allowStepActivation = false`)**:
   * Tombol `SlamButton` di `PressureButton` wajib memiliki `allowStepActivation = false`.
   * `OnTriggerEnter` dan `OnCollisionEnter` **TIDAK BOLEH** langsung memanggil `OnSlammed()`.
2. **Verifikasi Khusus Ground Slam**:
   * Tombol hanya dapat diaktifkan jika:
     a) Dipanggil melalui deteksi benturan `PlayerSlam.DetectSlamButtons()`, ATAU
     b) Collider membentur pemain yang sedang dalam status `PlayerSlam.IsDescending == true` dengan kecepatan benturan ke bawah yang mencukupi.
3. **Pencegahan Bypass**:
   * Jika karakter Poly/Olly hanya berjalan di atas tombol, melompat biasa, atau berdiri diam, tombol tetap kokoh di posisi atas (`IsPressed = false`) dan jembatan/batu sungai **TIDAK AKAN MUNCUL**.

---

### Bagian 3: Standarisasi Tampilan UI Tombol Sesuai Desain Baru
1. Ganti TextMesh biasa pada `PressureButton` dengan canvas world-space badge pill modern (mirip `InteractableUI`):
   * Background: Capsule / Rounded dark badge (`rgba(10, 15, 24, 0.88)`).
   * Teks Dinamis:
     * **Gamepad**: `Lompat <b>[A]</b> + Slam <b>[B]</b>`
     * **Keyboard Profile 1**: `Lompat <b>[SPACE]</b> + Slam <b>[Q]</b>`
     * **Keyboard Profile 2**: `Lompat <b>[ENTER]</b> + Slam <b>[L]</b>`
   * Billboard 360° menghadap kamera yang aktif.
2. Saat tombol berhasil di-slam:
   * Warna badge berubah hijau checklist: `✔ <b>SUKSES DI-SLAM!</b>`.
   * Batu sungai naik ke atas permukaan air secara dramatis.

---

## 3. Langkah Implementasi Kode yang Direkomendasikan

### File 1: `Assets/Scripts/Chapter1/BridgePatching/GeometricShapeInspectorUI.cs`
Buat komponen singleton / runtime UI yang dapat memunculkan overlay informasi saat batu telekinesis diangkat.

### File 2: `Assets/Scripts/Chapter1/BridgePatching/GeometricStone.cs`
Tambahkan trigger pemanggilan `GeometricShapeInspectorUI.Instance.Show(shapeType)` di `OnTelekinesisGrab()` dan `Hide()` di `OnTelekinesisRelease()` serta `OnSnapped`.

### File 3: `Assets/Assets/Scripts/Puzzle/SlamButton.cs` & `Assets/Scripts/Chapter1/RiverCrossing/PressureButton.cs`
* Set default `allowStepActivation = false`.
* Pastikan `CheckSlamInteraction` hanya menerima benturan saat `slam.IsDescending == true`.
* Update fungsi rendering prompt agar menggunakan teks dinamis dari `PlayerActionMapping.GetActionKeyName`.

---

## 4. Kriteria Keberhasilan (Definition of Done)

1. **Olly Mengangkat Batu Geometri di Jembatan**:
   * Muncul GUI overlay layar penuh yang memaparkan data geometri lengkap (Sisi, Rusuk, Titik Sudut, Bentuk Alas, Penjelasan).
   * Saat dilepas / dipasang, GUI overlay tertutup secara halus.
2. **Mekanik Tombol Sungai (`PressureButton`)**:
   * Berjalan di atas tombol -> **TIDAK AKTIF**.
   * Lompat biasa di atas tombol -> **TIDAK AKTIF**.
   * Lompat di udara lalu menekan tombol Slam (`B` / `Q`) dan menghantam tombol -> **TOMBOL TERTEKAN & BATU SUNGAI NAIK**.
3. **UI Tombol**:
   * Menampilkan tombol yang tepat sesuai perangkat (Gamepad vs Keyboard Profile 1 vs Keyboard Profile 2).
4. **Kompilasi**:
   * `Assembly-CSharp.csproj` berhasil di-build dengan **0 Error**.
