# Arsitektur

Fondasi ada di `skrip/inti/`. Tiap fitur adalah satu **modul** di `skrip/modul/<nama>.gd` (`extends Modul`), dimuat otomatis oleh `skrip/utama.gd` sesuai `DAFTAR`.

| Berkas | Isi |
|---|---|
| `inti/data.gd` | angka unit, bangunan, daerah |
| `inti/sesi.gd` | keadaan antar adegan (daerah lawan, daerah dikuasai) |
| `inti/tim.gd` | stok, penduduk, pengubah (pengali), teknologi, zaman |
| `inti/entitas.gd` | dasar unit dan bangunan: hp, `kena()`, `mati` |
| `inti/tugas.gd` | pekerjaan unit; beri dengan `unit.beri_tugas(t)` |
| `inti/bangunan.gd`, `inti/sumber_daya.gd` | bangunan (`bangun(porsi)`, `alas()`), sumber (`ambil(n)`) |
| `inti/dunia.gd` | daftar isi pertempuran, `buat_unit/bangunan/sumber`, `musuh_terdekat`, `pesan`, `akhiri` |

## Titik sambung

- Klik kanan: `dunia.penangan_perintah.append(func(unit: Array[Unit], titik: Vector3) -> bool)`. Yang pertama mengembalikan `true` menang; bila tidak ada, unit berjalan biasa.
- Tombol bawah layar: `dunia.penyedia_aksi.append(func(terpilih: Array[Entitas]) -> Array)`, isinya `{"teks", "aktif", "info", "panggil"}`.
- HUD lain: tambahkan `Control` ke `ui`. Pojok kiri atas y=0..36 untuk baris bahan.
- Pesan singkat ke pemain: `dunia.pesan.emit("...")`.

## Nama teks di `Tim.pengubah`

`latih` (laju latih), `pulih` (laju pulih), `hp_bangunan`, `biaya_bangunan`, `biaya_minyak`, `serang`, `kumpul` (laju kumpul). Modul yang memakai angkanya wajib mengalikan `tim.kali(kunci)`.

## Uji

Tiap modul punya `uji/uji_<nama>.gd` (`extends SceneTree`), dijalankan `godot --headless --path . --fixed-fps 60 --script res://uji/uji_<nama>.gd`, keluar 1 bila gagal. `uji_tahap1.gd` memakai `Sesi.mode_uji = true`.

## Tampilan dan suara (tahap 9)

`tampilan` dan `suara` hanya mengubah gambar dan bunyi; aturan, angka, hitbox, dan navmesh tidak disentuh. Model dibuat dari kode (`modul/rakit.gd`, `model_unit.gd`, `model_bangunan.gd`, `model_alam.gd`), suara disintesis (`modul/sintesis.gd`), HUD ada di `modul/hud.gd`.

- `tampilan` memasang model lewat `dunia.entitas_ditambah`, membaca meta `siap_pada` (serangan) dan `kena_pada` (luka) dari modul tempur untuk animasi dan efek, dan memancarkan sinyal `peristiwa(nama, posisi)` yang didengar `suara`.
- `peradaban` memancarkan `nuklir_luncur(titik, detik)` dan `nuklir_jatuh(titik)` untuk efek rudal dan ledakan.
- Label HUD milik modul lain diberi nama (`BarisBahan`, `BarisZaman`, `InfoBantuan`, `Status`, `PeringatanNuklir`) supaya `hud.gd` bisa menatanya ulang.
- Panel tombol bawah (`utama.gd`) adalah `HFlowContainer`: membungkus ke baris baru dan menyisakan tempat minimap di kanan bawah.
