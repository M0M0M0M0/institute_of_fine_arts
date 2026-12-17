# Fills the eProject Word template with the rendered report.
# Usage: py to_docx.py <template.docx> <rendered.html> <output.docx>
# Keeps the cover page and the table of contents of the template; replaces everything from the first
# Heading 1 ("Acknowledgements") with the report. Headings keep their own numbers in the text, so the
# template's automatic heading numbering is switched off for them.
import sys, re, io, base64, copy
from html.parser import HTMLParser
import docx
from docx.shared import Pt, Inches, RGBColor
from docx.oxml.ns import qn
from docx.oxml import OxmlElement
from docx.text.paragraph import Paragraph
from docx.enum.text import WD_ALIGN_PARAGRAPH

TEMPLATE, HTML, OUT = sys.argv[1:4]
CONTENT_WIDTH_IN = 5.7
CONTENT_DXA = int(CONTENT_WIDTH_IN * 1440)

# ---------- tiny HTML tree ----------
class Node:
    def __init__(self, tag, attrs=None, parent=None):
        self.tag, self.attrs, self.parent, self.children = tag, dict(attrs or {}), parent, []

VOID = {"img", "br", "meta", "hr", "input"}
class Builder(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.root = Node("root"); self.cur = self.root
    def handle_starttag(self, tag, attrs):
        n = Node(tag, attrs, self.cur); self.cur.children.append(n)
        if tag not in VOID: self.cur = n
    def handle_endtag(self, tag):
        n = self.cur
        while n is not self.root and n.tag != tag: n = n.parent
        if n is not self.root: self.cur = n.parent
    def handle_data(self, data):
        self.cur.children.append(data)

b = Builder(); b.feed(open(HTML, encoding="utf-8").read()); root = b.root

# ---------- document ----------
d = docx.Document(TEMPLATE)
body = d.element.body
children = list(body.iterchildren())
first_h1 = next(i for i, el in enumerate(children)
                if el.tag == qn("w:p") and Paragraph(el, d).style.name == "Heading 1")
appendix_ppr = None
for el in children:
    if el.tag == qn("w:p") and Paragraph(el, d).text.strip() == "Appendix":
        appendix_ppr = copy.deepcopy(el.find(qn("w:pPr")))
for el in children[first_h1:]:
    if el.tag != qn("w:sectPr"):
        body.remove(el)
# drop the template's instruction notes before the contents
for el in children[:first_h1]:
    if el.tag == qn("w:p") and Paragraph(el, d).text.strip().startswith(("<This is the template", "<Remember to update")):
        body.remove(el)
sectPr = body.find(qn("w:sectPr"))

def add_el(el):
    sectPr.addprevious(el); return el

def new_par(style=None):
    p = Paragraph(add_el(OxmlElement("w:p")), d)
    if style: p.style = d.styles[style]
    return p

def no_numbering(p):
    ppr = p._p.get_or_add_pPr()
    num = OxmlElement("w:numPr")
    for tag, val in (("w:ilvl", "0"), ("w:numId", "0")):
        e = OxmlElement(tag); e.set(qn("w:val"), val); num.append(e)
    ppr.insert(0, num) if ppr.find(qn("w:pStyle")) is None else ppr.find(qn("w:pStyle")).addnext(num)

# bullet / numbered list definitions
numbering = d.part.numbering_part.element
def make_list(fmt, text):
    ids = [int(a.get(qn("w:abstractNumId"))) for a in numbering.findall(qn("w:abstractNum"))]
    aid = max(ids + [0]) + 1
    a = OxmlElement("w:abstractNum"); a.set(qn("w:abstractNumId"), str(aid))
    lvl = OxmlElement("w:lvl"); lvl.set(qn("w:ilvl"), "0")
    for tag, val in (("w:start", "1"), ("w:numFmt", fmt), ("w:lvlText", text), ("w:lvlJc", "left")):
        e = OxmlElement(tag); e.set(qn("w:val"), val); lvl.append(e)
    ppr = OxmlElement("w:pPr"); ind = OxmlElement("w:ind"); ind.set(qn("w:left"), "720"); ind.set(qn("w:hanging"), "360"); ppr.append(ind); lvl.append(ppr)
    a.append(lvl)
    first_num = numbering.find(qn("w:num"))
    (first_num.addprevious(a) if first_num is not None else numbering.append(a))
    nids = [int(n.get(qn("w:numId"))) for n in numbering.findall(qn("w:num"))]
    nid = max(nids + [0]) + 1
    n = OxmlElement("w:num"); n.set(qn("w:numId"), str(nid))
    an = OxmlElement("w:abstractNumId"); an.set(qn("w:val"), str(aid)); n.append(an); numbering.append(n)
    return nid

def list_par(num_id):
    p = new_par()
    ppr = p._p.get_or_add_pPr(); num = OxmlElement("w:numPr")
    for tag, val in (("w:ilvl", "0"), ("w:numId", str(num_id))):
        e = OxmlElement(tag); e.set(qn("w:val"), val); num.append(e)
    ppr.append(num)
    p.paragraph_format.space_after = Pt(2)
    return p

# ---------- inline text ----------
def inline(p, node, fmt=None, size=None):
    fmt = fmt or {}
    for c in node.children if isinstance(node, Node) else [node]:
        if isinstance(c, str):
            t = re.sub(r"\s+", " ", c)
            if not t: continue
            r = p.add_run(t)
            r.bold = fmt.get("b"); r.italic = fmt.get("i")
            if fmt.get("code"): r.font.name = "Consolas"
            if size: r.font.size = size
        elif c.tag == "br":
            p.add_run().add_break()
        elif c.tag == "img":
            continue
        else:
            f = dict(fmt)
            if c.tag in ("b", "strong"): f["b"] = True
            if c.tag in ("i", "em"): f["i"] = True
            if c.tag == "code": f["code"] = True
            inline(p, c, f, size)
    # trim leading space of the paragraph
    if p.runs and p.runs[0].text.startswith(" "): p.runs[0].text = p.runs[0].text.lstrip()

def text_of(n):
    return "".join(c if isinstance(c, str) else text_of(c) for c in n.children)

# ---------- blocks ----------
def image_par(img):
    m = re.match(r"data:image/(\w+);base64,(.*)", img.attrs["src"], re.S)
    data = base64.b64decode(m.group(2))
    # natural size from the PNG header
    w, h = int.from_bytes(data[16:20], "big"), int.from_bytes(data[20:24], "big")
    css_w = int(re.sub(r"\D", "", img.attrs.get("width") or img.attrs.get("style", "620")) or 620)
    width_in = min(CONTENT_WIDTH_IN, css_w / 96 * 0.95)
    height_in = width_in * h / w
    if height_in > 8.6:  # keep tall pictures on one page
        width_in *= 8.6 / height_in
    p = new_par(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(io.BytesIO(data), width=Inches(width_in))
    p.paragraph_format.keep_with_next = True

def set_cell_borders(tbl):
    tblPr = tbl._tbl.tblPr
    borders = OxmlElement("w:tblBorders")
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        e = OxmlElement(f"w:{edge}"); e.set(qn("w:val"), "single"); e.set(qn("w:sz"), "4"); e.set(qn("w:color"), "999999")
        borders.append(e)
    tblPr.append(borders)

def shade(cell, color):
    tcPr = cell._tc.get_or_add_tcPr(); s = OxmlElement("w:shd")
    s.set(qn("w:val"), "clear"); s.set(qn("w:color"), "auto"); s.set(qn("w:fill"), color); tcPr.append(s)

def add_table(node):
    rows = [r for r in iter_tag(node, "tr")]
    ncols = max(sum(int(c.attrs.get("colspan", 1)) for c in r.children if isinstance(c, Node) and c.tag in ("td", "th")) for r in rows)
    # column widths from the text length, at least 8% each
    lens = [1] * ncols
    for r in rows:
        cells = [c for c in r.children if isinstance(c, Node) and c.tag in ("td", "th")]
        if len(cells) == ncols:
            for i, c in enumerate(cells): lens[i] = max(lens[i], min(len(text_of(c).strip()), 35))
    total = sum(lens); shares = [max(l / total, 0.09) for l in lens]; s = sum(shares)
    widths = [int(CONTENT_DXA * x / s) for x in shares]
    tbl = d.add_table(rows=0, cols=ncols)
    sectPr.addprevious(tbl._tbl)
    set_cell_borders(tbl)
    tbl.autofit = False
    for r in rows:
        cells = [c for c in r.children if isinstance(c, Node) and c.tag in ("td", "th")]
        row = tbl.add_row(); col = 0
        for c in cells:
            span = int(c.attrs.get("colspan", 1))
            cell = row.cells[col]
            if span > 1: cell = cell.merge(row.cells[col + span - 1])
            cell.width = docx.shared.Twips(sum(widths[col:col + span]))
            p = cell.paragraphs[0]; p.paragraph_format.space_after = Pt(0)
            blocks_in_cell(cell, c)
            if c.tag == "th":
                shade(cell, "D9E2F3")
                for para in cell.paragraphs:
                    for run in para.runs: run.bold = True
            col += span
    for i, w in enumerate(widths):
        for cell in tbl.columns[i].cells: cell.width = docx.shared.Twips(w)
    for gc, w in zip(tbl._tbl.tblGrid.findall(qn("w:gridCol")), widths):
        gc.set(qn("w:w"), str(w))
    lay = OxmlElement("w:tblLayout"); lay.set(qn("w:type"), "fixed"); tbl._tbl.tblPr.append(lay)
    tw = OxmlElement("w:tblW"); tw.set(qn("w:w"), str(sum(widths))); tw.set(qn("w:type"), "dxa")
    old = tbl._tbl.tblPr.find(qn("w:tblW"))
    if old is not None: tbl._tbl.tblPr.remove(old)
    tbl._tbl.tblPr.append(tw)
    new_par().paragraph_format.space_after = Pt(2)

def blocks_in_cell(cell, node):
    # cells hold inline text, <br> and simple <ul>
    p = cell.paragraphs[0]
    lists = [c for c in node.children if isinstance(c, Node) and c.tag in ("ul", "ol")]
    if not lists:
        inline(p, node, size=Pt(9.5)); return
    first = True
    for li in iter_tag(node, "li"):
        q = p if first else cell.add_paragraph(); first = False
        q.paragraph_format.space_after = Pt(0)
        q.add_run("• ").font.size = Pt(9.5)
        inline(q, li, size=Pt(9.5))

def iter_tag(node, tag):
    for c in node.children:
        if isinstance(c, Node):
            if c.tag == tag: yield c
            else: yield from iter_tag(c, tag)

bullets = make_list("bullet", "•")
def block(node):
    for c in node.children:
        if isinstance(c, str):
            if c.strip():
                inline(new_par(), c)
            continue
        t = c.tag
        if t in ("h3", "h4"):
            p = new_par(); r = p.add_run(re.sub(r"\s+", " ", text_of(c)).strip()); r.bold = True
            r.font.size = Pt(11 if t == "h3" else 10.5); p.paragraph_format.keep_with_next = True
            p.paragraph_format.space_before = Pt(8)
        elif t in ("h1", "h2"):
            text = re.sub(r"\s+", " ", text_of(c)).strip()
            style = {"h1": "Heading 1", "h2": "Heading 2", "h3": "Heading 3", "h4": "Heading 4"}[t]
            p = new_par(style); p.add_run(text)
            if text == "Appendix" and appendix_ppr is not None:
                p._p.remove(p._p.pPr); p._p.insert(0, copy.deepcopy(appendix_ppr))
            else:
                no_numbering(p)
            if t == "h1" and text not in ("1. Acknowledgements",):
                p.paragraph_format.page_break_before = True
        elif t == "p":
            p = new_par()
            if "caption" in c.attrs.get("class", ""):
                p.alignment = WD_ALIGN_PARAGRAPH.CENTER
                inline(p, c, {"i": True}, Pt(9.5))
            else:
                inline(p, c)
        elif t in ("ul", "ol"):
            nid = bullets if t == "ul" else make_list("decimal", "%1.")
            for li in [x for x in c.children if isinstance(x, Node) and x.tag == "li"]:
                inline(list_par(nid), li)
        elif t == "table":
            add_table(c)
        elif t == "pre":
            for line in text_of(c).strip("\n").split("\n"):
                p = new_par(); p.paragraph_format.space_after = Pt(0)
                r = p.add_run(line.replace(" ", " ")); r.font.name = "Consolas"; r.font.size = Pt(8)
            new_par()
        elif t == "div":
            imgs = list(iter_tag(c, "img"))
            if imgs:
                for img in imgs: image_par(img)
            else:
                block(c)
        elif t == "img":
            image_par(c)
        else:
            block(c)

block(root)

# cover page: project name, place and date
for p in d.paragraphs + [p for t in d.tables for row in t.rows for cell in row.cells for p in cell.paragraphs]:
    for r in p.runs:
        if "<Project name>" in r.text: r.text = r.text.replace("<Project name>", "Institute of Fine Arts")
        if "<month>/<year>" in r.text: r.text = r.text.replace("<month>/<year>", "12/2026")
d.save(OUT)
print("saved", OUT)
