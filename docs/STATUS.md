# Status pengerjaan

Diperbarui 24 Desember 2026 (sesudah tahap 9 digabung).

## Sudah di `main`

Tahap 2 sampai 10 (bagian pertama kampanye) sudah digabung. Semua tujuh uji di `uji/` lulus di hasil gabungan (24 Desember 2026, 18:5x): tahap1, ekonomi, markas, tempur, lawan, peradaban, tampilan. Catatan rinci ada di `docs/status/`.

Belum dicoba pemilik (tampilan, suara, musik belum dilihat atau didengar manusia) dan belum diseimbangkan: pemain yang diam kalah sekitar 30 detik setelah gelombang pertama, bahan lawan menumpuk di permainan panjang.

## Berikutnya

**Keputusan 24 Desember 2026: pindah ke Unity.** Rencana, pemetaan, dan urutan porting: `docs/PINDAH-UNITY.md`. M0 selesai: Unity 6000.7.1f1 terpasang di PC kantor dan proyek kosong ada di `unity/AsSiyadah/`. Berikutnya potongan vertikal M1 (termasuk uji 100–200 unit).

0. **Grafis**: pemilik menilai jelek. Prajurit modern dibentuk dari lembar acuan pemilik (siluet + proyeksi foto) dan sudah terpasang di game (`aset/model/prajurit.glb`); unit lain belum. Metode baku membuat karakter: `docs/METODE-MODEL-KARAKTER.md`; catatan hasil: `docs/RENCANA-GRAFIS.md`.
1. Pemilik mencoba permainan (`mainkan.bat`) dan memberi masukan.
2. Setel keseimbangan, sempurnakan model, gerak warga di minyak dan uranium, penembak lawan di tembok.
3. Perbarui README.

## Kalau sesi pengerjaan terputus

Agent berjalan di sesi VS Code di PC kantor. Kalau sesinya tertutup, lanjutkan dari branch di atas: lihat catatan tiap branch, selesaikan yang belum, lalu gabungkan.
