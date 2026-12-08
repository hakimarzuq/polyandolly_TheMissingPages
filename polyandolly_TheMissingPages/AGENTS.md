# Repository Agent Rules (`polyandolly_TheMissingPages`)

Aturan wajib untuk seluruh agen yang bekerja di repositori ini:

1. **Standing Permissions**: Ikuti `.agents/rules/permissions.md`.
2. **Blender Live-Preview & Approval Gate (WAJIB)**: Ikuti `.agents/rules/blender-approval-gate.md`:
   - Setiap penggunaan **Blender MCP** atau **`F:\blender\4.5\blender.exe`** wajib membuka jendela Blender GUI yang menampilkan `.blend` hasil kerja agen agar user dapat menginspeksi dan mengedit sendiri.
   - **Dilarang keras** mengekspor `.fbx`/`.glb` ke `Assets/` maupun memakai/mengintegrasikan model ke Unity sebelum user membalas **"oke"** atau **"approve"**.
   - Setelah user menyetujui (**"oke"** / **"approve"**), ekspor langsung dari `.blend` terbaru milik user memakai `Tools/Blender/export_blend_to_fbx.py` (jangan timpa hasil edit manual user dengan menjalankan ulang `gen_*.py` kecuali diminta).
3. **Master Level Design Context (Level 1–5) (WAJIB)**: Ikuti `.agents/rules/level-design-context.md` dan baca `Docs/LEVEL_DESIGN_CONTEXT.md` untuk menjaga konsistensi alur geografis (`Langit Rendah → Lembah Hijau → Ngarai Gurun → Dataran Tinggi Berkabut → Benteng Awan`), transisi antar-chapter, serta mekanik/kurikulum matematika masing-masing chapter (`SC_Chapter1..5-Revisi.unity`).
