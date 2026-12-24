using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Bentuk peta kampanye Jawa Timur (padanan konstanta dan fungsi geometri kampanye.gd). Peta digambar sendiri dari titik perkiraan
    /// (bukan salinan peta mana pun). Koordinat peta: 1000x720, sumbu y ke bawah seperti Godot.
    /// Murni data dan perhitungan (tanpa UI) supaya bisa diuji.
    /// </summary>
    public static class GeometriPeta
    {
        public const float LebarPanel = 440f;
        public static readonly Vector2 UkuranPeta = new Vector2(1000f, 720f);

        /// <summary>Titik sudut bersama, supaya daerah bertetangga memakai garis batas yang sama.</summary>
        public static readonly IReadOnlyDictionary<string, Vector2> Titik = new Dictionary<string, Vector2>
        {
            { "a", new Vector2(70, 130) }, { "b", new Vector2(340, 85) }, { "c", new Vector2(610, 100) }, { "d", new Vector2(870, 120) },
            { "e", new Vector2(360, 295) }, { "f", new Vector2(65, 300) }, { "g", new Vector2(385, 475) }, { "h", new Vector2(330, 650) },
            { "i", new Vector2(60, 570) }, { "j", new Vector2(625, 325) }, { "k", new Vector2(575, 455) }, { "l", new Vector2(945, 335) },
            { "m", new Vector2(830, 590) }, { "n", new Vector2(590, 625) },
        };

        /// <summary>Sudut tiap daerah berurutan (urutan penulisan Godot dipertahankan).</summary>
        public static readonly IReadOnlyDictionary<string, string[]> Batas = new Dictionary<string, string[]>
        {
            { "tuban", new[] { "a", "b", "e", "f" } },
            { "lamongan", new[] { "b", "c", "j", "k", "g", "e" } },
            { "gresik", new[] { "c", "d", "l", "j" } },
            { "bojonegoro", new[] { "f", "e", "g", "h", "i" } },
            { "jombang", new[] { "g", "k", "n", "h" } },
            { "mojokerto", new[] { "j", "l", "m", "n", "k" } },
        };

        private static Dictionary<string, Vector2[]> _poligon;
        private static Dictionary<string, int[]> _segitiga;

        /// <summary>Poligon tiap daerah di koordinat peta (garis batas berliku, sama untuk dua daerah yang berbagi batas).</summary>
        public static IReadOnlyDictionary<string, Vector2[]> Poligon
        {
            get
            {
                if (_poligon == null)
                {
                    var p = new Dictionary<string, Vector2[]>();
                    foreach (var kv in Batas) p[kv.Key] = BuatPoligon(kv.Value);
                    _poligon = p;
                }
                return _poligon;
            }
        }

        /// <summary>Indeks segitiga isian tiap poligon (pemotongan telinga; poligon cekung karena batas berliku).</summary>
        public static IReadOnlyDictionary<string, int[]> Segitiga
        {
            get
            {
                if (_segitiga == null)
                {
                    var s = new Dictionary<string, int[]>();
                    foreach (var kv in Poligon) s[kv.Key] = Triangulasi(kv.Value);
                    _segitiga = s;
                }
                return _segitiga;
            }
        }

        /// <summary>Titik tengah daerah (rata-rata sudutnya) untuk meletakkan nama.</summary>
        public static Vector2 Pusat(string daerah)
        {
            var pusat = Vector2.zero;
            foreach (var s in Batas[daerah]) pusat += Titik[s];
            return pusat / Batas[daerah].Length;
        }

        /// <summary>
        /// Garis batas dibuat berliku. Likunya ditentukan oleh pasangan titiknya, jadi dua daerah yang berbagi batas mendapat garis
        /// yang persis sama. (Deret acak Godot tidak bisa ditiru; yang dijaga adalah sifatnya: tetap sama tiap dijalankan.)
        /// </summary>
        public static Vector2[] BuatPoligon(string[] sudut)
        {
            var hasil = new List<Vector2>();
            for (int i = 0; i < sudut.Length; i++)
            {
                string a = sudut[i];
                string b = sudut[(i + 1) % sudut.Length];
                bool balik = string.CompareOrdinal(a, b) > 0;
                var awal = Titik[balik ? b : a];
                var akhir = Titik[balik ? a : b];
                var acak = new System.Random(HashStabil(balik ? b + a : a + b));
                var arah = akhir - awal;
                var normal = new Vector2(arah.y, -arah.x).normalized;   // Vector2.orthogonal() Godot = (y, -x)
                var ruas = new List<Vector2> { awal };
                for (int n = 1; n < 8; n++)
                {
                    float geser = -9f + (float)acak.NextDouble() * 18f;
                    ruas.Add(Vector2.Lerp(awal, akhir, n / 8f) + normal * geser);
                }
                ruas.Add(akhir);
                if (balik) ruas.Reverse();
                ruas.RemoveAt(ruas.Count - 1);   // titik akhir = titik awal ruas berikutnya
                hasil.AddRange(ruas);
            }
            return hasil.ToArray();
        }

        private static int HashStabil(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char c in s) { h ^= c; h *= 16777619u; }
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>Penempatan peta di dalam ruang seluas <paramref name="ukuranRuang"/>: skala seragam, di tengah (padanan _transformasi).</summary>
        public static void Transformasi(Vector2 ukuranRuang, out float skala, out Vector2 geser)
        {
            skala = Mathf.Min(ukuranRuang.x / UkuranPeta.x, ukuranRuang.y / UkuranPeta.y);
            geser = (ukuranRuang - UkuranPeta * skala) * 0.5f;
        }

        /// <summary>
        /// Nama daerah di posisi itu, atau "". <paramref name="posisi"/> dari pojok kiri atas ruang peta (y ke bawah),
        /// <paramref name="ukuranRuang"/> = ruang peta tanpa panel kanan (padanan daerah_di).
        /// </summary>
        public static string DaerahDi(Vector2 posisi, Vector2 ukuranRuang)
        {
            Transformasi(ukuranRuang, out float skala, out Vector2 geser);
            if (skala <= 0f) return "";
            var titik = (posisi - geser) / skala;
            foreach (var kv in Poligon)
                if (DiDalam(titik, kv.Value)) return kv.Key;
            return "";
        }

        /// <summary>Titik di dalam poligon (genap-ganjil), padanan Geometry2D.is_point_in_polygon.</summary>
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

        /// <summary>Pemotongan telinga untuk poligon sederhana (cekung boleh). Mengembalikan indeks segitiga.</summary>
        public static int[] Triangulasi(Vector2[] poli)
        {
            int n = poli.Length;
            var hasil = new List<int>(Math.Max(0, (n - 2) * 3));
            if (n < 3) return hasil.ToArray();
            var sisa = new List<int>(n);
            float luas = 0f;
            for (int i = 0; i < n; i++)
            {
                sisa.Add(i);
                var a = poli[i];
                var b = poli[(i + 1) % n];
                luas += a.x * b.y - b.x * a.y;
            }
            float tanda = luas >= 0f ? 1f : -1f;   // supaya "cembung" berarti arah yang sama dengan luas poligon
            int jaga = 0;
            while (sisa.Count > 3 && jaga++ < 10000)
            {
                bool dipotong = false;
                for (int k = 0; k < sisa.Count; k++)
                {
                    int ip = sisa[(k + sisa.Count - 1) % sisa.Count];
                    int ic = sisa[k];
                    int inx = sisa[(k + 1) % sisa.Count];
                    var a = poli[ip];
                    var b = poli[ic];
                    var c = poli[inx];
                    float silang = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (silang * tanda <= 1e-6f) continue;   // sudut cekung atau segaris, bukan telinga
                    bool adaDalam = false;
                    for (int m = 0; m < sisa.Count && !adaDalam; m++)
                    {
                        int im = sisa[m];
                        if (im == ip || im == ic || im == inx) continue;
                        if (DiDalamSegitiga(poli[im], a, b, c, tanda)) adaDalam = true;
                    }
                    if (adaDalam) continue;
                    hasil.Add(ip); hasil.Add(ic); hasil.Add(inx);
                    sisa.RemoveAt(k);
                    dipotong = true;
                    break;
                }
                if (!dipotong) break;   // poligon merosot (tidak seharusnya terjadi): berhenti dengan isian sebagian
            }
            if (sisa.Count == 3) { hasil.Add(sisa[0]); hasil.Add(sisa[1]); hasil.Add(sisa[2]); }
            return hasil.ToArray();
        }

        private static bool DiDalamSegitiga(Vector2 p, Vector2 a, Vector2 b, Vector2 c, float tanda)
        {
            float d1 = Silang(a, b, p) * tanda, d2 = Silang(b, c, p) * tanda, d3 = Silang(c, a, p) * tanda;
            return d1 >= 0f && d2 >= 0f && d3 >= 0f;
        }

        private static float Silang(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }
}
