# Status: fondasi Unity (cabang `unity-fondasi`)

Diperbarui 24 Desember 2026. Kontrak: `docs/UNITY-ARSITEKTUR.md`.

## Sudah
- Data (angka persis Godot), Sesi, Tim, MetaKamus, Entitas, Unit, Bangunan, SumberDaya, Tugas, Dunia, Peta (navmesh runtime), Modul + PenemuModul (refleksi), Geo, Primitif, UiBantu, Layar.
- KameraRts, Pilihan, Utama (pembangun dunia, panel tombol bawah), PemicuKampanye (+ `IPenyusunKampanye`), adegan `Utama.unity` / `Kampanye.unity` di Build Settings, `PembuatAdegan` (Editor).
- Kompilasi bersih. Uji PlayMode: `UjiModul` (3 lulus). `UjiTahap1`: tahap "seberang tembok" lulus semua cek; tahap "tengah hutan" masih menyetel (jarak terjauh 12-13 m vs batas 10 m, bergantung tata letak hutan); tahap "di dalam batu" belum diperiksa.

## Sedang / belum
- Menyetel uji tahap 1 sampai lulus berulang kali; uji beban 300 unit; layar penuh/ultra lebar belum diverifikasi visual; pengaturan Fixed Timestep 1/60 di ProjectSettings (kode `Utama` juga menyetelnya saat jalan).
- Paket: tidak ada yang ditambahkan (test-framework sudah ikut sebagai dependensi `com.unity.pipeline`).
