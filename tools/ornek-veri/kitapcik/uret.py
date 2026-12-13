"""Örnek soru kitapçıkları (A ve B, 25 soru) üretir: DOCX ve PDF.

Cevaplar tools/ornek-veri/cikti/cevap-anahtari.txt ile birebir uyumludur:
  A anahtarı DCDDCCADEBABBDEBDEBCBEDEC, B anahtarı CCEDEBADDDCABEEDBEBCCDBBD,
  B sorusu i = A sorusu ESLEME[i]. B'de doğru şıkkın harfi aynı kalır, çeldiricilerin yeri değişir
  (yapay zekanın şık eşlemesini de denemek için).

Her kitapçığın öğrenci nüshası (kitapcik-A.pdf) ve cevaplı öğretim elemanı nüshası (kitapcik-A-cevapli.pdf: doğru şık kalın,
sonda cevap anahtarı tablosu) üretilir.

Kullanım (python-docx gerekir; PDF için Chromium/Chrome yolu):
  python3 uret.py [--chrome /yol/chrome-headless-shell]
"""

from __future__ import annotations

import argparse
import html
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ANAHTAR_A = "DCDDCCADEBABBDEBDEBCBEDEC"
ANAHTAR_B = "CCEDEBADDDCABEEDBEBCCDBBD"
# B sorusu (1 tabanlı) → A sorusu
ESLEME = {1: 6, 2: 25, 3: 22, 4: 8, 5: 18, 6: 12, 7: 11, 8: 1, 9: 14, 10: 3, 11: 5, 12: 7, 13: 19,
          14: 9, 15: 15, 16: 4, 17: 10, 18: 24, 19: 13, 20: 2, 21: 20, 22: 17, 23: 21, 24: 16, 25: 23}
HARFLER = "ABCDE"

# (soru kökü, doğru cevap, [4 çeldirici]) — A kitapçığındaki sırayla.
SORULAR: list[tuple[str, str, list[str]]] = [
    ("n elemanlı sıralı bir dizide ikili aramanın en kötü durum zaman karmaşıklığı nedir?",
     "O(log n)", ["O(1)", "O(n)", "O(n log n)", "O(n²)"]),
    ("Aşağıdaki veri yapılarından hangisi LIFO (son giren ilk çıkar) ilkesiyle çalışır?",
     "Yığın (stack)", ["Kuyruk (queue)", "Öncelik kuyruğu", "Bağlı liste", "İkili arama ağacı"]),
    ("Hızlı sıralama (quicksort) algoritmasının en kötü durum zaman karmaşıklığı nedir?",
     "O(n²)", ["O(n)", "O(n log n)", "O(log n)", "O(2ⁿ)"]),
    ("Birleştirmeli sıralama (merge sort) algoritmasının her durumdaki zaman karmaşıklığı nedir?",
     "O(n log n)", ["O(n)", "O(n²)", "O(log n)", "O(n³)"]),
    ("Tek yönlü bağlı listenin başına eleman eklemenin zaman karmaşıklığı nedir?",
     "O(1)", ["O(n)", "O(log n)", "O(n log n)", "O(n²)"]),
    ("Kuyruk (queue) veri yapısında elemanlar hangi sırayla çıkarılır?",
     "İlk giren ilk çıkar (FIFO)", ["Son giren ilk çıkar (LIFO)", "Rastgele sırayla",
                                    "En küçük anahtar önce", "En büyük anahtar önce"]),
    ("İkili arama ağacında kökten başlayarak inorder (sol-kök-sağ) dolaşma yapıldığında anahtarlar nasıl listelenir?",
     "Küçükten büyüğe sıralı", ["Büyükten küçüğe sıralı", "Eklenme sırasıyla",
                                 "Seviye seviye", "Rastgele sırayla"]),
    ("Dengesiz bir ikili arama ağacında arama işleminin en kötü durum karmaşıklığı nedir?",
     "O(n)", ["O(1)", "O(log n)", "O(n log n)", "O(n²)"]),
    ("Bir yığına sırasıyla 3, 7, 1 eklenip ardından iki kez çıkarma (pop) yapılırsa yığının tepesinde hangi eleman kalır?",
     "3", ["7", "1", "Yığın boş kalır", "11"]),
    ("Kabarcık sıralamasının (bubble sort) zaten sıralı bir dizide, erken çıkış kontrolü ile en iyi durum karmaşıklığı nedir?",
     "O(n)", ["O(1)", "O(log n)", "O(n log n)", "O(n²)"]),
    ("Aşağıdakilerden hangisi kararlı (stable) bir sıralama algoritmasıdır?",
     "Birleştirmeli sıralama", ["Yığın sıralaması (heapsort)", "Seçmeli sıralama",
                                "Hızlı sıralama (klasik)", "Kabuk sıralaması (shell sort)"]),
    ("Dizide indeksle bir elemana erişmenin zaman karmaşıklığı nedir?",
     "O(1)", ["O(n)", "O(log n)", "O(n log n)", "O(√n)"]),
    ("Yüksekliği h olan tam (perfect) bir ikili ağaçta en fazla kaç düğüm bulunur?",
     "2^(h+1) − 1", ["2^h", "h²", "2h + 1", "h!"]),
    ("Minimum yığında (min-heap) en küçük elemanı çıkarmanın zaman karmaşıklığı nedir?",
     "O(log n)", ["O(1)", "O(n)", "O(n log n)", "O(n²)"]),
    ("Çakışmaların bağlı listelerle çözüldüğü (zincirleme) bir hash tablosunda ortalama arama karmaşıklığı nedir?",
     "O(1)", ["O(n)", "O(log n)", "O(n log n)", "O(n²)"]),
    ("Grafta genişlik öncelikli arama (BFS) hangi yardımcı veri yapısını kullanır?",
     "Kuyruk", ["Yığın", "Öncelik kuyruğu", "Hash tablosu", "İkili arama ağacı"]),
    ("Derinlik öncelikli arama (DFS) özyinelemesiz yazıldığında hangi veri yapısı kullanılır?",
     "Yığın", ["Kuyruk", "Hash tablosu", "Dizi kuyruğu", "Min-heap"]),
    ("V düğüm ve E kenarlı bir graf komşuluk listesiyle tutulduğunda BFS'nin zaman karmaşıklığı nedir?",
     "O(V + E)", ["O(V²)", "O(E²)", "O(V · E)", "O(log V)"]),
    ("f(n) = 3n² + 5n + 7 fonksiyonunun büyük O gösterimi nedir?",
     "O(n²)", ["O(n)", "O(n³)", "O(1)", "O(n log n)"]),
    ("Seçmeli sıralamada (selection sort) n elemanlı bir dizi için yapılan karşılaştırma sayısı hangi mertebededir?",
     "O(n²)", ["O(n)", "O(n log n)", "O(log n)", "O(1)"]),
    ("Aşağıdakilerden hangisi doğrusal olmayan (non-linear) bir veri yapısıdır?",
     "Ağaç", ["Dizi", "Yığın", "Kuyruk", "Bağlı liste"]),
    ("Çift yönlü bağlı listede her düğüm en az hangi işaretçileri tutar?",
     "Önceki ve sonraki düğüm", ["Yalnız sonraki düğüm", "Yalnız kök düğüm",
                                  "Sol ve sağ çocuk", "Liste başı ve sonu"]),
    ("AVL ağacında her düğüm için sol ve sağ alt ağaç yükseklik farkı en fazla kaç olabilir?",
     "1", ["0", "2", "3", "log n"]),
    ("Özyinelemeli Fibonacci hesabı (ezberleme olmadan) hangi mertebede çalışır?",
     "Üstel, O(2ⁿ)", ["O(n)", "O(log n)", "O(n²)", "O(n log n)"]),
    ("Dairesel kuyrukta (circular queue) dizi sonuna gelindiğinde bir sonraki konum nasıl hesaplanır?",
     "(indeks + 1) mod kapasite", ["indeks − 1", "indeks × 2", "kapasite − indeks", "indeks / 2"]),
]


def a_siklari(i: int) -> list[str]:
    kok, dogru, celdiriciler = SORULAR[i]
    siklar = list(celdiriciler)
    siklar.insert(HARFLER.index(ANAHTAR_A[i]), dogru)
    return siklar


def b_siklari(b: int) -> list[str]:
    """B kitapçığında doğru şık harfi aynı, çeldiriciler ters sırada."""
    a = ESLEME[b + 1] - 1
    kok, dogru, celdiriciler = SORULAR[a]
    siklar = list(reversed(celdiriciler))
    siklar.insert(HARFLER.index(ANAHTAR_B[b]), dogru)
    return siklar


def kitapcik(tur: str) -> list[tuple[str, list[str]]]:
    if tur == "A":
        return [(SORULAR[i][0], a_siklari(i)) for i in range(25)]
    return [(SORULAR[ESLEME[b + 1] - 1][0], b_siklari(b)) for b in range(25)]


BASLIK = "BIL301 Veri Yapıları ve Algoritmalar – Vize Sınavı (2026-2027 Güz)"
YONERGE = "Süre 60 dakikadır. Her soru 4 puandır. Cevaplarınızı optik forma işaretleyiniz."


def anahtar(tur: str) -> str:
    return ANAHTAR_A if tur == "A" else ANAHTAR_B


def docx_yaz(tur: str, yol: Path, cevapli: bool = False) -> None:
    from docx import Document
    from docx.shared import Pt

    belge = Document()
    belge.styles["Normal"].font.name = "Calibri"
    belge.styles["Normal"].font.size = Pt(11)
    belge.add_heading(BASLIK, level=1)
    belge.add_paragraph(f"Kitapçık Türü: {tur}" + (" (cevaplı öğretim elemanı nüshası)" if cevapli else "")).runs[0].bold = True
    belge.add_paragraph("Ad Soyad: ______________________   Öğrenci No: ______________")
    belge.add_paragraph(YONERGE)
    for n, (kok, siklar) in enumerate(kitapcik(tur), 1):
        p = belge.add_paragraph()
        p.add_run(f"{n}. ").bold = True
        p.add_run(kok)
        for h, s in zip(HARFLER, siklar):
            sik = belge.add_paragraph()
            sik.paragraph_format.left_indent = Pt(18)
            sik.add_run(f"{h}) {s}").bold = cevapli and h == anahtar(tur)[n - 1]
    if cevapli:
        belge.add_heading("Cevap Anahtarı", level=2)
        tablo = belge.add_table(rows=2, cols=25)
        tablo.style = "Table Grid"
        for i, h in enumerate(anahtar(tur)):
            tablo.cell(0, i).text = str(i + 1)
            tablo.cell(1, i).text = h
    belge.save(yol)


def pdf_yaz(tur: str, yol: Path, chrome: str, cevapli: bool = False) -> None:
    def sik(n: int, h: str, s: str) -> str:
        metin = html.escape(s)
        return f"<li><b>{metin}</b></li>" if cevapli and h == anahtar(tur)[n] else f"<li>{metin}</li>"

    sorular = "".join(
        f"<li><p>{html.escape(kok)}</p><ol type='A'>"
        + "".join(sik(n, h, s) for h, s in zip(HARFLER, siklar)) + "</ol></li>"
        for n, (kok, siklar) in enumerate(kitapcik(tur)))
    ek = ""
    if cevapli:
        ek = ("<h2>Cevap Anahtarı</h2><table border='1' cellpadding='3' style='border-collapse:collapse'><tr>"
              + "".join(f"<td>{i + 1}</td>" for i in range(25)) + "</tr><tr>"
              + "".join(f"<td>{h}</td>" for h in anahtar(tur)) + "</tr></table>")
    sayfa = f"""<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><style>
      body {{ font-family: 'DejaVu Sans', Arial, sans-serif; font-size: 10.5pt; margin: 1.6cm; }}
      h1 {{ font-size: 14pt; }} ol ol {{ margin: 2px 0 10px; }} li p {{ margin: 0; }}
      .tur {{ font-weight: bold; font-size: 12pt; }}
    </style></head><body><h1>{html.escape(BASLIK)}</h1>
      <p class="tur">Kitapçık Türü: {tur}{" (cevaplı öğretim elemanı nüshası)" if cevapli else ""}</p>
      <p>Ad Soyad: ______________________ &nbsp; Öğrenci No: ______________</p>
      <p>{html.escape(YONERGE)}</p><ol>{sorular}</ol>{ek}</body></html>"""
    with tempfile.TemporaryDirectory() as gecici:
        kaynak = Path(gecici) / f"{tur}.html"
        kaynak.write_text(sayfa, encoding="utf-8")
        subprocess.run([chrome, "--headless", "--no-sandbox", "--no-pdf-header-footer",
                        f"--print-to-pdf={yol}", kaynak.as_uri()],
                       check=True, capture_output=True)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--chrome", default=shutil.which("chromium") or shutil.which("google-chrome") or "")
    args = ap.parse_args()
    # Tutarlılık denetimi: B'deki doğru şık metni eşlenen A sorusununkiyle aynı olmalı.
    for b in range(25):
        a = ESLEME[b + 1] - 1
        assert a_siklari(a)[HARFLER.index(ANAHTAR_A[a])] == b_siklari(b)[HARFLER.index(ANAHTAR_B[b])]
    klasor = Path(__file__).resolve().parent
    for tur in "AB":
        for cevapli, ek in ((False, ""), (True, "-cevapli")):
            docx_yaz(tur, klasor / f"kitapcik-{tur}{ek}.docx", cevapli)
            if args.chrome:
                pdf_yaz(tur, klasor / f"kitapcik-{tur}{ek}.pdf", args.chrome, cevapli)
    if not args.chrome:
        print("Chromium bulunamadı; yalnız DOCX üretildi (--chrome ile yol verin).", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
