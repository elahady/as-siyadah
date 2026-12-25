# Model Roziq (tokoh sentral)

Dibuat 25 Desember 2026 dari lembar acuan pemilik `docs/referensi-karakter/referensi-roziq.jpeg` dengan metode baku.
Pratinjau: `docs/grafis/roziq-pratinjau.png`. **Belum dinilai pemilik. Terpasang di game (prefab, Animator, material, `WarnaTim`) dan diuji di Unity: lihat [roziq-unity.md](roziq-unity.md).**

| Berkas | Isi |
|---|---|
| `unity/AsSiyadah/Assets/Models/Roziq/roziq.fbx` | 13,7 ribu segitiga, klip Diam-loop, Jalan-loop, Serang, Mati; bahan Seragam dan WARNA_TIM |
| `unity/AsSiyadah/Assets/Models/Roziq/roziq-ringan.fbx` | 4,9 ribu segitiga (`--segiempat 2400 --gabung`) |

```
py -3.11 seni/blender/siapkan_acuan_roziq.py
C:/Users/roziq/tools/blender/blender.exe -b --factory-startup -P seni/blender/roziq.py -- --fbx <jalur absolut>/roziq.fbx --render <folder absolut>
```

## Yang berbeda dari skrip karakter lain

- **Pencampuran tekstur:** `EPS` 0,03 membuat permukaan miring mencampur tiga foto sama rata (tampak tembus/bertumpuk). Di sini `EPS = 1e-5` dan pangkat 14. Patut dicoba di karakter lain.
- **Wajah kedua di sudut 45 derajat:** kepala dibulatkan per irisan, foto samping hanya dipakai di sisi yang benar-benar samping, dan mata serta hidung dihapus dari tekstur sisi (`samping_badan.png`).
- **Lengan kedua di rusuk:** lengan dihapus dari tekstur sisi badan; atribut `lengan` memilih foto asli hanya untuk lengan.
- **Tas selempang dan kantong:** seluruhnya ikut tulang Panggul.
- **Warna tim:** permukaan puncak peci sendiri (mesh diiris mendatar), bukan potongan tempelan. Pita biru tetap biru.

## Cacat yang tersisa

- Sambungan tekstur masih tampak di pipi dan rahang dari sudut miring; dari tampak samping murni wajah kehilangan mata.
- Jaket melipat kaku saat Jalan; tali tas, gulungan kertas, dan kunci pas sedikit melar.
- Klip Mati sempat menembus tanah di tengah gerakan (-0,37 m, sama seperti karakter lain); posisi akhir -0,05 m.
