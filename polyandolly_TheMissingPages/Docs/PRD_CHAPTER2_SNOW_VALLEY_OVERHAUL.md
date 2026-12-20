# PRD — Perombakan Total Chapter 2: Snowy Paper Valley (`90°` Orthogonal Edition)

> **Status:** Disetujui & Dalam Eksekusi (`v1.2` · `2026-12-18`)  
> **Backup Aman:** Branch `backup/pre_ch2_major_changes_20261218` · Tag `backup-ch2-pre-major-changes-20261218` (`e6bb5d7`)  
> **Scene:** `Assets/Scenes/SC_Chapter2-Revisi.unity` · **Koordinat Induk:** `Chapter2GridSymmetry.cs`

---

## Keputusan Desain Terkunci (*Decision Log*)

| ID | Tanggal | Keputusan Final |
|---|---|---|
| **D-001** | `2026-12-18` | **Pintu Masuk Portal-ke-Portal:** `Ch2_IntroGlider_Vehicle` & `SkyDropPodIntro` dihapus; awal Chapter 2 memakai `ArrivalPortal_FromCh1` (`PF_PortalArrival_Snow_Ch2.prefab`) sehingga portal akhir Chapter 1 langsung tembus ke portal awal Chapter 2. |
| **D-002** | `2026-12-18` | **Lintasan Coaster `90°` Lurus:** Ke-3 Fase *Capsule Coaster* (`Fase 1 Kubus/Balok/Tabung`, `Fase 2 Bola/Kerucut/Limas + StudyCircle`, `Fase 3 Dual QA`) berjalan lurus sejajar sumbu dunia (`+X`, `-X`, `+Z`) di atas Wooden Trestle Bridge. |
| **D-003** | `2026-12-18` | **Panjang Setara Chapter 1 & 3 + Profil Elevasi (`v1.2`):** Rute `90°` S-Curve penuh (`3.492,0 m` jarak efektif: ~`2.096 m` jelajah darat + `1.252 m` Coaster 3 fase; ±8–12 menit) dengan elevasi `Y = 14m -> 20m -> 4m -> 2m (Lembah Sungai Es) -> 26m (Snowball & Conduit) -> 24m (Coaster 3) -> 4m (Frost-Melt)` menyambung ke Ch. 3 (`Y = 4m`). |
| **D-004** | `2026-12-18` | **Material Opsi A (`100%` Solid Color URP/Lit):** Seluruh lantai salju, tebing berlipat (`-68 m`), dan *props* menggunakan `Universal Render Pipeline/Lit` Solid Color (*flat shading*), ditambah `PolyAndOlly/Ch2_WindSwayLit` pada kanopi & kain. |
| **D-005** | `2026-12-18` | **Mekanik Salju Baru:** Menambahkan **`SlipperyIceZone` (Lantai Es Licin / *Ice Skating Floor*)** di Zona 1–2 dan **`RollingSnowballHazard` (Bola Salju Raksasa Menggelinding + 4 Pasang Ceruk Aman)** di Zona 3. |

---

## Metrik Karakter Terukur (`Poly_Player.prefab`, `Olly_Player.prefab`, `DynamicsManager.asset`)

- **Gravity:** `-9.81 m/s²` · **Walk / Sprint:** `3.0 / 5.0 m/s` (`Olly Telekinesis: 2.25 m/s`) · **Jump Buffer:** `0.20 s`
- **Poly:** `jumpForce = 5.0 m/s`, `doubleJumpForce = 3.2 m/s`, Size `1/3× / 1.0× / 1.5×`
- **Olly (*Bottleneck*):** `jumpForce = 4.5 m/s` (1× apex `1.03 m`, datar walk `2.75 m` / sprint `4.59 m`), `doubleJumpForce = 3.2 m/s`
- **Standar Grid `90°` (`0.7 × Reach`):**
  - Tinggi anak tangga aman: `0.35 m – 0.65 m` · Sudut tanjakan: `≤ 14°`
  - Celah wajib 1× jump: `2.0 m – 2.6 m` · Celah 2× jump: `3.4 m – 4.6 m`
  - Lebar koridor standar: `12.0 m` (`hw = 6.0 m`), ketat `8.4–10.0 m`, Plaza belok `90°`: `24.0 m × 24.0 m` (`rx=12, rz=12`), Stasiun Coaster: `28–32 m × 24–36 m`.

---

## Peta Rute Ortogonal `90°` S-Curve

1. **Z0 (`Y=14m -> 20m -> 4m`, ~280 m)**: `ArrivalPortal_FromCh1` `(0,14,0)` -> `P0_Summit (0,16,66)` (Jump Gap) -> Ice Geyser ke `P0_Overlook (0,20,102)` -> `P0_Corner (88,20,102)` -> turun bertahap ke `P0_BendE (88,8,190)` -> `P_F1_Start (162,4,190)`.
2. **Stage Puzzle 1 (`+X 400 m, Y=4m`)**: `X = 176 -> 576, Z = 190` (`Kubus, Balok, Tabung`, 4 deret gerbang, `Capsule_Pod_Fase1`) -> `P_F1_End (590,4,190)`.
3. **Zona 1 (`+Z -> -X -> +Z, Y=4m -> 2m`, ~498 m)**: `Ch2_IceSkating_Z1` `64 m` (`X=590, Z=212..276`) -> Belok `-X` di `P_Adv1_C1 (590,4,296)` masuk **Goa Es `104 m` (`X=524..420`)** + celah `32 m` `OrigamiSnowTile` (`420..388`) -> `P_Adv1_CavernExit (376,2,296)` -> *Seesaw Gorge* -> *Geyser Gorge* -> turun ke `P_F2_Start (376,2,502)` (`PhaseStudyCircle_Fase2`).
4. **Stage Puzzle 2 (`-X 400 m, Y=2m`)**: `X = 362 -> -38, Z = 502` (`Bola, Kerucut, Limas`, *Gate Pass VFX*) -> `P_F2_End (-52,2,502)`.
5. **Zona 2 (`+Z -> +X -> +Z, Y=2m -> 12m`, ~500 m)**: Sungai Es Pocket (`Z=548..616` dengan *Sled Raft* lurus `+Z`) -> 3 *Pine Log Chasms* (`Z=636..718`) -> `P_Adv2_C1 (-52,3,730)` -> Belok `+X` -> `2× SlipperyIceZone` (`X=-38..-6 & 14..46`) mengapit `P_Adv2_Socket (4,3,730)` + Rotating Logs -> Drawbridge -> Tanjakan `Cryo Maze` `90 m` ke `P_Adv2_C2 (168,12,730)` -> `P_Adv3_C1 (168,12,808)`.
6. **Zona 3 (`-X -> +Z -> +X, Y=12m -> 28m`, ~502 m)**: Crosswind & *Sequence Drawbridge* (`X=122..106`) -> Tanjakan `-X` **`112 m` (`X=52..-60, Z=808`)** dengan **`RollingSnowballHazard` + 4 Pasang Ceruk Aman** -> `P_Adv3_C2 (-72,26,808)` -> Twin Parallel Conduit West (`X=-80`, `BarrierGate 878..892`) & East (`X=-64`) -> `P_Adv3_Turbin (-72,26,942)` -> lemparan angin `+X` `42 m` ke `P_Adv3_CliffApproach (-4,28,942)` -> `P_F3_Start (96,24,942)`.
7. **Stage Puzzle 3 (`+Z 460 m, Y=24m -> 18m`)**: Twin QA Coaster (`X=88 & X=104`, `Z=960..1420`, 4 set Q&A `Ch2_IceAnswerBarrier` Voronoi shatter) -> `P_F3_End (96,18,1432)`.
8. **Zona 4 (`+Z, Y=18m -> 4m`, ~316 m)**: `P_Adv4_ForkStart (96,16,1488)` -> Y-Fork Co-op `148 m` (`X=85 Poly` & `X=107 Olly`) -> `P_Adv4_Merge (96,8,1660)` -> tanjakan turun `60 m` ke dek *Frost-Melt* `Y=4m` (`SnowWhite -> SandstoneLight`) -> Mr. Kalkulator Penutup -> **`Portal_To_Chapter3` `(96,4,1750)`** (1-pemain, tegak, tanpa label status).
