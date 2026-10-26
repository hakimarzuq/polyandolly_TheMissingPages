# TASK: Sistem UI Prompt Interaksi Dinamis & Adaptif Perangkat (Keyboard / Gamepad) untuk Telekinesis & Interaksi Puzzle

Bertindak sebagai **Senior Unity Gameplay & UI/UX Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

---

## 1. Analisis Masalah UI Saat Ini

Berdasarkan audit mendalam pada codebase:

### A. UI Prompt Telekinesis Masih Statis & Tidak Terdistribusi
1. **`Assets/Assets/Scripts/UI/InteractableUI.cs`**:
   - Berisi script billboard world-space UI, namun teksnya di-hardcode ke string default `"R-Upper"` di baris 45 & `Awake()`.
   - Script ini **hanya ada di `SampleScene.unity`** (hasil tool `SetupInteractableUITool.cs` yang hanya menargetkan SampleScene).
   - Di scene **`SC_Chapter1` s.d. `SC_Chapter5`**, objek-objek `Telekinesable` (balok tebing, batu sungai, amunisi katapel, pagar, geometri UFO, bagian roket) **tidak memiliki UI prompt sama sekali**.
2. **Tidak Adaptif terhadap Perangkat**:
   - UI tidak tahu apakah Olly sedang dimainkan menggunakan **Gamepad (Xbox/PS)** atau **Keyboard (Profile 1 WASD / Profile 2 Panah)**.
   - Akibatnya pemain yang memakai keyboard tetap melihat petunjuk tombol gamepad (atau sebaliknya).

### B. Prompt Puzzle di Berbagai Chapter Masih Tersebar & Hardcoded
- `Assets/Scripts/Chapter1/BridgePatching/RampSocket.cs`: Memakai teks hardcode `[RB] SNAP` dan `OnGUI` manual.
- `Assets/Scripts/Chapter1/RiverCrossing/PressureButton.cs`: Memakai teks statis `LOMPAT [A] & SLAM [B]`.
- `Assets/Scripts/Chapter2/Farmland/FarmPlotSocketManager.cs`: Menggabungkan string hardcode `<b>[F]</b>\n[RB] Gamepad`.
- `Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs`: Hardcode `TEKAN [X] / [E] UNTUK NAIK BABI`.
- `Assets/Scripts/Chapter3/CapsuleRide/CapsulePodVehicle.cs`: Menggunakan GameObject statis terpisah.
- `Assets/Scripts/Chapter4` & `Chapter5`: Banyak mesin masih memakai `OnGUI()` lawas (`GUI.Box`, `GUI.Label`).

---

## 2. Tujuan & Desain UI Baru yang Diinginkan

1. **Sederhana & Minimalis**:
   - Saat Olly mendekati objek bertag `Telekinesable`, muncul badge mengambang (floating billboard) yang bersih dan modern di atas objek:
     - Bentuk: Pill / rounded badge elegan semi-transparan dengan aksen warna khas Olly (Cyan / Yellow).
     - Ikon/Teks: Menampilkan tombol aksi yang ringkas (misal icon tombol `RB` atau `[F]`) dengan label kecil opsional `"Telekinesis"` / `"Angkat"`.
   - Animasi smooth fade-in dan pop-up scale saat masuk radius, dan fade-out saat Olly menjauh atau objek sedang digenggam (`hideWhileHeld = true`).
2. **Otomatis Berubah Sesuai Perangkat Pemain (Dynamic Device-Aware)**:
   - Sistem membaca profil aktif karakter Olly secara real-time via `OllyController.Instance.GetEffectiveInputSource()` dan `GetEffectiveGamepad()`.
   - **Jika Olly memakai Gamepad**: Teks otomatis menampilkan **`RB`** (Right Shoulder).
   - **Jika Olly memakai Keyboard Profile 1 (WASD)**: Teks otomatis menampilkan **`F`**.
   - **Jika Olly memakai Keyboard Profile 2 (Panah)**: Teks otomatis menampilkan **`F`** atau **`Num 0`**.
   - Jika pemain berganti perangkat di tengah jalan (misal di Chapter Device Select Overlay atau hotplug), prompt langsung berganti seketika.
3. **Arsitektur Terpusat & Dapat Dipakai Ulang (Universal Prompt System)**:
   - Format glyph dinamis ini juga dapat dipakai untuk aksi Poly:
     - Interaksi / Naik Babi: `[X]` (Gamepad) vs `[E]` (Keyboard P1) vs `[F]` (Keyboard P2).
     - Ground Slam: `[B]` (Gamepad) vs `[Q]` (Keyboard P1) vs `[L]` / `[Num 1]` (Keyboard P2).
     - Lompat: `[A]` (Gamepad) vs `[Space]` (Keyboard P1) vs `[Enter]` (Keyboard P2).

---

## 3. Rencana Eksekusi Teknis

### Tahap 1: Helper Pemetaan Label Tombol Dinamis di `PlayerInputSource.cs`
Tambahkan helper statis di dalam kelas `PlayerActionMapping`:
```csharp
public enum ActionPromptType
{
    TelekinesisGrab, // Olly: RB vs F vs Num 0
    Interact,        // Interaksi umum / Socket / Mount: X vs E vs F
    GroundSlam,      // Slam: B vs Q vs L / Num 1
    Jump             // Lompat: A vs Space vs Enter
}

public static string GetActionKeyName(ActionPromptType action, InputSourceType sourceType, Gamepad pad = null)
{
    switch (sourceType)
    {
        case InputSourceType.GamepadDevice:
            switch (action)
            {
                case ActionPromptType.TelekinesisGrab: return "RB";
                case ActionPromptType.Interact: return "X";
                case ActionPromptType.GroundSlam: return "B";
                case ActionPromptType.Jump: return "A";
            }
            break;

        case InputSourceType.KeyboardProfile1:
            switch (action)
            {
                case ActionPromptType.TelekinesisGrab: return "F";
                case ActionPromptType.Interact: return "E";
                case ActionPromptType.GroundSlam: return "Q";
                case ActionPromptType.Jump: return "SPACE";
            }
            break;

        case InputSourceType.KeyboardProfile2:
            switch (action)
            {
                case ActionPromptType.TelekinesisGrab: return "Num 0"; // atau "F"
                case ActionPromptType.Interact: return "F";
                case ActionPromptType.GroundSlam: return "L";
                case ActionPromptType.Jump: return "ENTER";
            }
            break;
    }
    return "";
}
```

### Tahap 2: Modernisasi & Integrasi Dinamis pada `InteractableUI.cs`
Update `Assets/Assets/Scripts/UI/InteractableUI.cs`:
1. **Targeting Fleksibel**:
   - Tambahkan enum `PromptTargetPlayer { OllyOnly, PolyOnly, Anyone }` (default `OllyOnly` untuk objek telekinesis).
   - Tambahkan `[SerializeField] private ActionPromptType promptAction = ActionPromptType.TelekinesisGrab;`.
   - Tambahkan `[SerializeField] private string actionLabel = "Telekinesis";` (jika kosong, hanya menampilkan badge tombol).
2. **Auto-Resolution Kamera & Billboard**:
   - Pada mode split-screen, billboard diarahkan ke kamera milik pemain yang relevan (`Olly Camera` untuk Olly, `Poly Camera` untuk Poly) atau `Camera.main`.
3. **Dynamic Text Binding**:
   - Di dalam `EvaluateVisibilityConditions()` atau saat prompt menjadi terlihat:
     - Ambil `BasePlayerController` dari karakter target.
     - Ambil `InputSourceType` dan `Gamepad` via `player.GetEffectiveInputSource()` dan `player.GetEffectiveGamepad()`.
     - Update tampilan teks:
       - Mode Ringkas: `$"<b>{keyName}</b>"` (misal `<b>RB</b>` atau `<b>F</b>`).
       - Mode Lengkap (opsional): `$"<b>{keyName}</b>  {actionLabel}"` (misal `<b>RB</b>  Telekinesis`).
4. **Visual Badge Minimalis**:
   - Desain canvas badge kecil berukuran ringkas (~120x45 di canvas world-space ber-scale 0.01).
   - Background kapsul gelap dengan border halus (atau corner radius).
   - Font TMPro jelas dengan kontras tinggi (Gold / White text).

### Tahap 3: Runtime Auto-Attacher untuk Semua Objek `Telekinesable` di Chapter 1–5
Agar tidak perlu memasang komponen secara manual satu per satu pada ratusan objek di 5 scene:
1. Buat script helper atau logic di `OllyTelekinesis.cs` / `CoopInputManager`:
   - Saat scene dimuat (`Start`):
     - Cari semua objek dengan tag `Telekinesable` di scene.
     - Jika objek belum memiliki `InteractableUI`, tambahkan komponen `InteractableUI` secara runtime.
     - Buat child `FloatingInteractCanvas` secara prosedural jika belum ada (menggunakan prefab sederhana `Resources.Load<GameObject>("Prefabs/UI/FloatingInteractPrompt")`).
2. Sediakan juga Editor Tool di menu Unity:
   - `Tools > Poly & Olly > Setup Floating Interact UI on All Chapters` untuk membakar canvas prefab ke scene secara permanen bagi tim level designer.

### Tahap 4: Standardisasi Prompt Interaksi Lainnya (Optional / Phased)
- Sambungkan `PigInteractionPrompt.cs`, `RampSocket.cs`, dan `FarmPlotSocketManager.cs` agar membaca `PlayerActionMapping.GetActionKeyName` daripada memakai teks statis.

---

## 4. Kriteria Keberhasilan (Definition of Done)

1. **Olly Mendekati Objek Telekinesable**:
   - Saat Olly mendekati kubus, batu, kayu, amunisi, atau objek lain yang bertag `Telekinesable` (jarak <= 8m dan terlihat kamera):
     - Muncul prompt melayang yang rapi tepat di atas objek.
     - Saat Olly menjauh atau objek diangkat/disnap, prompt langsung menghilang dengan mulus.
2. **Deteksi Perangkat Dinamis**:
   - Jika Olly menggunakan Gamepad: Tampil `[RB]` / `RB Telekinesis`.
   - Jika Olly menggunakan Keyboard: Tampil `[F]` (Profile 1) atau `[Num 0] / [F]` (Profile 2).
   - Tidak ada lagi teks aneh seperti `"R-Upper"`.
3. **Berjalan di Seluruh Chapter (SC_Chapter1 s.d. SC_Chapter5)**:
   - Berfungsi konsisten baik diuji via `LocalLobbyPrototype` maupun di-play langsung di Editor.
4. **Performa & Clean Code**:
   - Kompilasi `Assembly-CSharp.csproj` dan `Assembly-CSharp-Editor.csproj` menghasilkan **0 Error**.
   - Tidak ada alokasi garbage berlebih per frame (string hanya diupdate saat perangkat/state berubah).
   - Tidak mengganggu physics Rigidbody objek telekinesis.
