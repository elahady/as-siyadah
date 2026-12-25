# Status Unity: model Warga terpasang di game (cabang `unity-model-warga`, 26 Desember 2026, PC rumah)

Unit `warga` kini memakai model Blender (`Assets/Models/Warga/warga.fbx`, lembar acuan pemilik) lewat prefab, bukan model prosedural. Jenis lain tidak disentuh (Teknisi, Laskar, dan seterusnya belum; Gajah Mada menunggu keputusan pemilik soal rok).

## Yang dibuat

| Berkas | Isi |
|---|---|
| `Assets/Animation/Editor/PembangunAset.cs` | Dirombak jadi berjalur (`Jalur`: FBX, folder tekstur, folder material, controller, prefab, nama). Jalur prajurit tidak berubah isinya; ditambah `BangunWarga()`, `BangunWargaRingan()`, titik masuk batch `BangunWargaBatch()` dan `BangunPrajuritBatch()`. Karakter lain tinggal menambah satu `Jalur`. |
| `Assets/Resources/Unit/Warga.prefab` | Prefab final model **penuh** (13,6 ribu segitiga, 3 SkinnedMeshRenderer: badan, `HelmGarisTim`, `RanselPelatTim`). Dimuat `ModelPrefab` (`Resources.Load("Unit/warga")`, cadangan `Unit/Warga`); prefab ada = menggantikan model prosedural. |
| `Assets/Prefabs/Warga/WargaRingan.prefab` | Model **ringan** (4,8 ribu segitiga, 1 renderer). Belum dipakai game (lihat "Kinerja" dan "Keputusan untuk pemilik"). |
| `Assets/Animation/WargaAnim.controller`, `WargaRinganAnim.controller` | Parameter `Laju`, `Serang`, `Mati`, `KecepatanJalan`, `KecepatanSerang`; state Diam, Jalan, Serang, Mati; transisi sama dengan prajurit (kontrak `PengendaliAnimasi`). |
| `Assets/Materials/Warga/Seragam.mat`, `Seragam_Ringan.mat`, `WARNA_TIM.mat` | URP Lit, GPU instancing. Material sendiri (tidak berbagi dengan prajurit). `Assets/Models/Warga/Tekstur*/` memuat atlas yang diekstrak dari FBX. |
| `PengendaliAnimasi`, `WarnaTim` | Dipakai ulang apa adanya dari prajurit (`Scripts/Tampilan/Prajurit/`); `WarnaTim` mewarnai 2 slot `WARNA_TIM` (garis helm dan pelat ransel) lewat `MaterialPropertyBlock`. |
| `Scripts/Tampilan/ModulTampilan.Animasi.cs` | Satu perubahan perilaku: warga berprefab tetap mengeluarkan **bunyi dan serpih kerja** (tebang, petik, tambang, bangun) dengan irama yang sama (helper `MajuKerja`). Tanpa ini perpindahan ke prefab mematikan bunyi kerja, karena sebelumnya hanya model prosedural yang memicunya. Tidak ada sistem animasi baru. |

Kontrak ukuran terpenuhi: tinggi 1,80 m (kaki di y = 0, ±0,03), menghadap +Z, lebar lengan < 1 m, tebal < 0,8 m. Hitbox/pilihan tidak terpengaruh: game tidak memakai collider tampilan; pilihan unit memakai titik layar `posisi + 0,8 m` (`Pilihan.cs`) dan radius logika 0,4 tidak berubah; HP, laju, NavMeshAgent tidak berubah (diuji).

## Cara membangun ulang prefab

```
unity run C:/w/<worktree>/unity/AsSiyadah --log-file C:/w/_hasil/bangun.log --no-tail -- -nographics -executeMethod AsSiyadah.Tampilan.PembangunAset.BangunWargaBatch
```
(`unity run` sudah menambah `-batchmode -quit`; jangan diteruskan lagi. Proyek tidak boleh sedang dibuka Editor.) Idempoten: setelan impor FBX (klip, rangka Generic, Optimize Game Objects, remap material), material, controller, dan prefab dibuat ulang. `warga.fbx.meta` dan `warga-ringan.fbx.meta` berubah dari bawaan (remap material, klip, optimizeGameObjects) dan disengaja di-commit, sama seperti prajurit. Membangun ulang controller menghasilkan ID acak dan urutan state berbeda di YAML (isi setara); setelah mencoba pada prajurit, hasilnya dikembalikan dengan `git checkout` supaya diff bersih.

Memakai model ringan sebagai model utama: jalankan `BangunWargaRingan()`, lalu ubah `Jalur` warga agar menunjuk `warga-ringan.fbx` (atau salin `WargaRingan.prefab` ke `Resources/Unit/Warga.prefab`).

## Hasil uji

- EditMode **penuh: 142 total, 140 lulus, 0 gagal, 2 dilewati** (`Explicit`/lain, bukan akibat saya). Uji baru `AsSiyadah.Tests.Warga.EditMode.WargaAsetTests` (13 kasus): komponen prefab (Animator, avatar, `PengendaliAnimasi`, `WarnaTim`, tanpa collider), parameter dan klip controller (berulang atau tidak, panjang), controller terhubung ke prefab yang benar, tinggi 1,8 m dan kaki di nol dan jejak (penuh dan ringan), menghadap +Z (ransel di -Z, garis tim di puncak helm), jumlah segitiga 8-16 ribu (penuh) dan 2,5-7 ribu (ringan) serta renderer, material URP Lit + atlas + `WARNA_TIM` tanpa tekstur, `WarnaTim` hanya mewarnai slot tim dan berbeda per tim, aset prajurit tetap terpisah.
- PlayMode **penuh: 405 total, 391 lulus, 0 gagal, 14 dilewati** (semua `Explicit`: benchmark dan tangkapan layar). Uji baru: `WargaAnimasiTests` (4: Diam/Jalan menurut laju dan kecepatan klip dibatasi 0,6-2,4; Serang selesai lalu kembali; Mati sekali main, bertahan, dan **titik terendah mesh antara -0,12 dan 0,05 m**, jadi tidak tenggelam; pose Jalan berbeda dari Diam) dan tiga uji integrasi di `UjiTampilan` (warga sungguhan: prefab, berwarna tim pemain dan musuh, aturan tidak berubah, tinggi dan kaki; animasi Diam, Jalan, Serang, bangkai Mati lalu dibersihkan; bunyi kerja tebang, petik, bangun tanpa klip kerja).
- Uji lama yang mengandaikan warga prosedural disesuaikan, bukan dilemahkan: `WargaMenebangMengayunKapak...` dan `WargaMembangunBerbunyiBangun` kini memakai `TanpaPrefab()` (jalur cadangan prosedural tetap diuji, nama diganti `WargaProsedural...`); `PrajuritSungguhan...` menegaskan "jenis lain belum punya prefab" dengan `teknisi`.
- Verifikasi refaktor `PembangunAset`: prajurit dibangun ulang lewat jalur baru; prefab `Prajurit.prefab`, FBX meta, dan material identik byte demi byte; controller prajurit dan prefab ringan hanya beda ID acak/nama rakitan di YAML (sudah dikembalikan). Uji prajurit pada hasil bangun ulang itu: EditMode 5 lulus, PlayMode (`Prajurit.PlayMode` + `UjiTampilan`) 58 lulus. `UjiTahap1.DuaPuluhUnitBerjalanMenghindariRintangan` lulus pada PlayMode penuh.

## Kinerja (Editor batch, RTX 3060, DirectX 12, 1600x900; bukan build Player)

Penghuni daerah medan Jatim **tidak memuat warga**, jadi `UjiBebanMedan` yang ada tidak berubah oleh model ini (jumlah renderer identik 570 dan 3326; peta penuh 37 daerah LOD nyala 122 FPS sebelum dan 130 sesudah, selisih derau; berkas `warga-benchmark-sebelum.txt` dan `warga-benchmark-sesudah.txt`). Untuk benar-benar mengukur warga ditambahkan `UjiBebanWarga` (`Explicit`): N warga pemain berjalan acak di sekitar satu daerah, di atas 4 daerah atau 37 daerah serentak, LOD jarak nyala. FPS = 1000 / (bingkai permainan + render+GPU), 60 sampel. Berkas mentah: `warga-beban-sebelum.txt` (prosedural), `warga-beban-sesudah.txt` (penuh), `warga-beban-ringan.txt` (ringan).

| Kasus | Kamera | Prosedural (sebelum) | **Prefab penuh (sesudah)** | Prefab ringan |
|---|---|---:|---:|---:|
| 4 daerah, 100 warga | dekat 40 m | 86 | **66** | 87 |
| | sedang 260 m | 140 | **108** | 131 |
| | peta penuh | 140 | **109** | 130 |
| 4 daerah, 400 warga | dekat 40 m | 49 | **33** | 53 |
| | peta penuh | 62 | **45** | 64 |
| 37 daerah, 100 warga | dekat 40 m | 71 | **58** | 64 |
| | sedang 260 m | 92 | **72** | 78 |
| | peta penuh | 83 | **70** | 76 |
| 37 daerah, 400 warga | dekat 40 m | 33 | **26** | 38 |
| | peta penuh | 31 | **30** | 38 |

Kesimpulan jujur:
- Model penuh **lebih berat daripada warga prosedural lama**: +3 sampai +4 ms per bingkai pada 100 warga (GPU skinning 3 renderer, 13,6 ribu segitiga, bayangan). Ini wajar: model lama hanya kotak-kotak.
- Batas penduduk pemain 100 (`Pop`), jadi 100 warga adalah kasus nyata terburuk; 400 hanya uji tekan. Pada 100 warga **37 daerah serentak di peta penuh masih 70 FPS (di atas 60)**. Satu kasus turun di bawah 60: **37 daerah + 100 warga dari kamera dekat 40 m = 58 FPS** (sebelumnya 71). Kasus 37 daerah serentak tidak terjadi di permainan (aktif maksimum 4 daerah), dan Editor batch lebih lambat daripada build (di prajurit sekitar 20-25%), tetapi tetap tercatat.
- **Model ringan menyamai biaya model prosedural lama** (87/131/130 FPS vs 86/140/140 di 4 daerah; 64/78/76 vs 71/92/83 di 37 daerah) dan mengungguli prosedural pada 400 warga. Usul: bila kinerja diutamakan, pakai `WargaRingan` sebagai model utama atau, lebih baik, bangun LODGroup (penuh dekat, ringan sedang); **game belum punya mekanisme LOD model** (`TingkatRincian` hanya mematikan renderer unit AI jauh), jadi saya **tidak membuat sistem LOD baru**.
- Prajurit memakai kasus yang sama (model penuh 13,9 ribu segitiga) dan sudah dinilai wajar di `prajurit.md`.

## Tangkapan layar (uji `[Explicit]` `TangkapanWarga`, 1600x900, tanpa menjalankan .exe)

`docs/grafis/warga-model-1-awal-lamongan.png`, `-2-dekat-warga-awal`, `-3-dua-tim-dekat`, `-4-tempur-a`, `-4-tempur-b`, `-5-warga-rebah`, `-5-warga-rebah-b`. Penilaian jujur setelah melihat gambarnya:
- **Proporsi dan tapak:** badan, kepala, dan lengan wajar dan sama tinggi dengan prajurit; kaki menapak (bayangan menempel), tidak melayang atau tenggelam, tidak terpotong di bingkai. Dari atas kamera game, bentuk helm, rompi, dan ransel terbaca jelas.
- **Warna tim:** dari kamera dekat (jarak 11-16) terbaca baik (garis helm dan pelat ransel merah vs biru, lihat `-3-` dan `-4-`). **Dari jarak game awal (40 m, `-1-`) warga hanya setinggi ±40 piksel dan warna tim tinggal bintik kecil di helm**; model prosedural lama mewarnai seluruh baju sehingga tim lebih mudah terbaca dari jauh. Ini kelemahan nyata (sama dengan prajurit); usul: pita warna tim di bahu atau topi yang lebih besar di Blender.
- **Pertempuran:** warga memakai klip Serang; kilat luka (siluet putih) bekerja pada model berangka; `-5-` memperlihatkan warga yang gugur rebah di tanah (bukan tenggelam) lalu tenggelam bertahap seperti sebelumnya.
- **Cacat yang sudah diketahui ikut terbawa** (lihat `warga.md`): sudut ±45 derajat tampak "tubuh kedua", sarung tangan dan kantong menyatu dengan badan, Serang masih memutar badan. Penampilan "pekerja sipil bertopi helm putih" mengikuti lembar acuan pemilik; **pemilik yang menilai akhir**.
- Warna tim pemain pada tangkapan adalah merah dan musuh biru (warna tim game); peta mini menyorot Lamongan biru: itu pewarnaan UI yang sudah ada, tidak diubah.

## Yang belum atau perlu diketahui

- **Klip kumpul/bangun belum ada**: FBX Warga hanya punya Diam, Jalan, Serang, Mati dan game tidak punya hook animasi tugas untuk model Blender. Warga yang menebang, memetik, atau membangun saat diam memakai pose Diam (bunyi dan serpih tetap berjalan). Model prosedural punya ayunan kapak dan karung muatan; keduanya hilang pada model Blender (karung tidak tampil saat membawa muatan). Perlu klip `Kerja` di `warga.py` dan state di controller bila diinginkan.
- Hitbox tidak ada di game, tetapi **ukuran pemilih/penanda unit** (cincin pilihan, panel) tidak diperiksa ulang selain tangkapan layar.
- Pembangunan ulang memakai Editor batch; jangan menjalankan `unity test` dan `unity run` bersamaan pada proyek yang sama.
- Prefab penuh dipakai sebagai model utama sesuai tugas; **keputusan untuk pemilik/koordinator**: pakai ringan atau LOD bila FPS dekat pada banyak warga dirasa kurang.
- Varian laki-laki dan perempuan (pertanyaan terbuka di `DESKRIPSI-KARAKTER.md`) belum.
