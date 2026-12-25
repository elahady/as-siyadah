# Paket E: sumber daya medan Jatim

Cabang `unity-medan-sumber` (dari `main` f3bac93). Spesifikasi: `docs/RENCANA-MEDAN-JATIM.md` 2.8 dan paket E. Perilaku arena tidak berubah (semua di balik `Dunia.Medan`).

## Berkas
- `Scripts/Medan/SebarSumber.cs` (baru): logika murni dan deterministik. `SebarSumber.Titik(kunci)` mengembalikan `TitikSumber` (daerah, bahan, posisi dunia, isi, radius) dan disimpan di cache.
- `Scripts/Medan/PemeliharaSumber.cs` (baru, bukan MonoBehaviour): pembuatan malas GameObject per daerah.
- `Scripts/Ekonomi/Ekonomi.cs`: hanya `LetakkanSumberJatim()` (membuat dan memulai `PemeliharaSumber`), `Update()` (memanggil `Langkah`), dan `OnDestroy` (membubarkan). Panen arena dan aturan warga tidak disentuh.
- Uji: `Tests/Inti/EditMode/UjiSebarSumber.cs` (9 uji EditMode; berkas di assembly EditMode yang sudah ada supaya tidak membuat asmdef baru), `Tests/Ekonomi/UjiSumberJatim.cs` (4 uji PlayMode).

## Antarmuka untuk paket lain
```csharp
SebarSumber.Titik(string daerah);            // data titik (murni)
SebarSumber.Total(); SebarSumber.Kotak(daerah); SebarSumber.JarakKe(daerah, Vector3);
SebarSumber.Aktifkan(string daerah);         // buat objek sumber daerah itu dan TAHAN aktif (tidak diredam oleh jarak)
SebarSumber.Redam(string daerah);            // hancurkan objeknya (sisa isi tersimpan di data) dan lepas tahanan
PemeliharaSumber.Saat                        // pemelihara aktif (null di arena); ObjekAktif, Aktif(d), HidupDi(d), Langkah(dt)
```
`Aktifkan/Redam` no-op bila tidak ada pemelihara (arena). Paket C (tidur-bangun penghuni) cukup memanggilnya; tanpa dipanggil pun daerah bangun sendiri menurut jarak.

## Aturan sebaran
- Semua titik di daratan daerahnya (`Medan.DaerahDi == kunci`), ≥ 3 m dari tepi (`Medan.JarakKeTepi`, termasuk lubang enklaf), ≥ 2,1 m antar sumber (gugus arena berjarak 2,2).
- Lingkar markas penghuni: di luar `min(0,85·Jari, 45)+3` dari `Medan.Pusat` (dilonggarkan ke 0,6·lingkar+3, lalu ke 4 m, bila kota kecil kehabisan titik). Kota kecil (Jari < 40) hanya dijamin ≥ 4 m dari balai.
- Jumlah per daerah `clamp(3 + Jari/12, 3, 12)`; minyak: `ceil(Minyak/700)` sumur (maks 3) dengan cadangan `Minyak` dibagi rata (cadangan lawan arena); uranium: 1 bila tingkat ≥ 4, 2 bila tingkat 7. Sisanya pangan/kayu/batu (+emas bila ≥ 4): bahan khas (`DataKhas.Jenis` pangan/emas/kayu/batu, atau kata kunci komoditas: tebu/padi/ikan/udang/kopi... = pangan, jati/cengkih = kayu, marmer/kapur/semen/garam = batu) paling banyak dan isinya ×1,4; isi ikut tingkat (+8%/tingkat) dan jitter ±15%. Ikan dan tebu belum punya bahan sendiri, jadi dipetakan ke pangan.
- Dikelompokkan dalam gugus ≤ 4 sumber sebahan (spiral Vogel di sekitar pusat gugus; pusat dipilih terjauh dari markas dan gugus lain).
- Lamongan (35 sumber, anggaran 40): gugus awal dengan offset yang sama dengan `DekatMarkas` arena dari balai (10-17 m; pangan 220 dan kayu 170 per sumber, sedikit lebih lega karena hanya satu sisi), gugus kedua meniru `Tengah` arena pada 40-52 m (pangan, kayu, emas, batu, uranium), lalu tambahan di luar 22 m. Dalam 60 m dari balai: pangan ≈1445 (7 sumber), kayu ≈1510 (10), emas ≈1805 (4), batu ≈1715 (5), uranium 100; dengan stok awal cukup untuk barak dan ±20 prajurit.
- Anggaran: ≤ 12 per daerah, ≤ 40 Lamongan, ≤ 500 total. Hasil sekarang: 326 titik di 38 daerah (4 di kota enklaf kecil, 12 di Malang/Jember/Banyuwangi).

## Kinerja
- Titik dihitung malas saat sebuah daerah pertama mendekat (puluhan ms per daerah; sudah di-cache); semua 38 daerah ≈ 0,4 detik di EditMode.
- Pemelihara memeriksa tiap 0,5 detik: jarak datar dari tiap unit dan bangunan pemain serta fokus kamera (titik tembak sumbu pandang ke tanah) ke kotak sumber tiap daerah. Daerah bangun bila ≤ 110 m, tidur bila > 150 m selama 10 detik. Pemeriksaan: 0 byte alokasi (diukur: `[uji] alokasi 20 pemeriksaan jarak sumber: 0 byte`).
- Batas keras 400 GameObject sumber hidup (`SebarSumber.BatasObjek`): daerah yang akan melampauinya tidak dibangunkan. Pada praktik ≈ 35 di awal permainan (hanya Lamongan).
- Sisa panen disimpan di data saat daerah tidur; sumber yang habis tidak dibuat lagi. Titik yang tertutup alas bangunan (`Peta.Rintangan`) dilewati saat bangun dan tetap berupa data.

## Hasil uji
EditMode penuh: 82/82 lulus (9 baru `UjiSebarSumber`). PlayMode penuh: 285 lulus, 0 gagal, 2 dilewati (tangkapan layar yang memang dilewati; 4 uji baru `UjiSumberJatim` lulus). Hasil: `C:/w/_hasil/sumber-edit.xml`, `sumber-play.xml`.

## Risiko / catatan untuk paket lain
- Folder `Scripts/Medan/` dan `Medan.meta` juga dibuat paket A: `.meta` folder akan berbenturan saat gabung (ambil salah satu; isinya hanya folder). Namespace `SebarSumber` adalah `AsSiyadah.Ekonomi` (bukan `AsSiyadah.Medan`, supaya nama `Medan` tetap menunjuk kelas statis).
- `ModulTampilan.HiasSumber` menyimpan kamus `_sumber` menurut `GetHashCode` tanpa membersihkan: tiap bangun-tidur menambah entri (paket G/tampilan perlu membersihkan entri objek yang hancur).
- `Markas.TempatBoleh` dan `ModulPeradaban.TempatKosong` hanya melihat sumber yang hidup: bangunan pemain bisa berdiri di titik sumber daerah yang sedang tidur; saat bangun titik itu dilewati (tetap data).
- Jumlah total 326 titik jauh di bawah "ribuan"; keseimbangan (apakah cukup untuk menguasai 38 daerah) belum diukur. Angka ada di konstanta `SebarSumber` dan tabel isi di `IsiDasar`.
- Titik uji PlayMode memakai tanah datar P0 (kotak ±1000, hanya titik `Medan.Daratan`); kecocokan dengan NavMesh asli paket A (titik sumber di tepi pantai/lubang) belum dicek.
