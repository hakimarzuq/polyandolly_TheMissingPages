# PROMPT TEKNIS: Perbaikan Bug Poly Tidak Bisa Naik Catapult (Chapter 2)

> **Lokasi File:** `Prompts/PROMPT_FIX_POLY_MOUNT_CATAPULT.md`  
> **Status:** Analisis Selesai & Dokumen Siap Dijalankan  
> **Catatan Penting:** Sesuai instruksi, dokumen ini HANYA berisi analisis mendalam dan prompt teknis lengkap (**JANGAN DIKERJAKAN LANGSUNG**).

---

## 1. Analisis Akar Masalah (Root Cause Analysis)

Berdasarkan audit teknis mendalam terhadap [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs) dan scene [`SC_Chapter2.unity`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scenes/SC_Chapter2.unity), ditemukan **5 penyebab utama** mengapa karakter Poly tidak bisa menaiki Catapult:

---

### A. Masalah Terbesar: Collider Fisik Menghalangi Poly Masuk ke `mountRadius` (Geometric Blockade)

1. **Posisi Kursi Kemudi vs Dimensi Fisik Catapult**:
   - Objek `Catapult_Vehicle` berada pada posisi dunia `Z = 145`.
   - Objek kursi kemudi `Driver_Seat` adalah anak dari `Driver_Station` dengan offset lokal `(0, 0.75, 0.65)`, sehingga berada pada posisi dunia **`Z = 145.65`**.
   - Objek `Chassis` memiliki `BoxCollider` solid dengan ukuran lokal `Scale.z = 3.2` dan posisi tengah `Z = 0`. Ujung belakang sasis memanjang ke belakang hingga **`Z = 143.4`**.
   - Karakter Poly memiliki `CharacterController` dengan radius tabrakan fisik `~0.5 meter`.
2. **Kalkulasi Jarak yang Mustahil Terpenuhi**:
   - Di [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs#L306-L315):
     ```csharp
     Vector3 seatPos = driverSeat != null ? driverSeat.position : transform.position;
     Vector3 seatFlat = new Vector3(seatPos.x, 0f, seatPos.z);
     Vector3 polyFlat = new Vector3(poly.transform.position.x, 0f, poly.transform.position.z);
     float horizDist = Vector3.Distance(seatFlat, polyFlat);
     if (horizDist <= mountRadius && vertDist <= 3.0f)
     ```
   - Pemain secara alami mendekati ketapel dari **arah belakang** (dari arah kebun/tumpukan amunisi batu, arah -Z).
   - Saat Poly berjalan mendekat dari belakang, Poly **tertahan oleh collider solid sasis** pada `Z = 143.4 - 0.5 = 142.9`.
   - Jarak horizontal dari Poly (`Z = 142.9`) ke `Driver_Seat` (`Z = 145.65`) adalah:
     $$\text{Jarak} = 145.65 - 142.9 = \mathbf{2.75\text{ meter}}$$
   - **Namun nilai `mountRadius` di Inspector scene disetel ke `2.6 meter`** (default di script `2.5 meter`).
   - Karena $2.75\text{ m} > 2.6\text{ m}$, kondisi `horizDist <= mountRadius` bernilai **FALSE**!
   - **Poly secara fisik tidak akan pernah bisa mencapai jarak $\le 2.6\text{ m}$ dari kursi kemudi dari arah belakang karena terhalang oleh badan ketapel itu sendiri!**

---

### B. Masalah Input: Polling Tombol Mengabaikan Co-op Input Mapping

Di [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs#L319-L346):
```csharp
bool mountPressed = false;
var kb = UnityEngine.InputSystem.Keyboard.current;
if (kb != null)
{
    if (kb.eKey.wasPressedThisFrame) mountPressed = true;
}

if (UnityEngine.InputSystem.Gamepad.all.Count > 0 && UnityEngine.InputSystem.Gamepad.all[0] != null)
{
    var pad = UnityEngine.InputSystem.Gamepad.all[0];
    if (pad.buttonWest.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame)
    {
        mountPressed = true;
    }
}
```

1. **Hardcoded `Gamepad.all[0]`**:
   - Jika pemain bermain co-op dengan 2 gamepad, dan Poly terhubung sebagai Controller 2 (`Gamepad.all[1]`), maka tombol `[X]` atau `[A]` pada gamepad Poly **tidak akan pernah merespons**, karena script hanya membaca gamepad index 0!
2. **Mengabaikan Sistem Pemetaan Resmi (`PlayerActionMapping`)**:
   - Codebase game sudah memiliki arsitektur terpusat `PlayerActionMapping.IsInteractPressed(source, pad)` dan `poly.GetEffectiveGamepad()`. Namun `CatapultController` mengabaikan sistem ini dan membuat polling manual yang rapuh.
3. **Mengabaikan Keyboard Profile 2**:
   - Jika Poly dimainkan pada Keyboard Profile 2 (tombol panah), tombol interaksi yang benar adalah `[F]`, bukan `[E]`. Polling di atas hanya memeriksa `kb.eKey`.
4. **Tombol `[X]` Keyboard Tidak Didukung**:
   - Prompt UI menampilkan `[X] / [E]`, tetapi di keyboard hanya `[E]` yang dicek untuk mount, sedangkan `[X]` diabaikan.

---

### C. Ketiadaan Trigger Volume / Proximity Area

- Pada balapan babi ([`PigInteractionPrompt.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs)), interaksi mendeteksi pemain via Trigger Collider (`isTrigger = true`) dengan radius area yang luas (`3.5m - 4.5m`).
- Pada `CatapultController`, fungsi `OnTriggerEnter` dibiarkan kosong melompong (baris 870-872). Script hanya mengandalkan perhitungan jarak matematis titik ke titik (`Vector3.Distance`) ke satu titik kecil di depan (`driverSeat`), yang sangat rentan gagal jika pemain berdiri di tangga platform atau samping ketapel.

---

### D. Solo Mode (1 Player) Terkunci Total

Di baris 634-648:
```csharp
private BasePlayerController FindPlayerPoly()
{
    var poly = Object.FindFirstObjectByType<PolyController>();
    if (poly != null) return poly;
    ...
    return null;
}
```
- Jika pemain bermain dalam mode Solo dan memilih karakter **Olly** (atau jika Poly sedang respawn/non-aktif), fungsi mengembalikan `null`.
- Baris 304 langsung memutus eksekusi: `if (poly == null) return;`.
- Akibatnya, pemain solo tidak akan pernah bisa menaiki ketapel sama sekali.

---

## 2. PROMPT TEKNIS PERBAIKAN (SIAP DIJALANKAN NANTI)

```markdown
# TASK: Perbaikan Total Bug Poly Tidak Bisa Naik Catapult di Chapter 2

Bertindaklah sebagai **Senior Unity Gameplay Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

Selesaikan masalah Poly yang tidak bisa menaiki Catapult dengan memperbaiki kalkulasi jarak deteksi, memperbesar radius mount agar tidak terhalang collider sasis, mengintegrasikan sistem input dengan `PlayerActionMapping`, dan menambahkan dukungan mode Solo.

---

### TAHAP 1: Perbaikan Deteksi Jarak & Radius Mount di `CatapultController.cs`

Buka file: [`Assets/Scripts/Chapter2/Catapult/CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs)

1. **Ubah `mountRadius` Default & Hitung Jarak Terhadap Pusat Kendaraan**:
   - Di deklarasi variabel:
     ```csharp
     [Tooltip("Jarak deteksi pemain untuk naik ke kursi kemudi ketapel.")]
     [SerializeField] private float mountRadius = 4.5f; // Naikkan dari 2.5f / 2.6f ke 4.5f
     ```
   - Di dalam method `HandleMountingInteraction()`:
     - Hitung jarak pemain tidak hanya ke titik `driverSeat` di depan, melainkan ambil jarak terdekat antara `driverSeat.position` ATAU `transform.position` (titik tengah ketapel):
       ```csharp
       Vector3 seatPos = driverSeat != null ? driverSeat.position : transform.position;
       Vector3 vehiclePos = transform.position;
       
       Vector3 polyFlat = new Vector3(poly.transform.position.x, 0f, poly.transform.position.z);
       Vector3 seatFlat = new Vector3(seatPos.x, 0f, seatPos.z);
       Vector3 vehicleFlat = new Vector3(vehiclePos.x, 0f, vehiclePos.z);
       
       float distToSeat = Vector3.Distance(seatFlat, polyFlat);
       float distToVehicle = Vector3.Distance(vehicleFlat, polyFlat);
       float horizDist = Mathf.Min(distToSeat, distToVehicle);
       
       float vertDist = Mathf.Abs(transform.position.y - poly.transform.position.y);
       ```
     - Dengan logika ini, Poly yang berdiri di belakang sasis (jarak ~2.75m dari seat) akan memiliki `horizDist <= mountRadius` (4.5m) sehingga **dijamin 100% masuk dalam radius mount**.

2. **Dukungan Karakter Fleksibel (Poly / Active Player)**:
   - Jika dalam mode Co-op normal, prioritaskan Poly:
     ```csharp
     BasePlayerController candidate = FindPlayerPoly();
     // Fallback: Jika Poly tidak ada (misal Solo Mode Olly), gunakan karakter aktif yang ada di dekat ketapel
     if (candidate == null)
     {
         var allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
         foreach (var p in allPlayers)
         {
             if (p != null && Vector3.Distance(transform.position, p.transform.position) <= mountRadius)
             {
                 candidate = p;
                 break;
             }
         }
     }
     if (candidate == null) return;
     ```

---

### TAHAP 2: Perbaikan Pembacaan Input Interaksi Menggunakan `PlayerActionMapping`

Perbarui blok pengecekan tombol interaksi di dalam `HandleMountingInteraction()`:

1. **Gunakan Input Source & Gamepad Asli dari Karakter**:
   ```csharp
   bool mountPressed = false;

   // 1. Cek via sistem terpusat PlayerActionMapping
   InputSourceType src = candidate.GetEffectiveInputSource();
   Gamepad assignedPad = candidate.GetEffectiveGamepad();
   if (PlayerActionMapping.IsInteractPressed(src, assignedPad))
   {
       mountPressed = true;
   }

   // 2. Fallback komprehensif New Input System & Legacy Input
   if (!mountPressed)
   {
       var kb = UnityEngine.InputSystem.Keyboard.current;
       if (kb != null)
       {
           if (kb.eKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
           {
               mountPressed = true;
           }
       }

       // Cek seluruh gamepad yang terhubung jika gamepad spesifik tidak terdaftar
       for (int i = 0; i < UnityEngine.InputSystem.Gamepad.all.Count; i++)
       {
           var pad = UnityEngine.InputSystem.Gamepad.all[i];
           if (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
           {
               mountPressed = true;
               break;
           }
       }

       try
       {
           if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.F))
           {
               mountPressed = true;
           }
       }
       catch { }
   }
   ```
2. **Eksekusi Mount**:
   ```csharp
   if (mountPressed && Time.time >= _mountCooldownUntil)
   {
       MountDriver(candidate);
   }
   ```

---

### TAHAP 3: Sinkronisasi Radius pada `InteractableUI` Badge

Di dalam `SetupDriverPromptBadge()`:
- Pastikan komponen [`InteractableUI`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs) yang dipasang pada Catapult juga memiliki `maxDistance = 4.5f` (sesuai dengan `mountRadius` baru):
  ```csharp
  GameObject seatObj = driverSeat != null ? driverSeat.gameObject : gameObject;
  _driverMountInteractUI = InteractableUI.EnsureAttached(seatObj, ActionPromptType.Interact, "Naik Kemudi", mountRadius);
  if (_driverMountInteractUI != null)
  {
      _driverMountInteractUI.TargetPlayer = PromptTargetPlayer.Anyone; // Mendukung Poly maupun Solo
  }
  ```

---

### TAHAP 4: Validasi & Kriteria Keberhasilan (Definition of Done)

1. **Uji Kompilasi**:
   - Pastikan solusi terkompilasi bersih tanpa error (`dotnet build`).
2. **Uji Posisi Belakang Ketapel**:
   - Gerakkan Poly mendekati ketapel dari arah belakang (jalan masuk arena bos).
   - Pastikan badge mengambang `[E] / [X]  Naik Kemudi` muncul dengan jelas di atas ketapel.
   - Tekan tombol `[E]` pada keyboard atau `[X]` pada Gamepad -> Poly **seketika naik ke kursi kemudi ketapel**.
3. **Uji Posisi Samping Ketapel**:
   - Dekati ketapel dari sisi roda kiri atau kanan.
   - Tekan tombol interaksi -> Poly berhasil naik.
4. **Uji Co-op Gamepad 2**:
   - Colok 2 controller, pastikan Poly yang dikendalikan oleh Controller 2 dapat menekan `[X]` dan langsung naik ke kemudi.
```

---

## 3. Struktur Pengarsipan Folder Prompts

Seluruh file prompt di repository ini kini tersimpan rapi di dalam satu direktori terpusat:
📁 **[`f:\unity_ta\polyandolly_TheMissingPages\polyandolly_TheMissingPages\Prompts\`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/)**

Daftar file di dalam folder tersebut:
1. [`Prompts/PROMPT_FIX_POLY_MOUNT_CATAPULT.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_FIX_POLY_MOUNT_CATAPULT.md) *(Dokumen ini)*
2. [`Prompts/PROMPT_PIG_CATAPULT_CAMERA_AND_UI.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_PIG_CATAPULT_CAMERA_AND_UI.md)
3. [`Prompts/PROMPT_PERBAIKAN_KONTROL_TELEKINESIS_GAMEPAD.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_PERBAIKAN_KONTROL_TELEKINESIS_GAMEPAD.md)
4. [`Prompts/PROMPT_INSPEKTOR_GEOMETRI_ONCE_DAN_CLOSE_BUTTON.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_INSPEKTOR_GEOMETRI_ONCE_DAN_CLOSE_BUTTON.md)
5. [`Prompts/PROMPT_CHAPTER1_GEOMETRI_DAN_SLAM_BUTTON.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_CHAPTER1_GEOMETRI_DAN_SLAM_BUTTON.md)
6. [`Prompts/PROMPT_DYNAMIC_INTERACTION_UI_PROMPT.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_DYNAMIC_INTERACTION_UI_PROMPT.md)
7. [`Prompts/PROMPT_CAMERA_MOUSE_COOP.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_CAMERA_MOUSE_COOP.md)
8. [`Prompts/PROMPT_CHAPTER_DEVICE_SELECT_OVERLAY.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_CHAPTER_DEVICE_SELECT_OVERLAY.md)
9. [`Prompts/PROMPT_FIX_DEVICE_SELECT_OVERLAY.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_FIX_DEVICE_SELECT_OVERLAY.md)
10. [`Prompts/PROMPT_INTEGRASI_KONTROL_CHAPTER.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_INTEGRASI_KONTROL_CHAPTER.md)
