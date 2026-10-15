from __future__ import annotations

import html
import re
from pathlib import Path

from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (
    Image,
    PageBreak,
    Paragraph,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)
from reportlab.platypus.tableofcontents import TableOfContents


PROGRAM_ROOT = Path(__file__).resolve().parents[1]
REPOSITORY_ROOT = PROGRAM_ROOT.parent if PROGRAM_ROOT.name.casefold() == "programe" else PROGRAM_ROOT
DOCS_DIR = PROGRAM_ROOT / "docs"
OUTPUT_DIR = REPOSITORY_ROOT / "output" / "pdf"

BLUE = colors.HexColor("#2478F2")
DARK_BLUE = colors.HexColor("#163A63")
TEXT = colors.HexColor("#182230")
MUTED = colors.HexColor("#667085")
LIGHT = colors.HexColor("#F3F5F8")
LINE = colors.HexColor("#DDE3EC")
PALE_BLUE = colors.HexColor("#EEF4FF")


def register_fonts() -> None:
    pdfmetrics.registerFont(TTFont("MicrosoftYaHei", r"C:\Windows\Fonts\msyh.ttc", subfontIndex=0))
    pdfmetrics.registerFont(TTFont("MicrosoftYaHeiBold", r"C:\Windows\Fonts\msyhbd.ttc", subfontIndex=0))
    pdfmetrics.registerFontFamily(
        "MicrosoftYaHei",
        normal="MicrosoftYaHei",
        bold="MicrosoftYaHeiBold",
        italic="MicrosoftYaHei",
        boldItalic="MicrosoftYaHeiBold",
    )


def inline_markup(value: str) -> str:
    value = html.escape(value.strip())
    value = re.sub(r"`([^`]+)`", r'<font color="#175CD3">\1</font>', value)
    value = re.sub(r"\*\*([^*]+)\*\*", r"<b>\1</b>", value)
    return value


def make_styles():
    styles = getSampleStyleSheet()
    styles.add(ParagraphStyle(
        name="DocBody", fontName="MicrosoftYaHei", fontSize=9.2, leading=15,
        textColor=TEXT, spaceAfter=6, wordWrap="CJK", allowWidows=0, allowOrphans=0,
    ))
    styles.add(ParagraphStyle(
        name="DocH1", fontName="MicrosoftYaHeiBold", fontSize=20, leading=28,
        textColor=DARK_BLUE, spaceBefore=10, spaceAfter=12, keepWithNext=True,
    ))
    styles.add(ParagraphStyle(
        name="DocH2", fontName="MicrosoftYaHeiBold", fontSize=14, leading=20,
        textColor=DARK_BLUE, spaceBefore=13, spaceAfter=7, keepWithNext=True,
    ))
    styles.add(ParagraphStyle(
        name="DocH3", fontName="MicrosoftYaHeiBold", fontSize=11, leading=17,
        textColor=colors.HexColor("#344054"), spaceBefore=9, spaceAfter=5, keepWithNext=True,
    ))
    styles.add(ParagraphStyle(
        name="DocBullet", parent=styles["DocBody"], leftIndent=15, firstLineIndent=-9,
        bulletIndent=4, spaceAfter=3,
    ))
    styles.add(ParagraphStyle(
        name="DocNumber", parent=styles["DocBody"], leftIndent=17, firstLineIndent=-13,
        spaceAfter=3,
    ))
    styles.add(ParagraphStyle(
        name="DocCode", fontName="MicrosoftYaHei", fontSize=7.6, leading=11,
        textColor=colors.HexColor("#233043"), backColor=colors.HexColor("#F6F8FB"),
        borderColor=LINE, borderWidth=0.6, borderPadding=7, leftIndent=2, rightIndent=2,
        spaceBefore=4, spaceAfter=8, wordWrap="CJK",
    ))
    styles.add(ParagraphStyle(
        name="DocCallout", parent=styles["DocBody"], backColor=PALE_BLUE,
        borderColor=colors.HexColor("#B2CCFF"), borderWidth=0.7, borderPadding=8,
        leftIndent=3, rightIndent=3, spaceBefore=4, spaceAfter=9,
    ))
    styles.add(ParagraphStyle(
        name="TableCell", fontName="MicrosoftYaHei", fontSize=7.8, leading=11,
        textColor=TEXT, wordWrap="CJK",
    ))
    styles.add(ParagraphStyle(
        name="TableHead", fontName="MicrosoftYaHeiBold", fontSize=7.8, leading=11,
        textColor=colors.white, wordWrap="CJK",
    ))
    styles.add(ParagraphStyle(
        name="CoverTitle", fontName="MicrosoftYaHeiBold", fontSize=28, leading=40,
        alignment=TA_LEFT, textColor=DARK_BLUE,
    ))
    styles.add(ParagraphStyle(
        name="CoverMeta", fontName="MicrosoftYaHei", fontSize=10, leading=18,
        textColor=MUTED,
    ))
    styles.add(ParagraphStyle(
        name="CoverTag", fontName="MicrosoftYaHeiBold", fontSize=10, leading=15,
        alignment=TA_CENTER, textColor=BLUE,
    ))
    return styles


class DocumentationTemplate(SimpleDocTemplate):
    def afterFlowable(self, flowable):
        if not isinstance(flowable, Paragraph):
            return
        style_name = flowable.style.name
        if style_name not in {"DocH2", "DocH3"}:
            return
        level = 0 if style_name == "DocH2" else 1
        text = flowable.getPlainText()
        key = f"heading-{self.page}-{abs(hash(text))}"
        self.canv.bookmarkPage(key)
        self.canv.addOutlineEntry(text, key, level=level, closed=False)
        self.notify("TOCEntry", (level, text, self.page, key))


class PageNumberCanvasMixin:
    pass


def first_page(canvas, doc, title: str):
    canvas.saveState()
    canvas.setTitle(title)
    canvas.setAuthor("TestConfigEditor 项目组")
    canvas.restoreState()


def later_pages(canvas, doc, short_title: str):
    width, height = A4
    canvas.saveState()
    canvas.setStrokeColor(LINE)
    canvas.setLineWidth(0.5)
    canvas.line(18 * mm, height - 14 * mm, width - 18 * mm, height - 14 * mm)
    canvas.setFont("MicrosoftYaHei", 7.5)
    canvas.setFillColor(MUTED)
    canvas.drawString(18 * mm, height - 10.5 * mm, short_title)
    canvas.drawRightString(width - 18 * mm, 10 * mm, f"第 {doc.page} 页")
    canvas.line(18 * mm, 14 * mm, width - 18 * mm, 14 * mm)
    canvas.restoreState()


def parse_markdown(path: Path):
    lines = path.read_text(encoding="utf-8").splitlines()
    if not lines or not lines[0].startswith("# "):
        raise ValueError(f"{path} 缺少一级标题")
    title = lines[0][2:].strip()
    index = 1
    metadata: list[str] = []
    while index < len(lines) and not lines[index].startswith("## "):
        if lines[index].strip():
            metadata.append(lines[index].rstrip("  ").strip())
        index += 1
    return title, metadata, lines[index:]


def table_from_lines(rows: list[list[str]], styles, available_width: float):
    columns = max(len(row) for row in rows)
    normalized = [row + [""] * (columns - len(row)) for row in rows]
    body = []
    for row_index, row in enumerate(normalized):
        style = styles["TableHead"] if row_index == 0 else styles["TableCell"]
        body.append([Paragraph(inline_markup(cell), style) for cell in row])
    widths = [available_width / columns] * columns
    table = Table(body, colWidths=widths, repeatRows=1, hAlign="LEFT")
    table.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), DARK_BLUE),
        ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
        ("GRID", (0, 0), (-1, -1), 0.4, LINE),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 6),
        ("RIGHTPADDING", (0, 0), (-1, -1), 6),
        ("TOPPADDING", (0, 0), (-1, -1), 5),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, colors.HexColor("#F8FAFC")]),
    ]))
    return table


def markdown_story(markdown_path: Path, styles, available_width: float):
    title, metadata, lines = parse_markdown(markdown_path)
    story = []

    story.append(Spacer(1, 34 * mm))
    story.append(Table([[Paragraph("TEST CONFIG EDITOR", styles["CoverTag"])]],
                       colWidths=[48 * mm], style=TableStyle([
                           ("BACKGROUND", (0, 0), (-1, -1), PALE_BLUE),
                           ("BOX", (0, 0), (-1, -1), 0.7, colors.HexColor("#B2CCFF")),
                           ("TOPPADDING", (0, 0), (-1, -1), 6),
                           ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
                       ])))
    story.append(Spacer(1, 10 * mm))
    story.append(Paragraph(html.escape(title), styles["CoverTitle"]))
    story.append(Spacer(1, 5 * mm))
    story.append(Table([[""]], colWidths=[42 * mm], rowHeights=[2.2 * mm],
                       style=TableStyle([("BACKGROUND", (0, 0), (-1, -1), BLUE)])))
    story.append(Spacer(1, 13 * mm))
    for item in metadata:
        story.append(Paragraph(inline_markup(item), styles["CoverMeta"]))
    story.append(Spacer(1, 42 * mm))
    story.append(Paragraph("本文件由当前软件实现、自动化测试和已验证界面生成。", styles["CoverMeta"]))
    story.append(PageBreak())

    story.append(Paragraph("目录", styles["DocH1"]))
    toc = TableOfContents()
    toc.levelStyles = [
        ParagraphStyle(name="TOC0", fontName="MicrosoftYaHei", fontSize=9.2, leading=17,
                       leftIndent=0, firstLineIndent=0, textColor=TEXT, spaceBefore=2),
        ParagraphStyle(name="TOC1", fontName="MicrosoftYaHei", fontSize=8.3, leading=15,
                       leftIndent=14, firstLineIndent=0, textColor=MUTED, spaceBefore=1),
    ]
    story.append(toc)
    story.append(PageBreak())

    paragraph_lines: list[str] = []

    def flush_paragraph():
        if paragraph_lines:
            story.append(Paragraph(inline_markup(" ".join(paragraph_lines)), styles["DocBody"]))
            paragraph_lines.clear()

    index = 0
    while index < len(lines):
        raw = lines[index]
        stripped = raw.strip()
        if not stripped:
            flush_paragraph()
            index += 1
            continue

        if stripped.startswith("```"):
            flush_paragraph()
            code_lines = []
            index += 1
            while index < len(lines) and not lines[index].strip().startswith("```"):
                code_lines.append(lines[index].replace("\t", "    "))
                index += 1
            escaped = html.escape("\n".join(code_lines)).replace("\n", "<br/>").replace(" ", "&nbsp;")
            story.append(Paragraph(escaped or "&nbsp;", styles["DocCode"]))
            index += 1
            continue

        image_match = re.fullmatch(r"!\[([^]]*)\]\(([^)]+)\)", stripped)
        if image_match:
            flush_paragraph()
            image_path = (markdown_path.parent / image_match.group(2)).resolve()
            image = Image(str(image_path))
            scale = min(available_width / image.imageWidth, 105 * mm / image.imageHeight, 1.0)
            image.drawWidth = image.imageWidth * scale
            image.drawHeight = image.imageHeight * scale
            image.hAlign = "CENTER"
            story.append(Spacer(1, 3 * mm))
            story.append(image)
            story.append(Paragraph(image_match.group(1), ParagraphStyle(
                name=f"Caption-{index}", parent=styles["DocBody"], alignment=TA_CENTER,
                fontSize=7.5, textColor=MUTED, spaceBefore=3, spaceAfter=8,
            )))
            index += 1
            continue

        if stripped.startswith("## "):
            flush_paragraph()
            story.append(Paragraph(inline_markup(stripped[3:]), styles["DocH2"]))
            index += 1
            continue
        if stripped.startswith("### "):
            flush_paragraph()
            story.append(Paragraph(inline_markup(stripped[4:]), styles["DocH3"]))
            index += 1
            continue

        if stripped.startswith("|") and index + 1 < len(lines) and re.match(r"^\s*\|?\s*:?-+", lines[index + 1]):
            flush_paragraph()
            table_lines = []
            while index < len(lines) and lines[index].strip().startswith("|"):
                cells = [cell.strip() for cell in lines[index].strip().strip("|").split("|")]
                table_lines.append(cells)
                index += 1
            if len(table_lines) >= 2:
                table_lines.pop(1)
            story.append(table_from_lines(table_lines, styles, available_width))
            story.append(Spacer(1, 3 * mm))
            continue

        if stripped.startswith("> "):
            flush_paragraph()
            story.append(Paragraph(inline_markup(stripped[2:]), styles["DocCallout"]))
            index += 1
            continue

        if stripped.startswith("- "):
            flush_paragraph()
            story.append(Paragraph(inline_markup(stripped[2:]), styles["DocBullet"], bulletText="-"))
            index += 1
            continue

        numbered = re.match(r"^(\d+)\.\s+(.*)$", stripped)
        if numbered:
            flush_paragraph()
            story.append(Paragraph(f"{numbered.group(1)}. {inline_markup(numbered.group(2))}", styles["DocNumber"]))
            index += 1
            continue

        paragraph_lines.append(stripped.rstrip("  "))
        index += 1

    flush_paragraph()
    return title, story


def build_one(source_name: str, output_name: str, short_title: str):
    source = DOCS_DIR / source_name
    output = OUTPUT_DIR / output_name
    styles = make_styles()
    doc = DocumentationTemplate(
        str(output), pagesize=A4,
        rightMargin=18 * mm, leftMargin=18 * mm,
        topMargin=20 * mm, bottomMargin=19 * mm,
        title=short_title, author="TestConfigEditor 项目组",
    )
    title, story = markdown_story(source, styles, doc.width)
    doc.multiBuild(
        story,
        onFirstPage=lambda canvas, current_doc: first_page(canvas, current_doc, title),
        onLaterPages=lambda canvas, current_doc: later_pages(canvas, current_doc, short_title),
    )
    return output


def main() -> None:
    register_fonts()
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    outputs = [
        build_one("客户使用操作说明.md", "客户使用操作说明.pdf", "测试配置编辑器 - 客户使用操作说明"),
        build_one("内部使用操作说明.md", "内部使用操作说明.pdf", "测试配置编辑器 - 内部使用操作说明"),
        build_one("软件维护规范.md", "软件维护规范.pdf", "测试配置编辑器 - 软件维护规范"),
    ]
    for output in outputs:
        print(output)


if __name__ == "__main__":
    main()
