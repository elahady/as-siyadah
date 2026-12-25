# Status Unity: peradaban dan kampanye

> **Diperbarui 25 Desember 2026:** konsep naik zaman di dokumen ini (tabel padanan, `NaikZaman`, `PilihanLandmark`, `BarisZaman`, tombol "Naik zaman") sudah dilepas; game kini satu zaman. Yang berlaku: [satu-zaman.md](satu-zaman.md). Sisanya dokumen ini tetap sejarah port.

Cabang: `unity-selesai-peradaban` (dari `main` yang sudah memuat `unity-peradaban`, ekonomi, markas, HUD, tempur, tampilan). Padanan Godot: `skrip/modul/peradaban.gd`, `skrip/kampanye.gd`, `uji/uji_peradaban.gd`. Dikerjakan 25 Desember 2026 di PC rumah (RTX 3060).

## Hasil uji (apa adanya)

Dijalankan dengan `unity test . --mode PlayMode --filter "AsSiyadah.Tests.Peradaban" --output C:/w/hasil-peradaban.xml` (Editor 6000.7.1f1, `main` terkompilasi 0 error):

| Rakitan / kelompok | Lulus / total |
|---|---|
| `AsSiyadah.Tests.Peradaban` (PlayMode) | **50 / 50** (diulang empat kali, stabil) |
| EditMode seluruh proyek | 40 / 40 |
| PlayMode seluruh proyek (202 uji) | 177 lulus, 24 gagal, 1 dilewati; **tidak satu pun gagal di rakitan peradaban**. Kegagalan ada di uji agent lain, lihat bagian "Temuan di luar folder saya" |

Rincian 50 uji: `UjiPeradaban` (+ `.Lanjut`) 24, `UjiKampanye` 19, `UjiPeradabanTerpadu` 7 (baru).

Keadaan awal (sebelum pekerjaan ini): 43 uji, 33 lulus, 9 gagal, 1 tak meyakinkan. Penyebabnya bukan salah aturan permainan, tetapi `main` gabungan sudah berbeda dari dunia tempat uji ditulis (lihat "Yang diperbaiki").

## Yang diperbaiki

1. **Uji tidak menyingkirkan modul lain sungguhan.** `PermainanPeradaban.Mulai` hanya `SetActive(false)` pada modul lain, padahal `Dunia.AmbilModul("markas"/"tempur")` tetap mengembalikan modul asli yang dimatikan, dan modul tampilan yang dimatikan masih berlangganan peristiwa lalu gagal `StartCoroutine` (6 uji gagal "Coroutine couldn't be started because the game object 'tampilan' is inactive"). Sekarang `Singkirkan` menghancurkan modul yang tak dipakai dan melepasnya dari `Dunia` (refleksi pada kamus modul, hanya di uji); modul tampilan dibiarkan hidup (`ModulTetap`). Jalur cadangan peradaban tanpa markas kini teruji sungguhan (sebelumnya "tak meyakinkan").
2. **HUD memindah label.** `Hud` memindahkan `BarisZaman` ke dalam bilahnya, sehingga `UiAkar.Find("BarisZaman")` null. Uji memakai `PermainanPeradaban.CariAnak` (cari sedalam apa pun). Perilaku modul tidak berubah (nama label tetap, sesuai kontrak di komentar HUD).
3. **Papan nama Roziq terbuang oleh modul tampilan** (temuan nyata, bukan salah uji). Tampilan membuang semua anak unit yang punya `MeshRenderer` (`BuangBentukLama`), sehingga papan nama Roziq (anak unit) lenyap begitu tampilan terpasang. Dibungkus sebagai anak berubah malah membuat uji tampilan `BentukSederhanaLamaSudahDilepas` gagal (mesh "Teks" pada roziq). Solusi akhir: papan nama jadi objek terpisah anak `Dunia` yang mengikuti unit (`ModulPeradaban.PapanNamaPahlawan`, `PapanMenghadapKamera.Ikuti`), lenyap bersama Roziq dan dibuat baru saat Roziq kembali. Teruji.

## Sudah dipindah (dibandingkan baris demi baris dengan Godot)

| Bagian Godot | Unity | Catatan |
|---|---|---|
| `pasang` (bonus + ciri khas + bekal daerah dikuasai, ciri khas lawan, Roziq, Gajah Mada untuk lawan Mojokerto) | `ModulPeradaban.Pasang` | sama |
| `naik_zaman`, `pilihan_landmark`, `landmark_dibangun`, `dirikan_landmark` (markas bila ada, jalur cadangan bayar sendiri + `_proyek`) | `ModulPeradaban.cs` | pilihan acak: `Random.Range` Unity (deret berbeda dari Godot) |
| `riset`, `bisa_riset`, `sedang_meriset`, riset tertunda tanpa balai kota/landmark | sama | |
| `beri_bonus` (`hp_bangunan` ke bangunan yang ada), `beri_teknologi` (+ Seruduk Kebo Kicak pada unit yang ada) | sama | |
| landmark rampung: naik zaman, bonus, pesan; landmark kedua zaman sama tak memberi apa-apa | `LandmarkRampung` | |
| hasil terus-menerus (Tambak Lele, Bandar Dagang, riset nuklir, Reaktor) dengan pecahan | `JalankanHasil` | `double` seperti Godot |
| ciri khas: Amuk Ranggalawe (sekali), Aji Angling Dharma (1,5/detik), Sumpah Palapa (90 dtk, 2 Bhayangkara, hp x1,4, berhenti bila pop penuh), Seruduk Kebo Kicak | `JalankanKhas`, `Perkuat` | |
| pahlawan Roziq (jeda 60 detik, aura 8 m, 2 darah/detik x pengali `pulih`) | `JalankanPahlawan`, `PanggilRoziq` | |
| nuklir: syarat, biaya, jeda 240, peringatan 10 detik, cincin tanda, ledakan melukai semua (kawan dan lawan) dengan luka 1200 x (1 - 0,6 jarak/radius), lewat `ITempur.BeriLuka` bila ada; peristiwa `NuklirLuncur`/`NuklirJatuh` | `LuncurkanNuklir`, `Ledakkan` | |
| tombol di balai kota/landmark (Naik zaman, Riset, Rudal Nuklir), mode penempatan (klik kiri, klik kanan, Esc), `tempat_kosong`, `_cari_tempat` (cincin 11/15/19/24 m, 12 arah), `_warga_terdekat` | `ModulPeradaban.Antarmuka.cs` | |
| baris HUD `BarisZaman`, `PeringatanNuklir`; teks biaya dan manfaat | sama | |
| akhir pertempuran: menang merebut daerah dan menyimpan, tombol "Kembali ke peta" | `SelesaiPertempuran` | |
| data: zaman, landmark, riset, nuklir, daerah (semua angka dicocokkan dengan `data.gd`) | `Data.cs` (milik fondasi) | cocok |
| peta kampanye: `TITIK`, `BATAS`, poligon berliku bersama, transformasi, klik daerah, tombol Serang, "Mulai dari awal" + dialog | `Kampanye/PetaKampanye`, `GambarPeta`, `GeometriPeta` | |
| progres: `simpan`, `muat` (lamongan selalu ada, nama tak dikenal dibuang, berkas rusak diabaikan), `rebut`, `mulai_ulang`, `bisa_diserang` (tetangga + syarat) | `Kampanye/ProgresKampanye` | berkas: `persistentDataPath/kampanye.json` |

## Uji gabungan baru (`UjiPeradabanTerpadu`, modul asli)

1. Naik zaman membayar **tepat sekali** lewat markas asli (selisih stok = `BiayaBangun`), HUD bahan ekonomi asli mengikuti, markas asli menugasi 1 sampai 4 warga (`TugasBangun`), landmark rampung dibangun warga, zaman 2 + bonus landmark berlaku, warga bebas lagi.
2. Bahan kurang satu ditolak tanpa memotong apa pun; pas habis diterima.
3. Markas asli menolak tempat terhalang (di atas balai kota) dan jenis non-landmark tanpa memotong bahan.
4. Riset Irigasi: biaya terbayar, HUD mengikuti, lalu laju kumpul ekonomi asli naik sekitar 15 persen (8 detik: lebih banyak, selisih paling banyak 2).
5. Nuklir lewat tempur asli menghancurkan bangunan kawan dan lawan di dalam radius, tidak melukai yang di luar, tidak meledak sebelum 10 detik.
6. Lawan asli (Tuban, tingkat 1) memanggil `NaikZaman` peradaban, markas asli mendirikan, dan zaman lawan naik ke 2.
7. Tombol "Kembali ke peta" tetap yang paling atas saat diraycast di bawah `LayarAkhir` milik tempur asli.

## Beda perilaku dari Godot

- Pilihan landmark acak, hutan, dan garis batas peta berliku memakai RNG .NET/hash stabil, bukan RNG/`hash()` Godot: garis batas tiap daerah tetap sama tiap dijalankan, tetapi bentuk likunya tidak identik dengan Godot (dua daerah berbagi batas persis sama, sama seperti Godot).
- Cincin peringatan nuklir: Godot `TorusMesh` (tabung melingkar), Unity cincin datar `CincinLebar` (hanya tampilan; radius sama).
- Papan nama Roziq: `TextMesh` objek terpisah (Godot: `Label3D` anak unit), sebab di Unity anak bermesh dibuang oleh modul tampilan.
- Mode penempatan memakai penangkap klik uGUI penuh layar di belakang HUD (bukan `set_input_as_handled`). Esc juga ikut dibaca `Pilihan` (membatalkan pilihan) pada bingkai yang sama, sedangkan di Godot Esc dihabiskan modul peradaban.
- Pengali `Tim.Kali` dan biaya bangunan memakai `float` (fondasi), Godot `float` 64-bit: biaya yang tepat jatuh di .5 setelah dua pengali bisa berbeda satu satuan; tidak ada kombinasi data sekarang yang menyentuhnya.
- `Dunia` melangkahkan modul lewat `FixedUpdate` 60 Hz; uji memajukan waktu lewat `Langkah(dt)` atau bingkai tetap (`captureFramerate = 60`).

## Belum / tidak dikerjakan

- **`Kontrak/IPeradaban.cs` tidak diperluas.** Anggota baru akan merusak tiruan `IPeradaban` di `Tests/Tempur/ModulTiruan.cs` dan `Tests/Tampilan/UjiTampilan.cs` (bukan milik saya). Anggota publik di `ModulPeradaban` (`BisaRiset`, `SedangMeriset`, `PilihanLandmark`, `BiayaBangun`, `BiayaRiset`, `JedaNuklir`, `TempatKosong`, `BeriBonus`) siap dinaikkan ke antarmuka bila agent tempur/tampilan ikut menyesuaikan tiruannya.
- Belum dicoba tangan (klik mouse sungguhan di layar kampanye, dialog "Mulai dari awal", penempatan landmark dan nuklir dengan tetikus, tampilan peta di 3440x1440). Semua baru lewat kode, `onClick.Invoke`, dan raycast `EventSystem`.
- Tangkapan layar layar kampanye belum diambil.
- `Assets/Scenes/Kampanye.unity` tidak diubah dan tidak perlu diubah: `PemicuKampanye` menemukan `PetaKampanye` lewat refleksi (teruji `PemicuKampanyeMenemukanPenyusunLewatRefleksi` dan `AlurLengkapSerangMenangKembaliKePeta`, yang memuat adegan sungguhan dari Build Settings).

## Temuan di luar folder saya (butuh keputusan pemilik atau agent pemilik)

Uji PlayMode seluruh proyek: 24 gagal, semuanya di folder agent lain; sebagian besar tampak karena `main` gabungan kini memasang modul peradaban/ekonomi/markas asli, sedangkan uji itu ditulis saat modul-modul itu belum ada:

- `UjiInti` (`AdeganUtamaBerjalanDariBuildSettings`, `PertempuranPenuhBerdiriTanpaError`): "10 warga" tetapi ada 11 unit, yaitu **Roziq** dari modul peradaban (perilaku Godot). Ubah uji menghitung hanya `warga`.
- `UjiMarkas` (4 uji): jumlah tombol dan "warga tim lain tidak ikut" berubah karena tombol peradaban muncul di balai kota yang terpilih dan modul ekonomi/Roziq ikut hadir. Uji perlu mengisolasi modul (lihat `PermainanPeradaban.Singkirkan`).
- `UjiLawan` (6 uji): uji jalur cadangan ("tanpa peradaban", "tanpa ekonomi", "tanpa markas") ternyata memuat modul asli (`AmbilModul("ekonomi")` tidak null) karena `SetActive(false)` tidak melepas modul dari `Dunia`; penghitungan "dua prajurit sekutu" kini 3 (satu lagi pahlawan). Pola `Singkirkan` di `PermainanPeradaban.cs` bisa disalin.
- `UjiTampilan` (11 uji) dan `UjiHud` (`BarisBahan` milik ekonomi tidak tersembunyi): tidak saya telusuri; pesannya (mesh nol pada prajurit, `NullReferenceException`, suara "klik" null) tampak terkait prefab/Resources tampilan, bukan peradaban. Satu uji tampilan yang sempat gagal karena papan nama Roziq (`BentukSederhanaLamaSudahDilepas`) sudah lulus lagi setelah perbaikan di atas.
- `UjiInti.BangunanMemanggangUlangNavmeshDanMenambahPop` ("alas rumah tidak bisa diinjak lagi", jarak 0): tidak saya telusuri.
- Bug Godot yang dipertahankan di port lawan (pekerja bangun milik markas, lihat `PINDAH-UNITY.md`) tidak menyangkut modul ini.
- Tidak ada perubahan pada `ProjectSettings/`, `Packages/manifest.json`, `Assets/Scenes/`, dan tidak ada paket baru.

## Cara menjalankan

```
unity test unity/AsSiyadah --mode PlayMode --filter "AsSiyadah.Tests.Peradaban" --output C:/w/hasil-peradaban.xml
```

(Editor harus tertutup; dengan Editor terbuka pakai `unity command test run --mode playmode --filter AsSiyadah.Tests.Peradaban --filter-type Assembly --async-tests true` lalu `unity command test status`.)
