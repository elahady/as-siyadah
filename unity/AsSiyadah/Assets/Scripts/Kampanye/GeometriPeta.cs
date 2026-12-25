using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Bentuk peta kampanye: batas asli 38 kabupaten/kota Jawa Timur (<see cref="DataPetaJatim"/>, geoBoundaries/BPS, CC BY 3.0 IGO,
    /// dibuat oleh alat/peta-jatim). Koordinat peta: lebar 2000, tinggi mengikuti rasio asli, dari pojok kiri atas, sumbu y ke bawah.
    /// Murni data dan perhitungan (tanpa UI) supaya bisa diuji.
    /// </summary>
    public static class GeometriPeta
    {
        public const float LebarPanel = 440f;
        /// <summary>Peta diisi hanya sebesar ini dari ruangnya supaya pantai tidak menempel ke panel dan tepi layar.</summary>
        public const float IsiRuang = 0.97f;
        /// <summary>Daerah yang jari-jari terdalamnya di bawah ini (piksel layar) lebih mudah diklik: lingkaran seluas ini di sekitar pusatnya ikut kena.</summary>
        public const float JariKecilPiksel = 11f;

        public static readonly Vector2 UkuranPeta = new Vector2(DataPetaJatim.Lebar, DataPetaJatim.Tinggi);

        private static List<string> _kunci;
        private static Dictionary<string, Vector2[]> _titik;
        private static Dictionary<string, Vector2[][]> _cincin;
        private static Dictionary<string, Vector2[]> _luar;
        private static Dictionary<string, int[]> _segitiga;
        private static Dictionary<string, Rect> _kotak;

        private static void Siapkan()
        {
            if (_kunci != null) return;
            var kunci = new List<string>(DataPetaJatim.Daerah.Keys);
            kunci.Sort(StringComparer.Ordinal);
            var titik = new Dictionary<string, Vector2[]>();
            var cincin = new Dictionary<string, Vector2[][]>();
            var luar = new Dictionary<string, Vector2[]>();
            var segitiga = new Dictionary<string, int[]>();
            var kotak = new Dictionary<string, Rect>();
            foreach (var k in kunci)
            {
                var b = DataPetaJatim.Daerah[k];
                var semua = new Vector2[b.Titik.Length / 2];
                for (int i = 0; i < semua.Length; i++) semua[i] = new Vector2(b.Titik[2 * i], b.Titik[2 * i + 1]);
                var rings = new Vector2[b.Cincin.Length][];
                int awal = 0;
                for (int r = 0; r < rings.Length; r++)
                {
                    rings[r] = new Vector2[b.Cincin[r]];
                    Array.Copy(semua, awal, rings[r], 0, b.Cincin[r]);
                    awal += b.Cincin[r];
                }
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var p in rings[0]) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
                titik[k] = semua; cincin[k] = rings; luar[k] = rings[0]; segitiga[k] = b.Segitiga;
                kotak[k] = Rect.MinMaxRect(x0, y0, x1, y1);
            }
            _titik = titik; _cincin = cincin; _luar = luar; _segitiga = segitiga; _kotak = kotak;
            _kunci = kunci;
        }

        /// <summary>Kunci 38 daerah (urut abjad).</summary>
        public static IReadOnlyList<string> Kunci { get { Siapkan(); return _kunci; } }

        /// <summary>Semua titik tiap daerah (semua cincin berurutan); <see cref="Segitiga"/> menunjuk ke deret ini.</summary>
        public static IReadOnlyDictionary<string, Vector2[]> Titik { get { Siapkan(); return _titik; } }

        /// <summary>Cincin tiap daerah: yang pertama garis luar, sisanya lubang tempat kota enklaf (mis. Kota Blitar di Kab. Blitar).</summary>
        public static IReadOnlyDictionary<string, Vector2[][]> Cincin { get { Siapkan(); return _cincin; } }

        /// <summary>Garis luar tiap daerah (cincin pertama).</summary>
        public static IReadOnlyDictionary<string, Vector2[]> Poligon { get { Siapkan(); return _luar; } }

        /// <summary>Indeks segitiga isian tiap daerah ke dalam <see cref="Titik"/> (constrained Delaunay; lubang tidak terisi).</summary>
        public static IReadOnlyDictionary<string, int[]> Segitiga { get { Siapkan(); return _segitiga; } }

        /// <summary>Satu ruas garis batas: <see cref="Pantai"/> bila hanya dimiliki satu daerah (pantai), selain itu batas dua daerah.</summary>
        public readonly struct RuasBatas
        {
            public readonly Vector2 A, B;
            public readonly bool Pantai;
            public RuasBatas(Vector2 a, Vector2 b, bool pantai) { A = a; B = b; Pantai = pantai; }
        }

        private static List<RuasBatas> _ruas;

        /// <summary>Semua ruas garis batas tanpa kembar (ruas bersama dua daerah hanya sekali), supaya garis digambar sekali dan tidak menebal.</summary>
        public static IReadOnlyList<RuasBatas> Ruas
        {
            get
            {
                if (_ruas != null) return _ruas;
                Siapkan();
                var jumlah = new Dictionary<long, int>();
                var urut = new List<(long kunci, Vector2 a, Vector2 b)>();
                foreach (var k in _kunci)
                    foreach (var cincin in _cincin[k])
                        for (int i = 0; i < cincin.Length; i++)
                        {
                            var a = cincin[i];
                            var b = cincin[(i + 1) % cincin.Length];
                            long ia = IdTitik(a), ib = IdTitik(b);
                            long kunci = ia < ib ? (ia << 32) | ib : (ib << 32) | ia;
                            jumlah.TryGetValue(kunci, out int n);
                            jumlah[kunci] = n + 1;
                            if (n == 0) urut.Add((kunci, a, b));
                        }
                var hasil = new List<RuasBatas>(urut.Count);
                foreach (var u in urut) hasil.Add(new RuasBatas(u.a, u.b, jumlah[u.kunci] == 1));
                _ruas = hasil;
                return _ruas;
            }
        }

        private static long IdTitik(Vector2 p) => Mathf.RoundToInt(p.x * 10f) * 65536L + Mathf.RoundToInt(p.y * 10f);

        /// <summary>Kotak pembatas garis luar di koordinat peta.</summary>
        public static Rect Kotak(string daerah) { Siapkan(); return _kotak[daerah]; }

        /// <summary>Nama bawaan dari data peta ("Kota Blitar", "Bangkalan").</summary>
        public static string Nama(string daerah) => DataPetaJatim.Daerah[daerah].Nama;

        /// <summary>Titik terdalam di dalam daerah (di dalam poligon, bukan rata-rata sudut) untuk meletakkan label.</summary>
        public static Vector2 Pusat(string daerah)
        {
            var b = DataPetaJatim.Daerah[daerah];
            return new Vector2(b.PusatX, b.PusatY);
        }

        /// <summary>Jari-jari lingkaran terbesar yang muat di dalam daerah (koordinat peta).</summary>
        public static float Jari(string daerah) => DataPetaJatim.Daerah[daerah].Jari;

        /// <summary>Panjang tali mendatar melalui <see cref="Pusat"/> di dalam daerah (lebar tersedia untuk nama).</summary>
        public static float LebarMendatar(string daerah)
        {
            var b = DataPetaJatim.Daerah[daerah];
            return b.KiriMendatar + b.KananMendatar;
        }

        /// <summary>Penempatan peta di dalam ruang seluas <paramref name="ukuranRuang"/>: skala seragam, di tengah, sedikit lega di tepi.</summary>
        public static void Transformasi(Vector2 ukuranRuang, out float skala, out Vector2 geser)
        {
            skala = Mathf.Min(ukuranRuang.x / UkuranPeta.x, ukuranRuang.y / UkuranPeta.y) * IsiRuang;
            geser = (ukuranRuang - UkuranPeta * skala) * 0.5f;
        }

        /// <summary>
        /// Kunci daerah di posisi itu, atau "". <paramref name="posisi"/> dari pojok kiri atas ruang peta (y ke bawah),
        /// <paramref name="ukuranRuang"/> = ruang peta tanpa panel kanan. Klik tepat di dalam segitiga isian; kota kecil (enklaf)
        /// juga kena bila klik jatuh dalam lingkaran <see cref="JariKecilPiksel"/> di sekitar pusatnya (mengalahkan induk dan laut).
        /// </summary>
        public static string DaerahDi(Vector2 posisi, Vector2 ukuranRuang)
        {
            Transformasi(ukuranRuang, out float skala, out Vector2 geser);
            if (skala <= 0f) return "";
            var titik = (posisi - geser) / skala;
            Siapkan();
            string terdekat = "";
            float jarak = float.MaxValue;
            foreach (var k in _kunci)
            {
                if (Jari(k) * skala >= JariKecilPiksel) continue;
                float d = (Pusat(k) - titik).magnitude * skala;
                if (d <= JariKecilPiksel && d < jarak) { jarak = d; terdekat = k; }
            }
            if (terdekat != "") return terdekat;
            foreach (var k in _kunci)
                if (_kotak[k].Contains(titik) && DiDalamIsian(titik, _titik[k], _segitiga[k])) return k;
            return "";
        }

        // ---------------------------------------------------------------- pencarian cepat untuk medan Jatim

        /// <summary>Jumlah sel grid pencarian awal <see cref="DaerahTitik"/> (64 x 36 di atas <see cref="UkuranPeta"/>).</summary>
        public const int GridX = 64, GridY = 36;

        private static int[][] _gridSegitiga;   // per sel: (indeks daerah << 20) | indeks segitiga, urut menurut daerah

        private static void SiapkanGrid()
        {
            if (_gridSegitiga != null) return;
            Siapkan();
            var daftar = new List<int>[GridX * GridY];
            for (int i = 0; i < daftar.Length; i++) daftar[i] = new List<int>();
            float sx = UkuranPeta.x / GridX, sy = UkuranPeta.y / GridY;
            for (int r = 0; r < _kunci.Count; r++)
            {
                var titik = _titik[_kunci[r]];
                var seg = _segitiga[_kunci[r]];
                for (int t = 0; t + 2 < seg.Length; t += 3)
                {
                    var a = titik[seg[t]]; var b = titik[seg[t + 1]]; var c = titik[seg[t + 2]];
                    float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                    float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                    int gx0 = Mathf.Clamp(Mathf.FloorToInt(x0 / sx), 0, GridX - 1), gx1 = Mathf.Clamp(Mathf.FloorToInt(x1 / sx), 0, GridX - 1);
                    int gy0 = Mathf.Clamp(Mathf.FloorToInt(y0 / sy), 0, GridY - 1), gy1 = Mathf.Clamp(Mathf.FloorToInt(y1 / sy), 0, GridY - 1);
                    int kode = (r << 20) | (t / 3);
                    for (int gy = gy0; gy <= gy1; gy++)
                        for (int gx = gx0; gx <= gx1; gx++)
                            daftar[gy * GridX + gx].Add(kode);
                }
            }
            var hasil = new int[daftar.Length][];
            for (int i = 0; i < hasil.Length; i++) hasil[i] = daftar[i].ToArray();
            _gridSegitiga = hasil;
        }

        /// <summary>
        /// Kunci daerah di titik peta (koordinat peta: x ke kanan, y ke bawah, 2000 x 1103,3), atau "" bila laut / di luar peta.
        /// Memakai grid 64 x 36 yang menyimpan segitiga isian per sel, jadi tiap panggilan hanya menguji segitiga di satu sel
        /// (bukan 38 poligon penuh). Benar untuk enklaf: lubang kabupaten tidak berisi segitiga, jadi kota di dalamnya yang kena.
        /// Titik tepat di batas dua daerah jatuh ke daerah yang lebih awal menurut urutan abjad kunci.
        /// </summary>
        public static string DaerahTitik(Vector2 petaXY)
        {
            if (petaXY.x < 0f || petaXY.y < 0f || petaXY.x > UkuranPeta.x || petaXY.y > UkuranPeta.y) return "";
            SiapkanGrid();
            int gx = Mathf.Min(GridX - 1, (int)(petaXY.x / (UkuranPeta.x / GridX)));
            int gy = Mathf.Min(GridY - 1, (int)(petaXY.y / (UkuranPeta.y / GridY)));
            var sel = _gridSegitiga[gy * GridX + gx];
            for (int i = 0; i < sel.Length; i++)
            {
                int r = sel[i] >> 20;
                int t = (sel[i] & 0xFFFFF) * 3;
                var titik = _titik[_kunci[r]];
                var seg = _segitiga[_kunci[r]];
                if (DiDalamSegitiga(petaXY, titik[seg[t]], titik[seg[t + 1]], titik[seg[t + 2]])) return _kunci[r];
            }
            return "";
        }

        /// <summary>
        /// Jarak bertanda (satuan peta) dari titik ke tepi daerah: tepi = semua cincin (garis luar dan lubang enklaf).
        /// Positif bila titik di dalam daerah, negatif bila di luar. Tidak untuk jalur panas (memindai semua ruas daerah itu).
        /// </summary>
        public static float JarakKeTepi(string daerah, Vector2 petaXY)
        {
            Siapkan();
            float terdekat = float.MaxValue;
            foreach (var cincin in _cincin[daerah])
                for (int i = 0, j = cincin.Length - 1; i < cincin.Length; j = i++)
                    terdekat = Mathf.Min(terdekat, JarakKeRuas(petaXY, cincin[j], cincin[i]));
            return DiDalamIsian(petaXY, _titik[daerah], _segitiga[daerah]) ? terdekat : -terdekat;
        }

        private static float JarakKeRuas(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float panjang2 = ab.sqrMagnitude;
            float t = panjang2 <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / panjang2);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Titik di dalam salah satu segitiga isian (batas dihitung kena).</summary>
        public static bool DiDalamIsian(Vector2 p, IReadOnlyList<Vector2> titik, IReadOnlyList<int> segitiga)
        {
            for (int i = 0; i + 2 < segitiga.Count; i += 3)
                if (DiDalamSegitiga(p, titik[segitiga[i]], titik[segitiga[i + 1]], titik[segitiga[i + 2]])) return true;
            return false;
        }

        /// <summary>Titik di dalam poligon sederhana (genap-ganjil), padanan Geometry2D.is_point_in_polygon.</summary>
        public static bool DiDalam(Vector2 p, IReadOnlyList<Vector2> poligon)
        {
            bool dalam = false;
            for (int i = 0, j = poligon.Count - 1; i < poligon.Count; j = i++)
            {
                var a = poligon[i];
                var b = poligon[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    dalam = !dalam;
            }
            return dalam;
        }

        private static bool DiDalamSegitiga(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            const float Toleransi = 1e-3f;
            float d1 = Silang(a, b, p), d2 = Silang(b, c, p), d3 = Silang(c, a, p);
            bool negatif = d1 < -Toleransi || d2 < -Toleransi || d3 < -Toleransi;
            bool positif = d1 > Toleransi || d2 > Toleransi || d3 > Toleransi;
            return !(negatif && positif);
        }

        private static float Silang(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }
}
