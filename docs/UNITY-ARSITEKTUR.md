# Arsitektur Unity (kontrak fondasi)

Dokumen kontrak untuk semua agent yang membangun di atas fondasi (cabang `unity-fondasi`). Padanan Godot: `docs/arsitektur.md`. Perilaku dan angka mengikuti Godot; nama `snake_case` Godot menjadi `PascalCase` Indonesia yang sama. Diperbarui seiring kemajuan (lihat `docs/status-unity/fondasi.md`).

## Peta berkas (proyek `unity/AsSiyadah/`)

| Berkas | Isi |
|---|---|
| `Assets/Scripts/AsSiyadah.asmdef` | SATU rakitan runtime `AsSiyadah` untuk seluruh `Assets/Scripts/**` (agent lain: taruh kode di subfolder sendiri, tanpa asmdef baru kecuali sudah disepakati; agent suara memakai `AsSiyadah.Suara` yang mereferensikan `AsSiyadah`). Referensi: Input System, uGUI, TextMeshPro, URP. Perlu paket lain? tambah satu baris di `references`. |
| `Assets/Scripts/Inti/` (namespace `AsSiyadah.Inti`) | `Data`, `Sesi`, `Tim`, `Entitas`, `Unit`, `Bangunan`, `SumberDaya`, `Tugas`, `Dunia`, `Peta`, `Modul`, `PenemuModul`, `MetaKamus`, `DaftarAman`, `Geo`, `Primitif`, `UiBantu`, `Layar` |
| `Assets/Scripts/` (namespace `AsSiyadah`) | `Utama` (pembangun pertempuran), `KameraRts`, `Pilihan`, `PemicuKampanye` + `IPenyusunKampanye` |
| `Assets/Scripts/Editor/` | `PembuatAdegan` (membuat ulang adegan + Build Settings + pengaturan proyek) |
| `Assets/Scenes/` | `Kampanye.unity` (indeks 0 Build Settings), `Utama.unity` (indeks 1). Hanya berisi satu GameObject pemicu; dunia dibangun dari kode |
| `Assets/Tests/Inti/` | uji PlayMode (`UjiTahap1`, `UjiModul`) dan `PermainanUji` (bantuan uji, boleh dipakai agent lain) |

## Pemetaan Godot -> Unity

| Godot | Unity |
|---|---|
| `Node3D` / skrip | `MonoBehaviour` pada `GameObject` |
| sinyal | `event Action<...>` (`Entitas.Mati`, `Bangunan.Rampung`, `Dunia.EntitasDitambah/EntitasHilang/Pesan/Selesai`, `Tim.Berubah`, `SumberDaya.Habis`). Memancarkan dari luar kelas: `Tim.PancarkanBerubah()`, `Dunia.KirimPesan(teks)`, `Dunia.Akhiri(menang)` |
| `meta` | `entitas.Meta` (`MetaKamus`): `Meta.Angka("siap_pada", 0f)`, `Meta.Atur("siap_pada", nilai)`, `Meta.Ambil<T>(k)`, `Meta.Ada(k)` |
| `Array` hidup yang berubah saat dilintasi | `DaftarAman<T>` (aman di-foreach walau entitas hilang di tengah) |
| `Dictionary` data | tipe kuat: `Data.Unit["warga"].Hp`, `Data.Bangunan[j].Biaya`, `Data.Riset`, `Data.Daerah`, `Data.Nuklir`, `Data.Bahan`, `Data.Zaman`, `Data.PopMaks`. Katalog berurutan seperti Godot (`.Kunci` untuk urutan). Kolom opsional: `Pahlawan`, `Landmark`, `NaikKe`, `Bonus`, `Hasil`, `KaliBangunan` (bawaan 1), `Serang>0` = `PunyaSerang` (padanan `d.has("serang")`), `Syarat`/`PunyaSyarat` |
| `_physics_process` | `FixedUpdate` (60 Hz, `Time.fixedDeltaTime = 1/60`). Unit dilangkahkan oleh `Dunia.FixedUpdate` (urutan eksekusi -100, lebih dulu dari modul) lewat `Unit.Langkah(dt)`; modul memakai `FixedUpdate` biasa |
| `_process` | `Update` |
| `Timer` / `create_timer` | coroutine atau penghitung waktu |
| `CanvasLayer` / `Control` | uGUI: `Modul.Ui` / `Dunia.UiAkar` (RectTransform) |
| `get_tree().change_scene_to_file` | `Sesi.KeKampanye()` / `Sesi.KePertempuran()` |
| `get_tree().paused = true` | `Time.timeScale = 0` (UI tetap jalan; `Sesi.Ke...` mengembalikan ke 1) |

## Koordinat dan arah hadap

- Koordinat dunia SAMA dengan Godot: x, z (tanah), y atas. Peta 100x100 m, x dan z dari -50 sampai 50. Markas pemain di z = +36, lawan di z = -38. Tidak ada konversi angka.
- Unity kiri-tangan, Godot kanan-tangan; kita tidak mengubah koordinat (cermin tidak penting bagi permainan).
- Kamera di sisi +Z menghadap -Z (pemain di bawah layar). `KameraRts.Kamera` = `Camera` Unity; transform `KameraRts` = titik tanah yang dilihat (rig).
- **Depan Unit/model = +Z lokal** (`Quaternion.LookRotation`). Godot: depan = -Z. Pintu bangunan menghadap +Z (ke kamera awal, sama dengan Godot).
- Titik di tanah: `Vector3` (y diabaikan, unit y = 0; di atas tembok y = `Unit.TinggiTembok` = 2). Titik 2D tanah: `Vector2(x, z)`.
- `Rect` untuk alas/rintangan: `Rect(x, z, lebar, panjang)`, **`Rect.y` = sumbu Z dunia**. `Bangunan.Alas()`, `Peta.Rintangan`. `Rect.Contains` sama dengan `Rect2.has_point` (tepi kanan/bawah tidak termasuk). Bantuan: `Geo.Tumbuh` (grow), `Geo.Jepit` (clamp), `Geo.JarakKe`, `Geo.JarakDatar`, `Geo.Datar`.
- `Vector3.FORWARD` Godot = (0,0,-1); `Vector3.forward` Unity = (0,0,1). Waspada saat memindah rumus arah.
- Koordinat layar = piksel Unity, asal KIRI BAWAH (Godot kiri atas).
- Kanvas UI 1600x900 acuan, mode **Expand** (ultra lebar: kanvas melebar, jangkar tepi tidak terpotong). `UiBantu.SkalaKanvas` = piksel per satuan kanvas.

## Siklus pertempuran

`Utama` (komponen pada adegan `Utama.unity`) membangun di `Awake`: matahari, `Peta` (navmesh dipanggang sinkron, `Siap` langsung true), `KameraRts`, `Dunia`, kanvas UI + `EventSystem`, `Pilihan`, label `InfoBantuan`/`Status`, panel tombol bawah. Lalu (kecuali `Sesi.ModeUji`): balai kota pemain (0,0,36) dan lawan (0,0,-38), `PanggangSekarang()`, 5 warga tiap pihak (x = i*1.6-3.2, z = 30 / -32), lalu `PenemuModul.PasangSemua`. `Sesi.ModeUji = true` = 20 prajurit tanpa modul (uji tahap 1). Akses dari mana saja: `Utama.Saat`.

## Sistem modul (TANPA daftar pusat)

```csharp
using AsSiyadah.Inti;
namespace AsSiyadah.Ekonomi   // namespace bebas; JANGAN bernama persis "AsSiyadah.Modul"
{
    [UrutanModul(10)]                       // nama modul = nama kelas huruf kecil: "ekonomi"
    public sealed class Ekonomi : Modul     // atau [UrutanModul(10, Nama = "ekonomi")]
    {
        public override void Pasang()       // Dunia dan Ui sudah terisi; tak perlu base.Pasang()
        {
            Dunia.PenanganPerintah.Add(Perintah);
            Dunia.PenyediaAksi.Add(Aksi);
            // Dunia.Pemain.Berubah += Segarkan;   Ui = akar UI uGUI
        }
        void FixedUpdate() { /* Dunia.Waktu, Time.fixedDeltaTime */ }
    }
}
```

- Ditemukan lewat refleksi (kelas konkret turunan `Modul` + `[UrutanModul]`), dibuat sebagai anak `Utama`, satu GameObject per modul, dipasang menurut urutan. **Urutan Godot (`utama.gd DAFTAR`)**: ekonomi **10**, markas **20**, tempur **30**, lawan **40**, peradaban **50**, tampilan **60**, suara **70**. Pakai nilai ini (kelipatan 10 supaya ada ruang di antaranya).
- Nama bentrok: kelas dasar adalah `AsSiyadah.Inti.Modul`; jangan menamai namespace `AsSiyadah.Modul` (kelas `: Modul` akan salah terbaca sebagai namespace). Pakai `AsSiyadah.<Area>` atau tulis `: Inti.Modul`.
- `Awake` modul sudah melihat `Dunia` dan `Ui` (dibuat nonaktif lalu diaktifkan setelah dihubungkan). `Pasang()` dipanggil sekali setelah peta, tim, bangunan awal ada, urut dari modul terkecil.
- Modul lain: `Dunia.AmbilModul("tempur")` atau `Dunia.AmbilModul<Tempur>()` (null bila belum/tak ada; modul urutan lebih awal sudah terpasang).
- Modul uji: `[UrutanModul(1, Eksplisit = true)]` tidak ikut pemasangan otomatis (hanya `PenemuModul.PasangSemua(dunia, ui, induk, saring, termasukEksplisit: true)`).
- Modul memegang `Pilihan`/`Kamera` lewat `Dunia.Pilihan` / `Dunia.Kamera` (padanan `get_parent().pilihan/kamera`).

## Titik sambung

- **Klik kanan**: `Dunia.PenanganPerintah.Add((IReadOnlyList<Unit> terpilih, Vector3 titik) => bool)`. Yang pertama mengembalikan `true` menang; bila tak ada, `Tugas` dikosongkan dan unit berjalan berformasi (`Pilihan.PerintahKelompok`).
- **Tombol bawah**: `Dunia.PenyediaAksi.Add((IReadOnlyList<Entitas> terpilih, List<Aksi> hasil) => hasil.Add(new Aksi("Teks", () => ..., aktif, "info")))`. Dipanggil ±4 kali/detik; `hasil` dipakai ulang, jangan disimpan. Tombol dibuat ulang hanya bila jumlah berubah.
- **HUD lain**: tambahkan `RectTransform` anak ke `Ui` (uGUI). Pojok kiri atas y=0..36 (satuan kanvas) untuk baris bahan. Elemen yang tidak boleh menelan klik: `raycastTarget = false` (`UiBantu.Label` sudah begitu). `UiBantu.Label`, `UiBantu.Jangkar`, `UiBantu.FontBawaan` tersedia. Label bernama `InfoBantuan` dan `Status` ada di `Utama` (`Utama.Saat.Info/Status`); panel tombol: `Utama.Saat.PanelTombol`.
- **Pesan ke pemain**: `Dunia.KirimPesan("...")` (tampil 3 detik di `Status`).
- **Peristiwa**: `Dunia.EntitasDitambah`, `Dunia.EntitasHilang`, `Dunia.Selesai(bool pemainMenang)`, `Dunia.Akhiri(bool)`, `Dunia.Berakhir`. `Entitas.Mati`, `Bangunan.Rampung`, `Tim.Berubah`.
- **Waktu permainan**: `Dunia.Waktu` (detik, jumlah langkah tetap, berhenti saat `timeScale = 0`).

## Kelas inti (ringkas; baca sumbernya untuk detail)

- `Tim`: `Id`, `Nama`, `Warna`, `Stok` (`Dictionary<string,int>`), `Zaman`, `Teknologi` (`HashSet<string>`; Godot `teknologi[nama]=true` -> `Teknologi.Add`), `Pop`, `PopBatas`, `Pengubah`, `Kali(kunci)`, `GabungPengubah`, `BisaBayar`, `Bayar`, `Tambah`, event `Berubah` (+ `PancarkanBerubah()` bila mengubah `Stok/Pop` langsung). Konstanta `Tim.Pemain`=0, `Tim.Musuh`=1.
- **Kunci `Tim.Pengubah`** (`KunciPengubah.*`): `latih` (laju latih), `pulih`, `hp_bangunan`, `biaya_bangunan`, `biaya_minyak`, `serang`, `kumpul`. Modul yang memakai angkanya wajib mengalikan `tim.Kali(kunci)`.
- `Entitas`: `Jenis`, `Tim`, `Hp`, `HpMaks`, `Radius`, `Hidup`, `Terpilih`, `Meta`, `Posisi`, `Kena(luka)` (virtual; `Mati` lalu `Destroy` di akhir bingkai), `Pulihkan`, `JarakDari(titik)`, `Entitas.Sah(e)` (= `is_instance_valid && hidup`). Setelah `Destroy`, cek `e != null` (null palsu Unity).
- `Unit : Entitas`: `Berjalan`, `Tugas`, `DiAtas`, `LajuMaks`, `BeriTugas`, `PerintahJalan(titik)`, `Berhenti()`, `Tujuan()`, `Jangkauan()`, `Naik(tembok)`, `Turun()`, `Langkah(dt)` (dipanggil Dunia). Perilaku henti/macet/kembali sama dengan Godot (`JarakSampai` 0,25; `BatasMacet` 1; `JarakKembali` 0,9; `BatasDiam` 3).
- `Tugas`: `abstract bool Jalankan(Unit, float delta)`; false = selesai. (`TugasKumpul`, `TugasBangun`, `TugasNaik` dipindah agent lain.)
- `Bangunan : Entitas`: `Kemajuan`, `Ukuran`, `Selesai()`, `Bangun(porsi)`, `Alas()`, event `Rampung`.
- `SumberDaya`: `Bahan`, `Isi`, `Radius`, `Ambil(n)`, event `Habis`.
- `Dunia`: `Peta`, `Kamera`, `Pilihan`, `UiAkar`, `DaftarTim` (`Pemain`, `Musuh`), `DaftarUnit`, `DaftarBangunan`, `DaftarSumber` (`DaftarAman<T>`; Godot `dunia.unit/bangunan/sumber/tim`), `BuatUnit/BuatBangunan/BuatSumber` (titik jalan otomatis di-snap), `SemuaEntitas()` (daftar baru), `MusuhTerdekat(tim, titik, jarakMaks)` (tanpa alokasi). Modul menambahkan objek anak di `dunia.transform`.
- `Peta`: `Setengah` 50, `Rintangan` (`List<Rect>`), `TambahRintangan/HapusRintangan` (panggang ulang sekali di akhir bingkai; `PanggangSekarang()` untuk segera), `TitikJalan(v)`, `Siap`, event `NavmeshBerubah`.
- `KameraRts`: `Kamera`, `Jarak`, `GeserTepi`, `Yaw`, `OffsetGetar` (goyangan layar, atur tiap bingkai), `TitikTanah(layarPiksel)` (nullable), `KeLayar(titikDunia)`, `Zoom(+-1)`. Kunci: WASD/panah/tepi geser, Q/E putar, roda zoom (sudut 52, jarak 12-60).
- `Pilihan`: `Terpilih()`, `EntitasTerpilih()`, `UnitSemua`, `BangunanTerpilih`, `LepasSemua()`, `Pilih(awal, akhir, tambah)`, `PilihKotak`, `PerintahKanan(titikDunia|layar)`, `PerintahKelompok(titik)`. Klik di atas UI diabaikan. Esc = batal pilih.
- `Layar`: layar penuh bawaan; F11 / Alt+Enter bolak-balik.
- `Primitif`: bentuk/bahan sementara (kubus, kapsul, bola, silinder, kerucut(n), cincin(r), bidang; tanpa collider; warna lewat `MaterialPropertyBlock` di atas satu bahan URP Lit). Agent tampilan boleh mengganti visual `Unit/Bangunan/SumberDaya/Peta` (anak GameObject bernama `Badan`, `Dinding`, `Atap`, `Cincin`, `Visual`...); logika tidak bergantung pada visual.
- Kampanye: implementasikan `IPenyusunKampanye.Bangun(Transform akar, RectTransform ui)` di kelas konkret mana pun (ditemukan refleksi oleh `PemicuKampanye`); tanpa itu tampil penanda dengan tombol "Mulai pertempuran".

## Navigasi (keputusan)

NavMesh bawaan Unity (`UnityEngine.AI`) tanpa paket tambahan (`com.unity.ai.navigation` tidak ditambahkan): `NavMeshBuilder` memanggang dari sumber bangun (tanah = Box walkable; satu `ModifierBox` "Not Walkable" per rintangan, dibesarkan 0,06 m per sisi), agen tipe Humanoid bawaan (jari-jari 0,5, tinggi 2). Unit = `NavMeshAgent` (jalur + penghindaran RVO, prioritas jalan 40 / diam 60 = padanan 0,6 / 0,4 Godot; yang diam mengalah; `NavMesh.avoidancePredictionTime` 0,6). Aturan henti/macet/kembali (`Unit.Langkah`) dipindah persis dari Godot di atas agen itu. Alasannya: perilaku sama dengan Godot (yang juga NavigationAgent + RVO), tanpa alokasi per bingkai (diukur 0 byte/bingkai dengan 300 unit, 2,4 ms/bingkai), ratusan agen ditangani mesin. Rincian, hasil uji, dan kasus sudut: `docs/status-unity/fondasi.md`.

Aturan bagi pemakai: jangan menggerakkan `transform` unit langsung (agen yang memindahkan); pindahkan lewat `PerintahJalan`. Untuk memindahkan paksa (mis. spawn) pakai `NavMeshAgent.Warp`. Rintangan baru: `Dunia.BuatBangunan` sudah mendaftarkan alas; rintangan lain lewat `Peta.TambahRintangan(Rect)` (dipanggang ulang di akhir bingkai; `Peta.PanggangSekarang()` bila perlu segera). Unit yang terjebak di dalam rintangan baru dipindah otomatis ke titik jalan terdekat.

## Menguji

- Jalankan: `unity test unity/AsSiyadah --mode PlayMode` (Editor harus tertutup) atau, dengan Editor terbuka, `unity command test run --mode playmode --filter UjiTahap1 --async-tests true` lalu `unity command test status --detail failures`.
- `PermainanUji.Mulai(modeUji)` membangun `Utama` dengan `Time.captureFramerate = 60` (tiap bingkai = 1/60 detik, secepat mungkin). `Selesai()` membersihkan. Asmdef uji agent lain: salin `AsSiyadah.Tests.Inti.asmdef`, ganti nama, tambah referensi `AsSiyadah.Tests.Inti` bila ingin memakai `PermainanUji`.
- Seperti catatan Godot: penghindaran tidak selalu sama hasilnya; jalankan uji gerak beberapa kali setelah mengubah gerak.

## Hal yang berbeda dari Godot

- Navmesh bawaan Unity (bukan NavigationServer Godot): hasil penghindaran dan titik terdekat bisa beda beberapa sentimeter; tata letak pohon hutan memakai RNG .NET (jitter +-0,2 m tak identik).
- `Pilihan.Terpilih()` dan kawan-kawan mengembalikan daftar baru (aman disimpan); `PenyediaAksi` memakai daftar hasil yang dipakai ulang.
- Unit tidak memakai `Unit._physics_process` sendiri: `Dunia` melangkahkan semua unit dalam satu loop.
- Tampilan sementara dari primitif; bayangan matahari mengikuti pengaturan aset URP (jarak bayangan tidak diatur dari kode).
- `Pilihan` memakai piksel layar dikali `UiBantu.SkalaKanvas` untuk ambang seret/klik.
