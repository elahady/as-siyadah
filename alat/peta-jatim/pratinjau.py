"""Pratinjau cepat hasil buat_peta.py sebagai PNG (PIL): python pratinjau.py keluaran.png [lebar_piksel]"""
import os
import sys

sys.dont_write_bytecode = True

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import buat_peta  # noqa: E402


def main():
    jalur = sys.argv[1] if len(sys.argv) > 1 else "pratinjau.png"
    lebar = int(sys.argv[2]) if len(sys.argv) > 2 else 1800
    poli, tinggi, nama, _ = buat_peta.bangun(tulis=False)
    s = lebar / buat_peta.LEBAR_PETA
    im = Image.new("RGB", (lebar, int(tinggi * s)), (26, 51, 82))
    d = ImageDraw.Draw(im)
    for i, k in enumerate(sorted(poli)):
        p = poli[k]
        w = ((i * 53) % 200 + 40, (i * 97) % 160 + 70, (i * 31) % 150 + 60)
        d.polygon([(x * s, y * s) for x, y in p.exterior.coords], fill=w)
        for h in p.interiors:
            d.polygon([(x * s, y * s) for x, y in h.coords], fill=(26, 51, 82))
    for k in sorted(poli):
        p = poli[k]
        for r in [p.exterior] + list(p.interiors):
            d.line([(x * s, y * s) for x, y in r.coords], fill=(240, 230, 190), width=1)
    for i, k in enumerate(sorted(poli)):
        p = poli[k]
        px, py, jari, *_ = buat_peta.titik_label(p)
        d.text((px * s - 20, py * s - 5), k[:8], fill=(0, 0, 0))
    im.save(jalur)


if __name__ == "__main__":
    main()
