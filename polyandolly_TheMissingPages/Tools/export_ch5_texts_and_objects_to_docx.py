"""Generate a clean, well-formatted Microsoft Word (.docx) master audit & manual-polish sheet
containing ALL texts AND a complete 3D object map from Chapter 5 Revisi (SC_Chapter5-Revisi.unity):
- 3 NPC dialogues (NPC_Bagas_1, NPC_Dedi_2, NPC_Surya_3)
- 3 Blueprint Chalkboards (all states: Locked, Stage 1, Stage 2, Hints, Praise, Wrong)
- Field Stakes, Keypad Labels, and Randomized Preset Tables (Set A / B / C)
- Vacuum Co-op HUD Banners, Station Prompts, Slam Switch Prompts, & Magic Paper Prompt
- Ending Cutscene Captions & Victory Screen UI
- Complete 3D Scene Object Hierarchy Map with world positions & manual-polish guidance

Zero external dependencies: builds valid OOXML via Python stdlib (zipfile + ElementTree).
"""

import argparse
import os
import shutil
import zipfile
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

DEFAULT_OUTPUT = r"F:\ollypolychat\Chapter5_Revisi_Daftar_Tulisan_Dan_Objek.docx"
REPO_BACKUP_OUTPUT = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "Chapter5_Revisi_Daftar_Tulisan_Dan_Objek.docx",
)

CONTENT_TYPES_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
</Types>
"""

RELS_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>
"""

DOCUMENT_RELS_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
</Relationships>
"""

STYLES_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:docDefaults>
    <w:rPrDefault>
      <w:rPr>
        <w:rFonts w:ascii="Calibri" w:hAnsi="Calibri" w:cs="Calibri"/>
        <w:sz w:val="20"/>
        <w:szCs w:val="20"/>
        <w:color w:val="1F2937"/>
      </w:rPr>
    </w:rPrDefault>
    <w:pPrDefault>
      <w:pPr>
        <w:spacing w:after="100" w:line="260" w:lineRule="auto"/>
      </w:pPr>
    </w:pPrDefault>
  </w:docDefaults>
  <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
    <w:name w:val="Normal"/>
  </w:style>
  <w:style w:type="paragraph" w:styleId="Heading1">
    <w:name w:val="heading 1"/>
    <w:basedOn w:val="Normal"/>
    <w:pPr>
      <w:keepNext/>
      <w:spacing w:before="280" w:after="100"/>
      <w:pBdr>
        <w:bottom w:val="single" w:sz="12" w:space="4" w:color="1B4F72"/>
      </w:pBdr>
    </w:pPr>
    <w:rPr>
      <w:b/>
      <w:color w:val="1B4F72"/>
      <w:sz w:val="30"/>
      <w:szCs w:val="30"/>
    </w:rPr>
  </w:style>
  <w:style w:type="paragraph" w:styleId="Heading2">
    <w:name w:val="heading 2"/>
    <w:basedOn w:val="Normal"/>
    <w:pPr>
      <w:keepNext/>
      <w:spacing w:before="200" w:after="80"/>
    </w:pPr>
    <w:rPr>
      <w:b/>
      <w:color w:val="21618C"/>
      <w:sz w:val="24"/>
      <w:szCs w:val="24"/>
    </w:rPr>
  </w:style>
</w:styles>
"""


def make_runs_xml(text, bold=False, italic=False, color=None, size=None):
    lines = text.split("\n")
    parts = []
    rpr = []
    if bold:
        rpr.append("<w:b/>")
    if italic:
        rpr.append("<w:i/>")
    if color:
        rpr.append(f'<w:color w:val="{color}"/>')
    if size:
        rpr.append(f'<w:sz w:val="{size}"/><w:szCs w:val="{size}"/>')
    rpr_xml = f"<w:rPr>{''.join(rpr)}</w:rPr>" if rpr else ""

    for idx, line in enumerate(lines):
        if idx > 0:
            parts.append("<w:r><w:br/></w:r>")
        parts.append(f'<w:r>{rpr_xml}<w:t xml:space="preserve">{escape(line)}</w:t></w:r>')
    return "".join(parts)


def make_paragraph(text, style=None, bold=False, italic=False, color=None, size=None, shading=None, space_after=80, align=None):
    ppr = []
    if style:
        ppr.append(f'<w:pStyle w:val="{style}"/>')
    if align:
        ppr.append(f'<w:jc w:val="{align}"/>')
    if shading:
        ppr.append(f'<w:shd w:val="clear" w:color="auto" w:fill="{shading}"/>')
    if space_after is not None:
        ppr.append(f'<w:spacing w:after="{space_after}" w:line="250" w:lineRule="auto"/>')
    ppr_xml = f"<w:pPr>{''.join(ppr)}</w:pPr>" if ppr else ""
    runs_xml = make_runs_xml(text, bold=bold, italic=italic, color=color, size=size)
    return f"<w:p>{ppr_xml}{runs_xml}</w:p>"


def make_callout(title, bullets, bg_hex="FEF5E7", border_hex="D35400", title_hex="922B21"):
    paras = [make_paragraph(title, bold=True, color=title_hex, size=22, space_after=60)]
    for b in bullets:
        paras.append(make_paragraph(f"• {b}", color="334155", size=19, space_after=50))
    cell_xml = f"""
    <w:tc>
      <w:tcPr>
        <w:tcW w:w="15398" w:type="dxa"/>
        <w:shd w:val="clear" w:color="auto" w:fill="{bg_hex}"/>
        <w:tcMar>
          <w:top w:w="120" w:type="dxa"/><w:left w:w="180" w:type="dxa"/>
          <w:bottom w:w="120" w:type="dxa"/><w:right w:w="180" w:type="dxa"/>
        </w:tcMar>
      </w:tcPr>
      {''.join(paras)}
    </w:tc>"""
    return f"""
    <w:tbl>
      <w:tblPr>
        <w:tblW w:w="15398" w:type="dxa"/>
        <w:tblLayout w:type="fixed"/>
        <w:tblBorders>
          <w:top w:val="single" w:sz="6" w:space="0" w:color="{border_hex}"/>
          <w:left w:val="single" w:sz="24" w:space="0" w:color="{border_hex}"/>
          <w:bottom w:val="single" w:sz="6" w:space="0" w:color="{border_hex}"/>
          <w:right w:val="single" w:sz="6" w:space="0" w:color="{border_hex}"/>
        </w:tblBorders>
      </w:tblPr>
      <w:tblGrid><w:gridCol w:w="15398"/></w:tblGrid>
      <w:tr><w:trPr><w:cantSplit/></w:trPr>{cell_xml}</w:tr>
    </w:tbl>"""


def make_table(headers, rows, col_widths):
    # Total width on Landscape A4 (16838 - 2*720) = 15398 dxa
    grid_cols = "".join(f'<w:gridCol w:w="{w}"/>' for w in col_widths)
    tbl_xml = [
        f"""<w:tbl>
      <w:tblPr>
        <w:tblW w:w="{sum(col_widths)}" w:type="dxa"/>
        <w:tblLayout w:type="fixed"/>
        <w:tblBorders>
          <w:top w:val="single" w:sz="8" w:space="0" w:color="5D6D7E"/>
          <w:left w:val="single" w:sz="8" w:space="0" w:color="5D6D7E"/>
          <w:bottom w:val="single" w:sz="8" w:space="0" w:color="5D6D7E"/>
          <w:right w:val="single" w:sz="8" w:space="0" w:color="5D6D7E"/>
          <w:insideH w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>
          <w:insideV w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>
        </w:tblBorders>
        <w:tblCellMar>
          <w:top w:w="85" w:type="dxa"/><w:left w:w="115" w:type="dxa"/>
          <w:bottom w:w="85" w:type="dxa"/><w:right w:w="115" w:type="dxa"/>
        </w:tblCellMar>
      </w:tblPr>
      <w:tblGrid>{grid_cols}</w:tblGrid>"""
    ]

    # Header row
    h_cells = []
    for i, h in enumerate(headers):
        h_cells.append(
            f'<w:tc><w:tcPr><w:tcW w:w="{col_widths[i]}" w:type="dxa"/><w:shd w:val="clear" w:color="auto" w:fill="1B4F72"/></w:tcPr>'
            + make_paragraph(h, bold=True, color="FFFFFF", size=19, space_after=40)
            + "</w:tc>"
        )
    tbl_xml.append(f'<w:tr><w:trPr><w:tblHeader/><w:cantSplit/></w:trPr>{"".join(h_cells)}</w:tr>')

    # Data rows
    for r_idx, row in enumerate(rows):
        highlight_flag = False
        if len(row) > len(headers):
            highlight_flag = bool(row[-1])
            cells_data = row[:-1]
        else:
            cells_data = row

        bg = "FEF9E7" if highlight_flag else ("FFFFFF" if r_idx % 2 == 0 else "F8FAFC")
        r_cells = []
        for c_idx, cell_val in enumerate(cells_data):
            is_first = (c_idx == 0)
            txt_color = "922B21" if (highlight_flag and c_idx == 1) else ("0F172A" if is_first else "1F2937")
            p_xml = make_paragraph(
                cell_val,
                bold=is_first,
                color=txt_color,
                size=18,
                space_after=40,
            )
            r_cells.append(
                f'<w:tc><w:tcPr><w:tcW w:w="{col_widths[c_idx]}" w:type="dxa"/><w:shd w:val="clear" w:color="auto" w:fill="{bg}"/></w:tcPr>{p_xml}</w:tc>'
            )
        tbl_xml.append(f'<w:tr><w:trPr><w:cantSplit/></w:trPr>{"".join(r_cells)}</w:tr>')

    tbl_xml.append("</w:tbl>")
    return "".join(tbl_xml)


def build_document_xml():
    cols_4 = [2600, 4800, 4000, 3998]  # Sum = 15398
    cols_4_obj = [3000, 2200, 3600, 6598]  # Sum = 15398
    cols_3 = [3100, 6200, 6098]        # Sum = 15398

    body = []

    # Document Header
    body.append(make_paragraph(
        "AUDIT & LEMBAR PERAPIAN SELURUH TULISAN + PETA OBJEK — CHAPTER 5 REVISI",
        bold=True, color="154360", size=34, space_after=60,
    ))
    body.append(make_paragraph(
        "Scene: Assets/Scenes/SC_Chapter5-Revisi.unity  |  "
        "Skrip: Chapter5PhaseInstance.cs, Chapter5SolidPlot.cs, Chapter5VacuumController.cs, Chapter5VacuumSlamSwitch.cs, TheMissingPagesItem.cs, VictoryEndingManager.cs\n"
        "Cara Menggunakan: Anda bisa mengedit teks/objek LANGSUNG di Unity (via Tools > Chapter5 > Inspect & Polish Mode & Inspector), "
        "ATAU isi kolom 'Revisi / Catatan Anda' di dokumen ini lalu kirimkan kembali ke agen untuk diterapkan otomatis tanpa mengubah edit manual posisi objek Anda!",
        italic=True, color="475569", size=18, space_after=140,
    ))

    # Callout 1: Panduan Aman Edit Manual di Unity
    body.append(make_callout(
        "PANDUAN CEPAT PERAPIAN MANUAL DI UNITY (ANTI-RUSAK PLAY MODE)",
        [
            "Buka menu Unity: Tools > Chapter5 > Inspect & Polish Mode untuk menampilkan/menyembunyikan seluruh bangunan jadi, papan tulis aktif, kabel daya, efek vacuum, pose selang 16-bone, dan Buku Raksasa Ending.",
            "Semua objek aman dibiarkan tampil di Edit Mode & di-save (Ctrl+S): saat Play Mode dijalankan, sistem otomatis mereset kembali 3 plot ke wireframe, 3 papan tulis ke terkunci, kabel ke unpowered, pose selang ke lantai, dan Buku Raksasa ke tersembunyi.",
            "PENTING: Setelah Anda mulai memindahkan/merapikan posisi, rotasi, atau skala objek secara manual di SC_Chapter5-Revisi.unity, JANGAN klik menu lama 'Tools > Chapter5 > Build All Chapter 5 Revisi' (menu tersebut membangun ulang scene dari nol).",
            "Seluruh tulisan papan tulis, HUD Vacuum, tombol Slam, dan layar Tamat kini juga sudah diekspos ke Unity Inspector (klik objek Phase_1..3_Manager, Finale_CardboardVacuum, Vacuum_PowerSlamButton_Host, Sobekan_Kertas_Keramat, atau Finale_Vacuum_And_GiantTree).",
        ],
        bg_hex="EBF5FB", border_hex="1B4F72", title_hex="154360",
    ))
    body.append(make_paragraph("", space_after=80))

    # Callout 2: Audit Findings
    body.append(make_callout(
        "TEMUAN AWAL TULISAN YANG LAYAK DIPERHATIKAN (3 POIN)",
        [
            "Istilah Tidak Seragam (Kertas): Dialog NPC_Bagas_1 (Halaman 1) masih menulis 'Sobekan Kertas Keramat', sedangkan NPC_Surya_3, HUD Vacuum, Tombol Slam, Kertas, dan Layar Tamat memakai istilah 'Kertas Ajaib'. Disarankan menyamakan menjadi 'Kertas Ajaib'.",
            "Halaman 3 NPC_Surya_3 Cukup Panjang (~355 karakter): Menggabungkan rumus Volume Tabung + aliran daya kabel + Dash Kebawah tombol ON/OFF + kendali P1 Slider & P2 Naik Selang dalam satu halaman. Dapat dipecah menjadi 2 halaman singkat bila terasa padat di layar.",
            "Konsistensi Label Awal Slam Switch (Sudah Dirapikan): Sebelumnya Awake() mengisi 'Aktifkan Kincir Dulu' lalu langsung ditimpa 'Butuh Daya Kincir' di Start(). Kini sudah disatukan via field Inspector 'Prompt Unpowered'.",
        ],
    ))
    body.append(make_paragraph("", space_after=100))

    # =========================================================================
    # BAGIAN 1: DIALOG 3 NPC PENJAGA PULAU
    # =========================================================================
    body.append(make_paragraph("1. Dialog 3 NPC Penjaga Pulau (TutorialNpc — Dapat Diedit Langsung di Inspector NPC)", style="Heading1"))
    npc_rows = [
        [
            "Pulau 1 — NPC_Bagas_1\nNama NPC (npcTitle)\nLokasi: (-5.0, 0.0, 16.5)",
            "Pak Petugas Bagas",
            "Juga tertulis di Phase_1_Manager > Npc Display Name (dipakai di teks papan tulis terkunci).",
            "",
        ],
        [
            "NPC_Bagas_1\nHalaman 1",
            "Selamat datang di Pos Kaki Bukit Kincir Angin, Poly dan Olly! Sebelum mendaki ke puncak mengejar Sobekan Kertas Keramat, kita perlu mengirim kabar ke warga desa memakai merpati pos.",
            "TEMUAN: Tertulis 'Sobekan Kertas Keramat' (di Pulau 3 memakai 'Kertas Ajaib'). Mau disamakan jadi 'Kertas Ajaib'?",
            "",
            True,
        ],
        [
            "NPC_Bagas_1\nHalaman 2",
            "Rumah Merpati Kubus di samping belum dirakit! Cek patok panjang rusuk (s) di balik platform kayu, lalu hitung luas permukaan seluruh sisi kubus:\n\nLp = 6 × s²\nKetik jawabannya di kertas keypad lalu injak ENTER.",
            "Jelas & sesuai mekanik Pulau 1 Tahap 1 (Luas Permukaan Kubus).",
            "",
        ],
        [
            "NPC_Bagas_1\nHalaman 3",
            "Setelah dinding rumah merpati terlipat tegak dan kaca depannya terpasang, hitung volume ruang di dalamnya agar kita bisa menyiapkan sarang jerami dan menerbangkan merpati pos:\n\nV = s³",
            "Jelas & sesuai mekanik Pulau 1 Tahap 2 (Volume Kubus).",
            "",
        ],
        [
            "Pulau 2 — NPC_Dedi_2\nNama NPC (npcTitle)\nLokasi: (58.0, 0.0, 17.5)",
            "Pak Penjelajah Dedi",
            "Juga tertulis di Phase_2_Manager > Npc Display Name.",
            "",
        ],
        [
            "NPC_Dedi_2\nHalaman 1",
            "Selamat datang di Lereng Berangin, Poly dan Olly! Angin di atas sini kencang sekali, kita harus mendirikan Tenda Kemah Penjelajah berbentuk Prisma Segitiga sebelum naik ke puncak!",
            "Pengantar Pulau 2 (Tenda Prisma Segitiga).",
            "",
        ],
        [
            "NPC_Dedi_2\nHalaman 2",
            "Pertama, cek patok alas segitiga (a), tiang tinggi segitiga (t△), dan patok panjang tenda (tp) di sekeliling tapak. Hitung volume ruang tenda untuk merakit kerangka kayu dan menata semua perbekalan:\n\nV = (½ × a × t△) × tp",
            "Sesuai urutan Pulau 2 (Tahap 1 = Volume dulu -> Kerangka + Isi).",
            "",
        ],
        [
            "NPC_Dedi_2\nHalaman 3",
            "Setelah kerangka berdiri, lihat juga pita ukur sisi miring atap (s). Hitung total luas kain terpal yang membungkus tenda agar tenda aman dari angin kencang:\n\nLp = (2 × L alas) + (K alas × tp)",
            "Sesuai urutan Pulau 2 (Tahap 2 = Luas Permukaan -> Terpal + Pasak + Bendera).",
            "",
        ],
        [
            "Pulau 3 — NPC_Surya_3\nNama NPC (npcTitle)\nLokasi: (124.8, 2.4, 9.5)",
            "Pak Kepala Kincir Surya",
            "Juga tertulis di Phase_3_Manager > Npc Display Name.",
            "",
        ],
        [
            "NPC_Surya_3\nHalaman 1",
            "Kalian sudah tiba di puncak Bukit Kincir Utama! Lihat ke belakang sana — Kertas Ajaib terakhir tersangkut tinggi di puncak Pohon Raksasa!",
            "Memperkenalkan Pohon Raksasa & Kertas Ajaib di Pulau 3.",
            "",
        ],
        [
            "NPC_Surya_3\nHalaman 2",
            "Untuk menyalakan Mesin Vacuum Kardus yang tersambung kabel ke menara ini, kita harus membangun Menara Kincir Utama berbentuk Tabung. Cek jari-jari (r) di lantai fondasi dan tinggi menara (t) pada perancah, lalu hitung luas permukaannya (π = 22/7):\n\nLp = 2 × π × r × (r + t)",
            "Sesuai Pulau 3 Tahap 1 (Luas Permukaan Tabung).",
            "",
        ],
        [
            "NPC_Surya_3\nHalaman 3",
            "Setelah dinding menara terpasang, hitung volume tabung (V = π × r² × t) untuk merakit roda gigi & mengalirkan daya lewat kabel ke Mesin Vacuum! Lalu Dash Kebawah tombol merah ON/OFF, P1 geser slider naik/turun & P2 naik selang belok kiri/kanan untuk menyedot dedaunan dan Kertas Ajaib!",
            "TEMUAN: Teks cukup panjang (~355 karakter). Pertimbangkan memecah menjadi Halaman 3 (Volume & Kabel) + Halaman 4 (Cara Pakai Mesin Vacuum Co-op).",
            "",
            True,
        ],
    ]
    body.append(make_table(
        ["Objek / Halaman", "Teks Saat Ini di Game", "Catatan / Audit", "Revisi / Catatan Anda"],
        npc_rows,
        cols_4,
    ))
    body.append(make_paragraph("", space_after=100))

    # =========================================================================
    # BAGIAN 2: SELURUH TULISAN PAPAN TULIS PULAU 1 - 3
    # =========================================================================
    body.append(make_paragraph("2. Seluruh Tulisan Papan Tulis Pulau 1–3 (Chalkboard_Phase1..3 & Phase_1..3_Manager)", style="Heading1"))
    body.append(make_paragraph(
        "Catatan Inspector: Semua teks di bawah ini kini dapat di-override langsung di Inspector komponen Chapter5PhaseInstance "
        "(pada Phase_1_Manager, Phase_2_Manager, Phase_3_Manager di bawah Chapter5_Managers) tanpa menyentuh C#.",
        italic=True, color="475569", size=18, space_after=80,
    ))
    board_rows = [
        [
            "Semua Pulau\nPetunjuk Keypad\n(customKeypadHint)",
            "Injak angka 0-9 di kertas keypad, HAPUS untuk menghapus 1 digit, dan ENTER untuk memeriksa jawaban.",
            "Tampil di bagian bawah (FeedbackText) saat soal aktif. Istilah HAPUS & ENTER sudah konsisten dengan ubin fisik.",
            "",
        ],
        [
            "Semua Pulau\nFeedback Salah\n(customWrongFeedback)",
            "Jawabanmu kurang tepat! Kotak jawaban di-reset kosong, ayo hitung ulang!",
            "Tampil bersama ikon silang merah 3D saat jawaban salah.",
            "",
        ],
        [
            "Pulau 1 — Kubus\nState Terkunci",
            "Header: Rumah Merpati Pos\nFormula: Terkunci\nFeedback: Bicara dengan Pak Petugas Bagas terlebih dulu!",
            "Tampil sebelum berbicara dengan NPC_Bagas_1.",
            "",
        ],
        [
            "Pulau 1 — Kubus\nTahap 1 (Luas Permukaan)",
            "Header: Hitung luas permukaan rumah merpati!\nFormula:\nLp = 6 × s²\ns = rusuk\nJawaban: ... m²",
            "Blueprint: jaring-jaring kubus + kubus 3D mini (Tex_Ch5_Bp_Cube_1.png).",
            "",
        ],
        [
            "Pulau 1 — Kubus\nPujian Tahap 1 Benar",
            "Formula: Benar! [angka] m²\nFeedback: Benar! Keenam sisi kardus melipat membentuk Rumah Merpati Kubus!",
            "Tampil saat animasi lipat 6 sisi Rumah Merpati berjalan.",
            "",
        ],
        [
            "Pulau 1 — Kubus\nTahap 2 (Volume)",
            "Header: Hitung volume rumah merpati!\nFormula:\nV = s³\n(s × s × s)\nJawaban: ... m³",
            "Blueprint: kubus 3D terisi (Tex_Ch5_Bp_Cube_2.png).",
            "",
        ],
        [
            "Pulau 1 — Kubus\nPujian Tahap 2 Benar",
            "Formula: Benar! [angka] m³\nFeedback: Benar! Sarang jerami & merpati origami terisi penuh, ayo lanjut jelajahi Pulau 2!",
            "Tampil saat sarang & kawanan merpati origami muncul dan terbang.",
            "",
        ],
        [
            "Pulau 2 — Prisma\nState Terkunci",
            "Header: Tenda Kemah Penjelajah\nFormula: Terkunci\nFeedback: Bicara dengan Pak Penjelajah Dedi terlebih dulu!",
            "Tampil sebelum berbicara dengan NPC_Dedi_2.",
            "",
        ],
        [
            "Pulau 2 — Prisma\nTahap 1 (Volume — Terbalik!)",
            "Header: Hitung volume ruang tenda!\nFormula:\nV = (½ × a × t△) × tp\nKerangka & Isi Tenda\nJawaban: ... m³",
            "Blueprint: prisma segitiga 3D (Tex_Ch5_Bp_Prism_1.png). Urutan Pulau 2 memang Volume dulu.",
            "",
        ],
        [
            "Pulau 2 — Prisma\nPujian Tahap 1 Benar",
            "Formula: Benar! [angka] m³\nFeedback: Benar! Kerangka kayu tenda dan seluruh perbekalan di dalamnya segera muncul!",
            "Tampil saat kerangka kayu + karpet/matras/lentera/peti muncul.",
            "",
        ],
        [
            "Pulau 2 — Prisma\nTahap 2 (Luas Permukaan)",
            "Header: Hitung luas kain terpal tenda!\nFormula:\nLp = (2 × L alas) + (K alas × tp)\nL alas = ½×a×t△ | K alas = a+s+s\nJawaban: ... m²",
            "Blueprint: jaring-jaring prisma segitiga (Tex_Ch5_Bp_Prism_2.png).",
            "",
        ],
        [
            "Pulau 2 — Prisma\nPujian Tahap 2 Benar",
            "Formula: Benar! [angka] m²\nFeedback: Benar! Kain terpal membungkus tenda dan bendera berkibar gagah melawan angin!",
            "Tampil saat terpal turun + pasak + bendera berkibar.",
            "",
        ],
        [
            "Pulau 3 — Tabung\nState Terkunci",
            "Header: Menara Kincir Utama\nFormula: Terkunci\nFeedback: Bicara dengan Pak Kepala Kincir Surya terlebih dulu!",
            "Tampil sebelum berbicara dengan NPC_Surya_3.",
            "",
        ],
        [
            "Pulau 3 — Tabung\nTahap 1 (Luas Permukaan)",
            "Header: Hitung luas permukaan menara!\nFormula:\nLp = 2 × π × r × (r + t)\nπ = 22/7\nJawaban: ... m²",
            "Blueprint: jaring-jaring tabung (Tex_Ch5_Bp_Cylinder_1.png). Pecahan 22/7 tampil bertingkat (stacked).",
            "",
        ],
        [
            "Pulau 3 — Tabung\nPujian Tahap 1 Benar",
            "Formula: Benar! [angka] m²\nFeedback: Benar! Dinding menara kincir dan jendela mika transparan segera dibangun!",
            "Tampil saat dinding menara & jendela akrilik dibangun.",
            "",
        ],
        [
            "Pulau 3 — Tabung\nTahap 2 (Volume)",
            "Header: Hitung volume menara kincir!\nFormula:\nV = π × r² × t\nπ = 22/7\nJawaban: ... m³",
            "Blueprint: tabung 3D terisi penuh (Tex_Ch5_Bp_Cylinder_2.png).",
            "",
        ],
        [
            "Pulau 3 — Tabung\nPujian Tahap 2 Benar",
            "Formula: Benar! [angka] m³\nFeedback: Benar! Mesin roda gigi terakit, baling-baling berputar kencang, dan daya mengalir lewat kabel ke Mesin Vacuum!",
            "Tampil saat 8 roda gigi + baling-baling berputar & daya mengalir di kabel.",
            "",
        ],
    ]
    body.append(make_table(
        ["Pulau & Status Papan", "Teks Saat Ini di Game", "Catatan / Konteks Visual", "Revisi / Catatan Anda"],
        board_rows,
        cols_4,
    ))
    body.append(make_paragraph("", space_after=100))

    # =========================================================================
    # BAGIAN 3: PATOK UKURAN LAPANGAN, KEYPAD & PRESET SOAL (SET A/B/C)
    # =========================================================================
    body.append(make_paragraph("3. Patok Ukuran Lapangan 3D, Ubin Keypad & Tabel Preset Soal (Set A / B / C)", style="Heading1"))
    stake_rows = [
        [
            "Pulau 1 — Kubus\nPatok & 3 Preset Acak",
            "Patok Stake_Rusuk_S:\n  s = [4 / 5 / 7] m\n\n• Set A: s = 4 m  ->  Lp = 96 m²  |  V = 64 m³\n• Set B: s = 5 m  ->  Lp = 150 m²  |  V = 125 m³\n• Set C: s = 7 m  ->  Lp = 294 m²  |  V = 343 m³",
            "",
        ],
        [
            "Pulau 2 — Prisma Segitiga\n4 Patok & 3 Preset Acak",
            "Patok Stake_Alas_A: Alas (a) [6 / 6 / 8] m\nPatok Stake_TinggiSegitiga_T: Tinggi (t△) [4 / 4 / 3] m\nPatok Stake_SisiMiring_S: Sisi Miring (s) [5 / 5 / 5] m\nPatok Stake_PanjangTenda_Tp: Panjang (tp) [5 / 8 / 6] m\n\n• Set A (6, 4, 5, tp=5):  V = 60 m³  |  Lp = 104 m²\n• Set B (6, 4, 5, tp=8):  V = 96 m³  |  Lp = 152 m²\n• Set C (8, 3, 5, tp=6):  V = 72 m³  |  Lp = 132 m²",
            "",
        ],
        [
            "Pulau 3 — Tabung Silo\n2 Patok & 3 Preset Acak\n(π = 22/7)",
            "Patok Stake_JariJari_R (2 sisi): Jari-jari (r) 7 m\nPatok Stake_TinggiMenara_T (2 sisi, di perancah): Tinggi Menara (t) [3 / 8 / 10] m\n\n• Set A (r=7, t=3):   Lp = 440 m²  |  V = 462 m³\n• Set B (r=7, t=8):   Lp = 660 m²  |  V = 1232 m³\n• Set C (r=7, t=10):  Lp = 748 m²  |  V = 1540 m³",
            "",
        ],
        [
            "Kertas Keypad Lantai\nPaperGrid_Phase1..3",
            "Baris 1:  1  |  2  |  3\nBaris 2:  4  |  5  |  6\nBaris 3:  7  |  8  |  9\nBaris 4:  HAPUS  |  0  |  ENTER",
            "",
        ],
    ]
    body.append(make_table(
        ["Area & Komponen", "Format Teks & Nilai Preset Saat Ini", "Revisi / Catatan Anda"],
        stake_rows,
        cols_3,
    ))
    body.append(make_paragraph("", space_after=100))

    # =========================================================================
    # BAGIAN 4: TEKS KLIMAKS VACUUM CO-OP, TOMBOL SLAM & KERTAS AJAIB
    # =========================================================================
    body.append(make_paragraph("4. Teks HUD Klimaks Vacuum Co-op, Tombol Dash Kebawah & Kertas Ajaib (Editable di Inspector)", style="Heading1"))
    vac_rows = [
        [
            "Finale_CardboardVacuum\nPrompt Stasiun P1\n(p1StationPrompt)",
            "Kendali Naik/Turun (P1)",
            "Muncul di atas balok geser P1 saat Vacuum sudah bertenaga.",
            "",
        ],
        [
            "Finale_CardboardVacuum\nPrompt Stasiun P2\n(p2StationPrompt)",
            "Naik Selang Kiri/Kanan (P2)",
            "Muncul di atas kursi P2_RideSeat di ujung selang Vacuum.",
            "",
        ],
        [
            "Finale_CardboardVacuum\nBanner HUD: Unpowered\n(bannerUnpowered)",
            "KLIMAKS PULAU 3: Selesaikan Menara Kincir Utama untuk mengalirkan daya ke Mesin Vacuum!",
            "Banner atas saat pemain berada di Pulau 3 sebelum Menara Kincir selesai.",
            "",
        ],
        [
            "Finale_CardboardVacuum\nBanner HUD: PoweredOff\n(bannerPoweredOff)",
            "VACUUM BERTENAGA! Dash Kebawah tombol merah ON/OFF -> P1 Slider (Naik/Turun) & P2 Naik Selang (Kiri/Kanan)!",
            "Banner atas setelah kabel mengalirkan daya ke Vacuum.",
            "",
        ],
        [
            "Finale_CardboardVacuum\nBanner HUD: ActiveSuction\n(bannerActiveSuctionFormat)",
            "VACUUM MENYALA! Arahkan corong ke tajuk Pohon Raksasa — Daun tersedot: {0}/{1} — Sedot Kertas Ajaib!",
            "{0} = jumlah cluster daun tersedot, {1} = total cluster (12).",
            "",
        ],
        [
            "Finale_CardboardVacuum\nBanner HUD: PaperCaptured\n(bannerPaperCaptured)",
            "KERTAS AJAIB TERSEDOT! Dash Kebawah tombol ON/OFF sekarang untuk mematikan Vacuum & mengeluarkan Kertas Ajaib!",
            "Banner atas begitu Kertas Ajaib berhasil tersedot masuk ke dalam Vacuum.",
            "",
        ],
        [
            "Finale_CardboardVacuum\nBanner HUD: PaperEjected\n(bannerPaperEjected)",
            "Kertas Ajaib keluar dari moncong Vacuum! Dekati & tekan Interact [E/F/X] untuk mengambilnya!",
            "Banner atas setelah Vacuum dimatikan & kertas meluncur keluar dari moncong depan.",
            "",
        ],
        [
            "Finale_CardboardVacuum\nBar Kontrol Bawah P1 & P2",
            "P1: [{0} — P1 Slider] Kiri/Kanan: Naik/Turun Selang | Interact: Turun\nP2: [{0} — P2 Selang] Kiri/Kanan: Belok Selang | Interact: Turun",
            "{0} otomatis diganti nama pemain (Poly / Olly) yang menempati stasiun.",
            "",
        ],
        [
            "Vacuum_PowerSlamButton_Host\nPrompt Tombol Slam (4 State)",
            "• Unpowered: Butuh Daya Kincir\n• PoweredOff: Dash Kebawah: Nyalakan Vacuum\n• ActiveSuction: Dash Kebawah: Matikan Vacuum\n• PaperCaptured: Dash Kebawah: Keluarkan Kertas!",
            "Editable di Inspector Chapter5VacuumSlamSwitch. Label awal Awake() sudah disamakan ke 'Butuh Daya Kincir'.",
            "",
        ],
        [
            "Vacuum_PowerSlamButton_Host\nPeringatan Jika Ditekan Awal\n(lockedHintMessage)",
            "Kabel belum dialiri tenaga! Selesaikan Menara Kincir Utama terlebih dulu.",
            "Muncul 3 detik di atas layar jika tombol di-slam sebelum Menara Kincir selesai.",
            "",
        ],
        [
            "Sobekan_Kertas_Keramat\nPrompt Interact Kertas\n(interactLabel)",
            "Ambil Kertas Ajaib",
            "Muncul saat Kertas Ajaib sudah mendarat di depan moncong Vacuum. Editable di TheMissingPagesItem.",
            "",
        ],
    ]
    body.append(make_table(
        ["Objek & Field Inspector", "Teks Saat Ini di Game", "Konteks Kemunculan", "Revisi / Catatan Anda"],
        vac_rows,
        cols_4,
    ))
    body.append(make_paragraph("", space_after=100))

    # =========================================================================
    # BAGIAN 5: CUTSCENE TAMAT & LAYAR KEMENANGAN (VictoryEndingManager)
    # =========================================================================
    body.append(make_paragraph("5. Teks Cutscene Tamat & Layar Kemenangan (Finale_Vacuum_And_GiantTree > VictoryEndingManager)", style="Heading1"))
    ending_rows = [
        [
            "Subtitle Cutscene — Beat 1\n(cutsceneCaptionBeat1)",
            "Kertas Ajaib terakhir melayang kembali menuju Buku Cerita The Missing Pages...",
            "Muncul di letterbox bawah saat Buku Raksasa muncul dan naik.",
            "",
        ],
        [
            "Subtitle Cutscene — Beat 2\n(cutsceneCaptionBeat2)",
            "Halaman terakhir menyatu! Seluruh kisah Poly & Olly kini utuh kembali!",
            "Muncul saat halaman emas berputar dan menyatu ke Buku Raksasa.",
            "",
        ],
        [
            "Judul Panel Tamat\n(victoryWindowTitle)",
            "POLY & OLLY — THE MISSING PAGES (TAMAT)",
            "Judul kotak utama layar kemenangan.",
            "",
        ],
        [
            "Headline Utama\n(victoryHeadline)",
            "SELAMAT! KERTAS AJAIB TERAKHIR TELAH MENYATU KEMBALI!",
            "Banner kuning terang di bagian atas panel tamat.",
            "",
        ],
        [
            "Daftar Rekap 5 Chapter\n(victoryRecapBody)",
            "• Chapter 1: Jembatan Kaca & Pengenalan Bangun Datar\n"
            "• Chapter 2: Wahana Kapsul & Sifat-Sifat Bangun Datar\n"
            "• Chapter 3: Jaring-Jaring Bangun Ruang & Pabrik Konstruksi\n"
            "• Chapter 4: Keliling dan Luas Kebun, Sumur, & Kolam Ikan Desa\n"
            "• Chapter 5: Luas Permukaan & Volume + Klimaks Vacuum Co-op Pohon Raksasa",
            "Pastikan seluruh judul Chapter 1–5 sudah sesuai dengan versi final game Anda.",
            "",
        ],
        [
            "Kotak Penutup\n(victoryClosingBox)",
            "Buku The Missing Pages kini telah utuh kembali berkat kerja sama\nPoly dan Olly menghitung bangun ruang & mengoperasikan Mesin Vacuum!",
            "Kotak sorotan biru muda di atas tombol navigasi.",
            "",
        ],
        [
            "3 Tombol Navigasi Akhir",
            "• Tombol 1: Main Lagi dari Chapter 1  (ke SC_Chapter1-Revisi)\n"
            "• Tombol 2: Ulangi Chapter 5  (ke SC_Chapter5-Revisi)\n"
            "• Tombol 3: Kembali ke Menu Utama  (ke SC_MainMenu)",
            "Editable di Inspector: btnReplayFromChapter1, btnReplayChapter5, btnBackToMainMenu.",
            "",
        ],
    ]
    body.append(make_table(
        ["Bagian & Field Inspector", "Teks Saat Ini di Game", "Catatan", "Revisi / Catatan Anda"],
        ending_rows,
        cols_4,
    ))
    body.append(make_paragraph("", space_after=100))

    # =========================================================================
    # BAGIAN 6: PETA LENGKAP SELURUH OBJEK 3D DI SC_Chapter5-Revisi.unity
    # =========================================================================
    body.append(make_paragraph("6. Peta Lengkap Seluruh Objek 3D di SC_Chapter5-Revisi.unity (Panduan Perapian Manual)", style="Heading1"))
    body.append(make_paragraph(
        "Gunakan tombol 'Navigasi Cepat' di Tools > Chapter5 > Inspect & Polish Mode untuk langsung memilih & menyorot tiap objek di bawah ini pada Scene View.",
        italic=True, color="475569", size=18, space_after=80,
    ))
    obj_rows = [
        [
            "Island_1_Kubus\nIsland1_PerimeterFences\nIsland1_PosOffice_Building",
            "Pulau 1\n(0, 0, 14)",
            "Selalu Tampil",
            "Bebas atur posisi/rotasi/skala Kantor Pos (-1.5, 0, 26.5) & pagar perimeter. Pastikan area jembatan kanan (X=+25, Z=10..18) tetap terbuka.",
        ],
        [
            "Plot_Phase1_Cube\n(Rumah Merpati Kubus + Patok Stake_Rusuk_S)",
            "Pulau 1\n(7.5, 0, 13.8)",
            "Awal: Wireframe\nPolish Mode: Rumah Merpati Penuh + Merpati Origami",
            "Jika ingin menggeser/memutar seluruh bangunan, geser parent 'Plot_Phase1_Cube' (bukan anak pivot dinding individual agar engsel lipat tetap presisi). Patok Stake_Rusuk_S bebas digeser.",
        ],
        [
            "Chalkboard_Phase1\nPaperGrid_Phase1\nNPC_Bagas_1",
            "Pulau 1\nBoard (-10.5, 0, 17.8)\nGrid (-10.5, 0.03, 10.6)\nNPC (-5.0, 0, 16.5)",
            "Awal: Papan Terkunci\nPolish Mode: Blueprint & Rumus Aktif",
            "Bebas geser/putar masing-masing root GameObject. Hindari mengubah skala sumbu tak seragam pada PaperGrid agar collider ubin tetap sejajar teks angka.",
        ],
        [
            "Bridge_1to2_Folding\nCheckpoint_0_Start\nCheckpoint_1_Phase2",
            "Transisi 1 -> 2\nBridge (25, 0, 14)\nCP1 (44, 0, 14)",
            "Selalu Terbuka",
            "Jembatan permanen terbuka menghubungkan Pulau 1 (X=25) ke Pulau 2 (X=39). Pastikan ujung jembatan menempel rapat ke permukaan rumput.",
        ],
        [
            "Island_2_Prisma\nPlot_Phase2_Prism\n(Tenda Kemah + 4 Patok)",
            "Pulau 2\nIsland (64, 0, 14)\nPlot (71.5, 0, 14.5)",
            "Awal: Wireframe\nPolish Mode: Tenda Lengkap (atau klik 'Tahap 1' untuk intip isi dalam tenda)",
            "Geser/putar parent 'Plot_Phase2_Prism'. Ke-4 patok (Stake_Alas_A, Stake_TinggiSegitiga_T, Stake_SisiMiring_S, Stake_PanjangTenda_Tp) bebas dirapikan posisinya.",
        ],
        [
            "Chalkboard_Phase2\nPaperGrid_Phase2\nNPC_Dedi_2",
            "Pulau 2\nBoard (51.5, 0, 18.8)\nGrid (51.5, 0.03, 12.0)\nNPC (58.0, 0, 17.5)",
            "Awal: Papan Terkunci\nPolish Mode: Blueprint & Rumus Aktif",
            "Bebas rapikan posisi & arah hadap masing-masing root GameObject.",
        ],
        [
            "Bridge_2to3_Ascending\nCheckpoint_2_Phase3",
            "Transisi 2 -> 3\nBridge (89, 0, 14)\nCP3 (108, 2.4, 14)",
            "Selalu Terbuka",
            "Jembatan menanjak dari Y=0.0 (Pulau 2) ke Y=2.4 (Pulau 3). Jaga kemiringan agar ujung atas rata dengan permukaan Pulau 3.",
        ],
        [
            "Island_3_TabungSilo\nPlot_Phase3_CylinderSilo\n(Menara Kincir + Perancah + 2 Patok)",
            "Pulau 3\nIsland (132, 2.4, 20)\nPlot (138.5, 2.4, 7.5)",
            "Awal: Wireframe + Garis Jari-jari\nPolish Mode: Menara Lengkap + 8 Roda Gigi + Baling-baling",
            "Geser/putar parent 'Plot_Phase3_CylinderSilo'. Jika menara digeser jauh, cek juga ujung awal 'Windmill_To_Vacuum_PowerCable' agar tetap menancap rapi.",
        ],
        [
            "Chalkboard_Phase3\nPaperGrid_Phase3\nNPC_Surya_3",
            "Pulau 3\nBoard (118.5, 2.4, 10.8)\nGrid (118.5, 2.43, 4.0)\nNPC (124.8, 2.4, 9.5)",
            "Awal: Papan Terkunci\nPolish Mode: Blueprint & Rumus Aktif",
            "Bebas rapikan posisi & arah hadap masing-masing root GameObject.",
        ],
        [
            "Windmill_To_Vacuum_PowerCable\n(20 Segmen Kabel + 4 PowerPulse_Orb)",
            "Pulau 3\nKincir -> Vacuum",
            "Awal: Kabel Gelap, Orb Tersembunyi\nPolish Mode: Kabel Emas + 4 Orb Tampil",
            "Bebas rapikan segmen visual kabel, namun jika jalur diubah drastis kabari agen agar waypoint animasi orb (worldWaypoints) ikut disesuaikan.",
        ],
        [
            "Finale_CardboardVacuum\nVacuum_PowerSlamButton_Host\nVacuum_SuctionWindCone & AimReticleRing",
            "Pulau 3 Klimaks\nVacuum (136.0, 2.4, 27.5)",
            "Awal: Efek Hisap Tersembunyi\nPolish Mode: Kerucut Angin + Reticle Tampil + Slider Pose Selang",
            "Bebas geser/putar 'Finale_CardboardVacuum' & 'Vacuum_PowerSlamButton_Host'. JANGAN ubah rotasi tulang HoseBone_00..15 secara permanen (pakai slider preview di jendela Polish yang otomatis reset ke lantai saat Play/Save).",
        ],
        [
            "Finale_GiantPapercraftTree\n(12 LeafCluster_01..12 + 4 LoosePetal)\nSobekan_Kertas_Keramat",
            "Pulau 3 Klimaks\nPohon (121.0, 2.4, 43.0)\nKertas di tajuk depan",
            "Pohon & Kertas Selalu Tampil (4 Template Kelopak bisa diintip lewat checkbox Polish)",
            "Bebas atur posisi/skala 'Finale_GiantPapercraftTree' & 'Sobekan_Kertas_Keramat' (pastikan Kertas Ajaib tetap berada di depan tajuk dalam jangkauan hisap Vacuum <= 30m).",
        ],
        [
            "Finale_EndingCutscene_Stage\nGiantStorybook_TheMissingPages\nMergedFinalPage_Right\nEndingCutscene_CamAnchor",
            "Pulau 3 Ending\nStage (128.5, 5.8, 35.0)",
            "Awal: Buku & Spotlight Tersembunyi\nPolish Mode: Buku Raksasa + Halaman Emas + Spotlight Tampil",
            "Bebas rapikan posisi/rotasi/skala Buku Raksasa & posisi kamera 'EndingCutscene_CamAnchor'! Saat Play Mode dimulai, Awake() otomatis menyembunyikannya kembali hingga Kertas Ajaib diambil.",
        ],
        [
            "Background_WindmillHills\nValley_WaterPlane\nDirectional Light",
            "Latar Belakang & Lembah",
            "Selalu Tampil",
            "Bebas rapikan bukit latar (HillMound_1..6), kincir kejauhan (DistantWindmill_1..6), pencahayaan, atau ketinggian danau (Valley_WaterPlane).",
        ],
    ]
    body.append(make_table(
        ["Nama GameObject (Hierarchy)", "Pulau & Posisi", "Status Tampil", "Panduan Perapian Manual / Catatan Anda"],
        obj_rows,
        cols_4_obj,
    ))

    # Section properties: A4 Landscape (w=16838, h=11906 dxa) with 0.5 inch (720 dxa) margins
    sect_pr = """
    <w:sectPr>
      <w:pgSz w:w="16838" w:h="11906" w:orient="landscape"/>
      <w:pgMar w:top="720" w:right="720" w:bottom="720" w:left="720" w:header="450" w:footer="450" w:gutter="0"/>
    </w:sectPr>"""

    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:body>
    {''.join(body)}
    {sect_pr}
  </w:body>
</w:document>"""


def write_docx(out_path):
    doc_xml = build_document_xml()
    # Validate XML strictly before packaging
    ET.fromstring(doc_xml.encode("utf-8"))
    ET.fromstring(STYLES_XML.encode("utf-8"))
    ET.fromstring(CONTENT_TYPES_XML.encode("utf-8"))

    parent = os.path.dirname(os.path.abspath(out_path))
    if parent:
        os.makedirs(parent, exist_ok=True)

    with zipfile.ZipFile(out_path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("[Content_Types].xml", CONTENT_TYPES_XML)
        zf.writestr("_rels/.rels", RELS_XML)
        zf.writestr("word/_rels/document.xml.rels", DOCUMENT_RELS_XML)
        zf.writestr("word/styles.xml", STYLES_XML)
        zf.writestr("word/document.xml", doc_xml)

    # Verify archive integrity
    with zipfile.ZipFile(out_path, "r") as zf:
        bad = zf.testzip()
        if bad is not None:
            raise RuntimeError(f"Corrupted ZIP entry in generated .docx: {bad}")


def main():
    parser = argparse.ArgumentParser(description="Export Chapter 5 Revisi texts and object map to .docx")
    parser.add_argument("-o", "--output", default=DEFAULT_OUTPUT, help="Primary output .docx path")
    parser.add_argument("--no-backup", action="store_true", help="Skip saving copy inside Tools/")
    args = parser.parse_args()

    write_docx(args.output)
    size_bytes = os.path.getsize(args.output)
    print(f"[OK] Generated primary .docx: {args.output} ({size_bytes:,} bytes)")

    if not args.no_backup and os.path.abspath(args.output) != os.path.abspath(REPO_BACKUP_OUTPUT):
        shutil.copy2(args.output, REPO_BACKUP_OUTPUT)
        print(f"[OK] Saved backup copy: {REPO_BACKUP_OUTPUT}")


if __name__ == "__main__":
    main()
