# Status Unity: model Roziq terpasang di game (cabang `unity-model-roziq`, 25 Desember 2026, PC rumah)

Pahlawan pemain `roziq` kini memakai model Blender (`Assets/Models/Roziq/roziq.fbx`, lembar acuan pemilik) lewat prefab, bukan model prosedural. Jenis lain tidak disentuh (Gajah Mada, Teknisi, dan seterusnya belum). Pola sama dengan Warga ([warga-unity.md](warga-unity.md)).

## Yang dibuat

| Berkas | Isi |
|---|---|
| `Assets/Animation/Editor/PembangunAset.cs` | Ditambah `Jalur` Roziq (penuh dan ringan), `BangunRoziq()`, `BangunRoziqRingan()`, titik masuk batch `BangunRoziqBatch()`, dan bidang `Jalur.Skala` (skala akar prefab; Roziq = `ModelUnit.SkalaJenis("roziq")` = 1,22). Jalur prajurit dan warga tidak berubah. |
| `Assets/Resources/Unit/Roziq.prefab` | Prefab final model **penuh** (13,7 ribu segitiga; Animator, `PengendaliAnimasi`, `WarnaTim`, skala akar 1,22). Dimuat `ModelPrefab` (`Resources.Load("Unit/roziq")`, cadangan `Unit/Roziq`). |
| `Assets/Prefabs/Roziq/RoziqRingan.prefab` | Model **ringan** (4,9 ribu segitiga, 1 renderer), belum dipakai game. |
| `Assets/Animation/RoziqAnim.controller`, `RoziqRinganAnim.controller` | Parameter `Laju`, `Serang`, `Mati`, `KecepatanJalan`, `KecepatanSerang`; state Diam (awal), Jalan, Serang, Mati; transisi sama dengan prajurit/warga. |
| `Assets/Materials/Roziq/Seragam.mat`, `Seragam_Ringan.mat`, `WARNA_TIM.mat` | URP Lit, GPU instancing, milik Roziq sendiri. Atlas diekstrak ke `Assets/Models/Roziq/Tekstur*/`. |
| `Scripts/Tampilan/ModelPrefab.cs` | Tambahan: `TinggiManusia` (1,8), `JarakNamaDiAtasKepala` (0,4), `TinggiNamaProsedural` (2,6, nilai lama), `TinggiPapanNama(jenis)`. |
| `Scripts/Peradaban/ModulPeradaban.cs` | Satu baris: papan nama "Roziq" memakai `ModelPrefab.TinggiPapanNama("roziq")` (model Blender: 1,8 x 1,22 + 0,4 = 2,596 m; tanpa prefab tetap 2,6 m). |

`WarnaTim` mewarnai satu slot `WARNA_TIM`: puncak peci (permukaan mesh yang diiris). `.meta` FBX Roziq berubah dari bawaan (remap material, klip, rangka Generic, Optimize Game Objects) dan sengaja di-commit, sama seperti Warga/Prajurit.

## Ukuran, nama, senjata

- **Ukuran:** model Blender 1,8 m; prefab diskalakan 1,22 (data `ModelUnit.Skala`) sehingga tingginya 2,2 m (terukur 2,207 m), sama dengan model prosedural lama (puncak peci ±1,74 x 1,22 = 2,12 m; pahlawan memang lebih besar daripada unit biasa). Kaki di y = 0 (±0,04), menghadap +Z. Metode baku menyebut "ubah skala di Blender, bukan di game": tidak dilakukan karena FBX tidak boleh diubah di tugas ini; skala ada di prefab (satu angka di `ModelUnit.Skala`). **Keputusan untuk pemilik:** apakah pahlawan 2,2 m memang diinginkan (lembar acuan menggambarnya 1,8 m, "dibedakan lewat pakaian, bukan ukuran").
- **Hitbox/pilihan:** game tidak memakai collider tampilan; pilihan memakai titik layar `posisi + 0,8 m` dan radius logika, tidak berubah. HP 500, laju 6,5, jangkauan 1,6, `NavMeshAgent` tidak berubah (diuji). Roziq dipilih dengan klik (diuji).
- **Nama di atas kepala:** papan nama tetap muncul, kini setinggi kepala model baru + 0,4 m (diuji: di atas puncak peci 0,25 sampai 0,8 m, mengikuti saat berjalan, hilang saat gugur, muncul lagi saat kembali).
- **Senjata/atribut:** model prosedural lama memakai **keris emas**, jubah emas di punggung, selempang merah, dan peci. Prefab menggantikan seluruh model prosedural, jadi **tidak ada yang tergambar dua kali** (diuji: nol `MeshRenderer` prosedural di bawah `Wujud`). Lembar acuan Roziq sengaja **tanpa senjata di tangan** (`DESKRIPSI-KARAKTER.md` bagian 12), jadi **keris emas hilang dari tampilan** dan tidak diganti; peci hitam-biru, jaket zaitun, tas selempang, sabuk berkunci pas dan tang ikut modelnya. Senjata pahlawan menunggu metode senjata (belum ada). Hanya tampilan: serangannya (jangkauan 1,6, bunyi "pukul") tidak berubah.
- **Animasi dan bunyi:** `PengendaliAnimasi` dipakai apa adanya. Serang memicu klip Serang dan bunyi "pukul" (jangkauan <= 3, jalur `MulaiSerang` yang sama dengan model prosedural); tidak ada sistem animasi baru. Mati: bangkai berprefab (dibuat `Mayat`) memutar klip Mati, titik terendah mesh **-0,064 m** pada akhir klip (batas uji -0,12 sampai +0,08; klip Mati Roziq sudah memakai perbaikan `MATI_TURUN`), lalu tenggelam bertahap seperti sebelumnya.

## Cara membangun ulang prefab

```
unity run C:/w/<worktree>/unity/AsSiyadah --log-file C:/w/_hasil/roziq-bangun.log --no-tail -- -nographics -executeMethod AsSiyadah.Tampilan.PembangunAset.BangunRoziqBatch
```
(`unity run` sudah menambah `-batchmode -quit`. Proyek tidak boleh sedang dibuka Editor. Idempoten.) Pembangunan ulang controller menghasilkan ID acak berbeda di YAML (isi setara). Memakai model ringan sebagai model utama: ubah `JalurRoziq.Fbx` ke `roziq-ringan.fbx` atau salin `RoziqRingan.prefab` ke `Resources/Unit/Roziq.prefab`.

## Pose-T pada Diam: temuan

Pengamatan di tangkapan layar .exe Warga: lengan tampak terentang seperti pose-T. Diperiksa untuk Roziq (dan dibandingkan dengan Warga dan Prajurit) dengan uji PlayMode yang mem-bake mesh dan mengukur ujung tangan terhadap bahu (`RoziqAnimasiTests`):

| Model | Sudut lengan dari garis tegak (pose-T = 90) | Tinggi tangan / tinggi badan (T = 0,80) |
|---|---|---|
| Roziq, Diam (semua bingkai klip, 12 sampel; juga `AcakFase` dan pose bawaan rangka) | **22,2 sampai 22,5 derajat** | 0,468 sampai 0,473 |
| Warga, Diam | 23,2 sampai 23,5 | 0,47 |
| Prajurit, Diam | 26,9 sampai 27,4 | 0,49 |
| Roziq, Jalan (semua bingkai) / Serang | 22,1 sampai 22,7 / 22,3 sampai 30,2 | |

Kesimpulan:
- **Tidak ada pose-T di bingkai manapun.** Yang tampak adalah **pose A** dari lembar acuan: lengan membuka ±22 derajat dari badan, dan klip Diam hanya "bernapas" (lengan bergerak 0,3 derajat), jadi lengan tidak pernah merapat.
- Bukan salah pembangun: state awal Animator memang `Diam` (diuji), klip Diam berulang (bingkai terakhir dibuang agar sambungan loop mulus), pose bawaan rangka identik dengan Diam (selisih < 0,2 derajat, jadi bingkai pertama sebelum Animator sempat memperbarui pun tidak berpose-T), dan rangka Generic mengikuti data klip apa adanya (tanpa retargeting Humanoid yang bisa mengubah pose). Tidak ada perubahan pada pembangun bersama dan Warga tidak dibangun ulang.
- Kesan "pose-T" muncul dari pose A bawaan lembar acuan, jaket/rompi yang lebar, dan kamera game dari atas (52 derajat) yang memendekkan lengan secara vertikal sehingga tampak mendatar (lihat `docs/grafis/roziq-model-2b-sangat-dekat.png`: lengan Warga di kiri tampak mendatar padahal 23 derajat dari tegak). Pada Roziq lebih tidak mencolok karena jaket panjang menutupi lengan atas.
- **Penyebab di FBX/klip Blender, TIDAK diubah** (dilarang di tugas ini). Bila pemilik ingin lengan lebih rapat: di `roziq.py` (juga `warga.py`, `prajurit.py`) klip `Diam-loop` bisa menambahkan rotasi `LenganAtas_K/N` ke arah badan ±10 sampai 15 derajat (hati-hati: bentuk hull tidak punya rongga ketiak, kulit melar bila lengan merapat; metode senjata/pose lengan lebih rapat butuh bobot kulit baru).

## Hasil uji

- EditMode **penuh: 158 total, 156 lulus, 0 gagal, 2 dilewati**. Uji baru `AsSiyadah.Tests.Roziq.EditMode.RoziqAsetTests` (16 kasus): komponen prefab (Animator, avatar, `PengendaliAnimasi`, `WarnaTim`, tanpa collider), parameter dan klip controller, controller terhubung ke prefab yang benar, skala = `ModelUnit.SkalaJenis`, tinggi 1,8 x 1,22 dan kaki di nol dan jejak (penuh dan ringan), menghadap +Z (ujung sepatu), jumlah segitiga dan renderer, material URP Lit + atlas + `WARNA_TIM` tanpa tekstur di folder Roziq, `WarnaTim` hanya mewarnai slot tim dan berbeda per tim, pemuatan lewat `ModelPrefab` (nama "Wujud", skala, warna), tinggi papan nama (di atas kepala; cadangan prosedural 2,6), model prosedural tetap ada sebagai cadangan.
- PlayMode **penuh: 420 total, 405 lulus, 0 gagal, 15 dilewati** (semua `Explicit`: benchmark dan tangkapan layar). Uji baru `RoziqAnimasiTests` (Diam/Jalan menurut laju dan kecepatan klip dibatasi; Serang selesai lalu kembali; Mati sekali main, bertahan, tidak tenggelam; Jalan berbeda dari Diam; **bukan pose-T** pada pose bawaan, tiap bingkai Diam, `AcakFase`, Jalan, Serang, dan pembanding Warga/Prajurit) dan `RoziqIntegrasiTests` (di permainan sungguhan: prefab terpasang tanpa sisa prosedural, warna tim pemain dan lawan, aturan permainan tidak berubah, ukuran; klik memilih Roziq; papan nama setinggi kepala dan mengikuti; animasi Diam/Jalan/Serang + bunyi "pukul"/Mati dan bangkai tidak tenggelam; Roziq gugur lalu kembali setelah 60 detik tetap berprefab dan bernama). `UjiTampilan.UnitBaruIkutBermodelDanPahlawanLebihBesar` (skala > 1,2) dan `SemuaJenisUnitDanBangunanPunyaModel` tetap lulus tanpa diubah karena skala 1,22 ada di akar prefab; uji lama yang mengandaikan roziq prosedural tidak ada yang perlu dilonggarkan. `UjiTahap1.DuaPuluhUnitBerjalanMenghindariRintangan` lulus.

## Tangkapan layar (uji `[Explicit]` `TangkapanRoziq`, 1600x900, tanpa menjalankan .exe)

`docs/grafis/roziq-model-1-awal-lamongan.png` (kamera awal 40 m), `-2-dekat-diam` (12 m), `-2b-sangat-dekat` (7 m), `-3-dua-tim-dan-pembanding` (Roziq merah dan biru, warga dan prajurit), `-4-berjalan-a/b`, `-5-serang-a..d`, `-6-rebah`. Jalankan ulang: `unity test ... --mode PlayMode --filter TangkapanRoziq`. Penilaian jujur setelah melihat gambarnya:
- **Proporsi:** kepala, badan, dan tas selempang wajar; lebih tinggi daripada warga dan prajurit di sebelahnya (skala pahlawan). Tampak depan lebih jelas dari belakang: dari kamera game Roziq kebanyakan terlihat dari belakang/atas (jaket panjang, tas di pinggang). Wajah, kacamata, dan kumis hanya terbaca di `-2b-`.
- **Warna tim:** puncak peci merah (pemain) dan biru (lawan) terbaca jelas dari 7 sampai 16 m dan masih tampak sebagai bintik dari 40 m. Pita biru peci memang bagian tekstur (bukan tim). Pada 40 m (`-1-`) Roziq berpakaian gelap zaitun di atas rumput hijau sehingga kontrasnya rendah; hanya mudah dikenali lewat papan nama dan bayangan.
- **Nama:** "Roziq" melayang tepat di atas peci (±0,35 m), tidak menimpa kepala, ikut berjalan; pada 40 m terlalu kecil untuk dibaca (sama dengan sebelumnya).
- **Pose diam:** lengan membuka ±22 derajat (pose A); tidak berpose-T. Kaki menapak (bayangan menempel), tidak melayang atau tenggelam; `-6-` memperlihatkan Roziq rebah di tanah (bukan tenggelam).
- **Serang/berjalan:** Serang memutar badan dan menyentak sedikit tanpa senjata (klip Blender yang ada); kilat luka putih bekerja pada model berangka. Jalan wajar. Jaket melipat kaku saat Jalan (cacat yang sudah ada di `roziq.md`).
- Cacat bawaan model ikut terbawa (lihat `roziq.md`): sambungan tekstur di pipi dari sudut miring, tali tas dan gulungan kertas sedikit melar. **Pemilik yang menilai akhir.**

## Yang belum atau perlu diketahui

- Keris emas dan jubah emas model lama tidak ada lagi (lihat di atas); senjata pahlawan menunggu metode senjata.
- Tidak ada klip khusus pahlawan (aura, panggilan); game tidak punya hook untuknya.
- Kinerja: hanya satu Roziq per tim; biaya skinning 13,7 ribu segitiga setara satu warga (diukur di `warga-unity.md`), tidak diukur ulang.
- Ukuran 2,2 m belum dikonfirmasi pemilik (lihat "Ukuran").
- Gajah Mada dan jenis lain tetap prosedural.
