# PROMPT TEKNIS: Perbaikan 13 Error Kompilasi Konsol Unity pada Chapter3IntegrationTestRunner

> **Lokasi File:** `Prompts/PROMPT_FIX_CHAPTER3_CONSOLE_ERRORS.md`  
> **Status:** Siap Dieksekusi  
> **Target Masalah:** 13 Error CS1061 di Unity Console (`Logs/Editor.log`) saat re-kompilasi `Assembly-CSharp-Editor.dll`  
> **File Terdampak:**  
> 1. `Assets/Assets/Scripts/Editor/Chapter3IntegrationTestRunner.cs`  
> 2. `Assets/Scripts/Chapter3/CapsuleRide/CapsulePodVehicle.cs`  
> 3. `Assets/Scripts/Chapter3/Painting/CoopVolumeSlider.cs`  

---

## 1. Hasil Analisis Log Konsol Unity (`Logs/Editor.log`)

Saat kembali ke Unity Editor setelah penambahan unit test `Chapter3IntegrationTestRunner.cs`, Unity Editor memicu *Asset Pipeline Refresh* dan mengkompilasi file-file Editor ke dalam assembly `Assembly-CSharp-Editor.dll`.

Ditemukan **13 error CS1061** yang menghentikan kompilasi skrip di Editor karena ketidakcocokan antara nama method/properti/event yang dipanggil di dalam unit test runner dengan deklarasi aktual pada skrip komponen:

```text
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(106,36): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'IsRidden'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(112,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'ShiftLane'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(115,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'ShiftLane'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(118,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'ShiftLane'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(119,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'ShiftLane'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(122,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'ShiftLane'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(126,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'Dismount'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(127,37): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'IsRidden'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(143,29): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'OnReachedEndStation'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(146,36): error CS1061: 'CapsulePodVehicle' does not contain a definition for 'IsArrived'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(159,36): error CS1061: 'CoopVolumeSlider' does not contain a definition for 'IsCompleted'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(162,28): error CS1061: 'CoopVolumeSlider' does not contain a definition for 'OnVolumeMatched'
Assets\Assets\Scripts\Editor\Chapter3IntegrationTestRunner.cs(165,35): error CS1061: 'CoopVolumeSlider' does not contain a definition for 'IsCompleted'
```

---

## 2. Tabel Pemetaan Akar Masalah & Solusi

| No | Lokasi Baris Test Runner | Pemanggilan Kode Bermasalah | Kondisi Aktual di Kode Komponen | Solusi Standarisasi |
|---|---|---|---|---|
| 1 | Baris 106, 127 | `capsule.IsRidden` | Properti bernama `IsMounted` | Tambahkan alias properti `public bool IsRidden => isMounted;` di `CapsulePodVehicle.cs` agar ramah testing/backward-compatible. |
| 2 | Baris 112, 115, 118, 119, 122 | `capsule.ShiftLane(delta)` | Pergeseran lajur di dalam `HandleLaneSwitchInput()` bersifat privat | Tambahkan public helper method `public void ShiftLane(int delta)` di `CapsulePodVehicle.cs` untuk memindahkan lajur secara terprogram (0–2). |
| 3 | Baris 126 | `capsule.Dismount()` | Method unmount bernama `Unmount(Vector3 unmountPos)` | Tambahkan overload parameterless `public void Dismount()` di `CapsulePodVehicle.cs` yang memanggil `Unmount` ke samping kanan kapsul. |
| 4 | Baris 143 | `capsule.OnReachedEndStation += ...` | Event adalah `public UnityEvent OnArrivedAtDestination;` | Di test runner gunakan `capsule.OnArrivedAtDestination.AddListener(...)`. |
| 5 | Baris 146 | `capsule.IsArrived` | Mengecek status tiba lewat `trackProgress >= 1f` | Tambahkan properti publik `public bool IsArrived => trackProgress >= 1.0f;` di `CapsulePodVehicle.cs`. |
| 6 | Baris 159, 165 | `slider.IsCompleted` | Properti penguncian bernama `IsLocked` | Tambahkan alias `public bool IsCompleted => _isLocked;` di `CoopVolumeSlider.cs`. |
| 7 | Baris 162 | `slider.OnVolumeMatched += ...` | Event bertipe UnityEvent bernama `OnTargetVolumeReached` | Di test runner gunakan `slider.OnTargetVolumeReached.AddListener(...)`. |

---

## 3. Rencana Kerja Perbaikan (Action Plan)

### Langkah 1: Perluas API Publik `CapsulePodVehicle.cs`
Tambahkan convenience API berikut pada `Assets/Scripts/Chapter3/CapsuleRide/CapsulePodVehicle.cs`:
```csharp
public bool IsRidden => isMounted;
public bool IsArrived => trackProgress >= 1.0f;

public void ShiftLane(int delta)
{
    currentLane = Mathf.Clamp(currentLane + delta, 0, 2);
}

public void Dismount()
{
    Vector3 exitPos = transform.position + transform.right * -2.2f + Vector3.up * 0.2f;
    Unmount(exitPos);
}
```

### Langkah 2: Tambahkan Alias Status pada `CoopVolumeSlider.cs`
Tambahkan convenience API berikut pada `Assets/Scripts/Chapter3/Painting/CoopVolumeSlider.cs`:
```csharp
public bool IsCompleted => _isLocked;
```

### Langkah 3: Selaraskan Event Subscription di `Chapter3IntegrationTestRunner.cs`
Ubah baris subscription UnityEvent pada `Assets/Assets/Scripts/Editor/Chapter3IntegrationTestRunner.cs`:
1. Pada Test 4 (Capsule DevSkipToEndStation):
   ```csharp
   bool reached = false;
   capsule.OnArrivedAtDestination.AddListener(() => reached = true);
   ```
2. Pada Test 5 (CoopVolumeSlider Target Volume):
   ```csharp
   bool completedFired = false;
   slider.OnTargetVolumeReached.AddListener(() => completedFired = true);
   ```

---

## 4. Kriteria Keberhasilan (Acceptance Criteria)

1. Perintah `dotnet build Assembly-CSharp-Editor.csproj` selesai dengan **0 Error**.
2. Perintah `dotnet build Assembly-CSharp.csproj` tetap **0 Error**.
3. Tidak ada pesan error merah `CS1061` di Unity Console.
4. Menu `Tools > Poly & Olly > Run Chapter 3 Integration Test Suite` dapat dijalankan dan menghasilkan seluruh pengujian berstatus `[PASS]`.
