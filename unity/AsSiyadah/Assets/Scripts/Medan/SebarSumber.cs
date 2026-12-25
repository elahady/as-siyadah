using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Ekonomi
{
    /// <summary>Satu titik sumber bahan di medan Jatim (data murni; GameObject baru dibuat saat daerahnya diaktifkan).</summary>
    public readonly struct TitikSumber
    {
        public readonly string Daerah;
        public readonly string Bahan;
        public readonly Vector3 Posisi;
        public readonly int Isi;
        public readonly float Radius;

        public TitikSumber(string daerah, string bahan, Vector3 posisi, int isi, float radius = 1f)
        {
            Daerah = daerah; Bahan = bahan; Posisi = posisi; Isi = isi; Radius = radius;
        }
    }

    /// <summary>
    /// Sebaran sumber daya (pangan, kayu, emas, batu, minyak, uranium) di medan Jawa Timur, per daerah. Bagian ini statis murni dan
    /// deterministik (benih = hash kunci daerah): <see cref="Titik"/> mengembalikan titik-titik satu daerah, dihitung malas lalu disimpan.
    /// Pembuatan GameObject (hanya untuk daerah yang dekat) ada di <see cref="PemeliharaSumber"/>;
    /// <see cref="Aktifkan"/>/<see cref="Redam"/> di sini adalah pintu masuk untuk paket lain (mis. tidur-bangun penghuni).
    ///
    /// Aturan: semua titik di daratan daerahnya, ≥ <see cref="TepiMin"/> m dari tepi (garis luar dan lubang enklaf), tidak menumpuk
    /// di lingkar markas penghuni (<c>min(0,85·Jari, 45)</c> dari <c>Medan.Pusat</c>; longgar bertahap pada kota kecil), jumlah dan jenis
    /// menurut ukuran dan kekhasan daerah (<see cref="DataKhas"/>, komoditas, cadangan minyak, tingkat). Lamongan (daerah awal pemain)
    /// mendapat gugus awal persis di sekitar balai kota, gugus kedua 40-60 m, dan tambahan sampai <see cref="AnggaranLamongan"/>.
    /// </summary>
    public static class SebarSumber
    {
        /// <summary>Jarak minimum titik ke tepi daerah (m).</summary>
        public const float TepiMin = 3f;
        /// <summary>Jarak minimum antar sumber (m).</summary>
        public const float JarakAntar = 2.1f;
        public const int AnggaranDaerah = 12;
        public const int AnggaranLamongan = 40;
        public const int AnggaranTotal = 500;
        /// <summary>Batas keras GameObject sumber yang hidup bersamaan (pemelihara menolak mengaktifkan daerah baru di atas ini).</summary>
        public const int BatasObjek = 400;
        /// <summary>Daerah diaktifkan bila unit/bangunan pemain atau fokus kamera ≤ jarak ini dari sumber terdekat daerah itu (m).</summary>
        public const float JarakBangun = 110f;
        /// <summary>Daerah diredam bila semua pemicu lebih jauh dari ini selama <see cref="JedaTidur"/> (m).</summary>
        public const float JarakTidur = 150f;
        public const float JedaTidur = 10f;

        private const float TepiAman = TepiMin + 0.05f;

        private static readonly Dictionary<string, TitikSumber[]> _cache = new Dictionary<string, TitikSumber[]>();
        private static readonly Dictionary<string, Rect> _kotak = new Dictionary<string, Rect>();
        private static int _total = -1;

        // ------------------------------------------------------------ API publik

        /// <summary>Titik sumber satu daerah (deterministik; urutan tetap). Daerah tak dikenal: larik kosong.</summary>
        public static IReadOnlyList<TitikSumber> Titik(string kunci)
        {
            if (kunci == null || !Data.Daerah.Ada(kunci)) return Array.Empty<TitikSumber>();
            if (!_cache.TryGetValue(kunci, out var hasil))
            {
                hasil = Susun(kunci);
                _cache[kunci] = hasil;
                _kotak[kunci] = HitungKotak(hasil);
            }
            return hasil;
        }

        /// <summary>Jumlah seluruh titik di 38 daerah.</summary>
        public static int Total()
        {
            if (_total >= 0) return _total;
            int n = 0;
            foreach (var kv in Data.Daerah) n += Titik(kv.Key).Count;
            return _total = n;
        }

        /// <summary>Kotak (XZ dunia; Rect.y = Z) yang membungkus semua sumber satu daerah. Kosong bila daerah tanpa sumber.</summary>
        public static Rect Kotak(string kunci)
        {
            Titik(kunci);
            return _kotak.TryGetValue(kunci, out var r) ? r : default;
        }

        /// <summary>Jarak datar (m) dari titik dunia ke kotak sumber satu daerah (0 di dalam kotak).</summary>
        public static float JarakKe(string kunci, Vector3 p) => JarakKeKotak(Kotak(kunci), p);

        internal static float JarakKeKotak(Rect r, Vector3 p)
        {
            float dx = Mathf.Max(Mathf.Max(r.xMin - p.x, 0f), p.x - r.xMax);
            float dz = Mathf.Max(Mathf.Max(r.yMin - p.z, 0f), p.z - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// Buat GameObject sumber daerah ini dan tahan aktif (tidak diredam otomatis oleh jarak) sampai <see cref="Redam"/>.
        /// No-op bila belum ada pemelihara (bukan medan Jatim). Boleh dipanggil berulang.
        /// </summary>
        public static void Aktifkan(string daerah) => PemeliharaSumber.Saat?.Aktifkan(daerah, true);

        /// <summary>Hancurkan GameObject sumber daerah ini (sisa isi tersimpan di data) dan lepas tahanan. No-op bila belum ada pemelihara.</summary>
        public static void Redam(string daerah) => PemeliharaSumber.Saat?.Redam(daerah);

        /// <summary>Hitung ulang tanpa cache (untuk uji determinisme).</summary>
        public static IReadOnlyList<TitikSumber> HitungUlang(string kunci) => Susun(kunci);

        // ------------------------------------------------------------ penyusunan

        private struct Acak
        {
            private uint _s;

            public Acak(string kunci)
            {
                uint h = 2166136261u;
                foreach (char c in kunci) h = (h ^ c) * 16777619u;
                h = (h ^ 0x9E3779B9u) * 16777619u;
                _s = h == 0 ? 1u : h;
            }

            public uint Berikut()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return _s;
            }

            /// <summary>[0, 1)</summary>
            public float Pecahan() => (Berikut() >> 8) * (1f / 16777216f);
        }

        private struct Kandidat
        {
            public Vector3 Titik;
            public float Tepi;
        }

        private sealed class Pesanan
        {
            public string Bahan;
            public int Jumlah;
            public int Isi;
        }

        private static readonly string[] BahanDasar = { "pangan", "kayu", "batu", "emas" };

        private static int IsiDasar(string bahan)
        {
            switch (bahan)
            {
                case "pangan": return 150;
                case "kayu": return 120;
                case "emas": return 400;
                case "batu": return 300;
                case "uranium": return 100;
                default: return 100;
            }
        }

        // Offset gugus awal dan kedua: sama dengan arena (Ekonomi.DekatMarkas dan Tengah), balai di (0, 36) dan tengah di (0, 7).
        private static readonly (string bahan, float x, float z)[] OffsetAwal =
        {
            ("pangan", -10f, 1f), ("pangan", -12.5f, 1f), ("pangan", -10f, 3.5f), ("pangan", -12.5f, 3.5f), ("pangan", -15f, 2f),
            ("kayu", 11f, 3f), ("kayu", 13.2f, 3f), ("kayu", 15.4f, 3f), ("kayu", 11f, 5.2f), ("kayu", 13.2f, 5.2f), ("kayu", 15.4f, 5.2f), ("kayu", 13.2f, 7.4f),
            ("emas", -12f, -9f), ("emas", -14.5f, -9f), ("emas", -13f, -11.5f),
            ("batu", 12f, -9f), ("batu", 14.5f, -9f), ("batu", 13f, -11.5f),
        };

        private static readonly (string bahan, float x, float z, int isi)[] OffsetKedua =
        {
            ("pangan", -16f, 0f, 200), ("pangan", -18.5f, 0f, 200), ("kayu", 17f, 0f, 200), ("kayu", 19.5f, 0f, 200),
            ("emas", 9f, 1f, 600), ("batu", -9f, 1f, 500), ("uranium", 0f, 0f, 100),
        };

        /// <summary>Isi gugus awal Lamongan: lebih lega dari arena karena hanya ada satu sisi (stok awal 200 pangan, 200 kayu, 100 emas).</summary>
        private static int IsiAwalLamongan(string bahan) => bahan == "pangan" ? 220 : bahan == "kayu" ? 170 : IsiDasar(bahan);

        private static TitikSumber[] Susun(string kunci)
        {
            var d = Data.Daerah[kunci];
            var pusat = Medan.Pusat(kunci);
            float jari = Medan.Jari(kunci);
            bool awal = kunci == PenyambungDaerah.Awal;
            var acak = new Acak(kunci);
            var kand = HimpunKandidat(kunci, jari);
            var hasil = new List<TitikSumber>(awal ? AnggaranLamongan : AnggaranDaerah);
            var terpakai = new List<Vector3>(AnggaranLamongan);
            var pusatGugus = new List<Vector3> { pusat };

            float jariPakai = Mathf.Min(0.85f * jari, 45f);
            float ex;
            List<Pesanan> pesanan;

            if (awal)
            {
                ex = 22f;   // ruang untuk bangunan pemain; gugus awal sengaja lebih dekat (offset tetap)
                // 1. gugus awal di sekitar balai
                foreach (var o in OffsetAwal)
                {
                    var w = pusat + new Vector3(o.x, 0f, o.z);
                    if (Sah(kunci, w, 0f, pusat, terpakai))
                        Tambah(hasil, terpakai, kunci, o.bahan, w, Jitter(IsiAwalLamongan(o.bahan), ref acak, 0.08f));
                }
                // 2. gugus kedua 40-60 m: cari pusat yang membuat semua offset sah
                var tengah = CariPusatKedua(kunci, kand, pusat, terpakai);
                if (tengah.HasValue)
                {
                    pusatGugus.Add(tengah.Value);
                    foreach (var o in OffsetKedua)
                    {
                        var w = tengah.Value + new Vector3(o.x, 0f, o.z);
                        if (Sah(kunci, w, 0f, pusat, terpakai)) Tambah(hasil, terpakai, kunci, o.bahan, w, o.isi);
                    }
                }
                // 3. tambahan di luar lingkar bangunan pemain
                pesanan = new List<Pesanan>
                {
                    new Pesanan { Bahan = "pangan", Jumlah = 5, Isi = Jitter(150, ref acak, 0.15f) },
                    new Pesanan { Bahan = "kayu", Jumlah = 4, Isi = Jitter(120, ref acak, 0.15f) },
                    new Pesanan { Bahan = "emas", Jumlah = 2, Isi = Jitter(400, ref acak, 0.15f) },
                    new Pesanan { Bahan = "batu", Jumlah = 3, Isi = Jitter(300, ref acak, 0.15f) },
                };
            }
            else
            {
                ex = PilihLingkar(kand, pusat, jariPakai);
                pesanan = BuatPesanan(d, jari, ref acak);
            }

            foreach (var p in pesanan)
            {
                int gugus = Mathf.Max(1, Mathf.CeilToInt(p.Jumlah / 4f));
                int sisa = p.Jumlah;
                for (int g = 0; g < gugus && sisa > 0; g++)
                {
                    int ukuran = Mathf.CeilToInt(sisa / (float)(gugus - g));
                    sisa -= TaruhGugus(kunci, p, ukuran, kand, pusat, ex, pusatGugus, terpakai, hasil, awal ? AnggaranLamongan : AnggaranDaerah, ref acak);
                }
            }

            int batas = awal ? AnggaranLamongan : AnggaranDaerah;
            if (hasil.Count > batas) hasil.RemoveRange(batas, hasil.Count - batas);
            return hasil.ToArray();
        }

        private static int Jitter(int dasar, ref Acak acak, float ragam)
        {
            float f = 1f + (acak.Pecahan() * 2f - 1f) * ragam;
            return Mathf.Max(5, Mathf.RoundToInt(dasar * f / 5f) * 5);
        }

        private static void Tambah(List<TitikSumber> hasil, List<Vector3> terpakai, string kunci, string bahan, Vector3 w, int isi)
        {
            hasil.Add(new TitikSumber(kunci, bahan, w, isi));
            terpakai.Add(w);
        }

        /// <summary>Titik sah: di daerah ini, ≥ TepiMin dari tepi, ≥ <paramref name="ex"/> dari pusat markas, ≥ JarakAntar dari sumber lain.</summary>
        private static bool Sah(string kunci, Vector3 w, float ex, Vector3 pusat, List<Vector3> terpakai)
        {
            if (ex > 0f && Geo.JarakDatar(w, pusat) < ex) return false;
            for (int i = 0; i < terpakai.Count; i++)
                if (Geo.JarakDatar(w, terpakai[i]) < JarakAntar) return false;
            if (Medan.DaerahDi(w) != kunci) return false;
            return Medan.JarakKeTepi(kunci, w) >= TepiAman;
        }

        /// <summary>Titik-titik contoh (kisi berjitter) yang sudah pasti di dalam daerah dan ≥ TepiMin dari tepi.</summary>
        private static List<Kandidat> HimpunKandidat(string kunci, float jari)
        {
            var kotak = GeometriPeta.Kotak(kunci);
            float luas = Mathf.Max(1f, kotak.width * kotak.height);
            float langkah = Mathf.Clamp(Mathf.Sqrt(luas / 700f), 1f, 7f);
            var acak = new Acak(kunci + "#kisi");
            var hasil = new List<Kandidat>(256);
            for (float y = kotak.yMin; y <= kotak.yMax; y += langkah)
                for (float x = kotak.xMin; x <= kotak.xMax; x += langkah)
                {
                    var p = new Vector2(x + (acak.Pecahan() - 0.5f) * langkah * 0.7f, y + (acak.Pecahan() - 0.5f) * langkah * 0.7f);
                    var w = Medan.DariPeta(p);
                    if (Medan.DaerahDi(w) != kunci) continue;
                    float tepi = Medan.JarakKeTepi(kunci, w);
                    if (tepi >= TepiAman) hasil.Add(new Kandidat { Titik = w, Tepi = tepi });
                }
            return hasil;
        }

        /// <summary>Lingkar bebas di sekitar markas: mulai dari lingkar bangunan penghuni, dilonggarkan bertahap pada kota kecil.</summary>
        private static float PilihLingkar(List<Kandidat> kand, Vector3 pusat, float jariPakai)
        {
            float[] tingkat = { jariPakai + 3f, jariPakai * 0.6f + 3f, 4f };
            for (int t = 0; t < tingkat.Length; t++)
            {
                int n = 0;
                for (int i = 0; i < kand.Count; i++)
                    if (Geo.JarakDatar(kand[i].Titik, pusat) >= tingkat[t]) n++;
                if (n >= 8) return tingkat[t];
            }
            return 4f;
        }

        private static Vector3? CariPusatKedua(string kunci, List<Kandidat> kand, Vector3 pusat, List<Vector3> terpakai)
        {
            Vector3? terbaik = null;
            float selisih = float.MaxValue;
            for (int i = 0; i < kand.Count; i++)
            {
                float jarak = Geo.JarakDatar(kand[i].Titik, pusat);
                if (jarak < 40f || jarak > 52f) continue;
                float s = Mathf.Abs(jarak - 46f);
                if (s >= selisih) continue;
                bool semua = true;
                foreach (var o in OffsetKedua)
                    if (!Sah(kunci, kand[i].Titik + new Vector3(o.x, 0f, o.z), 0f, pusat, terpakai)) { semua = false; break; }
                if (!semua) continue;
                selisih = s;
                terbaik = kand[i].Titik;
            }
            return terbaik;
        }

        private static List<Pesanan> BuatPesanan(DataDaerah d, float jari, ref Acak acak)
        {
            int n = Mathf.Clamp(3 + Mathf.RoundToInt(jari / 12f), 3, AnggaranDaerah);
            int minyak = d.Minyak > 0 ? Mathf.Clamp(Mathf.CeilToInt(d.Minyak / 700f), 1, 3) : 0;
            int uranium = d.Tingkat >= 7 ? 2 : d.Tingkat >= 4 ? 1 : 0;
            while (n - minyak - uranium < 3 && (uranium > 0 || minyak > 0))
            {
                if (uranium > 0) uranium--;
                else minyak--;
            }
            int sisa = n - minyak - uranium;

            string khas = BahanKhas(d);
            var jumlah = new Dictionary<string, int> { { "pangan", 1 }, { "kayu", 1 }, { "batu", 1 }, { "emas", 0 } };
            sisa -= 3;
            if (sisa > 0) { jumlah["emas"] = 1; sisa--; }
            if (khas.Length > 0)
                while (sisa > 0 && jumlah[khas] < 4) { jumlah[khas]++; sisa--; }
            int putar = (int)(acak.Berikut() % 4);
            for (int i = 0; sisa > 0; i++)
            {
                var b = BahanDasar[(putar + i) % 4];
                if (jumlah[b] >= 4 && i < 16) continue;
                jumlah[b]++;
                sisa--;
            }

            float skalaTingkat = 1f + 0.08f * (Mathf.Max(1, d.Tingkat) - 1);
            var hasil = new List<Pesanan>();
            if (khas.Length > 0) hasil.Add(BuatPesananBahan(khas, jumlah[khas], 1.4f * skalaTingkat, ref acak));
            foreach (var b in BahanDasar)
                if (b != khas && jumlah[b] > 0) hasil.Add(BuatPesananBahan(b, jumlah[b], skalaTingkat, ref acak));
            if (minyak > 0)
                hasil.Add(new Pesanan { Bahan = "minyak", Jumlah = minyak, Isi = Mathf.Max(10, d.Minyak / minyak) });
            if (uranium > 0)
                hasil.Add(new Pesanan { Bahan = "uranium", Jumlah = uranium, Isi = Jitter(IsiDasar("uranium"), ref acak, 0.2f) });
            return hasil;
        }

        private static Pesanan BuatPesananBahan(string bahan, int jumlah, float skala, ref Acak acak)
            => new Pesanan { Bahan = bahan, Jumlah = jumlah, Isi = Jitter(Mathf.RoundToInt(IsiDasar(bahan) * skala), ref acak, 0.15f) };

        /// <summary>
        /// Bahan dasar yang menjadi kekhasan daerah: jenis efek khas bila itu bahan, kalau tidak kata kunci komoditas
        /// (tebu, padi, ikan, ... = pangan; jati, cengkih = kayu; marmer, kapur, semen, garam = batu; tak dikenal = "").
        /// </summary>
        public static string BahanKhas(DataDaerah d)
        {
            if (d.Khas != null)
                foreach (var b in BahanDasar)
                    if (d.Khas.Jenis == b) return b;
            string k = (d.Komoditas ?? "").ToLowerInvariant();
            string[] kayu = { "jati", "cengkih", "hutan" };
            string[] batu = { "marmer", "kapur", "semen", "garam", "pasir" };
            string[] pangan = { "tebu", "padi", "udang", "bandeng", "lele", "telur", "mangga", "pisang", "apel", "kopi", "tape", "bawang", "ikan", "hasil laut", "buah", "tembakau" };
            foreach (var s in kayu) if (k.Contains(s)) return "kayu";
            foreach (var s in batu) if (k.Contains(s)) return "batu";
            foreach (var s in pangan) if (k.Contains(s)) return "pangan";
            return "";
        }

        /// <summary>Taruh satu gugus (≤ 4 sumber sebahan) di sekitar pusat yang dipilih menurut sebaran; kembalikan jumlah yang berhasil.</summary>
        private static int TaruhGugus(string kunci, Pesanan p, int ukuran, List<Kandidat> kand, Vector3 pusat, float ex,
            List<Vector3> pusatGugus, List<Vector3> terpakai, List<TitikSumber> hasil, int batas, ref Acak acak)
        {
            // pusat gugus: kandidat paling "renggang" dari markas dan gugus lain, condong ke yang jauh dari tepi
            int terbaik = -1;
            float skorTerbaik = float.NegativeInfinity;
            for (int i = 0; i < kand.Count; i++)
            {
                var k = kand[i];
                if (Geo.JarakDatar(k.Titik, pusat) < ex) continue;
                float dmin = float.MaxValue;
                for (int j = 0; j < pusatGugus.Count; j++) dmin = Mathf.Min(dmin, Geo.JarakDatar(k.Titik, pusatGugus[j]));
                if (dmin < JarakAntar) continue;
                float skor = Mathf.Min(dmin, 35f) + 0.4f * Mathf.Min(k.Tepi, 15f) + 6f * acak.Pecahan();
                if (skor > skorTerbaik) { skorTerbaik = skor; terbaik = i; }
            }
            if (terbaik < 0) return 0;
            var tengah = kand[terbaik].Titik;
            pusatGugus.Add(tengah);
            float fase = acak.Pecahan() * Mathf.PI * 2f;
            int dapat = 0;
            for (int k = 0; k < 40 && dapat < ukuran && hasil.Count < batas; k++)
            {
                float r = k == 0 ? 0f : 2.6f * Mathf.Sqrt(k);
                float a = fase + k * 2.39996f;
                var w = tengah + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (!Sah(kunci, w, ex, pusat, terpakai)) continue;
                Tambah(hasil, terpakai, kunci, p.Bahan, w, p.Isi);
                dapat++;
            }
            return dapat;
        }

        private static Rect HitungKotak(TitikSumber[] titik)
        {
            if (titik.Length == 0) return default;
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var t in titik)
            {
                x0 = Mathf.Min(x0, t.Posisi.x); x1 = Mathf.Max(x1, t.Posisi.x);
                z0 = Mathf.Min(z0, t.Posisi.z); z1 = Mathf.Max(z1, t.Posisi.z);
            }
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }
    }
}
