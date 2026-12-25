using System;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Medan jarak bertanda ke garis pantai Jawa Timur (meter): positif di laut, negatif di darat. Dipakai shader laut (warna dangkal ke
    /// dalam, buih pantai) dan shader tanah (pasir di tepi pantai). Dihitung sekali dari mask daratan (<see cref="Medan.Daratan"/>) dengan
    /// transformasi jarak Euclid eksak (Felzenszwalb), disimpan sebagai tekstur satu kanal (setengah-presisi, nilai = meter / <see cref="Skala"/>).
    /// Logika murni (<see cref="Hitung"/>) terpisah dari tekstur supaya bisa diuji EditMode.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class JarakPantai
    {
        /// <summary>Sel mask: lebar x tinggi di atas <see cref="Medan.Batas"/> (±2,6 m per sel).</summary>
        public const int Lebar = 768, Tinggi = 424;

        /// <summary>Nilai tekstur = jarak (m) / Skala; shader mengalikan kembali.</summary>
        public const float Skala = 100f;

        private static float[] _meter;
        private static Texture2D _tekstur;

        /// <summary>Ukuran satu sel (m): lebar dan tinggi peta dibagi jumlah sel.</summary>
        public static Vector2 UkuranSel => new Vector2(Medan.Lebar / Lebar, Medan.Tinggi / Tinggi);

        /// <summary>Titik dunia di tengah sel (x, z).</summary>
        public static Vector3 TengahSel(int x, int z)
        {
            var s = UkuranSel;
            var b = Medan.Batas;
            return new Vector3(b.xMin + (x + 0.5f) * s.x, 0f, b.yMin + (z + 0.5f) * s.y);
        }

        /// <summary>
        /// Jarak bertanda tiap sel (meter, larik z*lebar + x; + di laut, - di darat) dari mask <paramref name="darat"/> (true = daratan).
        /// Jarak diukur dari tengah sel ke tepi sel lawan (setengah sel dikurangkan), jadi sel di pantai bernilai ±setengah sel (laut positif).
        /// Bila seluruh peta satu jenis, nilainya sangat besar (laut) atau sangat kecil (darat).
        /// </summary>
        public static float[] Hitung(int lebar, int tinggi, bool[] darat, Vector2 ukuranSel)
        {
            int n = lebar * tinggi;
            var keLaut = new double[n];   // jarak kuadrat (m) dari tiap sel ke sel darat terdekat (bermakna untuk sel laut)
            var keDarat = new double[n];  // dan sebaliknya
            const double Tak = 1e12;
            for (int i = 0; i < n; i++)
            {
                keLaut[i] = darat[i] ? 0.0 : Tak;
                keDarat[i] = darat[i] ? Tak : 0.0;
            }
            Transformasi(keLaut, lebar, tinggi, ukuranSel);
            Transformasi(keDarat, lebar, tinggi, ukuranSel);
            var hasil = new float[n];
            float setengah = 0.5f * Mathf.Min(ukuranSel.x, ukuranSel.y);
            for (int i = 0; i < n; i++)
            {
                // Jarak pusat sel ke pusat sel lawan terdekat dikurangi setengah sel = jarak ke tepi sel itu (batas pantai ada di antara dua sel).
                if (darat[i]) hasil[i] = -Mathf.Max(0f, (float)System.Math.Sqrt(keDarat[i]) - setengah);
                else hasil[i] = Mathf.Max(0f, (float)System.Math.Sqrt(keLaut[i]) - setengah);
            }
            return hasil;
        }

        // Transformasi jarak kuadrat Euclid 2D (dua lintasan 1D); f berisi 0 untuk sel fitur dan nilai besar untuk lainnya.
        private static void Transformasi(double[] f, int lebar, int tinggi, Vector2 sel)
        {
            int maks = Mathf.Max(lebar, tinggi);
            var baris = new double[maks];
            var hasil = new double[maks];
            var v = new int[maks];
            var z = new double[maks + 1];
            for (int x = 0; x < lebar; x++)
            {
                for (int y = 0; y < tinggi; y++) baris[y] = f[y * lebar + x];
                Lintas1D(baris, hasil, v, z, tinggi, sel.y);
                for (int y = 0; y < tinggi; y++) f[y * lebar + x] = hasil[y];
            }
            for (int y = 0; y < tinggi; y++)
            {
                for (int x = 0; x < lebar; x++) baris[x] = f[y * lebar + x];
                Lintas1D(baris, hasil, v, z, lebar, sel.x);
                for (int x = 0; x < lebar; x++) f[y * lebar + x] = hasil[x];
            }
        }

        private static void Lintas1D(double[] f, double[] d, int[] v, double[] z, int n, double langkah)
        {
            int k = 0;
            v[0] = 0;
            z[0] = double.NegativeInfinity;
            z[1] = double.PositiveInfinity;
            double l2 = langkah * langkah;
            for (int q = 1; q < n; q++)
            {
                double s;
                while (true)
                {
                    int p = v[k];
                    s = ((f[q] + l2 * q * q) - (f[p] + l2 * p * p)) / (2.0 * l2 * (q - p));
                    if (k > 0 && s <= z[k]) k--;
                    else break;
                }
                k++;
                v[k] = q;
                z[k] = s;
                z[k + 1] = double.PositiveInfinity;
            }
            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                double dq = (q - v[k]) * langkah;
                d[q] = dq * dq + f[v[k]];
            }
        }

        /// <summary>Jarak bertanda (m) di sel (x, z) yang sudah dihitung; menghitung semuanya bila belum (±beberapa ratus ms).</summary>
        public static float Sel(int x, int z)
        {
            Siapkan();
            return _meter[Mathf.Clamp(z, 0, Tinggi - 1) * Lebar + Mathf.Clamp(x, 0, Lebar - 1)];
        }

        /// <summary>Jarak bertanda (m) di titik dunia (bilinear antar sel; di luar peta = nilai tepi).</summary>
        public static float Di(Vector3 titik)
        {
            Siapkan();
            var s = UkuranSel;
            var b = Medan.Batas;
            float fx = (titik.x - b.xMin) / s.x - 0.5f, fz = (titik.z - b.yMin) / s.y - 0.5f;
            int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
            float tx = fx - x0, tz = fz - z0;
            float a = Sel(x0, z0), c = Sel(x0 + 1, z0), d = Sel(x0, z0 + 1), e = Sel(x0 + 1, z0 + 1);
            return Mathf.Lerp(Mathf.Lerp(a, c, tx), Mathf.Lerp(d, e, tx), tz);
        }

        private static void Siapkan()
        {
            if (_meter != null) return;
            var darat = new bool[Lebar * Tinggi];
            for (int z = 0; z < Tinggi; z++)
                for (int x = 0; x < Lebar; x++)
                    darat[z * Lebar + x] = Medan.Daratan(TengahSel(x, z));
            _meter = Hitung(Lebar, Tinggi, darat, UkuranSel);
        }

        /// <summary>
        /// Tekstur satu kanal (RHalf, bilinear, jepit) untuk shader: u = (x + 1000) / 2000, v = (z + 551,65) / 1103,3; nilai = meter / <see cref="Skala"/>
        /// (bertanda). Dibuat sekali dan dibagi semua Peta; dibangun ulang bila dihancurkan Unity.
        /// </summary>
        public static Texture2D Tekstur
        {
            get
            {
                if (_tekstur != null) return _tekstur;
                Siapkan();
                var format = SystemInfo.SupportsTextureFormat(TextureFormat.RHalf) ? TextureFormat.RHalf : TextureFormat.RGBA32;
                var t = new Texture2D(Lebar, Tinggi, format, false, true)
                {
                    name = "JarakPantai",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontUnloadUnusedAsset,
                };
                var warna = new Color[Lebar * Tinggi];
                for (int i = 0; i < warna.Length; i++)
                {
                    float v = Mathf.Clamp(_meter[i] / Skala, -1f, 1f);
                    // RGBA32 cadangan memetakan [-1,1] ke [0,1]; RHalf menyimpan nilai bertanda apa adanya.
                    float simpan = format == TextureFormat.RHalf ? v : v * 0.5f + 0.5f;
                    warna[i] = new Color(simpan, simpan, simpan, 1f);
                }
                t.SetPixels(warna);
                t.Apply(false, true);
                _tekstur = t;
                return t;
            }
        }

        /// <summary>true bila tekstur memakai kodean cadangan (RGBA32, nilai dipetakan [-1,1] ke [0,1]); dibaca shader lewat kata kunci.</summary>
        public static bool TeksturCadangan => SystemInfo.SupportsTextureFormat(TextureFormat.RHalf) == false;
    }
}
