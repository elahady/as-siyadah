# Medan Jatim: paket F (uji, integrasi, benchmark, tangkapan layar)

Dikerjakan 25 Desember 2026 oleh koordinator integrasi di worktree `C:/w/integrasi` (cabang `unity-integrasi-g`, dari `origin/main` `f48ab0c`). Paket G digabung dulu, lalu bagian paket F yang tidak menunggu pemilik. Hasil XML di `C:/w/_hasil/g-*.xml` dan `f-*.xml` (tidak di repo).

## Keputusan pemilik (25 Desember 2026): layar peta kampanye DIPERTAHANKAN

Layar peta kampanye tidak dipensiunkan: ia dipakai sebagai **pintasan dari peta kampanye ke peta permainan Jatim**. Dipertahankan apa adanya: `PetaKampanye`, `PemicuKampanye`, `Kampanye.unity`, `UjiKampanye`, `UjiLayarGaya`, tombol "Peta" di HUD (bagian `UjiHud`-nya), dan dandanan UI-2. Rencana pensiun di `RENCANA-MEDAN-JATIM.md` bagian 2.10/2.11 (baris 65 dan 68) tidak dijalankan.

Jalur pintasan sebelumnya BELUM tersambung (tombol "SERANG DAERAH" hanya membuka arena lama `Utama.unity`; layar akhir Jatim sengaja tanpa tombol kembali). Sekarang tersambung dua arah dan diuji dari adegan nyata:

| Langkah | Perubahan | Uji |
|---|---|---|
| Kampanye -> Jatim | tombol baru "BUKA DI PETA JATIM" di kartu daerah (`PetaKampanye.TombolJatim`, `BukaPetaJatim`) memanggil `Sesi.KeJatim(daerahTerpilih)`; adegan `Jatim.unity` dimuat bertahap, kamera menyorot daerah terpilih (`Sesi.FokusJatim`, sekali pakai, jarak 120 m), pemain tetap mulai dari Lamongan | `UjiPintasanKampanye.PetaKampanyeMemuatJatimLaluKembaliKePetaDanArenaTetapBisa` |
| Jatim -> kampanye | layar akhir Jatim kini punya tombol "Kembali ke peta" (`Sesi.KeKampanye`); tombol "Peta" di HUD Jatim (dua klik) juga pulang ke kampanye | sama, dan `UjiPintasanKampanye.TombolPetaDiHudJatimKembaliKeKampanye` |
| Kebersihan keadaan | `Sesi.KeKampanye` dari Jatim mengembalikan `Mode` ke Arena dan mengosongkan `Sesi.Dikuasai` (hanya Lamongan) supaya kepemilikan Jatim tidak bocor ke progres kampanye (peta kampanye memuat progresnya dari berkas); `Sesi.KePertempuran` mengembalikan `Mode` ke Arena (tanpa ini "Serang Daerah" sesudah bermain Jatim akan memuat Jatim lagi) | uji yang sama: sesudah pulang `Sesi.Dikuasai == [lamongan]`, `Mode == Arena`, lalu "SERANG DAERAH" tetap membuka arena (`Dunia.Medan == false`) |

Yang TIDAK berubah: kampanye per daerah (arena + `ProgresKampanye.Rebut`/simpan) tetap jalan; bermain di Jatim tidak menulis/menyimpan progres kampanye (simpan/muat Jatim = Tahap 2). Jadi dua mode hidup berdampingan: kampanye lama (satu daerah per pertempuran) dan peta Jatim terbuka.

MENYIMPANG (diminta koordinator): ini fitur baru, bukan hanya uji. Uji lama yang menegaskan "tak ada tombol kembali di layar akhir Jatim" (`UjiKepemilikanDaerah.MenangBilaSemua...`) dibalik menjadi "ada". Catatan UI-2 di `integrasi-ui.md` ("pada Jatim hanya satu tombol") kini usang.

## Tahap 1: gabung paket G

`origin/unity-medan-tampilan` (`45200e5`) digabung `--no-ff` ke `main` menjadi `0e5895e`. Tanpa konflik teks. Pemeriksaan makna: G tidak menyentuh `Hud`; di `ModulTampilan` hanya menambah titik sambung LOD (`PerbaruiRincian`, `AturRincianAwal`, lompatan animasi untuk wujud `Jauh`, bersih-bersih `_titikJauh`/`_akarJatim`), dan di `Peta.Jatim.cs` hanya mengganti bahan tanah dan laut (suramadu tetap bahan lama). Tidak ada tabrakan dengan UI-1/UI-2. Satu uji paket A (`UjiMedanPeta.TanahDipasangSatuMeshPerDaerah...`) sudah diselaraskan G.

| | EditMode | PlayMode penuh |
|---|---|---|
| Gabungan G (`0e5895e`) | 129: 127 lulus, 0 gagal, 2 dilewati | 383: 373 lulus, 0 gagal, 10 dilewati (semua [Explicit]/tangkapan layar) |

Berbeda dengan catatan agen G (1 gagal pada proses penuh pertama, tidak diulang): PlayMode penuh di hasil gabungan hijau, jadi perbaikan asersinya cukup.

## Tahap 2: bagian F yang tidak menunggu keputusan

### (a) Uji integrasi medan end-to-end: `Tests/Medan/`

Rakitan baru `AsSiyadah.Tests.Medan`. `UjiMedanJatimUjungKeUjung` (8 uji PlayMode, penghuni ASLI paket C, bukan entitas buatan):

| Uji | Isi |
|---|---|
| `AdeganJatimMembentukPetaDanLamonganMilikPemain` | mulai dari `Jatim.unity` (muat bertahap): NavMesh siap, tanpa modul `lawan`, Lamongan satu-satunya milik pemain, satu balai + 5 warga (+ pahlawan awal) di Lamongan di atas NavMesh, bahan awal 200/200/100, 37 rekaman penghuni, selimut 38 daerah, kamera di Lamongan menghadap utara, minimap terpasang |
| `DaerahLawanTerisiSesuaiTingkatDanBerada_DiDalamDaerahnya` | satu daerah per tingkat 1..7 dibangunkan; semua penghuni ada, tim bersama, di dalam poligon daerahnya, tepat satu balai, jumlah bangunan dan pasukan = rencana `TataLetak` tingkat itu, monoton menurut tingkat, Gajah Mada di bos, balai bos kebal |
| `MerebutDaerahMemindahKepemilikanBangunanPasukanDanSelimut` | (adegan) balai Tuban runtuh: direbut sekali, pesan, `Sesi.Dikuasai`, bangunan berpindah ke pemain, pasukan menyerah sesudah jeda tanpa korban, daerah lain utuh, selimut beralih selesai tanpa kerja tersisa |
| `PasukanPemainMenyerangBalaiLawanLaluMerebutDaerah` | pertempuran sungguhan: 24 prajurit + 6 tank memerintah serang balai daerah tingkat 1; direbut dalam ±569 bingkai (±9 detik permainan) |
| `SegelBosMembukaSesudahTigaPuluhEnamDaerahLaluBosBisaDirebut` | bos nyata kebal (luka diabaikan), pesan "terkunci ... (1/36)", 35 belum cukup, 36 membuka segel + pesan, balai bos runtuh = Kab. Mojokerto direbut |
| `MenangSesudahSemuaTigaPuluhDelapanDaerahDikuasai` | 37 direbut, balai Kota Mojokerto (kantong) nyata runtuh -> menang, layar akhir "JAWA TIMUR DIKUASAI" dengan tombol Main lagi dan Kembali ke peta |
| `KalahBilaPemainKehilanganSemuanya` | kalah, layar "KALAH" |
| `ArenaTetapJalanDenganLawanAktifDanTanpaBekasMedan` | arena: `Medan=false`, tanpa `Wilayah`/selimut, modul penjaga dan pemantau diam, `lawan` terpasang dan berkembang selama 90 detik, menang dengan layar "MENANG" |

Tambahan: `UjiPintasanKampanye` (2 uji, lihat atas) dan `UjiKonsolMedan` (lihat (d)). Semua lulus. Uji yang menghitung entitas menyaring tim atau memakai penghuni nyata; `TanpaPenghuni()` tidak diperlukan karena uji ini membangun lewat modul asli. Tidak ada uji yang menyentuh `ModulTampilan.RincianJarak` kecuali benchmark, yang mengembalikannya di `finally`.

### (b) Benchmark S2 (`UjiBebanMedan`, [Explicit], `docs/status-unity/medan-jatim-benchmark.txt`)

Editor batch, RTX 3060 (D3D12), bukan build Player dan bukan RTX 3050 target. 1600x900, 60 sampel per skenario (bingkai permainan + render + sinkronisasi GPU), pemanasan global sebelum mengukur. Tabel = total ms (FPS) per bingkai.

Kasus bawaan (BatasAktif = 4; daerah tingkat tertinggi: 138 unit + 135 bangunan = 273 entitas):

| Kamera | LOD mati | LOD nyala |
|---|---|---|
| dekat 60 m | 7,44 (134) | 6,62 (151) |
| sedang 260 m | 7,72 (130) | 4,65 (215) |
| peta penuh | 7,17 (140) | 5,07 (197) |

Kasus terburuk (`PenjagaDaerah.BatasAktif` dinaikkan ke 40: SEMUA 37 daerah terbangun serentak, 606 unit + 552 bangunan = **1.158 entitas**, bukan ±1.270 dari perkiraan awal):

| Kamera | LOD mati | LOD nyala |
|---|---|---|
| dekat 60 m | 9,31 (107) | 8,11 (123) |
| sedang 260 m | 11,92 (84) | 7,53 (133) |
| peta penuh | **35,89 (28)** | 7,74 (129) |

Fase bangun: bawaan 35 bingkai (88 ms nyata); semua 37 daerah 145 bingkai (438 ms nyata), bingkai terburuk 6,7 ms (tanpa lonjakan; pembangunan 8 entitas/bingkai dan pembaruan NavMesh per kelompok menahan). Memori Unity +9 MB (4 daerah) dan +51 MB (37 daerah).

Bacaan jujur:
- `BatasAktif = 4` membuat angka 1.158/1.270 entitas **tidak pernah serentak** di permainan; kasus terburuk hanya untuk mengetahui plafon. Di kasus terburuk tanpa LOD, peta penuh jatuh ke 28 FPS (3.357 renderer aktif); dengan LOD jarak (G) kembali ke 129 FPS (659 renderer). Jadi LOD jarak itulah yang membuat batas bisa dinaikkan; tanpanya batas 4 wajib.
- Kasus dekat/sedang di kasus terburuk tetap di bawah 12 ms. Penyebab FPS berat bukan logika AI (bingkai permainan 3,5-5,8 ms untuk 1.158 entitas) tetapi jumlah renderer.
- Belum diukur: pasukan pemain mendekati batas penduduk 100 bersamaan dengan daerah ramai, pertempuran besar (O(n²) pemindaian `Tempur`), dan build Player/RTX 3050.
- Memori terukur lewat `Profiler.GetTotalAllocatedMemoryLong` di Editor (termasuk Editor), hanya selisihnya yang bermakna.

### (c) Tangkapan layar akhir (`TangkapanMedanAkhir`, [Explicit], `docs/grafis/medan-jatim-akhir-*.png`)

13 berkas: 1600x900 (tujuh adegan), 2560x1080 dan 1000x640 (awal Lamongan, peta penuh, bos tersegel). Dibuat dengan kamera ke RenderTexture (bukan `.exe`, tidak mengubah layar/registri). Dinilai dengan membuka gambar:

- **Awal Lamongan (1600x900, 2560x1080, 1000x640): baik dan terbaca.** HUD bergaya (bahan, penduduk, panel bangun, minimap berbingkai amber), tidak terpotong di 1000x640, tetapi di 1000x640 huruf kartu bangun dan bilah atas sangat kecil (sudah dicatat di `integrasi-ui.md`). Tanah dekat polos dan agak kabur (belum "cantik"; butuh aset seni).
- **Peta penuh: baik.** 38 pin terbaca, batas daerah, pantai berbusa, laut berkedalaman, Lamongan biru, pin bos abu. HUD dan minimap tampil (catatan teknis di bawah). Di 1000x640 minimap menutupi ujung tenggara peta (Banyuwangi) dan label daerah di atas minimap bertumpuk dengan peta.
- **Markas Tuban (T1) dan bos Kab. Mojokerto (T7, segel):** isi markas, pasukan, dan pesan "Kab. Mojokerto terkunci: kuasai 36 daerah (1/36)" tampil jelas, minimap menunjuk lokasi; bos jelas lebih padat (41 bangunan + 45 unit) daripada Tuban (5 + 7). Pada 2560x1080 komposisi tetap rapi.
- **Suramadu:** laut dan pantai baik; jembatan tetap kotak abu polos (belum didesain), ada kubus ungu di tepi bawah (bangunan Surabaya berwarna daerahnya).
- **Sesudah merebut Tuban:** pesan "Tuban kini milikmu! 4 bangunan diambil alih, 7 prajurit menyerah. (2/38)", minimap menandai Tuban biru, batas penduduk naik 10 -> 20, bangunan menjadi warna tim pemain.
- **Temuan tampilan (bukan bug uji, perlu keputusan pemilik):** warna di dunia 3D dan di peta tidak sepadu. Penghuni lawan memakai warna daerahnya (Tuban BIRU, Mojokerto merah, Surabaya ungu) sedangkan di minimap, pin, dan selimut pemain = BIRU dan lawan = MERAH; bangunan pemain sendiri di dunia berwarna merah. Pemain bisa mengira markas Tuban (biru) milik sendiri, dan bos Kab. Mojokerto (merah) berwarna sama dengan bangunan pemain. Tint pemilik pada tanah (8%) nyaris tidak terlihat dari dekat; kepemilikan hanya terbaca dari pita batas, pin, dan minimap.
- **Catatan teknis tangkapan:** zoom jauh menaikkan `nearClip` kamera; kanvas Screen Space Camera pada `planeDistance 1` terpotong (HUD hilang di peta penuh pada percobaan pertama). Itu artefak cara menangkap (kanvas game aslinya Overlay), diperbaiki di uji dengan `planeDistance = nearClip + 1`.

### (d) Konsol

`UjiKonsolMedan` (uji biasa, lulus): memuat `Jatim.unity` lalu 4 menit permainan dengan 30 pasukan berjalan ke Tuban (Tuban akhirnya direbut), kamera menyapu (peta penuh, zoom, pindah daerah), `Wilayah.Rebut` tanpa pertempuran, peredaman semua daerah. Mencatat semua log lewat `Application.logMessageReceived`: **0 galat/pengecualian/assert, 0 peringatan.** Log Unity penuh dari proses itu (`-logFile`) juga diperiksa: hanya peringatan kompilasi CS0618 dari uji benchmark kami sendiri (sudah dihapus), tidak ada peringatan runtime, shader, atau NavMesh. Batas: ini Editor batch tanpa jendela; `.exe` dan permainan dengan tangan belum dijalankan, dan log Editor interaktif (pemilik) tidak diperiksa.

### Uji penuh dan penyimpangan

| | EditMode | PlayMode penuh |
|---|---|---|
| Akhir F (commit F di main) | 129: 127 lulus, 0 gagal, 2 dilewati (SpikeS1b/S1c.Jalankan, sengaja) | 396: 384 lulus, 0 gagal, 12 dilewati (semua [Explicit]: tangkapan layar, benchmark) |

Satu putaran penuh sebelumnya (sebelum UjiKonsolMedan ditambahkan) gagal sekali di UjiTahap1.DuaPuluhUnitBerjalanMenghindariRintangan (diketahui tidak stabil, `di dalam batu`); diulang sendirian lulus, dan putaran penuh akhir hijau.

- MENYIMPANG: `PenjagaDaerah.BatasAktif` diubah dari `const` menjadi `static int` (nilai 4 tetap) agar benchmark bisa menaikkannya; hanya `UjiBebanMedan` yang mengubahnya dan mengembalikannya di `finally`. Perilaku permainan tidak berubah.
- MENYIMPANG: pintasan kampanye -> Jatim adalah fitur baru (kode `Sesi.KeJatim`, `PetaKampanye.TombolJatim`, tombol Kembali di layar akhir Jatim), bukan hanya uji, atas keputusan pemilik.
- Tidak dikerjakan (menunggu pemilik atau di luar bagian ini): pensiun layar kampanye (dibatalkan), simpan/muat Jatim (Tahap 2), keseimbangan, tekstur tanah/jembatan Suramadu bergambar.

## Risiko dan hal terbuka

- Palet warna dunia vs peta tidak sepadu (lihat (c)); sebaiknya diputuskan satu bahasa warna (mis. pemain biru di mana-mana, semua penghuni merah/oranye, daerah dibedakan oleh ikon/pita).
- Pintasan kampanye -> Jatim belum menyimpan apa pun; merebut daerah di Jatim tidak menambah progres kampanye dan sebaliknya. Bila pemilik ingin keduanya satu progres, itu keputusan Tahap 2 (simpan/muat).
- LOD jarak adalah syarat nyata bila `BatasAktif` pernah dinaikkan; mematikan `ModulTampilan.RincianJarak` di peta penuh dengan banyak daerah aktif menjatuhkan FPS.
- Hasil kinerja dari Editor, RTX 3060; target RTX 3050 + build Player belum diukur.
- Perjalanan lintas peta (>5 menit pada 6 m/s) dan keseimbangan tingkat 4-7 belum dimainkan nyata. Satu pertempuran nyata diuji (24 prajurit + 6 tank vs tingkat 1: menang ±9 detik).
