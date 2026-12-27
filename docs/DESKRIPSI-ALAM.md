# Deskripsi aset alam: batu, pohon, emas, terrain

Disusun 27 Desember 2026 untuk pemilik, supaya gambar acuan bisa dibuat di pembuat gambar. Setara dengan [DESKRIPSI-KARAKTER.md](DESKRIPSI-KARAKTER.md). Ukuran dalam meter; pembanding: warga setinggi 1,8 m.

## Aturan umum (tempel di awal tiap permintaan objek)

- Satu objek utuh di latar **putih polos**, tanpa orang, tanpa tulisan, tanpa benda lain.
- Dua gambar per objek: **tampak depan ortografis** dan **tampak atas miring 45°** (sudut kamera game).
- Cahaya **lembut dan merata** (mendung), tanpa bayangan keras, supaya tekstur bisa diambil.
- Gaya **foto realistis**, alam Jawa Timur, warna alami tidak berlebihan.
- Resolusi 2048 piksel atau lebih.
- Bentuk harus terbaca dari jauh: kamera game melihat dari atas, jadi siluet dan warna lebih penting daripada detail kecil.
- Minta **3 variasi** tiap objek supaya tidak tampak kembar di peta.

Kalimat bahasa Inggris pembuka: *"Single game asset reference, plain white background, orthographic front view and 45-degree top view side by side, soft even overcast lighting, photorealistic, natural East Java landscape, no people, no text."*

## 1. Batu (sumber bahan batu)

Ukuran: gugus selebar ±2,4 m, tinggi ±1,3 m.

Batu **andesit vulkanik** abu-abu seperti dari lereng gunung Jawa Timur. Satu bongkah besar dan 3 sampai 5 bongkah kecil saling bertumpuk, **bersudut dan retak** (bukan bulat mulus), bidang patahan datar yang lebih terang, pori-pori halus, sedikit lumut hijau tua di sisi bawah, serpihan dan kerikil di sekeliling kaki, sedikit rumput tumbuh di celah. Ada **satu sisi bekas ditambang** dengan permukaan patah segar.

*"A cluster of grey andesite volcanic boulders, angular and cracked, one large rock with several smaller ones stacked against it, flat lighter fracture faces, fine pores, patches of dark moss near the base, gravel scattered around, one freshly quarried face, about 2.4 m wide and 1.3 m tall."*

Tahap habis (opsional, satu gambar): tinggal tumpukan kerikil dan pecahan kecil setinggi 0,3 m.

## 2. Pohon (sumber kayu dan hiasan)

Ukuran: tinggi 5 sampai 8 m, tajuk selebar 3 sampai 4 m, batang terlihat minimal 2 m.

| Variasi | Ciri |
|---|---|
| **Jati** (utama) | Batang lurus abu-cokelat beralur, daun sangat lebar hijau sedang, tajuk agak jarang berbentuk lonjong |
| **Trembesi** | Batang pendek tebal bercabang rendah, tajuk payung lebar dan rapat |
| **Kelapa** (pantai) | Batang ramping melengkung bercincin, 8 sampai 10 pelepah, beberapa buah |

*"A teak tree with a straight grey-brown furrowed trunk, very large broad leaves, slightly open oval canopy, visible roots at the base, about 7 m tall."*

Tambahan: **tunggul bekas tebang** (tinggi 0,4 m, lingkaran tahun terlihat) untuk pohon yang habis.

Daun dibuat sebagai **gumpalan yang jelas**, bukan ribuan helai terpisah, supaya ringan di game.

## 3. Emas (sumber bahan emas)

Ukuran: gugus selebar ±2,2 m, tinggi ±1,2 m.

Batuan induk **cokelat gelap sampai abu arang** (supaya emasnya menonjol, dan beda jelas dari batu biasa), dengan **urat kuarsa putih** dan **urat serta bongkah emas** kuning hangat yang mengilap, paling banyak di bagian atas agar terlihat dari kamera. Beberapa serpihan emas di tanah. Emas berupa urat dan gumpalan tak beraturan, **bukan** batangan, koin, atau kristal permata.

*"A gold ore outcrop: dark brown-charcoal host rock with white quartz veins and irregular shiny warm-yellow gold veins and nuggets concentrated on the upper surfaces, a few gold flakes on the ground, no coins, no bars, no gem crystals, about 2.2 m wide."*

## 4. Terrain (tekstur tanah)

Berbeda dari objek di atas: ini **tekstur yang disambung berulang**.

Aturan: tampak **tegak lurus dari atas**, persegi 2048×2048, **seamless/tileable**, cahaya rata tanpa bayangan, tanpa objek besar atau bercak mencolok (kalau ada, pengulangannya langsung kelihatan). Satu gambar mewakili petak **8×8 m**.

| Tekstur | Isi |
|---|---|
| Rumput subur | Rumput tropis pendek, hijau sedang tidak neon, sedikit tanah terlihat |
| Rumput kering | Hijau kekuningan, banyak tanah cokelat muda |
| Tanah | Tanah cokelat kemerahan padat, kerikil kecil |
| Sawah | Petak padi hijau muda dengan pematang tanah dan sedikit air |
| Pasir pantai | Pasir vulkanik abu kecokelatan, butiran halus |
| Batuan gunung | Batu abu gelap, retakan, abu vulkanik |
| Jalan tanah | Tanah padat lebih terang dengan bekas roda |
| Air | Biru kehijauan dengan riak halus |

*"Seamless tileable top-down ground texture, 8x8 meter patch, [isi], flat even lighting, no shadows, no large objects, photorealistic."*

## Prompt gabungan (gambar terpisah)

Untuk putaran pertama cukup satu variasi per objek; variasi lain menyusul.

### A. Objek (5 gambar)

```
Generate 5 SEPARATE images, one object per image. Do not combine objects into one image or a collage. Create images 1 to 5 in order, without asking me for confirmation.

RULES FOR ALL 5 IMAGES:
- Game asset reference sheet, 16:9, two views of the same object side by side: orthographic FRONT view and 45-degree TOP view. Both views must show exactly the same object.
- Plain white background, soft even overcast light, no hard shadows, no text, no people, no other objects.
- Photorealistic, natural East Java landscape, muted natural colors.
- Strong, clear silhouette readable from a distant game camera.
- Foliage as distinct solid clumps, not thousands of separate leaves. No wire-thin parts.

IMAGE 1, stone resource: a cluster of grey andesite volcanic boulders, angular and cracked, one large rock with 3 to 5 smaller ones stacked against it, flat lighter fracture faces, patches of dark moss near the base, gravel around it, small grass tufts in the gaps, one freshly quarried face, about 2.4 m wide and 1.3 m tall.

IMAGE 2, teak tree: straight grey-brown furrowed trunk with at least 2 m visible, very large broad medium-green leaves, slightly open oval canopy 3 to 4 m wide, visible roots at the base, about 7 m tall.

IMAGE 3, rain tree (trembesi): short thick trunk branching low, wide dense umbrella-shaped canopy about 4 m wide, about 6 m tall.

IMAGE 4, coconut palm: slender curved ringed trunk, 8 to 10 thick fronds, a few coconuts, about 8 m tall.

IMAGE 5, gold resource: dark brown-charcoal host rock with white quartz veins and irregular shiny warm-yellow gold veins and nuggets concentrated on the upper surfaces, a few gold flakes on the ground, no coins, no bars, no gem crystals, about 2.2 m wide and 1.2 m tall.
```

### B. Tekstur tanah (8 gambar)

```
Generate 8 SEPARATE images, one ground texture per image. Do not combine them into one image, grid or collage. Create images 1 to 8 in order, without asking me for confirmation.

RULES FOR ALL 8 IMAGES:
- Seamless tileable ground texture: left edge matches right edge, top matches bottom.
- Square 1:1, viewed straight down, representing an 8 x 8 meter patch at the same scale in all images.
- Flat even lighting, no shadows, no perspective, no text, no border.
- No large objects or standout patches that would reveal repetition.
- Photorealistic, East Java, natural muted colors with a consistent palette.

IMAGE 1: lush short tropical grass, medium green (not neon), a little soil showing.
IMAGE 2: dry grass, yellowish green with much light brown soil.
IMAGE 3: compact reddish-brown soil with small gravel.
IMAGE 4: rice paddy, young light-green rice plots with earthen dikes and a little water.
IMAGE 5: fine grey-brown volcanic beach sand.
IMAGE 6: dark grey mountain rock with cracks and volcanic ash.
IMAGE 7: lighter compacted dirt road surface with faint wheel tracks.
IMAGE 8: blue-green water with gentle ripples.
```

## Setelah gambar jadi

Simpan di `docs/referensi-alam/` dengan nama `batu-1.png`, `jati-1.png`, `emas-1.png`, `tanah-rumput-subur.png`, dan seterusnya. Tekstur terrain bisa langsung dipasang; objek 3D perlu dibuatkan metodenya dulu (metode yang ada sekarang khusus karakter manusia).
