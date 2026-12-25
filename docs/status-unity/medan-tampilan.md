# Tampilan medan Jatim (paket G)

Cabang `unity-medan-tampilan`. Spesifikasi: `docs/RENCANA-MEDAN-JATIM.md` paket G, `docs/RENCANA-GRAFIS.md`, kontrak `medan-kontrak.md`, catatan `integrasi-medan.md`. Semua perilaku baru di balik `Dunia.Medan` (arena lama tidak berubah; ada uji yang membuktikannya).

## Yang dibangun

| Bagian | File | Isi |
|---|---|---|
| Jarak pantai | `Scripts/Medan/JarakPantai.cs` | Medan jarak bertanda ke pantai (laut +, darat -), 768x424 sel, jarak Euklides eksak (Felzenszwalb), tekstur RHalf (nilai = meter/100). Dibangun sekali per sesi (±125 ms). Dipakai shader tanah (pasir dekat pantai), laut (warna kedalaman, busa) dan garis (redam di pantai). |
| Shader tanah | `Scripts/Tampilan/Resources/AsSiyadah/TanahJatim.shader` | Salinan jalur maju `VertexColorLit` + derau nilai (hash bilangan bulat) untuk bercak hutan/ladang, bintik rumput, pasir pantai, tint pemilik 8%, normal derau untuk bayangan matahari, detail memudar 120-600 m. Pass bayangan/depth memakai `UsePass` ke `VertexColorLit`. |
| Shader laut | `LautJatim.shader` | Warna menurut kedalaman (dari jarak pantai), dua lapis riak bergulir, pantulan langit Fresnel, busa pantai; ekstrapolasi di luar persegi peta supaya busa tidak memanjang ke tepi layar. |
| Shader garis | `GarisWilayah.shader` | Pita batas daerah: lebar membesar menurut jarak kamera (tetap terbaca di peta penuh), alfa memudar ke dalam, kilat saat direbut, diredam 78% di pantai. |
| Bahan | `Scripts/Medan/BahanMedan.cs` | Bahan statis tanah/laut/garis (jatuh balik ke bahan biasa bila shader tak ketemu) dan palet: biru pemain, merah lawan menurut tingkat, abu bos tersegel. **Palet = palet minimap paket B** (satu bahasa warna). |
| Pita garis | `Scripts/Medan/PembangunGaris.cs` | Mesh pita per daerah mengikuti semua cincin (enklaf ikut) dengan normal ke dalam dan batas miter 2,2; di-cache. |
| Selimut wilayah | `Scripts/Medan/SelimutWilayah.cs` | Tint milik per daerah (`MaterialPropertyBlock` `_Milik`) + pita garis berwarna (`_Warna`, `_Kilat`). Berlangganan `Wilayah.DaerahDirebut`: peralihan halus 1,6 s + kilat 1,2 s; tidak ada pekerjaan per bingkai bila tak ada peralihan (`SedangBeralih == 0`). |
| Penanda daerah | `Scripts/Tampilan/PenandaDaerah.cs` | 38 pin layang-layang menghadap kamera, muncul antara 220-320 m jarak kamera (daerah tidur tak punya GameObject, jadi di peta penuh tak ada isinya tanpa ini), diwarnai menurut kepemilikan; pin bos 1,3x dan abu selama tersegel. |
| LOD jarak | `Scripts/Tampilan/TingkatRincian.cs`, `ModulTampilan.Rincian.cs`, `PenandaUnitJauh.cs` | Hanya `Dunia.Medan`. Unit AI > 220 m dari kamera: renderer mati, animator `CullCompletely`, kebul/asap/api/perancah mati, digambar sebagai titik berwarna (`Graphics.RenderMeshInstanced`, dikelompokkan per warna). Bangunan AI > 700 m: disembunyikan. Histeresis 12% (tidak berkelip di ambang). Unit pemain tidak pernah dijauhkan. Unit jauh yang gugur dilepas tanpa mayat/efek. Bisa dimatikan: `ModulTampilan.RincianJarak = false`. |
| Alam Jatim | `ModulTampilan.Alam.cs` | Akar `AlamJatim` (selimut + penanda), kabut jarak eksponensial (0,00022, warna cakrawala), dan **`BersihkanSumber()`**: entri kamus `_sumber` yang `Simpul`-nya sudah hancur dibuang tiap `SesuaikanSumber` (risiko integrasi E terpenuhi; kamus tidak tumbuh saat daerah bangun-tidur berulang). |
| Peta | `Scripts/Medan/Peta.Jatim.cs` (paket A, diubah) | Tanah per daerah memakai `BahanMedan.Tanah`, laut `BahanMedan.Laut`; Suramadu tetap `PembangunTanah.Bahan`. |

Shader ditaruh di `Resources/AsSiyadah/` (dicari lewat `Shader.Find`, aman di build tanpa menyentuh pengaturan Always Included Shaders di `ProjectSettings`).

## Uji

- EditMode `UjiTampilanMedanMurni` (12 uji): jarak pantai (sintetis, diagonal, peta nyata), normal pita ke dalam untuk 38 daerah, enklaf, kunci tak dikenal, determinisme, histeresis `TingkatRincian`, `PenandaDaerah.Ukuran`, mesh titik jauh.
- PlayMode `UjiTampilanMedan` (11 uji): shader terpasang di 38 tanah + laut + garis, arena tak terpengaruh, peralihan selimut mulus dan selesai tanpa kerja tersisa, pin muncul hanya saat kamera jauh dan ikut biru saat direbut, unit AI jauh jadi titik lalu kembali penuh saat kamera mendekat, unit pemain kebal LOD, histeresis, bangunan jauh, LOD bisa dimatikan, unit jauh gugur tanpa mayat, kamus sumber dibersihkan (hancur dan bangun-tidur berulang).
- `TangkapanMedan` dan `UjiKinerjaMedan` bertanda `[Explicit]` (menulis PNG / file hasil); jalankan dengan `--filter` namanya.

**Hasil penuh (25 Des 2026):** EditMode 129 uji: 127 lulus, 0 gagal, 2 dilewati. PlayMode 356 uji: 350 lulus, 5 dilewati, 1 gagal pada proses penuh pertama: `UjiMedanPeta.TanahDipasangSatuMeshPerDaerahDanSedikitDrawCall` (milik paket A) menegaskan bahan tanah = `PembangunTanah.Bahan`; akibat perubahan saya (tanah kini `BahanMedan.Tanah`). Saya ubah satu asersi itu ke `BahanMedan.Tanah` (niat uji tetap: satu bahan bersama) dan menjalankan ulang `UjiMedanPeta`: 11/11 lulus. Proses PlayMode penuh tidak diulang dari awal setelah perbaikan itu.

## Kinerja

Alat: `UjiKinerjaMedan` ([Explicit], hasil mentah `docs/status-unity/medan-tampilan-kinerja.txt`). **Editor batch Unity, bukan build Player**; GPU RTX 3060 (D3D12). Tiap sampel = satu bingkai permainan (semua modul) + satu `Camera.Render()` ke RenderTexture dengan sinkronisasi GPU; 90 sampel setelah 30 bingkai pemanasan (termasuk render). Kasus: 4 daerah penghuni terbangun bersamaan (batas `PenjagaDaerah.BatasAktif`; terpilih menurut tingkat tertinggi: sumenep, pamekasan, banyuwangi, kota_blitar), isi 72 unit + 56 bangunan (semua tim). Angka = rata-rata per bingkai.

**Biaya awal (sekali per sesi Jatim):** sampel daratan 90 ms + jarak pantai 23 ms (±115 ms) dan pita garis 38 daerah 7 ms (6.476 simpul/segitiga).

| Resolusi | Kamera | LOD mati (ms / FPS) | LOD nyala (ms / FPS) | Renderer aktif mati -> nyala |
|---|---|---|---|---|
| 1600x900 | dekat 60 m | 7,32 / 137 | 5,91 / 169 | 829 -> 571 |
| 1600x900 | sedang 260 m | 3,46 / 289 | 3,40 / 294 | 553 -> 228 |
| 1600x900 | peta penuh | 7,13 / 140 | 3,40 / 294 | 588 -> 263 |
| 3440x1440 | dekat 60 m | 9,84 / 102 | 9,80 / 102 | 864 -> 606 |
| 3440x1440 | sedang 260 m | 6,47 / 155 | 6,36 / 157 | 588 -> 263 |
| 3440x1440 | peta penuh | 10,13 / 99 | 6,36 / 157 | 588 -> 263 |

Bacaan jujur:
- LOD menghemat paling besar di peta penuh (CPU `Update` animasi 3,05 -> 1,26 ms; total 7,1 -> 3,4 ms di 1600x900), tempat semua penghuni aktif ikut dianimasikan padahal hanya titik kecil. Di kamera dekat, LOD menghemat ±20% di 1600x900 dan nyaris tak berubah di 3440x1440 (di sana terikat GPU/resolusi, bukan jumlah model).
- Semua skenario jauh di bawah anggaran 16,7 ms, tetapi hanya 4 daerah yang bisa hidup bersamaan dan hanya 72 unit/56 bangunan terukur; angka "±1.270 entitas" tak pernah hidup serentak karena `BatasAktif`. Bila batas itu dinaikkan atau pasukan pemain mendekati 100, ukur ulang.
- Percobaan pertama menampilkan 25,6 ms pada skenario pertama (render pertama, kompilasi varian shader); itu artefak pemanasan dan sudah dihilangkan dengan pemanasan yang ikut merender. Di Player pertama kali melihat shader baru dapat tersendat sekali.
- Pengukuran Editor tidak sama dengan build Player; angka dipakai sebagai perbandingan relatif.


## Tangkapan layar

`docs/grafis/medan-tampilan-*.png` (1600x900; versi 3440x1440 dibuat oleh uji yang sama dan tidak di-commit karena besar). Sebelum perubahan: `docs/grafis/_sebelum/`. Dibuat lewat `Camera.Render()` manual ke RenderTexture (`WaitForEndOfFrame` tak pernah datang di Editor batch).

Dinilai dengan membuka PNG (jujur):
- **Peta penuh (5, 7)**: bagus. 38 pin terbaca, pita batas daerah jelas, pantai berbusa, laut berwarna kedalaman, Lamongan dan daerah direbut berwarna biru, pin bos abu. Kabut/haze agak menutup warna daratan, tapi tetap terbaca.
- **Menengah (8, 2, 3)**: baik. Batas biru/merah, laut beriak, pita tipis tak mengganggu.
- **Dekat (1, 9)**: tanah masih **polos dan agak kabur** (derau rendah frekuensi, tanpa tekstur rumput nyata); lebih baik dari lapangan hijau datar semula, tetapi belum "cantik". Tekstur tanah sungguhan butuh aset seni (di luar paket G).
- **Suramadu (4)**: laut baik; jembatan tetap kotak abu paket A; kilau riak di sana agak berbintik.
- Tangkapan 3440x1440 tidak ditinjau satu per satu (hanya 1600x900).


## Keputusan konservatif (selera pemilik, bisa diubah)

- Warna kepemilikan memakai palet minimap yang sudah ada (biru pemain, merah lawan menurut tingkat, abu bos tersegel); tidak membuat palet baru.
- Tint pemilik pada tanah hanya 8% (tanah tetap hijau alami; pemilik terbaca terutama dari pita batas dan pin).
- Kabut jarak tipis (0,00022) dan berwarna cakrawala; peta penuh tidak ikut memudar.
- Ambang LOD 220 m (unit) dan 700 m (bangunan), pin 220-320 m: angka mudah diubah di `TingkatRincian`/`PenandaDaerah`.
- Pemain tidak pernah kena LOD (batas populasi 100), jadi tampilan pasukan sendiri tak berubah.

## MENYIMPANG dari rencana

- **Selimut wilayah** berupa tint per daerah + mesh pita vektor, bukan tekstur selimut 2048x1129 seperti di rencana. Alasan: tajam di semua zoom, tanpa tekstur 9 MB, gambar ulang saat direbut hanya mengubah dua properti. Kekurangan: 38 gambar tambahan (pita) dan `MaterialPropertyBlock` (bukan SRP batcher; ±40 draw, tidak terukur sebagai masalah).
- **Penanda daerah** (pin 38 daerah) menggantikan "penanda balai": daerah tidur tak punya entitas, jadi balai tak ada.
- Tidak ada pohon/hiasan/gunung latar khusus Jatim (belum diminta paket G secara rinci; pohon dari sumber daya paket E tetap).
- Tidak ada LOD tengah memakai `Assets/Models/Prajurit/prajurit-ringan.fbx` (5,1k segitiga; belum ada prefab). Lompatan model penuh ke titik sudah cukup di ukuran populasi yang diukur; kandidat tindak lanjut.
- Jembatan Suramadu (kotak abu paket A) tidak didesain ulang.
- LOD bayangan tidak dibuat: jarak bayangan di aset URP hanya 50 m, jadi tak ada yang dihemat.
- Mengubah `Peta.Jatim.cs` (milik paket A) secara minimal: hanya bahan tanah/laut.

## Risiko untuk paket F dan berikutnya

- `ModulTampilan.RincianJarak` bersifat statis dan di-reset hanya oleh uji; domain reload dimatikan, jadi kode lain yang mematikannya harus mengembalikannya.
- `RenderSettings.fog` kini menyala di Jatim (arena tetap mati); uji paket lain yang membaca fog harus memperhitungkannya.
- Entitas AI yang jauh tidak punya renderer aktif: tangkapan layar/HUD yang membaca `Renderer` unit AI (mis. untuk picking) harus memakai posisi entitas, bukan renderer.
- Warna tint pemilik dan pin dibaca dari `Wilayah`; paket yang mengubah kepemilikan tanpa `Wilayah.Rebut` (mis. memuat simpanan) perlu memanggil `SelimutWilayah.Atur` / membuat ulang modul tampilan.
- Pengukuran di Editor batch, bukan build Player; belum diukur pada 37 daerah berpenghuni karena `PenjagaDaerah.BatasAktif = 4` membatasi daerah hidup bersamaan.
