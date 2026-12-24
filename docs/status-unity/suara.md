# Status Unity: suara dan musik (cabang `unity-suara`)

Memindahkan `skrip/modul/sintesis.gd` dan `skrip/modul/suara.gd` ke C#. Folder milik tugas ini: `unity/AsSiyadah/Assets/Scripts/Suara/`, `unity/AsSiyadah/Assets/Tests/Suara/`, dokumen ini.

**Keterbatasan yang harus diingat:** agent tidak bisa mendengar. Yang diuji hanya sifat numerik klip (berhingga, tidak senyap, dalam [-1,1], panjang, statistik dibanding Godot) dan perilaku logika pemutar. Kualitas bunyi, keseimbangan volume, dan kesan 3D harus didengar pemilik.

## Sudah

- `AcakPcg`: PCG32 yang meniru `RandomNumberGenerator` Godot 4 (seed sama, urutan sama; dicocokkan dengan keluaran Godot 4.8).
- `Sintesis` (statis): 24 efek + `MusikDamai` + `MusikPerang`, parameter dan benih sama dengan Godot. Hasil klip **identik sampel demi sampel** dengan Godot (checksum, puncak, RMS, dan sampel contoh sama; lihat tabel di `Assets/Tests/Suara/EditMode/SintesisTests.cs`). Laju sampel 22050 Hz (efek) dan 16000 Hz (musik) seperti Godot. Data dibangkitkan sebagai `Gelombang` (larik float murni, aman di benang lain), lalu `Sintesis.BuatKlip` membuat `AudioClip` (satu alokasi, satu salinan).
- `PetaBunyi`, `NamaPeristiwa`: tabel `PETA` suara.gd (14 peristiwa: klip, dB, jeda), konstanta kolam/jarak/volume, aturan pesan dunia -> bunyi.
- `PemutarSuara : MonoBehaviour`: kolam 18 AudioSource 3D, jeda minimum per peristiwa, nada acak 0,93-1,07, pemutar antarmuka, sirene berulang, dua musik berulang dibangkitkan di benang lain dan dicampur halus (0,35 per detik, tempur bertahan 8 detik, nuklir 20 detik), tombol M (Input System baru, `Keyboard.current`), status `MusikNyala`/`Mati`/`Bisu` dan event `MusikBerubah`/`PesanStatus` untuk HUD, `SetTempur(bool)`, `SetSirene(bool)`.
- `PenghubungSuara`: kelas tipis berdokumen yang memetakan event Godot (`peristiwa`, `pesan`, `selesai`, tombol, pilihan, perintah) ke metode pemutar. BELUM dihubungkan ke Dunia/tampilan.
- Uji EditMode (`SintesisTests`) dan PlayMode (`PemutarSuaraTests`); hasil di bagian bawah.

## Sedang

- Tidak ada.

## Belum / berbeda dari Godot

- Penyambungan ke Dunia/tampilan/HUD/pilihan (tugas agent tampilan; lihat dokumentasi `PenghubungSuara`).
- Redaman jarak: Godot `ATTENUATION_INVERSE_DISTANCE` (unit_size 14, max_distance 100); Unity memakai rolloff logaritmik (min 14, maks 100) yang pada dasarnya juga 1/jarak. Peristiwa di luar 100 satuan dari pendengar dibuang (Godot memutarnya tanpa suara). Tidak ada batas +3 dB (`max_db`) dekat sumber.
- `AudioSource.volume` Unity dibatasi 1, jadi bunyi antarmuka +2 dB (ledakan nuklir) diputar pada 0 dB.
- Pemutar membuat `AudioSource` sendiri; belum memakai `AudioMixer`.
- Pemilihan unit: Godot memeriksa `pilihan.entitas_terpilih()` tiap 0,1 detik di `_process`; di Unity agent seleksi memanggil `JumlahTerpilih(n)` (dibatasi 10 kali per detik). Klik kanan: `PerintahDiberikan()`. Tombol UI: `BunyiTombol()`.
- Rakitan: kode suara memakai `AsSiyadah.Suara.asmdef` (mandiri, hanya bergantung pada Input System) supaya uji bisa mereferensikannya; rakitan lain (Assembly-CSharp atau asmdef fondasi) bisa memakainya langsung.

## Hasil uji (24 Desember 2026, `unity test`, Editor 6000.7.1f1, mode batch)

- **EditMode `SintesisTests`: 10 dari 10 lulus.** Selisih terhadap Godot 4.8 (skrip pembuang statistik menjalankan `sintesis.gd` headless): untuk ke-26 klip (24 efek + 2 musik) jumlah sampel, laju, status berulang, puncak (int16), checksum seluruh sampel, dan sampel contoh **identik (selisih 0)**; selisih RMS relatif maksimum 5,4e-6 (hanya pembulatan enam digit angka cetak Godot). Benih acak dan PCG32 terbukti cocok (`AcakPcgCocokDenganGodot`).
- Waktu pembangkitan (Editor, setelah JIT dingin): 24 efek 130-145 ms, musik damai ±530 ms, musik perang ±620-650 ms, total ±1,3 detik; Godot (GDScript) 5,18 detik untuk set yang sama. Musik dibangkitkan di benang lain (`Task.Run`) sehingga tidak menahan bingkai; efek dibangkitkan di `Awake` (±0,14 detik, satu kali).
- **PlayMode `PemutarSuaraTests`: 13 dari 13 lulus** (tanpa error/pengecualian di log): 22 sumber audio terbentuk dan musik berputar, 14 peristiwa berbunyi, jeda minimum, paling banyak 18 bunyi bersamaan (sisanya dibuang), buang di luar 100 satuan, sirene, campuran damai/tempur halus (0,35 per detik, tahan 8 detik), M membalik musik lewat Input System (perangkat papan ketik tiruan), status `Mati`/`Bisu`, pemetaan pesan, `PenghubungSuara`.
- Tidak teruji: kualitas bunyi sebenarnya, kenyaringan relatif antar efek, kesan 3D di telinga, perilaku pada perangkat audio nyata selain mesin uji ini (`isPlaying` musik tercatat `True`), kinerja saat ratusan peristiwa per detik di adegan nyata.

## Catatan bug/temuan di Godot

- Tidak ada bug perilaku ditemukan. Catatan kecil: peristiwa `petik` ada di `PETA` dan `tampilan.gd` memancarkannya (lewat `_bunyi_kerja`) tetapi komentar kepala `tampilan.gd` tidak mencantumkannya.
- Di Godot, `nuklir_ledak` berbunyi +2 dB di atas klip yang sudah mendekati batas (puncak 32000/32768); di output master Godot ini bisa memotong puncaknya.
