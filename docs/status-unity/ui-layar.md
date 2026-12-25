# Paket UI-2: peta kampanye dan dialog futuristik (cabang `unity-ui-layar`)

Dikerjakan 25 Desember 2026 mengikuti `docs/referensi-ui/referensi-ui-peta-kampanye.jpeg`, `-menang-kalah.jpeg`, `-papan-gaya.jpeg`.
Semua logika kampanye dan data tetap; yang berubah hanya tampilan.

## Yang dibuat

| Berkas | Isi |
|---|---|
| `Scripts/Dialog/PelukisUi.cs` | pembantu geometri: kotak, poligon konveks, pita garis dengan tepi memudar (pendar), sudut dipotong, braket sudut, segitiga bahaya, bidik |
| `Scripts/Dialog/BingkaiSudut.cs` | satu Graphic bingkai: isi bergradasi, sudut dipotong, tepi berpendar, braket, aksen atas/samping, batang kiri, hiasan sirkuit |
| `Scripts/Dialog/GayaLayar.cs` | **lapisan gaya sementara** (palet papan gaya, `Teks`, `Bingkai`, `Tombol`, `Pembatas`); semua pemanggil lewat kelas ini sehingga mudah diganti dengan `GayaFuturistik` UI-1 |
| `Scripts/Dialog/PenggayaTombol.cs` | keadaan tombol (normal, sorot, tekan, mati) untuk empat ragam: Utama (amber), Cyan, Netral, Bahaya |
| `Scripts/Dialog/DialogHasil.cs` | komponen dialog hasil yang bisa dipakai ulang (lihat di bawah) |
| `Scripts/Dialog/DialogKonfirmasi.cs` | dialog tanya-jawab (dipakai "Mulai dari awal"; siap dipakai "Serang daerah ini?") |
| `Scripts/Kampanye/LatarKampanye.cs` | latar navy dengan grid, bingkai, braket sudut |
| `Scripts/Kampanye/GambarPeta.cs` | sisi tampilan peta: isian per status, garis tepi menyala, sorotan terpilih dan kursor, penanda bahaya/bidik/markas, label huruf besar |
| `Scripts/Kampanye/PetaKampanye.cs` | bilah judul "KAMPANYE", penghitung, legenda, kartu "INTELIJEN DAERAH", tombol "SERANG DAERAH" |
| `Scripts/PemicuKampanye.cs` | penanda tempat memakai gaya baru; latar kamera navy |

## Memakai DialogHasil dari `LayarAkhir` (untuk integrator)

```csharp
using AsSiyadah.Dialog;
// bentuk pendek: menang/kalah standar
DialogHasil.Tampilkan(ui, menang,
    new (string Label, string Nilai)[] { ("WAKTU", "24:18"), ("UNIT HILANG", "34 / 218"), ("DAERAH DIKUASAI", "13 / 38") },
    kePeta: () => Sesi.KeKampanye(), ulang: () => Sesi.KePertempuran());
// bentuk penuh: tema, judul, subjudul, baris, tombol sendiri; tirai:false membiarkan klik lolos kecuali pada tombol dialog
DialogHasil.Tampilkan(ui, DialogHasil.Tema.Kalah, "KALAH", "MISI GAGAL", baris, new[] { new TombolDialog("MainLagi", "Main lagi", aksi, utama: true) }, tirai: false);
```
Akar bernama `DialogHasil`, isinya `Kotak/Judul`, `Kotak/Subjudul`, `Kotak/Tabel/Baris_n/{Label,Nilai}`, dan tombol sesuai `TombolDialog.Nama`.
`Tempur/Tempur.cs` dan `Tempur/LayarAkhir.cs` TIDAK diubah (paket D menulis ulang `LayarAkhir`); pemasangan dilakukan integrator.

## Perubahan uji (disengaja, struktur UI berubah)

- `UjiKampanye`: judul peta kini "DAERAH DIKUASAI: N / 38" (subjudul menampung kalimat "SELURUH JAWA TIMUR DIKUASAI..."); Status, Tingkat lawan, dan Bertetangga pindah dari satu `TeksRincian` ke bidang sendiri (`TeksStatus`, `TeksKeterangan`, `TeksTingkat`, `TeksTetangga`); area gulir kini berisi tumpukan teks (`GulirRincian.content` adalah wadah `Isi`); pertanyaan dialog ada di `Kotak/Tanya`.
- `UjiPetaJatim`: nama label peta kini huruf besar ("KOTA BLITAR").
- Baru: `Tests/Peradaban/UjiLayarGaya.cs` dan tangkapan `Tests/Tampilan/TangkapanKampanye.cs` ([Explicit]).

## Tidak dibuat (sengaja)

Tab Intelijen/Logistik/Pohon Teknologi, biaya "Combat Requisition", persentase garnisun: fitur belum ada. Ancaman diturunkan dari tingkat lawan yang sudah ada.
