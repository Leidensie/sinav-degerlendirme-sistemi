"""docs/kilavuz/kilavuz-*.md dosyalarını görselleri gömülü .docx'e çevirir.

Kullanım (pandoc ve python-docx gerekir: pip install pypandoc_binary python-docx):
    python tools/kilavuz/docx_uret.py
"""
from pathlib import Path

import pypandoc
from docx import Document
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

KOK = Path(__file__).resolve().parents[2]
KILAVUZ = KOK / "docs" / "kilavuz"
FILTRE = Path(__file__).with_name("gorsel-genislik.lua")



def tablolari_cercevele(yol: Path) -> None:
    """Pandoc tabloları çerçevesiz üretir; Word'de okunması için ince çerçeve ve gri başlık satırı ekler."""
    belge = Document(str(yol))
    for tablo in belge.tables:
        ozellik = tablo._tbl.tblPr
        cerceve = OxmlElement("w:tblBorders")
        for kenar in ("top", "left", "bottom", "right", "insideH", "insideV"):
            e = OxmlElement(f"w:{kenar}")
            e.set(qn("w:val"), "single")
            e.set(qn("w:sz"), "4")
            e.set(qn("w:color"), "A0A0A0")
            cerceve.append(e)
        ozellik.append(cerceve)
        for hucre in tablo.rows[0].cells:
            golge = OxmlElement("w:shd")
            golge.set(qn("w:val"), "clear")
            golge.set(qn("w:fill"), "EDEDED")
            hucre._tc.get_or_add_tcPr().append(golge)
    belge.save(str(yol))


for md in sorted(KILAVUZ.glob("kilavuz-*.md")):
    hedef = md.with_suffix(".docx")
    pypandoc.convert_file(
        str(md),
        "docx",
        outputfile=str(hedef),
        extra_args=[
            f"--resource-path={KILAVUZ}",
            f"--lua-filter={FILTRE}",
            "--toc",
            "--toc-depth=2",
            "--metadata=lang:tr-TR",
            "--metadata=toc-title:İçindekiler",
        ],
    )
    tablolari_cercevele(hedef)
    print(f"{hedef.relative_to(KOK)}  ({hedef.stat().st_size // 1024} KB)")
