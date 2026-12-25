using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Data bentuk minimap Jatim yang dibuat sekali (malas, dibagi antar-uji; murni data turunan konstanta): titik 38 daerah dan segitiga
    /// isiannya dalam koordinat ternormalisasi (x 0..1 ke kanan, y 0..1 ke BAWAH = utara di atas), plus garis batas yang disederhanakan
    /// (Douglas-Peucker 0,3 piksel pada ukuran rancang) supaya jumlah titik kecil. Dibaca <see cref="GrafikMinimapJatim"/> tanpa alokasi.
    /// </summary>
    public static class GeometriMinimapJatim
    {
        /// <summary>Lebar minimap rancang (satuan kanvas); toleransi penyederhanaan garis dihitung dari ukuran ini.</summary>
        public const float LebarRancang = 300f;
        private const float ToleransiPiksel = 0.3f;

        /// <summary>Kunci daerah urut abjad (sama dengan <see cref="GeometriPeta.Kunci"/>).</summary>
        public static string[] Kunci;
        /// <summary>Semua titik isian semua daerah berderet (normal). Daerah i memakai [AwalTitik[i], AwalTitik[i+1]).</summary>
        public static Vector2[] Titik;
        public static int[] AwalTitik;
        /// <summary>Indeks segitiga GLOBAL ke <see cref="Titik"/>; daerah i memakai [AwalSegitiga[i], AwalSegitiga[i+1]).</summary>
        public static int[] Segitiga;
        public static int[] AwalSegitiga;
        /// <summary>Ruas garis batas yang sudah disederhanakan, berpasangan: [2k] ke [2k+1] (normal).</summary>
        public static Vector2[] Ruas;
        /// <summary>Titik terdalam tiap daerah (normal), untuk titik penanda.</summary>
        public static Vector2[] Pusat;
        /// <summary>Tingkat tiap daerah (1..7), searah <see cref="Kunci"/>.</summary>
        public static int[] Tingkat;

        private static bool _siap;

        public static void Siapkan()
        {
            if (_siap) return;
            var kunci = new List<string>(GeometriPeta.Kunci);
            int n = kunci.Count;
            var titik = new List<Vector2>(8192);
            var seg = new List<int>(16384);
            var awalT = new int[n + 1];
            var awalS = new int[n + 1];
            var ruas = new List<Vector2>(8192);
            var pusat = new Vector2[n];
            var tingkat = new int[n];
            float sx = 1f / GeometriPeta.UkuranPeta.x, sy = 1f / GeometriPeta.UkuranPeta.y;
            // Piksel rancang per satuan peta: toleransi garis dalam satuan peta.
            float eps = ToleransiPiksel / (LebarRancang / GeometriPeta.UkuranPeta.x);
            for (int r = 0; r < n; r++)
            {
                string k = kunci[r];
                awalT[r] = titik.Count;
                awalS[r] = seg.Count;
                var asal = GeometriPeta.Titik[k];
                int dasar = titik.Count;
                for (int i = 0; i < asal.Length; i++) titik.Add(new Vector2(asal[i].x * sx, asal[i].y * sy));
                var s = GeometriPeta.Segitiga[k];
                for (int i = 0; i < s.Length; i++) seg.Add(dasar + s[i]);
                foreach (var cincin in GeometriPeta.Cincin[k]) TambahGaris(cincin, eps, sx, sy, ruas);
                var p = GeometriPeta.Pusat(k);
                pusat[r] = new Vector2(p.x * sx, p.y * sy);
                tingkat[r] = Data.Daerah.CobaAmbil(k, out var d) ? Mathf.Max(1, d.Tingkat) : 1;
            }
            awalT[n] = titik.Count;
            awalS[n] = seg.Count;
            Kunci = kunci.ToArray();
            Titik = titik.ToArray();
            AwalTitik = awalT;
            Segitiga = seg.ToArray();
            AwalSegitiga = awalS;
            Ruas = ruas.ToArray();
            Pusat = pusat;
            Tingkat = tingkat;
            _siap = true;
        }

        /// <summary>Indeks daerah menurut kunci (urut abjad), atau -1.</summary>
        public static int Indeks(string kunci)
        {
            Siapkan();
            if (string.IsNullOrEmpty(kunci)) return -1;
            for (int i = 0; i < Kunci.Length; i++) if (Kunci[i] == kunci) return i;
            return -1;
        }

        // Cincin tertutup: pecah di titik terjauh dari titik pertama (agar dua bagian punya ujung berbeda), sederhanakan keduanya.
        private static void TambahGaris(Vector2[] cincin, float eps, float sx, float sy, List<Vector2> keluar)
        {
            int n = cincin.Length;
            if (n < 3) return;
            int m = 0;
            float terjauh = -1f;
            for (int i = 1; i < n; i++)
            {
                float d = (cincin[i] - cincin[0]).sqrMagnitude;
                if (d > terjauh) { terjauh = d; m = i; }
            }
            var simpan = new bool[n];
            simpan[0] = simpan[m] = true;
            Sederhanakan(cincin, 0, m, eps, simpan);
            // Bagian kedua melingkar: m .. n-1 .. 0. Salin ke larik sementara supaya DP tetap berindeks lurus.
            int panjang = n - m + 1;
            var bagian = new Vector2[panjang];
            for (int i = 0; i < panjang; i++) bagian[i] = cincin[(m + i) % n];
            var simpan2 = new bool[panjang];
            simpan2[0] = simpan2[panjang - 1] = true;
            Sederhanakan(bagian, 0, panjang - 1, eps, simpan2);
            for (int i = 0; i < panjang; i++) if (simpan2[i]) simpan[(m + i) % n] = true;

            int sebelum = -1, pertama = -1;
            for (int i = 0; i < n; i++)
            {
                if (!simpan[i]) continue;
                if (pertama < 0) pertama = i;
                if (sebelum >= 0) TambahRuas(cincin[sebelum], cincin[i], sx, sy, keluar);
                sebelum = i;
            }
            if (sebelum >= 0 && pertama >= 0 && sebelum != pertama) TambahRuas(cincin[sebelum], cincin[pertama], sx, sy, keluar);
        }

        private static void TambahRuas(Vector2 a, Vector2 b, float sx, float sy, List<Vector2> keluar)
        {
            keluar.Add(new Vector2(a.x * sx, a.y * sy));
            keluar.Add(new Vector2(b.x * sx, b.y * sy));
        }

        private static void Sederhanakan(Vector2[] t, int dari, int ke, float eps, bool[] simpan)
        {
            var tumpukan = new Stack<(int, int)>();
            tumpukan.Push((dari, ke));
            while (tumpukan.Count > 0)
            {
                var (a, b) = tumpukan.Pop();
                if (b <= a + 1) continue;
                float terjauh = -1f;
                int indeks = -1;
                for (int i = a + 1; i < b; i++)
                {
                    float d = JarakKeRuas(t[i], t[a], t[b]);
                    if (d > terjauh) { terjauh = d; indeks = i; }
                }
                if (terjauh > eps)
                {
                    simpan[indeks] = true;
                    tumpukan.Push((a, indeks));
                    tumpukan.Push((indeks, b));
                }
            }
        }

        private static float JarakKeRuas(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float q = ab.sqrMagnitude;
            float u = q <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / q);
            return Vector2.Distance(p, a + ab * u);
        }
    }
}
