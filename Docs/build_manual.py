# -*- coding: utf-8 -*-
"""A felhasznaloi kezikonyv forrasa. A felhasznaloi_kezikonyv.docx fajlt allitja elo."""
import json
import os
import re
import shutil

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_ROW_HEIGHT_RULE, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_TAB_ALIGNMENT, WD_TAB_LEADER
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
TMP = os.path.join(HERE, "_tmp")
IMG = os.path.join(HERE, "manual_images")
MS = os.path.join(TMP, "manual", "word", "media")
MG = os.path.join(TMP, "megrendelo", "word", "media")

SRC = {
    "start": (MS, "image11.png"),
    "creator_v2": (MS, "image7.png"),
    "creator_energy": (MG, "image4.png"),
    "creator_v1": (MG, "image7.png"),
    "creator_full": (MG, "image9.png"),
    "warn_load": (MG, "image6.png"),
    "confirm_convert": (MG, "image8.png"),
    "toolbar": (MS, "image8.png"),
    "code_view": (MS, "image1.png"),
    "blocks_checkwall": (MS, "image3.png"),
    "checkwall_block": (MG, "image10.png"),
    "checkwall_set": (MG, "image11.png"),
    "checkwall_code": (MG, "image12.png"),
    "checkwall_button": (MG, "image13.png"),
    "getstat_block": (MG, "image14.png"),
    "getstat_combo": (MG, "image15.png"),
    "getstat_code": (MG, "image16.png"),
    "readout": (MG, "image17.png"),
    "statistics": (MG, "image18.png"),
    "badarg_code": (MG, "image19.png"),
    "badarg_output": (MG, "image20.png"),
    "noenergy_code": (MG, "image21.png"),
    "changebattery_block": (MG, "image22.png"),
    "changebattery_code": (MG, "image23.png"),
    "changebattery_button": (MG, "image24.png"),
    "getstat_blocks": (MG, "image25.png"),
    "getstat_program_code": (MG, "image26.png"),
    "upm2_file": (MG, "image27.png"),
    "battery_output": (MG, "image28.png"),
    "output_file": (MG, "image29.png"),
    "nobatteries_code": (MG, "image30.png"),
    "nobatteries_popup": (MG, "image31.png"),
    "drill_block": (MG, "image33.png"),
    "drill_code": (MG, "image34.png"),
    "drill_button": (MG, "image35.png"),
    "map_supports": (MG, "image42.png"),
    "config_button": (MG, "image43.png"),
    "config_window": (MG, "image44.png"),
    "map_panel": (MS, "image5.png"),
    "island": (MS, "image6.png"),
    "output_panel": (MS, "image4.png"),
}


def prepare_images():
    os.makedirs(IMG, exist_ok=True)
    for name, (folder, file) in SRC.items():
        source = os.path.join(folder, file)
        target = os.path.join(IMG, name + ".png")
        if os.path.exists(source):
            shutil.copyfile(source, target)

    # A kepernyokep-osszeallitas a "Mit hol talal?" reszhez. A kesz osszeallitas
    # a manual_images mappaban marad, ha a reszképek mar nem allnak rendelkezesre.
    parts = ["toolbar.png", "readout.png", "map_supports.png", "statistics.png", "battery_output.png"]
    if not all(os.path.exists(os.path.join(IMG, part)) for part in parts):
        if not os.path.exists(os.path.join(IMG, "overview.png")):
            raise FileNotFoundError("Hianyzik a kepernyokep-osszeallitas.")
        return

    img = Image.open(os.path.join(IMG, "toolbar.png")).convert("RGB")
    left = img.crop((0, 0, 640, 70)).resize((820, 90))

    canvas = Image.new("RGB", (1500, 870), (255, 255, 255))
    canvas.paste(left, (60, 30))

    readout = Image.open(os.path.join(IMG, "readout.png")).convert("RGB").resize((540, 80))
    canvas.paste(readout, (60, 380))

    mapimg = Image.open(os.path.join(IMG, "map_supports.png")).convert("RGB")
    mapimg = mapimg.resize((560, int(560 * mapimg.height / mapimg.width)))
    canvas.paste(mapimg, (60, 170))

    stats = Image.open(os.path.join(IMG, "statistics.png")).convert("RGB")
    stats = stats.resize((500, int(500 * stats.height / stats.width)))
    canvas.paste(stats, (860, 150))

    out = Image.open(os.path.join(IMG, "battery_output.png")).convert("RGB")
    out = out.resize((430, int(430 * out.height / out.width)))
    canvas.paste(out, (60, 500))

    draw = ImageDraw.Draw(canvas)
    try:
        font = ImageFont.load_default(size=26)
    except TypeError:
        font = ImageFont.load_default()

    def badge(x, y, n):
        draw.ellipse([x - 18, y - 18, x + 18, y + 18], fill=(200, 30, 30))
        draw.text((x - 8, y - 14), str(n), fill=(255, 255, 255), font=font)

    def arrow(x1, y1, x2, y2):
        draw.line([x1, y1, x2, y2], fill=(200, 30, 30), width=3)
        draw.polygon([(x2, y2), (x2 - 9, y2 - 5), (x2 - 4, y2 + 6)], fill=(200, 30, 30))

    badge(30, 74, 1)
    arrow(48, 74, 120, 74)
    badge(880, 74, 2)
    arrow(862, 74, 800, 74)
    badge(670, 250, 3)
    arrow(652, 250, 625, 250)
    badge(30, 640, 4)
    arrow(48, 640, 100, 640)
    badge(700, 420, 5)
    arrow(682, 412, 620, 412)
    arrow(718, 412, 856, 412)

    out_path = os.path.join(IMG, "overview.png")
    canvas.save(out_path)


# ---------------------------------------------------------------- dokumentum

prepare_images()

doc = Document()

sec = doc.sections[0]
sec.page_width = Cm(21.0)
sec.page_height = Cm(29.7)
sec.left_margin = Cm(2.3)
sec.right_margin = Cm(2.3)
sec.top_margin = Cm(2.2)
sec.bottom_margin = Cm(2.0)

normal = doc.styles["Normal"]
normal.font.name = "Calibri"
normal.font.size = Pt(10.5)
normal.font.color.rgb = RGBColor(0x1A, 0x1A, 0x1A)
normal.paragraph_format.space_after = Pt(5)
normal.paragraph_format.line_spacing = 1.12
normal.element.rPr.rFonts.set(qn("w:eastAsia"), "Calibri")

for name, size, color, before, after in (
    ("Heading 1", 17, RGBColor(0x1E, 0x39, 0x5B), 20, 8),
    ("Heading 2", 12.5, RGBColor(0x1E, 0x39, 0x5B), 13, 4),
    ("Heading 3", 11, RGBColor(0x33, 0x33, 0x33), 9, 3),
):
    st = doc.styles[name]
    st.font.name = "Calibri"
    st.font.size = Pt(size)
    st.font.bold = True
    st.font.color.rgb = color
    st.paragraph_format.space_before = Pt(before)
    st.paragraph_format.space_after = Pt(after)
    st.paragraph_format.keep_with_next = True

cap = doc.styles["Caption"]
cap.font.name = "Calibri"
cap.font.size = Pt(8.5)
cap.font.italic = True
cap.font.color.rgb = RGBColor(0x59, 0x59, 0x59)
cap.paragraph_format.align = WD_ALIGN_PARAGRAPH.CENTER
cap.paragraph_format.space_before = Pt(2)
cap.paragraph_format.space_after = Pt(12)


def shade(element, color):
    pr = element.get_or_add_tcPr() if hasattr(element, "get_or_add_tcPr") else element
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), color)
    pr.append(shd)


AFTER_TABLE = {"value": False}


def p(text="", style=None, align=None, size=None, italic=False, space_after=None):
    par = doc.add_paragraph(style=style)
    if AFTER_TABLE["value"]:
        par.paragraph_format.space_before = Pt(6)
        AFTER_TABLE["value"] = False
    if text:
        run = par.add_run(text)
        if size:
            run.font.size = Pt(size)
        run.italic = italic
    if align is not None:
        par.alignment = align
    if space_after is not None:
        par.paragraph_format.space_after = Pt(space_after)
    return par


HEADINGS = []


def scan_headings():
    """A forras cimselei sorrendben, hogy a tartalomjegyzek a teljes listat lassa."""
    entries = []
    with open(os.path.abspath(__file__), encoding="utf-8") as handle:
        for line in handle:
            match = re.match(r'h([12])\("([^"]+)"\)', line.strip())
            if match:
                entries.append({"level": int(match.group(1)), "text": match.group(2),
                                "anchor": "sec%d" % (len(entries) + 1)})
    return entries


def _anchor(par, level, text):
    index = len(HEADINGS) + 1
    name = "sec%d" % index
    start = OxmlElement("w:bookmarkStart")
    start.set(qn("w:id"), str(index))
    start.set(qn("w:name"), name)
    par._p.insert(0, start)
    end = OxmlElement("w:bookmarkEnd")
    end.set(qn("w:id"), str(index))
    par._p.append(end)
    HEADINGS.append({"level": level, "text": text, "anchor": name})


def h1(text):
    par = doc.add_heading(text, level=1)
    par.paragraph_format.page_break_before = True
    _anchor(par, 1, text)


def h2(text):
    par = doc.add_heading(text, level=2)
    _anchor(par, 2, text)


def bullets(items):
    for item in items:
        doc.add_paragraph(item, style="List Bullet")


def numbered(items, start=1):
    for i, item in enumerate(items, start):
        par = doc.add_paragraph()
        par.paragraph_format.left_indent = Cm(0.75)
        par.paragraph_format.first_line_indent = Cm(-0.75)
        par.add_run(str(i) + ".  ").bold = False
        par.add_run(item)


def code(lines):
    par = doc.add_paragraph()
    pf = par.paragraph_format
    pf.space_before = Pt(4)
    pf.space_after = Pt(8)
    pf.left_indent = Cm(0.4)
    pf.line_spacing = 1.0
    shade(par._p.get_or_add_pPr(), "F2F2F2")
    for i, line in enumerate(lines):
        run = par.add_run(line)
        run.font.name = "Consolas"
        run.font.size = Pt(9)
        run.element.rPr.rFonts.set(qn("w:eastAsia"), "Consolas")
        if i < len(lines) - 1:
            run.add_break()


def figure(name, caption, width_cm=15.5):
    doc.add_picture(os.path.join(IMG, name + ".png"), width=Cm(width_cm))
    doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
    doc.paragraphs[-1].paragraph_format.space_before = Pt(6)
    doc.paragraphs[-1].paragraph_format.space_after = Pt(0)
    doc.add_paragraph(caption, style="Caption")


def figure_row(name_a, name_b, caption, width_cm=7.4):
    table = doc.add_table(rows=1, cols=2)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    for cell, name in zip(table.rows[0].cells, (name_a, name_b)):
        par = cell.paragraphs[0]
        par.alignment = WD_ALIGN_PARAGRAPH.CENTER
        par.add_run().add_picture(os.path.join(IMG, name + ".png"), width=Cm(width_cm))
    doc.add_paragraph(caption, style="Caption")


def placeholder(text, height_cm=4.6):
    table = doc.add_table(rows=1, cols=1)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    row = table.rows[0]
    row.height = Cm(height_cm)
    row.height_rule = WD_ROW_HEIGHT_RULE.AT_LEAST
    cell = row.cells[0]
    shade(cell._tc, "EDEDED")
    par = cell.paragraphs[0]
    par.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = par.add_run("KÉPHELY")
    run.bold = True
    run.font.size = Pt(9)
    run.font.color.rgb = RGBColor(0x77, 0x77, 0x77)
    doc.add_paragraph(text, style="Caption")
    doc.add_paragraph().paragraph_format.space_after = Pt(4)


def table(headers, rows, widths=None, font_size=9.5):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    hdr = t.rows[0].cells
    for i, head in enumerate(headers):
        hdr[i].text = ""
        par = hdr[i].paragraphs[0]
        run = par.add_run(head)
        run.bold = True
        run.font.size = Pt(font_size)
        shade(hdr[i]._tc, "DCE6F1")
    for row in rows:
        cells = t.add_row().cells
        for i, value in enumerate(row):
            cells[i].text = ""
            par = cells[i].paragraphs[0]
            run = par.add_run(value)
            run.font.size = Pt(font_size)

    for row in t.rows:
        tr_pr = row._tr.get_or_add_trPr()
        tr_pr.append(OxmlElement("w:cantSplit"))

    header_pr = t.rows[0]._tr.get_or_add_trPr()
    header_pr.append(OxmlElement("w:tblHeader"))
    AFTER_TABLE["value"] = True
    if len(rows) <= 8:
        for row in t.rows[:-1]:
            for cell in row.cells:
                for par in cell.paragraphs:
                    par.paragraph_format.keep_with_next = True
    if widths:
        t.autofit = False
        layout = OxmlElement("w:tblLayout")
        layout.set(qn("w:type"), "fixed")
        t._tbl.tblPr.append(layout)
        for row in t.rows:
            for i, width in enumerate(widths):
                row.cells[i].width = Cm(width)
    return t


def toc(pages):
    for entry in TOC_ENTRIES:
        par = doc.add_paragraph()
        pf = par.paragraph_format
        pf.space_before = Pt(0)
        pf.space_after = Pt(14 if entry["level"] == 1 else 4)
        pf.left_indent = Cm(0 if entry["level"] == 1 else 0.7)
        pf.tab_stops.add_tab_stop(Cm(16.2), WD_TAB_ALIGNMENT.RIGHT, WD_TAB_LEADER.DOTS)

        link = OxmlElement("w:hyperlink")
        link.set(qn("w:anchor"), entry["anchor"])
        run = OxmlElement("w:r")
        rpr = OxmlElement("w:rPr")
        color = OxmlElement("w:color")
        color.set(qn("w:val"), "1E395B" if entry["level"] == 1 else "333333")
        rpr.append(color)
        if entry["level"] == 1:
            bold = OxmlElement("w:b")
            rpr.append(bold)
        size = OxmlElement("w:sz")
        size.set(qn("w:val"), "24" if entry["level"] == 1 else "21")
        rpr.append(size)
        run.append(rpr)
        text = OxmlElement("w:t")
        text.set(qn("xml:space"), "preserve")
        text.text = entry["text"]
        run.append(text)
        link.append(run)
        par._p.append(link)

        par.add_run("\t")
        number = pages.get(entry["anchor"], "00")
        par.add_run(str(number))


def add_field(par, instr):
    run = par.add_run()
    begin = OxmlElement("w:fldChar")
    begin.set(qn("w:fldCharType"), "begin")
    run._r.append(begin)

    instr_run = par.add_run()
    text = OxmlElement("w:instrText")
    text.set(qn("xml:space"), "preserve")
    text.text = instr
    instr_run._r.append(text)

    sep_run = par.add_run()
    sep = OxmlElement("w:fldChar")
    sep.set(qn("w:fldCharType"), "separate")
    sep_run._r.append(sep)

    par.add_run("1")

    end_run = par.add_run()
    end = OxmlElement("w:fldChar")
    end.set(qn("w:fldCharType"), "end")
    end_run._r.append(end)


# ---------------------------------------------------------------- cimlap

for _ in range(5):
    p("")

title = p("PrograMiner 2.0", align=WD_ALIGN_PARAGRAPH.CENTER, size=34)
title.paragraph_format.space_after = Pt(6)
sub = p("Felhasználói kézikönyv", align=WD_ALIGN_PARAGRAPH.CENTER, size=20)
sub.paragraph_format.space_after = Pt(28)

p("A MineScript nyelvi kiterjesztése és a megrendelői funkció",
  align=WD_ALIGN_PARAGRAPH.CENTER, size=13, italic=True)
p("")
p("Dusza Árpád Országos Programozói Emlékverseny", align=WD_ALIGN_PARAGRAPH.CENTER, size=11)
p("2026/2027, II. forduló", align=WD_ALIGN_PARAGRAPH.CENTER, size=11)

# ---------------------------------------------------------------- 1

h1("1  Újdonságok")

p("A PrograMiner 2.0 az I. forduló fejlesztői környezetére épül. Két bővítést tartalmaz: a MineScript "
  "nyelv lista típusát és a bányászathoz kapcsolódó új műveleteket. A bővítések az I. fordulós programok "
  "viselkedését nem változtatják meg.")

figure("creator_v2",
       "1.1. kép. A Version 2 (.upm2) bemeneti fájl adatai az Input File Creatorban. Az első négy sor "
       "energiaértékeket, akkumulátorokat és fúróélettartamot tartalmaz. Ezek az adatok szabják meg, "
       "mennyit fúrhat és hány akkumulátort használhat a robot.", 15.0)

h2("1.1  Annyi adat, amennyi a bányában kell")
p("A list típusú változó futás közben vesz fel új elemeket. A program így nem függ attól, hány "
  "változónevet tartalmaz a forrás.")

h2("1.2  Új járat a kőzetben")
p("A drill forward utasítás kőzetfúróval vagy aranyfúróval vág utat. A robot a kőzet típusához "
  "választott fejjel dolgozik.")

h2("1.3  Vágat, amely nem omlik be")
p("A place support utasítás támasztékot helyez a robot mezejére. A támaszték beleszámít a beomlás "
  "feltételébe, ezért a megerősített vágat nem szakad be.")

# ---------------------------------------------------------------- 2

TOC_ENTRIES = scan_headings()

PAGES = {}
_pages_file = os.path.join(HERE, "toc_pages.json")
if os.path.exists(_pages_file):
    with open(_pages_file, encoding="utf-8") as handle:
        PAGES = json.load(handle)

h1("2  Tartalomjegyzék")
p("A referencia fejezetei az 5. pontban külön alcímet kaptak. A hibaüzenetek és a hibakódok "
  "a 6. pontban találhatók.")
toc(PAGES)

# ---------------------------------------------------------------- 3

h1("3  Indítás és a kezelőfelület ismertetése")

h2("3.1  Követelmények és indítás")
p("Az alkalmazás Windows 11 alatt fut. A fordításhoz .NET 10 SDK, a futtatáshoz .NET 10 "
  "futtatókörnyezet szükséges. A fordítás és az indítás pontos lépései a build.md fájlban szerepelnek.")

p("Indítás után a Start képernyő jelenik meg két gombbal: Open editor és Open file creator.")
figure("start", "3.1. kép. A Start képernyő. Az Open editor a szerkesztőt, az Open file creator a "
                "bemeneti fájl készítőjét nyitja meg.", 13.0)

p("Az Open editor gomb után megjelenő ablakban három gomb van. A Select file to start from gomb "
  "fájlválasztót nyit. A Start from empty file gomb egy üres, 15 sorból és 15 oszlopból álló pályát tölt be. "
  "A Cancel gomb visszatér a Start képernyőre.")

h2("3.2  A demópálya betöltése")
p("A kézikönyv demópályája a 4. fejezetben készül el. A betöltés lépései: Start, majd Open editor, "
  "majd Select file to start from, majd a fájl kiválasztása.")
p("A betöltött pálya a Robot panelen jelenik meg. A robotot a nyíl ikon jelöli, a nézési irányát a "
  "nyíl iránya mutatja. A már látott mezők színesek, a még nem látott mezők sötétek.")

doc.add_page_break()
h2("3.3  Mit hol talál?")
p("A 3.2. kép a kezelőfelület öt részét jelöli.")
figure("overview", "3.2. kép. A kezelőfelület öt része: 1 a szerkesztő és a nézetváltás, 2 a futtatás "
                   "és a léptetés, 3 a robot helye, 4 az Output panel, 5 az állapotadatok.", 16.0)

table(
    ["Jel", "Rész", "Mit mutat"],
    [
        ["1", "Blocks paletta, Text View, Block View",
         "A program szerkesztése. A két nézetváltó gomb ugyanazt a programot mutatja."],
        ["2", "Step, Run, Slow run, Speed",
         "A program futtatása. A Step egy utasítást hajt végre, a Run a program végéig fut."],
        ["3", "A Robot panel térképe",
         "A robot helye, nézési iránya és a pálya mezői."],
        ["4", "Output",
         "A print utasítások értékei és a hibaüzenetek."],
        ["5", "BATTERY, DRILL, GOLD, Statistics",
         "A robot állapota futás közben."],
    ],
    widths=[1.2, 5.3, 9.0],
)

p("A panelek fejlécében lévő nyíl összecsukja és kinyitja a panelt. A panelek határán húzható "
  "elválasztó osztja újra a helyet.")
p("A Config ablak külön nézetben nyílik meg. A Robot panel jobb alsó sarkában lévő Config gomb nyitja meg.")
figure("config_window", "3.3. kép. A Config ablak hét energiaköltséggel, a Save, a Reset to default és "
                        "a Back gombbal.", 13.0)

h2("3.4  A helyes kezdőállapot")
p("Betöltés után a Robot panel három állapotmezőt mutat. A BATTERY a használatban lévő akkumulátor "
  "töltöttsége, a DRILL a kiválasztott fúró típusa és tartóssága, a GOLD a felvett aranyrögök száma. "
  "A Statistics panelen a Gold mined sor a felvett aranyrögök számát, a Batteries left sor a még ki "
  "nem használt akkumulátorok számát mutatja.")
figure("readout", "3.4. kép. A Robot panel három állapotmezője egy betöltött pályán.", 9.0)
p("A 4. fejezet pályáján a BATTERY 2000, a DRILL Wall 100%, a GOLD 0@ értéket mutat. Ha a fájl "
  "Version 1 (.txt), a BATTERY mező Not defined értéket mutat, mert ez a fájlváltozat nem tartalmaz "
  "energiaadatot.")

# ---------------------------------------------------------------- 4

h1("4  Az első robotprogram elkészítése és futtatása")

h2("4.1  Cél, pálya és elvárt eredmény")
p("A program beolvassa a robot előtti mező típusát, kifúrja a kőzetet, majd mindkét értéket egy "
  "listában tárolja.")
p("Pálya: 3 oszlop és 3 sor. A felső sor balról: robot, sima kifúrható kőzet, nem átfúrható kőzet. "
  "Az alsó két sor minden mezője nem átfúrható kőzet. A robot jobbra néz.")
p("Beállítások: Version 2 (.upm2), egy akkumulátor 2000 egységgel, Rock drill 100, Gold drill 20, "
  "alapértelmezett energiaértékek.")
p("Elvárt eredmény: az Output a 0, majd a -1 értéket mutatja. A Values panelen a fields változó típusa "
  "list, értéke [0, -1]. A DRILL mező Wall 99%. A kőzet helyén üres mező lesz.")

h2("4.2  A pálya elkészítése")
numbered([
    "A Start képernyőn az Open file creator gomb.",
    "A File version listában a Version 2 (.upm2) elem.",
    "A Map rész X mezőjében 3, az Y mezőjében 3.",
    "A % ecsettel a felső sor középső mezője.",
    "A # ecsettel a felső sor jobb szélső mezője és az alsó két sor mindhárom mezője.",
    "A Robot ecsettel a felső sor bal szélső mezője.",
    "Az Export gomb, majd a fájlnév megadása: elso.upm2.",
])
p("A Robot ecset mindig jobbra néző robotot helyez el. A pályán pontosan egy robotmező lehet.")
figure("map_panel", "4.1. kép. A Map rész a Creatorban: X és Y méretmező, ecsetek és pályarács. "
                    "A képen a 15 sorból és 15 oszlopból álló alapméret látható.", 9.0)

h2("4.3  A program beírása")
numbered([
    "Az Open editor gomb, majd a Select file to start from gomb, majd az elso.upm2 fájl.",
    "A Text View gomb.",
    "A szerkesztőmezőbe kattintás, majd a következő nyolc sor beírása.",
])
code([
    "set fields to list",
    "set w to checkWall",
    "add w to fields",
    "print item 0 of fields",
    "drill forward 1",
    "set w to checkWall",
    "add w to fields",
    "print item 1 of fields",
])
p("Az új fájl nem tartalmaz kódot, ezért a programterület üres. A behúzásra itt nincs szükség, "
  "mert a programban nincs ciklus és feltétel.")

placeholder("4.2. kép. A kész program a Text Viewban: a nyolc sor, alatta a CodeStatus "
            "The code is syntactically correct. üzenete.", 3.8)

h2("4.4  A futtatás és az eredmény ellenőrzése")
p("A Run gomb a teljes programot lefuttatja. A Step gomb egyetlen utasítást hajt végre, így a "
  "változók értéke lépésenként követhető.")
table(
    ["Hol", "Mit kell látni"],
    [
        ["Output", "0, majd -1"],
        ["Values", "fields, list, [0, -1]"],
        ["DRILL", "Wall 99%"],
        ["Térkép", "a kőzet helyén üres mező"],
    ],
    widths=[4.0, 11.5],
)
p("A 0 a sima kifúrható kőzetet jelenti. A fúrás után a mező üres lesz, ezért a második checkWall "
  "értéke -1. A két érték egy listában marad meg, pedig a program csak egy w változónevet használ.")
p("A robot helye nem változik, mert a drill forward nem lépteti a robotot. A BATTERY értéke a "
  "beállított energiaköltségek szerint csökken.")

placeholder("4.3. kép. A futás utáni állapot: az Outputon a 0 és a -1 érték, a Values panelen a "
            "fields sor, a DRILL mezőn a Wall 99% felirat.", 4.2)
placeholder("4.4. kép. A pálya a fúrás előtt és után: a bal oldali képen a % mező, a jobb oldalin "
            "ugyanazon a helyen üres mező.", 3.8)

# ---------------------------------------------------------------- 5

h1("5  Az új funkciók referenciája")
p("Minden alfejezet ugyanazt a négy kérdést válaszolja meg: mire való a funkció, hol érhető el, "
  "mit kell megadni, és miből látszik az eredmény.")

h2("5.1  A list típus")
p("Mire való: több érték tárolása egyetlen változóban, a program futása közben változó elemszámmal.")
p("Hol érhető el: a Lists palettán hat blokk: list, add, remove, removeAt, insert és replace. Az "
  "Expressions palettán az item of, a length of és a contains értékblokk. Text Viewban a lenti utasítások.")
p("Mit kell megadni: a lista nevét, az elemet és az indexet. Az index 0-tól indul.")
p("Miből látszik az eredmény: a Values panel a lista típusát és teljes tartalmát mutatja, például "
  "[0, -1]. A print utasítás az Output panelre írja az értéket.")

table(
    ["Művelet", "Példa", "Hatás"],
    [
        ["Lista létrehozása", "set route to list", "Üres lista létrehozása."],
        ["Elem hozzáadása", "add 3 to route", "Az elem a lista végére kerül."],
        ["Elem törlése érték szerint", "remove 3 from route", "Az első ilyen értékű elem törlése."],
        ["Elem törlése index szerint", "removeAt 0 from route", "A megadott indexű elem törlése."],
        ["Teljes lista törlése", "removeAt all from route", "Minden elem törlése."],
        ["Beszúrás", "insert 9 at 0 in route", "Az elem a megadott indexre kerül."],
        ["Csere", "replace 0 in route with 9", "A megadott indexű elem cseréje."],
        ["Elem kiolvasása", "item 0 of route", "A megadott indexű elem értéke."],
        ["Elemszám", "length of route", "A lista elemszáma."],
        ["Tartalmazás", "route contains 9", "Logikai érték: szerepel-e az elem."],
        ["Lista a listában", "add list to route", "A lista újabb, üres listát tartalmaz."],
    ],
    widths=[4.6, 5.4, 5.5],
)
p("A tartományon kívüli index E_OUT_OF_RANGE hibát ad. A hiányzó elem törlése E_LIST_DOES_NOT_CONTAIN "
  "hibát ad. Ha a megadott név nem lista, a hiba E_BAD_ARG.")
p("A remove csak az első előfordulást törli. A removeAt all a teljes listát üríti.")
placeholder("5.1. kép. A Lists paletta a hat blokkal, alatta egy set blokk a list értékblokkal.", 4.4)
placeholder("5.2. kép. A Values panel egy lista típusú változóval, például fields, list, [0, -1].", 3.6)

h2("5.2  drill forward")
p("Mire való: a robot előtti kőzet kifúrása.")
p("Hol érhető el: a Movement and actions palettán a drill forward blokk, a blokk listájában Rock drill "
  "vagy Gold drill. Text Viewban: drill forward 1 a kőzetfúróhoz, drill forward 2 az aranyfúróhoz. "
  "A Robot panelen a Drill gomb és a mellette lévő lista ugyanezt a műveletet végzi kézi vezérléssel.")
p("Mit kell megadni: a fúró típusát. A robot előtti mezőnek kőzetnek kell lennie: sima kifúrható "
  "kőzet (%), aranyat tartalmazó kőzet ($) vagy nem átfúrható kőzet (#).")
p("Miből látszik az eredmény: a sima kőzet helyén üres mező lesz, az aranyat tartalmazó kőzet helyén "
  "aranyrög (@) marad. A DRILL mező százaléka csökken.")
p("A fúró tartóssága minden fúrásnál 1 egységgel csökken. Hibás fúrótípussal 2 egységgel csökken.")
p("Nem átfúrható kőzetnél a hiba E_CANNOT_BREAK. Üres mezőnél a hiba E_NO_WALL. Elfogyott fúrónál a "
  "hiba E_DRILL_USE_AFTER_BREAKING. Az aranyrögöt a mine here utasítás szedi fel.")
figure_row("drill_block", "drill_code",
           "5.3. kép. A drill forward blokk a fúró választólistájával, és ugyanez a sor Text Viewban.", 7.2)
figure("drill_button", "5.4. kép. A Robot panel Drill gombja és a fúrót választó lista.", 6.5)

h2("5.3  place support")
p("Mire való: a vágat megerősítése a beomlás ellen.")
p("Hol érhető el: a Movement and actions palettán a place support blokk. A Robot panelen a "
  "Place Support gomb.")
p("Mit kell megadni: semmit. A támaszték a robot aktuális mezejére kerül. Aranyrögös mezőre is "
  "tehető, az arany ezután is felvehető.")
p("Miből látszik az eredmény: a mezőn támaszték ikon jelenik meg. A BATTERY a Place support "
  "költségével csökken.")
p("Egy mezőn csak egy támaszték lehet. Második támasztéknál a hiba E_SUPPORT_ALREADY_EXISTS.")
figure("map_supports", "5.5. kép. A pálya támasztékokkal. A támaszték a mező felső részén jelenik meg.",
       8.0)

h2("5.4  Beomlás")
p("Mire való: a nem megerősített vágat beomlik, és a program leáll.")
p("Hol érhető el: a beomlás feltétele minden fúrásnál ellenőrződik, külön utasítás nélkül.")
p("Mit kell megadni: semmit.")
p("Miből látszik az eredmény: Warning ablak az E_CAVE_IN üzenettel. A program leáll, a pálya a "
  "betöltött állapotra áll vissza, a Statistics értékei nullázódnak.")
p("A fúrás beomlást okoz, ha a kifúrni kívánt mező nyolc szomszédja közül legalább hat üres. A "
  "támasztékos mező nem számít üresnek, a pályán kívüli mező igen.")
p("A beomlás után a Run gomb újraindítja a programot.")
placeholder("5.6. kép. A Warning ablak az E_CAVE_IN üzenettel, a bezárt pálya fölött.", 4.4)

h2("5.5  change battery és getStat")
p("Mire való: az akkumulátor cseréje, illetve az akkumulátor és a fúrófejek állapotának beolvasása.")
p("Hol érhető el: a Movement and actions palettán a change battery blokk, a Robot panelen a "
  "Change Battery gomb. A getStat nem önálló palettablokk: egy értékblokk listájában a not helyett választható." )
p("Mit kell megadni: a change battery blokkhoz semmit. A getStat blokkhoz egy egész számot: 0, 1, 2 "
  "vagy 3.")
table(
    ["getStat érték", "Mit ad vissza"],
    [
        ["0", "A még ki nem használt akkumulátorok száma."],
        ["1", "A használatban lévő akkumulátor töltöttsége."],
        ["2", "A kőzetfúró fej élettartama."],
        ["3", "Az aranyfúró fej élettartama."],
    ],
    widths=[4.0, 11.5],
)
p("Miből látszik az eredmény: a BATTERY, a DRILL és a GOLD mező az új értéket mutatja. A getStat "
  "eredménye a Values panelen jelenik meg, ha a program változóba teszi.")
p("Az akkumulátor váltás nem fogyaszt energiát. A robot az éppen használt akkumulátort a benne maradó "
  "energiával együtt eldobja, és a következőre vált. Ha nincs több akkumulátor, a hiba E_NO_BATTERIES.")
p("A 0 és a 3 közé nem eső értéknél a hiba E_BAD_ARG.")
figure_row("getstat_block", "getstat_combo",
           "5.7. kép. A getStat értékblokk, és a blokk listája, amelyben a not helyett a getStat választható.", 7.2)
figure("getstat_blocks", "5.8. kép. Egy program, amely a getStat 1 értékét figyeli, és 10 alatt "
                         "akkumulátort vált.", 7.5)
figure("output_file", "5.9. kép. A kimeneti fájl ugyanabból a futásból. Az akkumulátor váltása után "
                      "az érték 47-re ugrik.", 6.5)

h2("5.6  checkWall")
p("Mire való: a robot előtti mező típusának beolvasása.")
p("Hol érhető el: az Expressions palettán a checkWall értékblokk. A Robot panelen a Check wall gomb.")
p("Mit kell megadni: semmit. A blokk argumentum nélküli.")
p("Miből látszik az eredmény: a blokk értéke a Values panelen, illetve print utasítással az Outputon "
  "jelenik meg. A kézi Check wall gomb eredménye az Outputra kerül.")
table(
    ["Érték", "Mit jelent"],
    [
        ["0", "Sima kifúrható kőzet."],
        ["1", "Aranyat tartalmazó kőzet."],
        ["2", "Nem átfúrható kőzet, azaz fal."],
        ["-1", "Nincs fal: üres mező, aranyrög vagy a pályán kívüli mező."],
    ],
    widths=[3.0, 12.5],
)
figure_row("checkwall_block", "checkwall_set",
           "5.10. kép. A checkWall értékblokk, és ugyanaz egy set blokkban.", 7.2)
figure("checkwall_button", "5.11. kép. A Check wall gomb a Robot panelen.", 6.0)

h2("5.7  Az energia rendszer és a Config ablak")
p("Mire való: a műveletek energiafogyasztásának beállítása.")
p("Hol érhető el: a Robot panel Config gombja nyitja meg a Config ablakot. Az Input File Creator "
  "Energy definitions része ugyanezeket az értékeket írja a fájlba.")
p("Mit kell megadni: hét értéket. A csúszka 0 és 20 között állít, a mellette lévő számmező 0 és "
  "999 999 között fogad egész számot.")
table(
    ["Sor", "Művelet"],
    [
        ["1", "Idle mode"],
        ["2", "Move"],
        ["3", "Rotate"],
        ["4", "Rock with gold drilling"],
        ["5", "Simple rock drilling"],
        ["6", "Picking up gold (Mine Here)"],
        ["7", "Place support"],
    ],
    widths=[2.0, 12.5],
)
p("Miből látszik az eredmény: a BATTERY mező a következő művelet után az új értéket mutatja.")
p("A Save menti az értékeket a futáshoz. A Reset to default az alapértékeket állítja vissza. A Back "
  "bezárja az ablakot.")
p("A Version 1 (.txt) fájl nem tartalmaz energiaadatot. Ilyenkor a Config ablak tetején a "
  "This file defines no power configuration. üzenet és a Load default power configuration gomb jelenik meg.")
p("A Version 1 fájl betöltésekor az energia rendszer kikapcsol. A Config ablakban megadott értékek a "
  "fájlba nem kerülnek bele.")
figure("creator_energy", "5.12. kép. Az Energy definitions rész a Creatorban: hét energiasor, az "
                         "akkumulátorok és a fúrófejek élettartama.", 15.0)
figure("creator_v1", "5.13. kép. Version 1 fájlnál az Energy definitions rész figyelmeztetést és "
                     "az Enable energy definitions (convert to v2) gombot mutat.", 14.0)

h2("5.8  Az Input File Creator és az UPM2 fájl")
p("Mire való: bemeneti fájl készítése és módosítása a felületen.")
p("Hol érhető el: a Start képernyőn az Open file creator gomb.")
p("Mit kell megadni: a fájl verzióját, az energiaadatokat, az akkumulátorokat, a fúrók tartósságát, "
  "a pályát és a kódot.")
table(
    ["Sor", "Tartalom"],
    [
        ["1", "Hét energiaérték: Idle mode, Move, Rotate, Rock with gold drilling, Simple rock "
              "drilling, Picking up gold (Mine Here), Place support."],
        ["2", "Az akkumulátorok induló energiaértéke, legfeljebb nyolc érték."],
        ["3", "A kőzetfúró fej élettartama."],
        ["4", "Az aranyfúró fej élettartama."],
        ["5", "A pálya mérete: magasság és szélesség."],
        ["6 és tovább", "A pálya sorai, majd a program sorai."],
    ],
    widths=[2.6, 12.9],
)
p("Az értékeket vessző választja el. Minden érték nemnegatív egész szám. Az akkumulátor mérete 1 és "
  "100 000 közé esik. A fúró élettartama 1 és 999 999 közé esik. A pálya mérete 1 és 15 közé esik.")
p("A hiányos energia sort a program alapértelmezett értékekkel egészíti ki. A hetedik értéknél többet "
  "figyelmen kívül hagy.")
p("A pálya jelei: . üres mező, % sima kifúrható kőzet, $ aranyat tartalmazó kőzet, # nem átfúrható "
  "kőzet, @ aranyrög, > < ^ v robot és nézési irány. A támasztéknak nincs saját jele, a program a "
  "koordinátáit tárolja.")
p("Miből látszik az eredmény: a File preview a kész fájl tartalmát mutatja. Az Export gomb a File "
  "version szerinti kiterjesztéssel menti a fájlt (.upm2 vagy .txt). Az Export csak érvényes pálya és "
  "kód esetén aktív.")
figure("creator_full", "5.14. kép. Az Input File Creator teljes felülete: energiaadatok, pálya, kód "
                       "és a fájl előnézete.", 14.5)
figure("upm2_file", "5.15. kép. Egy UPM2 fájl első sorai a szövegszerkesztőben: az első sor az "
                    "energiaértékek, a második az akkumulátorok, a harmadik és a negyedik a fúrók élettartama.", 6.8)

h2("5.9  Statistics")
p("Mire való: a futás összesített adatainak és a fontos értékek alakulásának követése.")
p("Hol érhető el: a Robot panel alsó része.")
p("Mit kell megadni: semmit. A panel a futás közben folyamatosan frissül.")
p("Miből látszik az eredmény: a sorok és a görbék a futás előrehaladtával változnak.")
figure("statistics", "5.16. kép. A Statistics panel a Gold mined és a Batteries left sorral, valamint "
                     "a három görbével.", 5.8)
table(
    ["Felirat", "Mit mutat"],
    [
        ["Gold mined", "A felvett aranyrögök száma."],
        ["Batteries left", "A még ki nem használt akkumulátorok száma."],
        ["Battery %", "A használatban lévő akkumulátor töltöttsége."],
        ["Rock drill", "A kőzetfúró fej élettartama."],
        ["Gold drill", "Az aranyfúró fej élettartama."],
    ],
    widths=[4.0, 11.5],
)

# ---------------------------------------------------------------- 6

h1("6  Hibaelhárítás")
p("A hibaüzenet az Output panelen, a Warning ablakban vagy az Input File Creator állapotsorában "
  "jelenik meg. A kimeneti fájlban a hiba sorszáma és a hibakód is szerepel, például E_NO_ENERGY.")
p("A program hiba után leáll. A hiba kijavítása után a Run gomb indítja újra. Ha a pálya is "
  "megváltozott, a Load new gombbal tölthető be újra a fájl.")

table(
    ["Mit látok?", "Mi lehet az oka?", "Mit tegyek?"],
    [
        ["Warning ablak: Incorrect or corrupted file contents detected. Please select a different file!",
         "A kiválasztott fájl szerkezete hibás: hiányos a fejléc, rossz a pálya mérete, vagy nincs "
         "benne robot.",
         "A Select file to start from gombbal másik fájl választható. A Start képernyő változatlanul "
         "használható, a munka folytatható."],
        ["Warning ablak: Incorrect or corrupted file contents detected. The current content was kept.",
         "Az Import values from file által beolvasott fájl szerkezete hibás.",
         "A Creator megtartotta a korábbi tartalmat. A hiba javítása vagy másik fájl importálása után "
         "a munka folytatható."],
        ["A Map alatt: The map has no robot cell. Paint exactly one robot.",
         "A pályán nincs robotmező.",
         "A Robot ecsettel egy mező megjelölése. Ezután az Export ismét aktív."],
        ["A Map alatt: The map is syntactically incorrect: it has 2 robot cells. Keep exactly one.",
         "A pályán több robotmező van.",
         "A felesleges robotmező átfestése üres mezőre. A szám a hibás mezők számát mutatja."],
        ["Az Export gomb fölött: Version 2 needs at least one battery.",
         "Nincs megadva akkumulátor.",
         "Az Add battery gombbal új akkumulátor. Az Export ezután aktív."],
        ["Az Export gomb fölött: A battery size is outside the supported range.",
         "Az akkumulátor mérete 1 alatt vagy 100 000 felett van.",
         "A Size mező javítása. Az Export ezután aktív."],
        ["Az Export gomb fölött: An action energy cost is outside the supported range.",
         "Valamelyik energiaköltség 999 999 felett van.",
         "A megfelelő számmező javítása."],
        ["Az Export gomb fölött: A drill durability is outside the supported range.",
         "Valamelyik fúró élettartama 1 alatt vagy 999 999 felett van.",
         "A Rock drill vagy a Gold drill mező javítása."],
        ["A Code alatt: Line 3: Invalid argument.",
         "A megadott sorban érvénytelen az argumentum, például drill forward 3.",
         "A sor javítása. A drill forward után 1 vagy 2 állhat. A CodeStatus a hiba megszűnése után a "
         "The code is syntactically correct. üzenetet mutatja."],
        ["Output: Error: E_BAD_ARG",
         "Érvénytelen argumentum, például getStat 10 vagy drill forward 0.",
         "A getStat értéke 0 és 3 közé, a drill forward értéke 1 vagy 2 közé kerüljön. A Run gombbal "
         "a program újraindítható."],
        ["Output: Error: E_NO_ENERGY",
         "A művelet költsége nagyobb, mint a használatban lévő akkumulátor töltöttsége.",
         "A Config ablakban csökkenthető a költség, vagy a programban change battery utasítás "
         "váltathat akkumulátort. A Run gombbal a program újraindítható."],
        ["Output: Error: E_NO_BATTERIES",
         "A change battery utasításnál nincs több akkumulátor.",
         "A Creatorban további akkumulátor adható a fájlhoz. A program addig is futtatható, amíg a "
         "váltás el nem fogy."],
        ["Warning ablak: E_CAVE_IN",
         "A fúrás beomlást okoz: a kifúrni kívánt mező körül legalább hat üres mező van.",
         "A szomszédos mezők megerősítése place support utasítással. A pálya a betöltött állapotra "
         "állt vissza, a Run gombbal a program újraindítható."],
        ["Output: Error: E_SUPPORT_ALREADY_EXISTS",
         "A robot mezején már van támaszték.",
         "A támaszték másik mezőre kerüljön, vagy a place support utasítás maradjon el."],
        ["Output: Error: E_DRILL_USE_AFTER_BREAKING",
         "A kiválasztott fúró élettartama elfogyott.",
         "A másik fúró használata, vagy új fájl nagyobb fúró-élettartammal."],
        ["Output: Error: E_CANNOT_BREAK",
         "A robot előtti mező nem átfúrható kőzet (#).",
         "A robot másik irányba fordulása, vagy a fúrás elhagyása."],
        ["Output: Error: E_NO_WALL",
         "A robot előtt nincs kőzet.",
         "A checkWall értékének ellenőrzése a fúrás előtt, és a fúrás csak kőzetnél."],
        ["Output: Error: E_OUT_OF_RANGE",
         "A lista indexe a lista hosszán kívül van.",
         "Az index 0 és a length of lista mínusz egy közé kerüljön."],
        ["Output: Error: E_LIST_DOES_NOT_CONTAIN",
         "A remove olyan elemet keres, amely nincs a listában.",
         "A contains ellenőrzés a törlés előtt, vagy a megfelelő elem megadása."],
    ],
    widths=[6.4, 5.2, 4.9],
    font_size=8.5,
)

p("A kimeneti fájlban a hibás sor száma és a hibakód áll, például 4 turn by 1 E_NO_ENERGY. "
  "A fájl végén az EOR sor zárja a futást.", size=9.5)

figure("nobatteries_popup", "6.1. kép. Az E_NO_BATTERIES hibaüzenet.", 5.5)

# ---------------------------------------------------------------- lablec

footer = sec.footer
fp = footer.paragraphs[0]
fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
fp.add_run("PrograMiner 2.0 felhasználói kézikönyv   |   ")
add_field(fp, "PAGE")
fp.add_run(" / ")
add_field(fp, "NUMPAGES")

settings = doc.settings.element
update = OxmlElement("w:updateFields")
update.set(qn("w:val"), "true")
settings.append(update)

out = os.path.join(HERE, "felhasznaloi_kezikonyv.docx")
doc.save(out)
print("kesz:", out)
