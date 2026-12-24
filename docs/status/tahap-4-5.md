# Status tahap 4 (pertempuran) dan 5 (lawan komputer)

Branch: `tahap-4-tempur`

## Sudah
- Tahap 4 (`skrip/modul/tempur.gd`): serang, klik kanan pada musuh, serang otomatis dan balas, serang sambil jalan (tombol atau Ctrl + klik kanan), menara, peluru, bar darah, pulih, layar menang/kalah.
- Tahap 5 (`skrip/modul/lawan.gd`): warga mengumpulkan, membangun, melatih, naik zaman, meriset, rudal nuklir, gelombang serangan, bertahan, bantuan sekutu bila pemain besar.
- Tembok: petarung jarak dekat tidak bisa memukul unit di atas tembok, mereka menyerang ruas temboknya.
- `uji_tempur.gd` dan `uji_lawan.gd` lulus, sendiri dan digabung dengan branch `tahap-2-ekonomi`, `tahap-3-markas`, `tahap-6-peradaban`.

## Sedang
- Tidak ada; menunggu penggabungan.

## Temuan saat uji gabungan (bukan di berkas tahap ini)
- `uji_markas`: "belum keluar sebelum 12 detik" gagal, juga tanpa modul tahap ini (kemungkinan bonus laju latih Lamongan dari modul peradaban).
- Menu dirikan milik markas ikut menampilkan bangunan `landmark` dari data tahap 6.
- `uji_tahap1` sesekali gagal di jarak "tengah hutan" (10,3 m, batas 10 m).

## Belum
- Dicoba langsung oleh pemilik; angka keseimbangan belum disetel.
