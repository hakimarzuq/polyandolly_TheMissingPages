# PROMPT TEKNIS: Analisis Mendalam Mengapa HUD Kendaraan Belum Tampak & Solusi Viewport Split-Screen + TextMeshPro UGUI

> **Lokasi File:** `Prompts/PROMPT_FIX_HUD_SPLITSCREEN_VIEWPORT_DAN_TMP.md`  
> **Status:** Analisis Komprehensif & Panduan Eksekusi Siap Dijalankan  
> **Target Masalah:** UI HUD Operasional Kendaraan (`VehicleOperatingHUD`) masih belum tampak di layar pemain saat Poly menaiki Catapult / Babi di PlayMode.

---

## 1. Analisis Akar Masalah (Root Cause Analysis)

Berdasarkan analisis mendalam terhadap kode sumber dan arsitektur rendering `SC_Chapter2` serta `CoopSplitScreen_System.prefab`, ditemukan **4 faktor teknis utama** mengapa HUD masih belum muncul di layar pemain:

### Akar Masalah 1: Kesalahan Titik Anchor pada Layar Terpisah (Split-Screen Divider Collision) — *Paling Kritis*
1. **Arsitektur Kamera Dual Viewport:**
   - Di `CoopSplitScreen_System.prefab`, sistem split-screen membagi monitor fisik menjadi 2 viewport kamera:
     - `Poly Camera`: `NormalizedViewPortRect = (x: 0, y: 0, width: 0.5, height: 1)` -> Mengisi **setengah layar kiri (0% - 50%)**.
     - `Olly Camera`: `NormalizedViewPortRect = (x: 0.5, y: 0, width: 0.5, height: 1)` -> Mengisi **setengah layar kanan (50% - 100%)**.
   - Tepat di antara kedua layar (`X = 0.5`) terdapat objek pembagi: `SeparatorLine` (garis hitam solid vertikal tebal 10px).
2. **Kelemahan Penempatan Canvas Screen-Space Overlay:**
   - Di [`VehicleOperatingHUD.cs`](file:///f:/unity_ta/polyandolly_TheMissingPages/polyandolly_TheMissingPages/Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs#L98-L102):
     ```csharp
     pillContainer.anchorMin = new Vector2(0.5f, 0f);
     pillContainer.anchorMax = new Vector2(0.5f, 0f);
     pillContainer.pivot = new Vector2(0.5f, 0f);
     pillContainer.anchoredPosition = new Vector2(0f, 32f);
     ```
   - Dalam sistem `ScreenSpaceOverlay`, koordinat rentang layar dihitung dari `0.0` (tepi kiri monitor) hingga `1.0` (tepi kanan monitor).
   - Pengaturan `anchor = (0.5, 0)` menempatkan HUD **tepat di tengah-tengah seluruh monitor fisik (X = 0.5)** — yaitu **persis di atas garis pembagi hitam split-screen**!
3. **Mengapa Pemain Tidak Melihatnya?**
   - Pemain Poly mengamati jendela permainannya di **setengah layar sebelah kiri**. Titik tengah horizontal layar Poly berada di koordinat **`X = 0.25`** (bukan `0.5`).
   - Koordinat `X = 0.5` adalah **tepi paling kanan** dari layar Poly.
   - Karena HUD ditempatkan di `X = 0.5`, separuh badan HUD terpotong ke area layar Olly dan separuhnya tertutup/berada di bawah garis divider. Saat pemain fokus mengemudikan Catapult di tengah layarnya (`X = 0.25`), di bawah ketapel kosong melompong!

---

### Akar Masalah 2: Material `fontSharedMaterial` pada TextMeshProUGUI Dinamis (Unity 6 / UGUI 2.6.0)
1. Di `VehicleOperatingHUD.cs`, komponen teks dibuat via konstruktor dinamis:
   ```csharp
   var textGo = new GameObject("HUD_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
   hudTmp = textGo.GetComponent<TextMeshProUGUI>();
   var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
   if (fontAsset != null) hudTmp.font = fontAsset;
   ```
2. **Bug Internal TextMeshPro Runtime:**
   - Pada TextMeshPro runtime di Unity 6, menugaskan `hudTmp.font = fontAsset` saja **tidak secara otomatis mengaitkan material font (`fontSharedMaterial`) ke CanvasRenderer internal** jika komponen dibuat murni via C# di runtime tanpa serialized prefab.
   - Tanpa meng-assign `hudTmp.fontSharedMaterial = fontAsset.material;` dan memanggil `hudTmp.UpdateFontAsset()` serta `hudTmp.SetAllDirty()`, mesh karakter tidak digenerate oleh CanvasRenderer, sehingga teks menjadi 100% transparan / tak terlihat meskipun `hudTmp.text` sudah terisi string lengkap.

---

### Akar Masalah 3: Penetapan Layer UI & CanvasRenderer pada Objek Hirarki
1. GameObject `VehicleOperatingHUD` dan anak-anaknya dibuat dengan layer default `0` ("Default").
2. Untuk kompatibilitas penuh dengan sistem URP dan GraphicRaycaster, seluruh elemen UI turunan Canvas harus berada pada layer resmi UI (`LayerMask.NameToLayer("UI")`, layer 5).
3. Objek `pillBackground` (Image) memerlukan penegasan `raycastTarget = false` agar tidak mengganggu klik atau event sistem permainan.

---

### Akar Masalah 4: Pencegahan False Object Spawning saat Scene Unload (`OnDestroy`)
1. Di `Logs/Editor.log` tercatat peringatan engine:
   *`"Some objects were not cleaned up when closing the scene. (Did you spawn new GameObjects from OnDestroy?) The following scene GameObjects were found: VehicleOperatingHUD"`*
2. Penyebab: Di `CatapultController.OnDisable()` dan `OnDestroy()`, pemanggilan `VehicleOperatingHUD.Instance?.HideHUD()` mengevaluasi getter `Instance`. Jika instance sudah di-destroy saat pergantian scene/playmode, getter membuat instance baru di momen destroy.
3. Solusi: Sediakan properti pengaman `VehicleOperatingHUD.HasInstance` agar `HideHUD()` hanya dipanggil jika objek memang masih ada.

---

## 2. Rencana Solusi & Perubahan Teknis

### A. Dynamic Viewport Positioning pada `VehicleOperatingHUD.cs`
Buat metode `UpdatePillPosition(BasePlayerController driver)` yang secara dinamis menentukan anchor horizontal:
1. **Deteksi Mode Split Screen:**
   - Periksa apakah split screen sedang aktif (melalui `DynamicSplitScreen.Instance` atau inspeksi `polyCamera.rect.width < 0.9f`).
2. **Penentuan Posisi Anchor Horizontal:**
   - **Split Screen Aktif:**
     - Jika pengemudi adalah **Poly** (Player 1 di sisi kiri):
       `targetAnchorX = 0.25f;` (Tepat di tengah-bawah layar Poly!).
     - Jika pengemudi adalah **Olly** (Player 2 di sisi kanan):
       `targetAnchorX = 0.75f;` (Tepat di tengah-bawah layar Olly!).
   - **Merged / Single Screen / Solo Mode:**
     - `targetAnchorX = 0.5f;` (Tepat di tengah-bawah layar gabungan).
3. **Penerapan ke RectTransform:**
   ```csharp
   pillContainer.anchorMin = new Vector2(targetAnchorX, 0f);
   pillContainer.anchorMax = new Vector2(targetAnchorX, 0f);
   pillContainer.pivot = new Vector2(0.5f, 0f);
   pillContainer.anchoredPosition = new Vector2(0f, 36f);
   ```

### B. Inisialisasi Lengkap TextMeshProUGUI Runtime
Pastikan assignment font di `VehicleOperatingHUD.EnsureUIHierarchy()` mengaitkan material font dan memicu dirty update:
```csharp
var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
if (fontAsset != null)
{
    hudTmp.font = fontAsset;
    hudTmp.fontSharedMaterial = fontAsset.material;
}
else if (TMP_Settings.defaultFontAsset != null)
{
    hudTmp.font = TMP_Settings.defaultFontAsset;
    hudTmp.fontSharedMaterial = TMP_Settings.defaultFontAsset.material;
}
hudTmp.UpdateFontAsset();
hudTmp.SetAllDirty();
```

### C. Pengaturan Layer dan Properti Rendering UI
```csharp
int uiLayer = LayerMask.NameToLayer("UI");
if (uiLayer >= 0)
{
    gameObject.layer = uiLayer;
    containerGo.layer = uiLayer;
    textGo.layer = uiLayer;
}
hudCanvas.sortingOrder = 140; // Di atas SplitScreenUI (0), di bawah DeviceSelectOverlay (150)
hudCanvas.overrideSorting = true;
```

### D. Pengaman Singleton Shutdown (`HasInstance`)
```csharp
public static bool HasInstance => _instance != null;
```
Di `CatapultController.cs` dan `PigMountController.cs`:
```csharp
if (VehicleOperatingHUD.HasInstance)
{
    VehicleOperatingHUD.Instance.HideHUD();
}
```

---

## 3. Spesifikasi Lengkap File yang Dimodifikasi

### 1. `Assets/Assets/Scripts/UI/VehicleOperatingHUD.cs`
- Tambahkan properti `public static bool HasInstance => _instance != null;`.
- Tambahkan logic `UpdatePillPosition(BasePlayerController driver)` untuk mengubah `anchorMin.x` dan `anchorMax.x` menjadi:
  - `0.25f` untuk Poly di split screen.
  - `0.75f` untuk Olly di split screen.
  - `0.50f` untuk merged screen / solo mode.
- Perbaiki inisialisasi material `TextMeshProUGUI` (`fontSharedMaterial`, `UpdateFontAsset()`, `SetAllDirty()`).
- Atur layer GameObject menjadi `UI` dan `sortingOrder = 140`.

### 2. `Assets/Scripts/Chapter2/Catapult/CatapultController.cs`
- Lindungi pemanggilan `HideHUD()` di `OnDisable()` dan `OnDestroy()` dengan `if (VehicleOperatingHUD.HasInstance)`.

### 3. `Assets/Assets/Scripts/Editor/VehicleHUDTestRunner.cs`
- Tambahkan test unit untuk memverifikasi penentuan anchor dinamis (`0.25f` untuk P1 Poly pada split screen, `0.75f` untuk Olly, dan `0.5f` untuk merged).

---

## 4. Kriteria Keberhasilan (Acceptance Criteria)
1. Saat Poly menaiki kemudi Catapult di scene `SC_Chapter2`, HUD kapsul gelap elegan (`VehicleOperatingHUD`) langsung muncul tepat di **bawah-tengah layar kiri Poly** (koordinat anchor horizontal `0.25`), tepat di bawah badan ketapel.
2. Teks instruksi:
   - Jika belum ada batu: `[A][D] Geser  •  [W][S] Sudut  •  (Tunggu Batu)  •  [X] Turun`
   - Jika batu sudah dimuat: `[A][D] Geser  •  [W][S] Sudut  •  [Space] Tembak  •  [X] Turun`
   - Berubah otomatis menyesuaikan Gamepad (`LS Geser`, `LS ↕ Sudut`, `[A] Tembak`, `[X] Turun`).
3. Teks terlihat jelas berwarna putih dan kuning tebal (*bold*), kontras di atas pill semi-transparan gelap dengan outline halus.
4. Saat Poly turun dari ketapel (`[X]`), HUD langsung hilang secara rapi.
5. Saat keluar dari PlayMode, tidak ada peringatan *"Some objects were not cleaned up"* di Unity Editor log.
