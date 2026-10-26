# TASK: Layar Pilih Perangkat (Keyboard / Controller) Saat Play di Chapter 1–5

Bertindak sebagai **Senior Unity Gameplay & UI Systems Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System + legacy fallback).

---

## 1. Masalah Saat Ini

Saat scene `SC_Chapter1` s.d. `SC_Chapter5` di-**Play langsung di Editor** (tanpa lewat Lobby), game langsung jalan dan `CoopInputManager` memakai **fallback otomatis** (Poly = WASD/Gamepad 1, Olly = Panah/Gamepad 2).
Pemain **tidak pernah ditanya** mau pakai Keyboard atau Controller.

**Yang diinginkan:** setiap kali chapter dimulai, tampil dulu **layar pilih perangkat** (overlay) dengan alur yang **sama persis seperti sistem Lobby baru**. Gameplay baru jalan setelah P1 & P2 memilih perangkat dan menekan Start.

---

## 2. Sistem Baru yang WAJIB Dipakai Ulang (JANGAN buat sistem input baru)

Semua ada di namespace `PolyAndOlly.Lobby`, folder `Assets/Assets/Scripts/Lobby/`:

| File | Peran |
|---|---|
| `PlayerInputSource.cs` | `InputSourceType` (`KeyboardProfile1`, `KeyboardProfile2`, `GamepadDevice`), `JoinedPlayerInfo`, dan `PlayerActionMapping` (`IsJoinPressed`, `IsLeavePressed`, `IsStartOrContinuePressed`, Move/Jump/Slam/Telekinesis, dll). |
| `DeviceScanner.cs` | Deteksi gamepad connect/disconnect (`OnDeviceStatusChanged`). |
| `LocalPlayerJoinManager.cs` | Logika 2 slot join, anti-duplikasi device, leave, start. Saat ini **selalu load scene** `nextSceneName` setelah start. |
| `LobbyUIController.cs` | Tampilan kartu slot P1/P2 di lobby. |
| `LobbySessionData.cs` | Penyimpan statis `Player1`, `Player2`, `HasSession`, `SetSession()`, `Clear()`. |

Target gameplay yang sudah terhubung:
- `Assets/Assets/Scripts/Core/CoopInputManager.cs` → `ApplyCharacterInputAssignment()` sudah membaca `LobbySessionData.HasSession` dan memanggil `SetInputProfile()` ke Poly & Olly.
- `BasePlayerController.SetInputActive(bool)`, `PlayerSlam`, `OllyTelekinesis` sudah membaca `PlayerActionMapping` lewat explicit profile.
- `GameData.SelectedPlayerType` menentukan slot mana yang jadi Poly.
- `CoopInputManager` berada di dalam prefab `CoopSplitScreen_System.prefab` (child `GameManager`).

---

## 3. Spesifikasi Fitur

### A. Komponen Baru: `ChapterDeviceSelectOverlay.cs`
Lokasi: `Assets/Assets/Scripts/Lobby/ChapterDeviceSelectOverlay.cs` (namespace `PolyAndOlly.Lobby`).

Field Inspector:
- `enum ShowMode { OnlyWhenNoSession, Always }` → default **`OnlyWhenNoSession`** (kalau datang dari Lobby, langsung main; kalau Play langsung di chapter, overlay muncul). Opsi `Always` untuk memaksa overlay tiap chapter dibuka.
- `bool pauseTimeScale = true` → set `Time.timeScale = 0` selama overlay tampil (semua polling input harus pakai `unscaledTime`).
- Referensi opsional: `LocalPlayerJoinManager`, `DeviceScanner`, `CoopInputManager` (auto-find jika kosong).

Alur runtime:
1. `Awake()` (sebelum `CoopInputManager.Start()`): tentukan apakah overlay perlu tampil.
2. Jika tampil:
   - Nonaktifkan input karakter: `polyController.SetInputActive(false)`, `ollyController.SetInputActive(false)`.
   - Cegah `CoopInputManager` menerapkan fallback duluan (lihat Bagian B).
   - Tampilkan UI overlay dan aktifkan `LocalPlayerJoinManager` dalam **mode in-scene** (tanpa load scene).
3. Pemain join seperti di Lobby:
   - **Keyboard Profile 1 (WASD)** → tekan `Space`/`E` untuk join.
   - **Keyboard Profile 2 (Panah)** → tekan `Enter`/`Numpad Enter` untuk join.
   - **Gamepad** → tekan `A / Cross` atau `Start` untuk join.
   - Leave/batal sesuai `PlayerActionMapping.IsLeavePressed` (`Esc`, `Backspace`, `B / Circle`).
4. Setelah 2 slot terisi → tampil "Tekan START untuk mulai" → `IsStartOrContinuePressed` dari salah satu pemain yang sudah join.
5. Saat start:
   - `LobbySessionData.SetSession(slot1, slot2)`.
   - Kembalikan `Time.timeScale = 1`.
   - Panggil `coopInputManager.ApplyCharacterInputAssignment()`.
   - Aktifkan lagi input karakter, sembunyikan/destroy overlay.
6. **Shortcut testing (Editor only):** tombol `F1` = skip overlay & pakai fallback lama (P1 WASD, P2 Panah) supaya testing cepat tetap bisa.

### B. Modifikasi Minimal `LocalPlayerJoinManager.cs`
- Tambah field `[SerializeField] bool loadSceneOnStart = true;`
- Tambah event yang sudah ada `OnLobbyStarting` tetap dipakai.
- Jika `loadSceneOnStart == false`: saat start → simpan `LobbySessionData.SetSession(...)` lalu **jangan** `SceneManager.LoadScene`, cukup invoke event.
- Lobby scene asli (`LocalLobbyPrototype.unity`) tetap `loadSceneOnStart = true` → **perilaku lama tidak berubah**.

### C. Modifikasi Minimal `CoopInputManager.cs`
- Tambah flag publik `public bool DeferInitialAssignment { get; set; }`.
- Di `Start()`: jika `DeferInitialAssignment == true` → jangan panggil `ApplyCharacterInputAssignment()` (overlay yang akan memanggilnya nanti).
- Fallback lama tetap ada untuk mode `F1` / overlay dimatikan.

### D. UI Overlay (Prefab baru)
Buat prefab `Assets/Assets/Prefabs/UI/ChapterDeviceSelectOverlay.prefab`:
- Canvas `Screen Space - Overlay`, `sortingOrder` tinggi (di atas split-screen UI), latar gelap semi-transparan.
- Judul: nama chapter (ambil dari `SceneManager.GetActiveScene().name`) + "Pilih Perangkat".
- 2 kartu slot (P1 kiri, P2 kanan): status `Menunggu...` / ikon Keyboard atau Gamepad + `GetProfileDisplayName()` + karakter (Poly/Olly sesuai `GameData.SelectedPlayerType`).
- Panel petunjuk tombol join untuk WASD, Panah, dan Gamepad.
- Boleh reuse `LobbyUIController.cs` jika cocok; jika tidak, buat `ChapterDeviceSelectUI.cs` yang subscribe ke `OnPlayerJoined`, `OnPlayerLeft`, `OnLobbyStateChanged`.
- Animasi sederhana pakai `unscaledDeltaTime` (karena `timeScale = 0`).

### E. Pemasangan ke Scene
- Pasang prefab overlay ke **semua** `SC_Chapter1` s.d. `SC_Chapter5`.
  Cara paling aman: tambahkan sebagai child di `CoopSplitScreen_System.prefab` (semua chapter otomatis dapat), **atau** buat Editor script `Tools > PolyAndOlly > Install Device Select Overlay` yang menambahkan instance ke 5 scene.
- **Cek `SC_Chapter5.unity`:** pastikan sudah ada instance `Poly_Player`, `Olly_Player`, dan `CoopSplitScreen_System` (spawn di `SpawnPoint_A1` / `SpawnPoint_B1` di bawah `Checkpoint_0_LunarArrival`). Kalau belum ada, tambahkan dulu, dan nonaktifkan `Main Camera` lama agar tidak bentrok dengan kamera split-screen.

---

## 4. Batasan (Non-Destructive)
- **Jangan** mengubah logika puzzle, socket, checkpoint, transisi chapter.
- **Jangan** pairing Keyboard ke 2 `PlayerInput` sekaligus (hindari `InvalidOperationException: Device Keyboard already paired`).
- **Jangan** duplikasi mapping tombol — semua lewat `PlayerActionMapping`.
- Tidak ada `NullReferenceException` jika overlay/prefab tidak ada di scene (game tetap jalan dengan fallback).

---

## 5. Verifikasi
1. `dotnet build Assembly-CSharp.csproj` dan `Assembly-CSharp-Editor.csproj` → **0 Error**.
2. Play langsung `SC_Chapter1`..`SC_Chapter5`: overlay muncul, karakter diam, waktu berhenti.
3. Skenario join yang harus lolos:
   - 1 keyboard: P1 WASD + P2 Panah → keduanya bergerak tanpa crosstalk.
   - 1 gamepad + keyboard → gamepad jadi P1/P2 sesuai urutan join.
   - 2 gamepad → masing-masing ke pemiliknya.
   - Cabut gamepad saat overlay → slot kosong lagi, tidak error.
4. Lewat `LocalLobbyPrototype → CharacterSelectScene → SC_Chapter1` dengan `ShowMode = OnlyWhenNoSession` → overlay **tidak** muncul, langsung main.
5. `Logs/Editor.log` bersih dari error input / NullReference.

## 6. Definition of Done
Setiap chapter 1–5 yang di-Play langsung selalu menampilkan layar pilih perangkat (Keyboard/Controller) memakai sistem Lobby baru, dan setelah Start kedua karakter langsung bisa dikontrol sesuai perangkat yang dipilih.
