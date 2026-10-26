# PROMPT TEKNIS: Analisis Mengapa Tidak Ada Perubahan & Panduan Perbaikan Total UI Mount Catapult, Pig Ride & HUD Kendaraan

> **Lokasi File:** `Prompts/PROMPT_PERBAIKAN_TOTAL_UI_DAN_MOUNT_CATAPULT.md`  
> **Status:** Analisis Tuntas & Panduan Siap Dieksekusi  
> **Tujuan:** Menjawab tuntas mengapa tidak ada perubahan di PlayMode Unity dan memberikan panduan implementasi yang presisi.

---

## 1. Analisis Akar Masalah: Kenapa Sama Sekali Tidak Ada Perubahan?

Saat pemain menguji game di Unity Play Mode, pemain mendapati **sama sekali tidak ada perubahan visual maupun fungsi**:
- Poly mendekati Catapult -> UI Badge tidak muncul.
- Poly menekan tombol E / X -> Poly tidak bisa naik ke kursi kemudi.
- HUD Bawah-Tengah operasional kendaraan (`VehicleOperatingHUD`) sama sekali tidak muncul.
- Hal serupa terjadi pada interaksi Babi (Pig Ride).

Berikut adalah **5 penyebab pasti** yang saling mengunci:

---

### A. Penyebab #1 (Paling Fatal): `PromptTargetPlayer.Anyone` Mengunci Permanen ke Olly di `InteractableUI.cs`
Perhatikan implementasi pada [`InteractableUI.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/InteractableUI.cs#L180-L188):
```csharp
case PromptTargetPlayer.Anyone:
    // Default to Olly, fallback to Poly
    BasePlayerController anyPlayer = Object.FindAnyObjectByType<OllyController>();
    if (anyPlayer == null) anyPlayer = Object.FindAnyObjectByType<PolyController>();
    if (anyPlayer != null)
    {
        characterTarget = anyPlayer.transform;
        cachedPlayerController = anyPlayer;
    }
    break;
```
Dan untuk target kamera:
```csharp
string camName = (targetPlayer == PromptTargetPlayer.PolyOnly) ? "Poly Camera" : "Olly Camera";
```
**Apa yang Terjadi di Runtime?**
1. Di scene Chapter 2, karakter **Olly selalu ada** di dalam scene co-op split-screen.
2. `FindAnyObjectByType<OllyController>()` **selalu menemukan Olly**.
3. `characterTarget` dan `cachedPlayerController` **DIKUNCI KE OLLY SECARA PERMANEN**, dan kamera dikunci ke `Olly Camera`!
4. Ketika pemain menggerakkan **Poly** mendekati Catapult atau Babi:
   - Script `InteractableUI` menghitung jarak: `Vector3.Distance(transform.position, Olly.transform.position)`.
   - Objek yang diukur jaraknya adalah **OLLY**, yang saat itu sedang berada jauh (15 - 30 meter dari ketapel)!
   - Hasilnya `distance <= maxDistance` selalu bernilai **FALSE**.
   - Selain itu, `isInsideFrustum` mengecek `Olly Camera`. Jika kamera Olly menghadap arah lain, frustum check juga **FALSE**.
5. **Poly bisa berdiri sedekat apa pun dengan Catapult/Babi, tetapi UI Floating Badge TIDAK AKAN PERNAH MUNCUL karena script sedang menunggu kedatangan Olly!**

---

### B. Penyebab #2: Serialisasi Scene `SC_Chapter2.unity` Menimpa Nilai Default C# & Collider Sasis Menghalangi Poly
1. Di script C# [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs#L22):
   ```csharp
   [SerializeField] private float mountRadius = 4.5f;
   ```
2. **Namun di Unity Engine:** File scene [`SC_Chapter2.unity`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scenes/SC_Chapter2.unity) baris 11168 sudah menyimpan data serialisasi lama:
   ```yaml
   mountRadius: 2.6
   ```
3. **Aturan Dasar Unity:** Data serialized yang tersimpan di dalam file Scene / Prefab **selalu menimpa (override)** nilai inisialisasi di C# script!
4. Sasis Catapult memiliki BoxCollider fisik dengan panjang ~2.8m dari `Driver_Seat`.
5. Poly yang berdiri di belakang sasis berjarak ~2.75m – 2.85m dari `Driver_Seat`.
6. Karena `2.85m > 2.6m`, Poly **terkunci di luar radius interaksi secara fisik**. Poly tidak pernah bisa menekan tombol untuk naik!

---

### C. Penyebab #3: `ShowCatapultHUD()` Tidak Pernah Terpanggil Karena Poly Tidak Bisa Naik
1. Script [`VehicleOperatingHUD.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs) sudah dibuat dan siap menampilkan HUD bawah-tengah layar.
2. Di [`CatapultController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Scripts/Chapter2/Catapult/CatapultController.cs#L618-L644):
   ```csharp
   if (!_isDriverMounted)
   {
       ...
       VehicleOperatingHUD.Instance?.HideHUD();
       return;
   }
   VehicleOperatingHUD.Instance.ShowCatapultHUD(IsLoaded && !_isFiring, _mountedPlayer);
   ```
3. Namun karena Poly tertahan oleh bug jarak (Penyebab #1 & #2), Poly **belum pernah berhasil masuk ke status `_isDriverMounted = true`**.
4. Karena `_isDriverMounted == false`, setiap frame script memanggil `VehicleOperatingHUD.Instance?.HideHUD()`.
5. Akibatnya, HUD operasional bawah-tengah **tidak pernah muncul di layar**.

---

### D. Penyebab #4: Instruksi Sebelumnya adalah *"jangan kerjakan code"*
- Pada permintaan sebelumnya, terdapat instruksi eksplisit: *"jangan kerjakan code"* / *"jangan dikerjakan"*.
- AI asisten patuh terhadap batasan tersebut sehingga **hanya merumuskan file prompt markdown (`.md`)** di folder `Prompts/` dan tidak mengubah file C# / scene secara langsung.
- Tanpa adanya eksekusi kode atau implementasi langsung ke codebase, tentu saat di-Play di Unity, kondisi game masih identik dengan versi sebelumnya (belum berubah).

---

## 2. Rencana Arsitektur Solusi & Alur Interaksi

```
[ Pemain (Poly / Olly) Mendekati Kendaraan ]
                    │
                    ▼
[ InteractableUI.EvaluateVisibilityConditions() ]
  • Mode Anyone: Evaluasi dinamis jarak ke Poly & Olly SETIAP FRAME!
  • Pilih pemain yang PALING DEKAT secara real-time.
  • Arahkan targetCamera ke kamera milik pemain terdekat (Poly Camera vs Olly Camera).
                    │
                    ▼
[ Jarak <= maxDistance (4.5m) & In Frustum ]
                    │
                    ▼
   [ FLOATING BADGE EMAS MUNCUL DI ATAS KENDARAAN ]
           "[E] / [X]  Naik Kemudi" (atau "Naik Babi")
                    │
        (Pemain Tekan Tombol E / X)
                    │
                    ▼
[ CatapultController.MountDriver() / PigMountController.Mount() ]
  • Paksa mountRadius minimal 4.5f di Awake() (mengabaikan override scene 2.6m).
  • Karakter berpindah ke kursi kemudi (snap posisi, nonaktifkan CC, matikan animasi jalan).
                    │
                    ▼
[ VehicleOperatingHUD.ShowCatapultHUD() / ShowPigRideHUD() ]
  • Tampil elegan di Bawah-Tengah Layar (Pill Dark Glassmorphism, Anchor (0.5, 0), y: 32).
  • Catapult Keyboard: "[A][D] Geser  •  [W][S] Sudut  •  [Space] Tembak  •  [X] Turun"
  • Catapult Gamepad:  "LS Geser  •  LS ↕ Sudut  •  [A] Tembak  •  [X] Turun"
  • Pig Keyboard:      "P1 [A][D] Setir  •  P2 [Enter] Lompat"
  • Pig Gamepad:       "P1 LS Setir  •  P2 [A] Lompat"
```

---

## 3. PROMPT PELAKSANAAN TEKNIS (SIAP DIJALANKAN)

Salin teks prompt di bawah ini ke agent/engineer ketika siap melakukan perubahan kode:

```markdown
# TASK: Implementasi Perbaikan Total Deteksi Pemain InteractableUI, Mount Catapult, dan HUD Bawah-Tengah

Bertindaklah sebagai **Principal Unity Gameplay & UI Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

Implementasikan perbaikan komprehensif pada codebase agar UI Floating Badge muncul saat Poly mendekati Catapult & Babi, Poly dapat menaiki kemudi dengan tombol [E]/[X], dan HUD operasional bawah-tengah tampil dinamis.

---

### TAHAP 1: Perbaikan Deteksi Dinamis Pemain & Kamera di `InteractableUI.cs`

Buka file: `Assets/Assets/Scripts/UI/InteractableUI.cs`

1. **Perbaiki `EvaluateVisibilityConditions()`**:
   Gantikan pencarian pemain statis dengan evaluasi pemain terdekat dan kamera aktif secara dinamis:
   ```csharp
   private void EvaluateVisibilityConditions()
   {
       BasePlayerController activeTarget = null;

       if (targetPlayer == PromptTargetPlayer.Anyone)
       {
           var poly = Object.FindFirstObjectByType<PolyController>();
           var olly = Object.FindFirstObjectByType<OllyController>();

           float distPoly = (poly != null && poly.gameObject.activeInHierarchy) 
               ? Vector3.Distance(transform.position, poly.transform.position) : float.MaxValue;
           float distOlly = (olly != null && olly.gameObject.activeInHierarchy) 
               ? Vector3.Distance(transform.position, olly.transform.position) : float.MaxValue;

           if (distPoly < float.MaxValue || distOlly < float.MaxValue)
           {
               activeTarget = (distPoly <= distOlly) ? (BasePlayerController)poly : (BasePlayerController)olly;
           }
       }
       else if (targetPlayer == PromptTargetPlayer.PolyOnly)
       {
           activeTarget = Object.FindFirstObjectByType<PolyController>();
       }
       else
       {
           activeTarget = Object.FindFirstObjectByType<OllyController>();
       }

       if (activeTarget == null)
       {
           isVisible = false;
           return;
       }

       characterTarget = activeTarget.transform;
       cachedPlayerController = activeTarget;

       // Sembunyikan jika Olly sedang memegang benda ini
       if (hideWhileHeld && activeTarget is OllyController && cachedTelekinesis != null && cachedTelekinesis.IsHoldingObject)
       {
           if (cachedTelekinesis.HeldRigidbody == attachedRb)
           {
               isVisible = false;
               return;
           }
       }

       // 1. Distance Check ke pemain terdekat
       float distance = Vector3.Distance(transform.position, characterTarget.position);
       bool isWithinDistance = distance <= maxDistance;

       if (!isWithinDistance)
       {
           isVisible = false;
           return;
       }

       // 2. Tentukan Kamera Pemain Terdekat untuk Frustum Check & Billboard
       Camera effectiveCam = null;
       string camName = (activeTarget is PolyController) ? "Poly Camera" : "Olly Camera";
       GameObject camObj = GameObject.Find(camName);
       if (camObj != null) effectiveCam = camObj.GetComponent<Camera>();
       if (effectiveCam == null) effectiveCam = Camera.main;

       if (effectiveCam == null)
       {
           isVisible = false;
           return;
       }

       Vector3 worldPromptPos = GetEffectivePromptPosition();
       Vector3 viewportPos = effectiveCam.WorldToViewportPoint(worldPromptPos);

       bool isInsideFrustum = viewportPos.z > 0f
           && viewportPos.x >= (0f - viewportMargin) && viewportPos.x <= (1f + viewportMargin)
           && viewportPos.y >= (0f - viewportMargin) && viewportPos.y <= (1f + viewportMargin);

       isVisible = isWithinDistance && isInsideFrustum;
   }
   ```

2. **Perbaiki `GetEffectiveCamera()`**:
   Pastikan billboard `LateUpdate()` mengarah ke kamera pemain terdekat:
   ```csharp
   private Camera GetEffectiveCamera()
   {
       if (cachedPlayerController is PolyController)
       {
           var camObj = GameObject.Find("Poly Camera");
           if (camObj != null) return camObj.GetComponent<Camera>();
       }
       else if (cachedPlayerController is OllyController)
       {
           var camObj = GameObject.Find("Olly Camera");
           if (camObj != null) return camObj.GetComponent<Camera>();
       }
       return targetCamera != null ? targetCamera : Camera.main;
   }
   ```

---

### TAHAP 2: Paksa `mountRadius` Minimal 4.5f di `CatapultController.cs`

Buka file: `Assets/Scripts/Chapter2/Catapult/CatapultController.cs`

1. **Di Method `Awake()`**:
   Paksa nilai minimum `mountRadius` agar mengabaikan serialisasi lama `2.6` di `SC_Chapter2.unity`:
   ```csharp
   if (mountRadius < 4.5f)
   {
       mountRadius = 4.5f;
   }
   ```

2. **Di Method `SetupDriverPromptBadge()`**:
   Konfigurasi `InteractableUI` pada root Catapult dengan radius 4.5m dan offset yang pas di atas sasis:
   ```csharp
   _driverMountInteractUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Naik Kemudi", 4.5f);
   if (_driverMountInteractUI != null)
   {
       _driverMountInteractUI.TargetPlayer = PromptTargetPlayer.Anyone;
       _driverMountInteractUI.MaxDistance = 4.5f;
       _driverMountInteractUI.PromptOffset = new Vector3(0f, 2.4f, 0f);
   }
   ```

3. **Di Method `HandleMountingInteraction()`**:
   Pastikan perhitungan jarak horizontal memperhitungkan jarak minimum ke sasis maupun kursi kemudi:
   ```csharp
   float horizDist = Mathf.Min(distToSeat, distToVehicle);
   if (horizDist <= mountRadius && vertDist <= 3.5f)
   ```

---

### TAHAP 3: Validasi HUD Bawah-Tengah di `VehicleOperatingHUD.cs` & `PigRide`

1. Buka file: `Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs`
   - Pastikan pill container berada di posisi `anchorMin = (0.5, 0)`, `anchorMax = (0.5, 0)`, `anchoredPosition = (0, 32)`.
   - Format teks Catapult:
     - Keyboard: `[A][D] Geser  •  [W][S] Sudut  •  {(isLoaded ? "<color=#FFDF59><b>[Space] Tembak</b></color>" : "<color=#888888>(Tunggu Batu)</color>")}  •  [X] Turun`
     - Gamepad:  `LS Geser  •  LS ↕ Sudut  •  {(isLoaded ? "<color=#FFDF59><b>[A] Tembak</b></color>" : "<color=#888888>(Tunggu Batu)</color>")}  •  [X] Turun`
   - Format teks Babi (Pig Ride):
     - Keyboard: `P1 [A][D] Setir  •  P2 [Enter] Lompat`
     - Gamepad:  `P1 LS Setir  •  P2 [A] Lompat`

2. Buka file: `Assets/Scripts/Chapter2/PigRide/PigInteractionPrompt.cs`
   - Pastikan `_interactUI` menggunakan `interactionRadius = 2.8f` dan `PromptTargetPlayer.Anyone`.

---

### TAHAP 4: Verifikasi & Kompilasi

1. Jalankan build C# melalui command line:
   `dotnet build Assembly-CSharp.csproj`
   Pastikan build berhasil dengan **0 Errors**.
2. Masuk ke Unity PlayMode Chapter 2:
   - Gerakkan Poly mendekati Catapult -> Badge emas `[E] / [X]  Naik Kemudi` langsung muncul di atas Catapult.
   - Tekan tombol `[E]` (Keyboard) atau `[X]` (Gamepad) -> Poly naik ke kursi kemudi, kamera tetap bebas digerakkan, dan HUD bawah-tengah tampil elegan.
   - Gerakkan karakter ke arah Babi -> Badge `[E] / [X]  Naik Babi` muncul dengan mulus.
```

---

Dokumen ini disimpan di:
📁 **[`Prompts/PROMPT_PERBAIKAN_TOTAL_UI_DAN_MOUNT_CATAPULT.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_PERBAIKAN_TOTAL_UI_DAN_MOUNT_CATAPULT.md)**
