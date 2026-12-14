"""Kılavuz ekran görüntüleri için sahte Bologna sitesi (gerçek siteyi ve gerçek hoca adlarını kullanmamak için).

Testlerdeki kaydedilmiş, anonimleştirilmiş sayfaları (backend/tests/TestVerisi/Bologna) Bologna adres düzeniyle sunar.
Ayrıntı sayfaları ilerleme çubuğu görünsün diye geciktirilir. Kullanımı: tools/kilavuz/README.md.
"""
import os
import pathlib
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse

SAYFALAR = pathlib.Path(os.environ.get("SAYFALAR", "/sayfalar"))
GECIKME = float(os.environ.get("GECIKME", "3"))
SIRA = threading.Lock()  # ayrıntılar tek tek döner: ilerleme "1 / 3", "2 / 3" diye görünür


class Isleyici(BaseHTTPRequestHandler):
    def do_GET(self):
        u = urlparse(self.path)
        if u.path.startswith("/tr/partialBirimListele"):
            ad = "program-listesi.html"
        elif u.path.startswith("/tr/Dersler/"):
            ad = "ders-listesi.html"
        elif u.path == "/Home/IDersAyrinti":
            with SIRA:
                time.sleep(GECIKME)
            ad = "ayrinti-" + "".join(c for c in parse_qs(u.query).get("id", [""])[0] if c.isdigit()) + ".html"
        else:
            ad = ""
        yol = SAYFALAR / ad
        if not ad or not yol.is_file():
            self.send_response(404)
            self.end_headers()
            return
        govde = yol.read_bytes()
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(govde)))
        self.end_headers()
        self.wfile.write(govde)


ThreadingHTTPServer(("0.0.0.0", 80), Isleyici).serve_forever()
