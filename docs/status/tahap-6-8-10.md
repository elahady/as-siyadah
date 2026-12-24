# Status tahap 6, 8, 10 (branch `tahap-6-peradaban`)

## Sudah
- Data: landmark, riset, nuklir, pahlawan, ciri khas, bekal, syarat daerah (`skrip/inti/data.gd`).
- Peta kampanye enam daerah (`skenario/kampanye.tscn`, `skrip/kampanye.gd`), simpan progres, jadi adegan utama.
  Mojokerto terkunci sampai empat daerah lain dikuasai.
- Modul `skrip/modul/peradaban.gd`: empat zaman lewat landmark, riset, teknologi daerah, bekal,
  ciri khas lawan, Roziq (dan Gajah Mada), rudal nuklir, tombol kembali ke peta.
- Uji otomatis `uji/uji_peradaban.gd` dan `uji/uji_tahap1.gd` lulus (sendirian, tanpa modul lain).

- Alur peta, serang, menang, kembali ke peta sudah dicek di jendela sungguhan (kemenangan dipicu skrip).

## Sedang
- Tidak ada.

## Belum
- `mainkan.bat` hanya mengimpor bila `.godot` belum ada; komputer yang sudah punya `.godot` perlu impor ulang agar kelas baru terdaftar.
- Uji bersama modul ekonomi, markas, tempur, lawan (dikerjakan terpisah).
- `markas` perlu menyembunyikan bangunan bertanda `landmark` dari menu bangun warga.
- `lawan` perlu memanggil `naik_zaman`, `riset`, `luncurkan_nuklir`.
- Belum dicoba pemilik; angka biaya dan kekuatan belum diseimbangkan.
