# PROMPT TEKNIS: Analisis UI Mount Catapult & Standar Baru HUD Operasional Kendaraan (Catapult & Babi)

> **Lokasi File:** `Prompts/PROMPT_STANDARISASI_UI_KENDARAAN_DAN_MOUNT_CATAPULT.md`  
> **Status:** Analisis Selesai & Dokumen Siap Dieksekusi  
> **Catatan Penting:** Sesuai instruksi pengguna, dokumen ini HANYA berisi analisis mendalam dan prompt teknis lengkap (**JANGAN KERJAKAN KODE SEKARANG**).

---

## 1. Analisis Akar Masalah: Mengapa Tidak Ada UI Sesuai Standar Saat Poly Ingin Naik Catapult?

Berdasarkan audit teknis pada [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs), [`InteractableUI.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs), dan scene [`SC_Chapter2.unity`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scenes/SC_Chapter2.unity), ditemukan **3 penyebab pasti** mengapa tidak ada UI standar yang muncul:

### A. Jarak `maxDistance` Lebih Kecil dari Batas Fisik Collider Sasis (`2.6m < 2.84m`)
1. Komponen standar [`InteractableUI`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs) diikatkan pada objek anak `Driver_Seat` dengan `maxDistance = mountRadius` (**2.6 meter**).
2. Objek `Driver_Seat` berada di bagian depan sasis ketapel pada koordinat lokal `Z = +0.65` (koordinat dunia `Z = 145.65`).
3. Badan belakang ketapel memiliki `BoxCollider` solid pada sasis (`Chassis`) yang memanjang hingga `Z = 143.4`.
4. Saat karakter Poly berjalan mendekati ketapel dari arah belakang (jalur masuk arena dari kebun/tumpukan amunisi), `CharacterController` Poly tertahan oleh collider sasis pada `Z = 142.9`.
5. Jarak 3D nyata antara Poly (`Z = 142.9, Y = 0.05`) ke `Driver_Seat` (`Z = 145.65, Y = 0.75`) adalah:
   $$\text{Jarak} = \sqrt{(145.65 - 142.9)^2 + (0.75 - 0.05)^2} \approx \mathbf{2.84\text{ meter}}$$
6. Di [`InteractableUI.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs#L373-L380):
   ```csharp
   float distance = Vector3.Distance(transform.position, characterTarget.position);
   bool isWithinDistance = distance <= maxDistance;
   if (!isWithinDistance)
   {
       isVisible = false;
       return; // <-- UI DISEMBUNYIKAN SEKETIKA KARENA 2.84m > 2.6m!
   }
   ```
   **Hasil:** Karena Poly secara fisik terhalang di jarak 2.84m, nilai `isWithinDistance` selalu **FALSE**, sehingga badge UI mengambang standar **tidak pernah muncul sama sekali di layar**.

### B. UI Lama Dimatikan, Tetapi UI Baru Tidak Pernah Menggantikannya
- Di [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs#L580-L591):
  ```csharp
  if (!_isDriverMounted)
  {
      if (driverPromptBadge != null && driverPromptBadge.activeSelf)
      {
          driverPromptBadge.SetActive(false); // UI teks 3D lama dinonaktifkan
      }
      if (_driverMountInteractUI != null && !_driverMountInteractUI.enabled)
      {
          _driverMountInteractUI.enabled = true;
      }
      return;
  }
  ```
  Objek 3D teks lama (`Driver_Prompt_Badge`) sengaja dimatikan agar digantikan oleh `InteractableUI`. Tetapi karena `InteractableUI` gagal memenuhi syarat jarak (Poin A), **tidak ada satu pun UI yang tampil di layar** (layar kosong tanpa instruksi).

### C. Titik Ikat UI (Pivot) Berada di Objek Anak yang Terlalu Maju
- Di `SetupDriverPromptBadge()`, `InteractableUI` dipasang pada `seatObj` (`Driver_Seat`), bukan pada **pusat kendaraan** (`Catapult_Vehicle.transform`).
- Ini membuat offset posisi floating badge berada terlalu jauh ke depan dan meleset dari sudut pandang kamera pemain yang mendekati ketapel dari belakang.

---

## 2. Standar Baru UI Operasional Kendaraan (In-Vehicle Operating HUD)

Sesuai permintaan:
1. **Posisi:** **Bawah-Tengah Layar** (*Screen-Space Overlay HUD, Bottom-Center*).
2. **Format Keterangan:** **Sangat ringkas (1 - 2 kata per fungsi)**.
3. **Dinamis:** Berubah otomatis secara real-time mengikuti perangkat yang sedang digunakan (**Gamepad** vs **Keyboard Profile 1** vs **Keyboard Profile 2**).
4. **Berlaku untuk:** **Catapult** dan **Babi (Pig Ride)**.

---

### A. Desain Visual & Tata Letak HUD Bawah-Tengah
- **Tipe Komponen:** Screen-Space Overlay Canvas dengan `CanvasScaler` (Reference Resolution 1920x1080).
- **Posisi Anchor:** Bawah Tengah (`anchorMin = (0.5, 0)`, `anchorMax = (0.5, 0)`, `pivot = (0.5, 0)`, `anchoredPosition = (0, 32)`).
- **Container Box:** Kapsul memanjang (*rounded pill*) semi-transparan dengan gaya modern minimalis:
  - Background: Hitam kebiruan elegan (`#0C1017`, Alpha ~85%).
  - Border: Garis tipis 1.5px dengan aksen halus (`#30363D`).
  - Padding: Horizontal 24px, Vertikal 8px.
- **Tipografi:** TextMeshProUGUI dengan font tebal (*Bold*) yang mudah dibaca cepat saat aksi berlangsung. Tombol menggunakan tag warna/badge kontras (Gold `#FFDF59` / Cyan `#38F3FF`), pemisah menggunakan dot separator (` • `).

---

### B. Spesifikasi Konten Teks Ringkas (1-2 Kata)

#### 1. Catapult (Pengemudi: Poly)

| Kondisi | Kontrol Keyboard (P1 WASD) | Kontrol Gamepad (P1) |
|---|---|---|
| **Belum Ada Batu** (Menunggu Olly) | `[A][D] Geser  •  [W][S] Sudut  •  <color=#888>(Tunggu Batu)</color>  •  [X] Turun` | `LS Geser  •  LS ↕ Sudut  •  <color=#888>(Tunggu Batu)</color>  •  [X] Turun` |
| **Batu Siap Tembak** (Loaded) | `[A][D] Geser  •  [W][S] Sudut  •  <color=#FFDF59><b>[Space] Tembak</b></color>  •  [X] Turun` | `LS Geser  •  LS ↕ Sudut  •  <color=#FFDF59><b>[A] Tembak</b></color>  •  [X] Turun` |

> *Catatan:* Teks aksi dibuat strictly 1-2 kata: `Geser`, `Sudut`, `Tembak`, `Turun`.

#### 2. Balapan Babi / Pig Ride (Co-op 2 Player: Poly & Olly)

| Perangkat Aktif | Konten HUD Bawah-Tengah (Ringkas) |
|---|---|
| **Semua Keyboard** (P1 WASD + P2 Panah/Numpad) | `P1 [A][D] Setir  •  P2 [Enter] Lompat` |
| **Semua Gamepad** (P1 Pad 1 + P2 Pad 2) | `P1 LS Setir  •  P2 [A] Lompat` |
| **Campuran** (P1 Gamepad + P2 Keyboard) | `P1 LS Setir  •  P2 [Enter] Lompat` |
| **Campuran** (P1 Keyboard + P2 Gamepad) | `P1 [A][D] Setir  •  P2 [A] Lompat` |

> *Catatan:* Menghapus total `OnGUI()` banner lawas yang berada di atas layar. HUD babi kini tampil bersih di bawah-tengah dengan pembagian peran yang sangat ringkas: `Setir` dan `Lompat`.

---

## 3. PROMPT TEKNIS PELAKSANAAN (SIAP DIJALANKAN NANTI)

```markdown
# TASK: Implementasi Standar Baru UI Mount & In-Vehicle Operating HUD Bawah-Tengah (Catapult & Babi)

Bertindaklah sebagai **Lead Unity UI/UX & Gameplay Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

Selesaikan masalah UI mount Catapult yang tidak muncul, serta bangun sistem HUD operasional kendaraan baru yang terletak di **bawah-tengah layar** dengan teks ringkas (1-2 kata per aksi) dan dinamis mengikuti Gamepad/Keyboard untuk **Catapult** dan **Babi**.

---

### TAHAP 1: Perbaikan Floating UI Mount Catapult

Buka file: [`Assets/Scripts/Chapter2/Catapult/CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs)

1. **Ubah Titik Ikat & Perbesar `mountRadius` pada `InteractableUI`**:
   - Di `SetupDriverPromptBadge()`:
     - Ikat `InteractableUI` langsung pada `gameObject` (pusat Catapult), BUKAN pada `driverSeat` anak yang terlalu maju ke depan.
     - Setel `mountRadius = 4.5f` (naik dari 2.6f) sehingga saat Poly tertahan di belakang sasis (jarak 2.84m), Poly **tetap berada di dalam jangkauan deteksi UI**.
     ```csharp
     _driverMountInteractUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Naik Kemudi", 4.5f);
     if (_driverMountInteractUI != null)
     {
         _driverMountInteractUI.TargetPlayer = PromptTargetPlayer.Anyone;
     }
     ```
2. **Sinkronisasi Jarak Logika Mount**:
   - Di `HandleMountingInteraction()`, pastikan pengecekan jarak pemain menggunakan `Mathf.Min(distToSeat, distToVehicle) <= 4.5f`.
   - Gunakan `PlayerActionMapping.IsInteractPressed(...)` agar tombol `[E]` (Keyboard) dan `[X]` (Gamepad) dari Poly langsung terbaca dengan benar.

---

### TAHAP 2: Pembuatan Komponen Shared In-Vehicle HUD Bawah-Tengah

Buat script baru atau helper UI: `Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs`

1. **Struktur Komponen**:
   - Menghasilkan Canvas Screen-Space Overlay otomatis jika belum ada.
   - RectTransform ditempatkan di **Bawah-Tengah**:
     - `anchorMin = new Vector2(0.5f, 0f)`
     - `anchorMax = new Vector2(0.5f, 0f)`
     - `pivot = new Vector2(0.5f, 0f)`
     - `anchoredPosition = new Vector2(0f, 32f)`
     - `sizeDelta = new Vector2(620f, 44f)`
   - Desain visual rounded pill:
     - Background semi-transparan `#0C1017` (Alpha 0.88).
     - TextMeshProUGUI horizontal terpusat dengan font tebal.
2. **Metode Publik Update Teks Dinamis**:
   - `public void ShowCatapultHUD(bool isLoaded, BasePlayerController driver)`:
     - Mendeteksi apakah `driver` menggunakan Gamepad atau Keyboard via `driver.GetEffectiveInputSource()`.
     - Menyusun string ringkas:
       - Keyboard: `[A][D] Geser  •  [W][S] Sudut  •  {(isLoaded ? "<color=#FFDF59><b>[Space] Tembak</b></color>" : "<color=#888>(Tunggu Batu)</color>")}  •  [X] Turun`
       - Gamepad: `LS Geser  •  LS ↕ Sudut  •  {(isLoaded ? "<color=#FFDF59><b>[A] Tembak</b></color>" : "<color=#888>(Tunggu Batu)</color>")}  •  [X] Turun`
   - `public void ShowPigRideHUD(BasePlayerController p1, BasePlayerController p2)`:
     - Membaca perangkat P1 (Poly) dan P2 (Olly).
     - Format: `{p1Key} Setir  •  {p2Key} Lompat`
       - Contoh: `P1 [A][D] Setir  •  P2 [Enter] Lompat` atau `P1 LS Setir  •  P2 [A] Lompat`.
   - `public void HideHUD()`:
     - Menyembunyikan panel HUD dengan transisi halus saat turun atau balapan selesai.

---

### TAHAP 3: Integrasi HUD ke `CatapultController.cs`

1. Hapus teks 3D mentah mengambang (`driverPromptBadge` 3D TextMeshPro di atas kepala Poly).
2. Saat `_isDriverMounted == true`, panggil:
   ```csharp
   VehicleOperatingHUD.Instance.ShowCatapultHUD(IsLoaded && !_isFiring, _mountedPlayer);
   ```
3. Saat `DismountDriver()` dipanggil, panggil `VehicleOperatingHUD.Instance.HideHUD()`.

---

### TAHAP 4: Integrasi HUD ke `PigMountController.cs`

Buka file: [`Assets/Scripts/Chapter2/PigRide/PigMountController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigMountController.cs)

1. **Hapus Seluruh Method `OnGUI()`**:
   - Hapus baris 131 s.d. 165 (`OnGUI()`, `InitHUDStyles()`, `_hudBoxStyle`, `_textStyle`).
2. **Aktifkan HUD Bawah-Tengah Saat Menaiki Babi**:
   - Di `Update()`, jika `IsMounted == true`:
     ```csharp
     VehicleOperatingHUD.Instance.ShowPigRideHUD(_polyPlayer, _ollyPlayer);
     ```
3. Saat `Crash()` atau `Finish()`, sembunyikan HUD jika pemain turun.

---

### TAHAP 5: Validasi & Kriteria Keberhasilan (Definition of Done)

1. **Kompilasi Bersih**: Project lulus build tanpa error (`dotnet build`).
2. **Uji UI Dekat Catapult (Mount)**:
   - Poly berjalan mendekati ketapel dari arah belakang (jalan masuk kebun).
   - Badge floating emas standar `[E] / [X]  Naik Kemudi` langsung muncul secara elegan di atas ketapel saat berada dalam radius 4.5m (tanpa terhalang collider sasis).
3. **Uji HUD Mengemudi Catapult (Bawah-Tengah)**:
   - Tekan tombol naik -> Poly naik ke kursi kemudi.
   - Tepat di **bawah-tengah layar** muncul HUD kapsul minimalis dengan teks ringkas:
     - Saat belum ada amunisi: `[A][D] Geser  •  [W][S] Sudut  •  (Tunggu Batu)  •  [X] Turun`
     - Saat Olly memasang batu: Bagian tembak menyala emas terang: `[Space] Tembak` (atau `[A] Tembak` di gamepad).
     - Jika berganti ke Gamepad, teks seketika berubah dinamis menjadi `LS Geser`, `LS ↕ Sudut`, `[A] Tembak`, `[X] Turun`.
4. **Uji HUD Balapan Babi (Bawah-Tengah)**:
   - Naik babi -> Banner `OnGUI()` lawas di atas layar sudah hilang total.
   - Di bawah-tengah layar tampil instruksi singkat co-op: `P1 [A][D] Setir  •  P2 [Enter] Lompat` (Keyboard) atau `P1 LS Setir  •  P2 [A] Lompat` (Gamepad).
```

---

Dokumen ini tersimpan di:
📁 **[`Prompts/PROMPT_STANDARISASI_UI_KENDARAAN_DAN_MOUNT_CATAPULT.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_STANDARISASI_UI_KENDARAAN_DAN_MOUNT_CATAPULT.md)**
