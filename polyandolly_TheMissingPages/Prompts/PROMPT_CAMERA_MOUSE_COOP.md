# TASK: Kamera Digerakkan Mouse untuk Pemain Keyboard Saat Pemain Lain Memakai Controller

Bertindak sebagai **Senior Unity Gameplay & Camera Engineer** untuk *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System, split-screen co-op).

---

## 1. Kebutuhan

Jika **salah satu pemain sudah memakai Controller (Gamepad)** dan pemain lainnya memakai **Keyboard**, maka:
- Pemain Controller menggerakkan kameranya dengan **Right Stick** (perilaku saat ini, tetap).
- Pemain Keyboard menggerakkan kameranya sendiri dengan **Mouse** (delta mouse = yaw/pitch).
- Kamera tiap pemain **tidak boleh saling terpengaruh** (stick pemain A tidak memutar kamera pemain B, mouse tidak memutar kamera pemain Controller).

Jika **kedua pemain Keyboard** (1 keyboard dibagi dua) atau **kedua Gamepad**, perilaku kamera tidak berubah dari sekarang (lihat Bagian 3 untuk aturan mouse pada kasus 2 keyboard).

---

## 2. Kondisi Kode Saat Ini (hasil analisis)

### `Assets/Assets/Scripts/Camera/CameraController.cs`
- `ReadLookInput()` (±baris 225–292) membaca look dengan urutan:
  A. `lookActionReference` (jika di-assign),
  B. aksi `"Look"` dari `PlayerInput` milik target, dikali `mouseSensitivity` jika scheme `"Keyboard&Mouse"` atau ada mouse delta,
  C. fallback mentah **hanya jika target tidak punya `PlayerInput`**: `Gamepad.all[0]` right stick, lalu `Mouse.current.delta`.
- **Masalah:** sistem input baru memakai **explicit profile** (`BasePlayerController.SetInputProfile`, `GetEffectiveInputSource()`, `GetEffectiveGamepad()` dan `PlayerActionMapping`), dan `CoopInputManager.ConfigureCharacterInput()` sering **meng-unpair** `PlayerInput` untuk menghindari `Device Keyboard already paired`. Akibatnya:
  - Cabang B sering mengembalikan nol → kamera pemain Keyboard tidak bisa digerakkan mouse.
  - Cabang C selalu membaca `Gamepad.all[0]` → right stick gamepad 1 bisa memutar kamera **pemain yang salah** (crosstalk), dan hanya gamepad pertama.
  - `PlayerActionMapping` **belum punya** pembaca look/camera input (hanya Move, Jump, Sprint, Interact, Slam, Telekinesis XY/Z). `Right Stick` saat ini juga dipakai Telekinesis XY (`ReadTelekinesisXY`, fallback Gamepad) — perhatikan agar tidak bentrok (lihat Bagian 3.E).
- `HandleFreeLookOrbit()` memakai `currentYaw/currentPitch` dengan `Time.deltaTime`; `mouseSensitivity = 0.12`.

### `Assets/Assets/Scripts/Camera/DynamicSplitScreen.cs`
- Mengatur pose kamera Poly/Olly dalam mode split & shared (±baris 247–276 memakai `Quaternion.LookRotation`). **Wajib diaudit**: pastikan yaw/pitch hasil `CameraController` tidak ditimpa dan tetap per-kamera saat split maupun saat merge/shared.

### Alur input
`PlayerInputSource.cs` (`InputSourceType`: `KeyboardProfile1`, `KeyboardProfile2`, `GamepadDevice`) → `LobbySessionData` → `CoopInputManager.ApplyCharacterInputAssignment()` → `BasePlayerController.SetInputProfile()`.
Pemilihan perangkat juga terjadi di overlay `ChapterDeviceSelectOverlay`.

---

## 3. Perbaikan yang Diminta

### A. Tambah pembaca Look di `PlayerActionMapping` (`PlayerInputSource.cs`)
```csharp
public static Vector2 ReadLookInput(InputSourceType type, Gamepad pad = null, bool allowMouse = false)
```
- `GamepadDevice`: `pad.rightStick` (deadzone 0.15), return nilai analog (skala dipakai apa adanya, `yawSpeed`/`pitchSpeed`).
- `KeyboardProfile1` / `KeyboardProfile2`: return `Mouse.current.delta.ReadValue() * mouseSensitivityScale` **hanya jika `allowMouse == true`**; selain itu `Vector2.zero`.
- Return `Vector2.zero` jika device null. Tidak boleh `NullReferenceException`.

### B. Tentukan siapa yang berhak memakai mouse
Tambah helper statis, misal di `CoopInputManager` atau kelas baru `CameraInputRouting` (namespace `PolyAndOlly.Core`):
```csharp
public static bool CanUseMouseFor(BasePlayerController player)
```
Aturan:
1. Pemain dengan `GamepadDevice` → **tidak** memakai mouse.
2. Pemain keyboard → **boleh** memakai mouse bila **ada pemain lain yang memakai `GamepadDevice`** (kasus 1 Controller + 1 Keyboard).
3. Kasus **2 keyboard (Profile 1 + Profile 2)** tanpa gamepad: mouse hanya untuk **satu** pemain, yaitu **KeyboardProfile1 (WASD)**; Profile 2 tidak memakai mouse (kamera Profile 2 tetap tidak bergerak oleh mouse, atau opsional pakai tombol keyboard — jangan tambah fitur di luar permintaan). Jelaskan keputusan ini di komentar.
4. Kasus 2 gamepad → tidak ada yang memakai mouse.
5. Sumber kebenaran adalah `BasePlayerController.GetEffectiveInputSource()` / `GetEffectiveGamepad()` (sudah memperhitungkan session lobby **dan** fallback langsung Play di chapter). Jangan membaca `Gamepad.all[0]` secara langsung.

### C. Refactor `CameraController.ReadLookInput()`
- Prioritas baru:
  1. Jika target punya `BasePlayerController` yang `IsInputActive == false` → `Vector2.zero` (pertahankan).
  2. Ambil `src` dan `pad` dari `GetEffectiveInputSource()` / `GetEffectiveGamepad()` milik target.
  3. Panggil `PlayerActionMapping.ReadLookInput(src, pad, CanUseMouseFor(player))`; jika hasilnya bukan nol → return (kalikan `mouseSensitivity` hanya untuk delta mouse, bukan stick).
  4. Pertahankan cabang `lookActionReference` / `PlayerInput "Look"` **sebagai fallback terakhir** hanya bila player tidak punya explicit profile, agar scene lama tidak rusak.
- Hapus/ganti fallback `Gamepad.all[0]` mentah yang menyebabkan crosstalk.
- Gunakan `Time.deltaTime` seperti sekarang; saat overlay pilih perangkat aktif (`Time.timeScale = 0`) input look otomatis nol (tidak perlu penanganan khusus, tapi pastikan tidak error).

### D. Cursor Mouse
- Saat ada pemain Keyboard yang memakai mouse **dan** overlay tidak aktif **dan** game sedang berjalan: `Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;` agar mouse tidak keluar dari jendela.
- Kembalikan `Cursor.lockState = None; Cursor.visible = true` saat overlay aktif, saat pause/menu, saat kembali ke `CharacterSelectScene`, dan di `OnDisable`/`OnDestroy`.
- Tambahkan tombol keluar kunci kursor khusus Editor (misal `Esc` sudah dipakai return-to-menu di `CoopInputManager`; jangan bentrok — gunakan `Esc` yang sudah ada saja).
- Hanya terapkan lock jika memang ada pemain mouse (kasus 1 controller + keyboard atau 2 keyboard). Jika semua gamepad, jangan sentuh kursor.

### E. Hindari bentrok Right Stick dengan Telekinesis
- `PlayerActionMapping.ReadTelekinesisXY` untuk Gamepad memakai D-Pad, lalu **Right Stick** sebagai fallback. Itu bentrok dengan kamera pemain Controller.
- Perbaiki: saat Olly sedang **memegang objek** (`OllyTelekinesis.IsHoldingObject`), Right Stick dipakai telekinesis dan **kamera Olly dikunci** (look = 0) **atau** telekinesis hanya memakai D-Pad. Pilih satu, jelaskan di komentar, dan jangan ubah D-Pad / trigger Z.
- Untuk pemain Keyboard + mouse: mouse tidak dipakai telekinesis (Z memakai O/U atau scroll sesuai `ReadTelekinesisZ`). Pastikan scroll mouse tidak memutar kamera.

### F. Pembersihan & kompatibilitas
- Jangan ubah `enableFreeLook` default, `yawSpeed`, `pitchSpeed`, `minPitch`, `maxPitch`, `cameraDistance`.
- Jangan mem-pair Keyboard ke dua `PlayerInput` sekaligus; Mouse **tidak** perlu dipasangkan ke `PlayerInput`, cukup dibaca `Mouse.current` langsung.
- Audit `DynamicSplitScreen` agar kamera yang dipakai mode split dan shared tetap mengikuti yaw/pitch per-kamera dari `CameraController`.

---

## 4. Verifikasi
1. `dotnet build Assembly-CSharp.csproj` dan `Assembly-CSharp-Editor.csproj` → **0 Error**.
2. Skenario (dites di `SC_Chapter1` s.d. `SC_Chapter5`, termasuk lewat overlay pilih perangkat dan lewat Lobby):
   - **1 Controller + 1 Keyboard:** Right Stick hanya memutar kamera pemain Controller; mouse hanya memutar kamera pemain Keyboard. Tidak ada crosstalk di kedua arah.
   - **2 Controller:** masing-masing right stick memutar kamera pemiliknya saja; mouse tidak berpengaruh.
   - **2 Keyboard (tanpa gamepad):** mouse hanya memutar kamera Profile 1 (WASD); Profile 2 tidak terpengaruh mouse.
   - **Cabut/colok controller saat bermain:** routing mouse ikut berubah tanpa error (jika perlu, evaluasi ulang `CanUseMouseFor` tiap frame atau saat `InputSystem.onDeviceChange`).
3. Telekinesis Olly dengan Controller: memegang objek tidak memutar kamera secara tidak sengaja (sesuai pilihan di 3.E).
4. Kursor terkunci hanya saat ada pemain mouse & gameplay berjalan; terlepas saat overlay/menu.
5. `Logs/Editor.log` bersih dari `NullReferenceException`, tanpa `InvalidOperationException: Device already paired`.

## 5. Definition of Done
Saat satu pemain memakai Controller, pemain lain (Keyboard) dapat memutar kameranya sendiri dengan mouse, kamera masing-masing pemain independen tanpa crosstalk, tanpa merusak kontrol gerak, telekinesis, split-screen, maupun logika puzzle chapter.
