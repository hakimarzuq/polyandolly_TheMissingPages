"""Generate a clean, well-formatted Microsoft Word (.docx) audit & editing sheet
containing ALL texts from Chapter 4 Revisi (NPCs, Chalkboards, Blueprint PNGs,
Stakes, Progress Sign, Keypad, and Tunnel Gate).

Zero external dependencies: builds valid OOXML via Python stdlib (zipfile + ElementTree).
"""

import argparse
import os
import zipfile
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

DEFAULT_OUTPUT = r"F:\ollypolychat\Chapter4_Revisi_Daftar_Tulisan.docx"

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


def make_callout(title, bullets):
    paras = [make_paragraph(title, bold=True, color="922B21", size=22, space_after=60)]
    for b in bullets:
        paras.append(make_paragraph(f"• {b}", color="4A235A", size=19, space_after=50))
    cell_xml = f"""
    <w:tc>
      <w:tcPr>
        <w:tcW w:w="15398" w:type="dxa"/>
        <w:shd w:val="clear" w:color="auto" w:fill="FEF5E7"/>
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
          <w:top w:val="single" w:sz="6" w:space="0" w:color="F39C12"/>
          <w:left w:val="single" w:sz="24" w:space="0" w:color="D35400"/>
          <w:bottom w:val="single" w:sz="6" w:space="0" w:color="F39C12"/>
          <w:right w:val="single" w:sz="6" w:space="0" w:color="F39C12"/>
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
          <w:top w:w="90" w:type="dxa"/><w:left w:w="120" w:type="dxa"/>
          <w:bottom w:w="90" w:type="dxa"/><w:right w:w="120" w:type="dxa"/>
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
    cols_4 = [2600, 4400, 4400, 3998]  # Sum = 15398
    cols_3 = [3200, 6100, 6098]        # Sum = 15398

    body = []

    # Document Header
    body.append(make_paragraph(
        "AUDIT & LEMBAR PERAPIAN SELURUH TULISAN — CHAPTER 4 REVISI",
        bold=True, color="154360", size=34, space_after=60,
    ))
    body.append(make_paragraph(
        "Sumber: Assets/Scenes/SC_Chapter4-Revisi.unity, Assets/Scripts/Chapter4/AreaPerimeter/*.cs, "
        "Chapter4RevisiBuilder.cs, TutorialNpc.cs, & Blueprint PNG.  |  "
        "Silakan edit langsung pada kolom 'Revisi / Catatan Anda' atau tambahkan Comment di Microsoft Word.",
        italic=True, color="475569", size=18, space_after=140,
    ))

    # Summary Warning Callout
    body.append(make_callout(
        "TEMUAN UTAMA YANG PERLU DIRAPIKAN (5 POIN)",
        [
            "Typo di Gambar Blueprint Fase 2 (sumur_1.png): judul kanan-atas tertulis 'Keilling Lingkaran:' (seharusnya 'Keliling Lingkaran:').",
            "Istilah Tombol Tidak Konsisten di Fase 2: tombol fisik keypad bertuliskan 'HAPUS' (Fase 1 & 3 menulis HAPUS), tetapi NPC Pak Tani Sari & Papan Tulis Fase 2 masih menulis 'BACKSPACE'.",
            "Kalimat Lawas Pra-Revisi di Fase 3 (Chapter4RevisiBuilder.cs baris 446): areaSolvedPraise masih menyebut 'Pintu air terbuka', padahal mekanik sekarang Cor Beton + Lompat 2 Pompa Air 100%.",
            "Judul Halaman NPC Masih Template: ketiga NPC memakai 'Ikhtisar Ladang / Misi Kerjasama / Cara Bermain' (kurang cocok untuk Sumur & Kolam Ikan) -> diusulkan 'Pengenalan Misi / Tahap 1: Keliling / Tahap 2: Luas'.",
            "Variasi Kata & Kepadatan Split-Screen: campuran 'Tanya ...' / 'Bicara dengan ...' / 'Bicara ke ...' serta 'Kebesaran' / 'Kebanyakan' / 'terlalu besar', plus kalimat FeedbackText >100 huruf yang mengecil di split-screen.",
        ],
    ))

    # =========================================================================
    # BAGIAN 1: DIALOG NPC
    # =========================================================================
    body.append(make_paragraph("1. Dialog 3 NPC & Label Interaksi (TutorialNpc)", style="Heading1"))
    npc_rows = [
        [
            "Badge Interaksi Semua NPC\n(TutorialNpc.cs:74)",
            "Bicara",
            "Bicara\n(Atau tetap singkat 'Bicara')",
            "",
        ],
        [
            "NPC_Petani_1\nJudul NPC & Judul Halaman\n(Chapter4RevisiBuilder.cs:366, 2118)",
            "npcTitle: Pak Tani Budi - Fase 1\nHalaman 1: Ikhtisar Ladang\nHalaman 2: Misi Kerjasama\nHalaman 3: Cara Bermain",
            "npcTitle: Pak Tani Budi - Fase 1\nHalaman 1: Pengenalan Misi\nHalaman 2: Tahap 1: Keliling\nHalaman 3: Tahap 2: Luas",
            "",
        ],
        [
            "NPC_Petani_1\nHalaman 1",
            "Halo Poly dan Olly! Di depan kalian ada KEBUN PERSEGI dengan ukuran acak!\n\nDi fase ini, kalian menghitung SENDIRI Keliling dan Luasnya tanpa dibantu hitung otomatis.",
            "Halo Poly dan Olly! Di depan kalian ada kebun persegi dengan ukuran acak.\n\nAyo berdiskusi dan hitung sendiri Keliling serta Luasnya!",
            "",
        ],
        [
            "NPC_Petani_1\nHalaman 2",
            "TAHAP 1 - KELILING PERSEGI:\nHitung jumlah petak sisi kebun PERSEGI di samping (keempat sisinya sama panjang s).\nHitung Kelilingnya sendiri: K = 4 x s (atau s + s + s + s).\nInjak angka 1-9 & 0 di kertas keypad, HAPUS jika salah ketik, lalu injak ENTER untuk memasang pagar!",
            "TAHAP 1 - KELILING PERSEGI:\nHitung panjang sisi kebun persegi (s), lalu hitung K = 4 x s.\n\nInjak angka 0-9 di kertas keypad, tekan HAPUS jika salah, lalu injak ENTER untuk memasang pagar.",
            "",
        ],
        [
            "NPC_Petani_1\nHalaman 3",
            "TAHAP 2 - LUAS PERSEGI PANJANG BERPAGAR:\nSetelah pagar terpasang, kebun akan BERUBAH menjadi PERSEGI PANJANG acak yang sudah berpagar!\nHitung lagi Panjang (p) & Lebar (l) kebun baru tersebut, hitung Luas = p x l, ketik di kertas keypad, dan injak ENTER untuk menyirami seluruh tanaman!",
            "TAHAP 2 - LUAS PERSEGI PANJANG:\nKebun kini berubah menjadi persegi panjang yang sudah berpagar!\n\nHitung Panjang (p) dan Lebar (l) yang baru, hitung L = p x l, ketik di keypad, lalu injak ENTER.",
            "",
        ],
        [
            "NPC_Petani_2\nJudul NPC & Judul Halaman\n(Chapter4RevisiBuilder.cs:375, 2118)",
            "npcTitle: Pak Tani Sari - Fase 2\nHalaman 1: Ikhtisar Ladang\nHalaman 2: Misi Kerjasama\nHalaman 3: Cara Bermain",
            "npcTitle: Pak Tani Sari - Fase 2\nHalaman 1: Pengenalan Misi\nHalaman 2: Tahap 1: Keliling\nHalaman 3: Tahap 2: Luas",
            "",
        ],
        [
            "NPC_Petani_2\nHalaman 1",
            "Hebat! Di depan sana ada LUBANG MATA AIR alami yang masih terbuka!\n\nAyo kita amankan sumber air desa ini dengan membangun DINDING SUMUR dan PENUTUP SUMUR!",
            "Bagus! Di depan sana ada lubang mata air yang masih terbuka.\n\nAyo amankan air desa dengan membangun Dinding Sumur dan Penutup Sumur!",
            "",
        ],
        [
            "NPC_Petani_2\nHalaman 2\n(BACKSPACE -> HAPUS)",
            "TAHAP 1 - DINDING SUMUR (KELILING LINGKARAN):\nLihat blueprint 'Dinding Sumur' di papan tulis (jari-jari r = 7 cm, diameter d = 14 cm).\nHitung Keliling Lingkaran: K = 2 x pi x r atau pi x d (gunakan pi = 22/7).\nInjak angka 1-9 & 0 di kertas keypad, tekan BACKSPACE jika salah, lalu injak ENTER!",
            "TAHAP 1 - KELILING LINGKARAN:\nLihat blueprint di papan tulis (jari-jari r = 7 cm, diameter d = 14 cm).\n\nHitung K = 2 x pi x r atau pi x d (pi = 22/7). Ketik di keypad, tekan HAPUS jika salah, lalu injak ENTER.",
            "",
            True,
        ],
        [
            "NPC_Petani_2\nHalaman 3",
            "TAHAP 2 - PENUTUP SUMUR (LUAS LINGKARAN):\nSetelah dinding batu terpasang, blueprint berganti ke 'Penutup Sumur'!\nHitung Luas Lingkaran: L = pi x r^2 (gunakan pi = 22/7), lalu masukkan hasilnya di kertas keypad dan injak ENTER untuk memasang atap & penutup sumur!",
            "TAHAP 2 - LUAS LINGKARAN:\nSetelah dinding sumur jadi, hitung Luas Penutup Sumur!\n\nHitung L = pi x r^2 (pi = 22/7), ketik hasilnya di keypad, lalu injak ENTER untuk memasang atap sumur.",
            "",
        ],
        [
            "NPC_Petani_3\nJudul NPC & Judul Halaman\n(Chapter4RevisiBuilder.cs:384, 2118)",
            "npcTitle: Pak Tani Eko - Fase 3\nHalaman 1: Ikhtisar Ladang\nHalaman 2: Misi Kerjasama\nHalaman 3: Cara Bermain",
            "npcTitle: Pak Tani Eko - Fase 3\nHalaman 1: Pengenalan Misi\nHalaman 2: Tahap 1: Keliling\nHalaman 3: Tahap 2 & 3: Cor & Pompa",
            "",
        ],
        [
            "NPC_Petani_3\nHalaman 1",
            "Mantap! Di sebelah terowongan ini ada cekungan tanah untuk KOLAM IKAN SEGITIGA!\n\nKita bangun dulu tanggul batunya, lalu cor dasar betonnya, baru pompa air & isi ikannya!",
            "Hebat! Di sebelah terowongan ada cekungan tanah untuk Kolam Ikan Segitiga.\n\nKita bangun tanggul batunya, cor dasar betonnya, lalu pompa air hingga 100%!",
            "",
        ],
        [
            "NPC_Petani_3\nHalaman 2",
            "TAHAP 1 - TANGGUL KOLAM (KELILING):\nBaca patok meteran di tepi luar kolam (bila ada papan tinggi t di tengah kolam, jangan ikut dijumlahkan!).\nHitung total sisi luar (K = a + t + c atau K = a + s + s), ketik di kertas keypad, lalu injak ENTER!",
            "TAHAP 1 - KELILING SEGITIGA:\nCek patok meteran di tepi luar kolam (abaikan papan tinggi t di tengah kolam).\n\nJumlahkan sisi luar (K = a + t + c atau K = a + s + s), ketik di keypad, lalu injak ENTER.",
            "",
        ],
        [
            "NPC_Petani_3\nHalaman 3",
            "TAHAP 2 & 3 - COR DASAR (LUAS) & LOMPAT 2 POMPA:\nSetelah tanggul jadi, hitung Luas Segitiga (L = 1/2 x a x t) untuk MENGECOR BETON DASAR kolam.\nPerhatikan 2 POMPA BIRU di pinggir kolam: sekarang masih terkunci! Setelah dasar dicor beton dengan benar, pompa terbuka dan kalian berdua harus LOMPAT-LOMPAT di atasnya sampai air liquid mencapai 100%, barulah ikan muncul & gerbang Chapter 5 terbuka!",
            "TAHAP 2 & 3 - COR DASAR & POMPA AIR:\nHitung Luas Segitiga (L = 1/2 x a x t) untuk mengecor dasar beton.\n\nDua pompa biru di pinggir kolam baru terbuka setelah beton dicor! Lompatlah di atas keduanya hingga air 100% untuk membuka terowongan.",
            "",
        ],
    ]
    body.append(make_table(["Komponen / Halaman", "Teks Saat Ini", "Usulan Rapi", "Revisi / Catatan Anda"], npc_rows, cols_4))

    # =========================================================================
    # BAGIAN 2: PAPAN TULIS (CHALKBOARD PHASE 1 - 3)
    # =========================================================================
    body.append(make_paragraph("2. Tulisan Papan Tulis (Chalkboard_Phase1 s/d Phase3)", style="Heading1"))

    body.append(make_paragraph("2A. Papan Tulis Fase 1 — Kebun Persegi & Persegi Panjang", style="Heading2"))
    cb1_rows = [
        [
            "Terkunci Awal\n(ChalkboardController:92-94)",
            "Header: FASE 1 : PERSEGI & PERSEGI PANJANG\nFormula: TERKUNCI\nFeedback: Tanya Pak Tani Budi terlebih dahulu!",
            "Header: FASE 1 : PERSEGI & PERSEGI PANJANG\nFormula: TERKUNCI\nFeedback: Bicara dengan Pak Tani Budi lebih dulu!",
            "",
        ],
        [
            "Tahap 1 — Keliling\n(Chapter4PhaseInstance:535-538)",
            "Header: FASE 1 : KELILING PERSEGI\nFormula: Rumus: K = 4 x s  (atau s+s+s+s) | Jawaban: __ m\nFeedback: Hitung sendiri sisi Persegi di kebun, ketik hasilnya di Kertas (1-9, 0) & injak ENTER!",
            "Header: FASE 1 : KELILING PERSEGI\nFormula: K = 4 x s | Jawaban: __ m\nFeedback: Hitung sisi persegi (s), ketik K = 4 x s, lalu injak ENTER!",
            "",
        ],
        [
            "Tahap 1/2 — Kosong + ENTER\n(Chapter4PhaseInstance:553)",
            "Feedback: Ketik angka jawabannya di Kertas (1-9, 0) dulu, baru injak ENTER!",
            "Feedback: Ketik angkanya di kertas (0-9) dulu, lalu injak ENTER!",
            "",
        ],
        [
            "Tahap 1 — Salah Jawab\n(Chapter4PhaseInstance:582-585)",
            "Formula: Jawabanmu: {val} m\nFeedback: Keliling kurang besar / terlalu besar! Hitung ulang seluruh 4 sisi Persegi, lalu ubah dengan HAPUS!",
            "Formula: Jawabanmu: {val} m\nFeedback: Keliling kurang besar / terlalu besar! Cek lagi 4 sisi, ubah via HAPUS!",
            "",
        ],
        [
            "Tahap 1 — Benar\n(Chapter4PhaseInstance:572-573)",
            "Formula: K = 4 x s = {val} m\nFeedback: Benar! Pagar keliling Persegi segera dibangun!",
            "Formula: K = 4 x s = {val} m\nFeedback: Benar! Pagar keliling persegi segera dipasang!",
            "",
        ],
        [
            "Tahap 2 — Luas\n(Chapter4PhaseInstance:542-545)",
            "Header: FASE 1 : LUAS PERSEGI PANJANG\nFormula: Kebun baru berpagar! Rumus: L = p x l | Jawaban: __ m²\nFeedback: Hitung Panjang (p) & Lebar (l) kebun baru di samping, ketik Luas & injak ENTER!",
            "Header: FASE 1 : LUAS PERSEGI PANJANG\nFormula: L = p x l | Jawaban: __ m²\nFeedback: Hitung p & l kebun baru, ketik L = p x l, lalu injak ENTER!",
            "",
        ],
        [
            "Tahap 2 — Salah Jawab\n(Chapter4PhaseInstance:607-610)",
            "Formula: Jawabanmu: {val} m²\nFeedback: Luas kurang besar / terlalu besar! Hitung lagi p x l dari petak kebun baru, lalu ubah dengan HAPUS!",
            "Formula: Jawabanmu: {val} m²\nFeedback: Luas kurang besar / terlalu besar! Cek lagi p x l, ubah via HAPUS!",
            "",
        ],
        [
            "Tahap 2 — Benar / Selesai\n(Chapter4RevisiBuilder:407)",
            "Formula: L = p x l = {val} m²\nFeedback: Tepat! Semua tanaman di kebun disiram & tumbuh subur!",
            "Formula: L = p x l = {val} m²\nFeedback: Tepat! Kebun disiram & seluruh tanaman tumbuh subur!",
            "",
        ],
    ]
    body.append(make_table(["Status Fase 1", "Teks Saat Ini", "Usulan Rapi", "Revisi / Catatan Anda"], cb1_rows, cols_4))

    body.append(make_paragraph("2B. Papan Tulis Fase 2 — Sumur Lingkaran (Blueprint)", style="Heading2"))
    cb2_rows = [
        [
            "Terkunci Awal\n(ChalkboardController:101-108)",
            "Header: FASE 2 : MEMBANGUN SUMUR\nFormula: TERKUNCI | Box: ?\nFeedback: Bicara dengan Pak Tani Sari terlebih dahulu!",
            "Header: FASE 2 : MEMBANGUN SUMUR\nFormula: TERKUNCI | Box: ?\nFeedback: Bicara dengan Pak Tani Sari lebih dulu!",
            "",
        ],
        [
            "Tahap 1 — Keliling\n(Chapter4PhaseInstance:650-657)",
            "Header: TAHAP 1/2\\nDINDING SUMUR\\n(KELILING)\nFormula: Jawaban: __ / Ketikan: {x} cm\nFeedback: Injak angka 1-9 & 0 di kertas untuk Keliling Dinding Sumur, lalu injak ENTER! (Gunakan pi = 22/7)",
            "Header: TAHAP 1/2\\nDINDING SUMUR\\n(KELILING)\nFormula: Jawaban: __ / Ketikan: {x} cm\nFeedback: Hitung Keliling Sumur (pi = 22/7), ketik lalu injak ENTER!",
            "",
        ],
        [
            "Tahap 1 — Salah Jawab\n(BACKSPACE -> HAPUS & Kebanyakan -> Terlalu besar)",
            "Formula: Coba lagi! {val} cm\nFeedback: Kurang besar / Kebanyakan ({val} cm)! Hitung K = 2 x 22/7 x 7 atau 22/7 x 14, lalu ubah dengan BACKSPACE!",
            "Formula: Coba lagi! {val} cm\nFeedback: Kurang besar / Terlalu besar ({val} cm)! Cek K = 2 x 22/7 x 7, pakai HAPUS!",
            "",
            True,
        ],
        [
            "Tahap 1 — Benar\n(Chapter4PhaseInstance:690)",
            "Formula: Benar! {val} cm\nFeedback: Benar! K = 44 cm. Dinding batu sumur segera dibangun!",
            "Formula: Benar! {val} cm\nFeedback: Benar! K = 44 cm. Dinding batu sumur dibangun!",
            "",
        ],
        [
            "Tahap 2 — Luas\n(Chapter4PhaseInstance:652-658)",
            "Header: TAHAP 2/2\\nPENUTUP SUMUR\\n(LUAS)\nFormula: Jawaban: __ / Ketikan: {x} cm²\nFeedback: Sekarang hitung Luas Penutup Sumur di kertas angka (1-9, 0), lalu injak ENTER! (Gunakan pi = 22/7)",
            "Header: TAHAP 2/2\\nPENUTUP SUMUR\\n(LUAS)\nFormula: Jawaban: __ / Ketikan: {x} cm²\nFeedback: Hitung Luas Penutup Sumur (pi = 22/7), ketik lalu injak ENTER!",
            "",
        ],
        [
            "Tahap 2 — Salah Jawab\n(BACKSPACE -> HAPUS & Kebanyakan -> Terlalu besar)",
            "Formula: Coba lagi! {val} cm²\nFeedback: Kurang besar / Kebanyakan ({val} cm²)! Hitung L = 22/7 x 7 x 7, lalu ubah dengan BACKSPACE!",
            "Formula: Coba lagi! {val} cm²\nFeedback: Kurang besar / Terlalu besar ({val} cm²)! Cek L = 22/7 x 7 x 7, pakai HAPUS!",
            "",
            True,
        ],
        [
            "Tahap 2 — Benar / Selesai\n(Chapter4RevisiBuilder:424)",
            "Formula: Benar! {val} cm²\nFeedback: Sempurna! L = 154 cm². Penutup & atap sumur selesai dibangun!",
            "Formula: Benar! {val} cm²\nFeedback: Sempurna! L = 154 cm². Penutup & atap sumur selesai dibangun!",
            "",
        ],
    ]
    body.append(make_table(["Status Fase 2", "Teks Saat Ini", "Usulan Rapi", "Revisi / Catatan Anda"], cb2_rows, cols_4))

    body.append(make_paragraph("2C. Papan Tulis Fase 3 — Kolam Ikan Segitiga (Blueprint)", style="Heading2"))
    cb3_rows = [
        [
            "Terkunci Awal\n(ChalkboardController:101-108)",
            "Header: FASE 3 : KOLAM IKAN SEGITIGA\nFormula: TERKUNCI | Box: ?\nFeedback: Bicara dengan Pak Tani Eko terlebih dahulu!",
            "Header: FASE 3 : KOLAM IKAN SEGITIGA\nFormula: TERKUNCI | Box: ?\nFeedback: Bicara dengan Pak Tani Eko lebih dulu!",
            "",
        ],
        [
            "Tahap 1 — Keliling Siku-Siku\n(Chapter4PhaseInstance:788)",
            "Header: TAHAP 1/3\\nTANGGUL KOLAM\\n(KELILING)\nFeedback: Cek patok sisi a, t, c di pinggir kolam. Jumlahkan K = a + t + c di kertas keypad, lalu injak ENTER!",
            "Header: TAHAP 1/3\\nTANGGUL KOLAM\\n(KELILING)\nFeedback: Cek patok a, t, c lalu ketik K = a + t + c & injak ENTER!",
            "",
        ],
        [
            "Tahap 1 — Keliling Sama Kaki\n(Chapter4PhaseInstance:789)",
            "Feedback: Cek patok sisi luar a & s di pinggir kolam (jangan hitung tinggi tengah t!). Hitung K = a + s + s, lalu ENTER!",
            "Feedback: Jumlahkan sisi luar K = a + s + s (abaikan tinggi t!), lalu ENTER!",
            "",
        ],
        [
            "Tahap 1 — Injak Pompa Terkunci\n(Chapter4PhaseInstance:877)",
            "Feedback: Pompa belum aktif! Hitung Keliling untuk membangun tanggul batu kolam dulu!",
            "Feedback: Pompa belum aktif! Bangun tanggul batu (Keliling) lebih dulu!",
            "",
        ],
        [
            "Tahap 1 — Salah Jawab\n(Chapter4PhaseInstance:837-841)",
            "Formula: Coba lagi! {val} m\nFeedback: Kurang besar / Kebesaran ({val} m)! Jumlahkan ... lalu ubah dengan HAPUS!",
            "Formula: Coba lagi! {val} m\nFeedback: Kurang besar / Terlalu besar ({val} m)! Cek sisi luar, ubah via HAPUS!",
            "",
        ],
        [
            "Tahap 1 — Benar\n(Chapter4PhaseInstance:828)",
            "Formula: Benar! {val} m\nFeedback: Benar! K = {val} m. Tanggul batu kolam segitiga segera dibangun!",
            "Formula: Benar! {val} m\nFeedback: Benar! K = {val} m. Tanggul batu kolam segera dibangun!",
            "",
        ],
        [
            "Tahap 2 — Luas (Cor Dasar)\n(Chapter4PhaseInstance:793)",
            "Header: TAHAP 2/3\\nCOR DASAR\\n(LUAS)\nFeedback: Lihat alas (a) dan tinggi tegak lurus (t), hitung L = 1/2 x a x t di kertas keypad untuk mengecor dasar beton kolam!",
            "Header: TAHAP 2/3\\nCOR DASAR\\n(LUAS)\nFeedback: Lihat alas (a) & tinggi (t), ketik L = 1/2 x a x t untuk cor dasar!",
            "",
        ],
        [
            "Tahap 2 — Injak Pompa Terkunci\n(Chapter4PhaseInstance:881)",
            "Feedback: Pompa masih terkunci! Hitung Luas L = 1/2 x a x t untuk mengecor dasar kolam dulu!",
            "Feedback: Pompa masih terkunci! Cor dasar beton (Luas) lebih dulu!",
            "",
        ],
        [
            "Tahap 2 — Salah Jawab\n(Chapter4PhaseInstance:864-866)",
            "Formula: Coba lagi! {val} m²\nFeedback: Kurang besar / Kebesaran ({val} m²)! Hitung L = 1/2 x a x t (alas kali tinggi siku-siku dibagi 2, jangan pakai sisi miring!), ubah dengan HAPUS!",
            "Formula: Coba lagi! {val} m²\nFeedback: Kurang besar / Terlalu besar ({val} m²)! Cek L = 1/2 x a x t, pakai HAPUS!",
            "",
        ],
        [
            "Tahap 2 — Benar\n(Chapter4PhaseInstance:855)",
            "Formula: Benar! {val} m²\nFeedback: Benar! L = {val} m². Dasar kolam dicor beton & 2 Pompa Air sekarang AKTIF!",
            "Formula: Benar! {val} m²\nFeedback: Benar! L = {val} m². Dasar dicor beton & 2 Pompa kini AKTIF!",
            "",
        ],
        [
            "Tahap 3 — Pompa Air\n(Chapter4PhaseInstance:766-773)",
            "Header: TAHAP 3/3\\nPOMPA AIR\\n(0% -> 100%)\nFormula: AIR: {pct}% | Box: {expectedAreaUnits}\nFeedback: Dasar sudah dicor beton! Poly & Olly lompat-lompat bersama di atas 2 Pompa Biru sampai air 100%!",
            "Header: TAHAP 3/3\\nPOMPA AIR\\n(0% -> 100%)\nFormula: AIR: {pct}% | Box: {expectedAreaUnits}\nFeedback: Dasar sudah dicor! Lompat di atas 2 Pompa Biru hingga air 100%!",
            "",
        ],
        [
            "Tahap 3 — Selesai 100%\n(KALIMAT LAWAS 'Pintu air' -> Pompa)",
            "Formula: Selesai! 100% Air | Box: {expectedAreaUnits}\nFeedback: Sempurna! Pintu air terbuka, ikan papercraft berenang, & palang Terowongan Chapter 5 terangkat!",
            "Formula: Selesai! 100% Air | Box: {expectedAreaUnits}\nFeedback: Sempurna! Air kolam penuh 100%, ikan berenang, & gerbang Chapter 5 terbuka!",
            "",
            True,
        ],
    ]
    body.append(make_table(["Status Fase 3", "Teks Saat Ini", "Usulan Rapi", "Revisi / Catatan Anda"], cb3_rows, cols_4))

    # =========================================================================
    # BAGIAN 3: GAMBAR BLUEPRINT PNG
    # =========================================================================
    body.append(make_paragraph("3. Tulisan di Dalam Gambar Blueprint PNG (Fase 2 & Fase 3)", style="Heading1"))
    bp_rows = [
        [
            "sumur_1.png\n(Assets/Assets/Prefabs/materi/sumur_1.png)\nADA TYPO!",
            "Banner: Dinding Sumur\nJudul Kotak: Keilling Lingkaran:\nRumus: K = 2πr atau K = πd\nInfo: r = 7 cm | d = 14 cm\nJawaban: [  ] cm",
            "Perbaiki typo 'Keilling Lingkaran:' menjadi 'Keliling Lingkaran:' (area kanan-atas saja, ilustrasi blueprint tetap).",
            "",
            True,
        ],
        [
            "sumur_2.png\n(Assets/Assets/Prefabs/materi/sumur_2.png)",
            "Banner: Penutup Sumur\nJudul Kotak: Luas Lingkaran:\nRumus: L = πr² (atau L = πd²/4)\nInfo: r = 7 cm | d = 14 cm\nJawaban: [  ] cm²",
            "Sudah benar & rapi.",
            "",
        ],
        [
            "Tex_Blueprint_Kolam_Siku_1.png",
            "Banner: Tanggul Kolam\nRumus: Keliling Segitiga: K = a + t + c (jumlah seluruh sisi luar)\nInfo: Cek patok sisi a, t, c di pinggir kolam!\nJawaban: [  ] m",
            "Sudah benar & rapi.",
            "",
        ],
        [
            "Tex_Blueprint_Kolam_Siku_2.png",
            "Banner: Cor Dasar Kolam\nRumus: Luas Segitiga: L = 1/2 x a x t (alas a tegak lurus tinggi t)\nInfo: Cek alas (a) & tinggi (t) untuk cor beton dasar!\nJawaban: [  ] m²",
            "Sudah benar & rapi.",
            "",
        ],
        [
            "Tex_Blueprint_Kolam_SamaKaki_1.png",
            "Banner: Tanggul Kolam\nRumus: Keliling Segitiga: K = a + s + s (jumlah seluruh sisi luar)\nInfo: Cek patok sisi luar a & s (jangan hitung tinggi t!)\nJawaban: [  ] m",
            "Sudah benar & rapi.",
            "",
        ],
        [
            "Tex_Blueprint_Kolam_SamaKaki_2.png",
            "Banner: Cor Dasar Kolam\nRumus: Luas Segitiga: L = 1/2 x a x t (alas a tegak lurus tinggi t)\nInfo: Cek alas (a) & tinggi (t) untuk cor beton dasar!\nJawaban: [  ] m²",
            "Sudah benar & rapi.",
            "",
        ],
    ]
    body.append(make_table(["Aset Gambar Blueprint", "Teks di Dalam Gambar", "Usulan Perbaikan", "Revisi / Catatan Anda"], bp_rows, cols_4))

    # =========================================================================
    # BAGIAN 4: PATOK & PAPAN PROGRES POMPA
    # =========================================================================
    body.append(make_paragraph("4. Patok Ukuran (Fase 1-3) & Papan Progres Pompa (Fase 3)", style="Heading1"))
    stake_rows = [
        [
            "Fase 1 — Patok Edit Mode / Awal\n(Chapter4RevisiBuilder:499-500)",
            "Sisi Mendatar\\nHitung petak ke samping!\nSisi Tegak\\nHitung petak ke depan!",
            "Sisi Mendatar (s)\\nHitung petak ke samping!\nSisi Tegak (s)\\nHitung petak ke depan!",
            "",
        ],
        [
            "Fase 1 — Patok Play Keliling / Luas\n(Chapter4PhaseInstance:383, 629)",
            "Keliling: Sisi Mendatar (s) & Sisi Tegak (s)\nLuas: Panjang / Sisi Depan (p) & Lebar / Sisi Samping (l)",
            "Luas lebih singkat: Panjang (p)\\nHitung petak ke samping! & Lebar (l)\\nHitung petak ke depan!",
            "",
        ],
        [
            "Fase 2 — Patok Sebelum Bicara NPC\n(Chapter4RevisiBuilder:1076, 1084)",
            "Lubang Air Terbuka\\nBicara ke Pak Tani Sari!\nSumur Belum Jadi\\nButuh Dinding & Penutup",
            "Lubang Air Terbuka\\nBicara dengan Pak Tani Sari!\nSumur Belum Jadi\\nButuh Dinding & Penutup",
            "",
        ],
        [
            "Fase 2 — Patok Sesudah Bicara NPC\n(Chapter4RevisiBuilder:1077, 1085)",
            "Jari-jari (r) = 7 cm\\nDiameter (d) = 14 cm\nDinding = Keliling (cm)\\nPenutup = Luas (cm²)",
            "Sudah benar & jelas.",
            "",
        ],
        [
            "Fase 3 — Patok Siku-Siku\n(AnimatedPondPlot:236, 352)",
            "Alas (a)\\n{a} m  |  Tinggi (t)\\n{t} m  |  Sisi Miring (c)\\n{c} m",
            "Sudah bersih & jelas.",
            "",
        ],
        [
            "Fase 3 — Patok Sama Kaki\n(AnimatedPondPlot:240, 358)",
            "Alas (a)\\n{a} m  |  Tinggi Tengah (t)\\n{t} m  |  Sisi Miring (s)\\n{s} m",
            "Tetap sama (atau perlebar sedikit papan 'Tinggi Tengah (t)' agar margin kiri-kanan lebih lega).",
            "",
        ],
        [
            "Fase 3 — Papan Pompa (Awal / Terkunci)\n(AnimatedPondPlot:484)",
            "POMPA TERKUNCI!\\nCor Dasar Kolam (Luas) Dulu!",
            "POMPA TERKUNCI!\\nCor Dasar Kolam (Luas) Dulu!",
            "",
        ],
        [
            "Fase 3 — Papan Pompa (Tahap 3)\n(AnimatedPondPlot:486)",
            "POMPA AIR: {pct}% / 100%\\nLompat di Atas 2 Pompa Biru!",
            "POMPA AIR: {pct}% / 100%\\nLompat di Atas 2 Pompa Biru!",
            "",
        ],
        [
            "Fase 3 — Papan Pompa (100%)\n(AnimatedPondPlot:482)",
            "AIR KOLAM: 100%!\\nIkan Muncul & Gerbang Terbuka!",
            "AIR KOLAM: 100%!\\nIkan Muncul & Gerbang Terbuka!",
            "",
        ],
    ]
    body.append(make_table(["Lokasi Patok / Papan", "Teks Saat Ini", "Usulan Rapi", "Revisi / Catatan Anda"], stake_rows, cols_4))

    # =========================================================================
    # BAGIAN 5: KEYPAD & TEROWONGAN CHAPTER 5
    # =========================================================================
    body.append(make_paragraph("5. Kertas Keypad & Gerbang Terowongan ke Chapter 5", style="Heading1"))
    misc_rows = [
        [
            "Kertas Keypad (Phase 1, 2, 3)\n(Chapter4RevisiBuilder:754-766)",
            "Angka: 1..9, 0\nAksi kiri: HAPUS\nAksi kanan: ENTER",
            "Sudah benar & seragam (karena ini, tulisan BACKSPACE di Fase 2 akan diganti HAPUS).",
            "",
        ],
        [
            "Gapura Terowongan\n(TunnelTitleLabel)",
            "TEROWONGAN KE CHAPTER 5",
            "Sudah jelas.",
            "",
        ],
        [
            "Status Terowongan Terkunci\n(Chapter4PhaseController:291)",
            "GERBANG TERKUNCI\\nSelesaikan Kolam Ikan Segitiga dahulu!",
            "GERBANG TERKUNCI\\nSelesaikan Kolam Ikan Segitiga lebih dulu!",
            "",
        ],
        [
            "Status Terowongan Terbuka\n(Chapter4PhaseController:287)",
            "TEROWONGAN TERBUKA!\\nMasuk ke dalam untuk menuju Chapter 5 Revisi!",
            "TEROWONGAN TERBUKA!\\nMasuk ke portal menuju Chapter 5!",
            "",
        ],
        [
            "Label Portal Cadangan\n(PortalLabel)",
            "PORTAL KE CHAPTER 5",
            "Sudah jelas.",
            "",
        ],
    ]
    body.append(make_table(["Komponen", "Teks Saat Ini", "Usulan Rapi", "Revisi / Catatan Anda"], misc_rows, cols_4))

    # =========================================================================
    # BAGIAN 6: LEMBAR KEPUTUSAN (OPEN QUESTIONS)
    # =========================================================================
    body.append(make_paragraph("6. Pertanyaan Konfirmasi (Silakan Isi / Centang di Kolom Kanan)", style="Heading1"))
    q_rows = [
        [
            "1. Perbaikan Typo sumur_1.png",
            "Apakah typo 'Keilling Lingkaran:' di sumur_1.png ikut diperbaiki menjadi 'Keliling Lingkaran:'?",
            "[  ] Ya, perbaiki   /   [  ] Tidak usah\nCatatan:",
        ],
        [
            "2. Judul Halaman Dialog NPC",
            "Apakah setuju judul halaman template ('Ikhtisar Ladang / Misi Kerjasama / Cara Bermain') diganti spesifik menjadi 'Pengenalan Misi / Tahap 1: Keliling / Tahap 2: Luas'?",
            "[  ] Ya, setuju   /   [  ] Pakai judul lain:\n...",
        ],
        [
            "3. Gaya Bahasa & Nama NPC",
            "Apakah nama 'Pak Tani Budi', 'Pak Tani Sari', 'Pak Tani Eko' & gaya kalimat pada kolom 'Usulan Rapi' sudah cocok (atau sudah Anda edit langsung di kolom revisi di atas)?",
            "[  ] Sudah pas   /   [  ] Ikuti revisi saya di tabel\nCatatan:",
        ],
        [
            "4. Penulisan Rumus & Simbol",
            "Untuk teks 3D papan tulis & NPC, lebih suka '1/2 x a x t' & 'pi = 22/7' (aman di semua font) atau simbol Unicode '½ × a × t' & 'π = 22/7'?",
            "[  ] 1/2 x a x t & pi   /   [  ] ½ × a × t & π\nCatatan:",
        ],
    ]
    body.append(make_table(["Poin Keputusan", "Pertanyaan", "Pilihan / Jawaban Anda"], q_rows, cols_3))

    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:body>
    {''.join(body)}
    <w:sectPr>
      <w:pgSz w:w="16838" w:h="11906" w:orient="landscape"/>
      <w:pgMar w:top="720" w:right="720" w:bottom="720" w:left="720" w:header="400" w:footer="400" w:gutter="0"/>
    </w:sectPr>
  </w:body>
</w:document>"""


def write_docx(output_path):
    os.makedirs(os.path.dirname(os.path.abspath(output_path)), exist_ok=True)
    doc_xml = build_document_xml()

    # Validate XML well-formedness strictly before writing ZIP
    for label, xml_str in [
        ("[Content_Types].xml", CONTENT_TYPES_XML),
        ("_rels/.rels", RELS_XML),
        ("word/_rels/document.xml.rels", DOCUMENT_RELS_XML),
        ("word/styles.xml", STYLES_XML),
        ("word/document.xml", doc_xml),
    ]:
        ET.fromstring(xml_str.encode("utf-8"))

    with zipfile.ZipFile(output_path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("[Content_Types].xml", CONTENT_TYPES_XML.encode("utf-8"))
        zf.writestr("_rels/.rels", RELS_XML.encode("utf-8"))
        zf.writestr("word/_rels/document.xml.rels", DOCUMENT_RELS_XML.encode("utf-8"))
        zf.writestr("word/styles.xml", STYLES_XML.encode("utf-8"))
        zf.writestr("word/document.xml", doc_xml.encode("utf-8"))

    with zipfile.ZipFile(output_path, "r") as zf:
        bad = zf.testzip()
        if bad is not None:
            raise RuntimeError(f"Corrupt ZIP entry: {bad}")

    root = ET.fromstring(doc_xml.encode("utf-8"))
    ns = {"w": "http://schemas.openxmlformats.org/wordprocessingml/2006/main"}
    tables = root.findall(".//w:tbl", ns)
    rows = root.findall(".//w:tr", ns)
    print(f"[export_ch4_texts_to_docx] Created: {output_path} ({os.path.getsize(output_path)} bytes)")
    print(f"[export_ch4_texts_to_docx] Tables={len(tables)}, Rows={len(rows)}, ZIP testzip=OK")


def main():
    parser = argparse.ArgumentParser(description="Export all Chapter 4 Revisi texts to DOCX.")
    parser.add_argument("--output", default=DEFAULT_OUTPUT, help="Output .docx path")
    args = parser.parse_args()
    write_docx(args.output)


if __name__ == "__main__":
    main()
