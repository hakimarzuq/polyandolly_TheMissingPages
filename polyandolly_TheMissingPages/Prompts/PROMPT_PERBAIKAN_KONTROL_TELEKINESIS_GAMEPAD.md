# PROMPT REKAYASA: Pemisahan Kontrol Telekinesis Olly (Murni D-Pad) & Preservasi Kontrol Kamera (Joystick Kanan) pada Gamepad

Bertindaklah sebagai **Senior Gameplay & Input Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

---

## 1. Analisis Masalah Kontrol Gamepad Saat Ini

### A. Konfirmasi Temuan (100% Terbukti di Codebase)
Ketika Olly menggunakan Gamepad, terdapat konflik ganda (*input collision*) pada **Joystick Kanan (Right Stick)**:

1. **Di [`PlayerInputSource.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Lobby/PlayerInputSource.cs) baris 600–607**:
   ```csharp
   case InputSourceType.GamepadDevice:
       if (pad == null) return Vector2.zero;
       // Telekinesis XY: D-Pad (or Right Stick)
       Vector2 dpad = pad.dpad.ReadValue();
       if (dpad.sqrMagnitude > 0.01f) return Vector2.ClampMagnitude(dpad, 1f);
       Vector2 rightStick = pad.rightStick.ReadValue();
       if (rightStick.magnitude < 0.15f) rightStick = Vector2.zero;
       return Vector2.ClampMagnitude(rightStick, 1f);
   ```
   * Jika D-Pad tidak sedang ditekan (`dpad.sqrMagnitude <= 0.01f`), sistem secara otomatis jatuh (*fallback*) ke **`pad.rightStick.ReadValue()`**.

2. **Di [`CameraController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/CameraController.cs) & [`PlayerInputSource.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Lobby/PlayerInputSource.cs) baris 682**:
   ```csharp
   case InputSourceType.GamepadDevice:
       if (pad == null) return Vector2.zero;
       Vector2 stick = pad.rightStick.ReadValue();
       return (stick.magnitude < 0.15f) ? Vector2.zero : stick;
   ```
   * Joystick Kanan **secara bersamaan** digunakan untuk memutar kamera (*Orbit/Look Pitch & Yaw*).

### B. Dampak Buruk terhadap Gameplay
* **Kamera & Objek Bergerak Bersamaan**: Saat Olly sedang menggenggam objek telekinesis dan pemain ingin menengokkan kamera menggunakan Joystick Kanan, objek telekinesis ikut terbang/bergeser tak terkendali.
* **Disorientasi Pemain**: Saat pemain berniat menggeser objek dengan Joystick Kanan, kamera ikut berputar liar mengelilingi karakter.
* **Solusi yang Dikehendaki**:
  * **Gerakan Telekinesis XY Gamepad HARUS MURNI HANYA DI D-PAD**.
  * **Joystick Kanan (Right Stick) TETAP 100% EKSKLUSIF UNTUK KONTROL KAMERA**, baik saat telekinesis aktif maupun tidak aktif.

---

## 2. Pemetaan Kontrol Gamepad Ideal untuk Olly

| Aksi | Tombol Gamepad | Fungsi |
| :--- | :--- | :--- |
| **Grab / Release / Snap** | **RB** *(Right Shoulder)* | Mengangkat objek telekinesis atau melepaskan / memasang ke socket puzzle. |
| **Geser Objek Samping (X)** | **D-Pad Kiri / Kanan** | Menggeser objek telekinesis ke kiri / kanan relatif terhadap sudut pandang kamera (*Camera Right*). |
| **Angkat / Turunkan Objek (Y)** | **D-Pad Atas / Bawah** | Menaikkan / menurunkan objek telekinesis di sumbu vertikal (*World Up*). |
| **Dorong Objek Menjauh (+Z)** | **RT** *(Right Trigger)* | Mendorong objek lebih jauh ke depan menjauhi Olly (*Camera Forward*). |
| **Tarik Objek Mendekat (-Z)** | **LT** *(Left Trigger)* | Menarik objek lebih dekat ke arah Olly. |
| **Kontrol Kamera (Look / Orbit)** | **Joystick Kanan** *(Right Stick)* | Memutar sudut pandang kamera 360° secara bebas, tanpa mengganggu posisi objek telekinesis. |
| **Gerakan Karakter Olly** | **Joystick Kiri** *(Left Stick)* | Berjalan / berlari memposisikan karakter Olly. |

---

## 3. Langkah Perbaikan Kode

### Modifikasi pada `Assets/Assets/Scripts/Lobby/PlayerInputSource.cs`
Ubah method `ReadTelekinesisXY` pada cabang `InputSourceType.GamepadDevice` dari:
```csharp
case InputSourceType.GamepadDevice:
    if (pad == null) return Vector2.zero;
    // Telekinesis XY: D-Pad (or Right Stick)
    Vector2 dpad = pad.dpad.ReadValue();
    if (dpad.sqrMagnitude > 0.01f) return Vector2.ClampMagnitude(dpad, 1f);
    Vector2 rightStick = pad.rightStick.ReadValue();
    if (rightStick.magnitude < 0.15f) rightStick = Vector2.zero;
    return Vector2.ClampMagnitude(rightStick, 1f);
```

Menjadi:
```csharp
case InputSourceType.GamepadDevice:
    if (pad == null) return Vector2.zero;
    // Telekinesis XY: MURNI HANYA D-Pad (Left/Right = Samping, Up/Down = Vertikal).
    // Joystick Kanan (Right Stick) dipreservasi 100% untuk rotasi kamera bebas (Look/Orbit).
    Vector2 dpad = pad.dpad.ReadValue();
    if (dpad.sqrMagnitude > 0.01f) return Vector2.ClampMagnitude(dpad, 1f);
    return Vector2.zero;
```

---

## 4. Kriteria Pengujian & Validasi (Definition of Done)

1. **Uji Coba Gamepad Saat Telekinesis Aktif**:
   * Olly menekan **RB** untuk mengangkat batu / balok tebing.
   * Saat memutar **Joystick Kanan**: Kamera berputar mulus 360° mengelilingi karakter, dan objek telekinesis **TETAP DIAM DI POSISINYA** (tidak bergeser sama sekali).
   * Saat menekan **D-Pad Kiri / Kanan**: Objek bergeser ke kiri dan kanan relatif terhadap kamera.
   * Saat menekan **D-Pad Atas / Bawah**: Objek naik dan turun.
   * Saat menekan **RT / LT**: Objek maju menjauh atau mundur mendekat.
2. **Kompilasi Bersih**:
   * Menjalankan build `dotnet build Assembly-CSharp.csproj` menghasilkan **0 Error**.
