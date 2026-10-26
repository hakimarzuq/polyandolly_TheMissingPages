# PROMPT REKAYASA: Sistem GUI Edukasi Bangun Ruang Sekali Tayang (One-Time Discovery) & Mekanisme Tutup via Tombol [X] / [E]

Bertindaklah sebagai **Senior Unity Gameplay & UI Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

---

## 1. Analisis Kebutuhan & Masalah

### A. Masalah GUI Muncul Berulang Kali (Spam Overlay)
1. **Kondisi Sebelumnya**:
   * Setiap kali Olly mengangkat batu geometri jembatan dengan Telekinesis (`RB` / `F`), GUI edukasi langsung terbuka.
   * Jika batu tidak sengaja terlepas atau pemain mengangkat batu beberapa kali untuk menyelaraskan ke lubang jembatan, GUI layar penuh terus-menerus muncul dan menutup.
   * Hal ini mengaburkan pandangan pemain (*screen clutter*) dan mengganggu alur gameplay puzzle.
2. **Kebutuhan Baru**:
   * GUI edukasi untuk suatu bangun ruang **HANYA BOLEH MUNCUL SATU KALI** saat jenis bangun tersebut pertama kali diangkat (sistem *One-Time Shape Discovery*).
   * Setelah pemain melihat informasi bangun ruang tersebut dan menutupnya, pengangkatan batu berikutnya untuk bentuk yang sama **tidak akan lagi memunculkan GUI**, sehingga pemain bisa fokus 100% pada navigasi dan manipulasi fisik objek.

### B. Mekanisme Penutupan GUI via Tombol Interaksi Dedicated
1. **Kebutuhan Tombol Tutup**:
   * **Gamepad**: Pemain menutup GUI dengan menekan tombol **`[X]`** (*Button West / Square*).
   * **Keyboard Profile 1 (WASD)**: Pemain menutup GUI dengan menekan tombol **`[E]`**.
   * **Keyboard Profile 2 (Panah)**: Pemain menutup GUI dengan menekan tombol **`[F]`** atau **`[Num 0]`**.
2. **Harmoni Kontrol Tanpa Mengganggu Telekinesis**:
   * Telekinesis Grab/Hold tetap menggunakan **`RB`** (Gamepad) atau **`F`** (Keyboard).
   * Tombol tutup menggunakan action `Interact` (`X` / `E`), sehingga saat pemain menekan `X` atau `E` untuk menutup GUI, objek telekinesis **tetap dipegang di udara** dan tidak jatuh.
3. **Pembaruan Footer Hint**:
   * Di bagian bawah kartu edukasi holo, tambahkan teks petunjuk yang dinamis dan mencolok:
     * Gamepad: `Tekan <b>[X]</b> untuk Menutup  |  Pasang ke Jembatan dengan <b>[RB]</b>`
     * Keyboard: `Tekan <b>[E]</b> untuk Menutup  |  Pasang ke Jembatan dengan <b>[F]</b>`

---

## 2. Arsitektur Solusi & Alur Kerja

```
[Olly Melakukan Telekinesis Grab pada Batu]
                    │
                    ▼
     Apakah Jenis Bangun Tersebut
     Sudah Pernah Diinspeksi?
       ├── YA  ──> [Abaikan / Jangan Tampilkan GUI] (Batu bergerak bebas tanpa halangan)
       │
       └── TIDAK ──> [Buka GeometricShapeInspectorUI]
                          │
                          ├─ Tampilkan Data Lengkap (Sisi, Rusuk, Titik Sudut, Sifat)
                          ├─ Tampilkan Footer: "Tekan [X] / [E] untuk Menutup"
                          ├─ Tandai Bentuk sebagai "Inspected" (Tercatat di History)
                          │
                          ▼
            [Pemain Membaca Informasi Edukasi]
                          │
                          ├─ Tekan [X] (Gamepad) atau [E] (Keyboard)
                          ▼
             [GUI Menutup secara Halus (Fade-Out)]
             (Objek Telekinesis Tetap Digenggam Aman)
```

---

## 3. Spesifikasi Teknis Implementasi

### A. Registry Penemuan Bentuk Geometri di `GeometricShapeInspectorUI.cs`
Tambahkan penyimpanan statis yang melacak bentuk mana saja yang sudah ditemukan:
```csharp
private static readonly HashSet<GeometryShapeType> _discoveredShapes = new HashSet<GeometryShapeType>();

public static bool HasDiscovered(GeometryShapeType shape) => _discoveredShapes.Contains(shape);

public static void ResetDiscoveredShapes() => _discoveredShapes.Clear();
```

Di dalam method `Show(GeometryShapeType shape, bool force = false)`:
```csharp
if (!force && _discoveredShapes.Contains(shape))
{
    // Bentuk ini sudah pernah diinspeksi pemain, abaikan agar tidak mengganggu gameplay
    return;
}

_discoveredShapes.Add(shape);
// Lanjutkan tampilkan GUI...
```

### B. Deteksi Input Tombol Tutup di `Update()`
Di dalam `GeometricShapeInspectorUI.Update()`:
```csharp
if (isVisible)
{
    OllyController olly = Object.FindAnyObjectByType<OllyController>();
    InputSourceType src = (olly != null) ? olly.GetEffectiveInputSource() : InputSourceType.KeyboardProfile2;
    Gamepad pad = (olly != null) ? olly.GetEffectiveGamepad() : null;

    // Tutup jika pemain menekan X (Gamepad) atau E (Keyboard Profile 1) / F (Keyboard Profile 2)
    if (PlayerActionMapping.IsInteractPressed(src, pad))
    {
        Hide();
    }
}
```

### C. Footer Hint Adaptif
Perbarui method `UpdateFooterHint()`:
* Baca tombol `ActionPromptType.Interact` untuk tombol tutup (`X` / `E`).
* Baca tombol `ActionPromptType.TelekinesisGrab` untuk tombol aksi jembatan (`RB` / `F`).
* Gabungkan menjadi satu baris instruksi yang ramah pengguna.

---

## 4. Kriteria Keberhasilan (Definition of Done)

1. **Muncul Hanya Satu Kali**:
   * Saat Olly mengangkat batu jembatan (misal Kubus) untuk pertama kali, GUI edukasi muncul di layar.
   * Setelah ditutup, jika batu kubus tersebut dilepas lalu diangkat lagi, GUI **TIDAK MUNCUL LAGI**.
   * Jika Olly mengangkat jenis bangun baru yang belum pernah dilihat (misal Prisma Segitiga), GUI untuk Prisma Segitiga **akan muncul sekali**, lalu tidak muncul lagi setelah ditutup.
2. **Mekanisme Tutup Berfungsi**:
   * Menekan **`X`** pada Gamepad menutup GUI secara instan & mulus.
   * Menekan **`E`** pada Keyboard menutup GUI secara instan & mulus.
   * Objek telekinesis tidak terlepas saat tombol tutup ditekan.
3. **Kompilasi**:
   * `Assembly-CSharp.csproj` berhasil di-build dengan **0 Error**.
