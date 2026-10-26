# TASK: Standarisasi dan Integrasi Sistem Input & Kontrol Karakter ke Seluruh Gameplay Chapter (Chapter 1 - 5)

Bertindak sebagai **Senior Unity Gameplay & Systems Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages*.

---

## 1. Konteks Arsitektur & Sumber Komponen Baru

Sistem input dan kontrol karakter co-op baru telah diuji, divalidasi, dan diimplementasikan di dalam namespace `PolyAndOlly.Lobby` pada folder `Assets/Assets/Scripts/Lobby/`:

### A. Komponen Sumber (Source System):
1. **`Assets/Assets/Scripts/Lobby/PlayerInputSource.cs`**
   - **`InputSourceType`**: Enum pembagian sumber (`KeyboardProfile1`, `KeyboardProfile2`, `GamepadDevice`).
   - **`JoinedPlayerInfo`**: Data slot pemain (`playerIndex`, `sourceType`, `deviceId`, referensi `gamepad`).
   - **`PlayerActionMapping`**: Poller input independen anti-crosstalk yang menangani input New Input System & legacy fallback untuk:
     - Gerakan: `PlayerActionMapping.ReadMoveInput(type, pad)`
     - Lompat: `PlayerActionMapping.IsJumpPressed(type, pad)` & `IsJumpReleased(...)`
     - Sprint: `PlayerActionMapping.IsSprintHeld(type, pad)`
     - Slam: `PlayerActionMapping.IsSlamPressed(type, pad)`
     - Interaksi: `PlayerActionMapping.IsInteractPressed(type, pad)`
     - Telekinesis XY & Z: `PlayerActionMapping.ReadTelekinesisXY(...)` & `ReadTelekinesisZ(...)`
2. **`Assets/Assets/Scripts/Lobby/LobbySessionData.cs`**
   - Repository statis antar-scene: `LobbySessionData.Player1` dan `LobbySessionData.Player2` (berisi profil yang dipilih di Lobby).
3. **`Assets/Assets/Scripts/Core/GameData.cs`**
   - Menyimpan pilihan karakter siapa memainkan Poly dan siapa memainkan Olly (`GameData.SelectedCharacter`).

### B. Komponen Target di Gameplay (Target Controllers):
1. **`Assets/Assets/Scripts/Core/CoopInputManager.cs`** (Komponen pada objek `GameManager` di tiap scene chapter).
2. **`Assets/Assets/Scripts/Player/BasePlayerController.cs`** (Basis controller Poly & Olly).
3. **`Assets/Assets/Scripts/Player/PolyController.cs`** (Karakter Poly: Sprint, Double Jump).
4. **`Assets/Assets/Scripts/Player/OllyController.cs`** (Karakter Olly: Telekinesis).
5. **`Assets/Assets/Scripts/Player/PlayerSlam.cs`** (Mekanik Ground Slam Poly & Olly).
6. **`Assets/Assets/Scripts/Player/OllyTelekinesis.cs`** (Mekanik angkat/dorong objek 3D Olly).

### C. Daftar Scene yang Dituju (Target Scenes):
- `Assets/Scenes/SC_Chapter1.unity` (Chapter 1: Cliff & Bridge)
- `Assets/Scenes/SC_Chapter2.unity` (Chapter 2: Farmland & Scarecrow Boss)
- `Assets/Scenes/SC_Chapter3.unity` (Chapter 3: Factory & House Assembly)
- `Assets/Scenes/SC_Chapter4.unity` (Chapter 4: UFO Interior & Geometri)
- `Assets/Scenes/SC_Chapter5.unity` (Chapter 5: Moon Surface & Giant Cannon)

---

## 2. Tujuan & Alur Integrasi (Workflow)

Sambungkan pipeline input agar gameplay di seluruh Chapter 1 s.d. 5 mengikuti alur:

```
[LocalLobbyPrototype] -> Pemain memilih Device/Profile (P1 WASD, P2 Panah / Gamepad)
   ↓
[LobbySessionData] -> Data profil & perangkat disimpan secara persisten
   ↓
[CharacterSelectScene] -> Pemain mengunci Poly / Olly
   ↓
[SC_ChapterX (1 s.d. 5)] -> CoopInputManager mendistribusikan InputSourceType
   ↓
PolyController & OllyController membaca input via PlayerActionMapping (Bebas Crosstalk)
```

Jika scene chapter di-play **langsung di Editor** (`LobbySessionData.HasSession == false`), sistem harus otomatis mengaktifkan fallback default:
- **Player 1 (Poly):** Keyboard WASD atau Gamepad 1.
- **Player 2 (Olly):** Keyboard Tombol Panah atau Gamepad 2.
Tanpa memunculkan `NullReferenceException` atau konflik device input.

---

## 3. Rencana Eksekusi Teknis

### Tahap 1: Hubungkan CoopInputManager dengan LobbySessionData
- Buka `Assets/Assets/Scripts/Core/CoopInputManager.cs`.
- Di method `ApplyCharacterInputAssignment()`:
  - Cek jika `LobbySessionData.HasSession == true`:
    - Ambil data `LobbySessionData.Player1` dan `LobbySessionData.Player2`.
    - Pasangkan `InputSourceType` dan `gamepad` ke karakter yang sesuai dengan `GameData.SelectedCharacter`.
  - Jika `HasSession == false` (misal Play langsung di scene chapter):
    - Jalankan logic fallback otomatis (P1 Poly = WASD / Gamepad 1, P2 Olly = Panah / Gamepad 2).
- Hindari pairing keyboard ganda pada New Input System `PlayerInput` yang dapat memicu `InvalidOperationException: Device Keyboard already paired`. Gunakan pembagian profile via `PlayerActionMapping`.

### Tahap 2: Sinkronisasi Controller Karakter (Poly & Olly)
- Pastikan `PolyController` dan `OllyController` menggunakan polling dari `PlayerActionMapping`:
  - Poly: Gerak, Sprint, Double Jump, dan Slam (`PlayerSlam.cs`).
  - Olly: Gerak, Jump, dan Full 3D Telekinesis (`OllyTelekinesis.cs`).
- Khusus Telekinesis Olly:
  - Profil 1 (Keyboard): `F` (Grab), `I, K, J, L` (XY), `U, O` (Z depth).
  - Profil 2 (Keyboard): `Num 0 / F` (Grab), `Num 8, 5, 4, 6` (XY), `Num 7, 9` (Z depth).
  - Gamepad: `RB / R1` (Grab), `Right Stick / D-Pad` (XY), `LT / RT` (Z depth).

### Tahap 3: Validasi Scene Chapter (SC_Chapter1 s.d. SC_Chapter5)
- Pastikan di setiap scene (`SC_Chapter1` s.d. `SC_Chapter5`):
  - Objek `GameManager` memiliki script `CoopInputManager`.
  - Prefab karakter Poly dan Olly memiliki referensi script yang utuh.
  - Kamera (`CameraController.cs` / `DynamicSplitScreen.cs`) mendeteksi kedua karakter dan tidak error.
  - Collider pemain dikonfigurasi agar tidak saling mendorong (`preventPlayerPushing = true`).

### Tahap 4: Verifikasi & Kebersihan Console
- Jalankan kompilasi: pastikan `Assembly-CSharp.csproj` dan `Assembly-CSharp-Editor.csproj` menghasilkan **0 Error**.
- Buka log `Logs/Editor.log`: pastikan tidak ada `NullReferenceException` atau error deserialization saat berganti scene.

---

## 4. Kriteria Keberhasilan (Definition of Done)
1. Membuka `LocalLobbyPrototype.unity`, memilih input P1 & P2, lanjut ke `CharacterSelectScene`, lalu masuk ke `SC_Chapter1` s.d. `SC_Chapter5`: kontrol kedua pemain langsung berfungsi sesuai pilihan tanpa bug crosstalk.
2. Membuka langsung scene `SC_Chapter1` s.d. `SC_Chapter5` di Editor dan menekan Play: kedua karakter tetap dapat digerakkan secara lokal (WASD untuk Poly, Panah untuk Olly).
3. Semua mekanik inti (Lompat, Slam, Interaksi, dan Telekinesis 3D Olly) berfungsi lancar di kelima chapter.
4. Kode bersifat **Non-Destructive**, tidak merusak layout puzzle, socket objek, dan alur transisi tiap chapter.
