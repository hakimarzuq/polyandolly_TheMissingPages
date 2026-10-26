# PROMPT IMPLEMENTASI & AUDIT PERBAIKAN CHAPTER 3 (FLOW OVERLAY, FLOOR, SLAM BUTTON, NET FOLDING)

## 1. DESKRIPSI MASALAH & ANALISIS TEKNIS (ROOT CAUSE)

Berdasarkan pengujian langsung di scene `Assets/Scenes/SC_Chapter3.unity`, ditemukan 4 isu kritis gameplay dan alur pemain:

### Isu 1: Urutan Sinematik vs ChapterDeviceSelectOverlay
* **Gejala:** Saat menekan Play, cutscene truk intro langsung berjalan di `Start()`, padahal pemain masih berada di overlay pemilihan kontroler (`ChapterDeviceSelectOverlay`) dengan `Time.timeScale = 0`. Setelah pemain memilih karakter, sinematik sudah terlewat atau posisi pemain ter-unlock secara prematur.
* **Akar Masalah:** `Chapter3IntroSequence.cs` memulai sekuens di `Start()` secara sinkron tanpa menunggu status `ChapterDeviceSelectOverlay.IsOverlayActive`. Selain itu, saat overlay ditutup, `FinishSelectionRoutine` memanggil `SetCharactersActive(true)` yang melepas kuncian pemain di dalam bak truk.
* **Solusi:** `Chapter3IntroSequence.cs` harus menunggu hingga `ChapterDeviceSelectOverlay.Instance.IsOverlayActive == false` sebelum memulai sekuens sinematik. Kuncian input pemain harus tetap dipertahankan hingga Poly & Olly melompat keluar dari bak truk ke lantai pabrik.

### Isu 2: Dimensi Lantai Pabrik & Area Truk Luar
* **Gejala:** Lantai pabrik terasa sempit ($X = 22\text{ m}$), dan di luar gerbang pabrik ($Z = -22\text{ m}$ s/d $-8\text{ m}$) di mana truk mundur melaju, tidak terdapat lantai (`Floor` hanya mencakup $Z = -8$ s/d $+24$), sehingga truk melayang di atas void saat intro.
* **Akar Masalah:** Objek lantai hanya satu slab di `Factory_Entrance_Room` berdimensi $22 \times 0.5 \times 32$.
* **Solusi:** 
  1. Perlebar lantai pabrik `Floor` menjadi $X = 34\text{ m}$.
  2. Tambahkan `Outside_Driveway_Floor` di $Z = -20\text{ m}$ ($34 \times 0.5 \times 24\text{ m}$) agar jalur truk dari titik spawn luar memiliki landasan aspal/beton yang solid dan berkesinambungan.

### Isu 3: Tombol Tekanan Tidak Memerlukan Ground Slam (Terinjak Biasa)
* **Gejala:** Pemain cukup berjalan/menginjak tombol `PressureButton_P1` dan `PressureButton_P2` untuk mengaktifkan pabrik, padahal mekanik inti puzzle membutuhkan Ground Slam (Jump + Slam).
* **Akar Masalah:** Variabel `allowStepActivation` di `FactoryPressureButton.cs` dan pada instance scene bernilai `true`.
* **Solusi:** Matikan `allowStepActivation = false`. Pastikan tombol hanya amblas (latch) jika terkena hantaman Ground Slam dari `PlayerSlam.cs` atau kecepatan jatuh $CC.velocity.y < -2.0\text{ m/s}$.

### Isu 4: Jaring Balok & Prisma Tidak Bisa Dilipat (UI Muncul Tapi Tidak Bereaksi)
* **Gejala:** Prompt "Lipat Jaring Balok" muncul di atas jaring meja, namun saat tombol interaksi ([E] / [X]) ditekan, tidak ada respon apapun.
* **Akar Masalah:**
  1. Objek `NetFolding_Minigame_UI` (yang memegang script `NetFoldingMinigame.cs`) berstatus **INACTIVE** (`activeSelf = false`) di hierarki scene `Folding_Area`!
  2. Di dalam `NetFoldingMinigame.cs`, resolusi jaring menggunakan `transform.Find("Cuboid_Net_Object")`, padahal jaring berada di `Nets_Container` (bukan child dari minigame). Hal ini menyebabkan `cuboidNet == null`.
  3. Pengecekan radius interaksi menggunakan jarak 3D Euclidean (`Vector3.sqrMagnitude`). Ketika jaring berada di atas meja atau digantung derek ($Y = 12\text{ m}$ atau $Y = 1.4\text{ m}$), perbedaan tinggi vertikal menyebabkan pengecekan jarak selalu gagal jika pemain berdiri di lantai.
* **Solusi:**
  1. Aktifkan GameObject `NetFolding_Minigame_UI` di hierarki scene (`activeSelf = true`).
  2. Perbaiki pencarian fallback `cuboidNet` dan `prismNet` menggunakan `GameObject.Find` lintas hierarki scene.
  3. Perbaiki kalkulasi jarak interaksi menggunakan jarak horizontal ($XZ$) dengan toleransi ketinggian vertikal, sehingga pemain di depan meja dapat memulai minigame dengan mulus.

---

## 2. RENCANA EKSEKUSI TEKNIS

1. **Chapter3IntroSequence.cs**:
   - Integrasikan `IEnumerator Start()` yang melakukan polling `while (ChapterDeviceSelectOverlay.Instance != null && ChapterDeviceSelectOverlay.Instance.IsOverlayActive) yield return null;`.
   - Pastikan kuncian kontrol pemain di bak truk dipertahankan sampai pemain mendarat di lantai.
2. **FactoryPressureButton.cs**:
   - Ubah default `allowStepActivation = false`.
   - Pastikan deteksi Ground Slam `PlayerSlam` tetap 100% responsif.
3. **NetFoldingMinigame.cs**:
   - Perbaiki pencarian `cuboidNet` dan `prismNet`.
   - Gunakan kalkulasi jarak silindris/horizontal untuk interaksi pemain di meja.
   - Sediakan backward-compatible listener dan auto-activation yang andal.
4. **Chapter3SceneRefurbisher.cs**:
   - Konfigurasi lantai pabrik: perlebar `Floor` ($X = 34$), bangun `Outside_Driveway_Floor` ($Z = -20$, $34 \times 0.5 \times 24$).
   - Aktifkan `NetFolding_Minigame_UI` di hierarki scene (`activeSelf = true`).
   - Terapkan `allowStepActivation = false` pada `PressureButton_P1` dan `PressureButton_P2`.
   - Hubungkan referensi `cuboidNet` dan `prismNet` secara serialized.
5. **Verifikasi & QA**:
   - Jalankan `Chapter3SceneRefurbisher` via Unity MCP menu.
   - Jalankan `Chapter3IntegrationTestRunner` (12 Tests) dan `VehicleHUDTestRunner` (8 Tests).
   - Validasi `dotnet build` (0 Errors).
   - Simpan scene `Assets/Scenes/SC_Chapter3.unity`.
