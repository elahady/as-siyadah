# Status: fondasi Unity (cabang `unity-fondasi`)

Diperbarui 24 Desember 2026. Kontrak: `docs/UNITY-ARSITEKTUR.md`.

## Sudah
- Data (angka persis Godot, tipe kuat), Sesi, Tim, MetaKamus, Entitas, Unit, Bangunan, SumberDaya, Tugas, Dunia, Peta (navmesh runtime), Modul + PenemuModul (refleksi), DaftarAman, Geo, Primitif, UiBantu, Layar.
- KameraRts, Pilihan, Utama (pembangun dunia, panel tombol bawah, label info/status), PemicuKampanye (+ `IPenyusunKampanye`), adegan `Utama.unity` / `Kampanye.unity` di Build Settings, `PembuatAdegan` (Editor).
- Uji PlayMode (`Assets/Tests/Inti/`): `UjiTahap1` (padanan uji_tahap1.gd: gerak 20 unit, tidak menembus, tiba di slot, batas 5/10/8 m, tidak bertumpuk), `UjiModul` (modul dummy ditemukan, dipasang, penangan klik, penyedia aksi, FixedUpdate), `UjiInti` (data, tim, meta, daftar aman, dunia, bangunan memanggang ulang navmesh, unit diam mengalah dan kembali, adegan dari Build Settings, beban 300 unit).
- Hasil terakhir (Editor terbuka, `unity command test run`): UjiTahap1 lulus 16 dari 16 jalan berturut-turut (setelah penyetelan); UjiModul 3/3; UjiInti 12/12. Beban: 300 unit berjalan = 2,4 ms per bingkai total (di Editor, termasuk uji), alokasi C# 0 byte per bingkai.
- Tangkapan layar adegan Utama (kamera, cahaya, balai kota, 5 warga, teks info) diperiksa: tampil benar.

## Keputusan navigasi
- NavMesh bawaan Unity (`NavMeshBuilder` + `NavMeshAgent`), paket `com.unity.ai.navigation` TIDAK ditambahkan (tidak perlu: sumber bangun dibuat dari kode, bukan komponen).
- Rintangan = `NavMeshBuildSourceShape.ModifierBox` area Not Walkable. Box geometri biasa meninggalkan "pulau" tanah di dalam rintangan (hanya tepinya terkikis) dan `TitikJalan` bisa memilih pulau itu, membuat unit mengincar titik di dalam batu.
- Kotak rintangan dibesarkan 0,06 m per sisi agar hutan (celah pohon sampai 1,0 m = 2 x jari-jari) benar-benar tertutup.
- `NavMesh.avoidancePredictionTime = 0,6` (Godot time_horizon_agents 0,6); bawaan 2,0 membuat unit diam terus bergeser dan uji tahap 1 sesekali tidak pernah "tenang".
- Prioritas agen: jalan 40, diam 60 (padanan 0,6 dan 0,4 Godot, arah angka berlawanan).
- Tata letak pohon hutan tidak bisa sama dengan Godot (RNG berbeda); `Peta.BenihHutan = 1` dipilih dari pindai 16 benih supaya titik hutan terdekat dari pusat jatuh di tepi yang dekat dengan pasukan uji.
- Kasus sudut diketahui: unit diam dan unit berjalan persis segaris (tabrakan muka-ke-muka sempurna) membuat yang diam terdorong lurus ke depan (sampai ±7 m) dan bolak-balik; dengan selisih lateral kecil ia menyingkir ±0,8 m lalu kembali. Godot belum diukur untuk kasus ini.

## Belum / perlu diketahui
- Layar penuh / ultra lebar belum diverifikasi visual pada monitor sungguhan (Canvas Expand, kamera tinggi pandang tetap). F11 / Alt+Enter ditulis tetapi tidak diuji (Input System tanpa perangkat di batch).
- Input mouse/keyboard (`KameraRts`, `Pilihan.Update`) belum diuji otomatis; logikanya diuji lewat API publik (`PerintahKelompok`, `PerintahKanan`, `Pilih`). Seret kotak dan klik: belum dicoba tangan.
- Bayangan matahari mengikuti aset URP (Godot: jarak 120 m); jarak bayangan tidak diatur dari kode.
- Peringatan analyzer Unity UAL0010/UAL0013 (statik tanpa atribut pembersihan domain) dibiarkan.
- Paket: tidak ada yang ditambahkan. `com.unity.test-framework` ikut sebagai dependensi `com.unity.pipeline`.
