# PROMPT TEKNIS: Kontrol Kamera Kendaraan (Babi & Catapult) dan Standardisasi Modern UI Interaksi

> **Status:** Analisis Selesai & Dokumen Prompt Siap Dieksekusi  
> **Catatan Penting:** Sesuai instruksi, dokumen ini HANYA berisi analisis dan prompt instruksi teknis lengkap (**JANGAN DIKERJAKAN LANGSUNG**).

---

## 1. Analisis Akar Masalah (Root Cause Analysis)

### A. Masalah Kamera Terkunci Saat Mengendarai Babi & Catapult

Berdasarkan audit mendalam pada codebase:
- [`CameraController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/CameraController.cs)
- [`DynamicSplitScreen.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs)
- [`PigMountController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigMountController.cs)
- [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs)

Ditemukan **3 faktor utama** yang menyebabkan kamera tidak bisa dikontrol saat pemain mengendarai Babi dan Catapult:

#### 1. Input Pemain Dimatikan Total (`SetInputActive(false)`)
- Saat menaiki Babi (`PigMountController.Mount()`, baris 485) dan menaiki Catapult (`CatapultController.MountDriver()`, baris 420), script memanggil:
  ```csharp
  bpc.SetInputActive(false);
  bpc.enabled = false;
  ```
- Pada [`BasePlayerController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Player/BasePlayerController.cs#L214-L232):
  `IsInputActive => (playerInput != null && playerInput.enabled) || enableStandaloneFallback;`
  Memanggil `SetInputActive(false)` mengubah `IsInputActive` menjadi `false`.
- Akibatnya, pada [`CameraController.ReadLookInput()`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/CameraController.cs#L244-L248):
  ```csharp
  BasePlayerController bpc = target.GetComponent<BasePlayerController>();
  if (bpc != null && !bpc.IsInputActive)
  {
      return Vector2.zero; // <-- SEMUA INPUT KAMERA (MOUSE / RIGHT STICK) DIBLOKIR TOTAL!
  }
  ```
  Karena `IsInputActive == false`, fungsi selalu mengembalikan `(0, 0)`, sehingga orbit kamera mati total!

#### 2. Kamera Gabungan (`sharedCamera`) Tidak Memiliki Fitur FreeLook / Orbit
- Saat kedua pemain menaiki babi bersamaan (atau saat Poly dan Olly berdekatan di area ketapel, jarak < 9m), sistem kamera otomatis masuk ke **Mode Merged (`sharedCamera`)** via [`DynamicSplitScreen.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs#L254-L258).
- Pada mode ini, posisi dan rotasi kamera dikunci secara matematis setiap frame:
  ```csharp
  Vector3 midpoint = (polyTarget.position + ollyTarget.position) * 0.5f;
  Vector3 idealSharedPos = midpoint + (sharedOffsetDirection * targetSharedDist);
  Quaternion idealSharedRot = Quaternion.LookRotation((midpoint + Vector3.up * lookAtHeightOffset) - idealSharedPos);
  sharedCamera.transform.position = Vector3.Lerp(sharedCamera.transform.position, idealSharedPos, Time.deltaTime * cameraSmoothSpeed);
  sharedCamera.transform.rotation = Quaternion.Slerp(sharedCamera.transform.rotation, idealSharedRot, Time.deltaTime * cameraSmoothSpeed);
  ```
- Arah offset `sharedOffsetDirection` bersifat kaku/statis (`Vector3(0f, 0.75f, -1.0f).normalized`). Kamera tidak membaca input analog Right Stick maupun Mouse sama sekali, sehingga kamera membeku di sudut belakang statis.

#### 3. Ketiadaan Transisi Target Kamera Kendaraan
- Pemain yang menaiki Babi disembunyikan visualnya (`renderers.enabled = false`) dan di-parent ke babi.
- Kamera tetap menargetkan transform pemain yang sedang mati script-nya, bukan target kendaraan dengan konfigurasi chase/orbit kamera yang adaptif.

---

### B. Masalah Standar UI Perintah Interaksi Saat Ini

Di Chapter 2, UI perintah klik / interaksi masih belum mengikuti standar baru:

1. **Prompt Naik Babi ([`PigInteractionPrompt.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs))**:
   - Memakai 3D TextMesh/TextMeshPro statis dengan teks mentah: `"TEKAN [X] / [E] UNTUK NAIK BABI"`.
   - Tidak menggunakan badge kapsul/pill modern dengan background semi-transparan, aksen neon, billboard kamera halus, dan animasi pop-in fade.
2. **HUD Balapan Babi ([`PigMountController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigMountController.cs#L131-L165))**:
   - Menggunakan GUI lawas Unity (`OnGUI()`, `GUI.Box`, `GUI.Label`) yang menyebabkan alokasi memori berulang (GC spikes) dan tampilan retro kuno yang tidak seragam dengan sisa game.
   - Teks instruksi hardcode keyboard: `"👥 BALAPAN BABI CO-OP: P1 (Poly) [A / D] Setir Jalur | P2 (Olly) [ENTER] Lompat"`, tidak menyesuaikan bila bermain dengan Gamepad (P1 Left Stick/D-Pad, P2 Tombol A).
3. **Prompt Naik & Kontrol Catapult ([`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs))**:
   - Membuat badge manual `Driver_Prompt_Badge` berupa teks mentah `"POLY: [E] NAIK KETAPEL"`.
   - Saat sedang mengemudi, teks berganti secara manual dan kaku:
     `"[A]/[D] GESER KETAPEL | [W]/[S] NAIK-TURUN ARM\n[X] / [B] / [E] TURUN"`
   - Tidak ada adaptasi icon/badge dinamis sesuai Gamepad vs Keyboard.
4. **Prompt Amunisi Batu Catapult ([`CatapultBoulder.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultBoulder.cs))**:
   - Sebagian batu masih memakai badge teks lokal fallback manual bukannya terpusat penuh menggunakan [`InteractableUI`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs).

---

## 2. Standar Baru UI & Arsitektur yang Ditetapkan

### A. Standar Visual UI Interaksi (Modern Minimalist Pill Badge)
Mengikuti standar [`InteractableUI.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs):
1. **Bentuk Badge**:
   - Kapsul/Pill horizontal melengkung (rounded pill container).
   - Warna Background: Hitam elegan semi-transparan (`#12141C`, Alpha ~85%).
   - Border Halus: Glow tipis dengan aksen warna karakter (Gold `#FFDF59` untuk Poly/Interaksi Umum, Cyan `#38F3FF` untuk Olly/Telekinesis).
2. **Tipografi Dinamis (Device-Aware Glyphs)**:
   - Terintegrasi langsung dengan [`PlayerActionMapping.GetActionKeyName(ActionPromptType, BasePlayerController)`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Lobby/PlayerInputSource.cs#L140-L186).
   - **Gamepad**: Menampilkan tombol gamepad (`[X]` untuk Naik/Interaksi, `[RB]` untuk Grab, `[A]` untuk Lompat/Tembak).
   - **Keyboard P1 (WASD)**: Menampilkan `[E]` (Naik/Interaksi), `[F]` (Grab), `[Space]` (Lompat/Tembak).
   - **Keyboard P2 (Panah)**: Menampilkan `[F]` atau `[Num 0]` (Grab), `[Enter]` (Lompat).
   - Label aksi ringkas di samping tombol (misal: `[E]  Naik Babi` atau `[X]  Naik Ketapel`).
3. **Animasi & Behavior**:
   - Billboarding 360° menghadap orientasi kamera pemain aktif secara dinamis.
   - Smooth Alpha Fade (masuk saat mendekat <= `detectionRadius`, keluar saat menjauh).
   - Smooth Scale Pop (skala 0.85 -> 1.0 saat aktif).
   - Otomatis disembunyikan saat sedang dikendarai atau saat objek sedang digenggam.

### B. Arsitektur Kontrol Kamera Kendaraan (Vehicle Orbit / FreeLook)
1. **Pemisahan Kunci Pergerakan Karakter vs Kontrol Kamera**:
   - Saat pemain menaiki Babi atau Catapult, kaki karakter tidak boleh berjalan di tempat (`IsMovementLocked = true`, CharacterController dinonaktifkan).
   - **TETAPI** input rotasi kamera (`ReadLookInput`) **HARUS TETAP AKTIF**!
   - Di [`BasePlayerController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Player/BasePlayerController.cs), tambahkan status `IsMountedVehicle = true` atau izinkan pembacaan look input dari perangkat pemain yang bersangkutan meskipun `SetInputActive(false)` dipanggil untuk fisika jalan kaki.
2. **Kontrol Kamera pada Babi (Pig Ride)**:
   - Posisi kamera mengikuti Babi dengan smooth damp.
   - Pemain 1 (Poly) atau Pemain 2 (Olly) dapat menggunakan **Right Stick (Gamepad)** atau **Mouse** untuk mengorbit kamera 360° horizontal (Yaw) dan -15° s.d. 60° vertikal (Pitch).
   - Kamera memiliki auto-recenter lembut ke arah laju babi jika tidak ada input look selama 2.5 detik.
3. **Kontrol Kamera pada Catapult**:
   - Pengemudi Catapult (Poly) dapat memutar kamera bebas 360° menggunakan Right Stick / Mouse untuk melihat Boss Scarecrow di seberang arena, memeriksa amunisi yang dibawa Olly di belakang, maupun mengamati rudal yang datang.
   - Gerakan geser Catapult ([A]/[D]) dan elevasi lengan ([W]/[S]) tidak membatasi kebebasan kamera memandang.

---

## 3. PROMPT PELAKSANAAN TEKNIS (SIAP DIJALANKAN NANTI)

```markdown
# TASK: Implementasi Kontrol Kamera Kendaraan (Babi & Catapult) dan Standardisasi UI Interaksi Baru

Bertindaklah sebagai **Lead Unity Gameplay & Systems Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

Lakukan pembaruan menyeluruh pada kontrol kamera saat menaiki kendaraan (Babi dan Catapult) agar kamera dapat dikontrol bebas (Orbit / FreeLook 360° via Right Stick & Mouse), serta perbarui semua UI perintah interaksi (Mount, Drive, Aim, Fire, Boulder Pickup) mengikuti standar modern minimalist pill badge yang adaptif terhadap perangkat.

---

### TAHAP 1: Modifikasi Core Kamera & Player Input (Dukungan Kamera Kendaraan)

1. **Perbaikan Pembacaan Input Kamera Saat Berkendara ([`Assets/Assets/Scripts/Camera/CameraController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/CameraController.cs))**:
   - Di dalam method `ReadLookInput()`, ubah pengecekan:
     ```csharp
     BasePlayerController bpc = target.GetComponent<BasePlayerController>();
     if (bpc != null && !bpc.IsInputActive)
     {
         return Vector2.zero;
     }
     ```
     Menjadi:
     ```csharp
     BasePlayerController bpc = target.GetComponent<BasePlayerController>();
     // Jika pemain dinonaktifkan gerak fisiknya karena sedang mengendarai kendaraan (IsMounted),
     // input look (kamera) TETAP diizinkan dibaca dari profil perangkatnya!
     if (bpc != null && !bpc.IsInputActive && !bpc.IsMovementLocked)
     {
         return Vector2.zero;
     }
     ```
   - Pastikan routing perangkat Gamepad / Keyboard tetap terisolasi dengan rapi via `PlayerActionMapping.ReadLookInput(src, pad, allowMouse, mouseSensitivity)`.

2. **Dukungan Orbit pada Kamera Bersama ([`Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs))**:
   - Tambahkan variabel orbital yaw & pitch pada `sharedCamera` saat dalam mode Merged (`splitProgress < 0.5f`).
   - Saat pemain berada di atas kendaraan (Babi), izinkan pembacaan input look dari kontroler aktif untuk memutar `sharedOffsetDirection` mengelilingi titik tengah kendaraan, sehingga pemain dapat melihat sekeliling lintasan balap babi secara 360 derajat.
   - Tambahkan fitur auto-align / recenter halus ke arah hadap kendaraan bila tidak ada input kamera selama 2 detik.

---

### TAHAP 2: Pembaruan Sistem Babi (Pig Ride Camera & UI)

1. **Pembaruan Kontrol Kamera Saat Naik Babi ([`Assets/Scripts/Chapter2/PigRide/PigMountController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigMountController.cs))**:
   - Saat `Mount(List<GameObject> players)` dipanggil:
     - Jangan matikan seluruh pembacaan input; gunakan `bpc.IsMovementLocked = true` agar pemain tidak berjalan/melompat sendiri di atas babi, tetapi jaga profil input tetap terbaca untuk kamera.
     - Berikan referensi transform babi ke kamera agar orbit kamera berpusat di atas punggung babi dengan radius pandang yang nyaman (jarak kamera ~6.5m, tinggi pivot ~1.6m).
   - Pastikan saat menabrak rintangan (`Crash()`) atau selesai (`Finish()`), orientasi kamera pulih secara mulus tanpa sentakan tajam (zero snapping).

2. **Modernisasi UI Interaksi Naik Babi ([`Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs))**:
   - Hapus teks 3D lama `"TEKAN [X] / [E] UNTUK NAIK BABI"`.
   - Gunakan sistem [`InteractableUI`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs) dengan:
     - `PromptAction = ActionPromptType.Interact`
     - `ActionLabel = "Naik Babi"`
     - `TargetPlayer = PromptTargetPlayer.Anyone`
   - UI akan otomatis menampilkan:
     - **Gamepad**: Badge elegan emas `[X]  Naik Babi`
     - **Keyboard P1**: Badge elegan emas `[E]  Naik Babi`
     - **Keyboard P2**: Badge elegan emas `[F]  Naik Babi`
   - Pastikan billboard menghadap kamera aktif dan memiliki animasi fade & pop scale.

3. **Penggantian HUD Lawas `OnGUI()` ke Modern Banner ([`Assets/Scripts/Chapter2/PigRide/PigMountController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigMountController.cs))**:
   - Hapus seluruh method `OnGUI()` dan alokasi `GUIStyle` / `Texture2D` runtime.
   - Buat Canvas HUD screen-space modern (atau world-space HUD di atas layar) dengan komponen `TextMeshProUGUI` berlatar kapsul semi-transparan.
   - Tampilkan petunjuk kontrol dinamis sesuai perangkat masing-masing pemain:
     - P1: `[A]/[D]` (Keyboard) / `LS` (Gamepad) `Setir Jalur`
     - P2: `[ENTER]` (Keyboard) / `[A]` (Gamepad) `Lompat`

---

### TAHAP 3: Pembaruan Sistem Catapult (Catapult Camera & UI)

1. **Pembaruan Kontrol Kamera Driver Catapult ([`Assets/Scripts/Chapter2/Catapult/CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs))**:
   - Saat Poly naik ke kursi kemudi (`MountDriver()`):
     - Pertahankan status look input Poly agar kamera orbit tetap berputar 360° mengelilingi Catapult menggunakan Right Stick Gamepad 1 atau Mouse.
     - Pisahkan input kemudi lateral ([A]/[D] / Left Stick) dan elevasi lengan ([W]/[S]) dari input kamera (Right Stick / Mouse), sehingga Poly dapat mengarahkan tembakan sambil menoleh ke Boss atau melihat Olly di belakang.
   - Saat Poly turun (`DismountDriver()`), kembalikan target dan orientasi kamera pemain dengan mulus.

2. **Modernisasi UI Interaksi Catapult**:
   - **Prompt Naik Kursi Kemudi**:
     - Gantikan `Driver_Prompt_Badge` mentah dengan badge [`InteractableUI`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs):
       - `PromptAction = ActionPromptType.Interact`
       - `ActionLabel = "Naik Kemudi"`
       - Poly Gamepad: `[X]  Naik Kemudi`
       - Poly Keyboard: `[E]  Naik Kemudi`
   - **HUD Driver Controls Saat Mengemudi**:
     - Perbarui visual petunjuk tombol menjadi badge rapi dengan icon/teks ringkas:
       - Kemudi: `LS / [A][D]`
       - Elevasi: `LS Vertikal / [W][S]`
       - Tembak: `[A] / [SPACE]` (hanya menyala saat batu terpasang)
       - Turun: `[X] / [E]`
   - **Prompt Amunisi Batu ([`CatapultBoulder.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultBoulder.cs))**:
     - Pastikan setiap boulder yang dispawn oleh `CatapultAmmoDispenser` otomatis memiliki komponen `InteractableUI.EnsureAttached(boulder, ActionPromptType.TelekinesisGrab, "Angkat Batu")`.
     - Olly Gamepad otomatis melihat `[RB]  Angkat Batu`, Keyboard P1 melihat `[F]  Angkat Batu`, Keyboard P2 melihat `[Num 0]  Angkat Batu`.

---

### TAHAP 4: Validasi & Kriteria Keberhasilan (Definition of Done)

1. **Validasi Kompilasi**:
   - Pastikan project terkompilasi bersih tanpa error dan tanpa warning baru di Unity 6000.x (`dotnet build`).
2. **Uji Kontrol Kamera Babi**:
   - Naiki babi dengan [X] / [E]. Saat babi melaju maju di track, gerakkan Right Stick pada Gamepad atau Mouse pada PC -> Kamera berputar 360° mengelilingi babi secara halus tanpa clipping dan tanpa mengunci setir babi.
   - Lepaskan kontrol look -> Kamera melakukan auto-recenter lembut menghadap ke depan lintasan balap.
3. **Uji Kontrol Kamera Catapult**:
   - Poly menaiki kursi kemudi Catapult dengan [X] / [E].
   - Poly dapat menggeser ketapel ke kiri-kanan dengan [A]/[D] / Left Stick, mengatur elevasi arm dengan [W]/[S], dan **pada saat bersamaan** dapat mengontrol kamera 360° dengan Right Stick / Mouse untuk melihat Boss Scarecrow dan amunisi di sekeliling.
4. **Uji Standar Baru UI**:
   - Semua perintah klik / interaksi pada Babi, Catapult, dan Batu Amunisi tampil sebagai badge rounded pill modern dengan warna kontras tinggi, billboard halus menghadap kamera, dan teks tombol otomatis berganti sesuai perangkat aktif (Gamepad vs Keyboard Profile 1 vs Keyboard Profile 2).
   - Tidak ada lagi teks `OnGUI()` kuno di layar.
```

---

## 4. Ringkasan File & Komponen Terkait

| Komponen / File | Masalah Saat Ini | Solusi Baru Sesuai Standar |
|---|---|---|
| [`CameraController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/CameraController.cs) | `ReadLookInput()` memblokir input jika `!bpc.IsInputActive` | Izinkan pembacaan look input dari kontroler pemain jika sedang berkendara (`IsMounted`) |
| [`DynamicSplitScreen.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs) | `sharedCamera` memiliki offset kaku statis tanpa orbit | Tambahkan dukungan orbit 360° pada `sharedCamera` saat menunggangi Babi |
| [`PigMountController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigMountController.cs) | Mematikan `bpc` total dan memakai `OnGUI()` banner lawas | Pasang vehicle chase camera orbit dan modernisasi banner UI ke TMP pill badge |
| [`PigInteractionPrompt.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs) | Teks 3D statis `"TEKAN [X] / [E] UNTUK NAIK BABI"` | Ganti ke [`InteractableUI`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs) adaptif device (`[X]` vs `[E]`) dengan rounded pill billboard |
| [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs) | Poly duduk di kursi ketapel dengan kamera terkunci; badge manual | Bebaskan orbit kamera 360° untuk driver dan modernisasi prompt mount/controls ke pill badge |
| [`CatapultBoulder.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultBoulder.cs) | Fallback teks TMPro lokal terpisah | Terintegrasi 100% dengan `InteractableUI` (`ActionPromptType.TelekinesisGrab`) |

---
Dokumen ini tersimpan di: [`PROMPT_PIG_CATAPULT_CAMERA_AND_UI.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/PROMPT_PIG_CATAPULT_CAMERA_AND_UI.md).
