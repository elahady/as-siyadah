# Metode membuat model karakter

Metode baku untuk semua karakter As-Siyadah (prajurit, warga, penembak, pahlawan, dan seterusnya). Pertama kali dipakai dan terbukti pada **prajurit** (24 Desember 2026). Contoh lengkapnya: `seni/blender/prajurit.py`, `seni/blender/siapkan_acuan.py`, `aset/model/prajurit.glb`.

**Prinsip utama (dari pemilik): jangan menafsirkan, pakai gambar acuan.** Dua percobaan awal yang saya (agent) tafsirkan sendiri dari deskripsi ditolak pemilik ("belum sesuai contoh"). Yang diterima: bentuk dan tekstur diambil langsung dari lembar acuan pemilik. Jadi setiap karakter **dimulai dari lembar acuan**, bukan dari imajinasi.

## Ringkasan alur

```
lembar acuan 3 tampak (JPG)  ->  siapkan_acuan.py  ->  seni/blender/acuan/ (potongan, siluet, skala)
                                                  ->  prajurit.py di Blender (tanpa jendela)
                                                        1. bentuk: irisan siluet pada voxel 1 cm (visual hull)
                                                        2. tekstur: proyeksi foto 3 tampak, di-bake ke atlas
                                                        3. rangka + animasi
                                                        4. potongan warna tim
                                                  ->  aset/model/<jenis>.glb  ->  model_glb.gd (BERKAS)  ->  game
```

## 1. Lembar acuan (masukan dari pemilik)

Satu gambar berisi **tampak depan, samping, dan belakang** karakter berdiri. Syarat supaya metode bekerja:

- **Latar putih atau abu-abu sangat terang dan polos.** Siluet diambil dengan memisahkan latar; garis lantai tipis boleh (dibuang otomatis), objek latar lain tidak.
- **Skala sama** di ketiga tampak (tinggi karakter hampir sama, kaki sejajar), pandangan **ortografis** (tanpa perspektif kuat), tegak lurus.
- **Pose A** (lengan agak terbuka, ada celah antara lengan dan badan), kaki agak terbuka. Lengan menempel badan merusak pemisahan lengan.
- **Tampak samping menghadap kanan gambar**, dan memperlihatkan **sisi kanan** karakter (holster, lencana sisi kanan, dan sebagainya).
- Tampak depan: sisi kanan karakter ada di **kiri gambar**. Tampak belakang: sisi kanan di kanan gambar.
- Judul tampak ("FRONT VIEW" dan sebagainya) di bagian atas boleh ada; skrip memotong baris di atasnya.
- Resolusi: sekitar 2500 piksel lebar atau lebih. Lembar prajurit 2576x1449, karakter setinggi ±1170 piksel (≈647 piksel per meter).
- Perlengkapan yang menjorok (antena, tali, senjata di tangan) sebaiknya tidak ikut, atau tipis; bagian setipis 1–2 cm hilang saat voxel dan penghalusan.
- Untuk karakter bersenjata: gambar karakter **tanpa senjata di tangan**; senjata dibuat terpisah (belum ada metodenya, lihat "Belum").
- Lembar acuan disimpan di `docs/grafis/referensi-<jenis>.jpg` (lembar prajurit: `referensi-prajurit-modern.jpg`).

## 2. Menyiapkan data acuan

```
python seni/blender/siapkan_acuan.py
```
Butuh Python dengan Pillow dan numpy. Menghasilkan di `seni/blender/acuan/`: `depan.png`, `samping.png`, `belakang.png` (latar diisi warna tepi supaya tidak bocor saat diproyeksikan), `siluet.npz` (topeng biner), `metrik.json` (skala piksel per meter, tengah, baris telapak tiap tampak). Tinggi karakter dianggap 1,80 m.

**Yang harus disesuaikan untuk lembar baru** (sekarang masih tertanam untuk lembar prajurit):
- `SRC` (berkas gambar) dan folder keluaran.
- `VIEWS`: rentang kolom piksel tiap tampak (`depan`, `samping`, `belakang`).
- `mk[:205, :] = False`: baris judul yang dibuang.
- Ambang latar (`lum > 205`, `sat < 18`) bila latarnya lain.
Cek hasil dengan melihat `acuan/depan.png` dan topeng siluetnya; siluet harus bersih dan satu bagian.

**Lembar dengan latar gradien (Warga, Teknisi, 25 Desember 2026):** ambang tunggal gagal (helm putih hilang; "kebiruan" bocor di tengah lembar yang lebih putih). Dua cara yang terbukti: (a) **model latar halus**, polinomial derajat 6 per kanal dicocokkan pada piksel latar di celah antar tampak (pencilan dibuang berulang), karakter = selisih > 11 (> 5,5 di baris helm): `siapkan_acuan_warga.py`; (b) **tepi kuat + banjir latar** dari sudut, buka-tutup 9 piksel: `siapkan_acuan_teknisi.py`. Lalu ambil hanya komponen yang memuat **biji di badan** (membuang garis pemandu, kisi lantai, label), dan di baris lantai buang sorot terang (hanya piksel gelap/sepatu). **Selalu simpan gambar diagnostik** (tepi siluet merah di atas lembar) dan lihat sebelum lanjut. Ukur titik sendi dengan **kisi meter** yang digambar di atas potongan acuan, bukan menebak. Satu skrip per karakter (`siapkan_acuan_<jenis>.py`, `acuan/<jenis>/`, `<jenis>.py`) sudah dipakai supaya karakter bisa dikerjakan paralel tanpa bentrok.

## 3. Membangun model di Blender

Blender portabel 4.5 LTS (tanpa UAC): `C:\Users\pc2\tools\blender\blender.exe` di PC kantor, `C:\Users\roziq\tools\blender\blender.exe` di PC rumah (unduh zip dari download.blender.org, cocokkan checksum, ekstrak). Di PC lain pasang dengan cara sama. Python dengan Pillow dan numpy untuk `siapkan_acuan*.py`: `py -3.11` (Python bawaan Blender tidak punya Pillow; tanpa scipy/cv2).

```
blender -b --factory-startup -P seni/blender/prajurit.py -- --glb aset/model/prajurit.glb --render <folder PNG>
```
`--render` membuat 5 gambar pratinjau; **selalu lihat hasilnya** sebelum lanjut. Skrip berjalan ±12 detik.

Isi skrip (urutan yang sama untuk karakter baru):

1. **Bentuk (visual hull).** Siluet depan ∩ belakang ∩ samping pada grid voxel 1 cm. **Lengan ditangani terpisah**: tanpa itu lengan menjadi papan setebal badan. Lengan dibatasi bentuk bulat di sekitar sumbunya (polyline bahu-siku-pergelangan-tangan dari titik sendi yang diukur dari gambar depan; konstanta `LENGAN`, `LENGAN_R`, `LENGAN_Y`). Permukaan diambil dari voxel, dihaluskan (Laplacian 28 putaran, volume dipertahankan), lalu disederhanakan (Decimate ke ±6800 segiempat, ±13,6 ribu segitiga).
2. **Tekstur.** Material sementara memproyeksikan `depan`, `belakang`, `samping` menurut arah normal (bobot `|normal|^8`), lalu di-bake (Cycles, CPU, atlas 2048) ke UV hasil `smart_project`. Material akhir `Seragam` hanya Principled + gambar atlas, supaya bisa diekspor glTF.
3. **Rangka 16 tulang** pada titik sendi yang diukur dari gambar (konstanta `LENGAN`, `KAKI`, dan posisi tulang tulang belakang). Bobot kulit: otomatis Blender (`ARMATURE_AUTO`); **bila gagal (sering pada bentuk halus) skrip otomatis memakai bobot cadangan berbasis jarak ke tulang**, dengan pengaruh tulang lengan dibatasi ke luar sisi badan.
4. **Warna tim.** Potongan kecil bermaterial **`WARNA_TIM`** di tempat yang **terlihat dari kamera atas**: puncak helm, tutup ransel, emblem dada. Posisinya dihitung dari bentuk voxel (`tinggi_di`, `depan_di`, `belakang_di`). Untuk karakter lain, pilih bagian atas yang besar dan datar.
5. **Animasi** lewat keyframe tulang (rotasi dalam sumbu dunia, dikonversi ke sumbu tulang).
6. **Ekspor** `.glb` (`export_animation_mode="NLA_TRACKS"`, `export_yup=True`).

Skrip mencetak `UKUR zmin=... zmax=...`: **zmin harus ≈ 0** (telapak menapak tanah) dan zmax ≈ tinggi karakter. Juga `BOBOT ... kosong:` (harus kosong, kecuali `Akar`).

## 4. Konvensi yang HARUS diikuti (kontrak dengan game)

- **Menghadap +Y di Blender** (jadi -Z di Godot). Kaki di z=0. Kanan karakter = +X, akhiran tulang `_K` (kanan) dan `_N` (kiri).
- **Nama animasi**: `Diam-loop`, `Jalan-loop`, `Serang`, `Mati`. Godot memotong akhiran `-loop` dan mengatur berulang, jadi di game namanya `Diam`, `Jalan`, `Serang`, `Mati`. `Serang` dan `Mati` sekali main.
- **Material `WARNA_TIM`** diganti warna tim oleh `skrip/modul/model_glb.gd` lewat *surface override*. Jangan memberi tekstur pada material itu.
- **Satu berkas** `aset/model/<jenis>.glb`; daftarkan jenisnya di `BERKAS` pada `skrip/modul/model_glb.gd`. Jenis tanpa entri di `BERKAS` tetap memakai model buatan kode. (Berlaku untuk prototipe Godot.)
- **Untuk Unity** (keputusan 24 Desember 2026, lihat `docs/PINDAH-UNITY.md`): tambahkan opsi `--fbx <jalur>` pada perintah Blender; keluarannya FBX dengan semua aksi sebagai klip dan tekstur tertanam. Metode pembentukan model, kontrak nama animasi, dan material `WARNA_TIM` tetap sama. Arah hadap, skala, dan impor klip di Unity diperiksa di M1.
- **Tinggi** ±1,8 m untuk manusia biasa. Pahlawan lebih besar: ubah skala di Blender, bukan di game.
- Tinggi hitbox, laju, dan angka lain **tidak diubah** oleh model (murni visual).
- Folder `docs/` dan `seni/` punya `.gdignore` supaya Godot tidak mengimpor gambar di dalamnya.

## 5. Memasang ke game dan menguji

```
godot --headless --path . --import          # impor .glb
godot --headless --path . --fixed-fps 60 --script res://uji/uji_<nama>.gd   # semua uji harus tetap lulus (tujuh uji)
```
Lalu **lihat di game sungguhan** (bukan hanya Blender): buat skrip SceneTree sementara di luar repo yang memasang model di `utama.tscn`, memutar tiap animasi, dan menyimpan tangkapan layar. Yang diperiksa: arah hadap, warna tim, kaki menapak, deformasi tiap animasi, tampilan di kamera game (jarak 30, dari atas), pertempuran dua tim. Contoh ada di riwayat sesi 24 Desember 2026 (skrip `uji_glb.gd`, `uji_anim.gd`, `uji_tempur_glb.gd`).

## 6. Jebakan yang sudah ditemui

- **Skin lewat `bmesh`:** `bm.verts.layers.skin.verify()` harus dipanggil **sebelum** membuat titik, kalau tidak referensi titik hilang. (Metode lama prajurit, kini tidak dipakai.)
- **Radius Skin** mengacu ke penampang tegak lurus tulang; tinggi kaki harus diukur (`UKUR`), jangan ditebak.
- **Bobot otomatis gagal diam-diam** pada bentuk halus: semua grup kosong, model tidak bergerak. Selalu cek `BOBOT ... kosong`.
- **Lengan terangkat tinggi melarkan kulit di ketiak** (bentuk hasil siluet tidak punya rongga ketiak). Animasi bidik tinggi belum bisa; `Serang` sementara memutar dan menyentakkan badan saja.
- **Permukaan menghadap atas** (puncak helm, bahu, atas ransel) bertekstur memanjang, karena acuan tidak punya tampak atas. Warna tim sengaja ditaruh di situ sebagai potongan terpisah.
- **Sudut 45°:** foto depan dan foto samping tampak berdampingan dengan sambungan (seperti "wajah kedua" di sisi kepala), karena kepala dan badan hasil irisan siluet agak kotak.
- **Bintik terang di tepi** (latar putih bocor): naikkan erosi siluet di `siapkan_acuan.py` (sekarang `MinFilter(11)`).
- **Benda kecil yang menempel di ujung tangan** (misalnya buku jari) melayang bila tak mengikuti bentuk; lebih baik dibuang.
- **Berkas besar:** atlas 2048 membuat `.glb` ±4 MB per jenis. Boleh turun ke 1024 bila jumlah jenis bertambah banyak.
- **`ImageDraw.floodfill` diam-diam tidak menulis** pada gambar hasil `Image.fromarray(...)` (buffer numpy; Pillow 13): panggil `.copy()` dulu, atau isi sendiri per baris. Akibatnya siluet jadi seluruh gambar tanpa galat.
- **Pengisian lubang siluet** dilakukan per tampak dengan tepi kosong (`np.pad`): kisi lantai menyambung ketiga tampak dan menutup latar jadi "lubang".
- **Blender 4.5: `--render` dengan jalur relatif tidak menulis PNG** (tanpa galat); pakai jalur absolut.
- **Menguji klip di FBX hasil impor Blender 4.5** butuh `animation_data.action_slot = aksi.slots[0]` dan nama klip berawalan `Rangka|Rangka|`; tanpa slot, semua bingkai tampak sama.
- **Sudut 45° "tubuh kedua"** adalah bawaan metode (foto samping menempel di sisi badan yang datar); `--tajam 24` di `warga.py` (bawaan 8) menyempitkan zona campur tetapi tidak menghilangkannya.
- **Klip `Mati` bawaan menenggelamkan badan (ditemukan serentak oleh 6 karakter, 25 Desember 2026; `prajurit.py` masih memakai klip lama).** Dua penyebab, keduanya harus diperbaiki: (1) roboh ke depan = putar -90 derajat pada kaki sehingga dada (+Y) jadi bawah; `turun` akhir -0,2 membenamkan badan, perlu ±+0,16 (kira-kira tebal dada); (2) lengan diayun maju +30/+40 derajat, pada badan telungkup itu berarti ke bawah dan tangan menembus lantai (599 titik di bawah -0,1 m pada Warga). Perbaikan di semua `<jenis>.py` baru: `MATI_TURUN = 0.16` dan ayunan lengan -30/-40. **Ukur, jangan hanya lihat**: titik terendah mesh pada bingkai 26 sesudah impor FBX harus ≈ 0 (sebelum: -0,3 sampai -0,7).
- **Potongan warna tim di penutup kepala bulat:** kotak datar melayang atau terkubur (penghalusan menggelembungkan puncak ±1 cm di atas voxel). Tiga pemecahan muncul terpisah: jaring yang dijatuhkan ke permukaan akhir dengan `BVHTree.ray_cast` lalu Solidify (`penombak.py`), jaring profil + Shrinkwrap `NEAREST_SURFACEPOINT` (`medis.py`), elipsoid pipih dari vertex mesh (`laskar.py`). Dasar bersama: **tinggi diambil dari mesh yang sudah dihaluskan, bukan dari voxel**; bobot potongan disalin dari titik badan terdekat (KDTree), bukan satu tulang (kalau tidak melayang saat animasi). Jendela pencarian harus di luar kepala/kerudung/sanggul. Bila tak ada bidang atas datar (rambut, ikat kepala pita), dua pelat miring di puncak bahu dipakai (Gajah Mada, Ranggalawe, Kebo Kicak, Nyai Ageng Pinatih).
- **Bobot otomatis Blender gagal pada badan tebal atau berzirah** (Gajah Mada, Penembak Jitu, Angling Dharma, Ranggalawe): skrip beralih ke bobot cadangan (benar). Dua catatan: grup `Akar` memang kosong, jadi `kosong=['Akar']` jangan dianggap kegagalan (di `kebo_kicak.py` pemeriksaan sudah mengabaikan `Akar`); pada badan lebar `Panggul` bisa tetap kosong, naikkan jari-jari `PENGARUH` (Ranggalawe: Panggul/Perut 0,32, Dada 0,34, Kepala 0,18).
- **Kain panjang, rok, jubah menjembatani kaki:** visual hull tidak bisa memisahkannya (Gajah Mada, Ranggalawe, Nyai Ageng Pinatih, Angling Dharma). Bobot cadangan mencegah robek, tetapi Jalan memelarkan kain jadi bentuk "V". Ayunan paha dikecilkan (Nyai: 34 ke 24 derajat; pada 34 badan melayang 9,5 cm). Rok sungguhan butuh mesh dan tulang terpisah: keputusan pemilik.
- **Benda tipis menjorok (pedang di punggung, keris, sarung, tombak)** menjadi tonjolan, sirip, atau batang melar (Joko Tingkir, Pendekar, Gajah Mada, Ranggalawe). Tidak ditambal; rencana: dibuat terpisah di tahap senjata. Bila sarung/tas menjorok di tampak samping, potong siluet samping pada kedalaman badan (Ranggalawe, Kebo Kicak) dan **hitung `pusat` dari baris tungkai bawah**, bukan baris yang memuat benda asimetris (menggeser pusat 6,5 sampai 10 cm).
- **Kaki dan lantai:** pembukaan morfologis 45 px (Warga) memotong ujung sepatu pada banyak lembar. Pakai 15–21 px bersama filter luminans di baris lantai (gelap = sepatu; sepatu terang di atas bayangan: pisahkan dengan kehangatan R-B > 7 sampai 14).
- **Mengukur titik sendi:** gambar kisi meter di atas **lembar asli**, bukan di atas `depan.png`/`samping.png` (latar yang diisi memanjang membuat lengan dan kaki tampak jauh lebih lebar); bisa juga membaca lebar siluet per ketinggian dari `siluet.npz`.
- **Karakter bertubuh besar** (Kebo Kicak): perlebar kotak voxel (x ±0,70), perlebar zona lengan (0,14) dan batasi kedalaman bahu/tanduk dari tampak samping; irisan siluet murni membuat bahu setebal kepala.
- **Impor Godot membuat berkas `.import`** untuk gambar; jangan sampai ikut di folder dokumentasi (`.gdignore` sudah ada).
- Di PowerShell/Bash kendala pengutipan: tulis skrip panjang ke berkas dengan alat tulis, jangan lewat *heredoc* bertingkat; path Windows di string Python biasa memicu `\U`, pakai string mentah (`r"..."`).

## 7. Daftar periksa per karakter baru

- [ ] Lembar acuan tiga tampak memenuhi syarat bagian 1 (latar polos, pose A, kanan karakter benar, tanpa senjata di tangan).
- [ ] `siapkan_acuan.py` sudah disesuaikan; siluet bersih.
- [ ] Skrip karakter disalin dari `prajurit.py`: titik sendi (`LENGAN`, `KAKI`, tulang belakang), potongan warna tim, dan nama berkas disesuaikan.
- [ ] `UKUR zmin ≈ 0`, `BOBOT` tidak kosong, jumlah segitiga ±10–15 ribu.
- [ ] Pratinjau 5 sudut dilihat; dibandingkan dengan lembar acuan.
- [ ] Empat animasi diperiksa di Godot (tidak ada kulit melar yang mencolok).
- [ ] Warna tim terlihat dari kamera game; kaki menapak; menghadap -Z.
- [ ] Terdaftar di `BERKAS` (`model_glb.gd`); tujuh uji lulus; uji pertempuran dua tim.
- [ ] Pratinjau disalin ke `docs/grafis/`; `docs/RENCANA-GRAFIS.md` dan `docs/STATUS.md` diperbarui; commit dan push.

## 7b. Karakter yang sudah dibuat dengan metode ini

| Karakter | Lembar | Skrip | Keluaran | Catatan |
|---|---|---|---|---|
| Prajurit | `referensi-prajurit-modern.jpg` | `prajurit.py` | GLB + FBX (penuh dan ringan), prefab Unity | di game |
| Warga | `referensi-warga.png` | `warga.py` | FBX penuh (13,6 ribu segitiga) dan ringan (4,8 ribu) | [status-unity/warga.md](status-unity/warga.md); belum ada prefab |
| Teknisi | `referensi-teknisi.png` | `teknisi.py` | FBX penuh dan ringan | [status-unity/teknisi.md](status-unity/teknisi.md); belum ada prefab |
| Laskar | `docs/referensi-karakter/referensi-laskar.jpeg` | `laskar.py` | FBX penuh dan ringan | [laskar.md](status-unity/laskar.md) |
| Penombak | `referensi-penombak.jpeg` | `penombak.py` | idem | [penombak.md](status-unity/penombak.md) |
| Pendekar | `referensi-pendekar.jpeg` | `pendekar.py` | idem | [pendekar.md](status-unity/pendekar.md) |
| Penembak Jitu | `referensi-penembak-jitu.jpeg` | `penembak_jitu.py` | idem | [penembak-jitu.md](status-unity/penembak-jitu.md); warna tim di puncak topi tidak bersih dari depan |
| Medis | `referensi-medis.jpeg` | `medis.py` | idem | [medis.md](status-unity/medis.md) |
| Gajah Mada | `referensi-gajah-mada.jpeg` | `gajah_mada.py` | idem | [gajah-mada.md](status-unity/gajah-mada.md); rok menyatukan kaki, keris jadi tonjolan |
| Joko Tingkir | `referensi-joko-tingkir.jpeg` | `joko_tingkir.py` | idem | [joko-tingkir.md](status-unity/joko-tingkir.md); pedang punggung melar |
| Ranggalawe | `referensi-ranggalawe.jpeg` | `ranggalawe.py` | idem | [ranggalawe.md](status-unity/ranggalawe.md); rok baja menyatukan kaki, sirip sarung |
| Nyai Ageng Pinatih | `referensi-nyai-ageng-pinatih.jpeg` | `nyai_ageng_pinatih.py` | idem | [nyai-ageng-pinatih.md](status-unity/nyai-ageng-pinatih.md); kain panjang, ayunan paha 24 derajat |
| Angling Dharma | `referensi-angling-dharma.jpeg` | `angling_dharma.py` | idem | [angling-dharma.md](status-unity/angling-dharma.md); jubah menyatu dengan badan |
| Roziq | `referensi-roziq.jpeg` | `roziq.py` | FBX penuh dan ringan | [roziq.md](status-unity/roziq.md), [roziq-unity.md](status-unity/roziq-unity.md); perbaikan campuran tekstur (EPS), tas ikut Panggul; terpasang di game (prefab) |
| Kebo Kicak | `referensi-kebo-kicak.jpeg` | `kebo_kicak.py` | idem | [kebo-kicak.md](status-unity/kebo-kicak.md); bahu dan tanduk dibatasi kedalamannya |

Sebelas karakter terakhir dibuat 25 Desember 2026 oleh agen paralel (satu per karakter, berkas terpisah, tanpa git; induk yang meng-commit). Ada **banyak salinan skrip** (`<jenis>.py` dan `siapkan_acuan_<jenis>.py`); penyatuan ke satu skrip umum dengan berkas konfigurasi per karakter (bagian 8) makin mendesak. Kendaraan (Jip, Tank, Meriam) belum dikerjakan.

## 8. Belum ada / rencana perbaikan metode

- **Senjata** (di tangan atau terpisah) dan animasi membidik.
- **Rongga ketiak** dan bentuk lebih bulat: kepala dan badan dibulatkan sebelum bake, atau kepala dibuat terpisah.
- **Tekstur permukaan atas** yang wajar (isi dengan warna pakaian, bukan ditarik dari foto).
- **Satu skrip umum**: saat karakter kedua dikerjakan, pisahkan bagian bersama (voxel, bake, bobot cadangan, animasi dasar) dari bagian khusus per karakter (titik sendi, potongan warna tim) ke dalam modul bersama atau berkas konfigurasi per karakter, dan beri `acuan/<jenis>/` per karakter (sekarang hanya satu folder `acuan/`).
- **Bangunan, landmark, alam:** tidak bergerak, jadi tidak perlu rangka; metode sama sampai tekstur bisa dipakai dengan acuan per sudut, tetapi belum dicoba.
- **Pencahayaan dan efek layar** Godot (SSAO, bloom, kabut): terpisah dari model.
