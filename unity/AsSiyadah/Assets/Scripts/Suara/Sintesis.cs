using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Suara
{
    /// <summary>
    /// Gelombang hasil sintesis: sampel mono (float, sudah dikuantisasi seperti 16 bit Godot) beserta laju sampel.
    /// Murni data (tanpa UnityEngine) sehingga bisa dibangkitkan di benang lain; ubah menjadi klip lewat
    /// <see cref="Sintesis.BuatKlip"/> di benang utama.
    /// </summary>
    public sealed class Gelombang
    {
        public string Nama;
        public float[] Data;
        public int Laju;
        /// <summary>Berulang mulus (sirene dan musik).</summary>
        public bool Ulang;

        public int JumlahSampel => Data.Length;
        public float Detik => (float)Data.Length / Laju;
    }

    /// <summary>
    /// Port <c>skrip/modul/sintesis.gd</c>: semua suara dan musik dibuat dari kode (sinus, derau, lonceng
    /// bernada gamelan), tanpa berkas audio. Parameter, benih acak, dan urutan operasi sama persis dengan
    /// Godot (termasuk pembulatan float 32 bit pada larik sampel) sehingga hasilnya identik sampel demi sampel
    /// sampai selisih pembulatan <c>sin/exp</c>.
    /// </summary>
    public static class Sintesis
    {
        public const int Laju = 22050;
        public const int LajuMusik = 16000;
        private const double Tau = 2.0 * Math.PI;

        /// <summary>Nama 24 efek, urutan sama dengan <c>Sintesis.semua()</c> Godot.</summary>
        public static readonly string[] NamaEfek =
        {
            "pukul", "tembak", "meriam", "kena_unit", "kena_bangunan",
            "mati_unit", "runtuh", "ledak", "bangun", "tebang",
            "tambang", "petik", "selesai_bangun", "latih", "klik",
            "pilih", "perintah", "peringatan", "pesan", "zaman",
            "menang", "kalah", "sirene", "nuklir_ledak",
        };

        public static Gelombang Efek(string nama)
        {
            switch (nama)
            {
                case "pukul": return Pukul();
                case "tembak": return Tembak();
                case "meriam": return Meriam();
                case "kena_unit": return Kena();
                case "kena_bangunan": return KenaBatu();
                case "mati_unit": return Mati();
                case "runtuh": return Runtuh();
                case "ledak": return Ledak();
                case "bangun": return Bangun();
                case "tebang": return Tebang();
                case "tambang": return Tambang();
                case "petik": return Petik();
                case "selesai_bangun": return Selesai();
                case "latih": return Latih();
                case "klik": return Klik();
                case "pilih": return Pilih();
                case "perintah": return Perintah();
                case "peringatan": return Peringatan();
                case "pesan": return Pesan();
                case "zaman": return Zaman();
                case "menang": return Menang();
                case "kalah": return Kalah();
                case "sirene": return Sirene();
                case "nuklir_ledak": return Nuklir();
                default: throw new ArgumentException("Efek suara tidak dikenal: " + nama, nameof(nama));
            }
        }

        /// <summary>Semua 24 efek (padanan <c>semua()</c> Godot), kunci = nama peristiwa/efek.</summary>
        public static Dictionary<string, Gelombang> Semua()
        {
            var hasil = new Dictionary<string, Gelombang>(NamaEfek.Length);
            foreach (string nama in NamaEfek)
            {
                hasil[nama] = Efek(nama);
            }
            return hasil;
        }

        /// <summary>
        /// Membuat <see cref="AudioClip"/> mono dari gelombang: satu alokasi klip, data disalin sekali ke klip.
        /// Harus dipanggil dari benang utama Unity. Klip berulang dipasang <c>loop</c> pada AudioSource-nya.
        /// </summary>
        public static AudioClip BuatKlip(Gelombang g)
        {
            AudioClip klip = AudioClip.Create(g.Nama, g.Data.Length, 1, g.Laju, false);
            klip.SetData(g.Data, 0);
            return klip;
        }

        // ------------------------------------------------------------ alat dasar

        /// <summary>Padanan <c>_wav</c>: potong ke [-1,1], kuantisasi 16 bit (skala 32000) lalu kembali ke float.</summary>
        private static Gelombang Bungkus(string nama, float[] s, int laju = Laju, bool ulang = false)
        {
            for (int i = 0; i < s.Length; i++)
            {
                double c = s[i];
                if (c < -1.0) c = -1.0;
                else if (c > 1.0) c = 1.0;
                int v = (int)(c * 32000.0);
                s[i] = v / 32768f;
            }
            return new Gelombang { Nama = nama, Data = s, Laju = laju, Ulang = ulang };
        }

        private static float[] Kosong(double detik, int laju = Laju)
        {
            return new float[(int)(detik * laju)];
        }

        /// <summary>Derau yang dilunakkan (koef kecil = lebih berat).</summary>
        private static void Derau(float[] s, AcakPcg acak, double koef, double amp, double mulai = 0.0, double susut = 20.0, int laju = Laju)
        {
            double y = 0.0;
            int awal = (int)(mulai * laju);
            for (int i = awal; i < s.Length; i++)
            {
                double t = (double)(i - awal) / laju;
                y += koef * (acak.Rentang(-1f, 1f) - y);
                s[i] = (float)(s[i] + y * amp * Math.Exp(-t * susut));
            }
        }

        /// <summary>Sinus dengan frekuensi meluncur dari f0 ke f1.</summary>
        private static void Nada(float[] s, double f0, double f1, double dur, double amp, double mulai = 0.0, double susut = 8.0, int laju = Laju)
        {
            int awal = (int)(mulai * laju);
            int n = (int)(dur * laju);
            double fase = 0.0;
            for (int k = 0; k < n; k++)
            {
                int i = awal + k;
                if (i >= s.Length)
                {
                    break;
                }
                double t = (double)k / n;
                fase += Tau * (f0 + (f1 - f0) * t) / laju;
                s[i] = (float)(s[i] + Math.Sin(fase) * amp * Math.Exp(-t * dur * susut));
            }
        }

        private static readonly double[][] BagianLonceng =
        {
            new[] { 1.0, 1.0, 1.0 },
            new[] { 2.76, 0.45, 1.8 },
            new[] { 5.4, 0.2, 3.0 },
        };

        private static void Lonceng(float[] s, double f, double mulai, double dur, double amp, int laju = Laju, bool lingkar = false)
        {
            int awal = (int)(mulai * laju);
            int n = (int)(dur * laju);
            foreach (double[] p in BagianLonceng)
            {
                double w = Tau * f * p[0] / laju;
                double a = amp * p[1];
                double d = p[2] * 4.5 / dur;
                for (int k = 0; k < n; k++)
                {
                    int i = awal + k;
                    if (i >= s.Length)
                    {
                        if (!lingkar)
                        {
                            break;
                        }
                        i %= s.Length;
                    }
                    double t = (double)k / laju;
                    s[i] = (float)(s[i] + Math.Sin(w * k) * a * Math.Exp(-t * d) * Math.Min(1.0, k / 40.0));
                }
            }
        }

        private static AcakPcg Acak(ulong benih)
        {
            return new AcakPcg(benih);
        }

        private static double Semiton(int langkah, double dasar)
        {
            return dasar * Math.Pow(2.0, langkah / 12.0);
        }

        // ------------------------------------------------------------ efek

        public static Gelombang Pukul()
        {
            float[] s = Kosong(0.16);
            AcakPcg a = Acak(1);
            Derau(s, a, 0.35, 0.8, 0.0, 28.0);
            Nada(s, 220, 120, 0.12, 0.5, 0.0, 10.0);
            Nada(s, 2400, 1800, 0.05, 0.15, 0.0, 14.0);
            return Bungkus("pukul", s);
        }

        public static Gelombang Tembak()
        {
            float[] s = Kosong(0.3);
            AcakPcg a = Acak(2);
            Derau(s, a, 0.8, 0.9, 0.0, 22.0);
            Nada(s, 1100, 160, 0.18, 0.5, 0.0, 9.0);
            return Bungkus("tembak", s);
        }

        public static Gelombang Meriam()
        {
            float[] s = Kosong(1.1);
            AcakPcg a = Acak(3);
            Derau(s, a, 0.05, 2.2, 0.0, 4.0);
            Derau(s, a, 0.6, 0.6, 0.0, 14.0);
            Nada(s, 90, 28, 0.9, 0.9, 0.0, 4.0);
            return Bungkus("meriam", s);
        }

        public static Gelombang Kena()
        {
            float[] s = Kosong(0.12);
            Derau(s, Acak(4), 0.25, 0.7, 0.0, 30.0);
            Nada(s, 320, 200, 0.08, 0.35, 0.0, 12.0);
            return Bungkus("kena_unit", s);
        }

        public static Gelombang KenaBatu()
        {
            float[] s = Kosong(0.22);
            AcakPcg a = Acak(5);
            Derau(s, a, 0.12, 1.2, 0.0, 18.0);
            Nada(s, 140, 70, 0.18, 0.6, 0.0, 9.0);
            return Bungkus("kena_bangunan", s);
        }

        public static Gelombang Mati()
        {
            float[] s = Kosong(0.5);
            Nada(s, 380, 110, 0.4, 0.4, 0.0, 5.0);
            Derau(s, Acak(6), 0.2, 0.5, 0.0, 14.0);
            return Bungkus("mati_unit", s);
        }

        public static Gelombang Runtuh()
        {
            float[] s = Kosong(2.0);
            AcakPcg a = Acak(7);
            double y = 0.0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / Laju;
                y += 0.04 * (a.Rentang(-1f, 1f) - y);
                double env = Math.Min(1.0, t * 20.0) * Math.Exp(-t * 1.6);
                s[i] = (float)(s[i] + y * 3.0 * env);
            }
            for (int k = 0; k < 14; k++) // batu-batu berjatuhan
            {
                Derau(s, a, 0.3, 0.5, a.Rentang(0.1f, 1.4f), 25.0);
            }
            Nada(s, 70, 35, 1.2, 0.5, 0.0, 3.0);
            return Bungkus("runtuh", s);
        }

        public static Gelombang Ledak()
        {
            float[] s = Kosong(1.4);
            AcakPcg a = Acak(8);
            Derau(s, a, 0.08, 2.0, 0.0, 3.2);
            Derau(s, a, 0.7, 0.9, 0.0, 12.0);
            Nada(s, 120, 30, 1.0, 0.9, 0.0, 3.5);
            return Bungkus("ledak", s);
        }

        public static Gelombang Bangun()
        {
            float[] s = Kosong(0.25);
            AcakPcg a = Acak(9);
            Derau(s, a, 0.5, 0.7, 0.0, 45.0);
            Nada(s, 900, 700, 0.06, 0.3, 0.0, 25.0);
            Derau(s, a, 0.5, 0.5, 0.11, 45.0);
            return Bungkus("bangun", s);
        }

        public static Gelombang Tebang()
        {
            float[] s = Kosong(0.2);
            Nada(s, 210, 90, 0.14, 0.8, 0.0, 9.0);
            Derau(s, Acak(10), 0.3, 0.7, 0.0, 35.0);
            return Bungkus("tebang", s);
        }

        public static Gelombang Tambang()
        {
            float[] s = Kosong(0.35);
            Nada(s, 1450, 1450, 0.3, 0.3, 0.0, 9.0);
            Nada(s, 2300, 2300, 0.2, 0.18, 0.0, 14.0);
            Derau(s, Acak(11), 0.6, 0.4, 0.0, 60.0);
            return Bungkus("tambang", s);
        }

        public static Gelombang Petik()
        {
            float[] s = Kosong(0.18);
            Derau(s, Acak(12), 0.9, 0.35, 0.0, 16.0);
            Nada(s, 500, 800, 0.08, 0.12, 0.0, 12.0);
            return Bungkus("petik", s);
        }

        /// <summary>Bunyi bangunan selesai (kunci efek: <c>selesai_bangun</c>).</summary>
        public static Gelombang Selesai()
        {
            float[] s = Kosong(1.3);
            int[] nada = { 0, 4, 7 };
            for (int i = 0; i < 3; i++)
            {
                Lonceng(s, Semiton(nada[i], 523.25), i * 0.12, 1.0, 0.3);
            }
            return Bungkus("selesai_bangun", s);
        }

        public static Gelombang Latih()
        {
            float[] s = Kosong(0.5);
            Lonceng(s, 660, 0.0, 0.35, 0.3);
            Lonceng(s, 880, 0.1, 0.4, 0.3);
            return Bungkus("latih", s);
        }

        public static Gelombang Klik()
        {
            float[] s = Kosong(0.06);
            Nada(s, 1300, 900, 0.04, 0.35, 0.0, 30.0);
            Derau(s, Acak(13), 0.7, 0.2, 0.0, 80.0);
            return Bungkus("klik", s);
        }

        public static Gelombang Pilih()
        {
            float[] s = Kosong(0.12);
            Nada(s, 620, 760, 0.08, 0.3, 0.0, 14.0);
            return Bungkus("pilih", s);
        }

        public static Gelombang Perintah()
        {
            float[] s = Kosong(0.14);
            Nada(s, 420, 500, 0.1, 0.35, 0.0, 12.0);
            Derau(s, Acak(14), 0.3, 0.2, 0.0, 40.0);
            return Bungkus("perintah", s);
        }

        public static Gelombang Peringatan()
        {
            float[] s = Kosong(0.8);
            for (int i = 0; i < 2; i++)
            {
                Nada(s, 760, 760, 0.28, 0.35, i * 0.4, 2.5);
                Nada(s, 560, 560, 0.1, 0.3, i * 0.4 + 0.28, 6.0);
            }
            return Bungkus("peringatan", s);
        }

        public static Gelombang Pesan()
        {
            float[] s = Kosong(0.4);
            Lonceng(s, 784, 0.0, 0.35, 0.28);
            return Bungkus("pesan", s);
        }

        public static Gelombang Zaman()
        {
            float[] s = Kosong(2.6);
            int[] nada = { 0, 4, 7, 12, 16 };
            for (int i = 0; i < nada.Length; i++)
            {
                Lonceng(s, Semiton(nada[i], 392.0), i * 0.18, 1.6, 0.3);
            }
            Nada(s, 98, 98, 2.2, 0.25, 0.0, 1.6);
            return Bungkus("zaman", s);
        }

        public static Gelombang Menang()
        {
            float[] s = Kosong(3.2);
            (int nada, double waktu)[] urut = { (0, 0.0), (4, 0.2), (7, 0.4), (12, 0.7), (7, 1.0), (12, 1.2), (16, 1.5) };
            foreach (var p in urut)
            {
                Lonceng(s, Semiton(p.nada, 392.0), p.waktu, 1.5, 0.3);
            }
            Nada(s, 130.8, 130.8, 3.0, 0.2, 0.0, 1.2);
            Nada(s, 196.0, 196.0, 3.0, 0.15, 0.0, 1.2);
            return Bungkus("menang", s);
        }

        public static Gelombang Kalah()
        {
            float[] s = Kosong(3.0);
            (int nada, double waktu)[] urut = { (0, 0.0), (-2, 0.5), (-5, 1.0), (-9, 1.6) };
            foreach (var p in urut)
            {
                Lonceng(s, Semiton(p.nada, 330.0), p.waktu, 1.5, 0.3);
            }
            Nada(s, 82, 70, 2.8, 0.3, 0.0, 1.0);
            return Bungkus("kalah", s);
        }

        /// <summary>Sirene peringatan nuklir; berulang mulus.</summary>
        public static Gelombang Sirene()
        {
            const double dur = 2.0;
            float[] s = Kosong(dur);
            double fase = 0.0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = (double)i / Laju;
                double f = 640.0 + 260.0 * Math.Sin(Tau * t / dur);
                fase += Tau * f / Laju;
                s[i] = (float)((Math.Sin(fase) + 0.3 * Math.Sin(2.0 * fase)) * 0.32);
            }
            return Bungkus("sirene", s, Laju, true);
        }

        /// <summary>Ledakan nuklir (kunci efek: <c>nuklir_ledak</c>).</summary>
        public static Gelombang Nuklir()
        {
            float[] s = Kosong(5.0);
            AcakPcg a = Acak(15);
            Derau(s, a, 0.9, 1.4, 0.0, 14.0);
            Derau(s, a, 0.03, 4.0, 0.05, 1.0);
            Derau(s, a, 0.1, 1.2, 0.3, 0.8);
            Nada(s, 80, 22, 4.0, 1.0, 0.0, 0.9);
            Nada(s, 42, 30, 4.0, 0.7, 0.2, 0.7);
            return Bungkus("nuklir_ledak", s);
        }

        // ------------------------------------------------------------ musik

        /// <summary>Skala lima nada sama jarak (mirip slendro) mulai dari 220 Hz; derajat boleh negatif.</summary>
        private static double Frek(int derajat)
        {
            return 220.0 * Math.Pow(2.0, derajat / 5.0);
        }

        /// <summary>Musik damai: lonceng saron bergantian, kenong, gong, dan dengung lembut (39,68 detik, berulang).</summary>
        public static Gelombang MusikDamai()
        {
            int laju = LajuMusik;
            double ketuk = 0.62;
            int bar = 16;
            float[] s = Kosong(ketuk * 4.0 * bar, laju);
            AcakPcg a = Acak(31);
            int[] motif = { 0, 2, 4, 2, 3, 1, 2, 0 };
            int[] geserBar = { 0, 0, 1, 0, 2, 0, 1, -1 };
            int[] variasi = { -1, 1, 2 };
            for (int b = 0; b < bar; b++)
            {
                int geser = geserBar[b % 8];
                for (int k = 0; k < 4; k++)
                {
                    int d = motif[(b * 4 + k) % motif.Length] + geser;
                    if (a.Pecahan() < 0.18)
                    {
                        d += variasi[(int)(a.Berikutnya() % 3)];
                    }
                    Lonceng(s, Frek(d), (b * 4 + k) * ketuk, 1.9, 0.2, laju, true);
                    if (k % 2 == 0)
                    {
                        Lonceng(s, Frek(d - 5) * 0.5, (b * 4 + k) * ketuk + 0.31, 2.4, 0.12, laju, true);
                    }
                }
                Lonceng(s, Frek(-5 + geser) * 0.5, b * 4 * ketuk, 3.0, 0.22, laju, true);
                if (b % 4 == 0)
                {
                    Lonceng(s, 55.0, b * 4 * ketuk, 6.0, 0.35, laju, true);
                }
            }
            int n = s.Length;
            for (int i = 0; i < n; i++) // dengung lembut berdenyut
            {
                double t = (double)i / laju;
                double env = 0.5 + 0.5 * Math.Sin(Tau * t / (ketuk * 16.0));
                s[i] = (float)(s[i] + (Math.Sin(Tau * 110.0 * t) * 0.05 + Math.Sin(Tau * 164.8 * t) * 0.03) * env);
            }
            return Bungkus("musik_damai", Normal(s, 0.7), laju, true);
        }

        /// <summary>Musik tempur: kendang berdegup, saron cepat, dengung minor (19,2 detik, berulang).</summary>
        public static Gelombang MusikPerang()
        {
            int laju = LajuMusik;
            double ketuk = 0.3;
            int bar = 16;
            float[] s = Kosong(ketuk * 4.0 * bar, laju);
            AcakPcg a = Acak(32);
            int[] ostinato = { 0, 0, 2, 0, 3, 0, 2, 1 };
            int[] geserBar = { 0, 0, -1, 0, 1, 0, -1, -2 };
            for (int b = 0; b < bar; b++)
            {
                int geser = geserBar[b % 8];
                for (int k = 0; k < 8; k++)
                {
                    double waktu = (b * 8 + k) * ketuk * 0.5;
                    int d = ostinato[k] + geser;
                    Lonceng(s, Frek(d), waktu, 0.9, k % 2 == 0 ? 0.17 : 0.1, laju, true);
                }
                for (int k = 0; k < 4; k++)
                {
                    double waktu = (b * 4 + k) * ketuk;
                    Nada(s, 130, 52, 0.3, k % 2 == 0 ? 0.9 : 0.55, waktu, 9.0, laju);
                    Derau(s, a, 0.5, 0.18, waktu + ketuk * 0.5, 40.0, laju);
                }
                Lonceng(s, Frek(-10 + geser), b * 4 * ketuk, 2.0, 0.3, laju, true);
            }
            int n = s.Length;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / laju;
                s[i] = (float)(s[i] + (Math.Sin(Tau * 55.0 * t) * 0.09 + Math.Sin(Tau * 58.3 * t) * 0.07));
            }
            return Bungkus("musik_perang", Normal(s, 0.75), laju, true);
        }

        private static float[] Normal(float[] s, double puncak)
        {
            double m = 0.0001;
            for (int i = 0; i < s.Length; i++)
            {
                m = Math.Max(m, Math.Abs((double)s[i]));
            }
            double k = puncak / m;
            for (int i = 0; i < s.Length; i++)
            {
                s[i] = (float)(s[i] * k);
            }
            return s;
        }
    }
}
