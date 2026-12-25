# UI futuristik: fondasi gaya, HUD pertempuran, menu jeda

Cabang `unity-ui-gaya` (worktree `C:/w/ui-gaya`). Acuan visual: `docs/referensi-ui/` (papan gaya, HUD, menu jeda). Semua teks game tetap berbahasa Indonesia.

## Fondasi: `GayaFuturistik` (namespace `AsSiyadah.Tampilan`)

Berkas: `Scripts/Hud/GayaFuturistik.cs` (API), `PembuatSprite.cs` (penghasil sprite), `TombolFuturistik.cs` (keadaan tombol), `GayaHud` di `HudGrafik.cs` (pintu belakang lama, meneruskan ke `GayaFuturistik`).
Aset: `Assets/UI/Futuristik/Resources/Fonts/` (Rajdhani Regular/Medium/SemiBold/Bold + `OFL.txt`, lisensi SIL OFL 1.1) dan `.../Resources/Ikon/` (PNG).
**Folder `Resources`** dipakai supaya huruf dan ikon termuat saat jalan tanpa referensi adegan (`Resources.Load`). Impor ikon sebagai Sprite diatur skrip Editor `Scripts/Editor/PengaturIkonFuturistik.cs` (tanpa menyentuh `ProjectSettings`).

### Palet
`Navy #0A1128`, `Grafit #141A26`, `Slate #223042`, `Cyan #00E5FF`, `Amber #FF9F00`, `Merah #FF2B44`, `Teks #E8F4F8`, `Redup #6B7C88`, `JudulEmas #FFE9B8`. Pembantu: `Hex("RRGGBB")`, `DenganAlfa(warna, a)`.

### Enum
`JenisTombol {Grafit, Utama (cyan), Bahaya (merah)}`, `Keadaan {Normal, Sorot, Tekan, Mati}`, `JenisPanel {Kaca, Grafit, Tooltip, BilahJudul, Minimap, Kartu}`, `Bobot {Reguler, Sedang, SemiTebal, Tebal}`, `WarnaBilah {Cyan, Amber, Merah}`.

### Sprite (dibuat dengan kode, cache satu kali, 9-irisan, 4 texel per satuan kanvas)
| Metode | Isi | Irisan (satuan) |
|---|---|---|
| `SpriteTombol(jenis, keadaan)` | tombol bersudut dipotong 5, garis 1,2, garis dalam, glow dalam, penanda sudut; Bahaya punya garis serong di pojok | 9 (Grafit/Utama), 15 (Bahaya) |
| `SpritePanel(jenis)` | Kaca (isi gelap, tepi cyan, penanda sudut amber), Grafit, Tooltip (tepi cyan, sudut amber), BilahJudul (potong kiri-kanan atas), Minimap (potong 11), Kartu | 8 sampai 17 |
| `SpriteKartu(keadaan)`, `SpriteKartuKhas(keadaan)` | kartu ikon tombol bangun (khas = tepi amber) | 9 |
| `SpriteLandasBilah()`, `SpriteIsiBilah(warna)`, `SpriteSerong()` | bilah progres: landasan, isi bergradien, garis serong tile | 6, 4 |
| `SpriteCahaya(warna)` | cahaya lembut meluruh 10 satuan keluar dari tepi | 10 |
| `SpriteSudut()` | penanda sudut L 16x16 (sudut kiri-atas; balik dengan skala -1) | tanpa |

Menyatakan ukuran: tombol atau panel lebih kecil dari 2x irisan dipadatkan (Unity mengecilkan irisan), jadi tombol minimal ±30 satuan tinggi agar sudutnya utuh.

### Huruf dan ikon
- `Huruf(Bobot)` mengembalikan `Font` Rajdhani (cadangan: huruf bawaan Unity). `UiBantu.FontBawaan` kini = Rajdhani Medium, jadi semua `UiBantu.Label` otomatis berhuruf Rajdhani.
- `IkonBahan("pangan"|"kayu"|"emas"|"batu"|"minyak"|"uranium")`: 128x128 dari papan gaya (bingkai segi delapan, latar transparan di pojok).
- `IkonBangunan(kunciData)`: `rumah`, `barak`, `bengkel`, `menara`, `tembok` dari mockup HUD (128x128), semua bangunan khas (landmark) satu ikon `bangunan-khas`, `balai_kota` ikon garis cyan prosedural; selain itu `null` (panggil kembali dengan huruf bingkai).
- `IkonPenduduk()` (dua orang, putih; warnai lewat `Image.color`), `IkonGembok()` (putih), `IkonBalaiKota()`.

### Pembangun siap pakai
- `Panel(rt, jenis = Kaca, terimaKlik = false)`: pasang sprite panel pada RectTransform (menambah `Image`). `BuatPanel(induk, nama, ukuran, jenis, terimaKlik = true)`: anak baru jangkar tengah.
- `Label(induk, nama, ukuran, bobot, warna?, rata)`: `Text` Rajdhani tanpa garis tepi. `GayaiLabel(teks, bobot, warna, ukuran?, hilangkanGaris)` untuk label milik modul lain.
- `Judul(induk, teks, ukuran = 34, garisAmber = true)`: kapital, emas pucat, garis amber bertakik di anak `GarisJudul`.
- `Tombol(induk, teks, jenis, ukuran, klik, nama = "Tombol", hurufUkuran = 0)`: tombol empat keadaan (Button SpriteSwap + `TombolFuturistik`). Huruf otomatis 24/20/17 menurut tinggi. Teks tidak diubah ke kapital (kirim kapital bila ingin).
- `TerapkanTombol(button, jenis)`: gayai Button yang sudah ada (aman diulang). `TombolFuturistik.Saat` = keadaan tampilan, `TombolFuturistik.WarnaTeksUntuk(jenis, keadaan)`.
- `PasangSudut(rt, warna, ukuran = 14, jarak = 0)`: empat penanda sudut L. `GlowTipis(rt, warna)`: cahaya di belakang elemen. `Pembatas(induk)`: garis cyan, berlian tengah, takik amber.
- `Tooltip(induk)` mengembalikan `TooltipGaya` (`Akar`, `Isi`, `LebarMaks`, `Isikan(teks)` = ukuran panel; baris pertama menjadi judul amber pucat bila ada `\n`). Atur `Akar.anchoredPosition` lalu `Akar.gameObject.SetActive(true)`. `FormatTooltip(teks)` untuk teks rich-text.
- `BilahProgres(induk, nama, nilai, warna, teks?)` mengembalikan `BilahGaya` (`Nilai` 0..1, `Teks`, `Akar`, `Isi`).
- `Penuhi(rt, lahir = 0)` meregangkan RectTransform memenuhi induk.

## HUD, panel bangun, minimap, menu jeda (25 Desember 2026)

### Yang jadi
- **Bilah atas** (`Hud.cs`): enam chip bahan (ikon dari papan gaya + nama kecil + angka Rajdhani), chip penduduk, pemisah tegak cyan, ringkasan pilihan ("Dipilih 5: 5 Warga"), baris status amber dan baris petunjuk tombol redup; latar panel kaca bersudut dipotong. Tiga tombol kanan atas (Peta, Suara, Menu) bergaya tombol grafit empat keadaan. Perilaku tetap (membungkus baris di layar sempit, tombol Peta konfirmasi "Yakin?", kilat putih, tooltip `PetunjukHud` kini bergaya).
- **Panel bangun** (`PanelBangun.cs`, dipasang `Utama.cs`): bingkai kaca dengan bilah judul ("MENU BANGUN // PERINTAH", "BALAI KOTA // PERINTAH"), kartu ikon + nama + biaya, keadaan redup, gembok, biaya kurang merah, bilah progres untuk bangun/latih, kartu "Bangunan khas" bertepi amber, tooltip bergaya di atas bingkai. Biaya panjang kini membungkus dua baris (sebelumnya melimpah ke kartu sebelah).
- **Minimap**: bingkai bergaya (persegi sudut dipotong, penanda sudut amber, tombol zoom +/-) di sekeliling minimap arena; di medan Jatim `BuatMinimapJatim` masih kosong (milik paket B), bingkai otomatis ikut bila `Minimap` diisi.
- **Menu jeda** (`Inti/MenuJeda.cs`): panel kaca, judul "JEDA" bergaris amber, Lanjut (cyan), Ganti layar penuh/jendela (grafit), Keluar dari game (merah), petunjuk Esc / F10; masuk dengan fade dan skala (waktu tak berskala). Tombol "Menu" kecil di layar tanpa HUD tetap ada (peta kampanye).
- Ikon bahan dan bangunan dipotong dari gambar referensi (ikon bahan PNG referensi belum layak, jadi dipakai potongan papan gaya); huruf Rajdhani (OFL).

### Yang sengaja tidak dibuat
Tab Intelijen/Logistik/Pohon Teknologi, "Combat Requisition", dan penghitung ikon orang di sebelah ringkasan pilihan (tidak ada di game).

### Perubahan uji
- `UjiHud`: ukuran huruf `InfoBantuan` 14 (bukan 13) dan warna `BarisStatus` = `Hud.WarnaStatus`; lebar bilah pada kanvas sempit dihitung dari `Bilah.offsetMax` (tiga tombol kanan atas menyisakan lebih dari 190).
- Baru: `Tests/Tampilan/TangkapanUi.cs` ([Explicit], kategori Tangkapan) membuat `docs/grafis/ui-hud-kosong.png`, `ui-hud-warga.png`, `ui-hud-balai.png`, `ui-menu-jeda.png` (1600x900). Jalankan dengan `--filter TangkapanUi`.

### Hasil uji (cabang, sesudah gabung origin/main `0d56c1b`)
- Kompilasi bersih. EditMode penuh: 79/79 lulus.
- PlayMode penuh: 309 total, 306 lulus, 0 gagal, 3 dilewati (tiga tangkapan layar [Explicit]).

### Risiko dan sisa pekerjaan
- Bingkai minimap Jatim belum diuji dengan isi minimap paket B; `Hud.cs` dan `HudGrafik.cs` juga disentuh paket B (hanya `BuatMinimapJatim`): gabungkan UI-1 sesudah B atau selesaikan konflik di `BuatMinimap`.
- `LayarAkhir` (paket D) belum memakai `DialogHasil` (paket UI-2); uji PlayMode mencari teks dan anak `LayarAkhir/MainLagi`, ubah bersamaan.
- Tangkapan 2560x1080 dan 1000x640 belum dibuat; susunan sudah diuji lewat `Hud.Susun` pada ukuran kanvas lain.
- Ikon bangunan khas semuanya satu ikon yang sama; ikon bahan menunggu PNG referensi baru dari pemilik.
- Teks kartu bangun dengan biaya sangat panjang mengecil sampai huruf 8 (terbaca tipis).
