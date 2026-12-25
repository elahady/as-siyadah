# Kontrak medan Jatim (paket P0)

Cabang `unity-medan-kontrak`. Spesifikasi: `docs/RENCANA-MEDAN-JATIM.md` bagian 2 dan 3. Paket A-G membangun di atas antarmuka ini. Arena lama tidak berubah perilakunya (semua cabang baru di balik `Sesi.Mode == Jatim`, `Dunia.Medan`, atau `Peta.Bentuk == Jatim`).

**Penyimpangan dari dokumen rencana: MENYIMPANG (kecil, lihat tiap butir bertanda MENYIMPANG).**

## Tanda tangan antarmuka

### `Inti/Sesi.cs`
```csharp
public enum ModeMedan { Arena = 0, Jatim = 1 }
public static ModeMedan Sesi.Mode;           // bawaan Arena; di-reset di Sesi.Setel()
```

### `Inti/Medan.cs` (statis murni, EditMode)
```csharp
public static class Medan {
  public const float Lebar = 2000f, Tinggi = 1103.3f, GeserX = 1000f, GeserZ = 551.65f;
  public static Vector3 DariPeta(Vector2 p);          // (p.x-1000, 0, 551.65-p.y)
  public static Vector2 KePeta(Vector3 w);
  public static Rect Batas { get; }                   // Rect(-1000,-551.65,2000,1103.3) (Rect.y = Z)
  public static bool Daratan(Vector3 w);
  public static string DaerahDi(Vector3 w);           // "" = laut / luar peta; grid 64x36 (tanpa memindai 38 poligon)
  public static Vector3 Pusat(string kunci);
  public static float Jari(string kunci);
  public static float JarakKeTepi(string kunci, Vector3 w);   // BERTANDA: + di dalam daerah, - di luar; tepi = semua cincin (termasuk lubang enklaf)
  public static readonly Vector3 SuramaduBangkalan, SuramaduSurabaya;
}
```
`GeometriPeta` (namespace `AsSiyadah.Kampanye`) mendapat: `const int GridX = 64, GridY = 36`, `string DaerahTitik(Vector2 petaXY)`, `float JarakKeTepi(string daerah, Vector2 petaXY)` (bertanda). API lain tidak diubah. `DaerahTitik` menyimpan segitiga isian per sel grid; lubang enklaf tidak punya segitiga sehingga kota di dalam lubang yang kena. Titik tepat di batas dua daerah jatuh ke daerah yang lebih awal menurut urutan abjad kunci.

Catatan: ujung Suramadu dibaca dari data pantai; keduanya terbukti di dalam `bangkalan`/`surabaya` (uji), celah ±13,4 m laut. Balai Lamongan sebenarnya di (-260,7; 295,65) (dokumen menulis -261, pembulatan).

### `Inti/Entitas.cs`
```csharp
public string Daerah = "";                 // "" = bukan penghuni
public Color? WarnaTampil;                 // null = Tim.Warna
public Color WarnaPakai => WarnaTampil ?? Tim.Warna;   // TAMBAHAN: dipakai Tampilan/HUD
public bool Kebal;                         // Kena kembali tanpa efek (tanpa Terluka, tanpa Mati)
public bool Dilepas { get; internal set; } // MENYIMPANG: properti dengan setter internal (bukan field publik); hanya Dunia.Lepas yang menyetel
public event Action<Entitas, float> Terluka;   // di Kena sesudah luka diterapkan (juga luka mematikan, sebelum Mati); tanpa alokasi
```

### `Inti/Dunia.cs`
```csharp
public Wilayah Wilayah;                    // null di arena
public bool Medan;                         // true bila medan Jatim. Di DALAM kelas Dunia nama "Medan" = bendera ini; panggil kelas statis dengan AsSiyadah.Inti.Medan
public event Action<Entitas, Tim> KepemilikanBerubah;   // (entitas yang sudah ber-Tim baru, Tim lama)
public void Lepas(Entitas e);
public bool AlihkanKepemilikan(Entitas e, Tim baru);
public Unit BuatUnit(string jenis, Tim pemilik, Vector3 titik, string daerah = "", Color? warna = null);
public Bangunan BuatBangunan(string jenis, Tim pemilik, Vector3 titik, bool sudahJadi = true, string daerah = "", bool rintanganSudahAda = false);
```
- `Lepas`: tanpa `Mati`; `Dilepas=true` dan `Hidup=false` SEBELUM `EntitasHilang`; membersihkan daftar, `Pop`, `PopBatas`, rintangan seperti `Hilang`; GameObject dihancurkan akhir bingkai; null/mati/sudah-dilepas diabaikan.
- `AlihkanKepemilikan`: mengembalikan false bila entitas null/mati/dilepas, tim null, atau tim sama. Unit: `Pop` lama-1/baru+1. Bangunan rampung: `PopBatas` lama dikurangi, baru ditambah (tutup `PopMaks`); bangunan belum rampung: batas pemilik BARU bertambah saat rampung. `WarnaTampil` dibersihkan. `Daerah`, darah (`HpMaks` TIDAK dihitung ulang dengan pengubah tim baru), dan rintangan NavMesh tidak berubah. Memancarkan `KepemilikanBerubah`.
- `EntitasHilang` kini juga dipancarkan untuk entitas dilepas; pelanggan wajib memeriksa `e.Dilepas`.
- `rintanganSudahAda=true`: alas tidak ditambahkan ke `Peta.Rintangan` (sudah terdaftar), tetapi tetap dicabut saat hilang.

### `Inti/Peta.cs`
```csharp
public ModeMedan Bentuk = ModeMedan.Arena;               // harus diatur sebelum Awake: pakai Buat
public static Peta Buat(Transform induk, ModeMedan mode);  // objek nonaktif -> atur -> aktifkan
public Rect BatasKamera { get; }                         // arena Rect(-50,-50,100,100); Jatim = Batas + 60 m
public bool AlasBebas(Rect alas, Tim tim);               // arena: dalam ±50 + tanpa rintangan; Jatim: dalam batas, 5 titik di daratan, tanpa rintangan
public void MulaiBatch(); public void AkhiriBatch(); public bool DalamBatch { get; }
public const float VoksJatim = 0.5f; public const int UbinJatim = 256; public const float PinggirPembaruan = 3f;
```
- `AlasBebas` belum memeriksa kepemilikan daerah dan tidak memeriksa sumber daya/unit (itu paket A/D dan modul Markas). Parameter `tim` disiapkan untuk itu.
- Batch: selama ada kelompok terbuka `LateUpdate` tidak memanggang; panggang eksplisit `PanggangSekarang()` tetap berjalan. Bersarang boleh.
- Jatim versi awal (P0): satu bidang tanah 2000 x 1103 (anak `Visual`) + NavMesh kotak datar seluruh `Medan.Batas`, voksel 0,5 / ubin 256, sinkron di `Awake`. Tiap pembaruan memanggang ulang SELURUH peta (hasil uji S1 awal: `UpdateNavMeshData` dengan batas lebih kecil mengganti isi dan menghapus tile di luar batas, jadi pembaruan per-wilayah butuh beberapa `NavMeshData`; urusan paket A). Panggang pertama + balai + modul ≈ 300 ms pada tanah datar. `Siap` = sudah dipanggang (titik uji asal dunia). Paket A mengganti semuanya (mesh daratan, async, indeks spasial); jangan bergantung pada konstanta voksel.

### `Inti/Wilayah.cs` (kerangka, tanpa aturan)
```csharp
public sealed class Wilayah {
  public const int Total = 38;
  public Wilayah(IEnumerable<string> awal = null);       // bawaan: isi Sesi.Dikuasai (Lamongan)
  public int Jumlah { get; }
  public IReadOnlyCollection<string> Dikuasai { get; }   // urutan direbut
  public bool Milik(string kunci);
  public bool Terkunci(string kunci);                    // hanya "mojokerto": terkunci selama ada daerah di Data.Daerah["mojokerto"].Syarat (36, termasuk Lamongan) yang belum milik pemain
  public void KemajuanSegel(out int terpenuhi, out int total);   // TAMBAHAN, untuk pesan "(n/36)"
  public bool Rebut(string kunci);                       // false bila tak dikenal / sudah milik; menambah ke Sesi.Dikuasai; memancarkan DaerahDirebut
  public event Action<string> DaerahDirebut;
}
```
`Rebut` tidak memeriksa `Terkunci` (paket D yang memutuskan). Kunci tak dikenal tidak pernah terkunci. Catatan: 36 syarat bos TERMASUK Lamongan (jadi "kuasai 36 daerah" = Lamongan + 35 lain; Kota Mojokerto tidak termasuk).

### `KameraRts`
`public Rect BatasGeser` (bawaan arena ±50, persis lama). `Utama` mengisinya dari `Peta.BatasKamera`. Zoom/sudut/farClip Jatim = paket B.

### `Utama`
- Bangun Peta lewat `Peta.Buat(transform, Sesi.Mode)`; `Dunia.Medan = (Sesi.Mode == Jatim)`; pada Jatim tim Musuh bernama "Penghuni Jawa Timur" (`Utama.WarnaPenghuni`), kamera awal di balai Lamongan (`Yaw 180`, `Jarak 40`).
- `BangunJatim()` (private): `Sesi.Dikuasai = ["lamongan"]`, `Dunia.Wilayah = new Wilayah()`, satu balai kota pemain di `Medan.Pusat("lamongan")` + 5 warga, lalu semua modul KECUALI `lawan` (`Utama.SaringJatim`). **MENYIMPANG dari "kosong dulu"**: balai + 5 warga pemain sudah dibuat supaya paket lain punya dunia yang bisa dijalankan; penghuni 37 daerah belum ada.
- `Sesi.ModeUji` + Jatim: 20 prajurit di sekitar Lamongan, tanpa modul.
- `PenemuModul.PasangSemua(..., saring)` sudah punya parameter `saring`: tidak diubah.

## Titik sambung yang disentuh (semuanya no-op di arena)
| Berkas | Perubahan |
|---|---|
| `Ekonomi.LetakkanSumber` | pada `Dunia.Medan` memanggil `LetakkanSumberJatim()` (KOSONG; paket E) |
| `ModulPeradaban.Pasang` | pada Jatim melewati bonus/teknologi lawan dan Gajah Mada |
| `ModulPeradaban.SelesaiPertempuran` | pada Jatim langsung keluar sesudah membersihkan rudal (tanpa `ProgresKampanye.Rebut`, tanpa "Kembali ke peta") |
| `ModulPeradaban.TempatKosong`, `Markas.TempatBoleh` | pada Jatim memakai `Peta.AlasBebas` (arena tetap batas ±50 + rintangan) |
| `Tempur.CekAkhir` | `Dilepas` diabaikan (bukan gugur); pada Jatim hanya tim Pemain yang bisa kalah |
| `Tempur.TampilkanAkhir` | pada Jatim tanpa tombol kampanye (varian teks "Jawa Timur dikuasai" = paket D) |
| `Markas.Hilang` | unit di tembok bangunan yang dilepas turun tanpa luka jatuh |
| `Markas` (baru: `Beralih`) | menanggapi `KepemilikanBerubah`: antrean latih dibatalkan dan biayanya kembali ke tim lama; penembak tim lama turun dari tembok |
| `ModulTampilan.Hilang` | `Dilepas`: tanpa mayat/ledak/puing |
| `ModulTampilan` (baru: `Beralih`) | memasang ulang model berwarna pemilik baru (tanpa bunyi "latih") |
| `ModulTampilan.Wujud/Mati`, `HudGrafik` | warna memakai `WarnaPakai` (`WarnaTampil ?? Tim.Warna`) |
| `ModulTampilan.GantiAlam` | pada Jatim memanggil `GantiAlamJatim()` (hanya warna latar; visual Peta tidak dibuang; paket G) |
| `Hud.BuatMinimap` | pada `Dunia.Medan` memanggil `BuatMinimapJatim()` (KOSONG; **Jatim sementara tanpa minimap**, `Minimap == null`; `LokalMinimap` aman terhadap null; paket B) |
| `KameraRts` | batas geser lewat `BatasGeser` |

## Aturan reset keadaan statis antar-uji (domain reload dimatikan)
- `Sesi.Setel()` mengembalikan `Mode = Arena` (selain `DaerahLawan`, `Dikuasai`, `ModeUji`). Semua harna uji (`PermainanUji`, `HarnaPertempuran`, `PermainanPeradaban`, dll.) memanggilnya saat mulai dan selesai.
- Uji Jatim: `PermainanUji.Mulai(modeUji, ModeMedan.Jatim)` atau `HarnaPertempuran.Mulai(modeUji, daerahLawan, dikuasai, ModeMedan.Jatim)` (parameter baru opsional, bawaan Arena). Jangan mengatur `Sesi.Mode` sendiri tanpa `Selesai()`/`Setel()` di `finally`/`TearDown`.
- `Wilayah.Rebut` menulis ke `Sesi.Dikuasai`: uji yang memakainya harus memanggil `Sesi.Setel()` sesudahnya.
- Cache `GeometriPeta` (grid, poligon) hanya data turunan konstanta, dibangun malas; aman dibagi antar-uji.
- Uji yang memuat adegan wajib membersihkan akar adegan aktif di `finally`; uji yang mengandaikan "tanpa modul X" harus menyaring modul.

## Risiko untuk paket lain
- Di dalam kelas `Dunia`, `Medan` adalah bendera `bool`; kelas statis `Medan` harus ditulis `AsSiyadah.Inti.Medan` di sana.
- Bake awal Jatim P0 sinkron di `Awake` (lihat log uji `[uji] bangun medan Jatim`): paket A wajib menggantinya (async + layar muat).
- `Peta.Siap` pada Jatim hanya "sudah dipanggang".
- `HpMaks` bangunan yang berpindah tidak dihitung ulang dengan pengubah tim baru.
- `Dunia.Lepas` hanya menangani Dunia dan pelanggan `EntitasHilang` yang ada; pelanggan baru wajib memeriksa `Dilepas`.
- Bonus pemain (`ModulPeradaban`) pada Jatim hanya dari `Sesi.Dikuasai` saat `Pasang`; bonus daerah yang direbut kemudian = paket D.
