# PROMPT TEKNIS: Analisis Mengapa UI HUD Ride Belum Muncul & Implementasi Kamera Mundur Saat Naik Catapult

> **Lokasi File:** `Prompts/PROMPT_FIX_RIDE_HUD_DAN_CATAPULT_CAMERA.md`  
> **Status:** Analisis Tuntas & Prompt Siap Dieksekusi  
> **Topik:**
> 1. Analisis & Solusi Mengapa HUD Ride Bawah-Tengah Belum Muncul
> 2. Implementasi Kamera Poly Mundur Lebih ke Belakang (Smooth Vehicle Zoom-Out) Saat Naik Catapult

---

## 1. Analisis Akar Masalah: Mengapa UI HUD Ride Masih Belum Muncul?

Setelah tombol interaksi berhasil dan karakter menaiki kendaraan (Babi / Catapult), HUD bawah-tengah (`VehicleOperatingHUD`) masih belum tampak di layar. Berikut adalah **3 akar penyebab teknisnya**:

### A. Penyebab #1 (Paling Kritis): Inisialisasi `RectTransform` pada Runtime GameObject di Unity
Perhatikan kode di [`VehicleOperatingHUD.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs#L89-L92):
```csharp
var containerGo = new GameObject("HUD_BottomPill");
containerGo.transform.SetParent(transform, false);
pillContainer = containerGo.AddComponent<RectTransform>();
```
Dan untuk teks:
```csharp
var textGo = new GameObject("HUD_Label");
textGo.transform.SetParent(pillContainer, false);
var textRt = textGo.AddComponent<RectTransform>();
hudTmp = textGo.AddComponent<TextMeshProUGUI>();
```
**Aturan Fundamental Unity UI:**
1. Di Unity Engine, setiap GameObject yang dibuat via `new GameObject("Name")` secara otomatis sudah memiliki komponen bawaan **`Transform` biasa**.
2. Komponen `Transform` dan `RectTransform` bersifat **saling eksklusif** (tidak bisa ada dua-duanya pada satu GameObject).
3. Pemanggilan `containerGo.AddComponent<RectTransform>()` pada GameObject yang sudah memiliki `Transform` biasa **ditolak oleh Unity** dan menghasilkan error/warning:  
   *`"Can't add component 'RectTransform' to HUD_BottomPill because a Transform component already exists."`*
4. Akibatnya, variabel `pillContainer` bernilai **`null`**!
5. Ketika `ShowCatapultHUD()` atau `ShowPigRideHUD()` dipanggil:
   ```csharp
   if (hudTmp == null || pillContainer == null) return;
   ```
   **Method tersebut langsung `return` di baris pertama dan tidak pernah memproses teks maupun mengaktifkan UI!**

**Solusi Standar Unity:**  
Gunakan konstruktor resmi Unity UI yang menyertakan tipe komponen sejak instansiasi:
```csharp
var containerGo = new GameObject("HUD_BottomPill", typeof(RectTransform), typeof(Image), typeof(Outline));
var textGo = new GameObject("HUD_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
```

---

### B. Penyebab #2: Stale Mock Instance dari `VehicleHUDTestRunner.cs`
Di [`VehicleHUDTestRunner.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Editor/VehicleHUDTestRunner.cs#L23-L46):
```csharp
[InitializeOnLoad]
public static class VehicleHUDTestRunner
{
    static VehicleHUDTestRunner()
    {
        EditorApplication.delayCall += () => { RunAllTests(); };
    }
```
Setiap kali Unity Editor mengompilasi kode, class ini membuat `GameObject testHudGo = new GameObject("__VehicleHUDTestRunner__")` dan menambahkan `VehicleOperatingHUD`. Namun objek test tersebut **tidak pernah dihancurkan (`DestroyImmediate`)**.  
Akibatnya, variabel singleton statis `VehicleOperatingHUD._instance` dapat mengarah ke objek mock editor yang sudah tidak valid saat berpindah ke PlayMode.

---

### C. Penyebab #3: Sorting Order & Layer UI
Canvas `ScreenSpaceOverlay` perlu dipastikan berada pada sorting order tinggi (misal `120`) agar tidak tertimpa oleh UI lain (seperti split-screen separator atau fade overlay) dan komponen `pillContainer.gameObject.SetActive(true)` terpanggil secara eksplisit.

---

## 2. Analisis & Solusi: Kamera Poly Mundur Lebih ke Belakang Saat Naik Catapult

Pemain menginginkan: **"ketika naik catapult kamera poly lebih mundur kebelakang"**.

### A. Mengapa Kamera Terasa Terlalu Dekat Saat Ini?
1. **Jarak Standar Jalan Kaki Terlalu Sempit untuk Kendaraan Besar:**  
   Di [`CameraController.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/Camera/CameraController.cs#L54), jarak default kamera adalah `cameraDistance = 6.5f` dengan ketinggian bidik `lookAtHeightOffset = 1.2f`. Jarak ini ideal untuk karakter berjalan kaki berukuran 1.6m.  
   Namun Catapult memiliki panjang sasis lebih dari **5 meter** dan tinggi lengan lebih dari **4 meter**. Ketika Poly duduk di kursi kemudi, kamera 6.5m berada tepat di belakang punggung Poly dan terhalang oleh mangkuk/lengan pelontar, sehingga pemain tidak bisa melihat orientasi ketapel, garis lintasan tembakan, maupun Boss Scarecrow di depan!
2. **Obstacle Avoidance (Anti-Clip) Menabrak Bodi Ketapel:**  
   Di `CameraController.cs` baris 217, terdapat sistem `Physics.SphereCast` anti-clip:
   ```csharp
   if (Physics.SphereCast(pivotPos, collisionRadius, rayDir, out RaycastHit hit, cameraDistance, obstacleLayers, ...))
   {
       if (hit.transform != target && !hit.transform.IsChildOf(target))
       {
           targetDist = Mathf.Clamp(hit.distance - 0.15f, minCameraDistance, cameraDistance);
       }
   }
   ```
   Karena Catapult **bukan anak (child)** dari Poly, saat kamera berada di belakang ketapel, SphereCast menabrak sasis/roda ketapel itu sendiri! Akibatnya kamera justru didorong maju mendekati Poly.

### B. Solusi Teknis:
1. **Target Jarak & Ketinggian Khusus Kendaraan (Mounted State):**
   * Saat `IsMountedVehicle == true` (Poly sedang menaiki Catapult):
     * Target jarak kamera diperluas menjadi **`12.0f`** (mundur ~5.5 meter lebih jauh).
     * Target ketinggian bidik dinaikkan menjadi **`2.5f`** (agar pemain bisa melihat jelas ke arah target boss di depan dan lintasan proyektil).
   * Saat Poly turun (Dismount):
     * Jarak kamera otomatis kembali secara halus (*smooth lerp*) ke **`6.5f`** dan ketinggian ke **`1.2f`**.
2. **Abaikan Collider Kendaraan pada Anti-Clip SphereCast:**  
   Jika target sedang menaiki kendaraan (`IsMountedVehicle == true`), abaikan benturan dengan objek Catapult/Kendaraan agar kamera bebas mundur ke jarak 12.0m tanpa terdorong maju.

---

## 3. PROMPT PELAKSANAAN TEKNIS (SIAP DIEKSEKUSI)

Salin prompt di bawah ini ke agent/engineer untuk langsung menerapkan seluruh perbaikan ke dalam codebase:

```markdown
# TASK: Perbaikan Total Inisialisasi UI HUD Ride dan Implementasi Kamera Mundur Saat Naik Catapult

Bertindaklah sebagai **Principal Unity Gameplay & UI Engineer** untuk game 3D Local Co-op *Poly & Olly: The Missing Pages* (Unity 6000.x, New Input System).

Selesaikan masalah:
1. UI HUD Operasional Bawah-Tengah (`VehicleOperatingHUD`) tidak muncul karena bug penambahan `RectTransform` pada runtime GameObject di Unity.
2. Kamera Poly saat menaiki Catapult mundur lebih jauh ke belakang secara dinamis dan halus (*smooth vehicle zoom-out*).

---

### TAHAP 1: Perbaiki Inisialisasi `VehicleOperatingHUD.cs` & Test Runner

Buka file: `Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs`

1. **Perbaiki Method `EnsureUIHierarchy()`**:
   Gantikan instansiasi manual dengan konstruktor resmi Unity UI yang menyertakan `typeof(RectTransform)`:
   ```csharp
   private void EnsureUIHierarchy()
   {
       if (hudCanvas != null && pillContainer != null && hudTmp != null) return;

       // 1. Root Canvas Overlay
       hudCanvas = GetComponent<Canvas>();
       if (hudCanvas == null) hudCanvas = gameObject.AddComponent<Canvas>();
       hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
       hudCanvas.sortingOrder = 120; // Sorting order tinggi di atas semua elemen split-screen

       var scaler = GetComponent<CanvasScaler>();
       if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
       scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
       scaler.referenceResolution = new Vector2(1920f, 1080f);
       scaler.matchWidthOrHeight = 0.5f;

       var raycaster = GetComponent<GraphicRaycaster>();
       if (raycaster == null) raycaster = gameObject.AddComponent<GraphicRaycaster>();

       // 2. Pill Container (Bottom-Center)
       if (pillContainer == null)
       {
           var existing = transform.Find("HUD_BottomPill");
           if (existing != null)
           {
               pillContainer = existing.GetComponent<RectTransform>();
           }
           else
           {
               // PENTING: Sertakan typeof(RectTransform) pada konstruktor GameObject
               var containerGo = new GameObject("HUD_BottomPill", typeof(RectTransform), typeof(Image), typeof(Outline));
               containerGo.transform.SetParent(transform, false);
               pillContainer = containerGo.GetComponent<RectTransform>();
           }
       }

       pillContainer.anchorMin = new Vector2(0.5f, 0f);
       pillContainer.anchorMax = new Vector2(0.5f, 0f);
       pillContainer.pivot = new Vector2(0.5f, 0f);
       pillContainer.anchoredPosition = new Vector2(0f, 32f);
       pillContainer.sizeDelta = new Vector2(640f, 44f);

       pillBackground = pillContainer.GetComponent<Image>();
       if (pillBackground != null)
       {
           pillBackground.color = new Color(0.047f, 0.063f, 0.090f, 0.90f);
       }

       pillOutline = pillContainer.GetComponent<Outline>();
       if (pillOutline != null)
       {
           pillOutline.effectColor = new Color(0.25f, 0.30f, 0.38f, 0.85f);
           pillOutline.effectDistance = new Vector2(1.5f, -1.5f);
       }

       // 3. Text Label inside Pill
       if (hudTmp == null)
       {
           var textTransform = pillContainer.Find("HUD_Label");
           if (textTransform != null)
           {
               hudTmp = textTransform.GetComponent<TextMeshProUGUI>();
           }
           else
           {
               // PENTING: Sertakan typeof(RectTransform) dan typeof(TextMeshProUGUI)
               var textGo = new GameObject("HUD_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
               textGo.transform.SetParent(pillContainer, false);
               var textRt = textGo.GetComponent<RectTransform>();
               textRt.anchorMin = Vector2.zero;
               textRt.anchorMax = Vector2.one;
               textRt.offsetMin = new Vector2(20f, 0f);
               textRt.offsetMax = new Vector2(-20f, 0f);

               hudTmp = textGo.GetComponent<TextMeshProUGUI>();
           }
       }

       var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
       if (fontAsset != null) hudTmp.font = fontAsset;

       hudTmp.alignment = TextAlignmentOptions.Center;
       hudTmp.fontSize = 19f;
       hudTmp.fontStyle = FontStyles.Bold;
       hudTmp.textWrappingMode = TextWrappingModes.NoWrap;
       hudTmp.color = Color.white;
       hudTmp.raycastTarget = false;

       pillContainer.gameObject.SetActive(false);
   }
   ```

2. **Perbaiki `VehicleHUDTestRunner.cs`**:
   Buka file: `Assets/Assets/Scripts/Editor/VehicleHUDTestRunner.cs`  
   Tambahkan blok `finally` di akhir method `RunAllTests()` agar objek mock test segera dihancurkan:
   ```csharp
   finally
   {
       if (testHudGo != null)
       {
           UnityEngine.Object.DestroyImmediate(testHudGo);
       }
   }
   ```

---

### TAHAP 2: Implementasi Kamera Mundur Lebih Jauh Saat Naik Catapult di `CameraController.cs`

Buka file: `Assets/Assets/Scripts/Camera/CameraController.cs`

1. **Tambahkan Konfigurasi Jarak Kendaraan**:
   ```csharp
   [Header("Vehicle Mounted Camera Zoom")]
   [Tooltip("Jarak kamera saat karakter mengendarai kendaraan (Catapult).")]
   [SerializeField] private float mountedCameraDistance = 12.0f;
   [Tooltip("Ketinggian pivot bidik saat mengendarai kendaraan.")]
   [SerializeField] private float mountedLookAtHeight = 2.5f;
   [Tooltip("Kecepatan transisi zoom in/out kamera saat naik/turun kendaraan.")]
   [SerializeField] private float vehicleZoomSpeed = 3.5f;
   ```

2. **Perbaiki Method `UpdateCameraTransforms()`**:
   Hitung jarak target dan ketinggian target secara dinamis berdasarkan status `bpc.IsMountedVehicle`:
   ```csharp
   // Deteksi apakah karakter yang diikuti sedang mengendarai kendaraan
   BasePlayerController bpc = target != null ? target.GetComponent<BasePlayerController>() : null;
   bool isMounted = bpc != null && bpc.IsMountedVehicle;

   float targetBaseDistance = isMounted ? mountedCameraDistance : cameraDistance;
   float targetLookHeight = isMounted ? mountedLookAtHeight : lookAtHeightOffset;

   // 3. Target Pivot Point (menyesuaikan ketinggian kendaraan)
   Vector3 pivotPos = target.position + (Vector3.up * targetLookHeight);

   // 4. Obstacle Avoidance (SphereCast anti-clip)
   float targetDist = targetBaseDistance;
   if (enableObstacleAvoidance)
   {
       Vector3 rayDir = orbitRotation * -Vector3.forward;
       if (Physics.SphereCast(pivotPos, collisionRadius, rayDir, out RaycastHit hit, targetBaseDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
       {
           bool isSelf = hit.transform == target || hit.transform.IsChildOf(target);
           // Abaikan benturan dengan bodi kendaraan yang sedang dinaiki
           bool isVehicle = isMounted && (hit.collider.GetComponentInParent<Chapter2.Catapult.CatapultController>() != null 
               || hit.collider.GetComponentInParent<Chapter2.PigRide.PigMountController>() != null);

           if (!isSelf && !isVehicle)
           {
               targetDist = Mathf.Clamp(hit.distance - 0.15f, minCameraDistance, targetBaseDistance);
           }
       }
   }

   // Transisi jarak kamera mulus (smooth zoom out ke 12m saat naik, zoom in ke 6.5m saat turun)
   float zoomLerpSpeed = isMounted ? vehicleZoomSpeed : 6.0f;
   currentDistance = Mathf.Lerp(currentDistance, targetDist, Time.deltaTime * zoomLerpSpeed);

   // 5. Calculate Desired Camera Position & Smoothly Follow
   Vector3 desiredPosition = pivotPos - (orbitRotation * Vector3.forward * currentDistance);
   transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * smoothSpeed);
   transform.rotation = Quaternion.Slerp(transform.rotation, orbitRotation, Time.deltaTime * rotationSmoothSpeed);
   ```

---

### TAHAP 3: Validasi Build & Pengujian PlayMode
1. Jalankan `dotnet build Assembly-CSharp.csproj` dan pastikan **0 Errors**.
2. Masuk ke Unity PlayMode Chapter 2:
   - **Uji Babi (Pig Ride):** Naik ke babi -> HUD Bawah-Tengah muncul: `P1 [A][D] Setir  •  P2 [Enter] Lompat`.
   - **Uji Catapult:** Poly naik ke Catapult ->
     - HUD Bawah-Tengah muncul: `[A][D] Geser  •  [W][S] Sudut  •  (Tunggu Batu)  •  [X] Turun`.
     - Kamera Poly secara mulus mundur ke belakang sejauh **12 meter** dan sedikit naik, menampilkan pandangan luas ke seluruh ketapel, sudut lontaran, dan target Boss Scarecrow di depan!
   - Tekan `[X]` untuk turun -> Kamera kembali maju dengan mulus ke jarak normal 6.5 meter dan HUD otomatis menghilang.
```

---

Dokumen ini tersimpan di:
📁 **[`Prompts/PROMPT_FIX_RIDE_HUD_DAN_CATAPULT_CAMERA.md`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Prompts/PROMPT_FIX_RIDE_HUD_DAN_CATAPULT_CAMERA.md)**
