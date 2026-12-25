using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Angka dan daftar bersama (padanan skrip/inti/data.gd). Modul membaca dari sini; jangan menyalin angkanya.
    /// Semua angka SAMA PERSIS dengan Godot. Kolom yang di Godot opsional (d.get / d.has) di sini bernilai
    /// bawaan: Serang = 0 berarti "tidak punya serang" (padanan d.has("serang") adalah d.PunyaSerang).
    /// </summary>
    public sealed class DataUnit
    {
        public string Kunci;
        public string Nama;
        public float Hp;
        public float Laju;        // m/detik
        public float Serang;      // luka per pukulan
        public float Jangkauan;
        public float Jeda;        // detik antar pukulan
        public IReadOnlyDictionary<string, int> Biaya;
        public float Waktu;       // detik latih
        public int Pop;
        public string Asal;       // jenis bangunan pelatih; "" = tidak bisa dilatih (pahlawan)
        public int Zaman;
        public float KaliBangunan = 1f; // Godot: d.get("kali_bangunan", 1.0); hanya meriam (3.0)
        public bool Pahlawan;     // Godot: d.get("pahlawan", false)
    }

    public sealed class DataBangunan
    {
        public string Kunci;
        public string Nama;
        public float Hp;
        public float Ukuran;      // sisi alas (meter)
        public IReadOnlyDictionary<string, int> Biaya;
        public float Waktu;
        public int Pop;           // tambahan batas penduduk
        public int Zaman;         // zaman minimal untuk membangun
        public bool Landmark;     // Godot: d.get("landmark", false)
        public int NaikKe;        // zaman yang dicapai begitu rampung (landmark); 0 = tidak ada
        public IReadOnlyDictionary<string, float> Bonus = Data.KosongF;  // pengali di Tim
        public IReadOnlyDictionary<string, float> Hasil = Data.KosongF;  // bahan per detik
        public float Serang;      // menara jaga; 0 = tidak menyerang
        public float Jangkauan;
        public float Jeda;
        public bool PunyaSerang => Serang > 0f;  // padanan d.has("serang")
    }

    public sealed class DataRiset
    {
        public string Kunci;
        public string Nama;
        public int Zaman;
        public IReadOnlyDictionary<string, int> Biaya;
        public float Waktu;
        public IReadOnlyDictionary<string, float> Bonus = Data.KosongF;
        public IReadOnlyDictionary<string, float> Hasil = Data.KosongF;
    }

    public sealed class DataNuklir
    {
        public IReadOnlyDictionary<string, int> Biaya;
        public float Jeda;        // detik antar peluncuran
        public float Jatuh;       // detik peringatan sebelum jatuh
        public float Radius;
        public float Luka;
    }

    public sealed class DataKhas
    {
        public string Nama;
        public string Info;
        /// <summary>
        /// Jenis efek: "pangan" | "emas" | "kayu" | "batu" (laju bahan per detik = Nilai), "pulih" (unit pulih Nilai hp/detik),
        /// "amuk" (serangan naik begitu ada bangunan rusak parah), "pasukan" (prajurit tangguh datang berkala),
        /// "perkuat" (unit baru lebih cepat dan tahan). Kosong = hanya teks.
        /// </summary>
        public string Jenis = "";
        public float Nilai;
    }

    public sealed class DataDaerah
    {
        public string Kunci;
        public string Nama;
        public string Komoditas;
        public string Cerita;
        public IReadOnlyDictionary<string, float> Bonus;   // kunci pengubah Tim (pengali)
        public Color Warna;
        public IReadOnlyList<string> Tetangga;
        public int Minyak;
        public int Tingkat;
        public IReadOnlyDictionary<string, int> Bekal;
        public DataKhas Khas;
        public IReadOnlyList<string> Syarat = Data.KosongS;  // Godot: d.get("syarat", [])
        public bool PunyaSyarat => Syarat.Count > 0;         // padanan d.has("syarat")
    }

    public static class Data
    {
        internal static readonly IReadOnlyDictionary<string, float> KosongF = new Dictionary<string, float>();
        internal static readonly IReadOnlyDictionary<string, int> KosongI = new Dictionary<string, int>();
        internal static readonly IReadOnlyList<string> KosongS = new string[0];

        private static Dictionary<string, int> B(params (string, int)[] isi)
        {
            var d = new Dictionary<string, int>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        private static Dictionary<string, float> F(params (string, float)[] isi)
        {
            var d = new Dictionary<string, float>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        public static readonly string[] Bahan = { "pangan", "kayu", "emas", "batu", "minyak", "uranium" };

        /// <summary>waktu = detik latih; laju = m/detik; serang = luka per pukulan; jeda = detik antar pukulan.</summary>
        public static readonly Katalog<DataUnit> Unit = new Katalog<DataUnit>()
            .Tambah("warga", new DataUnit { Kunci = "warga", Nama = "Warga", Hp = 40, Laju = 5.5f, Serang = 3, Jangkauan = 1.0f, Jeda = 1.5f, Biaya = B(("pangan", 50)), Waktu = 12, Pop = 1, Asal = "balai_kota", Zaman = 1 })
            .Tambah("prajurit", new DataUnit { Kunci = "prajurit", Nama = "Prajurit", Hp = 90, Laju = 6.0f, Serang = 10, Jangkauan = 1.2f, Jeda = 1.2f, Biaya = B(("pangan", 60), ("emas", 20)), Waktu = 15, Pop = 1, Asal = "barak", Zaman = 1 })
            .Tambah("penembak", new DataUnit { Kunci = "penembak", Nama = "Penembak", Hp = 60, Laju = 5.5f, Serang = 9, Jangkauan = 10.0f, Jeda = 1.4f, Biaya = B(("pangan", 40), ("kayu", 40)), Waktu = 16, Pop = 1, Asal = "barak", Zaman = 2 })
            .Tambah("tank", new DataUnit { Kunci = "tank", Nama = "Tank", Hp = 320, Laju = 5.0f, Serang = 35, Jangkauan = 11.0f, Jeda = 2.5f, Biaya = B(("emas", 150), ("minyak", 100)), Waktu = 30, Pop = 3, Asal = "bengkel", Zaman = 3 })
            .Tambah("meriam", new DataUnit { Kunci = "meriam", Nama = "Meriam Kepung", Hp = 110, Laju = 3.5f, Serang = 70, Jangkauan = 18.0f, Jeda = 5.0f, Biaya = B(("kayu", 120), ("emas", 100)), Waktu = 30, Pop = 2, Asal = "bengkel", Zaman = 3, KaliBangunan = 3.0f })
            // Pahlawan: asal "" supaya tidak bisa dilatih; muncul lewat modul peradaban.
            .Tambah("roziq", new DataUnit { Kunci = "roziq", Nama = "Roziq", Hp = 500, Laju = 6.5f, Serang = 25, Jangkauan = 1.6f, Jeda = 1.0f, Biaya = B(), Waktu = 0, Pop = 0, Asal = "", Zaman = 1, Pahlawan = true })
            .Tambah("gajah_mada", new DataUnit { Kunci = "gajah_mada", Nama = "Gajah Mada", Hp = 700, Laju = 5.5f, Serang = 30, Jangkauan = 1.6f, Jeda = 1.2f, Biaya = B(), Waktu = 0, Pop = 0, Asal = "", Zaman = 1, Pahlawan = true });

        /// <summary>ukuran = sisi alas (meter); pop = tambahan batas penduduk.</summary>
        public static readonly Katalog<DataBangunan> Bangunan = new Katalog<DataBangunan>()
            .Tambah("balai_kota", new DataBangunan { Kunci = "balai_kota", Nama = "Balai Kota", Hp = 1500, Ukuran = 6.0f, Biaya = B(("kayu", 300), ("batu", 200)), Waktu = 60, Pop = 10, Zaman = 1 })
            .Tambah("rumah", new DataBangunan { Kunci = "rumah", Nama = "Rumah", Hp = 300, Ukuran = 3.0f, Biaya = B(("kayu", 50)), Waktu = 12, Pop = 10, Zaman = 1 })
            .Tambah("barak", new DataBangunan { Kunci = "barak", Nama = "Barak", Hp = 800, Ukuran = 5.0f, Biaya = B(("kayu", 150)), Waktu = 30, Pop = 0, Zaman = 1 })
            .Tambah("bengkel", new DataBangunan { Kunci = "bengkel", Nama = "Bengkel Perang", Hp = 900, Ukuran = 5.0f, Biaya = B(("kayu", 200), ("batu", 100)), Waktu = 40, Pop = 0, Zaman = 3 })
            .Tambah("tembok", new DataBangunan { Kunci = "tembok", Nama = "Tembok", Hp = 600, Ukuran = 2.0f, Biaya = B(("batu", 20)), Waktu = 6, Pop = 0, Zaman = 1 })
            .Tambah("menara", new DataBangunan { Kunci = "menara", Nama = "Menara Jaga", Hp = 700, Ukuran = 3.0f, Biaya = B(("batu", 120)), Waktu = 30, Pop = 0, Zaman = 2, Serang = 12, Jangkauan = 14.0f, Jeda = 1.5f })
            // Landmark: "Zaman" = syarat membangun, "NaikKe" = zaman yang dicapai begitu rampung.
            // "Bonus" pengali di Tim; "Hasil" bahan per detik. Tidak untuk menu bangun biasa.
            .Tambah("alun_alun", new DataBangunan { Kunci = "alun_alun", Nama = "Alun-Alun Kadipaten", Hp = 2000, Ukuran = 6.0f, Biaya = B(("pangan", 400), ("emas", 200)), Waktu = 60, Pop = 0, Zaman = 1, Landmark = true, NaikKe = 2, Bonus = F(("kumpul", 1.15f)) })
            .Tambah("padepokan", new DataBangunan { Kunci = "padepokan", Nama = "Padepokan Joko Tingkir", Hp = 2000, Ukuran = 6.0f, Biaya = B(("pangan", 400), ("emas", 200)), Waktu = 60, Pop = 0, Zaman = 1, Landmark = true, NaikKe = 2, Bonus = F(("latih", 1.2f)) })
            .Tambah("pelabuhan_industri", new DataBangunan { Kunci = "pelabuhan_industri", Nama = "Pelabuhan Industri", Hp = 2500, Ukuran = 6.0f, Biaya = B(("pangan", 600), ("emas", 400), ("batu", 200)), Waktu = 90, Pop = 0, Zaman = 2, Landmark = true, NaikKe = 3, Bonus = F(("biaya_bangunan", 0.85f)) })
            .Tambah("pabrik_baja", new DataBangunan { Kunci = "pabrik_baja", Nama = "Pabrik Baja", Hp = 2500, Ukuran = 6.0f, Biaya = B(("pangan", 600), ("emas", 400), ("batu", 200)), Waktu = 90, Pop = 0, Zaman = 2, Landmark = true, NaikKe = 3, Bonus = F(("serang", 1.15f)) })
            .Tambah("reaktor", new DataBangunan { Kunci = "reaktor", Nama = "Reaktor Nusantara", Hp = 3000, Ukuran = 7.0f, Biaya = B(("pangan", 800), ("emas", 600), ("minyak", 300)), Waktu = 120, Pop = 0, Zaman = 3, Landmark = true, NaikKe = 4, Hasil = F(("uranium", 0.5f)) })
            .Tambah("benteng_angkasa", new DataBangunan { Kunci = "benteng_angkasa", Nama = "Benteng Angkasa", Hp = 4000, Ukuran = 7.0f, Biaya = B(("pangan", 800), ("emas", 600), ("minyak", 300)), Waktu = 120, Pop = 0, Zaman = 3, Landmark = true, NaikKe = 4, Bonus = F(("hp_bangunan", 1.25f)) });

        public static readonly string[] Zaman = { "Zaman Rintisan", "Zaman Kadipaten", "Zaman Mesin", "Zaman Nuklir" };

        /// <summary>Riset mandiri di balai kota atau landmark; waktu dalam detik.</summary>
        public static readonly Katalog<DataRiset> Riset = new Katalog<DataRiset>()
            .Tambah("irigasi", new DataRiset { Kunci = "irigasi", Nama = "Irigasi Bengawan", Zaman = 1, Biaya = B(("pangan", 100), ("kayu", 100)), Waktu = 30, Bonus = F(("kumpul", 1.15f)) })
            .Tambah("latihan", new DataRiset { Kunci = "latihan", Nama = "Latihan Laskar", Zaman = 1, Biaya = B(("pangan", 150), ("emas", 50)), Waktu = 30, Bonus = F(("latih", 1.2f)) })
            .Tambah("baja", new DataRiset { Kunci = "baja", Nama = "Senjata Baja", Zaman = 2, Biaya = B(("pangan", 150), ("emas", 150)), Waktu = 45, Bonus = F(("serang", 1.15f)) })
            .Tambah("beton", new DataRiset { Kunci = "beton", Nama = "Beton Bertulang", Zaman = 2, Biaya = B(("kayu", 200), ("batu", 100)), Waktu = 45, Bonus = F(("hp_bangunan", 1.2f)) })
            .Tambah("medis", new DataRiset { Kunci = "medis", Nama = "Tim Medis", Zaman = 2, Biaya = B(("pangan", 200), ("emas", 100)), Waktu = 40, Bonus = F(("pulih", 1.5f)) })
            .Tambah("kilang", new DataRiset { Kunci = "kilang", Nama = "Kilang Minyak", Zaman = 3, Biaya = B(("emas", 250), ("batu", 150)), Waktu = 50, Bonus = F(("biaya_minyak", 0.85f)) })
            .Tambah("prefab", new DataRiset { Kunci = "prefab", Nama = "Bangunan Pracetak", Zaman = 3, Biaya = B(("kayu", 300), ("emas", 200)), Waktu = 50, Bonus = F(("biaya_bangunan", 0.85f)) })
            .Tambah("nuklir", new DataRiset { Kunci = "nuklir", Nama = "Program Nuklir", Zaman = 4, Biaya = B(("emas", 500), ("minyak", 200)), Waktu = 90, Hasil = F(("uranium", 0.4f)) });

        /// <summary>Rudal nuklir: jeda antar peluncuran dan lama peringatan sebelum jatuh (detik).</summary>
        public static readonly DataNuklir Nuklir = new DataNuklir { Biaya = B(("uranium", 100), ("emas", 200)), Jeda = 240.0f, Jatuh = 10.0f, Radius = 14.0f, Luka = 1200.0f };

        public const int PopMaks = 100;

        /// <summary>Bonus = kunci pengubah di Tim (pengali); komoditas berlaku selama daerahnya dikuasai.</summary>
        public static readonly Katalog<DataDaerah> Daerah = new Katalog<DataDaerah>()
            .Tambah("lamongan", new DataDaerah { Kunci = "lamongan", Nama = "Lamongan", Komoditas = "Lele dan bandeng", Cerita = "Joko Tingkir", Bonus = F(("latih", 1.25f)), Warna = new Color(0.1f, 0.55f, 0.3f), Tetangga = new[] { "tuban", "gresik", "bojonegoro", "jombang", "mojokerto" }, Minyak = 0, Tingkat = 0, Bekal = B(), Khas = new DataKhas { Nama = "Tambak Lele", Info = "Tambak menghasilkan pangan terus-menerus." } })
            .Tambah("tuban", new DataDaerah { Kunci = "tuban", Nama = "Tuban", Komoditas = "Siwalan", Cerita = "Ranggalawe", Bonus = F(("pulih", 2.0f)), Warna = new Color(0.15f, 0.35f, 0.75f), Tetangga = new[] { "lamongan", "bojonegoro" }, Minyak = 600, Tingkat = 1, Bekal = B(("pangan", 100), ("kayu", 50)), Khas = new DataKhas { Nama = "Amuk Ranggalawe", Info = "Begitu bangunannya rusak parah, serangan naik 30%." } })
            .Tambah("gresik", new DataDaerah { Kunci = "gresik", Nama = "Gresik", Komoditas = "Semen", Cerita = "Nyai Ageng Pinatih", Bonus = F(("hp_bangunan", 1.3f)), Warna = new Color(0.75f, 0.65f, 0.15f), Tetangga = new[] { "lamongan", "mojokerto" }, Minyak = 600, Tingkat = 2, Bekal = B(("batu", 150), ("emas", 50)), Khas = new DataKhas { Nama = "Bandar Dagang", Info = "Pelabuhan dagang menghasilkan emas terus-menerus." } })
            .Tambah("bojonegoro", new DataDaerah { Kunci = "bojonegoro", Nama = "Bojonegoro", Komoditas = "Jati", Cerita = "Angling Dharma", Bonus = F(("biaya_bangunan", 0.8f)), Warna = new Color(0.5f, 0.3f, 0.12f), Tetangga = new[] { "lamongan", "tuban", "jombang" }, Minyak = 2000, Tingkat = 3, Bekal = B(("kayu", 150), ("minyak", 100)), Khas = new DataKhas { Nama = "Aji Angling Dharma", Info = "Pasukan memulihkan diri perlahan." } })
            .Tambah("jombang", new DataDaerah { Kunci = "jombang", Nama = "Jombang", Komoditas = "Tebu", Cerita = "Kebo Kicak", Bonus = F(("biaya_minyak", 0.75f)), Warna = new Color(0.35f, 0.65f, 0.2f), Tetangga = new[] { "lamongan", "bojonegoro", "mojokerto" }, Minyak = 800, Tingkat = 4, Bekal = B(("pangan", 200)), Khas = new DataKhas { Nama = "Seruduk Kebo Kicak", Info = "Pasukan lebih cepat dan lebih tahan." } })
            .Tambah("mojokerto", new DataDaerah { Kunci = "mojokerto", Nama = "Mojokerto", Komoditas = "Cor kuningan", Cerita = "Majapahit dan Gajah Mada", Bonus = F(("serang", 1.2f)), Warna = new Color(0.7f, 0.15f, 0.1f), Tetangga = new[] { "lamongan", "gresik", "jombang" }, Minyak = 1000, Tingkat = 5, Bekal = B(("emas", 200)), Khas = new DataKhas { Nama = "Sumpah Palapa", Info = "Pasukan Bhayangkara datang berkala." }, Syarat = new[] { "tuban", "gresik", "bojonegoro", "jombang" } });
    }

    /// <summary>
    /// Kamus berurutan (urutan penambahan terjaga) untuk tabel data. Godot: Dictionary literal
    /// yang iterasinya mengikuti urutan tulis; urutan itu dipakai menu, jadi dipertahankan.
    /// </summary>
    public sealed class Katalog<T> : IEnumerable<KeyValuePair<string, T>>
    {
        private readonly List<string> _kunci = new List<string>();
        private readonly Dictionary<string, T> _isi = new Dictionary<string, T>();

        /// <summary>Kunci menurut urutan tulis (jangan diubah isinya).</summary>
        public IReadOnlyList<string> Kunci => _kunci;
        public int Jumlah => _kunci.Count;

        public T this[string kunci] => _isi[kunci];

        public bool Ada(string kunci) => _isi.ContainsKey(kunci);

        public bool CobaAmbil(string kunci, out T nilai) => _isi.TryGetValue(kunci, out nilai);

        internal Katalog<T> Tambah(string kunci, T nilai)
        {
            _kunci.Add(kunci);
            _isi.Add(kunci, nilai);
            return this;
        }

        public IEnumerator<KeyValuePair<string, T>> GetEnumerator()
        {
            for (int i = 0; i < _kunci.Count; i++)
                yield return new KeyValuePair<string, T>(_kunci[i], _isi[_kunci[i]]);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
