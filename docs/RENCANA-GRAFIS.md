# Rencana grafis (disusun 24 Desember 2026, dilanjutkan di PC rumah)

## Masalah

Pemilik menilai grafis tahap 9 jelek: karakter dan desain jauh dari AoE 4, bahkan dari AoE 2. Penilaiannya benar. Semua model sekarang dirakit dari bentuk dasar lewat kode (`rakit.gd`, `model_unit.gd`, `model_bangunan.gd`, `model_alam.gd`): unit berupa silinder dan bola, tanpa tekstur gambar, tanpa rangka dan animasi tulang. Itu batas cara kerjanya, bukan soal kurang detail.

## Permintaan pemilik

Kualitas grafis setara AoE 4. Instruksi: "pikirkan caranya, bekerjalah seperti seniman 3D". Jangan hanya menjelaskan batasannya.

## Catatan kejujuran (jangan dijanjikan berlebihan)

AoE 4 dibuat studio dengan banyak seniman, tekstur gambar tangan, dan *motion capture*. Satu orang atau satu agent tidak akan menyamainya persis. Yang bisa dikejar dengan alur seniman 3D sungguhan: stilisasi yang rapi dan enak dilihat, jauh di atas sekarang. Sampaikan targetnya apa adanya setiap kali menunjukkan hasil, dan tunjukkan tangkapan layar sebelum menyerahkan.

## Alur yang direncanakan (belum diuji, perlu dibuktikan lewat pilot)

Pakai Blender dengan skrip Python (`bpy`), tanpa antarmuka, lalu ekspor ke glTF untuk Godot:

1. **Pemodelan:** mulai dari siluet dan proporsi (kepala, badan, anggota gerak, perlengkapan), bukan silinder. Pakai *subdivision*, *bevel*, dan *mirror* agar bentuk halus.
2. **Material dan tekstur:** material PBR dengan tekstur prosedural (noise, kain, kayu, logam, kulit), *baking* ke gambar. Warna tim jelas terbaca dari jauh.
3. **Rangka dan animasi:** rig sederhana (humanoid) dan klip jalan, memukul, menembak, bekerja, mati. Dipakai ulang untuk banyak unit lewat *retarget*.
4. **Ekspor:** `.glb` ke `aset/model/`, diimpor Godot. Kode lama (`rakit.gd` dan model buatan kode) tetap jadi cadangan.
5. **Pencahayaan dan efek Godot (tanpa aset apa pun):** bayangan lembut, SSAO, kabut volumetrik, bloom, penyesuaian warna, air dan pantulan. Biasanya ini lompatan visual terbesar per usaha, dan belum banyak dipakai sekarang. **Kerjakan lebih dulu, sebelum model.**

## Urutan kerja

1. Pencahayaan dan efek (satu perubahan, tangkapan layar sebelum dan sesudah).
2. **Pilot:** satu karakter (warga atau prajurit, dengan rig dan animasi jalan) dan satu bangunan (balai kota). Tunjukkan tangkapan layar ke pemilik sebelum diperluas.
3. Bila pilot disetujui: perluas ke semua unit, bangunan, landmark, alam.
4. Bila kualitas pilot belum cukup: bahas aset berbayar (Sketchfab, Asset Store, TurboSquid) atau seniman sungguhan. Agent hanya bisa mengintegrasikannya, bukan membuatnya.

## Keputusan yang belum diambil pemilik

- Boleh atau tidak memakai aset CC0 dari luar (Kenney, Quaternius) sebagai pembanding atau bahan dasar. Prompt tahap 9 melarang aset luar; belum ada keputusan baru.
- Boleh atau tidak membeli aset berbayar.

## Hasil pilot prajurit (24 Desember 2026, malam, di PC kantor)

> Metode ini sudah dibakukan untuk semua karakter: lihat **[METODE-MODEL-KARAKTER.md](METODE-MODEL-KARAKTER.md)** (langkah, syarat lembar acuan, kontrak dengan game, jebakan, daftar periksa). Bagian di bawah adalah catatan hasil pilot.

Blender 4.5.18 LTS **portabel**: `C:\Users\pc2\tools\blender\blender.exe` (zip dari download.blender.org, checksum cocok, tanpa UAC). Di PC rumah pasang dengan cara yang sama.

**Acuan dari pemilik:** `docs/grafis/referensi-prajurit-modern.jpg` (lembar acuan tentara taktis: depan, samping, belakang). Pemilik menolak dua versi awal yang saya tafsirkan sendiri (silinder, lalu model kotak berkamuflase buatan kode) karena tidak benar-benar sesuai contoh, dan meminta "lebih detail, cari caranya". Caranya sekarang **memakai gambar acuan itu sendiri**:

1. `python seni/blender/siapkan_acuan.py`: memotong tiap tampak, mengukur skala (±647 piksel per meter, tinggi 1,80 m), membuat topeng siluet, dan mengisi latar dengan warna tepi supaya tidak bocor.
2. `blender -b --factory-startup -P seni/blender/prajurit.py -- --glb aset/model/prajurit.glb [--render <folder>]`:
   - **Bentuk:** siluet depan, samping, belakang diiriskan pada grid voxel 1 cm (visual hull). Lengan dibatasi bentuk bulat di sekitar sumbunya supaya tidak menjadi papan. Permukaan dihaluskan (Laplacian 28 putaran) lalu disederhanakan ke ±13,6 ribu segitiga.
   - **Tekstur:** tiga gambar diproyeksikan menurut arah normal, di-*bake* (Cycles) ke satu atlas 2048 piksel. Detail kantong magasin, radio, wajah, kamuflase, helm semuanya berasal dari gambar acuan.
   - **Rangka:** 16 tulang pada titik sendi yang diukur dari gambar. Bobot otomatis Blender sering gagal pada bentuk yang halus, jadi ada **bobot cadangan berbasis jarak** yang dipakai otomatis; pengaruh tulang lengan dibatasi ke luar sisi badan.
   - **Animasi:** `Diam` dan `Jalan` (berulang), `Serang` (sikap menembak yang aman) dan `Mati` (sekali main).
   - **Warna tim:** potongan kecil bermaterial `WARNA_TIM` di tempat yang terlihat dari kamera atas (garis puncak helm, tutup ransel, emblem dada).
3. `skrip/modul/model_glb.gd` memuat model dan mewarnai `WARNA_TIM`; `tampilan.gd` memakainya untuk jenis yang terdaftar di `BERKAS` (sekarang hanya `prajurit`) dan memilih animasi menurut keadaan unit (serang, jalan, diam, mati). Unit lain masih memakai model buatan kode. Tujuh uji di `uji/` tetap lulus.

Pratinjau: `docs/grafis/pilot-prajurit-*.png` (depan, samping, belakang, di game, pertempuran).

**Penilaian jujur:**
- Dari depan, samping, dan belakang, hasilnya sangat mirip lembar acuan, jauh di atas versi sebelumnya, dan terbaca baik di kamera game (warna tim dari atas).
- **Cacat yang diketahui:** (a) Karena bentuk diiris dari siluet, kepala dan badan agak berbentuk kotak, jadi pada sudut sekitar 45° tampak sambungan antara foto depan dan foto samping (seperti "wajah kedua" di sisi kepala). (b) Permukaan datar yang menghadap atas (puncak helm, bahu, atas ransel) tertekstur memanjang karena acuan tidak punya tampak atas. (c) Tidak ada rongga ketiak, sehingga mengangkat lengan tinggi melarkan kulit; karena itu `Serang` hanya memutar dan menyentak badan, belum membidik dengan senjata. (d) Beberapa bintik terang di tepi ransel. (e) Berkas 4 MB (atlas 2048) per jenis unit; belum dioptimalkan.
- Masih **bukan** AoE 4, dan wajah, kain, dan tepi bot tidak sehalus acuan.

**Cara mengerjakan jenis unit lain dengan acuan yang sama:** buat lembar acuan tiga tampak (depan, samping, belakang) untuk unit itu, salin `prajurit.py` jadi skrip baru dengan titik sendi dan potongan warna tim yang disesuaikan, ekspor ke `aset/model/<jenis>.glb`, lalu daftarkan di `BERKAS` pada `model_glb.gd`. Bangunan, landmark, dan alam belum disentuh (perlu cara lain: tidak bergerak, jadi tak perlu rangka).

**Belum dikerjakan:**
1. Model lain: warga (+ animasi bekerja), penembak, tank, meriam, dua pahlawan, bangunan, landmark, alam. Perlu lembar acuan per jenis.
2. Memperbaiki cacat di atas (rongga ketiak, tekstur permukaan atas, bentuk lebih bulat), dan mengecilkan berkas.
3. Pencahayaan dan efek layar (SSAO, bloom, kabut, penyetelan warna): belum disentuh.

## Keadaan teknis saat ini

- Blender: lihat bagian "Hasil pilot". Pemasangan lewat winget butuh UAC dan dibatalkan; yang dipakai versi portabel (tanpa admin).
- PC rumah: RTX 3060. Godot 4.8 mungkin belum terpasang di sana (`winget install GodotEngine.GodotEngine`); lalu `git pull` dan jalankan `mainkan.bat`.
- Layar penuh sudah jadi (commit `772678f`): game terbuka layar penuh, F11 atau Alt+Enter bolak-balik ke jendela. Diuji di 3440x1440 ultra lebar, HUD dan peta menyesuaikan lebar. FPS stabil di resolusi itu belum diukur (terbaca 48 pada 90 frame pertama).
- `main` berisi tahap 2 sampai 10 (bagian pertama kampanye), tujuh uji di `uji/` lulus. Pemilik belum memainkannya dengan nyaman, jadi keseimbangan belum disetel.
