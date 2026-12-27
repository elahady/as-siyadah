# Deskripsi bangunan: Balai Kota, Rumah, Tembok, Barak

Disusun 27 Desember 2026 untuk pemilik, supaya gambar acuan bisa dibuat di pembuat gambar. Arah disetujui pemilik: **bangunan modern bernuansa budaya Jawa Timur** (badan beton, bata, baja, kaca; atap dan detail khas), tetap analog. "Headquarters" di game bernama **Balai Kota**. Ukuran alas mengikuti game (`Data.Bangunan`) dan **tidak boleh diubah**. Pembanding: warga setinggi 1,8 m.

| Bangunan | Alas, tinggi | Berkas | Bagian modern | Nuansa budaya |
|---|---|---|---|---|
| Balai Kota | 6×6 m, ±7 m (tanpa bendera) | `balai-kota.png` | Kantor dua lantai beton, jendela kaca, tangga lebar | Atap joglo, pendopo depan bertiang jati, gapura bentar kecil |
| Rumah | 3×3 m, ±3 m | `rumah.png` | Tembok bata dicat, jendela kaca nako, teras keramik, tandon air | Atap pelana genteng, lisplang berukir, pintu kayu, bangku bambu |
| Tembok (satu ruas) | 2×2 m, lantai atas 2 m | `tembok.png` | Beton bertulang, pelat baja, lantai atas rata | Lapisan bata merah Majapahit, pilaster Surya Majapahit |
| Barak | 5×5 m, ±3,5 m | `barak.png` | Hanggar latihan rangka baja, dinding bata dan beton, teralis | Atap limasan genteng gelap, gerbang bentar, tonggak silat, rak tombak dan perisai |

Warna tim biru: bubungan atap (tembok: pita kain) ditambah bendera atau panji. Variasi rumah kedua menyusul bila perlu.

## Prompt (satu kali tempel, menghasilkan 4 gambar terpisah)

Lampirkan `docs/referensi-karakter/referensi-warga.jpeg` sebagai contoh gaya.

```
Generate 4 SEPARATE images, one building per image. Do not combine buildings into one image or a collage. Create image 1, then 2, 3 and 4, without asking me for confirmation.

RULES FOR ALL 4 IMAGES:
- 3D modeling reference sheet, 16:9, with the building name as the title.
- Use the attached image only as a style reference for layout and rendering. Do not draw any person.
- Four views of the same building: FRONT, RIGHT SIDE, BACK (orthographic, same scale) and a 45-degree TOP-FRONT view, each labeled.
- All four views must show exactly the same design: same number of columns, doors and windows, same positions.
- Plain white background, soft even light, no hard shadows, photorealistic.
- Present-day East Javanese setting: modern construction with clear Javanese cultural character.
- Fully analog world: no antennas, no screens, no solar panels, no air conditioner units, no electronic devices.
- No people, no vehicles, no trees, no wire-thin parts.
- Few, bold, chunky details that stay readable from a distant game camera.
- Square footprint; everything, including porches, stairs and yards, fits inside it.
- Team color is blue.

IMAGE 1, title "BALAI KOTA": modern town hall, 6x6 m footprint, 7 m tall excluding the flag. Two-storey concrete government office with framed glass windows and wide front steps, topped by a two-tier Javanese joglo roof of terracotta tiles with a blue ridge, open front pendopo veranda with teak columns, a small split gateway (candi bentar) flanking the steps, one blue flag at the roof peak.

IMAGE 2, title "RUMAH": modern village house, 3x3 m footprint, 3 m tall. Painted brick walls, glass louvre windows, wooden front door, small tiled porch with a bamboo bench, small water tank at the side, gabled terracotta tile roof with a blue ridge and carved wooden fascia boards, small blue pennant at the front corner.

IMAGE 3, title "TEMBOK": one modular defensive wall segment, 2x2 m footprint, walkable floor 2 m high. Reinforced concrete core with bolted steel plates, faced with large red Majapahit-style bricks, pilasters carved with the Surya Majapahit sun emblem, flat walkable top with 0.3 m low parapets on the front and back edges only, completely flat and plain left and right faces for seamless tiling, a thin blue cloth band on the front.

IMAGE 4, title "BARAK": modern military barracks and training hall, 5x5 m footprint, 3.5 m tall, clearly different from a house. Steel-frame training hangar with brick and concrete walls, wide central door, barred windows, long dark-tiled limasan hip roof with a blue ridge, split gateway (candi bentar) at the front, small training yard with spear and shield racks, wooden silat training posts, sandbags and supply crates, blue banner at a front corner.
```

## Setelah gambar jadi

Simpan di `docs/referensi-bangunan/` dengan nama berkas di tabel. Periksa keempat tampak tiap gambar menunjukkan rancangan yang sama. Metode membuat model 3D bangunan belum ada; perlu dibakukan dulu dari gambar pertama.
