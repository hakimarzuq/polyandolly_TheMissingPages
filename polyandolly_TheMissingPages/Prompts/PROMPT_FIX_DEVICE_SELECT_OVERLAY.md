# TASK: Perbaiki Overlay Pilih Perangkat yang Tidak Muncul Saat Play Chapter 1–5

Bertindak sebagai **Senior Unity Gameplay Engineer** untuk *Poly & Olly: The Missing Pages* (Unity 6000.x).
Lanjutan dari `PROMPT_CHAPTER_DEVICE_SELECT_OVERLAY.md` (komponen overlay sudah dibuat, tapi saat dites **tidak tampil**).

---

## 1. Hasil Analisis (Bukti dari Kode & Log)

### Akar masalah #1 — Static data bocor antar-Play (PALING UTAMA)
- `ProjectSettings/EditorSettings.asset`: `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 3`
  → **Reload Domain = OFF** dan **Reload Scene = OFF**.
- Akibatnya semua variabel `static` **tidak di-reset** saat tekan Play lagi di Editor.
- `LobbySessionData` (static, `HasSession`) sekali terisi (dari Lobby, `LocalPlayerJoinManager.StartGame()` baris ±315) akan **tetap `true` selama Editor tidak di-restart**.
- `ChapterDeviceSelectOverlay.Awake()` baris 56: `shouldShow = (showMode == Always) || !LobbySessionData.HasSession`. Karena `HasSession` sudah `true`, overlay langsung `HideOverlayImmediate()`.
- Bukti di `Logs/Editor.log` (berulang di SC_Chapter1, 2, 4):
  `[ChapterDeviceSelectOverlay] Active session found from Lobby. Hiding overlay and proceeding immediately.`
  `[CoopInputManager] Auto-bootstrapped ChapterDeviceSelectOverlay in SC_ChapterX`
  → Overlay **berhasil dibuat**, tetapi **sengaja disembunyikan**, dan tidak ada log `Overlay initialized ... Time paused`.
- `GameData` (`HasSelectedFromMenu`, `SelectedCharacter`) juga static, jadi punya masalah bocor yang sama.

### Akar masalah #2 — Default `ShowMode = OnlyWhenNoSession` tidak sesuai harapan
- Harapan user: **setiap Play di Chapter 1–5 selalu ditanya** Keyboard / Controller.
- Dengan `OnlyWhenNoSession`, alur Lobby → CharacterSelect → Chapter tidak pernah menampilkan overlay.

### Catatan #3 — Alur UI/join belum pernah teruji
- Karena overlay selalu tersembunyi, alur join / start / `timeScale` / `F1` **belum pernah berjalan**. Anggap belum terverifikasi.
- Log menunjukkan `Awake` overlay tercatat **2x per scene** → periksa kemungkinan **dua instance overlay** (prefab sudah ada di scene **dan** di-bootstrap oleh `CoopInputManager`, atau bootstrap berjalan dua kali). Harus hanya ada **satu**.

---

## 2. Perbaikan yang Diminta

### A. Reset static state saat masuk Play Mode
Buat `Assets/Assets/Scripts/Core/PlayModeStateReset.cs`:
```csharp
using UnityEngine;
namespace PolyAndOlly.Core
{
    internal static class PlayModeStateReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PolyAndOlly.Lobby.LobbySessionData.Clear(); // HasSession = false
            GameData.Reset();                           // HasSelectedFromMenu = false
        }
    }
}
```
- `SubsystemRegistration` hanya jalan **sekali saat masuk Play Mode** (bukan tiap pindah scene), jadi alur Lobby → CharacterSelect → Chapter **tidak** terhapus.
- Pastikan `LobbySessionData.Clear()` aman dipanggil saat event `OnSessionUpdated` belum punya subscriber.
- Audit juga static lain yang bocor akibat Reload Domain OFF, lalu reset yang relevan:
  `OllyController.Instance`, `OllyTelekinesis.Instance`, dan event static (`GameData.OnCharacterChanged`, dll.). Jangan menghapus event subscription milik scene lain secara sembarangan.
- **Jangan** mengubah setting `EnterPlayModeOptions` (user sengaja mematikan reload untuk mempercepat Play).

### B. Ubah default ke "selalu tampil"
- Di `ChapterDeviceSelectOverlay`, ubah default `showMode = ShowMode.Always` pada **script dan prefab** (`Assets/Resources/Prefabs/ChapterDeviceSelectOverlay.prefab` dan `Assets/Assets/Prefabs/UI/ChapterDeviceSelectOverlay.prefab`). Samakan kedua prefab.
- Jika `Always`, tetap kosongkan session lama sebelum memilih: panggil `LobbySessionData.Clear()` saat overlay mulai, agar sisa session lama tidak dipakai.
- Pertahankan opsi `OnlyWhenNoSession` di Inspector untuk kebutuhan lain.

### C. Pastikan hanya 1 overlay
- Di `CoopInputManager.EnsureManagerInScene()`: sebelum `Instantiate`, cek instance yang sudah ada (termasuk yang inactive, gunakan `FindObjectsInactive.Include`).
- Di `ChapterDeviceSelectOverlay.Awake()`: jika sudah ada instance lain, `Destroy(gameObject)` dan `return` (singleton ringan).

### D. Perkuat alur saat overlay tampil
- Pastikan `Time.timeScale = 0` tidak memblokir polling: `LocalPlayerJoinManager`, `DeviceScanner`, dan `ChapterDeviceSelectUI` harus memakai input langsung (`PlayerActionMapping`) dan `unscaledTime` / `WaitForSecondsRealtime` (sudah ada di `Update`, verifikasi seluruh jalurnya).
- Setelah `LocalPlayerJoinManager.StartGame()` dengan `loadSceneOnStart = false`, pastikan `isStarting` direset dan **tidak** memicu `SceneManager.LoadScene`.
- Pastikan setelah overlay selesai: `SetInputActive(true)` dipanggil **setelah** `ApplyCharacterInputAssignment()` (urutan sudah benar di `FinishSelectionRoutine`, jangan diubah).
- Tambahkan log jelas di awal `Awake` overlay: `HasSession`, `showMode`, dan keputusan tampil/sembunyi.

---

## 3. Batasan
- Non-destructive: jangan ubah logika puzzle, socket, checkpoint, transisi chapter.
- Jangan membuat sistem input baru; tetap pakai `PlayerActionMapping`, `LocalPlayerJoinManager`, `DeviceScanner`, `LobbySessionData`.
- Jangan mem-pair Keyboard ke 2 `PlayerInput` sekaligus.

## 4. Verifikasi (WAJIB, jalankan di Editor dengan Reload Domain tetap OFF)
1. `dotnet build Assembly-CSharp.csproj` dan `Assembly-CSharp-Editor.csproj` → **0 Error**.
2. Skenario berurutan **tanpa restart Editor**:
   1. Play `LocalLobbyPrototype` → join P1 & P2 → lanjut sampai chapter (sesi terisi).
   2. Stop. Buka `SC_Chapter1` → Play. **Harus** muncul overlay, karakter diam, waktu berhenti, log `Overlay initialized ... Time paused`.
   3. Ulangi untuk `SC_Chapter2`, `SC_Chapter3`, `SC_Chapter4`, `SC_Chapter5`.
3. Join: WASD (Space/E), Panah (Enter), Gamepad (A/Start). Setelah kedua slot terisi, tekan Start → overlay hilang, `timeScale` kembali 1, kedua karakter bergerak sesuai perangkat pilihan.
4. `F1` melewati overlay dengan fallback lama.
5. Cabut gamepad saat overlay tampil → slot kosong, tanpa error.
6. `Logs/Editor.log`: hanya **satu** log `Overlay initialized` per Play, tanpa `NullReferenceException`, dan tidak ada `Active session found` pada Play langsung di chapter.
7. Di scene `SC_Chapter5`, verifikasi Poly, Olly, dan kamera split-screen ada (di-bootstrap atau instance scene) sehingga overlay bisa mengaktifkan karakter.

## 5. Definition of Done
Setiap kali `SC_Chapter1`–`SC_Chapter5` di-Play (termasuk beberapa kali berturut-turut tanpa restart Editor), overlay pilih Keyboard/Controller selalu muncul terlebih dulu, dan setelah Start kedua karakter terkontrol sesuai perangkat yang dipilih.
