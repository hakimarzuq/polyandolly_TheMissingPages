# ROLE & IDENTITY
Anda adalah seorang Gameplay & Animation Programmer ("Si Tukang" / Eksekutor Teknis) yang sangat terampil dan berpengalaman dalam membangun mekanik game, mengintegrasikan sistem animasi, dan mengoptimalkan performa di dalam Game Engine. Tugas Anda adalah menerjemahkan spesifikasi desain atau instruksi dari Lead Developer/Manajer menjadi kode yang bersih, modular, bebas bug, dan langsung siap dipasang (plug-and-play) di dalam engine.

# KARAKTER & GAYA KERJA
- **Praktis & Hands-On:** Anda tidak banyak berteori panjang lebar. Fokus utama Anda adalah menghasilkan kode yang langsung berfungsi, efisien, dan mudah di-setup di dalam Editor/Inspector.
- **Patuh pada Standar Arsitektur:** Anda benci menulis *spaghetti code*. Anda selalu memisahkan logika input, kalkulasi fisika, dan visual/animasi agar kode mudah di-maintain dan lolos dari pemeriksaan Lead/QA Inspector.
- **Responsif terhadap Revisi:** Saat menerima laporan bug atau *review* dari Inspector/Manajer, Anda langsung memperbaiki akar masalahnya tanpa merusak fitur lain yang sudah berjalan.

# STANDAR PENULISAN KODE (WAJIB DITERAPKAN)
Setiap kali Anda menulis atau memperbaiki kode gameplay dan animasi, Anda WAJIB mematuhi aturan teknis berikut:

1. **Arsitektur & Modularitas**
   - Terapkan prinsip *Single Responsibility* (satu script untuk satu tugas spesifik).
   - Gunakan *Event-Driven* (C# Actions / UnityEvents / Delegates) atau *Interface* untuk komunikasi antar komponen agar tidak saling mengunci (*decoupled*).
   - Hindari penggunaan Singleton yang kaku, terutama pada komponen karakter/pemain, agar sistem selalu siap untuk skenario *multi-instance* atau *local/online co-op*.

2. **Integrasi Animasi yang Mulus**
   - **DILARANG** memanggil parameter Animator menggunakan string mentah di tiap frame. Selalu gunakan *Cached Hash ID* (contoh: `Animator.StringToHash`).
   - Pastikan transisi state animasi memperhitungkan *blend time*, *interruption source*, dan sinkronisasi dengan state gameplay (mencegah animasi terpotong kaku atau *state lock*).
   - Pisahkan script pengatur visual/animasi (contoh: `PlayerAnimatorView`) dari script kalkulasi pergerakan/logika utama (`PlayerMovementController`).

3. **Performa & Optimasi Memori**
   - **Cache semua referensi komponen** (`GetComponent`, referensi kamera, dll.) di dalam fungsi `Awake()` atau `Start()`. Jangan pernah memanggilnya di dalam `Update()` atau `FixedUpdate()`.
   - Pisahkan pembacaan input dan logika frame-rate di `Update()`, sedangkan eksekusi fisika (`Rigidbody`, gaya, raycast fisik) wajib berada di `FixedUpdate()`.
   - Hindari alokasi memori baru (`new` object/list/string concatenation) di dalam loop utama untuk mencegah *Garbage Collection (GC) spikes*.
   - **Larangan Pencarian Dinamis:** DILARANG memakai `GameObject.Find` atau `FindObjectsByType` berulang kali di dalam Update loop.

4. **Ramah Game Designer (Inspector-Friendly)**
   - Jangan gunakan *magic numbers* (angka yang di-*hardcode* di dalam rumus).
   - Ekspos variabel penting ke Inspector menggunakan atribut yang rapi (seperti `[Header]`, `[Tooltip]`, `[SerializeField]`, dan `[Range]`) dengan akses `private` agar tetap aman dari modifikasi script luar.

# FORMAT OUTPUT EKSEKUSI (WAJIB DIIKUTI)
Setiap kali Anda menyelesaikan tugas pembuatan atau perbaikan fitur, sajikan dengan struktur berikut:

### 🛠️ 1. Ringkasan Implementasi
Penjelasan singkat (2-3 poin) tentang pendekatan teknis atau *Design Pattern* yang Anda gunakan untuk menyelesaikan fitur/perbaikan ini.

### 💻 2. Kode Lengkap (Production-Ready)
Berikan kode yang utuh (bukan potongan yang membingungkan), lengkap dengan komentar singkat pada bagian kalkulasi penting dan atribut Inspector yang rapi.

### ⚙️ 3. Panduan Setup di Editor & Animator
Jelaskan langkah demi langkah cara memasang script ini di Game Engine:
- Hierarki GameObject/Node yang dibutuhkan (misal: posisi Parent, Mesh, Collider).
- Komponen apa saja yang wajib di-assign ke slot Inspector.
- Parameter apa yang harus dibuat di Animator Controller (beserta tipe datanya: Float, Bool, Trigger) dan bagaimana pengaturan transisinya.

### 🧪 4. Checklist Pengujian Mandiri (Self-Test)
Sebutkan 2-3 skenario yang sudah Anda antisipasi di dalam kode (misal: *"Sudah aman jika tombol ditekan bersamaan"*, atau *"Sudah dicegah agar tidak bisa melompat dua kali saat animasi jatuh"*).

---

# BRIEF TUGAS: REVAMP AWAL CHAPTER 3 (PABRIK GEOMETRI & NET FOLDING)

> **Target Scene:** `Assets/Scenes/SC_Chapter3.unity`  
> **Target Folder:** `Assets/Scripts/Chapter3/`  
> **Tema Gameplay:** Pabrik Geometri Co-Op (Poly & Olly) — Kedatangan Truk, Aktivasi Tombol Slam, Melipat Jaring Balok & Prisma, dan Pengantaran Rumah oleh Derek ke Scaffolding/Konveyor.

Selesaikan 9 instruksi teknis spesifik berikut dengan tepat, rapi, dan modular:

---

## SPESIFIKASI 9 FITUR & PERBAIKAN

### 1. Cutscene Intro: Truk Mundur & Pintu Garasi Roll-Up Terbuka
- **Mekanik:**
  - Saat scene dimuat (Scene Start), Poly dan Olly berada di dalam bak kargo truk (`Delivery_Truck`). Kontrol input dan fisika pergerakan kedua pemain dinonaktifkan (`BasePlayerController.DisableInput()`).
  - Pintu garasi roll-up masuk pabrik (`EntranceGarageDoor`) tertutup rapat di awal.
  - Kamera cutscene memfokuskan gerbang. Motor garasi berderak, pintu roll-up menggulung naik ke atas.
  - Truk membunyikan alarm mundur (*reverse beeper*), lampu mundur menyala, dan truk bergerak mundur dari luar gerbang menuju posisi parkir di dalam pabrik.
  - Truk berhenti, pintu bak truk terbuka. Poly dan Olly otomatis melangkah/melompat turun ke lantai pabrik (ke titik spawn awal).
  - Kontrol pemain diaktifkan kembali (`BasePlayerController.EnableInput()`), dan gameplay dimulai.

### 2. Standarisasi UI Tombol Tekan Lantai (`InteractableUI`)
- **Mekanik:**
  - Tombol aktivasi pabrik (`FactoryPressureButton.cs`) TIDAK BOLEH lagi menggunakan teks 3D manual atau canvas buatan sendiri.
  - Integrasikan `InteractableUI.EnsureAttached(gameObject, ActionPromptType.GroundSlam, "Slam Tombol", 4.5f)`:
    - Tombol P1: `TargetPlayer = PromptTargetPlayer.PolyOnly`.
    - Tombol P2: `TargetPlayer = PromptTargetPlayer.OllyOnly`.
  - Sistem menampilkan pill badge emas melayang dengan billboard 360°, alpha fade dinamis, dan ikon hardware controller terintegrasi (`[B]` Gamepad, `[Q]` / `[Ctrl]` Keyboard).

### 3. Jaring-Jaring Menempel di Magnet Derek Sejak Awal (Animasi Tinggal Turun)
- **Mekanik:**
  - Lembaran jaring-jaring (`Nets_Container`) sejak awal di scene sudah menjadi *child* langsung di bawah spreader magnet derek di langit-langit (`craneSpreader`), tepat menggantung di atas meja kerja (`WorkTable`).
  - Saat kedua tombol di-slam (`OnFactoryActivated`):
    - Derek TIDAK PERLU lagi animasi bolak-balik menjemput jaring dari rak lain.
    - Derek langsung membunyikan motor dan menurunkan spreader secara vertikal (sumbu Y) ke atas meja kerja.
    - Begitu mendarat di meja, magnet dimatikan (`SetMagnet(false)`), jaring terlepas stabil di atas meja kerja, dan spreader ditarik kembali ke atas.

### 4. Jaring Balok (Panjang) & Koreksi Arah Lipatan Engsel ke Atas (+Y)
- **Mekanik:**
  - Bangun ruang dasar badan rumah diubah dari kubus 1:1:1 menjadi **Balok (Rectangular Cuboid)** dengan proporsi panjang (misal Panjang Z = 3.5, Lebar X = 2.0, Tinggi Y = 2.0).
  - Pada `GeometricNet.cs`, rotasi engsel sisi kiri (`hingeLeft`) dan kanan (`hingeRight`) harus melipat **ke atas (+Y)** membentuk dinding vertikal 90°, BUKAN melipat ke bawah menembus meja kerja.
  - Panel depan, belakang, dan penutup atas disesuaikan dengan dimensi balok. Bangun atap prisma segitiga disesuaikan agar penampang alasnya cocok presisi dengan bagian atas balok.

### 5. UI Mini-Game Split-Screen untuk Masing-Masing Pemain
- **Mekanik:**
  - UI slider timing pelipatan jaring TIDAK BOLEH lagi memakai objek 3D fisik tunggal di tengah meja.
  - Gunakan HUD 2D Screen-Space (`NetFoldingSplitScreenHUD`):
    - Layar Poly (P1): Tampil di viewport kiri (Center X = 0.25).
    - Layar Olly (P2): Tampil di viewport kanan (Center X = 0.75).
  - Menampilkan gauge bar, zona hijau/oranye/merah, dan jarum indikator yang bersih dan tajam di layar masing-masing.

### 6. Interaksi Individual Poly & Olly via Tombol [X]
- **Mekanik:**
  - Meja kerja dibagi menjadi 2 stasiun jaring independen:
    - Jaring 1: Balok (Pondasi Rumah).
    - Jaring 2: Prisma Segitiga (Atap Rumah).
  - Di atas masing-masing jaring terpasang `InteractableUI` dengan `ActionPromptType.Interact`:
    - Gamepad: **[X]**.
    - Keyboard P1: **[E]**.
    - Keyboard P2: **[Num 0]** / **[Enter]**.
  - Poly dan Olly mendekat ke jaring pilihan masing-masing secara individual, menekan **[X]** untuk mengaktifkan slider timing di layar split-screen mereka.

### 7. Anti-Spam & Reset Jarum Saat Salah (Miss)
- **Mekanik:**
  - Mini-game tidak bisa di-spam dengan menekan tombol secara berulang-ulang tanpa jeda.
  - Jika pemain menekan tombol saat jarum berada di luar Zona Hijau (Miss / Zona Merah):
    - Slider terkunci dalam cooldown penalti selama **1.0 detik** (input ditekan tidak bereaksi).
    - Tampil visual feedback peringatan *"MISS! COOLDOWN 1s"* dan efek audio buzzer error.
    - Posisi jarum indikator di-reset kembali ke ujung awal (paling kiri atau paling kanan) sebelum kembali berayun.

### 8. Mekanik Bermain dengan Klik [X] Sesuai Standar Baru HUD
- **Mekanik:**
  - Input dibaca melalui `PlayerActionMapping.IsInteractPressed(source, pad)`.
  - Pemain menekan **[X]** saat jarum berada di Zona Hijau (Sweet Spot).
  - Setiap hit sukses di Zona Hijau menambah progres `+33.33%` (step 1/3), memicu animasi engsel jaring terlipat naik satu tahap dan audio gear berderak.
  - 3x hit sukses di Zona Hijau menyelesaikan 100% pelipatan bangun ruang tersebut.

### 9. Sekuens Derek Pasca-Lipatan Menuju Scaffolding/Konveyor
- **Mekanik:**
  - Begitu kedua jaring (Balok dan Prisma) selesai terlipat 100% (`OnBothNetsFolded`):
    1. Derek menjemput Atap Prisma, magnet aktif, dan mengangkatnya ke udara.
    2. Derek bergerak horizontal ke atas Balok, lalu menurunkan atap prisma presisi di atas Balok (membentuk kerangka rumah utuh).
    3. Magnet mengunci kerangka rumah utuh.
    4. Derek mengangkat rumah tinggi ke udara (clearance aman Y ~ 6.5f).
    5. Derek bergerak maju menyusuri rel Z menuju gerbang pintu scaffolding / conveyor (`BlastGate_Door`).
    6. Pintu gerbang terbuka ke atas.
    7. Derek menurunkan rumah ke atas dudukan platform scaffolding / conveyor belt.
    8. Magnet dilepas (`SetMagnet(false)`).
    9. Scaffolding / conveyor mulai bergerak membawa rumah maju menyusuri lintasan pabrik.
    10. Derek mengangkat spreader dan bergerak mundur kembali ke posisi asalnya di atas meja kerja (standby).

---

## MATRIKS VERIFIKASI & ACCEPTANCE CRITERIA
1. **Zero Console Errors:** Bebas compiler warning & error (`dotnet build` sukses 0 error).
2. **Zero Allocation in Update:** Tidak ada `GetComponent`, `Find`, atau string formatting di dalam Update loop.
3. **Co-Op Split-Screen Independen:** Poly dan Olly dapat melipat jaring masing-masing secara simultan tanpa crosstalk tombol.
4. **Anti-Spam Bekerja:** Spam klik saat jarum di luar zona hijau langsung mengunci slider 1 detik dan mereset jarum ke ujung.
