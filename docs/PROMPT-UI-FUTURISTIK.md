# Prompt UI futuristik untuk AI gambar

Dibuat 25 Desember 2026 atas permintaan pemilik: UI seluruh game bergaya **futuristik**, referensinya dibuat di AI lain, lalu dipasang ke Unity. Dokumen ini berisi arahan gaya, daftar layar, prompt siap pakai (bahasa Inggris, karena AI gambar lebih patuh), dan cara menyerahkan hasilnya.

## 1. Arahan gaya (tempel di awal setiap prompt)

> Futuristic military strategy game UI (RTS), inspired by a modern near-future Indonesian setting. Dark graphite and deep navy panels with thin glowing cyan edge lines, subtle hex/circuit-grid texture, small orange-amber warning accents, chamfered (cut) corners instead of rounded corners, thin corner brackets, faint scan-line and glass blur. Clean flat vector look, high contrast, readable at small size. Typography: geometric technical sans (like Rajdhani / Orbitron / Exo 2). No fantasy ornaments, no wood, no stone. Original design, not copying any existing game. Flat orthographic UI mockup, no 3D perspective, no characters, no logos, no watermark.

Palet (usahakan konsisten di semua layar):
| Fungsi | Warna |
|---|---|
| Latar panel | `#0B1220` (opak 85%) |
| Tepi dan garis | `#2FD6E8` (cyan) |
| Teks utama | `#E8F4F8` |
| Teks redup / tombol mati | `#6B7C88` |
| Aksen penting (judul, pilihan) | `#FFC24A` (kuning-emas) |
| Bahaya / keluar / musuh | `#FF4D4D` |
| Tim pemain | `#3B82F6` (biru) |
| Musuh | `#E5484D` (merah) |

Kunci kesatuan: sudut dipotong 45 derajat, garis tepi 2 px, jarak antar elemen 8 px, satu keluarga huruf.

## 2. Informasi game untuk AI (tempel bila AI mau konteks)

Game strategi waktu nyata (RTS) satu zaman, tema penaklukan 38 kabupaten/kota Jawa Timur mulai dari Lamongan, pasukan modern dan gangguan elektronik. Enam bahan: pangan, kayu, emas, batu, minyak, uranium, ditambah penduduk (contoh 5/10). Layar dirancang 1600x900 dan harus tetap rapi di monitor ultra lebar 21:9 (elemen menempel ke tepi layar, bagian tengah kosong untuk medan).

## 3. Daftar layar dan elemen yang dibutuhkan

| No | Layar / elemen | Isi | Ukuran acuan |
|---|---|---|---|
| 1 | Bilah atas (HUD) | enam ikon bahan + angka, penduduk, nama pilihan ("Dipilih 5: 4 Warga, 1 Roziq"), baris petunjuk tombol, tombol Peta, Suara, Menu | selebar layar x 90 |
| 2 | Panel bawah | deret tombol aksi (Rumah, Barak, Bengkel, Menara, Bangunan khas, Serang Jalan) dengan tiga keadaan: normal, tak terjangkau (redup), terpilih | tombol 150x66 |
| 3 | Minimap | bingkai persegi di pojok kanan bawah dengan sudut dipotong dan penanda kamera | 240x240 |
| 4 | Menu jeda | judul "Jeda", tombol Lanjut, Layar penuh, Keluar (merah) | 360x330 |
| 5 | Peta kampanye | latar gelap, daerah berwarna menurut status (milik kita biru, bisa diserang kuning, terkunci abu), panel info daerah di kanan (nama, tingkat, tetangga, tombol Serang) | layar penuh |
| 6 | Kotak dialog | tanya konfirmasi dengan dua tombol; layar menang dan kalah | 600x300 |
| 7 | Ikon bahan | 6 ikon: pangan, kayu, emas, batu, minyak, uranium (garis tipis, satu warna aksen) | 64x64 |
| 8 | Ikon aksi | rumah, barak, bengkel, menara jaga, tembok, balai kota, bangunan khas | 64x64 |
| 9 | Tombol umum | empat keadaan: normal, sorot, ditekan, mati; varian utama (cyan), bahaya (merah) | 280x54 |

## 4. Prompt siap pakai

Tempel arahan gaya (bagian 1) sebelum tiap prompt di bawah.

**A. Papan gaya (hasilkan ini dulu, untuk dikunci)**
> UI style board for a futuristic RTS game: color palette swatches, a primary button in four states (normal, hover, pressed, disabled), a danger button, a panel frame with chamfered corners and corner brackets, a section title bar, a small icon set (6 resource icons: food, wood, gold, stone, oil, uranium), a progress bar, a tooltip, a divider line. Dark navy and graphite with cyan glow lines and amber accents. Organized on a clean dark grid, labeled.

**B. HUD pertempuran penuh (ultra lebar)**
> Full in-game HUD mockup for a futuristic RTS at 21:9 ultrawide, empty center showing a green low-poly terrain seen from above. Top: a slim translucent bar spanning the width with six resource icons and numbers (food 206, wood 200, gold 100, stone 0, oil 0, uranium 0) and population 5/10, a selection summary on the right "Selected 5: 4 Workers, 1 Soldier", and three small buttons "Map", "Sound", "Menu". Bottom left: a row of action buttons with icons and cost labels (House, Barracks, Workshop, Tower, Wall, Special Buildings), some dimmed. Bottom right: square minimap with chamfered corners and a camera frame. Chamfered corners, thin cyan lines, amber accents.

**C. Menu jeda**
> Pause menu modal for a futuristic RTS: darkened blurred game background, centered glass panel with chamfered corners and corner brackets, title "PAUSED" in technical sans with an amber underline, three stacked wide buttons "Resume" (cyan outline), "Toggle Fullscreen" (graphite), "Quit Game" (red outline), a faint hint line "Esc / F10". Subtle scan-lines and circuit pattern.

**D. Peta kampanye Jawa Timur**
> Campaign map screen for a futuristic strategy game showing the province of East Java, Indonesia as stylized flat regions (38 districts) on a dark navy holographic grid, thin cyan borders between districts. Regions are colored: owned (blue glow), attackable (amber glow), locked (dim gray). A right-side info panel with chamfered corners shows district name, level badge, neighbor list, and a prominent "ATTACK" button. A title bar at the top "CAMPAIGN". Clean, readable labels, no photo texture.

**E. Dialog menang/kalah**
> Victory and defeat result dialogs for a futuristic RTS: centered glass panel with chamfered corners, large title ("VICTORY" in cyan with amber accent / "DEFEAT" in red), a short stats table (time, units lost, districts held), two buttons "Back to Map" and "Retry". Dark blurred backdrop.

**F. Set ikon (hasilkan terpisah, latar transparan)**
> Icon set, 6 icons in a 3x2 grid on a transparent background: food (wheat), wood (log), gold (coin stack), stone (rock), oil (drop), uranium (hazard-ring atom). Single-color thin line style in cyan with a faint glow, consistent stroke width, 64x64 each, flat vector.

## 5. Yang saya butuhkan kembali (supaya bisa dipasang)

Tangkapan hasil AI cantik tetapi tidak bisa langsung dipakai. Mohon sertakan sebisanya:
1. Gambar tiap layar (PNG, resolusi tinggi) sebagai acuan tata letak.
2. **Potongan terpisah, latar transparan:** bingkai panel (satu gambar kecil yang bisa direntangkan, contoh 128x128 dengan sudut dipotong), tombol empat keadaan, ikon bahan dan aksi, bilah atas.
3. Bila AI tidak bisa memotong: cukup papan gaya (A) dan satu layar penuh; saya yang membuat potongannya dengan kode (garis, sudut potong, glow) sehingga tajam di resolusi apa pun.
4. Huruf: usul memakai keluarga bebas lisensi (SIL OFL) seperti Rajdhani atau Exo 2; beri tahu bila Anda memilih huruf lain.

Taruh hasilnya di `docs/referensi-ui/` (belum ada, buat saja) lalu kabari saya.

## 6. Catatan teknis untuk saya (pelaksana)

- UI memakai uGUI dengan kanvas 1600x900 mode Expand. Gaya bersama harus berada di satu tempat (kelas `GayaHud` di `Hud/HudGrafik.cs` sekarang), bukan tersebar.
- Bingkai dengan sudut dipotong dapat dibuat dengan sprite sliced 9-patch atau mesh gambar sendiri; ikon dan huruf dimuat sebagai aset, bukan dari internet saat jalan.
- Menu jeda (`Scripts/Inti/MenuJeda.cs`) hanya kotak datar; ia diganti pertama kali sebagai contoh gaya.
- Hati-hati dengan pekerjaan medan Jatim: paket kamera/minimap dan penghuni mengubah HUD dan minimap. Restyle HUD sebaiknya digabung setelah paket medan selesai agar tidak bentrok.
