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

Blender 4.5.18 LTS **portabel** sudah dipasang di PC kantor: `C:\Users\pc2\tools\blender\blender.exe` (zip dari download.blender.org, checksum cocok, tanpa UAC). Di PC rumah pasang dengan cara yang sama.

Pilot jadi dan berjalan di game: **prajurit** (badan organik lewat modifier Skin, helm baja berjambul tim, rompi melengkung, pundak dan kain warna tim, perisai, parang, rangka 16 tulang, empat animasi: `Diam` dan `Jalan` berulang, `Serang` dan `Mati` sekali main). Ukuran file 0,5 MB.

- Sumber: `seni/blender/prajurit.py`. Jalankan: `blender -b --factory-startup -P seni/blender/prajurit.py -- --glb aset/model/prajurit.glb` (tambahkan `--render <folder>` untuk gambar pratinjau 4 sudut).
- Hasil: `aset/model/prajurit.glb`. Godot memotong akhiran `-loop` dari nama animasi dan langsung mengatur berulang. Material **`WARNA_TIM`** harus diganti warna tim lewat *surface override* (duplikat `StandardMaterial3D`, ubah `albedo_color`).
- Pratinjau: `docs/grafis/pilot-prajurit-*.png`.
- Pelajaran teknis: lapisan Skin dibuat lewat `bmesh` (`bm.verts.layers.skin.verify()` sebelum membuat titik); batas material kulit/baju dihitung dari jarak ke titik tangan, bukan tinggi muka, supaya tidak bergerigi; bobot kulit otomatis (`ARMATURE_AUTO`) jalan; benda keras diberi vertex group satu tulang. Render Eevee tanpa jendela jalan; pakai AgX.
- Penilaian jujur: jauh di atas silinder lama dan terbaca jelas di kamera game (warna tim terlihat dari atas lewat pundak, jambul, dan kain), tetapi masih **gaya low-poly stilisasi**, belum AoE 4. Kamera game jauh (jarak 32), jadi pencahayaan dan efek layar akan memberi lompatan visual terbesar sesudah ini.

**Belum dikerjakan:**
1. **Integrasi ke game:** `tampilan.gd` dan `model_unit.gd` masih memakai model buatan kode untuk semua unit. Perlu: muat `.glb` untuk `prajurit`, ganti `WARNA_TIM`, dan peta status unit (diam/jalan/serang/mati) ke animasi. Selama itu belum ada, pilot hanya terlihat di skrip uji sementara.
2. Model lain: warga (+ animasi bekerja), penembak, tank, meriam, dua pahlawan, bangunan, landmark, alam.
3. Pencahayaan dan efek layar (SSAO, bloom, kabut, penyetelan warna): belum disentuh.

## Keadaan teknis saat ini

- Blender: lihat bagian "Hasil pilot". Pemasangan lewat winget butuh UAC dan dibatalkan; yang dipakai versi portabel (tanpa admin).
- PC rumah: RTX 3060. Godot 4.8 mungkin belum terpasang di sana (`winget install GodotEngine.GodotEngine`); lalu `git pull` dan jalankan `mainkan.bat`.
- Layar penuh sudah jadi (commit `772678f`): game terbuka layar penuh, F11 atau Alt+Enter bolak-balik ke jendela. Diuji di 3440x1440 ultra lebar, HUD dan peta menyesuaikan lebar. FPS stabil di resolusi itu belum diukur (terbaca 48 pada 90 frame pertama).
- `main` berisi tahap 2 sampai 10 (bagian pertama kampanye), tujuh uji di `uji/` lulus. Pemilik belum memainkannya dengan nyaman, jadi keseimbangan belum disetel.
