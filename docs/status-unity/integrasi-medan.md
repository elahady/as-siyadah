# Integrasi paket medan Jatim (A, C, E, B)

Dikerjakan 25 Desember 2026 oleh koordinator integrasi di worktree `C:/w/integrasi` (cabang `unity-integrasi`, dari `origin/main` `0d56c1b`). Tiap paket digabung dengan `git merge --no-ff`, lalu EditMode penuh + PlayMode penuh. Hasil XML di `C:/w/_hasil/integrasi-*.xml` (tidak di repo).

## Urutan, hash, dan hasil uji

| Tahap | Paket (cabang) | Hash gabung | Konflik | EditMode | PlayMode penuh |
|---|---|---|---|---|---|
| 1 | A `unity-medan-peta` | `51e9934` | tidak ada | 86: 84 lulus, 0 gagal, 2 dilewati (`SpikeS1b/S1c.Jalankan`, sengaja) | 310: 308 lulus, 0 gagal, 2 dilewati (tangkapan layar) |
| 2 | C `unity-medan-penghuni` | `e118e06` (+ perbaikan uji `3b09971`) | tidak ada | 97: 95 lulus, 0 gagal, 2 dilewati | awal 323: 9 gagal (semua uji lama yang mengandaikan Jatim kosong, lihat bawah); sesudah perbaikan 323: 321 lulus, 0 gagal, 2 dilewati |
| 3 | E `unity-medan-sumber` | `c216485` (+ perbaikan uji `fc599dc`) | `Medan.meta` (dua guid untuk folder yang sama) | 106: 104 lulus, 0 gagal, 2 dilewati | awal 327: 2 gagal (satu uji lama, satu `UjiTahap1` yang memang tidak stabil); sesudah perbaikan 327: 325 lulus, 0 gagal, 2 dilewati |
| 4 | B `unity-medan-kamera` | `3ff4fda` (+ perbaikan peta penuh, commit gabungan akhir) | tidak ada | 117: 115 lulus, 0 gagal, 2 dilewati | awal 343: 1 gagal (`PetaPenuhMemuatSeluruhPetaLaluKembali`); sesudah perbaikan 343: 340 lulus, 0 gagal, 3 dilewati (tambahan: `UjiKameraRender.TangkapanKameraJatim`, dilewati tanpa perangkat grafis/sengaja) |

Tiap gabung dikompilasi bersih (tanpa galat). Gabungan A dan C didorong ke `main` bersamaan (`3b09971`) karena internet sempat mati (DNS) sesudah A lulus; A sendiri lulus penuh sebelum C digabung. Dorong E: `fc599dc`. Gabungan B beserta catatan ini: commit terakhir `unity-integrasi`.

## Masalah yang diperbaiki

Penyebab umum: C membuat Jatim berpenghuni sungguhan, sedangkan uji paket D/A mengandaikan Jatim kosong; E menaruh sumber daya di sekitar balai.

1. **Paket C, uji lama bercampur penghuni.** Modul `penjaga` membangunkan daerah tetangga Lamongan (Tuban, Gresik, ...) otomatis, sehingga 5 uji `UjiKepemilikanDaerah` melihat unit/bangunan tambahan. Perbaikan: `PermainanUji.TanpaPenghuni()` (redam semua daerah, matikan modul `penjaga`) dipanggil di `UjiKepemilikanDaerah.Mulai`. Uji yang hanya menghitung "balai/warga pemain" (`UjiKontrakMedan`, `UjiMedanPeta`) kini menyaring `Tim == Pemain`.
2. **Paket C, `UjiPenghuni.BalaiBosDiTandaiDaerahMojokerto`** menegaskan balai bos TIDAK kebal ("segel dipasang paket kepemilikan"); sesudah D digabung segel memang terpasang, jadi harapannya dibalik (kebal).
3. **`UjiLawan.Markas_...` (InvalidCastException), kelemahan lama.** Ada dua tiruan bernama sama (`markas`, `tempur` di `Tests/Tempur/ModulTiruan.cs` dan `Tests/Peradaban/PermainanPeradaban.cs`); `PenemuModul` mengurutkan dengan `List.Sort` tak stabil (urutan, nama), jadi tiruan mana yang terakhir tidak tentu dan berubah saat rakitan bertambah. Perbaikan: `HarnaPertempuran.PasangTiruan<T>(nama)` memilih menurut tipe; `UjiLawan` memakainya. Kode runtime (`Modul.cs`) tidak diubah.
4. **Paket E, `Medan.meta`:** A dan E sama-sama menambah folder `Scripts/Medan` dengan guid berbeda; dipakai guid A (folder tidak dirujuk guid lain).
5. **Paket E, `UjiKepemilikanDaerah.PemainHanyaBolehMembangunDiDaerahMilik`:** titik uji tetap (Lamongan +30 m) kini tertutup gugus sumber daya. Uji mencari titik bebas di cincin 30-90 m sekitar balai.
6. **Paket B, bug nyata di `KameraRts.PetaPenuh`:** rumus `JarakPetaPenuh` memakai proyeksi datar, tetapi pada sudut pandang 75 derajat pojok dekat (selatan) tampak lebih lebar sehingga keluar layar (viewport x = -0,02). Tes PlayMode B ternyata tidak pernah dijalankan di cabangnya. Perbaikan: sesudah jarak awal, jauhkan 3% per langkah (maks 40 langkah, tutup di `JarakMaksJatim` 1500) sampai empat pojok `Medan.Batas` ada di layar (`SeluruhPetaDiLayar`). `JarakPetaPenuh` (statis, diuji EditMode) tidak diubah.

## Catatan dan risiko

- `UjiTahap1.DuaPuluhUnitBerjalanMenghindariRintangan` gagal sekali di tahap E ("di dalam batu"), lulus pada ulangan penuh berikutnya (diketahui tidak stabil).
- Kode WIP C ikut tergabung: `PenjagaDaerah` dkk. berjalan di Jatim tetapi kinerja ±1.270 entitas AI belum diukur dan perilaku nyata (kejar/pulang/siaga) hanya diuji lewat uji PlayMode paket C.
- Paket G (selimut daerah, LOD, shader): `ModulTampilan.HiasSumber` menyimpan kamus `_sumber` menurut `GetHashCode` tanpa dibersihkan (catatan E). Penghuni memakai model penuh; LOD jauh belum ada.
- Paket F: `PermainanUji.TanpaPenghuni()` harus dipakai uji baru yang membuat penghuninya sendiri; uji yang menghitung bangunan/unit di Jatim harus menyaring tim. `PetaJatim` dan `TangkapanLayar.PertempuranDanEfek` masih dilewati (tangkapan layar). Keseimbangan sumber daya (326 titik) dan jarak lintas peta belum dimainkan nyata.
- Konsol (galat/peringatan runtime) tidak diperiksa terpisah; hanya hasil uji.
